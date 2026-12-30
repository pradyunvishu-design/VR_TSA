#!/usr/bin/env python3
"""Show measured poses in the reimported room. Uses the existing offline CPU venue renderer."""

import argparse
import sys

sys.dont_write_bytecode = True
from poses import Replay, book, traces
from cast import ROOT, OUT, BRIDGE
import bpy
import numpy as np
from PIL import Image

sys.path.insert(0, str(ROOT / "scripts/VenueReview"))
from layout import Scene, ASSETS
from reimport import Piece, assemble, flat
from activity import prop, palette
from views import Frame, vec, unit, sample, tex

SHOTS = {
    "Book": (0, [0], 125, (3.166, 1.105, -15.655), (3.711, 0.875, -16.493), 48),
    "Coffee": (0, [1], 175, (8.625, 1.115, -14.325), (9.132, 0.872, -13.397), 51),
    "Sip": (0, [1], 90, (8.498, 1.473, -14.165), (9.184, 1.239, -13.396), 37),
    "Lunch": (1, [0, 1], 60, (3.253, 1.438, -14.213), (3.361, 1.078, -16.623), 56),
    "Bite": (1, [0], 125, (3.566, 1.462, -15.686), (4.020, 1.178, -16.375), 45),
    "Menu": (1, [3], 175, (4.58, 1.175, 4.395), (5.533, 0.93, 5.053), 48),
    "Checkin": (2, [1, 2], 60, (1.63, 1.593, -22.624), (0.0, 0.895, -24.837), 67),
    "Plans": (3, [1, 2], 60, (-1.39, 1.595, -22.21), (0.0, 0.923, -24.972), 65),
    "Bench": (4, [1], 60, (5.64, 1.232, -23.26), (6.595, 0.874, -25.233), 50),
}


def posed(row):
    avatar = Replay(row.name)
    avatar.apply(row)
    a = avatar.actor
    deps = bpy.context.evaluated_depsgraph_get()
    for obj in (a.body, a.uniform):
        if not obj:
            continue
        mesh = obj.evaluated_get(deps).data
        filename = (
            ASSETS
            / "Resources"
            / ("PulseCast/" + row.name + "_Atlas.png" if obj == a.body else "PulseWardrobe/Gear_Atlas.png")
        )
        coords = np.array([v.co[:] for v in mesh.vertices], dtype="f") @ BRIDGE.T
        normals = np.array([v.normal[:] for v in mesh.vertices], dtype="f") @ BRIDGE.T
        loops = np.array([t.loops[:] for t in mesh.loop_triangles])
        tris = np.array([t.vertices[:] for t in mesh.loop_triangles])
        uv = np.empty((len(mesh.loops), 2), dtype="f")
        mesh.uv_layers[0].uv.foreach_get("vector", uv.ravel())
        uv = uv[loops]
        coverage = sample(tex(filename), uv.mean(1))
        visible = coverage[:, 3] > 0.34 if coverage.shape[1] == 4 else np.ones(len(tris), dtype=bool)
        if obj == a.body and a.style:
            mask = np.empty((len(mesh.loops), 2), dtype="f")
            mesh.uv_layers["WardrobeMask"].uv.foreach_get("vector", mask.ravel())
            visible &= mask[loops, int(a.style == "Cold")].mean(1) < 0.5
        v = np.zeros((len(tris), 3, 14), "f")
        v[:, :, :3] = coords[tris]
        v[:, :, 3:6] = normals[tris]
        v[:, :, 6:8] = uv
        v[:, :, 10:14] = 1.0
        yield Piece(row.name, v[visible], "lit", filename)
    if row.prop:
        m = np.eye(4)
        m[:3, :3] = row.r[1]
        m[:3, 3] = row.p[1]
        if row.prop == "book":
            xyz, ids = book()
            v = np.zeros((len(xyz), 3, 14), "f")
            v[:, :, :3] = xyz
            for i, name in enumerate(("linen", "enamel", "charcoal")):
                v[ids == i, :, 10:14] = palette(name)
            yield Piece("Open book", flat(v)).place(m)
        else:
            yield prop(0 if row.prop == "mug" else 2, (0, 0, 0)).place(m)


def draw(view, eye, target, fov, width, aa, path):
    eye = vec(eye)
    fwd = unit(vec(target) - eye)
    right = unit(np.cross(vec((0, 1, 0)), fwd))
    up = np.cross(fwd, right)
    height = round(width * 0.742)
    image = np.empty((height * aa, width * aa, 3), np.uint8)
    h, w = image.shape[:2]
    k = np.tan(np.radians(fov * 0.5)) / w
    for i in range(0, h, 36):
        y, x = np.mgrid[i : min(h, i + 36), :w]
        dx, dy = ((x + 0.5) * 2 - w) * k, (h - 2 * (y + 0.5)) * k
        d = unit(vec(fwd + dx.reshape(-1, 1) * right + dy.reshape(-1, 1) * up))
        image[i : i + 36] = view.pixels(eye, d).reshape(len(x), w, 3)
    out = Image.fromarray(image)
    if aa > 1:
        out = out.resize((width, height), Image.Resampling.LANCZOS)
    out.save(path)
    print("FRAME", path.name, flush=True)


def render(v, roster, shot, width, aa, label):
    _, seats, frame, eye, target, fov = SHOTS[shot]
    people = [r for r in roster if r.seat in seats and r.venue == v and r.frame == frame and r.seed == 180]
    assert len(people) == len(seats)
    scene = Scene(v)
    parts = list(assemble(scene))
    for row in people:
        parts.extend(posed(row))
    view = Frame(scene, parts)
    # PulseCastSurface renders both sides. The venue renderer normally skips backfaces.
    cast = np.array([x.label in {row.name for row in people} for x in view.parts])[view.part]
    original = view.rays.run

    def double_sided(starts, directions, *args, **kwargs):
        ray = original(starts, directions, *args, **kwargs)
        mask = (ray["primID"] >= 0) & cast[ray["primID"]]
        ray["Ng"][mask] = -directions[mask]
        return ray

    view.rays.run = double_sided
    draw(view, eye, target, fov, width, aa, OUT / f"{label}-{shot}.png")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("shots", nargs="+", choices=list(SHOTS))
    p.add_argument("--width", default=600, type=int)
    p.add_argument("--aa", default=1, type=int)
    p.add_argument("--label", default="test")
    p.add_argument("--baseline", action="store_true")
    args = p.parse_args()
    rows = traces("baseline-seated.tsv" if args.baseline else "seated.tsv")
    for shot in args.shots:
        render(SHOTS[shot][0], rows, shot, args.width, args.aa, args.label)
