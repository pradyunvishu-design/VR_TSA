"""Render the imported trainer and clothed lead at the same hold, before and after adjustment."""

import os
import shutil
import subprocess
import sys

import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
from contact import DEFAULT_OUTPUT, FRONT, OUT, ROOT, CafeLead
from probe import scene

# isort: split
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from review import material, studio

DOC = ROOT / "Design/PracticeDevelopment/Immersive/ClinicalFit"


def render(name):
    source, takes = scene(0)
    actor = CafeLead(name, source)
    base, normal = actor.sample(takes["distress"][0], 35)
    material(actor.levels[0], DEFAULT_OUTPUT / (name + "_Atlas.png"))
    view = studio(16)
    centre = base + normal * 0.129
    direction = Vector((0.14, -1.0, 0.18)).normalized()
    view.camera.location = centre + direction * 3.0
    view.camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    view.camera.data.ortho_scale = 0.429
    view.render.resolution_x = 690
    view.render.resolution_y = 376
    for tag, radius, front in [
        ("before", actor.original, actor.original_front),
        ("after", actor.radius, actor.front),
    ]:
        actor.trainer.place(base + FRONT * (front - actor.front) + normal * radius, normal)
        view.render.filepath = str(OUT / f"{name}-{tag}.png")
        bpy.ops.render.render(write_still=True)


def panel():
    DOC.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for name in ("Olivia", "Ethan"):
        if "--captions-only" not in sys.argv:
            render(name)
        for stage in ("before", "after"):
            args += ["-i", str(OUT / f"{name}-{stage}.png")]
    filters = [
        f"[0:v][1:v][2:v][3:v]xstack=inputs=4:layout=0_0|706_0|0_460|706_460:fill=0x{DARK}",
        f"pad=1476:1096:40:137:color=0x{DARK}",
        label("PULSE", 40, 61, 40, "Arial Black", MINT),
        label("Café   /   Trainer contact", 220, 60, 37, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1436-text_w", 41, 19, "Arial Bold", MINT),
        label("Offline fit study    /    Unity review pending", "1436-text_w", 72, 19, color=CAPTION),
        label("BEFORE    /    Height estimate", 40, 114, 22, "Arial Bold", GOLD),
        label("AFTER    /    Measured trouser surface", 746, 114, 22, "Arial Bold", MINT),
        label("Olivia    /    31.0 mm gap", 40, 552, 23, "Arial Bold"),
        label("Olivia    /    Orange end meets fabric", 746, 552, 23, "Arial Bold"),
        label("Ethan    /    28.3 mm gap", 40, 1011, 23, "Arial Bold"),
        label("Ethan    /    Orange end meets fabric", 746, 1011, 23, "Arial Bold"),
        "drawbox=x=40:y=1034:w=1396:h=1:color=0x3E535F:t=fill",
        label("CafeDistress    /    Frame 35    /    Near mesh", 40, 1072, 20, color=CAPTION),
        label(
            "Uncapped training prop    /    Same camera and angle", "1436-text_w", 1072, 20, color=CAPTION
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
            str(DOC / "TrainerContact.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    panel()
