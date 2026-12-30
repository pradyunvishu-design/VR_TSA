#!/usr/bin/env python3
"""Render candid witness poses from the same cast, outer layers and handset FBXs."""

import argparse
import os
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from receiver import ROOT, WORK, Receiver, pose
from venue_pose import F, UP, X, Stage, spread

sys.path.insert(0, str(ROOT / "scripts/NeutralFit"))
from panel import TOOLS, DARK, MINT, CAPTION, label

DOC = ROOT / "Design/PracticeDevelopment/Immersive/PhoneFit"
# Character, scenario, layer, time, camera, width, elevation, annotation.
VIEWS = [
    (
        "Evelyn",
        4,
        "Cold",
        0.32,
        (0.58, -1.0, 0.11),
        1.29,
        0.010,
        "North Ridge",
        "The handset clears the jacket",
    ),
    (
        "Evelyn",
        4,
        "Cold",
        0.67,
        (0.69, -1.0, 0.17),
        1.08,
        0.137,
        "North Ridge",
        "A brief glance down at the screen",
    ),
    (
        "Evelyn",
        4,
        "Cold",
        1.24,
        (0.93, -0.57, 0.16),
        0.887,
        0.22,
        "North Ridge",
        "The phone reaches the ear",
    ),
    (
        "Amara",
        0,
        "Cafe",
        1.24,
        (0.79, -1.0, 0.15),
        1.0,
        0.184,
        "Switchback Coffee",
        "The receiver clears the hair",
    ),
    (
        "Marcus",
        2,
        "Work",
        1.24,
        (0.9, -0.44, 0.22),
        0.962,
        0.219,
        "Parcel Exchange",
        "Glasses and helmet stay clear",
    ),
    (
        "Olivia",
        1,
        None,
        11.9,
        (0.63, -1.0, 0.12),
        1.44,
        0.0,
        "Relay Hall",
        "The handset is stowed at release",
    ),
]


def photo(i, samples):
    name, case, style, t, camera, width, height, *_ = VIEWS[i]
    actor = Stage(name)
    actor.outfit(case, style, "Neutral")
    rig = Receiver()
    seconds = min(t, 11.9 - t)
    actor.animate("idle", spread=spread(actor), post=lambda a: pose(a, seconds))
    rig.mount(actor)
    if seconds < 0.12:
        for part in rig.parts.values():
            part.hide_render = True
    spot = actor.j("Chest") + F * 0.082 + X * 0.072 + UP * height
    actor.draw(f"Caller-{i}", scale=width, view=camera, width=624, height=576, quality=samples, centre=spot)


def compose():
    DOC.mkdir(parents=True, exist_ok=True)
    output = DOC / "Handset.jpg"
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for i in range(len(VIEWS)):
        call += ["-i", str(WORK / f"Caller-{i}.png")]
    filters = [
        "".join(f"[{i}:v]" for i in range(6))
        + "xstack=inputs=6:layout="
        + "|".join(f"{i % 3 * 644}_{i // 3 * 688}" for i in range(6))
        + f":fill=0x{DARK}",
        f"pad=2016:1556:52:114:color=0x{DARK}",
        label("PULSE", 52, 73, 42, "Arial Black", MINT),
        "drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill",
        label("Witness call    /    Handset and grip", 275, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1964-text_w", 48, 20, "Arial Bold", MINT),
        label("Unity review pending", "1964-text_w", 80, 21, color=CAPTION),
    ]
    for i, (name, _, _, seconds, *_, venue, note) in enumerate(VIEWS):
        x, y = 52 + i % 3 * 644, 731 + i // 3 * 688
        filters += [
            label(f"{seconds:.2f} s", x, y - 1, 21, "Courier New Bold", MINT),
            label(f"{name}  /  {venue}", x + 110, y, 27, "Arial Bold"),
            label(note, x, y + 35, 24, color=CAPTION),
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


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--samples", type=int, default=16)
    p.add_argument("--frames", type=int, nargs="*", default=list(range(6)))
    args = p.parse_args()
    WORK.mkdir(parents=True, exist_ok=True)
    for i in args.frames:
        photo(i, args.samples)
    compose()
