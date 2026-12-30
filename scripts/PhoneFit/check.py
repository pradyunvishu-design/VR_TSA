#!/usr/bin/env python3
"""Sample caller-hand motion on the reimported PULSE meshes."""

import argparse
import json
import math
import re
import sys

sys.dont_write_bytecode = True
from receiver import ROOT, PROFILES, Receiver, STYLES, WORK, pose, region
from venue_pose import Stage, spread
from worker import ADULTS


def check(name, level, full):
    a = Stage(name, level)
    rig = Receiver()
    result = []
    for case, style in STYLES:
        a.outfit(case, style, "Neutral")
        a.animate("idle", spread=spread(a))
        other, head = region(a)
        tests = (
            [(i * 0.02, 0.0, 0.0) for i in range(63)] if full else [(i * 0.1, 0.0, 0.0) for i in range(14)]
        )
        for swing in (-1.0, 1.0):
            tests.extend([(1.24, swing, gesture) for gesture in (0.0, 0.9)])
            if full:
                tests.extend([(i * 0.02, swing, 0.0) for i in range(6, 24)])
                tests.extend([(t, swing, 0.0) for t in (0.52, 0.68, 0.83, 0.94, 1.0, 1.12, 1.19)])
                tests.extend(
                    [
                        (t, 0.65 * swing, 0.0)
                        for t in (0.12, 0.16, 0.2, 0.24, 0.28, 0.32, 0.36, 0.40, 0.44, 1.24)
                    ]
                )
        row = dict(
            name=name,
            level=level,
            style=style,
            samples=len(tests),
            largestGapMM=0.0,
            maxFrontMM=-1000.0,
            issues=[],
            maxAngle=0.0,
        )
        previous = None
        for t, swing, gesture in tests:
            a.animate("idle", swing=swing, gesture=gesture, spread=spread(a), post=lambda a: pose(a, t))
            rig.mount(a)
            counts, gap, front = rig.inspect(a, other, head)
            row["largestGapMM"] = max(row["largestGapMM"], round(gap, 3))
            row["maxFrontMM"] = max(row["maxFrontMM"], round(front, 3))
            change = 0.0
            if previous and swing == 0:
                change = math.degrees(2 * math.acos(min(1.0, abs(previous.dot(rig.q)))))
                row["maxAngle"] = max(row["maxAngle"], round(change, 3))
            previous = rig.q
            # Before .12 s the handset is stowed. Track both hands across the entire reach.
            if (
                (full and change > 10.0)
                or counts[0]
                or counts[1]
                or counts[3]
                or (t >= 0.12 and (counts[2] or gap > 6.0 or front > 5.0))
            ):
                row["issues"].append([round(t, 3), swing, gesture, counts, round(gap, 2), round(front, 2)])
        print(
            "POSE",
            name,
            level,
            style,
            row["largestGapMM"],
            row["maxFrontMM"],
            row["maxAngle"],
            len(row["issues"]),
            row["issues"][:2],
            flush=True,
        )
        result.append(row)
    return result


def verify_profile():
    runtime = ROOT / "New Unity Project/Assets/Practice/Scripts/Cast/PulseCastActor.Phone.cs"
    values = re.findall(r'"(\w+)"\s*=>\s*new Vector2\(([.\d]+)f,\s*([.\d]+)f\)', runtime.read_text())
    expected = {k: (round(float(x) * 1000, 3), round(float(y) * 1000, 3)) for k, x, y in values}
    assert expected == PROFILES, (expected, PROFILES)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--full", action="store_true")
    p.add_argument("--name", choices=ADULTS)
    options = p.parse_args()
    assert set(ADULTS) == set(PROFILES)
    verify_profile()
    rows = [
        r
        for level in ((0, 1) if options.full else (0,))
        for name in ((options.name,) if options.name else ADULTS)
        for r in check(name, level, options.full)
    ]
    WORK.mkdir(exist_ok=True, parents=True)
    f = WORK / ("phone-" + (options.name or "cast") + ("-full" if options.full else "-sample") + ".json")
    f.write_text(json.dumps(rows, indent=2))
    errors = sum(len(r["issues"]) for r in rows)
    print("Samples", sum(r["samples"] for r in rows), "Errors", errors)
    if errors:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
