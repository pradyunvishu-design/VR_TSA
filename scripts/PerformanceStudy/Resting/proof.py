#!/usr/bin/env python3
"""Render the three post-fit settings and matched before/after hand details."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from cast import DOC, OUT
from poses import traces
from portraits import SHOTS, render
from panel import label, DARK, MINT, CAPTION, GOLD, TOOLS

SHOTS.update(
    {
        "Manifest": (2, [1], 60, (2.048, 1.35, -25.202), (1.154, 0.781, -24.73), 44),
        "Drawing": (3, [1], 60, (-2.19, 1.269, -25.256), (-1.061, 0.77, -24.866), 43),
        "Lap": (4, [1], 60, (5.96, 1.18, -24.22), (6.60, 0.77, -25.02), 40),
    }
)
COLUMNS = (
    ("Checkin", "Manifest", "Parcel Exchange", "Olivia"),
    ("Plans", "Drawing", "Workshop", "Amara"),
    ("Bench", "Lap", "North Ridge", "Daniel"),
)
ROWS = (("ROOM", "seated.tsv"), ("BEFORE", "first-fit.tsv"), ("AFTER", "seated.tsv"))


def proof(reuse=False):
    (OUT / "resting").mkdir(exist_ok=True)
    doc = DOC / "Resting"
    doc.mkdir(parents=True, exist_ok=True)
    frames = []
    for label_text, key in ROWS:
        rows = traces(key)
        for wide, close, _, person in COLUMNS:
            shot = wide if label_text == "ROOM" else close
            room, _, frame, *_ = SHOTS[shot]
            guest = next(r for r in rows if (r.venue, r.seat, r.seed, r.frame) == (room, 1, 180, frame))
            assert guest.name == person
            prefix = "resting/" + label_text
            frames.append(OUT / f"{prefix}-{shot}.png")
            if not reuse:
                render(room, rows, shot, 604, 2, prefix)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for frame in frames:
        call += ["-i", str(frame)]
    filters = [
        "".join(f"[{k}:v]" for k in range(9))
        + "xstack=inputs=9:layout="
        + "|".join(f"{k % 3 * 622}_{k // 3 * 466}" for k in range(9))
        + f":fill=0x{DARK}",
        f"pad=2034:1626:144:166:color=0x{DARK}",
        label("PULSE", 43, 72, 40, "Arial Black", MINT),
        "drawbox=x=232:y=38:w=2:h=44:color=0x3E535F:t=fill",
        label("Resting posture    /    Hands on the lap", 265, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1992-text_w", 48, 20, "Arial Bold", MINT),
        label("Unity review pending", "1992-text_w", 80, 21, color=CAPTION),
    ]
    for index, (tag, _) in enumerate(ROWS):
        filters.append(
            label(tag, 33, 398 + index * 466, 22, "Courier New Bold", GOLD if index == 1 else MINT)
        )
    for index, (_, _, venue, who) in enumerate(COLUMNS):
        filters.append(label(venue + "   /   " + who, 144 + 622 * index, 140, 28, "Arial Bold"))
    filters.extend(
        [
            label(
                "Visit 180    /    Frame 60    /    Managed trace at 60 Hz", 144, 1594, 21, color=CAPTION
            ),
            label(
                "Matched views    /    Original meshes    /    Approximate lighting",
                "1992-text_w",
                1594,
                21,
                color=CAPTION,
            ),
        ]
    )
    output = doc / "Resting.jpg"
    subprocess.run(
        [
            *call,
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


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captions-only", action="store_true")
    proof(parser.parse_args().captions_only)
