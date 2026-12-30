"""Offline mesh audit only. Load actual authored geometry, never invoke Unity or write any imported game asset."""
from __future__ import annotations

from dataclasses import dataclass
from functools import cache
from pathlib import Path
import re

import bpy
import numpy as np
from PIL import Image, ImageDraw
from scipy.spatial.transform import Rotation

from layout import ASSETS, guids
from printwork import typeface

PLACES = ASSETS/"Resources/Places"
FIELD = ASSETS/"Resources/FieldKit"


def affine(at=(0, 0, 0), rotation=(0, 0, 0), size=(1, 1, 1)):
    result = np.eye(4)
    result[:3, :3] = Rotation.from_euler('zxy', np.roll(rotation, 1), degrees=True).as_matrix()*size
    result[:3, 3] = at
    return result


def unit(v):
    return v/np.maximum(1.e-20, np.linalg.norm(v, axis=-1, keepdims=True))


def in_frame(data, matrix):
    tri = data.copy()
    tri[:, :, :3] = data[:, :, :3] @ matrix[:3, :3].T + matrix[:3, 3]
    tri[:, :, 3:6] = unit(data[:, :, 3:6] @ np.linalg.inv(matrix[:3, :3]))
    if np.linalg.det(matrix[:3, :3]) < 0:
        tri[:, (1, 2)] = tri[:, (2, 1)]
    return tri


@dataclass
class Piece:
    label: str
    # per corner xyz, normal, finish or print uv, light or roughness + emission uv, RGBA
    data: np.ndarray
    mode: str = "lit"
    texture: Path | np.ndarray | None = None
    obj_id: int | None = None

    def place(self, matrix, prefix=""):
        return Piece(prefix + self.label, in_frame(self.data, matrix), self.mode, self.texture, self.obj_id)

    @property
    def points(self):
        return self.data[:, :, :3].reshape(-1, 3)

    @property
    def bounds(self):
        return np.array([self.points.min(0), self.points.max(0)])


def fields(collection, attr, n, dtype="f"):
    data = np.empty((len(collection), n), dtype=dtype)
    collection.foreach_get(attr, data.ravel())
    return data


@cache
def read_fbx(path, kit=False):
    """Reimport and calibrate by the actual authoring survey, including the different field-kit convention."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(path))
    objects = bpy.context.scene.objects
    axes = ("Origin", "Right", "Up", "Forward") if kit else (
            "Survey Origin", "Survey East", "Survey Sky", "Survey North")
    origin, *basis = np.array([list(objects[key].matrix_world.translation) for key in axes])
    frame = np.eye(4)
    frame[:3, :3] = (np.array(basis) - origin).T
    frame[:3, 3] = origin
    to_metres = np.linalg.inv(frame)
    items = {}
    for obj in objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        pids = fields(mesh.loops, "vertex_index", 1, "i").ravel()
        corners = np.zeros((len(pids), 14), "f")
        corners[:, :3] = fields(mesh.vertices, "co", 3)[pids]
        corners[:, 3:6] = fields(mesh.corner_normals, "vector", 3)
        for i, layer in enumerate(mesh.uv_layers[:2]):
            corners[:, 6+2*i:8+2*i] = fields(layer.uv, "vector", 2)
        if kit:
            mode = "kit"
            corners[:, 10:14] = 1.
        else:
            mode = "glass" if obj.name.startswith("Glass ") else "venue"
            corners[:, 10:14] = fields(mesh.color_attributes["Tint"].data, "color_srgb", 4)
        tri = corners[fields(mesh.loop_triangles, "loops", 3, "i")]
        data = in_frame(tri, to_metres @ np.array(obj.matrix_world))
        assert np.isfinite(data).all()
        items[obj.name] = Piece(obj.name, data, mode, FIELD/"FieldPrint.png" if kit else None)
    return items


@cache
def obj_mesh(file):
    """Read Unity's single-material Wavefront props. The import mirrors the source X axis."""
    v = [(0,0,0)]
    uv = [(0,0)]
    n = [(0,0,0)]
    faces = []
    for line in file.read_text().splitlines():
        if line.startswith("v "):
            v.append(tuple(map(float, line.split()[1:4])))
        if line.startswith("vt "):
            uv.append(tuple(map(float, line.split()[1:3])))
        if line.startswith("vn "):
            n.append(tuple(map(float, line.split()[1:4])))
        if line.startswith("f "):
            corners = []
            for word in line.split()[1:]:
                if word.startswith('#'):
                    break
                vi, ti, ni = (word.split("/") + ["", ""])[:3]
                corners.append((int(vi), int(ti or 0), int(ni or 0)))
            faces.extend([[corners[0], corners[j], corners[j+1]] for j in range(1, len(corners)-1)])
    indices = np.asarray(faces)
    tri = np.zeros((len(faces), 3, 14), "f")
    tri[:, :, :3] = np.asarray(v)[indices[:, :, 0]]
    tri[:, :, 3:6] = np.asarray(n)[indices[:, :, 2]]
    tri[:, :, 6:8] = np.asarray(uv)[indices[:, :, 1]]
    tri[:, :, 10:14] = 1.
    if not indices[:, :, 2].any():
        flat(tri)
    return in_frame(tri, affine(size=(-1, 1, 1)))


def flat(tri):
    tri[:, :, 3:6] = unit(np.cross(tri[:, 1, :3]-tri[:, 0, :3],
                                   tri[:, 2, :3]-tri[:, 0, :3]))[:, None, :]
    return tri


@cache
def primitive(kind):
    # Unity cube, quad and cylinder in local metres. Quads present text to the -Z side.
    quad = np.zeros((2, 3, 14), "f")
    quad[:, :, 10:14] = 1.
    quad[:, :, :2] = np.array([[(0, 0), (0, 1), (1, 1)], [(1, 1), (1, 0), (0, 0)]])-.5
    quad[:, :, 6:8] = quad[:, :, :2]+.5
    flat(quad)
    if kind == 10210:
        return quad
    if kind == 10202:
        quad[:, :, 2] = -.5
        return np.concatenate([in_frame(quad, affine(rotation=r)) for r in (
            (0,0,0), (0,180,0), (0,90,0), (0,-90,0), (90,0,0), (-90,0,0))])
    assert kind == 10206, kind
    rings = np.arange(21)*np.pi/10
    hi = np.column_stack((np.cos(rings)*.5, np.ones(21), np.sin(rings)*.5))
    low = hi-(0, 2, 0)
    tri = np.zeros((80, 3, 14), "f")
    tri[:, :, 10:14] = 1.
    for k in range(20):
        a, b, c, d = hi[k], hi[k+1], low[k+1], low[k]
        tri[k*4:k*4+4, :, :3] = [(a, b, c), (a, c, d), ((0,1,0), b, a), ((0,-1,0), d, c)]
    return flat(tri)


@cache
def material(file):
    color, tex = (1, 1, 1, 1), None
    if file:
        text = file.read_text()
        rgba = re.search(r"_Color:\s*{r: ([^,]+), g: ([^,]+), b: ([^,]+),\s*a: ([^}]+)}", text)
        if rgba:
            color = tuple(map(float, rgba.groups()))
        main = re.search(r"_MainTex:\s+m_Texture: {fileID: \d+, guid: (\w+)", text)
        if main:
            tex = guids()[main.group(1)]
    return color, tex


@cache
def text_plate(words, em):
    # TextMesh glyph metrics are unavailable offline. Approximate only the ink coverage, retaining the panel pose.
    font = typeface("sans", 90, 500)
    size = ImageDraw.Draw(Image.new("L", (1, 1))).multiline_textbbox((0,0), words, font=font, align="center")
    plate = Image.new("L", (round(size[2]-size[0]+4), round(size[3]-size[1]+4)))
    ImageDraw.Draw(plate).multiline_text((2-size[0],2-size[1]), words, fill=255, font=font, align="center")
    return np.asarray(plate)[:, :, None], affine(size=(plate.width*em/90, plate.height*em/90, 1))


def retained(scene):
    for obj in scene.live:
        label = "/".join(obj.path)
        if 102 in obj.data:
            text = obj.data[102]
            words = text["m_Text"]
            if words == "Assessment\nscanner":
                words = "Observation\ncard"
            if scene.index == 0 and words == "Prescribed\ninjector":
                words = "Personal\nitems"
            if not words:
                continue
            tex, transform = text_plate(words, text["m_CharacterSize"]*text["m_FontSize"]*.1)
            data = in_frame(primitive(10210), obj.mat @ transform)
            rgba = text["m_Color"]["rgba"]
            data[:, :, 10:14] = [((rgba >> (8*k)) & 255) / 255 for k in range(4)]
            yield Piece(label, data, "ink", tex, obj.id)
            continue
        file = guids().get(obj.geo.get("guid"))
        if file and file.suffix == ".asset":
            if scene.index == 0 and file.stem == "epinephrine":
                continue
            for part, piece in read_fbx(FIELD/(file.stem+".fbx"), True).items():
                if part in ("Connected", "Riser", "Lock"):
                    continue
                yield piece.place(obj.mat, label+"/")
            continue
        source = obj_mesh(file) if file else primitive(obj.geo["fileID"])
        color, tex = material(obj.material[0] if obj.material else None)
        data = in_frame(source, obj.mat)
        data[:, :, 10:14] = color
        mode = "decal" if obj.geo.get("fileID") == 10210 else "lit"
        yield Piece(label, data, mode, tex, obj.id)
        if obj.name == "Instrument worktop":
            matrix = affine(obj.center + (.85, np.linalg.norm(obj.mat[:3, 1])*.5+.002, .65), (0,180,0))
            for piece in read_fbx(FIELD/"kit.fbx", True).values():
                yield piece.place(matrix, label+"/kit/")


def inherited_prefabs(scene):
    """Active model instances, including Workshop benches serialized as prefab overrides."""
    for inst in scene.instances:
        file = guids()[inst["m_SourcePrefab"]["guid"]]
        if file.suffix != ".obj":
            continue
        mod = inst["m_Modification"]
        parent = scene.objects[mod["m_TransformParent"]["fileID"]]
        if not parent.active or parent.clad:
            continue
        changes = {x["propertyPath"]: x for x in mod["m_Modifications"]}
        vals = {k: x.get("value") for k,x in changes.items()}
        if not vals.get("m_IsActive", 1) or not vals.get("m_Enabled", 1):
            continue
        from layout import model_matrix
        matrix = model_matrix({k: {axis: vals.get(k+"."+axis, int(axis == "w" or k=="m_LocalScale"))
            for axis in "xyzw"} for k in ("m_LocalPosition", "m_LocalScale", "m_LocalRotation")})
        data = in_frame(obj_mesh(file), parent.mat @ matrix)
        color, tex = material(guids()[changes["m_Materials.Array.data[0]"]["objectReference"]["guid"]])
        data[:, :, 10:14] = color
        yield Piece("/".join(parent.path)+"/"+file.stem, data, "lit", tex)


def additions(scene):
    from activity import furnishings
    yield from furnishings(scene)
    if scene.index == 0:
        cafe = read_fbx(ASSETS/"Scenarios/Cafe/Resources/SwitchbackService.fbx")
        for key in ("Reading room", "Window lunch", "Ledge lunch", "Counter service"):
            yield cafe[key]
        pos = affine((-7.67,1.218,5.264), (57,0,0)) @ affine((0,-.057,-.038))
        yield cafe["Order key"].place(pos)
        for x in (-6.291, -5.909):
            yield cafe["Crema"].place(affine((x,1.273,5.809)))
        for point in ((-4.12,1.151,5.125), (7.85,.761,3.99)):
            yield cafe["Cup print"].place(affine(point))


def assemble(scene):
    yield from read_fbx(PLACES/(scene.name+".fbx")).values()
    yield from retained(scene)
    yield from inherited_prefabs(scene)
    yield from additions(scene)
