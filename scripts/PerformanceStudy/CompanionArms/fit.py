"""Check the actual skinned arm against the torso, companion, room and parked pram."""

import sys
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Companions"))
from pram import BRIDGE, OUT

# isort: split
from contacts import neighbors
from poses import Replay, traces
from venue_pose import Patch

F = OUT / "companion-motion"


def check(tag, lod):
    BRIDGE[0, 0] = -1.0 if tag == "mirror" else 1.0
    rooms = [neighbors(i) for i in range(5)]
    data = [(p.name, row) for p in sorted(F.glob(tag + "-*.tsv")) for row in traces(p)]
    assert len(data) == 4154
    pairs = {}
    pram = []
    for name in sorted({row.name for _, row in data}):
        avatar = Replay(name, lod)
        actor = avatar.actor
        surfaces = {}
        for file, row in data:
            if row.name != name:
                continue
            coords = avatar.apply(row)
            if actor.style not in surfaces:
                idx = actor.indices["Visible"]
                surfaces[actor.style] = np.unique(idx), Patch(idx)
            visible, shell = surfaces[actor.style]
            venue, left = rooms[row.venue]
            # Includes clothing, omits the contiguous shoulder seam.
            assert not any(actor.contacts(coords)), (name, file, row.frame, "sleeve or hand")
            assert not venue.overlap(shell(coords)), (name, file, row.frame, "room")
            v = coords[visible]
            forward = ((v - row.p[0]) @ row.r[0, :, 2]).max()
            pairs.setdefault((file, row.frame), []).append((row.seat, row.p[0], forward))
            if left is not None:
                pram.append(v[:, 0].min() - left)

    # The two anchored people face directly toward one another. Compare each
    # complete shell's projection on the separating axis including every finger.
    gaps = []
    for (a, x, reach_a), (b, y, reach_b) in pairs.values():
        assert {a, b} == {7, 8}
        gaps.append(np.linalg.norm(x - y) - reach_a - reach_b)
    assert len(gaps) == len(data) // 2 and min(gaps) > 0.4 and min(pram) > 0.4
    print(
        f"{tag} LOD{lod}: {len(data)} poses, minimum separation {min(gaps) * 1000:.1f} mm "
        f"between companions and {min(pram) * 1000:.1f} mm from the pram.",
        flush=True,
    )


if __name__ == "__main__":
    for variant in ("fitted", "mirror"):
        for level in (0, 1):
            check(variant, level)
