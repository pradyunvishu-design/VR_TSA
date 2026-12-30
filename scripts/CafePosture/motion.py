"""Replay the actual imported driver and exchange arm transforms with Checks.cs."""

import sys
from dataclasses import dataclass

sys.dont_write_bytecode = True
from check import ROOT, run

sys.path[0:0] = [str(ROOT / "scripts" / s) for s in ("NeutralFit", "SurveyFit", "PersonalKit")]
import bpy
import numpy as np
from mathutils import Quaternion, Vector
from probe import load
from venue_pose import Stage, apply, clear_torso, read, setup

KEYS = (
    "Hips",
    "Chest",
    "Neck",
    "Head",
    "UpperArm_L",
    "Forearm_L",
    "Hand_L",
    "ColdHandTarget",
    "UpperArm_R",
    "Forearm_R",
    "Hand_R",
    "GripTarget_R",
)
FPS = 30
MAP = np.eye(3)[[0, 2, 1]]


@dataclass
class Sample:
    name: str
    beat: str
    seconds: float
    frame: float
    previous: tuple | None = None


def frames(takes, dense=False):
    """Use the incoming pose clock and the outgoing clip rate from CasePatientAnimation."""
    assert takes == {
        "onset": ("CafeOnset", 32),
        "distress": ("CafeDistress", 83),
        "relief": ("CafeRelief", 60),
        "monitor": ("CafeMonitor", 58),
    }
    fps = 120 if dense else 60
    speeds = (1.0, 1.175, 1.35) if dense else (1.0, 1.35)
    for frame in range(33):
        yield Sample("onset", "Onset", frame / FPS, frame)
    for speed in speeds:
        for step in range(3 * fps // 5 + 1):
            t = step / fps
            yield Sample(
                "entry" + str(speed), "Distress", t * speed, t * FPS * speed, ("Onset", 32, t / 0.16)
            )
    # Continue into another cycle without restarting the blend. Include the seam.
    for frame in np.arange(0, 83 + FPS / fps, FPS / fps):
        yield Sample("loop", "Distress", (83 + frame) / FPS, frame % 83)
    for frame in (0, 16, 35, 55):
        for speed in speeds:
            for _ in range(2):
                yield Sample("hold", "Distress", (83 + frame) / FPS, frame)
            for step in range(fps // 2 + 1):
                t = step / fps
                yield Sample(
                    f"release{frame}.{speed}",
                    "Relief",
                    t,
                    t * FPS,
                    ("Distress", (frame + t * speed * FPS) % 83, t / 0.16),
                )
    yield Sample("rest", "Relief", 60 / FPS, 60)
    yield Sample("rest", "Monitor", 0, 0)


def load_motion(source, takes, dense=False):
    driver, hidden = load(source, True)
    for part in hidden.values():
        part.hide_render = True
    clips = {c.name.split("|")[-1]: c for c in bpy.data.actions}
    assert bpy.context.scene.render.fps == FPS
    for key, length in (("CafeOnset", 32), ("CafeDistress", 83), ("CafeRelief", 60)):
        assert np.allclose(clips[key].frame_range[:], (1, length + 1))
    samples = list(frames(takes, dense))

    def take(label, f):
        # Blender offsets the imported source key at time 0 to frame 1.
        setup(driver, clips["Cafe" + label], f + 1)
        return read(driver)

    def mix(sample):
        current = take(sample.beat, sample.frame)
        if sample.previous and sample.previous[2] < 1:
            previous, tick, w = sample.previous
            for k, (q, p) in take(previous, tick).items():
                rot, xyz = current[k]
                current[k] = (q.slerp(rot, w), p.lerp(xyz, w))
        return current

    return [(sample, mix(sample)) for sample in samples]


def packet(a, poses):
    def row(beat, seconds):
        values = []
        for name in KEYS:
            bone = a.bones[name]
            rest = bone.bone.matrix_local.to_quaternion()
            delta = bone.matrix.to_quaternion() @ rest.inverted()
            values.extend(np.array(bone.head) @ MAP)
            values.extend((-delta.x, -delta.z, -delta.y, delta.w))
        return f"{beat} {seconds} " + " ".join(f"{v:.9g}" for v in values)

    apply(a.rig, {})
    rows = [f"{a.name} {a.h}", row("Bind", 0)]
    for sample, raw in poses:
        apply(a.rig, raw)
        rows.append(row(sample.beat, sample.seconds))
    return "\n".join(rows) + "\n"


def managed(a, poses, command):
    reply = run(command, packet(a, poses))
    traces = np.fromstring(reply, sep=" ").reshape(len(poses), 3, 4, 7)
    assert np.isfinite(traces).all()
    before, after, mirrored = traces.transpose(1, 0, 2, 3)
    assert np.max(abs(after[:, :, :3] - mirrored[:, :, :3])) < 0.00001
    assert np.max(abs(1 - abs((after[:, :, 3:] * mirrored[:, :, 3:]).sum(2)))) < 0.0001
    for i, (sample, _) in enumerate(poses):
        if sample.name in ("onset", "rest") or sample.name.startswith("release") and sample.seconds >= 0.4:
            assert np.array_equal(before[i], after[i])
        if sample.name == "hold" and poses[i - 1][0].name == "hold":
            assert np.array_equal(after[i], after[i - 1])
        if sample.name.startswith("entry") and sample.seconds == 0:
            assert np.allclose(after[i, :, :3], after[32, :, :3], atol=0.00001)
        if sample.name.startswith("release") and sample.seconds == 0:
            assert np.allclose(after[i, :, :3], after[i - 1, :, :3], atol=0.00001)
    return before, after


def place(a, raw, pose):
    apply(a.rig, raw)
    clear_torso(a.rig, a.h, None)
    for key, (x, y, z, i, j, k, w) in zip(KEYS[4:7], pose[:3], strict=True):
        bone = a.bones[key]
        rotation = Quaternion((w, -i, -k, -j)).normalized() @ bone.bone.matrix_local.to_quaternion()
        frame = rotation.to_matrix().to_4x4()
        frame.translation = Vector((x, z, y))
        bone.matrix = frame
        bpy.context.view_layer.update()
    actual = np.array([a.j(k) for k in KEYS[4:8]]) @ MAP
    assert np.max(abs(actual - pose[:, :3])) < 0.00002, (a.name, actual, pose)


def actor(name):
    a = Stage(name)
    a.outfit(0, style=None, clip=None)
    return a
