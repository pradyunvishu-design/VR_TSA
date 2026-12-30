"""Recover the heel, toe and North Ridge print dimensions from the imported soles."""

import re

import numpy as np
from check import OUT, S
from scipy.optimize import linprog
from scipy.spatial import ConvexHull


def hull(data, label, side):
    points = data[label + side]
    return points[ConvexHull(points).vertices] if len(points) > 100 else points


def contact_fit(data, label, sign):
    boot = label == "Cold"
    end = (56 if boot else 57) if sign == 1 else 31
    angle = np.deg2rad(np.arange(end)) * sign
    heights = []
    for side in "LR":
        for lod in (0, 1):
            p = hull(data, label + "_LOD" + str(lod), side)
            heights.append(
                (-p[:, 2, None] * np.sin(angle) - p[:, 1, None] * np.cos(angle)).max(0)
                - data["height" + side] * np.cos(angle)
            )
    # Rolling a rounded shoe with radius R and curvature K changes its
    # support height by R sin(t) + K (1-cos(t)). Insulated boots have a
    # squarer edge. Fit the maximum error across their two bevel heights.
    if boot:
        t = np.tile(angle, len(heights))
        a = np.c_[abs(np.sin(t)), -np.cos(t)]
        y = np.concatenate(heights)
        upper = np.c_[np.r_[a, -a], -np.ones(2 * len(t))]
        model = linprog([0.0, 0.0, 1.0], upper, np.r_[y, -y])
        assert model.success
        params = model.x[:2]
    else:
        a = np.c_[abs(np.sin(angle)), 1 - np.cos(angle)]
        params = np.linalg.lstsq(a, np.mean(heights, axis=0), rcond=None)[0]
    return tuple(np.rint(params * 1000).astype(int))


def imprint(data):
    obj = "Cold_LOD0" if "Cold_LOD0L" in data else "Body_LOD0"
    estimates = []
    for side in "LR":
        points = -hull(data, obj, side)[:, [2, 0]]
        if side == "R":
            points[:, 1] *= -1
        front = np.linalg.eigh(np.cov(points.T))[1][:, -1]
        front *= np.sign(front[0])
        basis = np.column_stack([front, [-front[1], front[0]]])
        local = points @ basis
        center = (local.max(0) + local.min(0)) * 0.5 @ basis.T
        toe = np.rad2deg(np.arctan2(front[1], front[0]))
        estimates.append([np.ptp(local[:, 0]) * 1000, *(center * 1000), toe])
    return tuple(np.rint(np.mean(estimates, axis=0)).astype(int))


def verify(names):
    src = (S / "Cast/PulseCastActor.Gait.cs").read_text()
    for name in names:
        if name == "Isla":
            continue
        with np.load(OUT / (name + ".npz")) as data:
            for style in ("Body", "Cold"):
                if style + "_LOD0L" not in data:
                    continue
                model = contact_fit(data, style, -1) + contact_fit(data, style, 1)
                raw = re.search(
                    'case "' + name + '": return new Sole\\((.+), true\\)'
                    if style == "Cold"
                    else '"' + name + '" => new Sole\\((.+)\\)',
                    src,
                )
                expected = tuple(map(int, raw[1].split(",")))
                assert model == expected, (name, style, model, expected)
            m = imprint(data)
            match = re.search('"' + name + '" => \\(([0-9, ]+)\\)', src)
            assert m == tuple(map(int, match[1].split(","))), (name, m, match[1])
    print("PASS calibrated sole and footprint profiles")
