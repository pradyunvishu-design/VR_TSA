#!/usr/bin/env python3
"""Build a labelled offline proof sheet from genuine seated reimport views."""

import os
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from cast import DOC, OUT
from panel import label, DARK, MINT, CAPTION, GOLD, TOOLS

DETAILS = [
    ("Book", "Sofia   /   Open paperback", 125, "The table hides her lower page and sleeves"),
    ("Coffee", "Daniel   /   Cup at rest", 175, "The guest’s cup is below the table"),
    ("Sip", "Daniel   /   Drinking", 90, "Fingers pass through the cup near his nose"),
    ("Menu", "Amara   /   Lunch menu", 175, "The near edge cuts across her menu"),
    ("Bite", "Olivia   /   Sandwich", 125, "Three fingers rise through the bread"),
    ("Lunch", "Olivia + Daniel   /   Lunch", 60, "The guest opposite makes a one-handed gesture"),
]


def render(title, name, tag, descriptions):
    DOC.mkdir(parents=True, exist_ok=True)
    output = DOC / (name + ".jpg")
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    call = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for key, *_ in DETAILS:
        call += ["-i", str(OUT / f"{tag}-{key}.png")]
    filters = [
        "".join(f"[{i}:v]" for i in range(6))
        + "xstack=inputs=6:layout="
        + "|".join(f"{i % 3 * 660}_{i // 3 * 582}" for i in range(6))
        + f":fill=0x{DARK}",
        f"pad=2064:1358:52:114:color=0x{DARK}",
        label("PULSE", 52, 73, 42, "Arial Black", MINT),
        "drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill",
        label(title, 275, 73, 39, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "2012-text_w", 48, 20, "Arial Bold", MINT),
        label("Unity review pending", "2012-text_w", 80, 21, color=CAPTION),
    ]
    for i, ((view, person, frame, _), description) in enumerate(zip(DETAILS, descriptions, strict=True)):
        x, y = 52 + i % 3 * 660, 630 + i // 3 * 582
        filters += [
            label(f"F{frame:03d}", x, y - 1, 22, "Courier New Bold", GOLD if tag == "baseline" else MINT),
            label(person, x + 81, y, 27, "Arial Bold"),
            label(description, x + 81, y + 33, 22, color=CAPTION),
        ]
    filters += [
        "drawbox=x=52:y=1289:w=1960:h=1:color=0x3E535F:t=fill",
        label(
            "Switchback Coffee   /   Relay Hall     •     Visit 180    /    60 Hz managed pose trace",
            52,
            1330,
            20,
            color=CAPTION,
        ),
        label(
            "Reimported meshes and textures    /    Approximate lighting",
            "2012-text_w",
            1330,
            20,
            color=CAPTION,
        ),
    ]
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
    import argparse

    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--baseline", action="store_true")
    if p.parse_args().baseline:
        render("Seated interactions    /    Baseline", "Baseline", "baseline", [t[-1] for t in DETAILS])
    else:
        render(
            "Seated interactions    /    Fitted grips",
            "Seated",
            "fitted",
            [
                "Both hands support the paperback above the table",
                "Two hands cradle the cup by the window",
                "The cup tilts only near his lips",
                "The menu clears the communal table",
                "Her palm supports the bread as the corner rises",
                "His free hand gestures above the table",
            ],
        )
