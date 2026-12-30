"""Render two runs of the same seeded companion pair with the project's CPU venue renderer."""

import os
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Companions"))
from pram import OUT

# isort: split
from cast import DOC
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from portraits import Frame, Scene, assemble, draw, posed
from poses import traces

F = OUT / "companion-motion"
FRAMES = (60, 75, 180, 390, 450)


def image(tag, scene, venue, rows, frame):
    pair = [q for q in rows if q.frame == frame]
    assert [q.name for q in pair] == ["Ethan", "Lucas"]
    path = F / f"{tag}-{frame}.png"
    if "--captions-only" not in sys.argv:
        pieces = list(venue)
        for row in pair:
            pieces.extend(posed(row))
        view = Frame(scene, pieces)
        mask = np.array([piece.label in ("Ethan", "Lucas") for piece in view.parts])[view.part]
        cast = view.rays.run

        def two_sided(starts, directions, *args, **kwargs):
            hit = cast(starts, directions, *args, **kwargs)
            visible = (hit["primID"] >= 0) & mask[hit["primID"]]
            hit["Ng"][visible] = -directions[visible]
            return hit

        view.rays.run = two_sided
        draw(view, (-5.62, 1.38, -18.51), (-7.18, 1.27, -19.81), 57, 454, 2, path)
    return path, pair


def panel():
    docs = DOC / "CompanionArms"
    docs.mkdir(parents=True, exist_ok=True)
    scene = Scene(4)
    venue = [] if "--captions-only" in sys.argv else list(assemble(scene))
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    command = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    captions = []
    for tag in ("legacy", "fitted"):
        rows = traces(F / f"{tag}-exam-4-190.tsv")
        for index, frame in enumerate(FRAMES):
            path, (a, b) = image(tag, scene, venue, rows, frame)
            command.extend(["-i", str(path)])
            if tag == "fitted":
                x = 37 + index * 468
                captions += [
                    label(
                        f"{frame / 60:.2f} s     /     Frame {frame}", x, 974, 22, "Courier New Bold", MINT
                    ),
                    label(f"{a.action}   /   {b.action}", x, 1011, 26, "Arial Bold"),
                ]
    filters = [
        "".join(f"[{i}:v]" for i in range(10))
        + "xstack=inputs=10:layout="
        + "|".join(f"{i % 5 * 468}_{i // 5 * 430}" for i in range(10))
        + f":fill=0x{DARK}",
        f"pad=2400:1164:37:168:color=0x{DARK}",
        label("PULSE", 37, 64, 42, "Arial Black", MINT),
        label("North Ridge   /   Ethan and Lucas", 230, 64, 40, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "2360-text_w", 44, 22, "Arial Bold", MINT),
        label("Offline pose study   /   Unity review pending", "2360-text_w", 79, 23, color=CAPTION),
        label("BEFORE", 37, 133, 25, "Courier New Bold", GOLD),
        label(
            "The left arm cycles through every turn. The right joins while talking.",
            214,
            133,
            26,
            "Arial Bold",
        ),
        label("AFTER", 37, 562, 25, "Courier New Bold", MINT),
        label("The speaker lifts one hand briefly while the other rests.", 214, 562, 26, "Arial Bold"),
        *captions,
        "drawbox=x=37:y=1043:w=2326:h=1:color=0x3E535F:t=fill",
        label("Adult talking frames with both palms forward", 37, 1093, 25, "Arial Bold"),
        label("39.7 percent before    /    0 percent after", 37, 1131, 26, "Arial Bold", MINT),
        label(
            "Visit 190    /    Isolated pair at 60 Hz    /    Labels follow Ethan then Lucas",
            "2360-text_w",
            1092,
            23,
            color=CAPTION,
        ),
        label(
            "112 sampled openings across five rooms    /    Forward threshold of half an arm length",
            "2360-text_w",
            1130,
            23,
            color=CAPTION,
        ),
    ]
    subprocess.run(
        [
            *command,
            "-filter_complex",
            ",".join(filters),
            "-frames:v",
            "1",
            "-update",
            "1",
            "-q:v",
            "3",
            "-pix_fmt",
            "yuvj444p",
            "-y",
            str(docs / "CompanionCycle.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    panel()
