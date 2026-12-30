"""Offline comparison of settled gestures with both versions of the glove placement."""

import os
import shutil
import subprocess
import sys

import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
from geometry import DEFAULT_OUTPUT, DOC, OUT, Diner, tilt
from profiles import fit

# isort: split
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from review import material, studio


def render(name, key, view):
    actor = Diner(name)
    site, outward, axis = actor.sample(key, "distress", 35)
    glove = actor.gloves[key]
    material(actor.near, DEFAULT_OUTPUT / (name + "_Atlas.png"))
    camera = studio(14)
    camera.render.threads = 4
    camera.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.019, 0.035, 0.044, 1.0)
    centre = site - outward * 0.068 if key == "backblows" else site
    direction = Vector(view).normalized()
    camera.camera.location = centre + direction * 3.0
    camera.camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    camera.camera.data.ortho_scale = 0.54 if key == "backblows" else 0.4
    camera.render.resolution_x = 690
    camera.render.resolution_y = 376
    for tag, (depth, pitch, yaw) in (("before", (0, 0, 0)), ("after", fit(name, key))):
        glove.place(site - outward * depth, axis @ tilt(pitch, yaw))
        camera.render.filepath = str(OUT / f"{name}-{tag}.png")
        bpy.ops.render.render(write_still=True)


def panel():
    OUT.mkdir(parents=True, exist_ok=True)
    DOC.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for name, key, view in [
        ("Olivia", "backblows", (-1, 0.09, 0.025)),
        ("Evelyn", "thrusts", (1, -0.12, 0.04)),
    ]:
        if "--captions-only" not in sys.argv:
            render(name, key, view)
        for tag in ("before", "after"):
            args += ["-i", str(OUT / f"{name}-{tag}.png")]
    filters = [
        f"[0:v][1:v][2:v][3:v]xstack=inputs=4:layout=0_0|706_0|0_460|706_460:fill=0x{DARK}",
        f"pad=1476:1096:40:137:color=0x{DARK}",
        label("PULSE", 40, 61, 40, "Arial Black", MINT),
        label("Diner   /   Assisted gestures", 220, 60, 37, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1436-text_w", 41, 19, "Arial Bold", MINT),
        label("Offline fit study    /    Unity review pending", "1436-text_w", 72, 19, color=CAPTION),
        label("BEFORE    /    Glove centred on the target", 40, 114, 22, "Arial Bold", GOLD),
        label("AFTER    /    Glove fitted to the cast", 746, 114, 22, "Arial Bold", MINT),
        label("Olivia    /    74.9 mm gap at the upper back", 40, 552, 23, "Arial Bold"),
        label("Olivia    /    Palm follows the shirt", 746, 552, 23, "Arial Bold"),
        label("Evelyn    /    14.5 mm overlap at the abdomen", 40, 1011, 23, "Arial Bold"),
        label("Evelyn    /    Thumb stays visible", 746, 1011, 23, "Arial Bold"),
        "drawbox=x=40:y=1034:w=1396:h=1:color=0x3E535F:t=fill",
        label("DistressLoop    /    Frame 35    /    Near mesh", 40, 1072, 20, color=CAPTION),
        label("Settled desktop pose    /    Fixed camera per pair", "1436-text_w", 1072, 20, color=CAPTION),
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
            str(DOC / "DinerContact.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    panel()
