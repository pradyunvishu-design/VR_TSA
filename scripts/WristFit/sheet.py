#!/usr/bin/env python3
"""Make the inspection panel from actual hand, casing, and held equipment FBXs."""

import argparse
import os
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from fit import ROOT, OUT, DOC, FORM, read, approach, placement
from kit import RES, frame, transform, turn
from survey import attachment, glove, prop
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(ROOT / "scripts"))
from FieldCareArt.preview import print_material, place_material, stage

sys.path.insert(0, str(ROOT / "scripts/NeutralFit"))
from panel import TOOLS, DARK, MINT, CAPTION, label

# Reading frames include only an optical registration pattern. Everything
# else is a reimport of the existing practice art with its actual materials.
CASES = [
    ("Left wrist", "40 × 24 mm landscape guide", True, "Rest", 0, 0.135, (0, -0.073, 0.395)),
    ("Right wrist", "24 × 40 mm portrait guide", False, "Rest", 90, 0.135, (0, -0.073, 0.395)),
    ("Opposite index", "20 mm from the thumb key", True, "Point", 0, 0.206, (0, -0.173, 0.408)),
    ("Finger curl", "Right glove in a closed fist", False, "Fist", 16, 0.285, (-0.295, 0.307, 0.26)),
    ("Closest tool", "Safety grip on the left", True, "safety", -14, 0.308, (0.264, -0.31, 0.186)),
    (
        "Trainer grip",
        "Right hand with the cap in place",
        False,
        "epinephrine",
        15,
        0.282,
        (-0.12, -0.36, 0.24),
    ),
]


def place(ob, m, mat):
    shift = m.copy()
    shift[:3, 3] *= 0.001
    ob.matrix_world = Matrix(shift) @ ob.matrix_world
    place_material(ob, mat)


def pattern(at, portrait):
    # A temporary direction arrow and open corners on the exact glass plane.
    # They are authored only for measurement and are never exported to Unity.
    x, y = (12.0, 20.0) if portrait else (20.0, 12.0)
    points = []
    faces = []

    def line(a, b, width=0.4):
        a, b = np.array(a), np.array(b)
        vector = b - a
        side = np.array([-vector[1], vector[0]]) * 0.5 * width / np.linalg.norm(vector)
        start = len(points)
        for p in (a - side, b - side, b + side, a + side):
            points.append((at + np.r_[p, 0.0]) * 0.001)
        faces.append(tuple(range(start, start + 4)))

    for u in (-1, 1):
        for v in (-1, 1):
            a = (u * (x - 0.2), v * (y - 0.2))
            line(a, (a[0] - u * 4, a[1]))
            line(a, (a[0], a[1] - v * 4))
    line((0, -5.3), (0, 5.3), 0.85)
    line((-3.8, 1.6), (0, 5.4), 0.85)
    line((0, 5.4), (3.8, 1.6), 0.85)
    mesh = bpy.data.meshes.new("Guide")
    mesh.from_pydata(points, [], faces)
    ob = bpy.data.objects.new("Inspection marks", mesh)
    bpy.context.collection.objects.link(ob)
    mat = bpy.data.materials.new("Registration ink")
    mat.use_nodes = True
    tree = mat.node_tree
    shader = tree.nodes.new("ShaderNodeEmission")
    shader.inputs[0].default_value = (0.19, 0.94, 0.78, 1)
    shader.inputs[1].default_value = 1.8
    tree.links.new(shader.outputs[0], tree.nodes.get("Material Output").inputs[0])
    place_material(ob, mat)


def pose(index):
    _, _, left, item, rotation, width, offset = CASES[index]
    hand, marks, casing, screen, key = read(left)
    material = print_material()
    cloth = print_material()
    ink = next(n for n in cloth.node_tree.nodes if n.type == "TEX_IMAGE")
    ink.image = bpy.data.images.load(str(RES / "ResponderHands/GloveWeave.png"), check_existing=True)
    group = frame([0, 0, 0], turn("z", rotation))
    kind = FORM.get(item, item)
    if item == "Point":
        kind = "Rest"
    if kind != "Rest":
        hand.data.shape_keys.key_blocks[kind].value = 1.0
    place(hand, group, cloth)
    for name, pos in attachment(left).items():
        place(casing[name], group @ pos, material)
    if index in (0, 1):
        center = transform(screen, group)
        pattern(center, index == 1)
        center += [-6, -8, 0] if index == 1 else [0, 6, 0]
    elif item == "Point":
        opposite, refs = glove(not left)
        opposite.data.shape_keys.key_blocks["Point"].value = 1.0
        tip = approach(left, refs["Pointer"], key, 0, 40, 0, 20)
        place(opposite, group @ tip, cloth)
        center = key + [12, 7, 0]
    elif item in FORM:
        parts, grip = prop(item)
        seat = placement(marks, item, grip)
        for ob in parts.values():
            place(ob, group @ seat, material)
        center = transform(np.array([0.0, -5.0 if item == "safety" else -28.0, -12.0]), group)
    else:
        center = transform(np.array([-5.0, -25.0, -14.0]), group)
    focus = center * 0.001
    stage(width, focus + offset, focus, ground=-0.117)
    # Keep the large softbox reflection off the blank lens in tilt views.
    if index in (3, 5):
        light = bpy.data.objects["Camera bounce" if index == 3 else "Window rim"]
        light.location.x += 0.42
        light.rotation_euler = (Vector(focus) - light.location).to_track_quat("-Z", "Y").to_euler()


def photo(index, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    pose(index)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 3
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 4
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 624
    scene.render.resolution_y = 504
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.use_stamp = False
    scene.render.use_stamp_filename = False
    scene.render.filepath = str(OUT / f"Wrist-{index}.png")
    bpy.ops.render.render(write_still=True)


def sheet():
    DOC.mkdir(exist_ok=True, parents=True)
    output = DOC / "Mounting.jpg"
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for i in range(len(CASES)):
        call += ["-i", str(OUT / f"Wrist-{i}.png")]
    filters = [
        "".join(f"[{i}:v]" for i in range(6))
        + "xstack=inputs=6:layout="
        + "|".join(f"{i % 3 * 644}_{i // 3 * 616}" for i in range(6))
        + f":fill=0x{DARK}",
        f"pad=2016:1412:52:114:color=0x{DARK}",
        label("PULSE", 52, 73, 42, "Arial Black", MINT),
        "drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill",
        label("Wrist    /    Fit and reading direction", 275, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1964-text_w", 48, 20, "Arial Bold", MINT),
        label(
            "Registration guides only    /    Unity review pending", "1964-text_w", 80, 21, color=CAPTION
        ),
    ]
    for i, (title, description, *_) in enumerate(CASES):
        x, y = 52 + i % 3 * 644, 659 + i // 3 * 616
        filters += [
            label(f"{i + 1:02d}", x, y - 1, 21, "Courier New Bold", MINT),
            label(title, x + 52, y, 27, "Arial Bold"),
            label(description, x, y + 35, 24, color=CAPTION),
        ]
    subprocess.run(
        [
            *call,
            "-filter_complex",
            ",".join(filters),
            "-frames:v",
            "1",
            "-q:v",
            "2",
            "-pix_fmt",
            "yuvj444p",
            "-update",
            "1",
            "-y",
            str(output),
        ],
        check=True,
    )
    print(output.name, output.stat().st_size, "bytes")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--samples", type=int, default=16)
    p.add_argument("--frames", nargs="*", type=int)
    args = p.parse_args()
    OUT.mkdir(exist_ok=True, parents=True)
    for i in args.frames if args.frames is not None else range(len(CASES)):
        photo(i, args.samples)
    sheet()


if __name__ == "__main__":
    main()
