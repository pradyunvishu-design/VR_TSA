"""Measure ordinary step contacts on reimported bodies and the original driver poses."""

import argparse
import subprocess
import sys
from dataclasses import dataclass

sys.dont_write_bytecode = True
from check import OUT, ROOT, build, qa

sys.path[0:0] = [str(ROOT / "scripts" / name) for name in ("NeutralFit", "CastPipeline")]
import bpy
import numpy as np
from rig import BONES
from venue_pose import (
    CAST,
    DEFAULT_OUTPUT,
    REFERENCE,
    WARDROBE,
    coords,
    load,
    setup,
    wear,
)

JOINTS = BONES + ["Root", "AssessmentTarget", "ColdHandTarget", "GripTarget_R"]
STEPS = OUT.parent / "steps.tsv"


def capture(stream, name, model):
    for b in model.pose.bones:
        if b.name not in JOINTS:
            continue
        q = b.matrix.to_quaternion()
        values = (*np.array(b.head)[[0, 2, 1]], -q.x, -q.z, -q.y, q.w)
        print(name, b.name, b.parent.name if b.parent else "floor", *values, file=stream, sep="\t")


def import_rigs(steps_only):
    with (OUT / "rig.tsv").open("w") as stream:
        for name in CAST:
            bpy.ops.wm.read_factory_settings(use_empty=True)
            model, parts = load(DEFAULT_OUTPUT / (name + ".fbx"))
            capture(stream, name, model)
            bones = model.pose.bones
            if name == "Isla":
                assert bones["Head"].head.z < 0.22 and bones["Head"].head.y > bones["Hips"].head.y
                continue
            if steps_only:
                continue
            gear = wear(model, WARDROBE, name)
            data = {}
            for side in "LR":
                ankle = bones["Foot_" + side]
                q = ankle.matrix.to_quaternion()
                data[side] = np.array([-q.x, -q.z, -q.y, q.w])
                data["height" + side] = ankle.head.z
                for n, obj in dict(parts, **gear).items():
                    xyz = coords(obj.data)
                    if xyz[:, 2].min() > 0.03:
                        continue
                    pick = (xyz[:, 2] < 0.034) & (xyz[:, 0] * (-1 if side == "L" else 1) > 0)
                    vertices = xyz[pick][:, [0, 2, 1]] - np.array(ankle.head)[[0, 2, 1]]
                    group = obj.vertex_groups["Foot_" + side].index
                    weights = np.array(
                        [
                            sum(g.weight for g in obj.data.vertices[i].groups if g.group == group)
                            for i in np.flatnonzero(pick)
                        ]
                    )
                    assert weights[vertices[:, 1] + ankle.head.z < 0.008].min() > 0.999, (name, n, side)
                    data[n + side] = vertices
            np.savez(OUT / (name + ".npz"), **data)
        for name in (
            ("PracticeBoy",)
            if steps_only
            else ("PracticeWoman", "DiningMan", "PracticeWorkshopMan", "PracticeBoy", "PracticeGirl")
        ):
            bpy.ops.wm.read_factory_settings(use_empty=True)
            model, _ = load(REFERENCE.parent / (name + ".fbx"), True)
            capture(stream, name, model)
            if name == "PracticeWoman":
                clip = next(a for a in bpy.data.actions if a.name.split("|")[-1] == "CafeNeutral")
                assert clip.frame_range[:] == (1, 112)
                for i in range(1, 113):
                    setup(model, clip, i)
                    capture(stream, "driver_" + str(i), model)


@dataclass(frozen=True)
class Visit:
    actor: str
    source: str
    route: str
    speed: float
    outfit: str
    fps: int
    mirror: bool = False

    def file(self, mode):
        return OUT / f"{mode}-{self.actor}-{self.source}-{self.route}-{self.fps}-{int(self.mirror)}.bin"

    def row(self, mode):
        return "\t".join(
            map(
                str,
                [
                    self.actor,
                    CAST[self.actor][1],
                    self.source,
                    self.route,
                    self.fps,
                    self.speed,
                    self.file(mode).name,
                    mode,
                    self.outfit,
                    "mirror" if self.mirror else "regular",
                ],
            )
        )


def cases(fps, steps_only, mirror):
    for name, (age, _) in CAST.items():
        if name == "Isla":
            continue
        cases = [("PracticeBoy", "flat", 0.91, "Cold"), ("PracticeBoy", "turn", 1.39, "Cold")]
        if not steps_only:
            cases.extend(
                [
                    ("PracticeWoman", "flat", 1.18, "Everyday"),
                    ("PracticeWoman", "turn", 1.18, "Everyday"),
                    ("PracticeGirl", "flat", 0.79, "Everyday"),
                ]
            )
            if age >= 18:
                cases.extend(
                    [
                        ("Gallery", "flat", 1.02, "Everyday"),
                        ("Gallery", "gallery", 0, "Everyday"),
                        ("PracticeWorkshopMan", "flat", 0.83, "Work"),
                        ("PracticeWoman", "counter", 1.18, "Everyday"),
                        ("DiningMan", "flat", 1.57, "Everyday"),
                    ]
                )
        for args in cases:
            yield Visit(name, *args, fps, mirror)


def run(cmd, visits, steps_only):
    modes = ["after"] if steps_only else ["before", "after"]
    (OUT / "cases.tsv").write_text("".join(v.row(m) + "\n" for v in visits for m in modes))
    subprocess.run(cmd, cwd=OUT, env=qa.environment(), check=True)
    if visits[0].fps == 60 and not visits[0].mirror:
        STEPS.write_bytes((OUT / "steps.tsv").read_bytes())
        print("PASS", len(STEPS.read_text().splitlines()) - 1, "60 Hz contacts")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--steps", action="store_true")
    p.add_argument("--dense", action="store_true")
    p.add_argument("--render", action="store_true")
    args = p.parse_args()
    cmd = build()
    import_rigs(args.steps)
    if not args.steps:
        from calibrate import verify

        verify(CAST)
    runs = [(60, False)]
    if args.dense and not args.steps:
        runs.extend([(12, False), (24, False), (30, False), (60, True), (90, False), (120, False)])
    total, contacts = 0, 0
    for rate, mirror in runs:
        visits = list(cases(rate, args.steps, mirror))
        run(cmd, visits, args.steps)
        if not args.steps:
            from footstep import verify as verify_steps
            from sole_metrics import inspect

            total += inspect(visits)
            contacts += verify_steps(visits)
            if args.render and rate == 60 and not mirror:
                from proof import render

                render(visits)
    if total:
        print("PASS", total, "sole frames on two mesh levels and", contacts, "step requests")
