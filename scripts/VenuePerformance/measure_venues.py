"""Read-only FBX and route survey for the venue cell planner and offline import tests."""
from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
import re
import sys

import numpy as np

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE.parent / "Places"))
from check_render_cost import ASSETS, CASES, parse_scene, bpy, batches
from check_places import paths, patient_marks

PACK = ASSETS / "Resources/Places"
EDITOR = ASSETS / "Editor/VenuePerformance"
MODELS = ("Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge")
FIXED = {"Ridge express", "Southbound station clock", "Clock Hours", "Clock Minutes", "Clock Seconds",
         "Robot upper arm", "Robot forearm", "Robot probe", "Rotor North", "Rotor South",
         "Gondola 04", "Sorting pallet and floor scale", "Parked bassinet and brake",
         "Drawing office", "Safety equipment", "Ski return"}


@dataclass
class Batch:
    name: str
    # Blender's split vertices, in calibrated venue metres, with two UV sets and tint.
    vertices: np.ndarray
    faces: np.ndarray

    @property
    def bounds(self):
        xyz = self.vertices[:, :3]
        return np.array([xyz.min(0), xyz.max(0)])

    @property
    def fixed(self):
        return self.name in FIXED or self.name.startswith(("Glass ", "Loop "))


def extract(model):
    """Use the installed FBX as ground truth. Verify that indexed data suffice per corner."""
    items = {}
    for name, triangles, finishes, n, _ in batches("Places/" + model):
        mesh = bpy.data.objects[name].data
        count = len(mesh.loops)
        assert name not in items and len(mesh.loop_triangles) == len(mesh.polygons)
        assert [uv.name for uv in mesh.uv_layers] == ["Finish", "Irradiance"]

        def read(data, field, width, dtype=np.float32):
            array = np.empty((len(data), width), dtype)
            data.foreach_get(field, array.ravel())
            return array

        def world(xyz):
            return xyz[:, [0, 2, 1]] * np.float32([-1, 1, -1])

        xyz = world(read(mesh.vertices, "co", 3))
        index = read(mesh.loops, "vertex_index", 1, np.int32).ravel()
        tint = mesh.color_attributes[0]
        assert tint.data_type == "BYTE_COLOR"
        colors = np.rint(255 * read(tint.data, "color_srgb", 4))
        corners = np.column_stack([world(read(mesh.corner_normals, "vector", 3)),
                                   *(read(uv.uv, "vector", 2) for uv in mesh.uv_layers), colors])
        assert np.unique(index).size == n and count == len(triangles) * 3
        vertex = np.empty((n, 14), np.float32)
        vertex[:, :3] = xyz
        vertex[index, 3:] = corners
        assert np.isfinite(vertex).all() and np.array_equal(vertex[index, 3:], corners)
        faces = index.reshape(-1, 3)[:, [0, 2, 1]].copy()
        assert np.array_equal(xyz[faces], triangles)
        assert np.array_equal(np.rint(vertex[faces[:, 0], -1] * (16 / 255)), finishes)
        items[name] = Batch(name, vertex, faces)
    return items


def scene(index):
    return ASSETS / "Scenes" / (CASES[index][0] + ".unity")


def arrival(index):
    docs = parse_scene(scene(index).read_text())
    (player,) = [d for d in docs.values() if d.kind == 114 and
                 "::First180.Practice.PracticePlayer\n" in d.fields]
    camera = docs[player.ref("view")]
    (body,) = [d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields and
               d.ref("m_GameObject") == player.ref("m_GameObject")]

    def values(name):
        return np.array([float(v) for v in re.findall(r"[xyzw]: ([^,}]+)", body.attr(name))])

    assert camera.kind == 20 and body.attr("m_Father") == "{fileID: 0}"
    (head,) = [d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields and
               d.ref("m_GameObject") == camera.ref("m_GameObject")]
    assert head.ref("m_Father") == body.ident
    assert head.attr("m_LocalPosition") == "{x: 0, y: 1.65, z: 0}"
    assert head.attr("m_LocalRotation").replace("-0", "0") == "{x: 0, y: 0, z: 0, w: 1}"
    assert [float(camera.attr(key)) for key in ("near clip plane", "far clip plane", "field of view")] == [.05, 150, 70]
    position = values("m_LocalPosition")
    q = values("m_LocalRotation")
    assert q[0] == q[2] == 0
    yaw = np.degrees(2 * np.arctan2(q[1], q[3]))
    return position, yaw


def anchors(index):
    """Player start, eight possible incident marks and endpoints/midpoints of venue routes."""
    points = [arrival(index)[0], *patient_marks(index)]
    for path in paths(index):
        points.extend(path)
        points.extend((np.array(a) + np.array(b)) * .5 for a, b in zip(path, path[1:]))
    return np.unique(np.round(points, 4), axis=0)


def volumes(positions, yaw, pitch, fov, aspect, ipd=0, roll=None):
    """Six inward half spaces per eye, preserving two-eye OR for a conservative draw count."""
    yaw, pitch = np.radians(yaw), np.radians(pitch)
    forward = np.column_stack((np.sin(yaw)*np.cos(pitch), np.sin(pitch), np.cos(yaw)*np.cos(pitch)))
    right = np.column_stack((np.cos(yaw), np.zeros_like(yaw), -np.sin(yaw)))
    up = np.cross(forward, right)
    if roll is not None:
        phi = np.radians(roll)[:, None]
        right, up = (np.cos(phi)*right + np.sin(phi)*up, np.cos(phi)*up - np.sin(phi)*right)
    half = np.tan(np.radians(fov / 2))
    h, v = forward * half * aspect, forward * half
    planes = np.stack((forward, -forward, h - right, h + right, v - up, v + up), axis=1)
    eye_offsets = np.array([0] if not ipd else [-ipd/2, ipd/2])
    eyes = positions[:, None, :] + right[:, None, :] * eye_offsets[None, :, None]
    offsets = -np.einsum("nac,nec->nea", planes, eyes)
    offsets[:, :, :2] += [-.05, 150.]
    return np.minimum(planes, 0), np.maximum(planes, 0), offsets


def views(points, height, *, stereo, headings=12, initial=7., pitches=(-24., 0., 18.)):
    fov, aspect, ipd = (100., 1., .074) if stereo else (70., 16/9, 0.)
    rays = np.arange(headings)*(360./headings) + initial
    at, yaw, pitch = (a.ravel() for a in np.meshgrid(np.arange(len(points)), rays, pitches, indexing="ij"))
    return volumes(points[at]+[0, height, 0], yaw, pitch, fov, aspect, ipd)


def visible(frusta, boxes):
    """For each (view, AABB), the support point of each plane must be on the inside."""
    minus, plus, offsets = frusta
    boxes = np.array(boxes)
    support = minus @ boxes[:, 0].T + plus @ boxes[:, 1].T
    return (support[:, None, :, :] + offsets[..., None] >= -1e-5).all(2).any(1)


def counts(frusta, groups):
    batches = list(groups.values())
    mask = visible(frusta, [b.bounds for b in batches])
    return mask.sum(1), mask @ np.array([len(b.faces) for b in batches])
