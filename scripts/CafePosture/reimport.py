"""Verify the café hand on both mesh levels, the equipped waist and the assessment camera."""

import argparse
import sys
from collections import defaultdict

sys.dont_write_bytecode = True

from check import OUT, build
from motion import actor, load_motion, managed, place

# isort: split
import bpy
import numpy as np
from ClinicalFit.offsets import trainer_offset
from kit import TARGET, imported, mesh_data, split, transform, world_points
from mathutils import Vector
from pouch import pose as flap
from probe import ADULTS, Patch, scene
from rig import coords
from survey import injector, prop
from tailor import offset, waist
from verify_clearance import skin
from worker import UP


def marks(a):
    """The actual skin-side references read by RecordingView.Face and VisualCheck."""
    face = a.j("Head").lerp(a.j("AssessmentTarget"), 0.78)
    chest = a.j("Chest").lerp(a.j("ClothingTarget") + (a.j("Neck") - a.j("Chest")) * 0.15, 0.78)
    return face, chest


GUIDED = Vector((-0.20, -1.45, 1.49))
# Seven player origins used in CafeContact. The procedure camera aims at the
# thigh. For this earlier gesture also inspect from the guided assessment eye.
EYES = [
    GUIDED,
    Vector((0, -0.85, 1.65)),
    Vector((0.58, -0.81, 1.65)),
    Vector((1.10, 0, 1.65)),
    Vector((-0.65, -0.85, 1.65)),
    Vector((0.50, -0.45, 1.20)),
    Vector((0.80, -0.70, 1.65)),
]
ARC = [
    Vector((dist * np.sin(np.deg2rad(yaw)), -dist * np.cos(np.deg2rad(yaw)), z))
    for yaw in (-45, -30, -15, 0, 15, 30, 45)
    for z, dist in ((1.65, 0.90), (1.20, 0.90), (1.60, 1.45))
]


def blocked(arm, start, point):
    ray = point - start
    return arm.ray_cast(start, ray.normalized(), ray.length)[0] is not None


class Pack:
    def __init__(self, a):
        self.key = a.name + "_Everyday"
        self.parts, self.refs = split(imported(TARGET / "Pouch.fbx"))
        v, _ = mesh_data(self.parts)
        for obj in self.parts.values():
            obj.hide_render = True
        self.belt = "Belt_" + self.key
        self.active = [*flap(0.0), self.belt]
        self.closed = {k: self.parts[k].matrix_world.copy() for k in self.active}
        hardware, grip = prop("epinephrine")
        seat = injector(self.refs["Socket"], grip)
        self.top = max(v[self.belt][:, 2])
        for obj in hardware.values():
            obj.hide_render = True
            self.top = max(self.top, max(transform(world_points(obj) * 1000, seat)[:, 2]))
        for amount in np.linspace(0, 1, 41):
            for key, part in flap(amount).items():
                self.top = max(self.top, max(transform(v[key], part)[:, 2]))

    def points(self, a):
        ref = self.refs
        base = offset(waist(a.bones), ref[self.key], ref["Axis_" + self.key])
        zip_start, socket = transform(np.array([ref["Zip"], ref["Socket"]]), base) * 0.001
        eye = zip_start - base[:3, 1] * 0.74 + np.array(UP) * 0.36
        return base, Vector(eye), Vector(zip_start), Vector(socket)


class Checks:
    def __init__(self, a, body):
        self.body = body
        torso, hands = skin(body)
        self.torso = Patch(torso[None])
        self.hand = hands[0]
        near = a.body
        a.body = body
        _, self.surface = a.make_regions()
        a.body = near

    def measure(self, graph, pack, origin, pocket, arm_goal, observations):
        points = coords(self.body.evaluated_get(graph).data)
        torso = self.torso(points)
        arm = self.surface["Arm_L"](points)
        distance = 1000 * min(torso.find_nearest(point)[3] for point in points[self.hand])
        other = self.surface["Arm_R"](points)
        cuts = len(arm.overlap(torso))
        opposite = len(arm.overlap(other))
        # A positive interval proves disjoint volumes for the entire distal arm
        # and all sampled pocket shapes, belt, slider and stowed device.
        vertices = points[self.surface["Arm_L"].take]
        clearance = ((vertices * 1000 - origin[:3, 3]) @ origin[:3, 2]).min() - pack.top
        thigh = arm.find_nearest(arm_goal)[3] * 1000.0
        eye, *gear = pocket
        kit = sum(blocked(arm, eye, target) for target in gear)
        centre = sum(blocked(arm, v, q) for v in EYES for q in observations)
        wide = sum(blocked(arm, v, q) for v in ARC for q in observations)
        return [distance, cuts, opposite, clearance, thigh, kit, centre, wide]


def series(poses, after):
    paths = defaultdict(list)
    for i, (sample, _) in enumerate(poses):
        if sample.name in ("hold", "rest", "onset"):
            continue
        paths[sample.name].append(after[i])
    peaks = []
    for label, rows in paths.items():
        x = np.array(rows)
        if label == "loop":
            assert np.max(abs(x[0, :, :3] - x[-1, :, :3])) < 0.00001
        peaks.append(np.linalg.norm(np.diff(x[:, :, :3], axis=0), axis=2).max() * 1000)
        q = x[:, :, 3:]
        q /= np.linalg.norm(q, axis=2, keepdims=True)
        dots = np.abs((q[1:] * q[:-1]).sum(2))
        degrees = 2 * np.rad2deg(np.arccos(np.clip(dots, 0, 1)))
        assert np.max(degrees) < 10.0, (label, np.max(degrees))
    return max(peaks)


def inspect(a, poses, cmd, render):
    before, after = managed(a, poses, cmd)
    peak = series(poses, after)
    levels = [Checks(a, a.parts[f"Body_LOD{k}"]) for k in (0, 1)]
    pack = Pack(a)
    reports = defaultdict(list)
    radius, front = trainer_offset(a.name, a.h, cafe_lead=True)
    graph = bpy.context.evaluated_depsgraph_get()
    for i, (sample, raw) in enumerate(poses):
        if sample.name in ("onset", "rest", "hold"):
            continue
        group = sample.name if sample.name == "loop" else "transition"
        # Baseline was captured immediately after the production ClearTorso.
        if group == "loop":
            place(a, raw, before[i])
            for level in levels:
                points = coords(level.body.evaluated_get(graph).data)
                torso = level.torso(points)
                reports["before"].append(1000 * min(torso.find_nearest(p)[3] for p in points[level.hand]))
        place(a, raw, after[i])
        origin, *pocket = pack.points(a)
        outer = a.j("Thigh_R") - a.j("Thigh_L")
        outer.z = 0
        thigh = (a.j("Thigh_R") + a.j("Shin_R")) * 0.5 + outer.normalized() * radius + a.forward * front
        for level in levels:
            reports[group].append(level.measure(graph, pack, origin, pocket, thigh, marks(a)))
    old = np.array(reports["before"])
    live = np.array(reports["loop"])
    travel = np.array(reports["transition"])
    results = np.vstack([live, travel])
    bounds = lambda v: "–".join(f"{x:.2f}" for x in (v.min(), v.max()))
    print(
        a.name,
        "mm",
        bounds(old),
        "=>",
        bounds(live[:, 0]),
        "transition",
        bounds(travel[:, 0]),
        "cloth",
        results[:, 1].sum(),
        "arms",
        results[:, 2].sum(),
        "pack",
        round(results[:, 3].min(), 1),
        "site",
        round(results[:, 4].min(), 1),
        "kit / front / wide",
        results[:, 5:].sum(0),
        "loop wide",
        live[:, 7].sum(),
        "step mm",
        round(peak, 1),
        flush=True,
    )
    np.savez(OUT / (a.name + ".npz"), before=old, loop=live, transition=travel, solved=after)
    if render and a.name in ("Amara", "Marcus", "Evelyn"):
        from proof import render_pair

        render_pair(a, pack, poses, before, after, GUIDED, marks)
    return live, travel, peak


def main(render, dense=False):
    command = build()
    source, takes = scene(0)
    poses = None
    loops = []
    transitions = []
    peaks = []
    for name in ADULTS:
        a = actor(name)
        if poses is None:
            poses = load_motion(source, takes, dense)
        live, travel, peak = inspect(a, poses, command, render)
        loops.append(live)
        transitions.append(travel)
        peaks.append(peak)
    live = np.vstack(loops)
    travel = np.vstack(transitions)
    combined = np.vstack([live, travel])
    assert 1.0 < live[:, 0].min() and live[:, 0].max() < 9.0
    assert np.all(combined[:, 1:3] == 0)
    assert np.all(combined[:, 3:5] > 70)
    assert np.all(combined[:, 5:7] == 0)
    assert np.all(combined[:, 7] == 0)
    assert max(peaks) < 35.0
    print(
        "PASS",
        len(ADULTS) * len(poses),
        "managed poses in both parities,",
        len(combined),
        "geometry poses,",
        len(combined) * len(EYES) * 2,
        "primary rays,",
        len(combined) * len(ARC) * 2,
        "additional rays.",
    )
    if render:
        from proof import panel

        panel()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--render", action="store_true")
    parser.add_argument("--dense", action="store_true", help="Check 120 Hz and intermediate clip speed")
    main(**vars(parser.parse_args()))
