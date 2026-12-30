#!/usr/bin/env python3
"""Verify both seated milestones and sampled near/far lap and reaction surfaces."""

from itertools import product
import json
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from check import ACTIVE, OUT, untouched

ADULTS = ("Amara", "Daniel", "Ethan", "Evelyn", "Marcus", "Olivia", "Sofia")
RESTING = {(room, seat) for room, n in enumerate((4, 4, 3, 3, 4)) for seat in range(n)} - ACTIVE
CHECKS = ("head", "thigh", "body", "furniture", "cuffThigh", "cuffBody", "cuffFurniture")
REST_FRAMES = (1, 60, 175, 350)
REACTION_FRAMES = (2, 5, 8, 12, 29, 73, 79, 84, 93)


def report(preset, level, rest_frames, reaction_frames):
    path = OUT / "resting" / f"geometry-{preset}-{level}.json"
    rows = json.loads(path.read_text())
    expected = {
        (room, seat, adult, reacting, frame)
        for (room, seat), adult in product(RESTING, ADULTS)
        for reacting, frames in [(False, rest_frames), (True, reaction_frames)]
        for frame in frames
    }
    seen = {(r["room"], r["seat"], r["name"], r["reacting"], r["frame"]) for r in rows}
    assert seen == expected and len(seen) == len(rows), (path.name, len(rows), expected ^ seen)
    return rows


def measure():
    untouched()
    baseline = report("original", 0, (1,), ())
    thigh_contacts = sum(bool(r[h]["thigh"]) for r in baseline for h in ("L", "R"))
    assert thigh_contacts == 182, thigh_contacts
    print(f"Original first frame showed {thigh_contacts} hand and trouser intersections.")
    for pose, level in product(("current", "mirror"), (0, 1)):
        samples = report(pose, level, REST_FRAMES, REACTION_FRAMES)
        gaps = []
        for sample in samples:
            assert sample["handOverlap"] == 0, sample
            for side in ("L", "R"):
                hand = sample[side]
                assert all(hand[k] == 0 for k in CHECKS), (side, sample)
                if not sample["reacting"]:
                    gap = hand["gap_mm"]
                    assert 0 <= gap < (5 if level == 0 else 8), (side, sample)
                    gaps.append(gap)
        print(f"{pose} LOD{level} cleared {len(samples)} poses. Largest resting gap {max(gaps):.2f} mm.")


if __name__ == "__main__":
    measure()
