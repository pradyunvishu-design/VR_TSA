"""Matched reimport frames at the settled desktop poses."""

import os
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True

from check import DOC, OUT
from reimport import UP, F, Trail, managed

# isort: split
from mathutils import Vector
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label

SHOTS = (("Amara", "shelter"), ("Marcus", "protect"))


def frames():
    OUT.mkdir(parents=True, exist_ok=True)
    with managed() as query:
        for name, key in SHOTS:
            trail = Trail(name)
            old, new, obstacles = trail.sample(key, "distress", 35, query)
            pack = trail.packs[key]
            assert pack.touches(obstacles, old)
            assert not pack.touches(obstacles, new)
            actor = trail.actor
            drape = key == "shelter"
            focus = actor.j("Chest") + UP * 0.068 + F * 0.106 if drape else Vector(old) + F * 0.035
            for tag, point in (("before", old), ("after", new)):
                pack.place(point)
                actor.draw(
                    name + "-" + tag,
                    scale=0.98 if drape else 0.54,
                    view=(0.66, -1, 0.17) if drape else (-0.74, -1, 0.26),
                    centre=focus,
                    width=640,
                    height=494,
                    quality=16,
                )


def labels():
    DOC.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for name, _ in SHOTS:
        for tag in ("before", "after"):
            args += ["-i", str(OUT / (name + "-" + tag + ".png"))]
    filters = [
        f"[0:v][1:v][2:v][3:v]xstack=inputs=4:layout=0_0|654_0|0_572|654_572:fill=0x{DARK}",
        f"pad=1374:1320:40:127:color=0x{DARK}",
        label("PULSE", 40, 60, 40, "Arial Black", MINT),
        label("North Ridge   /   Winter layers", 220, 59, 36, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1334-text_w", 39, 19, "Arial Bold", MINT),
        label("Offline fit study    /    Unity review pending", "1334-text_w", 69, 19, color=CAPTION),
        label("BEFORE    /    Pack centred on the socket", 40, 109, 22, "Arial Bold", GOLD),
        label("AFTER    /    Pack follows the cast", 694, 109, 22, "Arial Bold", MINT),
        label("Amara    /    Folded wrap crosses the sleeve", 40, 657, 22, "Arial Bold"),
        label("Amara    /    Wrap clears the arm and face", 694, 657, 22, "Arial Bold"),
        label("Marcus    /    Fingers pass through the pack", 40, 1229, 22, "Arial Bold"),
        label("Marcus    /    The gauze sits clear of the fingers", 694, 1229, 22, "Arial Bold"),
        "drawbox=x=40:y=1253:w=1294:h=1:color=0x3E535F:t=fill",
        label("TrailDistress    /    Frame 35    /    Near mesh", 40, 1294, 20, color=CAPTION),
        label(
            "Settled desktop pose    /    Matched camera per pair", "1334-text_w", 1294, 20, color=CAPTION
        ),
    ]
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
            str(DOC / "WinterLayers.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    if "--captions-only" not in sys.argv:
        frames()
    labels()
