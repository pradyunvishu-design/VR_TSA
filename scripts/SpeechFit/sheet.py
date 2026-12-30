#!/usr/bin/env python3
"""Replay measured channels from the managed test trace on the actual cast rigs."""

import argparse
import os
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from channels import ROOT, OUT, DOC, DEFAULT_OUTPUT
import bpy
from mathutils import Matrix, Quaternion, Vector
from review import load, material, outfit_visibility, shot, studio, wear

sys.path.insert(0, str(ROOT / "scripts/NeutralFit"))
from panel import TOOLS, DARK, MINT, CAPTION, label

GEAR = DEFAULT_OUTPUT.parent / "PulseWardrobe"
# Name, sampler trace entry, layer, camera angle, caption
BEATS = [
    ("Olivia", "Ready", None, 6, "Caption starts"),
    ("Olivia", "Speaking", None, 6, "Second syllable"),
    ("Olivia", "Pause", None, 6, "Pause after the sentence"),
    ("Ethan", "Peak", None, -11, "Test envelope peak"),
    ("Ethan", "Silence", None, -11, "Test envelope silence"),
    ("Daniel", "Diner nod", None, 21, "Silent nod during obstruction"),
]
ATTENTION = [
    ("Amara", "Listen", None, 11, "Listening"),
    ("Sofia", "Blink", "Work", 12, "Blink behind safety glasses"),
    ("Evelyn", "Listen", "Cold", -10, "Glance above the collar"),
    ("Marcus", "Speaking", "Cold", 13, "Jaw and beard under the collar"),
    ("Maya", "Listen", None, 0, "Listening"),
    ("Noah", "Blink", None, -6, "Blink"),
    ("Ava", "Listen", None, 4, "Listening"),
    ("Lucas", "Blink", None, 7, "Blink"),
    ("Isla", "Sleep", None, 0, "Supine with eyelids closed"),
]
PACKS = {"Phrasing": BEATS, "Attention": ATTENTION}


def traces():
    path = OUT / "frames.tsv"
    if not path.is_file():
        raise SystemExit("Run scripts/SpeechFit/check.py first")
    rows = [line.split("\t") for line in path.read_text().splitlines()]
    values = {key: tuple(map(float, parts)) for key, *parts in rows}
    values["Sleep"] = (0.0, 0.0, 100.0, 0.0, 1.0, 0.0, 0.0, 0.0)
    return values


def photo(group, index, samples, trace):
    name, key, layer, angle, _ = PACKS[group][index]
    _, jaw, blink, eyes, w, x, y, z = trace[key]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, bodies = load(DEFAULT_OUTPUT / (name + ".fbx"))
    body = bodies["Body_LOD0"]
    bodies["Body_LOD1"].hide_render = True
    skin = material(body, DEFAULT_OUTPUT / (name + "_Atlas.png"))
    if layer:
        pieces = wear(rig, GEAR, name)
        main = pieces[layer + "_LOD0"]
        for o in pieces.values():
            o.hide_render = o != main
        material(main, GEAR / "Gear_Atlas.png")
        outfit_visibility(skin, layer)
    for shape, weight in [
        ("Speech", jaw),
        ("Blink", blink),
        ("GazeLeft", max(0.0, -eyes)),
        ("GazeRight", max(0.0, eyes)),
    ]:
        body.data.shape_keys.key_blocks[shape].value = weight / 100.0
    # The fixture uses Y up and +Z forward. The source faces Blender -Y with +Z up.
    head = rig.pose.bones["Head"]
    origin = head.head.copy()
    turn = Quaternion((w, x, -z, y)).normalized()
    head.matrix = (
        Matrix.Translation(origin) @ turn.to_matrix().to_4x4() @ Matrix.Translation(-origin) @ head.matrix
    )
    bpy.context.view_layer.update()
    scene = studio(samples)
    scene.render.threads = 4
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.019, 0.035, 0.044, 1.0)
    target = origin + Vector((0, -0.047, 0.057))
    scale = 0.35 if group == "Phrasing" else 0.396
    if layer:
        scale = 0.435
        target.z += 0.007
    if name == "Isla":
        target = origin + Vector((0, 0.041, 0))
        scale = 0.279
    if name in ("Ava", "Lucas"):
        scale = 0.34
    path = OUT / f"{group}-{index}.png"
    shot(scene, rig, body, target, angle, scale, path, (624, 576), name == "Isla")


def compose(group, trace):
    DOC.mkdir(exist_ok=True, parents=True)
    output = DOC / (group + ".jpg")
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    views = PACKS[group]
    count = len(views)
    for i in range(count):
        call += ["-i", str(OUT / f"{group}-{i}.png")]
    title = "Speech    /    Phrase and pause" if group == "Phrasing" else "Attention    /    Gaze and blink"
    filters = [
        "".join(f"[{i}:v]" for i in range(count))
        + f"xstack=inputs={count}:layout="
        + "|".join(f"{i % 3 * 644}_{i // 3 * 688}" for i in range(count))
        + f":fill=0x{DARK}",
        f"pad=2016:{180 + 688 * (count // 3)}:52:114:color=0x{DARK}",
        label("PULSE", 52, 73, 42, "Arial Black", MINT),
        "drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill",
        label(title, 275, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1964-text_w", 48, 20, "Arial Bold", MINT),
        label("Unity review pending", "1964-text_w", 80, 21, color=CAPTION),
    ]
    for i, (name, key, layer, _, caption) in enumerate(views):
        x, y = 52 + i % 3 * 644, 731 + i // 3 * 688
        t, jaw, blink, eyes, *_ = trace[key]
        stamp = f"{t:.2f} s" if group == "Phrasing" else f"{i + 1:02d}"
        offset = 110 if group == "Phrasing" else 52
        if group == "Phrasing":
            metric = f"Jaw   {jaw:.1f} / 100"
        elif blink >= 99:
            metric = "Lids   100 / 100"
        elif key == "Speaking":
            metric = f"Jaw   {jaw:.1f} / 100"
        else:
            metric = f"Gaze   {eyes:.1f} / 100"
        filters += [
            label(stamp, x, y - 1, 21, "Courier New Bold", MINT),
            label(name, x + offset, y, 27, "Arial Bold"),
            label(metric, f"{x + 615}-text_w", y, 21, "Arial", CAPTION),
            label(caption, x, y + 35, 24, color=CAPTION),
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
    p.add_argument("--samples", type=int, default=12)
    p.add_argument("--group", choices=list(PACKS))
    p.add_argument("--frames", nargs="*", type=int)
    args = p.parse_args()
    trace = traces()
    for group, views in PACKS.items():
        if args.group and args.group != group:
            continue
        for i in args.frames if args.frames is not None else range(len(views)):
            photo(group, i, args.samples, trace)
        compose(group, trace)


if __name__ == "__main__":
    main()
