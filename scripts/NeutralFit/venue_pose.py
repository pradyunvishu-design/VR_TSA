"""Mirror the original driver, RoutineWalker and the fitted arm poses in Blender.

Blender FBX space uses +Z up, -Y forward. The camera never moves the rig.
Driver pose channels are copied in their local bind frames, including the
pre-existing aimed rotations in the comparison pass. Distances are metres.
"""

import math
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/PressureFit"))
from worker import (
    UP,
    WARDROBE,
    DEFAULT_OUTPUT,
    Worker,
    CAST,
    REFERENCE,
    clear_torso,
    coords,
    load,
    look,
    smooth,
    texcoords,
    wear,
)
from measure import Patch
from review import studio, material, outfit_visibility
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

NEUTRAL = ROOT / "tmp/neutral-fit"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/NeutralFit"
F = Vector((0.0, -1.0, 0.0))
X = Vector((1.0, 0.0, 0.0))


def rotate(source, name, offset):
    j = source.pose.bones[name]
    p = j.head
    j.matrix = Matrix.Translation(p) @ offset.to_matrix().to_4x4() @ Matrix.Translation(-p) @ j.matrix
    bpy.context.view_layer.update()


def aim(source, a, b, d):
    p, r = source.pose.bones[a].head, source.pose.bones[b].head
    if d.length_squared > 0.000001:
        rotate(source, a, (r - p).rotation_difference(d.normalized()))


def reach(source, side, goal, front, out):
    j = source.pose.bones
    a, b, c = ["UpperArm" + side, "Forearm" + side, "Hand" + side]
    p, q, r = (j[k].head.copy() for k in (a, b, c))
    v = goal - p
    upper = (p - q).length
    lower = (q - r).length
    if v.length_squared < 1e-5:
        return
    direction = v.normalized()
    d = np.clip(v.length, abs(upper - lower) + 0.001, upper + lower - 0.001)
    projected = (upper**2 + d * d - lower**2) / (2 * d)
    pole = -UP + out * 0.35 - front * 0.15
    pole = (pole - pole.project(direction)).normalized()
    aim(
        source,
        a,
        b,
        direction * projected + pole * math.sqrt(max(0, upper * upper - projected * projected)),
    )
    aim(source, b, c, goal - j[b].head)


def setup(driver, action, t):
    driver.animation_data_create()
    driver.animation_data.action = action
    driver.animation_data.action_slot = action.slots[0]
    bpy.context.scene.frame_set(int(t), subframe=float(t - int(t)))
    bpy.context.view_layer.update()


def read(driver):
    return {
        b.name: (b.matrix_basis.to_quaternion(), b.matrix_basis.to_translation()) for b in driver.pose.bones
    }


def apply(target, data):
    for b in target.pose.bones:
        b.matrix_basis = Matrix.Identity(4)
        if b.name in data:
            q, p = data[b.name]
            b.rotation_mode = "QUATERNION"
            b.rotation_quaternion = q
            if b.name in ("Hips", "Root"):
                b.location = p
    bpy.context.view_layer.update()


def walker(driver, phase, carry=False, support=False, gesture=0.0, reachat=None, upaxis=-1):
    """Layer RoutineWalker over the reference skeleton. upaxis is the parity of the FBX transform."""
    j = driver.pose.bones
    angle = math.sin(phase)
    right = UP.cross(F) * upaxis
    rotate(driver, "Chest", Quaternion(UP, math.radians(upaxis * angle * 3.5)))
    aim(driver, "UpperArm_L", "Forearm_L", -UP - right * 0.18 + F * (gesture * 0.52 - 0.38 * angle))
    aim(driver, "Forearm_L", "Hand_L", -UP * (1 - gesture) + F * (0.15 + 0.95 * gesture - 0.30 * angle))
    if reachat is not None:
        reach(driver, "_R", reachat, F, right)
    else:
        aim(driver, "UpperArm_R", "Forearm_R", -UP + right * 0.18 + F * (0.22 if carry else 0.38 * angle))
        aim(
            driver,
            "Forearm_R",
            "Hand_R",
            F * 0.93 + UP * 0.23 if carry else -UP + F * (0.15 + 0.30 * angle),
        )
    if carry and support:
        reach(driver, "_L", j["Hand_R"].head - right * 0.2, F, -right)


A = ["UpperArm", "Forearm", "Hand"]


def solve(a, side, goal, hint, w=1, shelf=None):
    keys = [k + side for k in A]
    p, q, r = [a.j(k) for k in keys]
    delta = goal - p
    first = (p - q).length
    second = (q - r).length
    d = np.clip(delta.length, abs(first - second) + 0.001, (first + second) * 0.985)
    axis = delta.normalized()
    bend = hint - axis * axis.dot(hint)
    if bend.length_squared < 0.00001:
        bend = q - p - axis * axis.dot(q - p)
    if bend.length_squared < 0.00001:
        return
    along = (first * first - second * second + d * d) / (2 * d)
    across = math.sqrt(max(0, first * first - along * along))
    if shelf is not None and across > 0.0001:
        basis = UP - axis * axis.z
        e = p + axis * along
        minimum = shelf + a.h * 0.051
        if basis.length > 0.05 and e.z + bend.normalized().z * across < minimum:
            up = basis.normalized()
            flat = axis.cross(up)
            if flat.dot(hint) < 0:
                flat.negate()
            k = np.clip((minimum - e.z) / (across * up.z), -1.0, 1.0)
            bend = up * k + flat * math.sqrt(max(0, 1 - k * k))
    a.aim(*keys[:2], axis * along + bend.normalized() * across, w)
    a.aim(*keys[1:], goal - a.j(keys[1]), w)


class Servo:
    """Reset the six arm joints, apply stride or goal IK, and preserve hand roll."""

    def __init__(self, a):
        self.a = a
        self.palms = {}
        side = (a.j("UpperArm_R") - a.j("UpperArm_L")).normalized()
        for suffix, dir, marker in [("_L", -1, "ColdHandTarget"), ("_R", 1, "GripTarget_R")]:
            h = "Hand" + suffix
            fingers = a.j(marker) - a.j(h)
            self.palms[suffix] = (
                look(fingers, -side * dir).inverted() @ a.bones[h].matrix.to_quaternion(),
                fingers.length * 0.72,
            )

    def wrist(self, suffix, fingers, palmdir, weight=1.0):
        a = self.a
        key = "Hand" + suffix
        pose = look(fingers, palmdir) @ self.palms[suffix][0]
        if weight < 1:
            pose = a.bones[key].matrix.to_quaternion().slerp(pose, weight)
        a.bones[key].matrix = Matrix.Translation(a.j(key)) @ pose.to_matrix().to_4x4()
        bpy.context.view_layer.update()

    def apply(
        self,
        phase,
        kind="idle",
        gesture=0.0,
        spread=0.34,
        reachat=None,
    ):
        a = self.a
        h = a.h
        for k in [k + s for k in A for s in ("_L", "_R")]:
            a.bones[k].matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        slope = (a.j("UpperArm_R") - a.j("UpperArm_L")).normalized()
        front = a.forward
        right = UP.cross(front)
        if right.dot(slope) < 0:
            right.negate()
        self.right = right
        self.load = (
            kind in ("load", "trolley", "delivery") or kind in ("pickup", "lift") and a.case in (1, 2, 4)
        )
        self.kind = kind
        chest = a.j("Chest")
        t = getattr(a, "moment", 0.68)
        lift = kind == "lift"
        self.reach = (
            (1.0 - smooth((t - 0.68) / 0.40) if lift else smooth((t - 0.29) / 0.39))
            if reachat is not None
            else 0.0
        )
        ready = 1.0 if lift else smooth(t / 0.29)
        self.steady = ready
        self.lean = 0
        self.targets = []
        if reachat is not None:
            drop = a.j("UpperArm_R").z - reachat.z
            lean = (
                np.clip(
                    98.0 * (drop - 0.242) + 85.0 * (-reachat.y - 0.445) - (6.0 if a.case == 4 else 0.0),
                    0,
                    38.0,
                )
                * self.reach
            )
            self.lean = lean
            if lean > 0:
                pitch = Quaternion(UP.cross(front), math.radians(lean))
                rotate(a.rig, "Hips", pitch)
                for side in ("_L", "_R"):
                    rotate(a.rig, "Thigh" + side, pitch.inverted())
        surface = reachat.z - [0.053, 0.026, 0.165, 0.017, 0.008][a.case] if reachat is not None else None
        for suffix, sign in [("_L", -1), ("_R", 1)]:
            out = right * sign
            arm, elbow, hand = [k + suffix for k in A]
            t = math.sin(phase) * sign
            lead = sign > 0 or self.load
            load = kind in ("carry", "pickup", "load", "lift", "delivery", "trolley") and lead
            g = gesture if sign < 0 else 0.0
            blend = ready
            if lift and not lead:
                blend = smooth((1.08 - getattr(a, "moment", 0.68)) / 0.24)
            if (not load and reachat is None) or blend < 1:
                a.aim(arm, elbow, -UP + out * spread + front * (0.52 * g + 0.38 * t), 1)
                a.aim(elbow, hand, -UP * (1.0 - g) + front * (0.15 + 0.95 * g + 0.30 * t) + out * 0.022, 1)
                if reachat is None or blend < 0.0001:
                    continue
            ready_point = chest + front * 0.212 + out * h * 0.18 - UP * 0.014
            if reachat is not None:
                ready_point.z = max(ready_point.z, reachat.z + 0.104)
            rim = surface
            pole = out * 0.94 - UP + front * 0.29
            if reachat is not None:
                if lift and lead:
                    rim -= 0.018 * (1.0 - self.reach) ** 2
                approach = (
                    self.reach if not lift or lead else smooth((0.85 - getattr(a, "moment", 0.68)) / 0.17)
                )
                if not lift or not lead:
                    pole = (out * 1.5 - UP * 0.92 - front * 0.78).lerp(pole, approach)
                    rim -= 0.35 * (1.0 - smooth(approach * 2.0))

            def put(target, fingers, normal):
                final = look(fingers, normal)
                if blend < 1.0:
                    original = a.bones[hand].matrix.to_quaternion() @ self.palms[suffix][0].inverted()
                    q = original.slerp(final, blend)
                    old = a.j(hand) + (original @ UP) * self.palms[suffix][1]
                    target = old.lerp(target, blend) - front * 0.062 * math.sin(math.pi * blend)
                    fingers = q @ UP
                    normal = q @ Vector((0.0, 1.0, 0.0))
                    for k in (arm, elbow, hand):
                        joint = a.bones[k]
                        joint.rotation_mode = "QUATERNION"
                        joint.rotation_quaternion = joint.matrix_basis.to_quaternion().slerp(
                            Quaternion(), blend
                        )
                    bpy.context.view_layer.update()
                goal = target - fingers * self.palms[suffix][1]
                edge = rim if reachat is not None and blend >= 1 else None
                solve(a, suffix, goal, pole, min(1, blend * 8), shelf=edge)
                self.wrist(suffix, fingers, normal)

            if not lead:
                w = smooth((0.85 - getattr(a, "moment", 0.68)) / 0.17) if lift else self.reach
                fingers = (front * 0.70 + UP * 0.68).lerp(front + right * 0.12 - UP * 0.08, w).normalized()
                target = ready_point.lerp(reachat + out * 0.24 - front * 0.061 + UP * 0.036, w)
                put(target, fingers, (-out).lerp(-UP, w).normalized())
                continue
            if kind == "delivery":
                target = chest + front * h * 0.198 + out * 0.282 + UP * h * 0.003
                fingers = (front - out * 0.22).normalized()
                normal = UP
            elif kind == "trolley":
                target = chest + front * h * 0.213 + out * 0.155 - UP * h * 0.106
                fingers = (front - UP * 0.46).normalized()
                normal = -UP
            elif a.case == 2:
                target = chest + front * h * 0.235 + out * (0.1485 + h * 0.0097) - UP * h * 0.065
                fingers = (front - out * 0.066 - UP * 0.06).normalized()
                normal = -out
            elif a.case in (1, 4):
                target = (
                    chest + front * h * 0.212 + out * (0.109 if a.case == 1 else 0.077) - UP * h * 0.048
                )
                fingers = (front * 0.74 - out * 0.66 - UP * 0.014).normalized()
                normal = UP
            elif a.case == 0:
                target = chest + front * h * 0.213 + out * 0.188 - UP * h * 0.044
                fingers = (front - out * 0.063 + UP * 0.16).normalized()
                normal = -out
            else:
                target = chest + front * h * 0.213 + out * 0.185 - UP * h * 0.059
                fingers = (front * 0.68 - out * 0.72 + UP * 0.057).normalized()
                normal = UP
            if reachat is not None:
                if a.case == 2:
                    span = 0.1485 + h * 0.0097
                    dy = -0.012
                elif a.case == 1:
                    span = 0.171
                    dy = 0.066
                elif a.case == 4:
                    span = 0.071
                    dy = 0.037 + np.clip((h - 1.70) * 0.05, 0.0, 0.006)
                else:
                    span = 0.057 if a.case == 0 else 0.026
                    dy = 0.03 if a.case == 0 else 0.065
                pickup = reachat + out * span + UP * dy - front * (0.031 if a.case == 0 else 0.011)
                near = (
                    front - out * (0.32 if a.case == 3 else 0.045) - UP * (0.75 if a.case != 2 else 0.19)
                ).normalized()
                if a.case == 4:
                    near = (front * 0.88 - out * 0.38 - UP * 0.36).normalized()
                if lift:
                    high = surface + [0.122, 0.101, 0.195, 0.087, 0.1][a.case]
                    target.z = max(target.z, high)
                if not lift:
                    target = ready_point
                    fingers = (front * 0.70 + UP * 0.68).normalized()
                    normal = -out
                r = self.reach
                arc = math.sin(r * math.pi)
                target = target.lerp(pickup, r) + UP * arc * (0.056 if lift else 0.048)
                if not lift and a.case == 3:
                    target += out * arc * 0.036
                if lift and a.case in (1, 4):
                    target += out * arc * (0.053 if a.case == 1 else 0.06)
                fingers = fingers.lerp(near, r).normalized()
                if a.case == 4:
                    normal = normal.lerp(-UP, r) - out * arc
                else:
                    normal = normal.lerp(-out, r)
                normal.normalize()
            put(target, fingers, normal)
            self.targets.append(target)


def spread(a):
    return {
        "Evelyn": 0.55,
        "Sofia": 0.38,
        "Amara": 0.39,
        "Daniel": 0.33,
        "Ethan": 0.31,
        "Marcus": 0.34,
        "Olivia": 0.31,
        "Noah": 0.47,
    }.get(a.name, 0.39)


ARMS = [s + c for s in ("UpperArm", "Forearm", "Hand") for c in ("_L", "_R")]
MOBILES = [name for name, (age, h) in CAST.items() if age >= 6]
PICKUPS = [
    [(0.435, 1.22), (0.428, 0.83)],
    [(0.461, 0.994), (0.452, 1.228)],
    [(0.439, 1.105), (0.422, 1.105)],
    [(0.452, 0.996), (0.44, 0.993)],
    [(0.434, 1.025), (0.452, 0.976)],
]
for seq, delta in zip(PICKUPS, (0.053, 0.026, 0.165, 0.017, 0.008)):
    seq.append((0.462, 0.943 + delta))
STYLES = {-1: None, 0: None, 1: None, 2: "Work", 3: "Work", 4: "Cold"}


class Stage(Worker):
    """One actor, reusing its native clips, actual textures and clearance helpers."""

    def __init__(self, name, level=0):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.name, self.h, self.level = name, CAST[name][1], level
        self.rig, self.parts = load(DEFAULT_OUTPUT / (name + ".fbx"))
        self.gear = wear(self.rig, WARDROBE, name)
        self.body = self.parts["Body_LOD" + str(level)]
        for p in self.parts.values():
            p.hide_render = p != self.body
        self.bones = self.rig.pose.bones
        self.forward = self.j("AssessmentTarget") - self.j("Head")
        self.forward.z = 0
        self.forward.normalize()
        self.solver = Servo(self)
        self.shapes = {}
        self.sets = {}
        self.drivers = {}
        self.actions = {}

    def outfit(self, case, style="standard", clip="auto"):
        self.case = case
        self.style = STYLES[case] if style == "standard" else style
        self.clip = (
            {
                0: "CafeNeutral",
                1: "MealIdle",
                2: "RoadNeutral",
                3: "WorkshopNeutral",
                4: "TrailNeutral",
                -1: None,
            }[case]
            if clip == "auto"
            else clip
        )
        if self.clip:
            src = {"MealIdle": "DiningMan", "WorkshopNeutral": "PracticeWorkshopMan"}.get(
                self.clip, "PracticeWoman"
            )
            if src not in self.drivers:
                actions = set(bpy.data.actions)
                driver, hidden = load(REFERENCE.parent / (src + ".fbx"), True)
                for p in hidden.values():
                    p.hide_render = True
                self.drivers[src] = driver
                for action in set(bpy.data.actions) - actions:
                    self.actions[action.name.split("|")[-1]] = action
            self.driver = self.drivers[src]
        self.uniform = self.gear[self.style + "_LOD" + str(self.level)] if self.style else None
        for p in self.gear.values():
            p.hide_render = p != self.uniform
        if self.style not in self.sets:
            self.sets[self.style] = self.make_regions()
        self.indices, self.regions = self.sets[self.style]

    def visible(self, obj):
        mesh = obj.data
        tri = np.array([tuple(t.vertices) for t in mesh.loop_triangles], dtype=np.int64)
        if obj == self.body and self.style in ("Work", "Cold"):
            loops = np.asarray([t.loops[:] for t in mesh.loop_triangles])
            mask = texcoords(mesh.uv_layers["WardrobeMask"])[loops, int(self.style == "Cold")]
            tri = tri[mask.mean(1) < 0.5]
        return tri

    def make_regions(self):
        """Combine only visible surfaces, with the per-outfit UV3 mask and independent torso and distal-arm triangles."""
        packs = defaultdict(list)
        base = 0
        for obj in (self.body, self.uniform):
            if not obj:
                continue
            tri = self.visible(obj)
            names = [g.name for g in obj.vertex_groups]
            weights = np.zeros((len(obj.data.vertices), 5))
            groups = [
                ("Hips", "Spine", "Chest", "Neck"),
                ("Forearm_L", "Hand_L"),
                ("Forearm_R", "Hand_R"),
                ("UpperArm_L",),
                ("UpperArm_R",),
            ]
            ids = {name: i for i, keys in enumerate(groups) for name in keys}
            for v in obj.data.vertices:
                for group in v.groups:
                    if names[group.group] in ids:
                        weights[v.index, ids[names[group.group]]] += group.weight
            for i, part in enumerate(("Torso", "Arm_L", "Arm_R", "UpperArm_L", "UpperArm_R")):
                if part == "Torso" and obj == self.uniform and self.style == "Work":
                    active = np.ones(len(tri), dtype=bool)
                else:
                    active = weights[tri, i].min(axis=1) > (0.63 if i == 0 else 0.48)
                packs[part].append(tri[active] + base)
            packs["Visible"].append(tri + base)
            for key in ("_L", "_R"):
                arm = weights[:, 1 + (key == "_R")] + weights[:, 3 + (key == "_R")]
                packs["Reach" + key].append(tri[arm[tri].min(1) > 0.55] + base)
            base += len(obj.data.vertices)
        ids = {key: np.concatenate(value) for key, value in packs.items()}
        return ids, {key: Patch(value) for key, value in ids.items()}

    def geometry(self):
        deps = bpy.context.evaluated_depsgraph_get()
        return np.concatenate([coords(o.evaluated_get(deps).data) for o in (self.body, self.uniform) if o])

    def pose_source(self, frame):
        if self.clip is None:
            apply(self.rig, {})
            return self.rig
        if (self.clip, frame) not in self.shapes:
            setup(self.driver, self.actions[self.clip], frame)
            self.shapes[self.clip, frame] = read(self.driver)
        apply(self.driver, self.shapes[self.clip, frame])
        return self.driver

    def animate(
        self,
        kind="idle",
        frame=1,
        swing=0.0,
        gesture=0.0,
        axis=-1,
        correct=True,
        spread=0.34,
        station=0,
        post=None,
    ):
        stage = self.pose_source(frame)
        reachat = None
        if kind in ("pickup", "lift"):
            distance, height = PICKUPS[self.case][station]
            reachat = Vector((0.0, -distance, height))
        p = math.asin(swing)
        if kind != "raw":
            carry = kind in ("carry", "load", "lift", "trolley", "delivery")
            support = (
                kind in ("load", "trolley", "delivery") or reachat is not None and self.case in (1, 2, 4)
            )
            walker(stage, p, carry, support, gesture, reachat, axis)
        if stage != self.rig:
            apply(self.rig, read(stage))
        if correct and kind != "raw":
            self.solver.apply(p, kind, gesture, spread, reachat)
        if post:
            post(self)
        clear_torso(self.rig, self.h, self.style, False)
        bpy.context.view_layer.update()

    def contacts(self, p=None):
        """A distal sleeve or hand overlapping the visible torso is a contact.

        Exclude the contiguous shoulder seam. A count of intersecting triangles
        cannot be interpreted as a depth in millimetres.
        """
        if p is None:
            p = self.geometry()
        torso = self.regions["Torso"](p)
        return tuple(len(self.regions["Arm_" + side](p).overlap(torso)) for side in ("L", "R"))

    def palms(self):
        return [
            self.j("Hand_" + s).lerp(self.j(k), 0.72)
            for s, k in (("L", "ColdHandTarget"), ("R", "GripTarget_R"))
        ]

    def grip(self, both):
        l, r = self.palms()
        return (l + r) * 0.5 + UP * 0.045 if both else r

    def draw(
        self, stem, scale=1.24, view=(0.42, -1.0, 0.13), width=640, height=740, quality=4, centre=None
    ):
        mat = material(self.body, DEFAULT_OUTPUT / (self.name + "_Atlas.png"))
        outfit_visibility(mat, self.style)
        if self.uniform:
            cloth = material(self.uniform, WARDROBE / "Gear_Atlas.png")
            bsdf = next(n for n in cloth.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            for name, value in [("Roughness", 0.71), ("Specular IOR Level", 0.16)]:
                inlet = bsdf.inputs[name]
                for link in list(inlet.links):
                    cloth.node_tree.links.remove(link)
                inlet.default_value = value
        scene = studio(quality)
        scene.render.threads = 4
        scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.019, 0.035, 0.044, 1.0)
        focus = centre if centre is not None else self.j("Chest") + F * 0.16 - UP * 0.028
        offset = Vector(view).normalized() * 3.0
        scene.camera.location = focus + offset
        scene.camera.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()
        scene.camera.data.ortho_scale = scale
        scene.render.resolution_x = width
        scene.render.resolution_y = height
        scene.render.filepath = str(NEUTRAL / (stem + ".png"))
        bpy.ops.render.render(write_still=True)


# Lip position in metres relative to the neutral head centre, sampled from LipSwelling weights.
LIPS = {
    "Amara": (0.138, 0.011),
    "Olivia": (0.131, 0.011),
    "Sofia": (0.126, 0.010),
    "Evelyn": (0.127, 0.011),
    "Ethan": (0.131, 0.002),
    "Marcus": (0.135, 0.0),
    "Daniel": (0.127, -0.001),
}


def meal(a, time):
    s = a.solver
    right = s.right
    front = a.forward
    c = a.case
    assert c in (0, 1, 4)
    l, r = a.palms()
    rest = r.copy()
    hold = s.palms["_R"][1]
    a.top = None
    if c == 4:
        amount = smooth(time / 0.6)
        for i, (suffix, palm) in enumerate([("_L", l), ("_R", r)]):
            out = right * (2 * i - 1)
            fingers = (front * 0.74 - out * 0.66 + UP * (0.25 * amount - 0.014)).normalized()
            goal = palm + UP * 0.118 * amount - front * 0.021 * amount - fingers * s.palms[suffix][1]
            solve(a, suffix, goal, out * 0.94 - UP + front * 0.29)
            s.wrist(suffix, fingers, UP)
        a.read = amount
        return
    angle = smooth(time / (0.66 if c == 0 else 0.86))
    bite = smooth((time - 0.46) / 0.42)
    tilt = Quaternion(X, math.radians((-6 if c == 0 else 5) * angle))
    a.bones["Head"].matrix = (
        Matrix.Translation(a.j("Head"))
        @ tilt.to_matrix().to_4x4()
        @ a.rig.data.bones["Head"].matrix_local.to_quaternion().to_matrix().to_4x4()
    )
    bpy.context.view_layer.update()
    lip = tilt @ (F * LIPS[a.name][0] + UP * LIPS[a.name][1]) + a.j("Head")
    a.lip = lip
    if c == 0:
        a.cup = Quaternion(X, math.radians(-13 * angle))
        p = lip + front * 0.065 + right * 0.016 - UP * 0.043
        delta = right * 0.057 + front * 0.021 - UP * 0.005
        target = rest.lerp(p + delta, angle)
        fingers = (front - right * 0.063 + UP * (0.16 + 0.62 * angle)).normalized()
        normal = -right
    else:
        start = smooth(time / 0.135)
        arc = smooth((time - 0.135) / 0.15)
        trans = smooth((time - 0.285) / 0.175)
        turn = smooth(bite / 0.48)
        a.tray = l + right * 0.109 + UP * 0.038
        a.top = a.tray + UP * 0.029
        pivot = lip + front * 0.079 + right * 0.022 - UP * 0.001
        a.top = a.top.lerp(pivot, bite) + (UP * 0.042 + front * 0.030) * math.sin(math.pi * bite)
        target = rest.lerp(a.tray + right * 0.24 - UP * 0.066, start)
        target = target.lerp(a.tray + right * 0.238 + UP * 0.108, arc)
        delta = (right * 0.045 - front * 0.02 + UP * 0.04).lerp(right * 0.073 - front * 0.024, turn)
        target = target.lerp(a.top + delta, trans)
        fingers = (front * 0.74 - right * 0.66 - UP * 0.014).normalized().lerp(front, start)
        fingers = fingers.lerp((front - right * 0.08 + UP * 0.17).normalized(), turn).normalized()
        normal = (UP * math.cos(arc * 2.42) - right * math.sin(arc * 2.42)).lerp(-right, turn).normalized()
    goal = target - fingers * hold
    solve(a, "_R", goal, right * 0.94 - UP + front * 0.29)
    s.wrist("_R", fingers, normal)
    a.meal_target = target
