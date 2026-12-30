#!/usr/bin/env python3
"""Check partner eye-line pitch using measured eye-region vertices on all nine rigs."""

import json
import numpy as np
from pram import F, BRIDGE
from poses import Replay, traces


def coords(block):
    out = np.empty(len(block.data) * 3, dtype=np.float32)
    block.data.foreach_get("co", out)
    return out.reshape(-1, 3)


def anthropometry():
    people = ["Amara", "Olivia", "Evelyn", "Sofia", "Marcus", "Daniel", "Ethan", "Ava", "Lucas"]
    stats = {}
    for name in people:
        model = Replay(name)
        mesh = model.actor.body.data
        shapes = mesh.shape_keys.key_blocks
        rest = coords(shapes["Basis"])
        gaze = coords(shapes["GazeLeft"])
        region = np.linalg.norm(rest - gaze, axis=1) > 1e-5
        axes = rest[region] @ BRIDGE.T
        assert np.isfinite(axes).all() and axes[:, 0].min() < 0 < axes[:, 0].max()
        eye = (axes.min(0) + axes.max(0)) * 0.5
        head = model.origin[model.names.index("Head")]
        stats[name] = {
            "offset": list(eye - head),
            "head": model.names.index("Head") + 2,
            "held": [
                i + 2
                for i, bone in enumerate(model.names)
                if bone not in ("Neck", "Head", "AssessmentTarget")
            ],
        }
    (F / "eyes.json").write_text(json.dumps(stats))
    return stats


def pitch(v):
    return float(np.rad2deg(np.arctan2(v[1], np.linalg.norm(v[[0, 2]]))))


def report(key, stats):
    def eye(row):
        info = stats[row.name]
        i = info["head"]
        offset = np.array(info["offset"])
        if key == "mirror":
            offset[0] *= -1
        return row.p[i] + row.r[i] @ offset

    result = []
    for path in sorted(F.glob(key + "-*.tsv")):
        rows = traces(path)
        if key == "current":
            original = traces(path.with_name(path.name.replace("current-", "original-")))
            for a, b in zip(rows, original, strict=True):
                assert (a.name, a.frame, a.strength, a.action) == (b.name, b.frame, b.strength, b.action)
                held = stats[a.name]["held"]
                assert np.array_equal(a.p[held], b.p[held])
                assert np.array_equal(a.r[held], b.r[held])
                assert a.face[0] == b.face[0] == 0
        for adult, child in zip(rows[::2], rows[1::2], strict=True):
            # Ignore the start and end easing of both turns.
            if not (60 <= adult.frame <= 135 or 210 <= adult.frame <= 285):
                continue
            for actor, guest in ((adult, child), (child, adult)):
                target = pitch(eye(guest) - eye(actor))
                current = pitch(actor.r[stats[actor.name]["head"]][:, 2])
                error = abs(target - current)
                result.append([actor.name, guest.name, actor.frame, actor.venue, target, current, error])
    measured = np.array([entry[-1] for entry in result])
    assert len(result) == 1008
    print(key, len(result), np.round(np.quantile(measured, [0, 0.5, 0.95, 1]), 2), flush=True)
    (F / (key + "-angles.json")).write_text(json.dumps(result))
    return measured


if __name__ == "__main__":
    stats = anthropometry()
    before = report("original", stats)
    for key in ("current", "mirror"):
        after = report(key, stats)
        assert np.median(after) < 2 and np.max(after) < 8
        assert np.mean(after) < 0.25 * np.mean(before)
