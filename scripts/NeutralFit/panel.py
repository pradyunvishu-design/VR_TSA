#!/usr/bin/env python3
"""Photograph reimported poses and props. These panels are not Unity captures."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from venue_pose import Stage, F, UP, DOC, NEUTRAL, meal, spread
from venue_props import item, place, held

# Each before/after pair shares the same native input frame and camera.
PAIRS = [
    (
        "Evelyn",
        2,
        "idle",
        (0.62, -1, 0.13),
        1.29,
        "Dispatch",
        "Sleeves cross the vest",
        "Forearms clear both vest panels",
    ),
    (
        "Daniel",
        3,
        "carry",
        (0.32, -1, 0.27),
        1.34,
        "Workshop",
        "Right hand folds into the torso",
        "Spanner rests across the palm",
    ),
    (
        "Noah",
        4,
        "walk",
        (0.48, -1, 0.16),
        1.40,
        "North Ridge",
        "Stride drives a sleeve inward",
        "Counter-swing clears the jacket",
    ),
]
HANDLING = [
    ("Amara", 0, "drink", (0.7, -1, 0.22), 1.11, "Switchback Coffee", "Handle follows the palm to a sip"),
    ("Marcus", 1, "eat", (0.46, -1, 0.24), 1.23, "Relay Hall", "Loose sandwich rises from a level tray"),
    ("Sofia", 4, "read", (0.36, -1, 0.36), 1.28, "North Ridge", "Map tilts toward the hiker"),
    (
        "Evelyn",
        2,
        "load",
        (0.64, -1, 0.2),
        1.32,
        "Parcel Exchange",
        "Palms meet the recessed carton panels",
    ),
    (
        "Ethan",
        2,
        "trolley",
        (0.76, -0.75, 0.22),
        2.24,
        "Parcel Exchange",
        "Uprights fit the worker at the handle",
    ),
    ("Daniel", 3, "delivery", (0.7, -1, 0.34), 1.42, "Workshop", "Closed kit rests on both hands"),
]
TOOLS = Path("/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg")
FONT = Path(os.environ.get("PULSE_FONTS", "/System/Library/Fonts/Supplemental"))
DARK, CAPTION, WHITE, MINT, GOLD = "0F1B22", "B4C4CE", "F0F5F7", "7CE9D1", "F2C17F"


def frame(group, index):
    return NEUTRAL / f"{group}-{index:02d}.png"


def photograph(group, index, view, samples):
    who, room, pose, camera, scale, *_ = view
    fitted = group != "Stride" or index >= 3
    a = Stage(who)
    a.outfit(room, clip="Neutral" if pose in ("walk", "trolley", "delivery") else "auto")
    kind = {"drink": "carry", "eat": "load", "read": "load"}.get(pose, pose)
    gesture = pose in ("drink", "eat", "read")
    a.animate(
        kind,
        frame=1,
        axis=-1,
        correct=fitted,
        spread=spread(a),
        swing=1 if pose == "walk" else 0,
        post=(lambda actor: meal(actor, 0.95)) if gesture else None,
    )
    if pose not in ("walk", "idle"):
        props = item(pose if pose in ("trolley", "delivery") else room)
        if gesture:
            held(a, props)
        else:
            place(props, a, kind, fitted)
    centre = a.j("Chest") + F * (0.25 if kind in ("delivery", "trolley") else 0.13)
    if gesture:
        centre += UP * 0.085
    if kind == "trolley":
        centre -= UP * 0.37
    a.draw(
        frame(group, index).stem,
        scale=scale,
        view=camera,
        width=624,
        height=576,
        quality=samples,
        centre=centre,
    )


def label(text, x, y, size, face="Arial", color=WHITE):
    path = FONT / (face + ".ttf")
    assert path.exists() and not set(text).intersection("':,;")
    return (
        f"drawtext=fontfile='{path}':text='{text}':fontsize={size}:fontcolor=0x{color}:"
        f"x={x}:y={y}:y_align=baseline"
    )


def panel(group, views):
    DOC.mkdir(parents=True, exist_ok=True)
    output = DOC / (group + ".jpg")
    title = (
        "Walk and reach    /    Before and after"
        if group == "Stride"
        else "Routine objects    /    Contact review"
    )
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for i in range(6):
        call += ["-i", str(frame(group, i))]
    filters = [
        "".join(f"[{i}:v]" for i in range(6))
        + "xstack=inputs=6:layout="
        + "|".join(f"{i % 3 * 644}_{i // 3 * 688}" for i in range(6))
        + f":fill=0x{DARK}",
        f"pad=2016:1556:52:114:color=0x{DARK}",
        label("PULSE", 52, 73, 42, "Arial Black", MINT),
        "drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill",
        label(title, 275, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1964-text_w", 48, 20, "Arial Bold", MINT),
        label("Unity review pending", "1964-text_w", 80, 21, color=CAPTION),
    ]
    for i, (person, _, _, _, _, venue, *captions) in enumerate(views):
        x, y = 52 + i % 3 * 644, 731 + i // 3 * 688
        badge = ("BEFORE" if i < 3 else "AFTER") if group == "Stride" else f"{i + 1:02d}"
        colour = GOLD if badge == "BEFORE" else MINT
        gap = 112 if group == "Stride" else 48
        filters += [
            label(badge, x, y - 1, 21, "Courier New Bold", colour),
            label(f"{person}   /   {venue}", x + gap, y, 27, "Arial Bold"),
            label(
                captions[i // 3] if group == "Stride" else captions[0], x + gap, y + 33, 22, color=CAPTION
            ),
        ]
    detail = (
        "Frame 1    /    Replayed walker layer in reflected FBX coordinates"
        if group == "Stride"
        else "Original project props    /    Spatial fit at representative poses"
    )
    filters += [
        "drawbox=x=52:y=1487:w=1912:h=1:color=0x3E535F:t=fill",
        label(detail, 52, 1528, 20, color=CAPTION),
        label(
            "Studio lighting    /    Runtime behavior still requires play testing",
            "1964-text_w",
            1528,
            20,
            color=CAPTION,
        ),
    ]
    subprocess.run(
        call
        + [
            "-filter_complex",
            ",".join(filters),
            "-frames:v",
            "1",
            "-update",
            "1",
            "-q:v",
            "2",
            "-pix_fmt",
            "yuvj444p",
            "-y",
            str(output),
        ],
        check=True,
    )
    print(output.name, output.stat().st_size, "bytes")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--samples", type=int, default=16)
    p.add_argument("--group", choices=["Stride", "Handling"])
    p.add_argument("--captions-only", action="store_true")
    args = p.parse_args()
    NEUTRAL.mkdir(parents=True, exist_ok=True)
    for group, views in [("Stride", PAIRS * 2), ("Handling", HANDLING)]:
        if args.group and args.group != group:
            continue
        if not args.captions_only:
            for index, view in enumerate(views):
                photograph(group, index, view, args.samples)
        panel(group, views)


if __name__ == "__main__":
    main()
