"""Reimport PULSE cast and handset art and mirror the right-hand activity in Blender."""

import math
from pathlib import Path
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/NeutralFit"))
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from venue_pose import UP, coords, look, smooth, solve
from venue_props import color, display
from worker import KIT
from measure import Patch, tree

# First column is lateral offset from Head to right palm. Second column is
# palm-to-centre depth of the handset. Both are expressed in millimetres.
PROFILES = {
    "Amara": (147, 18.5),
    "Sofia": (135, 18.5),
    "Olivia": (163, 18.5),
    "Evelyn": (148, 18.5),
    "Ethan": (138, 20.5),
    "Marcus": (139, 20.5),
    "Daniel": (137, 20.5),
}
STYLES = ((0, None), (0, "Cafe"), (2, "Work"), (4, "Cold"))
WORK = ROOT / "tmp/neutral-fit"


def pose(a, t):
    """A glimpse at the screen, followed by a short arc to the ear."""
    r = a.solver.right
    f = a.forward
    q1 = smooth(t / 0.67)
    q2 = smooth((t - 0.62) / 0.62)
    bind = a.rig.data.bones["Head"].matrix_local.to_quaternion()
    glance = Quaternion(UP.cross(f), math.radians(14 * (1 - q2))) @ bind
    orient = a.bones["Head"].matrix.to_quaternion().slerp(glance, smooth(t / 0.58))
    a.bones["Head"].matrix = Matrix.Translation(a.j("Head")) @ orient.to_matrix().to_4x4()
    bpy.context.view_layer.update()
    read = a.j("Chest") + r * 0.209 + f * 0.304 + UP * 0.019
    ear = a.j("Head") + r * (PROFILES[a.name][0] * 0.001) + f * 0.091 - UP * 0.016
    palm = read.lerp(ear, q2) + (f * 0.068 + r * 0.045) * math.sin(math.pi * q2)
    fingers = (
        (f * 0.72 + UP * 0.68 - r * 0.10).normalized().lerp((UP - f * 0.53).normalized(), q2).normalized()
    )
    normal = (-r * 0.71 - f * 0.41 + UP * 0.40).normalized().lerp(-r, q2)
    pole = (r * 1.3 - UP + f * 0.64).lerp(r * 0.82 - UP + f * 0.65, q2)
    hand = a.bones["Hand_R"].matrix.to_quaternion()
    rest = hand @ a.solver.palms["_R"][0].inverted()
    intent = rest.slerp(look(fingers, normal), q1 - 0.08 * math.sin(math.pi * q1))
    fingers = intent @ UP
    normal = intent @ Vector((0.0, 1.0, 0.0))
    palm = a.palms()[1].lerp(palm, q1) + r * (
        0.04 * math.sin(math.pi * q1) + 0.052 * math.sin(math.pi * smooth(t / 0.47))
    )
    solve(a, "_R", palm - fingers * a.solver.palms["_R"][1], pole, min(q1 * 8.0, 1.0))
    a.solver.wrist("_R", fingers, normal)


def region(a):
    """Only the intended wrist and palm may touch the receiver."""
    weights = []
    for source in (a.body, a.uniform):
        if not source:
            continue
        index = source.vertex_groups.find("Hand_R")
        weights.extend(sum(g.weight for g in v.groups if g.group == index) for v in source.data.vertices)
    h = a.indices["Visible"]
    outside = Patch(h[np.max(np.asarray(weights)[h], axis=1) < 0.1])
    # Track contact with cheeks, hair, brim and glasses separately from the torso.
    p = a.geometry()
    other = np.ones(len(p), dtype=bool)
    other[np.unique(a.indices["Reach_R"])] = False
    head = Patch(h[other[h].all(1) & (p[h, 2].min(1) > a.j("Neck").z - 0.04)])
    return outside, head


class Receiver:
    """The same call.fbx geometry and atlas as FieldInstrument.Create."""

    def __init__(self):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(KIT / "call.fbx"), use_anim=False)
        objects = set(bpy.data.objects) - before
        nodes = {o.name.split(".")[0]: o.matrix_world.translation.copy() for o in objects}
        for key, point in [
            ("Origin", (0, 0, 0)),
            ("Right", (1, 0, 0)),
            ("Forward", (0, 1, 0)),
            ("Up", (0, 0, 1)),
        ]:
            assert (nodes[key] - Vector(point)).length < 0.0001
        self.parts = {}
        for o in objects:
            if o.type != "MESH":
                continue
            o.data.transform(o.matrix_world)
            o.parent = None
            o.matrix_world = Matrix.Identity(4)
            color(o, KIT / "FieldPrint.png")
            self.parts[o.name.split(".")[0]] = o
        assert set(self.parts) == {"Body", "Connected"}
        self.body = self.parts["Body"]
        self.points = coords(self.body.data)
        self.triangles = [tuple(t.vertices) for t in self.body.data.loop_triangles]

    def mount(self, a, connected=False):
        frame = a.bones["Hand_R"].matrix.to_quaternion() @ a.solver.palms["_R"][0].inverted()
        self.normal = frame @ Vector((0.0, 1.0, 0.0))
        self.top = frame @ UP
        self.position = a.palms()[1] + self.normal * (PROFILES[a.name][1] * 0.001) + self.top * 0.042
        self.q = Matrix((self.top.cross(self.normal), self.top, self.normal)).transposed().to_quaternion()
        for part in self.parts.values():
            display(part, self.position, self.q)
        self.parts["Connected"].hide_render = not connected
        bpy.context.view_layer.update()

    def inspect(self, a, other, head):
        # Use the posed vertices directly and exclude neither glasses nor hair.
        p = a.geometry()
        frame = np.asarray(self.body.matrix_world.to_3x3())
        centre = np.asarray(self.body.location)
        points = self.points @ frame.T + centre
        art = tree(points.tolist(), self.triangles)
        palm = np.asarray(a.palms()[1])
        arm = a.indices["Arm_R"]
        close = arm[np.linalg.norm(p[arm] - palm, axis=2).max(1) < 0.12]
        hand = tree(p.tolist(), close.tolist())
        verts = p[np.unique(close)]
        gap = 0.0
        if not hand.overlap(art):
            gap = min(
                min(art.find_nearest(v)[3] for v in verts), min(hand.find_nearest(v)[3] for v in points)
            )
        local = (verts - centre) @ frame
        on_screen = local[(np.abs(local[:, 0]) <= 0.036) & (np.abs(local[:, 1]) <= 0.076)]
        front = np.max(on_screen[:, 2], initial=-1.0)
        counts = (*a.contacts(p), len(other(p).overlap(art)), len(head(p).overlap(a.regions["Arm_R"](p))))
        return counts, float(gap * 1000), float(front * 1000)
