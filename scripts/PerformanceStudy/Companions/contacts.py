#!/usr/bin/env python3
"""Check the imported hands, faces, outerwear, pair spacing, furniture and bassinet."""

from pram import F, BRIDGE, sleeper
from portraits import Scene, assemble
from poses import Replay, traces
from poses import surface, atlas_uv, texcoords, loop_indices
import numpy as np
from venue_pose import Patch
from reimport import read_fbx
import json
import sys


def neighbors(v):
    scene = Scene(v)
    lo = np.array([-9.49, 0.035, -21.41])
    hi = np.array([-5.68, 2.35, -18.14])
    keep = []
    pram = []
    for part in assemble(scene):
        if part.mode in ("ink", "decal"):
            continue
        pts = part.data[:, :, :3]
        if not len(pts):
            continue
        near = pts[((pts.max(1) >= lo) & (pts.min(1) <= hi)).all(1)]
        if not len(near):
            continue
        keep.append(near)
        if part.label == "Parked bassinet and brake":
            pram.append(near)
    if v in (0, 1):
        assert len(pram) == 1, "Missing bassinet"
        cot = sleeper().data[:, :, :3]
        pram.append(cot)
        keep.append(cot)
    read_fbx.cache_clear()
    data = np.vstack(keep)
    right = np.vstack(pram)[:, :, 0].max() if pram else None
    return surface(data), right


def run(tag, level, mirror=False):
    BRIDGE[0, 0] = -1.0 if mirror else 1.0
    rooms = {v: neighbors(v) for v in (0, 1, 4)}
    visits = [s for file in sorted(F.glob(tag + "-*.tsv")) for s in traces(file)]
    results = []
    for name in sorted({s.name for s in visits}):
        avatar = Replay(name, level)
        a = avatar.actor
        marks = {}
        for row in visits:
            if row.name != name:
                continue
            coords = avatar.apply(row)
            if a.style not in marks:
                idx = a.indices["Visible"]
                mesh = a.body.data
                uv = texcoords(mesh.uv_layers["Atlas"])
                points = loop_indices(mesh)
                lo, hi = atlas_uv("Face", np.array([[0.0, 0.0], [1.0, 1.0]]))
                face = np.unique(points[np.all((uv >= lo) & (uv <= hi), axis=1)])
                headskin = idx[np.isin(idx, np.intersect1d(avatar.head, face)).all(1)]
                top = np.unique(points[np.all(uv >= 0.5, axis=1)])
                cloth = a.indices["Torso"]
                collar = cloth[(np.isin(cloth, top) | (cloth >= len(mesh.vertices))).all(1)]
                assert len(headskin) > 100 and len(collar) > 100
                marks[a.style] = (np.unique(idx), Patch(idx), Patch(headskin), Patch(collar))
            ids, shell, head, collar = marks[a.style]
            room, pram = rooms[row.venue]
            clothing = collar(coords)
            hits = len(room.overlap(shell(coords)))
            own = len(clothing.overlap(head(coords)))
            armL, armR = a.contacts(coords)
            x = coords[ids]
            reach = ((x - row.p[0]) @ row.r[0, :, 2]).max()
            gap = round(1000 * (x[:, 0].min() - pram), 3) if pram is not None else None
            results.append(
                dict(
                    venue=row.venue,
                    seed=row.seed,
                    slot=row.seat,
                    name=name,
                    time=row.frame,
                    mesh=hits,
                    neck=own,
                    armL=int(armL),
                    armR=int(armR),
                    anchor=row.p[0].tolist(),
                    reach=float(reach),
                    gap=None if gap is None else float(gap),
                )
            )
        print("model", level, name, len(results), flush=True)
    (F / f"{tag}-{level}-fit.json").write_text(json.dumps(results, indent=1))


def audit(tag, level):
    rows = json.loads((F / f"{tag}-{level}-fit.json").read_text())
    assert len(rows) == 2016
    pairs = {}
    pram_gaps = []
    for row in rows:
        assert not any(row[x] for x in ("neck", "armL", "armR", "mesh")), row
        if row["venue"] != 4:
            assert row["gap"] > 0, row
            pram_gaps.append(row["gap"])
        pairs.setdefault((row["venue"], row["seed"], row["time"]), []).append(row)
    assert len(pram_gaps) == 1344 and len(pairs) == 1008
    clearances = []
    for a, b in pairs.values():
        assert {a["slot"], b["slot"]} == {7, 8}
        distance = np.linalg.norm(np.asarray(a["anchor"]) - b["anchor"])
        clearances.append(distance - a["reach"] - b["reach"])
    assert min(clearances) > 0
    print(
        f"{tag} LOD{level}: {len(rows)} individual poses, pair gap {1000 * min(clearances):.1f} mm, pram gap {min(pram_gaps):.1f} mm.",
        flush=True,
    )


if __name__ == "__main__":
    for tag in ("current", "mirror"):
        for level in (0, 1):
            if "--verify-only" not in sys.argv:
                run(tag, level, tag == "mirror")
            audit(tag, level)
