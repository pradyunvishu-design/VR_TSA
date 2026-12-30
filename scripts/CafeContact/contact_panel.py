"""Export matched Blender frames at the trainer sound event."""

import math
import os
import shutil
import subprocess

import bpy
from check import DOC, OUT
from contact import DEFAULT_OUTPUT
from mathutils import Matrix, Vector
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from review import material, studio


def render_pose(lead, frame, eye, look, step, target):
    if step == "before":
        material(lead.levels[0], DEFAULT_OUTPUT / (lead.name + "_Atlas.png"))
        view = studio(14)
        view.render.threads = 4
        view.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.019, 0.035, 0.044, 1.0)
    view = bpy.context.scene
    for obj, rest in lead.trainer.parts:
        obj.matrix_world = Matrix(frame @ rest)
    view.camera.data.type = "PERSP"
    view.camera.data.sensor_fit = "VERTICAL"
    view.camera.data.lens = view.camera.data.sensor_height / (2 * math.tan(math.radians(56 / 2)))
    view.render.resolution_x = 896
    view.render.resolution_y = 504
    view.camera.location = Vector(eye)
    view.camera.rotation_euler = Vector(look).to_track_quat("-Z", "Y").to_euler()
    view.render.filepath = str(OUT / ("click-" + step + ".png"))
    bpy.ops.render.render(write_still=True)
    # This second view changes only the lens and makes the axial gap visible.
    view.camera.data.type = "ORTHO"
    view.camera.data.sensor_fit = "AUTO"
    view.camera.data.ortho_scale = 0.93
    view.render.resolution_y = 346
    offset = Vector((0.18, -2.0, 0.15))
    view.camera.location = Vector(target) + Vector((0.174, 0, 0.036)) + offset
    view.camera.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()
    view.render.filepath = str(OUT / ("detail-" + step + ".png"))
    bpy.ops.render.render(write_still=True)


def label_panel(original_gap):
    DOC.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    for angle in ("click", "detail"):
        for step in ("before", "click"):
            args += ["-i", str(OUT / (angle + "-" + step + ".png"))]
    filters = [
        f"[0:v][1:v][2:v][3:v]xstack=inputs=4:layout=0_0|912_0|0_520|912_520:fill=0x{DARK}",
        f"pad=1888:1136:40:140:color=0x{DARK}",
        label("PULSE", 40, 62, 40, "Arial Black", MINT),
        label("Switchback Coffee   /   The activation click", 223, 61, 36, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1848-text_w", 42, 20, "Arial Bold", MINT),
        label("Managed input replay    /    Unity review pending", "1848-text_w", 71, 20, color=CAPTION),
        label("BEFORE    /    Click at the start of the reach", 40, 116, 24, "Arial Bold", GOLD),
        label("AFTER    /    Click at the first contact with the thigh", 952, 116, 24, "Arial Bold", MINT),
        label(f"Orange tip still {original_gap:.1f} mm from the target", 40, 1052, 26, "Arial Bold"),
        label("The three-second hold starts here", 952, 1052, 26, "Arial Bold"),
        "drawbox=x=40:y=1076:w=1808:h=1:color=0x3E535F:t=fill",
        label(
            "Amara    /    CafeDistress frame 35    /    Near mesh    /    60 Hz",
            40,
            1114,
            21,
            color=CAPTION,
        ),
        label(
            "Guided camera above    /    Same poses from the front below",
            "1848-text_w",
            1114,
            21,
            color=CAPTION,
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
            str(DOC / "TrainerClick.jpg"),
        ],
        check=True,
    )
