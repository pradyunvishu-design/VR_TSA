"""Propagate each rigid sole through measured joint rotations in world metres."""

import csv
from collections import defaultdict
from functools import cache

import numpy as np
from check import OUT
from scipy.spatial import ConvexHull
from scipy.spatial.transform import Rotation


@cache
def shoes(name, uniform, detail):
    with np.load(OUT / (name + ".npz")) as model:
        layer = f"{uniform}_LOD{detail}"
        if layer + "L" not in model:
            layer = f"Body_LOD{detail}"
        return [(model[layer + s], Rotation.from_quat(model[s]).inv()) for s in "LR"]


def take(visit, mode):
    tape = np.fromfile(visit.file(mode), np.float32).reshape(-1, 92)
    assert len(tape) == visit.fps * (16 if visit.route == "counter" else 8)
    assert np.isfinite(tape).all()
    return tape


def joints(tape):
    return tape[:, 8:].reshape(len(tape), -1, 7)


def sole(tape, visit, lod):
    links = joints(tape)
    pair = []
    for i, (points, rest) in zip((2, 5), shoes(visit.actor, visit.outfit, lod), strict=True):
        r = Rotation.from_quat(links[:, i, 3:]) * rest
        # The lowest point of a rotated hull is also a vertex of the original
        # mesh. Preserve the vertex identity across frames for slip measurement.
        if len(points) > 80:
            points = points[ConvexHull(points).vertices]
        pair.append((r.as_matrix() @ points.T).transpose(0, 2, 1) + links[:, i, None, :3])
    return pair


def support(pair):
    low = []
    speeds = []
    for points in pair:
        h = points[:, :, 1]
        low.append(h.min(1))
        # Track a material point of the sole. Measuring ankle speed would
        # label a rolling heel as a sliding shoe even on a planted foot.
        index = (h[:-1] + h[1:]).argmin(1)
        delta = np.diff(points, axis=0)[np.arange(len(index)), index]
        speeds.append(np.linalg.norm(delta[:, [0, 2]], axis=1))
    low = np.stack(low, axis=1)
    contact = np.maximum(np.abs(low[1:]), np.abs(low[:-1])) <= 0.008
    speed = np.where(contact, np.stack(speeds, axis=1), np.inf).min(1)
    return low.min(1), speed


def separation(pair):
    # A positive lateral gap in either projection proves the two sole hulls
    # are disjoint. Use the line between centres as a third separating axis.
    a, b = pair
    direction = b.mean(1) - a.mean(1)
    direction /= np.linalg.norm(direction, axis=1)[:, None]
    plane = np.einsum("ijk,ik->ij", b, direction).min(1) - np.einsum("ijk,ik->ij", a, direction).max(1)
    axes = np.maximum(b.min(1) - a.max(1), a.min(1) - b.max(1)).max(1)
    gap = np.maximum(plane, axes)
    for i in np.flatnonzero(gap < 0.001):
        for ref in (a, b):
            normals = ConvexHull(ref[i]).equations[:, :3].T
            gap[i] = max(gap[i], ((b[i] @ normals).min(0) - (a[i] @ normals).max(0)).max())
    return gap


def prints(visit, tape, pair, events):
    marks = []
    for r in events:
        i = int(r["frame"])
        where = np.array([float(r["x"]), 0.0, float(r["z"])])
        front = np.array([float(r["dx"]), 0.0, float(r["dz"])])
        right = np.cross([0, 1, 0], front)
        axes = np.array([right, front]).T
        sign = 1 if r["left"] == "0" else -1
        selected = min(pair, key=lambda v: np.linalg.norm(v[i].mean(0) - where))[i]
        assert (where - tape[i, 2:5]) @ right * sign > 0, (visit, i)
        assert abs(selected[:, 1].min()) < 0.008, (visit, i)
        points = (selected - where) @ axes
        center = (points.max(0) + points.min(0)) * 0.5
        marks.append((np.linalg.norm(center), abs(np.ptp(points[:, 1]) - float(r["length"]))))
    return marks


def inspect(visits):
    groups = defaultdict(list)
    events = defaultdict(list)
    if visits[0].fps == 60 and not visits[0].mirror:
        with (OUT / "steps.tsv").open() as f:
            for r in csv.DictReader(f, delimiter="\t"):
                events[r["name"], r["route"]].append(r)
    marks = []
    errors = []
    count = 0
    for v in visits:
        base, live = (take(v, m) for m in ("before", "after"))
        assert np.array_equal(base[:, :8], live[:, :8]), ("route", v)
        assert np.array_equal(joints(base)[:, 6:], joints(live)[:, 6:]), ("upper", v)
        parts = joints(live)
        for i in (0, 1, 3, 4):

            def spans(tape, i=i):
                q = joints(tape)
                return np.linalg.norm(q[:, i, :3] - q[:, i + 1, :3], axis=1)

            assert np.max(np.abs(spans(base) - spans(live))) < 0.00001, ("length", v)
        if v.route == "turn":
            end = parts[int(7.75 * v.fps) :, :6, :3]
            if np.ptp(end, axis=0).max() > 0.0001:
                errors.append(("idle", v, np.ptp(end, axis=0).max()))
        for lod in (0, 1):
            count += len(live)
            after = sole(live, v, lod)
            gap = separation(after)
            if gap.min() <= 0:
                errors.append(("shoe", v, lod, gap.min(), gap.argmin()))
            if v.outfit == "Cold" and not lod and events:
                marks.extend(prints(v, live, after, events[v.actor, v.route]))
            for mode, pair in (("before", sole(base, v, lod)), ("after", after)):
                q = joints(live if mode == "after" else base)[:, :6, 3:]
                angular = 2 * np.rad2deg(np.arccos(np.clip(abs((q[1:] * q[:-1]).sum(-1)), 0, 1))).max()
                spacing = gap if mode == "after" else separation(pair)
                lowest, speed = support(pair)
                speed *= v.fps
                if mode == "after" and np.max(abs(lowest)) > 0.008:
                    errors.append(("gap", v, lod, lowest.min(), lowest.max(), np.argmax(abs(lowest))))
                # Exclude only the initial acceleration from steady walking.
                offset = int(0.5 * v.fps) if v.route == "flat" else 0
                speed = speed[offset:]
                good = np.mean(speed <= 0.1)
                groups[v.route, mode].append(
                    [
                        lowest.min() * 1000,
                        lowest.max() * 1000,
                        100 * good,
                        np.mean(lowest > 0.02) * 100,
                        angular,
                        spacing.min() * 1000,
                    ]
                )
                if mode == "after" and good < (0.95 if v.route == "flat" else 0.80):
                    errors.append(("support", v, lod, good))
    for (kind, mode), records in groups.items():
        r = np.array(records)
        print(
            f"{visits[0].fps}Hz {kind:7} {mode:6}  ground {r[:, 0].min():.2f}..{r[:, 1].max():.2f}mm, "
            f"support avg {r[:, 2].mean():.2f}% min {r[:, 2].min():.2f}%, both off {r[:, 3].mean():.2f}%, "
            f"max joint change {r[:, 4].max():.2f} deg, separation {r[:, 5].min():.2f}mm"
        )
    if marks:
        print("print centre/length worst mm", np.max(marks, axis=0) * 1000)
        assert max(np.max(marks, axis=0)) < 0.015
    print(count, "sole frames", len(errors), "issues", flush=True)
    if errors:
        for e in errors[:14]:
            print(e)
        raise AssertionError("Inspect the trace")
    return count
