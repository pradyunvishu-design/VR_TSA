#!/usr/bin/env python3
"""Reimport seated lap support and forced startle poses on both clothing and body meshes."""

import argparse
import json
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from check import ACTIVE
from poses import OUT, Replay, station, traces, BRIDGE
from venue_pose import Patch
import numpy as np


def regions(guest):
    """Combine original trousers and any visible covered areas using the wardrobe UV mask."""
    a = guest.actor
    lower = []
    for obj in (a.body, a.uniform):
        if not obj:
            continue
        ids = {
            g.index for g in obj.vertex_groups if g.name == "Hips" or g.name.startswith(("Thigh_", "Shin_"))
        }
        for v in obj.data.vertices:
            lower.append(sum(g.weight for g in v.groups if g.group in ids) > 0.35)
    visible = a.indices["Visible"]
    legs = Patch(visible[np.asarray(lower)[visible].all(1)])
    patches = [Patch(visible[np.isin(visible, h).any(1)]) for h in (*guest.hand, guest.head)]
    return legs, *patches


def measure(preset, level):
    mirror = preset == "mirror"
    BRIDGE[0, 0] = -1.0 if mirror else 1.0
    source = {"original": "first-fit.tsv", "current": "seated.tsv", "mirror": "mirror-seated.tsv"}[preset]
    rows = []
    for row in traces(source):
        if (row.venue, row.seat) in ACTIVE:
            continue
        if row.frame == 1 or (preset != "original" and row.frame in (60, 175, 350)):
            rows.append((row, False))
    if preset != "original":
        source = "mirror-startle.tsv" if mirror else "normal-startle.tsv"
        rows.extend((row, True) for row in traces(source))
    result = []
    for actor in sorted({x.name for x, _ in rows}):
        guest = Replay(actor, level)
        masks = {}
        for row, reacting in rows:
            if actor != row.name:
                continue
            g = guest.apply(row)
            a = guest.actor
            if a.style not in masks:
                masks[a.style] = regions(guest)
            lower, left, right, face = [patch(g) for patch in masks[a.style]]
            torso = a.regions["Torso"](g)
            room, _, _ = station(row.venue, row.seat)
            sample = dict(
                room=row.venue,
                seat=row.seat,
                name=row.name,
                seed=row.seed,
                frame=row.frame,
                reacting=reacting,
                handOverlap=len(left.overlap(right)),
            )
            for label, hand, vertices in zip(("L", "R"), (left, right), guest.hand, strict=True):
                forearm = a.regions["Arm_" + label](g)
                hits = dict(
                    head=len(face.overlap(hand)),
                    thigh=len(lower.overlap(hand)),
                    body=len(torso.overlap(hand)),
                    furniture=len(room.overlap(hand)),
                    cuffThigh=len(lower.overlap(forearm)),
                    cuffBody=len(torso.overlap(forearm)),
                    cuffFurniture=len(room.overlap(forearm)),
                )
                if not reacting:
                    hits["gap_mm"] = round(1000 * min(lower.find_nearest(v)[-1] for v in g[vertices]), 2)
                sample[label] = hits
            result.append(sample)
        print(preset, level, actor, len(result), flush=True)
    folder = OUT / "resting"
    folder.mkdir(exist_ok=True)
    (folder / f"geometry-{preset}-{level}.json").write_text(json.dumps(result, indent=1))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--preset", choices=["original", "current", "mirror"], default="current")
    p.add_argument("--level", type=int, choices=[0, 1], default=0)
    args = p.parse_args()
    measure(args.preset, args.level)
