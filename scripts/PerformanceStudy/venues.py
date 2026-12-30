#!/usr/bin/env python3
"""Survey reimported room triangles near the actual guest seats."""

from pathlib import Path
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tmp/performance-study"
sys.path.insert(0, str(ROOT / "scripts/VenueReview"))
import numpy as np
from layout import Scene
from reimport import assemble, read_fbx
from activity import prop


def seats():
    tables = {}
    with (OUT / "seated.tsv").open() as f:
        for line in f:
            v = line.split(" ", 20)
            if v[1] == "180":
                tables[int(v[0]), int(v[2])] = np.asarray(v[12:15], dtype="f")
    return tables


def parts(index, places):
    scene = Scene(index)
    pieces = list(assemble(scene))
    for (v, seat), anchor in places.items():
        if v != index:
            continue
        nearby = []
        labels = []
        keys = []
        lo = anchor - [1.10, 0.03, 1.10]
        hi = anchor + [1.10, 2, 1.10]
        for item in pieces:
            if item.mode in ("ink", "decal"):
                continue
            p = item.data[:, :, :3]
            if not len(p):
                continue
            if np.any(p.max((0, 1)) < lo) or np.any(p.min((0, 1)) > hi):
                continue
            ok = ((p.max(1) >= lo) & (p.min(1) <= hi)).all(1)
            if ok.any():
                labels.append(item.label)
                nearby.append(p[ok])
                keys.append(np.full(int(ok.sum()), len(labels) - 1, "i"))
        d = OUT / f"room-{v}-{seat}.npz"
        np.savez(d, triangles=np.vstack(nearby), labels=labels, key=np.concatenate(keys))
        print("STATION", v, seat, "triangles", sum(map(len, nearby)), len(labels), "pieces", flush=True)
    read_fbx.cache_clear()


def main():
    places = seats()
    for i in (0, 2):
        item = prop(i, (0.0, 0.0, 0.0))
        print("PROP", i, item.label, item.bounds, flush=True)
        np.save(OUT / f"prop-{i}.npy", item.data)
    for i in range(5):
        parts(i, places)


if __name__ == "__main__":
    main()
