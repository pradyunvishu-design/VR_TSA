"""Place the original props using the same dimensions as RoutineProps.asset.

The folded paper and trolley follow RoutineStations' assembly dimensions.
The hand tools, tray, sandwich, mug, parcel and response kit load from disk.
"""

import math
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from venue_pose import DEFAULT_OUTPUT, F, X, UP, coords
from worker import KIT
from measure import tree

ART = DEFAULT_OUTPUT.parents[1] / "Art"
FOOD = ART / "Interiors/Food"
FIELD = ART / "Field"
ITEMS = {
    0: (FOOD / "mug.obj", FOOD / "Palette.png", 0.17, 0, 30),
    1: (FOOD / "plate-rectangle.obj", FOOD / "Palette.png", 0.34, 0, 0),
    2: (FIELD / "car-kit/box.obj", FIELD / "car-kit/Palette.png", 0.33, 0, 0),
    3: (FIELD / "adjustable_wrench.obj", FIELD / "adjustable_wrench-albedo.jpg", 0.25, 89, 27),
    5: (FOOD / "sandwich.obj", FOOD / "Palette.png", 0.16, 0, 28),
}


def color(obj, texture):
    mat = bpy.data.materials.new(obj.name)
    if not mat.node_tree:
        mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    if isinstance(texture, tuple):
        bsdf.inputs["Base Color"].default_value = (*texture, 1.0)
    else:
        node = mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(texture), check_existing=True)
        node.interpolation = "Closest" if texture.name == "Palette.png" else "Linear"
        node.extension = "EXTEND"
        mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.68
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for f in obj.data.polygons:
        f.material_index = 0


def primitive(position, dims, shade, q=Quaternion(), cyl=False):
    if cyl:
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.5, depth=1)
    else:
        bpy.ops.mesh.primitive_cube_add(size=1)
    obj = bpy.context.object
    obj.data.transform(
        Matrix.Translation(position) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((*dims, 1.0))
    )
    color(obj, shade)
    obj.matrix_world = Matrix.Identity(4)
    return obj


def read_obj(case):
    path, texture, length, pitch, yaw = ITEMS[case]
    before = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=str(path.resolve()), forward_axis="NEGATIVE_Z", up_axis="Y")
    group = list(set(bpy.data.objects) - before)
    assert len(group) == 1, (case, group)
    obj = group[0]
    points = coords(obj.data)
    local = (points.min(0) + points.max(0)) * 0.5
    basis = obj.matrix_world.to_3x3()
    q = Quaternion(UP, math.radians(-yaw)) @ Quaternion(X, math.radians(pitch))
    tilt = q.to_matrix() @ basis
    dims = abs(np.asarray(tilt)) @ np.ptp(points, axis=0)
    k = length / max(dims)
    transform = Matrix.Scale(k, 4) @ tilt.to_4x4() @ Matrix.Translation(-Vector(local))
    obj.data.transform(transform)
    obj.matrix_world = Matrix.Identity(4)
    color(obj, texture)
    return obj


def draw_map():
    out = []
    for i in (-1, 0, 1):
        out.append(
            primitive(
                X * (i * 0.07),
                (0.071, 0.17, 0.005),
                (0.8, 0.75, 0.62),
                Quaternion(Vector((0.0, 1.0, 0.0)), math.radians(i * 5)),
            )
        )
        out.append(
            primitive(
                X * (i * 0.07) + UP * 0.005 + F * (0.009 * i),
                (0.07, 0.01, 0.004),
                (0.018, 0.12, 0.18),
                Quaternion(UP, math.radians(16)),
            )
        )
    return out


def trolley():
    out = []
    for x in (-0.21, 0.21):
        out.append(primitive(X * x + UP * 0.5, (0.033, 0.033, 0.74), (0.3, 0.41, 0.43)))
        for z in (0.08, 0.43):
            out.append(
                primitive(
                    X * x + UP * 0.063 + F * z,
                    (0.12, 0.12, 0.054),
                    (0.017, 0.022, 0.025),
                    Quaternion(Vector((0, 1, 0)), math.pi * 0.5),
                    True,
                )
            )
    out.append(primitive(UP * 0.86, (0.46, 0.044, 0.044), (0.022, 0.034, 0.045)))
    out.append(primitive(UP * 0.15 + F * 0.25, (0.5, 0.6, 0.065), (0.028, 0.16, 0.21)))
    p = read_obj(2)
    p.data.transform(Matrix.Translation(UP * 0.3475 + F * 0.26))
    out.append(p)
    return out


def kit():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(KIT / "kit.fbx"), use_anim=False)
    out = []
    for obj in set(bpy.data.objects) - before:
        if obj.type != "MESH":
            continue
        obj.data.transform(obj.matrix_world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)
        color(obj, KIT / "FieldPrint.png")
        out.append(obj)
    return out


def item(case):
    if case == "delivery":
        return kit()
    if case == "trolley":
        return trolley()
    if case == 4:
        return draw_map()
    if case == 1:
        s = read_obj(5)
        s.data.transform(Matrix.Translation(UP * 0.029))
        return [read_obj(1), s]
    return [read_obj(case)]


def display(obj, pos, q=Quaternion(), height=1.0):
    obj.matrix_world = (
        Matrix.Translation(pos) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((1.0, 1.0, height, 1.0))
    )


def place(items, a, kind, correct=True):
    p = a.grip(kind != "carry")
    if correct:
        if kind == "delivery":
            p += F * 0.119 - UP * 0.027
        elif kind == "trolley":
            p += F * 0.003 - UP * 0.084
        elif a.case == 0:
            p += -X * 0.057 - F * 0.021 + UP * 0.005
        elif a.case == 1:
            p -= UP * 0.007
        elif a.case == 3:
            p += UP * 0.023
        elif a.case == 4:
            p -= UP * 0.026
    if kind == "trolley":
        for i, obj in enumerate(items):
            base = Vector((p.x, p.y, 0.0))
            height = np.clip(p.z, 0.69, 1.12)
            if i in (0, 3) and correct:
                obj.matrix_world = (
                    Matrix.Translation(base + UP * 0.13)
                    @ Matrix.Diagonal((1.0, 1.0, (height - 0.12) / 0.74, 1.0))
                    @ Matrix.Translation(-UP * 0.13)
                )
            elif i == 6 and correct:
                display(obj, base + UP * (height - 0.86))
            else:
                display(obj, base, height=1.0 if correct else np.clip(p.z / 0.86, 0.8, 1.3))
    else:
        for obj in items:
            display(obj, p)
    bpy.context.view_layer.update()


def collisions(a, items):
    p = a.geometry()
    over = {}
    for obj in items:
        pts = coords(obj.data) @ np.asarray(obj.matrix_world.to_3x3()).T + np.asarray(obj.location)
        st = tree(pts.tolist(), [tuple(t.vertices) for t in obj.data.loop_triangles])
        for name in ("Torso", "Arm_L", "Arm_R", "UpperArm_L", "UpperArm_R"):
            ct = a.regions[name](p)
            contact = len(ct.overlap(st))
            if contact:
                over[name] = over.get(name, 0) + contact
    return over


def held(a, props):
    l, r = a.palms()
    if a.case == 0:
        display(props[0], r - X * 0.057 - F * 0.021 + UP * 0.005, a.cup)
    elif a.case == 1:
        display(props[0], a.tray)
        display(props[1], a.top - UP * 0.029)
    else:
        for obj in props:
            display(obj, (l + r) * 0.5 + UP * 0.019, Quaternion(X, math.radians(-14 * a.read)))
    bpy.context.view_layer.update()


def gap(a, props):
    """Palm gap in millimetres. Actual face contact takes precedence over
    sampled vertex distances on the sparser second mesh level."""
    p = a.geometry()
    touches = []
    for s, anchor in zip(("_L", "_R"), a.palms()):
        arm = a.indices["Arm" + s]
        area = np.linalg.norm(p[arm] - np.asarray(anchor), axis=2).max(1) < 0.12
        patch = tree(p.tolist(), arm[area].tolist())
        v = p[np.unique(arm)]
        hi = v[np.linalg.norm(v - np.array(anchor), axis=1) < 0.12]
        dist = 1e9
        for obj in props:
            pts = coords(obj.data) @ np.asarray(obj.matrix_world.to_3x3()).T + np.asarray(obj.location)
            st = tree(pts.tolist(), [tuple(t.vertices) for t in obj.data.loop_triangles])
            if patch.overlap(st):
                dist = 0.0
                break
            sep = min(min(st.find_nearest(v)[3] for v in hi), min(patch.find_nearest(v)[3] for v in pts))
            dist = min(dist, sep)
        touches.append(round(dist * 1000, 2))
    return touches
