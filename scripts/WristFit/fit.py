#!/usr/bin/env python3
"""Measure the original glove FBXs, casing, lens and tool interfaces in millimetres."""

import json
from itertools import product
from pathlib import Path
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tmp/wrist-fit"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/WristFit"
sys.path.insert(0, str(ROOT / "scripts/PersonalKit"))
import bpy
import numpy as np
from kit import ASSETS, TARGET, frame, imported, mesh_data, split, transform, triangles, turn
from survey import attachment, finger_states, glove, prop, prop_seat, surface, TOOLS

FORM = {
    "epinephrine": "Barrel",
    "call": "Phone",
    "water": "Bottle",
    "preserve": "Handle",
    "safety": "Press",
    "shelter": "Press",
    "monitor": "Flat",
    "pressure": "Flat",
    "protect": "Flat",
    "tourniquet": "Flat",
}
BASIS = {"Origin": [0, 0, 0], "Right": [1000, 0, 0], "Up": [0, 0, 1000], "Forward": [0, 1000, 0]}
NORMAL = np.array([0.0, 0.0, 1.0])
# The frame's +Y lies along glove fingers, Blender +Y. Local -Z faces outward.
SAMPLES = np.array([(x, y, 0.0) for x, y in product((-20.0, 0.0, 20.0), (-12.0, 0.0, 12.0))])


def contract():
    source = (ASSETS / "Scripts/PersonalKit/WristUnit.cs").read_text()
    glove_source = (ASSETS / "Scripts/Hands/ResponderHand.cs").read_text()
    for part in (
        "const float Travel = .00142f;",
        "new Vector2(.042f, .026f)",
        "Transform frame = hand.Palm.parent;",
        "new Vector3(-sign * .0017f, 0f, 0f)",
        "Quaternion.AngleAxis(90f, Vector3.right)",
    ):
        assert part in source, part
    for part in (
        "Vector3.forward * Reach",
        "const float Reach = .052f;",
        "model.full[(int)Form.Cup] * (1 - weight)",
        "Quaternion.Inverse(Quaternion.LookRotation(z, y))",
    ):
        assert part in glove_source, part
    assert set(TOOLS) == set(FORM)
    tools = (ASSETS / "Scripts/FieldKit/FieldInstrument.cs").read_text()
    for part in (
        '"call" or "monitor" => -62',
        '"pressure" or "tourniquet" or "protect" => -90',
        "-(pose.localRotation * GripPoint.localPosition)",
    ):
        assert part in tools, part


def read(left):
    # The controller and moving hand frame apply the same rigid transform to
    # glove and wrist. Work in the latter frame so a palm turn is exact.
    hand, marks = glove(left)
    models, refs = split(imported(TARGET / "Wrist.fbx"))
    for markers in (marks, refs):
        for k, p in BASIS.items():
            assert np.allclose(markers[k], p, atol=0.001)
    assert set(models) == {"Body", "Key"}
    h = attachment(left)["Body"]
    screen = transform(refs["Screen"], h)
    button = transform(refs["Control"], h)
    sign = 1 if left else -1
    assert np.allclose(screen, [-5.95 * sign, -92.5, 38.72], atol=0.001)
    assert np.allclose(button, [24.3 * sign, -92.5, 39.98], atol=0.001)
    return hand, marks, models, screen, button


def placement(marks, key, grip):
    # Inverse of the visible hand's seated rotation. Moves the fixed prop
    # into the glove's local frame, including its existing in-hand pitch.
    q, p = prop_seat(marks, key)
    r = q.T @ turn("x", TOOLS[key])
    assert np.allclose(r.T @ r, np.eye(3), atol=1e-5)
    return frame(p - r @ grip, r)


def approach(left, pointer, key, bearing, incline, roll, hover):
    # Model the opposite pointing glove, not a real user's reach. Positive
    # incline is measured up from the watch plane. Zero bearing is thumb-side.
    v = turn("z", bearing) @ turn("y", -incline)[:, 0]
    if not left:
        v[0] *= -1
    distal = -v
    lateral = np.cross(distal, NORMAL)
    lateral /= np.linalg.norm(lateral)
    up = np.cross(lateral, distal)
    q = np.column_stack((lateral, distal, up)) @ turn("y", roll if left else -roll)
    return frame(key + hover * v - q @ pointer, q)


def vertices_gap(a, ta, b, tb):
    # Report a vertex sample, not the exact edge-to-edge separation.
    return min(min(ta.find_nearest(v)[3] for v in b), min(tb.find_nearest(v)[3] for v in a))


def visible(tree, eye, point):
    ray = eye - point
    return tree.ray_cast(point, ray, float(np.linalg.norm(ray)))[0] is None


def sight(casing, key, glove_mesh, screen):
    rows = 0
    # Opposite eyes, 70 mm apart, looking toward the screen at the limits
    # of the hold cone. Include tilts around both local axes and diagonals.
    for distance, inclination, azimuth, roll in product(
        (200.0, 240.0, 440.0, 650.0, 720.0),
        (0.0, 10.0, 20.0, 38.0, 49.45),
        range(0, 360, 30),
        range(0, 180, 30),
    ):
        if inclination == 0 and azimuth != 0:
            continue
        r = turn("z", azimuth) @ turn("y", inclination) @ turn("z", roll)
        for pupil in (-35.0, 35.0):
            eye = screen + r @ [pupil, 0.0, distance]
            for p in SAMPLES + screen:
                assert all(visible(t, eye, p) for t in (casing, key, glove_mesh)), (eye, p)
                rows += 1
    return rows


def controller_paths(marks, watch, key):
    # The controller emits a line along +Z, with a 3.5 mm radius at source.
    # In Blender coordinates the free +Z is local +Y. The tool seat changes
    # this direction and translates the moving hand frame by the grip offset.
    seats = [(np.eye(3), np.zeros(3)), (np.eye(3), marks["Pointer"] * [1, 0, 1])]
    seats.append((turn("x", 90.0), np.zeros(3)))  # Backblow palm.
    seats.extend(prop_seat(marks, tool) for tool in TOOLS)
    count = 0
    for q, grip in seats:
        direction = q.T[:, 1]
        for angle in range(0, 360, 30):
            for radius in (0.0, 3.5) if angle == 0 else (3.5,):
                p = grip + q.T @ (turn("y", angle) @ [radius, -52.0, 0])
                assert all(t.ray_cast(p, direction)[0] is None for t in (watch, key))
                count += 1
    return count


def arm(left):
    hand, marks, models, screen, button = read(left)
    states = finger_states(hand)
    geo, faces = mesh_data(models)
    hand_faces = triangles(hand)
    body = transform(geo["Body"], attachment(left)["Body"])
    watch = surface(body, faces["Body"])
    key_poses = [transform(geo["Key"], attachment(left, t)["Key"]) for t in np.linspace(0.0, 1.0, 11)]
    keys = [surface(p, faces["Key"]) for p in key_poses]
    lenses = []
    for x, y in product(np.linspace(-21, 21, 43), np.linspace(-13, 13, 27)):
        lenses.append(watch.ray_cast(screen + [x, y, 0], -NORMAL)[-1])
    assert 0.38 < min(lenses) < 0.42 and max(lenses) < 0.44
    for n, tree in enumerate(keys):
        hit = tree.ray_cast(button - NORMAL * (1.42 * n / 10), -NORMAL)
        assert hit[0] is not None and hit[-1] < 0.06

    # A linear blend cannot put a point outside the coordinate bounds of
    # its endpoints. Include *all* three corners of every changing triangle.
    pts = np.stack(list(states.values()))
    changing = (pts != pts[0]).any(axis=(0, 2))
    active = np.unique(hand_faces[changing[hand_faces].any(1)])
    sweep = min(pts[:, active, 1].min() - piece[:, 1].max() for piece in [body, *key_poses])
    key_z = key_poses[-1][:, 2].min() - pts[:, :, 2].max()
    assert sweep > 13 and key_z > 10
    for label, p in states.items():
        tree = surface(p, hand_faces)
        assert not watch.overlap(tree), label
        assert not any(k.overlap(tree) for k in keys), label
    rest = surface(states["Rest"], hand_faces)
    gap = vertices_gap(body, watch, states["Rest"], rest)
    assert gap > 0.3
    tools = {}
    for key in TOOLS:
        models, grip = prop(key)
        at = placement(marks, key, grip)
        xyz, tri = mesh_data(models)
        # The physical key's entire stroke stays dorsally above the equipment.
        least = np.inf
        for node, raw in xyz.items():
            p = transform(raw, at)
            tool = surface(p, tri[node])
            assert not watch.overlap(tool) and not any(k.overlap(tool) for k in keys), (left, key, node)
            assert p[:, 2].max() < key_poses[-1][:, 2].min()
            least = min(least, vertices_gap(body, watch, p, tool))
        tools[key] = round(float(least), 3)
    # The watch body, all gloves and tools sit below the screen plane.
    # The raised button is the only possible self-occluder above that plane.
    assert body[:, 2].max() < screen[2] and pts[:, :, 2].max() < screen[2]
    lateral = np.min(abs(key_poses[0][:, 0] - screen[0])) - 20.0
    height = key_poses[0][:, 2].max() - screen[2]
    max_slope = (200 * np.sqrt(1 - 0.65**2) + 35 + np.hypot(20, 12)) / (200 * 0.65 - 35)
    assert lateral > height * max_slope
    rays = sight(watch, keys[0], rest, screen)
    pointers = controller_paths(marks, watch, keys[0])
    return dict(
        left=left,
        lensMM=[round(v, 4) for v in (min(lenses), max(lenses))],
        forms=len(states),
        movingVertices=int(changing.sum()),
        cuffMM=round(gap, 4),
        sweepMM=round(float(sweep), 3),
        keyMM=round(float(key_z), 3),
        buttonTravel=len(keys),
        rays=rays,
        pointers=pointers,
        toolSamplesMM=tools,
        abovePlaneMM=round(float(height), 3),
        buttonSetbackMM=round(float(lateral), 3),
    )


def pointing(left):
    watched, _, parts, screen, button = read(left)
    skin = surface(finger_states(watched)["Rest"], triangles(watched))
    v, f = mesh_data(parts)
    targets = [skin] + [
        surface(transform(v[name], mask), f[name]) for name, mask in attachment(left).items()
    ]
    other, markers = glove(not left)
    tip = markers["Pointer"]
    curled = finger_states(other)["Point"]
    tri = triangles(other)
    assert np.linalg.norm(curled - tip, axis=1).min() < 0.01
    # A contrasting low approach is useful for identifying unsafe reaches.
    rows = {}
    eye = screen + NORMAL * 410
    edge_viewers = [
        screen + turn("z", yaw) @ turn("y", tilt) @ NORMAL * 410
        for tilt, yaw in product((20.0, 38.0), range(0, 360, 45))
    ]
    for hover in (4, 12, 20, 30, 40, 120):
        row = {"n": 0, "hits": 0, "cover": 0, "oblique": 0, "centre": 0, "tested": 0, "close": 1e6}
        row["perIncline"] = {str(k): [0, 0] for k in (25, 40, 55, 70)}
        for pitch, yaw, roll in product((25, 40, 55, 70), (-45, -22.5, 0, 22.5, 45), (-30, 0, 30)):
            matrix = approach(left, tip, button, yaw, pitch, roll, hover)
            p = transform(curled, matrix)
            tree = surface(p, tri)
            blocked = any(tree.overlap(t) for t in targets)
            occlusion = not all(visible(tree, eye, s) for s in screen + SAMPLES)
            for viewer in edge_viewers:
                row["tested"] += 1
                partly = int(not all(visible(tree, viewer, s) for s in screen + SAMPLES))
                centre = int(not visible(tree, viewer, screen))
                row["oblique"] += partly
                row["centre"] += centre
                row["perIncline"][str(pitch)][0] += partly
                row["perIncline"][str(pitch)][1] += centre
            row["n"] += 1
            row["hits"] += int(blocked)
            row["cover"] += int(occlusion)
            row["close"] = min(row["close"], float(np.linalg.norm(p - button, axis=1).min()))
        row["close"] = round(row["close"], 3)
        assert row["n"] == 60 and row["hits"] == row["cover"] == 0
        if hover >= 12:
            assert row["perIncline"]["25"] == row["perIncline"]["40"] == [0, 0]
        rows[hover] = row
    return rows


if __name__ == "__main__":
    contract()
    OUT.mkdir(exist_ok=True, parents=True)
    result = []
    for left in (True, False):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        metrics = arm(left)
        print("GEOMETRY", metrics, flush=True)
        metrics["approaches"] = pointing(left)
        print("APPROACH", left, metrics["approaches"], flush=True)
        result.append(metrics)
    (OUT / "geometry.json").write_text(json.dumps(result, indent=2))
