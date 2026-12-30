#!/usr/bin/env python3
"""Render the family comparison at controlled frames from the companion pose trace."""

import os
import sys
import shutil
import subprocess
import numpy as np

sys.dont_write_bytecode = True
from pram import F, sleeper
from cast import DOC
from poses import traces
from portraits import Scene, Frame, draw, assemble, posed
from panel import TOOLS, label, MINT, DARK, CAPTION, GOLD

SHOTS = [
    ("original", 0, "Marcus", "Lucas", 206, 60, (-5.62, 1.38, -18.51), (-7.18, 1.27, -19.81), 57),
    ("current", 0, "Marcus", "Lucas", 206, 60, (-5.62, 1.38, -18.51), (-7.18, 1.27, -19.81), 57),
    ("current", 1, "Amara", "Ava", 188, 225, (-5.15, 1.72, -18.63), (-7.59, 1.03, -19.86), 71),
    ("current", 4, "Ethan", "Lucas", 190, 75, (-5.62, 1.38, -18.51), (-7.18, 1.27, -19.81), 57),
]
TITLES = [
    ("BEFORE", "Switchback Coffee    /    Marcus and Lucas"),
    ("AFTER", "Switchback Coffee    /    Marcus and Lucas"),
    ("AFTER", "Relay Hall    /    Amara and Ava beside Isla"),
    ("AFTER", "North Ridge    /    Ethan and Lucas"),
]


def render(index, mode, venue, adult, child, seed, frame, eye, target, fov):
    rows = [r for r in traces(F / f"{mode}-{venue}-{adult}-{child}.tsv") if r.frame == frame]
    assert len(rows) == 2 and all(r.seed == seed for r in rows)
    scene = Scene(venue)
    pieces = list(assemble(scene))
    people = [adult, child]
    if venue in (0, 1):
        pieces.append(sleeper())
        people.append("Isla")
    for row in rows:
        pieces.extend(posed(row))
    view = Frame(scene, pieces)
    mask = np.array([piece.label in people for piece in view.parts])[view.part]
    cast = view.rays.run

    def two_sided(starts, directions, *args, **kwargs):
        hit = cast(starts, directions, *args, **kwargs)
        visible = (hit["primID"] >= 0) & mask[hit["primID"]]
        hit["Ng"][visible] = -directions[visible]
        return hit

    view.rays.run = two_sided
    draw(view, eye, target, fov, 760, 2, F / f"pair-{index}.png")


def panel():
    folder = DOC / "Companions"
    folder.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for i in range(4):
        args.extend(["-i", str(F / f"pair-{i}.png")])
    filters = [
        f"[0:v][1:v][2:v][3:v]xstack=inputs=4:layout=0_0|778_0|0_664|778_664:fill=0x{DARK}",
        f"pad=1634:1502:48:120:color=0x{DARK}",
        label("PULSE", 48, 76, 42, "Arial Black", MINT),
        "drawbox=x=238:y=40:w=2:h=43:color=0x3E535F:t=fill",
        label("Looking at a companion", 269, 76, 41, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1586-text_w", 50, 20, "Arial Bold", MINT),
        label("Unity review pending", "1586-text_w", 83, 22, color=CAPTION),
    ]
    for i, (tag, title) in enumerate(TITLES):
        x = 48 + 778 * (i % 2)
        y = 722 + 664 * (i // 2)
        filters.extend(
            [
                label(tag, x, y, 23, "Courier New Bold", MINT if i else GOLD),
                label(title, x + 106, y, 26, "Arial Bold"),
                label(
                    f"Visit {SHOTS[i][4]}    /    Frame {SHOTS[i][5]} at 60 Hz",
                    x + 106,
                    y + 30,
                    20,
                    color=CAPTION,
                ),
            ]
        )
    filters.extend(
        [
            "drawbox=x=48:y=1440:w=1538:h=1:color=0x3E535F:t=fill",
            label("Controlled gesture timing    /    Original meshes", 48, 1480, 21, color=CAPTION),
            label("Offline replay    /    Approximate lighting", "1586-text_w", 1480, 21, color=CAPTION),
        ]
    )
    subprocess.run(
        [
            *args,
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
            str(folder / "Companions.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    if "--captions-only" not in sys.argv:
        for index, shot in enumerate(SHOTS):
            render(index, *shot)
    panel()
