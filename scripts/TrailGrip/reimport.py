"""Replay compiled desktop treatment transforms against the cast, winter layers and FieldKit FBXs."""

import argparse
import itertools
import math
import subprocess
import sys
from contextlib import contextmanager

sys.dont_write_bytecode = True
from check import OUT, ROOT, SCRIPTS, compile_positions, qa

sys.path[0:0] = [str(ROOT / "scripts" / name) for name in ("SurveyFit", "NeutralFit")]
from probe import ADULTS, Patch, load, pose, scene

# isort: split
import bpy
import numpy as np
import venue_pose
from instruments import material, transform
from mathutils import Matrix
from measure import tree
from review import clear_torso, clinical_reach
from rig import coords
from venue_pose import F, Stage
from worker import KIT, UP, basis

venue_pose.NEUTRAL = OUT
NAMES = ("UpperArm_L", "UpperArm_R", "Neck", "ClothingTarget", "Hand_L", "ColdHandTarget")
AXIS = basis(UP, F)
# A neutral person faces -Z in Unity. Blender's spatial axes are XZY.
assert np.allclose(AXIS, np.eye(3)[[0, 2, 1]])


@contextmanager
def managed():
    """Stream real socket samples through the two compiled Unity partials and care fixture."""
    with subprocess.Popen(
        [*compile_positions(), "--poses"],
        cwd=qa.WORK,
        env=qa.environment(),
        text=True,
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
    ) as process:

        def query(actor, *details):
            world = np.array([actor.j(k) for k in NAMES]) @ AXIS
            packet = [actor.name, *world.flatten(), *details]
            print(*packet, file=process.stdin, flush=True)
            line = process.stdout.readline()
            if not line:
                raise RuntimeError("Missing pose from managed fixture")
            data = np.fromstring(line, sep=" ").reshape(-1, 3)
            assert np.isfinite(data).all()
            return data @ AXIS

        try:
            yield query
        finally:
            process.stdin.close()
            assert process.wait(timeout=10) == 0


class Pack:
    def __init__(self, name):
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(KIT / (name + ".fbx")), use_anim=False)
        items = {o.name.split(".")[0]: o for o in set(bpy.context.scene.objects) - before}
        assert [k for k, o in items.items() if o.type == "MESH"] == ["Body"]
        points = {k: np.array(o.matrix_world.translation) for k, o in items.items()}
        origin = points["Origin"]
        axes = np.column_stack([points[k] - origin for k in ("Right", "Up", "Forward")])
        local = np.linalg.inv(transform(axes, origin))
        contact = (local @ np.r_[points["Contact"], 1.0])[:3]
        grip = (local @ np.r_[points["Grip"], 1.0])[:3]
        # Follow the marker basis, X tilt and original grip in FieldInstrument.SetHeld.
        held = np.asarray(Matrix.Rotation(-math.pi / 2 if name == "protect" else 0, 3, "X"))
        self.tip = held @ (contact - grip)
        expected = (0, 0.04, 0.021) if name == "protect" else (0, -0.025, 0.083)
        assert np.allclose(self.tip, expected, atol=1e-5), (name, self.tip)
        obj = self.body = items["Body"]
        self.local = transform(held, -held @ contact) @ local @ np.asarray(obj.matrix_world)
        self.vertices = coords(obj.data) @ self.local[:3, :3].T + self.local[:3, 3]
        self.faces = [t.vertices[:] for t in obj.data.loop_triangles]
        obj.parent = None
        obj.hide_render = True
        obj.data.materials.clear()
        obj.data.materials.append(material())

    def place(self, point):
        self.body.matrix_world = Matrix(transform(AXIS, point) @ self.local)
        self.body.hide_render = False
        bpy.context.view_layer.update()

    def touches(self, obstacles, point, axes=AXIS.T):
        device = tree((self.vertices @ axes + point).tolist(), self.faces)
        return any(device.overlap(target) for target in obstacles)


class Trail:
    def __init__(self, name, level=0):
        source, self.takes = scene(4)
        self.actor = Stage(name, level)
        self.actor.outfit(4, clip=None)
        assert np.allclose(self.actor.forward, F, atol=0.0001)
        self.driver, hidden = load(source, True)
        for obj in hidden.values():
            obj.hide_render = True
        self.clips = {a.name.split("|")[-1]: a for a in bpy.data.actions}
        other, self.layers = load(KIT.parent / "FieldCareArt" / ("Trail_" + name + ".fbx"))
        self.indices = {}
        for k, obj in self.layers.items():
            obj.parent = self.actor.rig
            next(m for m in obj.modifiers if m.type == "ARMATURE").object = self.actor.rig
            obj.hide_render = True
            obj.data.materials.clear()
            obj.data.materials.append(material())
            self.indices[k] = Patch(np.array([t.vertices[:] for t in obj.data.loop_triangles]))
        bpy.data.objects.remove(other, do_unlink=True)
        self.packs = {k: Pack(k) for k in ("shelter", "protect")}

    def sample(self, key, take, tick, query):
        actor = self.actor
        drape = key == "shelter"
        pose(actor.rig, self.driver, self.clips[self.takes[take][0]], tick)
        w = 1.0 if drape else max(0.54, 1.0 - tick * 1.45 / 30) if take == "careReaction" else 0.54
        clinical_reach(actor.rig, 4, w * w * (3 - 2 * w))
        clear_torso(actor.rig, actor.h, actor.style)
        for k, obj in self.layers.items():
            obj.hide_render = drape or k == "Dressing"
        for pack in self.packs.values():
            pack.body.hide_render = True
        bpy.context.view_layer.update()
        graph = bpy.context.evaluated_depsgraph_get()
        obstacles = [actor.regions["Visible"](actor.geometry())]
        for k, obj in self.layers.items():
            if not obj.hide_render:
                obstacles.append(self.indices[k](coords(obj.evaluated_get(graph).data)))
        site = np.asarray(actor.j("ClothingTarget" if drape else "ColdHandTarget"))
        coat, hand = query(actor)
        return site, site + (coat if drape else hand), obstacles


def endpoints(model, query, step, following):
    rows = []
    for key, take in [("shelter", "distress"), ("protect", "distress"), ("protect", "careReaction")]:
        last = model.takes[take][1]
        tracked = None
        for tick in sorted(set(range(0, last + 1, step)) | {last, 35}):
            site, goal, obstacles = model.sample(key, take, tick, query)
            pack = model.packs[key]
            old = pack.touches(obstacles, site)
            hit = pack.touches(obstacles, goal)
            if step == 1:
                # Use the last Update pose against this tick's LateUpdate
                # skin. A long hold here is a sensitivity test, not an action.
                if tracked is None:
                    tracked = goal
                lagged = pack.touches(obstacles, tracked)
                following.append((take, lagged, np.linalg.norm(tracked - goal) * 1000))
                if lagged:
                    print("LAG", model.actor.name, model.actor.level, key, take, tick, flush=True)
                (tracked,) = query(model.actor, "follow", key, *pack.tip, *(tracked @ AXIS))
            # Bracket the surface using inward translations along the approach.
            gap = (
                0
                if hit
                else next(
                    (
                        mm
                        for mm in (1, 3, 5, 7, 10, 15, 25)
                        if pack.touches(obstacles, goal - np.array(F) * (0.001 * mm))
                    ),
                    99,
                )
            )
            row = (model.actor.name, model.actor.level, key, take, tick, old, hit, gap)
            rows.append(row)
            if hit or gap > 10:
                print("REVIEW", row, flush=True)
    return rows


def paths(model, query, wide=False):
    rows = []
    for key, pack in model.packs.items():
        if wide and key != "shelter":
            continue
        _, goal, obstacles = model.sample(key, "distress", 35, query)
        angles = (-60, -45, -30, 0, 30, 45, 60) if wide else (-45, 0, 45)
        distances = (0.8, 0.9, 1.0, 1.1, 1.2, 1.3) if wide else (0.80, 0.94, 1.08, 1.4)
        target = np.asarray(model.actor.j("ClothingTarget" if key == "shelter" else "ColdHandTarget"))
        for hz, yaw, range_, height in itertools.product((30, 90), angles, distances, (1.20, 1.65)):
            angle = math.radians(yaw)
            eye = (range_ * math.sin(angle), height, -range_ * math.cos(angle))
            route = query(model.actor, key, hz, *eye, *pack.tip).reshape(-1, 4, 3)
            n = sum(pack.touches(obstacles, step[0], step[1:]) for step in route)
            gap = min(np.linalg.norm(step[0] - goal) for step in route)
            # The desktop camera looks straight at the socket. Project every
            # mesh vertex onto that axis, including the short withdrawal.
            origin = np.asarray(eye) @ AXIS
            view = (target - origin) / np.linalg.norm(target - origin)
            depth = (route[:, 0] - origin) @ view + np.min((route[:, 1:] @ view) @ pack.vertices.T, axis=1)
            nearest = float(np.min(depth))
            row = (model.actor.name, key, hz, yaw, range_, height, nearest, len(route), n, round(gap * 1000.0, 2))
            rows.append(row)
            if n or gap > 0.003 or nearest <= 0.05:
                print("PATH", row, flush=True)
    return rows


def run(args):
    motion = (SCRIPTS / "Cast/PulseCastActor.Motion.cs").read_text()
    assert "_ => .54f" in motion and "goalWeight, dt * 1.45f" in motion
    assert (
        '"pressure" or "tourniquet" or "protect" => -90'
        in (SCRIPTS / "FieldKit/FieldInstrument.cs").read_text()
    )
    rows = []
    traces, extra = [], []
    following = []
    with managed() as query:
        for name in ADULTS:
            for level in (0, 1):
                model = Trail(name, level)
                rows.extend(endpoints(model, query, args.step, following))
                if not level and not args.no_paths:
                    traces.extend(paths(model, query))
                    if args.wide:
                        extra.extend(paths(model, query, wide=True))
                print("CHECK", name, level, len(rows), len(traces), flush=True)
    for key in ("shelter", "protect"):
        group = [r for r in rows if r[2] == key]
        print(
            key,
            len(group),
            "overlaps",
            sum(r[-3] for r in group),
            "to",
            sum(r[-2] for r in group),
            "max inward bracket mm",
            max(r[-1] for r in group),
        )
    for take in ("distress", "careReaction"):
        group = [r for r in following if r[0] == take]
        if group:
            print(
                take,
                len(group),
                "moving frames",
                sum(r[1] for r in group),
                "overlaps, max lag mm",
                round(max(r[2] for r in group), 2),
            )
    if traces:
        print(
            len(traces),
            "round trips",
            sum(r[-3] for r in traces),
            "samples",
            sum(r[-2] for r in traces),
            "overlaps, max settle mm",
            max(r[-1] for r in traces),
        )
    assert all(not r[-2] and r[-1] <= 10 for r in rows)
    if extra:
        print("Expanded wrap", len(extra), "round trips", sum(r[-3] for r in extra), "samples",
              sum(r[-2] for r in extra), "overlaps")
    if traces:
        print("Nearest vertex in front of the desktop lens, mm", round(min(r[-4] for r in traces + extra) * 1000, 1))
    assert all(not r[-2] and r[-1] <= 3 and r[-4] > 0.05 for r in traces + extra)
    assert not any(r[1] for r in following)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--step", type=int, default=1)
    p.add_argument("--no-paths", action="store_true")
    p.add_argument("--wide", action="store_true", help="Include the expanded 60-degree folded wrap sweep")
    run(p.parse_args())
