"""Render matched FBX poses against a fixed floor reference. No in-engine frame is used."""

import os
import shutil
import subprocess

from check import DOC, OUT
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from sole_metrics import joints, sole, support, take
from venue_pose import (
    DEFAULT_OUTPUT,
    Quaternion,
    Stage,
    Vector,
    bpy,
    coords,
    material,
    outfit_visibility,
    studio,
)

FRAMES = (54, 61, 68, 75)
WIDTH, HEIGHT = 488, 284


def pose(a, clip):
    for key, i in zip(
        ("Hips", "Thigh_L", "Shin_L", "Foot_L", "Thigh_R", "Shin_R", "Foot_R"),
        (6, 0, 1, 2, 3, 4, 5),
        strict=True,
    ):
        x, y, z, qx, qy, qz, w = clip[i]
        b = a.bones[key]
        q = Quaternion((w, -qx, -qz, -qy))
        tf = q.to_matrix().to_4x4()
        tf.translation = (x, z, y)
        b.matrix = tf
        bpy.context.view_layer.update()
        assert (b.head - tf.translation).length < 0.00003


def floor():
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, -0.0001))
    plane = bpy.context.object
    mat = bpy.data.materials.new("Reference floor")
    mat.use_nodes = True
    mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.22, 0.31, 0.33, 1.0)
    plane.data.materials.append(mat)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, -1.25, 0.0))
    marker = bpy.context.object
    marker.scale = (2.2, 0.018, 1)
    ink = bpy.data.materials.new("Fixed line")
    ink.use_nodes = True
    ink.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.01, 0.11, 0.11, 1.0)
    marker.data.materials.append(ink)


def render(visits):
    visit = next(
        v
        for v in visits
        if v.actor == "Amara"
        and v.source == "PracticeWoman"
        and v.route == "flat"
        and v.fps == 60
        and not v.mirror
    )
    a = Stage(visit.actor)
    a.outfit(-1, style=None, clip=None)
    mat = material(a.body, DEFAULT_OUTPUT / (a.name + "_Atlas.png"))
    outfit_visibility(mat, a.style)
    scene = studio(12)
    scene.render.threads = 4
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.06, 0.093, 0.109, 1)
    cam = scene.camera
    focus = Vector((0, -1.26, 0.316))
    view = Vector((-1, 0, 0.082))
    cam.location = focus + view * 3
    cam.rotation_euler = (-view).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = 1.58
    scene.render.resolution_x, scene.render.resolution_y = WIDTH, HEIGHT
    floor()
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    cap = []
    for row, mode in enumerate(("before", "after")):
        motion = take(visit, mode)
        values = joints(motion)
        lowest, _ = support(sole(motion, visit, 0))
        for col, index in enumerate(FRAMES):
            pose(a, values[index])
            graph = bpy.context.evaluated_depsgraph_get()
            actual = coords(a.body.evaluated_get(graph).data)[:, 2].min()
            assert abs(actual - lowest[index]) < 0.0001, (mode, index, actual, lowest[index])
            path = OUT / f"{mode}-{index}.png"
            scene.render.filepath = str(path)
            bpy.ops.render.render(write_still=True)
            args += ["-i", str(path)]
            x = 48 + col * 500
            y = 483 + row * 401
            gap = round(1000 * lowest[index], 1)
            distance = f"{abs(gap):.1f} mm " + ("above" if gap >= 0 else "below")
            cap.append(label(f"{(index + 1) / 60:.2f} s", x, y, 22, "Arial Bold"))
            cap.append(label(distance, f"{x + WIDTH - 22}-text_w", y, 21, color=GOLD if row == 0 else MINT))

    filters = [
        "".join(f"[{i}:v]" for i in range(8))
        + "xstack=inputs=8:layout="
        + "|".join(f"{i % 4 * 500}_{i // 4 * 401}" for i in range(8))
        + f":fill=0x{DARK}",
        f"pad=2084:978:48:157:color=0x{DARK}",
        label("PULSE", 48, 72, 42, "Arial Black", MINT),
        label("Amara     /     Ground contact through one step", 253, 72, 37, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "2036-text_w", 49, 20, "Arial Bold", MINT),
        label("Managed pose study    /    Unity review pending", "2036-text_w", 80, 20, color=CAPTION),
        label("BEFORE", 48, 135, 22, "Arial Bold", GOLD),
        label("The shoes slide and both leave the floor", 190, 135, 23),
        label("AFTER", 48, 536, 22, "Arial Bold", MINT),
        label("One sole rolls across the fixed line as the other foot swings through", 190, 536, 23),
        *cap,
        label(
            "Fixed camera   /   The line marks the same place in every frame. Distances show the lowest point of either shoe.",
            48,
            943,
            22,
            color=CAPTION,
        ),
        label("1.18 m/s    /    60 Hz", "2036-text_w", 943, 23, "Arial Bold", MINT),
    ]
    DOC.mkdir(exist_ok=True, parents=True)
    subprocess.run(
        args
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
            str(DOC / "Step.jpg"),
        ],
        check=True,
    )
