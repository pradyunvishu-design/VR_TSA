#!/usr/bin/env python3
"""Measure actual expressive channels and masks on all PULSE cast FBXs."""

import json
from pathlib import Path
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/CastPipeline"))
import bpy
import numpy as np
from review import load, DEFAULT_OUTPUT, CAST, coords
from rig import loop_indices
from detail import EXPRESSIONS
from surface import FACE_ORIGIN, FACE_SPAN, texcoords, atlas_uv

OUT = ROOT / "tmp/speech-fit"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/SpeechFit"


def points(key):
    a = np.empty(3 * len(key.data), np.float32)
    key.data.foreach_get("co", a)
    return a.reshape(-1, 3)


def measure(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, skins = load(DEFAULT_OUTPUT / (name + ".fbx"))
    age = CAST[name][0]
    mask_hits = []
    front_counts = []
    for level in (0, 1):
        model = skins["Body_LOD" + str(level)]
        mesh = model.data
        keys = mesh.shape_keys.key_blocks if mesh.shape_keys else None
        assert list(mesh.uv_layers.keys()) == ["Atlas", "ClinicalMask", "WardrobeMask"]
        expected = ["Basis", *EXPRESSIONS] + (["LipSwelling"] if age >= 18 else [])
        if level == 0:
            assert keys and list(keys.keys()) == expected
        else:
            assert not keys
        masks = [texcoords(mesh.uv_layers[k]) for k in ("ClinicalMask", "WardrobeMask")]
        for uv in masks:
            assert np.isfinite(uv).all()
        uv = texcoords(mesh.uv_layers["Atlas"])
        lo, hi = atlas_uv("Face", np.array([[0.0, 0.0], [1.0, 1.0]]))
        relative = (uv - lo) / (hi - lo)
        inside = ((relative >= 0.0) & (relative <= 1.0)).all(1)
        u, v = (relative * FACE_SPAN + FACE_ORIGIN).T
        fronts = inside | ((uv[:, 0] < 0.125) & (uv[:, 1] < 0.125))
        assert fronts.any() and not np.any(masks[0][fronts] > 0.001)
        assert not np.any(masks[1][fronts] > 0.5), (name, level)
        front_counts.append(int(fronts.sum()))
        if not keys:
            continue

        # Use Isla's longitudinal axis for measurement alone. Keep her supine.
        def local(p):
            return p[:, [0, 2, 1]] * (1.0, -1.0, 1.0) if name == "Isla" else p

        base = local(coords(mesh))
        ix = loop_indices(mesh)
        channels = {k: local(points(keys[k])) - base for k in expected[1:]}
        stats = {}
        for key, delta in channels.items():
            assert np.isfinite(delta).all()
            norm = np.linalg.norm(delta, axis=1)
            active = norm > 1e-5
            stats[key] = int(active.sum())
            assert stats[key] > 0
            assert not np.any(masks[0][active[ix]] > 0.001), (name, key, "clinical")
            covered = active[ix] & (masks[1] > 0.5).any(1)
            if covered.any():
                # A few of Marcus's moving beard ribbons are deliberately concealed
                # under his collar. The shared palette tile is separate from the lips.
                card = uv[covered]
                assert name == "Marcus" and key == "Speech" and not np.any(masks[1][covered, 0] > 0.5)
                assert (
                    (card[:, 0] >= 0.625).all() and (card[:, 0] < 0.75).all() and (card[:, 1] < 0.125).all()
                )
                mask_hits.append(int(covered.sum()))
        # The lip seam is identified using the source atlas chart, independently
        # of the teeth, tongue and surrounding jaw in the same skinned mesh.
        lips = np.unique(ix[inside & (u > 0.889) & (u < 0.93) & (abs(v - 0.48316) < 0.022)])
        mouth = -channels["Speech"][lips, 2].min()
        blink = -channels["Blink"][:, 2].min()
        eyes = np.linalg.norm(channels["GazeLeft"], axis=1) > 1e-5
        sides = []
        for side in (-1.0, 1.0):
            globe = np.nonzero(eyes & (base[:, 0] * side > 0))[0]
            front = globe[base[globe, 1] <= np.percentile(base[globe, 1], 10)]
            towards = [np.mean(channels[k][front, 0]) for k in ("GazeLeft", "GazeRight")]
            sides.append([round(float(x) * 1000, 3) for x in towards])
            assert towards[0] < 0 < towards[1], (name, side, towards)
        assert 0.006 < mouth < 0.014 and 0.005 < blink < 0.013
        values = dict(
            name=name,
            faceLoops=front_counts,
            vertices=stats,
            lipMM=round(float(mouth) * 1000, 3),
            lidMM=round(float(blink) * 1000, 3),
            eyeMM=sides,
            maskedBeardCorners=sum(mask_hits),
        )
    return values


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for name in CAST:
        row = measure(name)
        print("FACE", row, flush=True)
        rows.append(row)
    (OUT / "channels.json").write_text(json.dumps(rows, indent=2))


if __name__ == "__main__":
    main()
