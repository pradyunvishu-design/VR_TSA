"""Blender inspection copies made from the field kit assets, including real hinge samples."""

import itertools
import json
import math
import subprocess
import sys
import tempfile
from pathlib import Path

import bpy
from inspect_rigs import SCRIPTS, WORK, select
from mathutils import Vector

sys.path[:0] = [str(SCRIPTS / "InstrumentArt"), str(SCRIPTS / "PracticeQA")]

import compile as qa
import preview

TOOLS = {
    "trainer": ("Trainer and call", "Guard"),
    "trauma": ("Dressings and fasteners", "Lock"),
    "recovery": ("Transport case", "Lid"),
    "winter": ("Trail supplies", "Body"),
    "hands": ("Practice hands", "Body"),
}


def samples():
    with tempfile.TemporaryDirectory(prefix="pulse-lid-") as folder:
        work = qa.WORK = Path(folder)
        refs = list(
            (qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll")
        )
        out = work / "Samples.dll"
        asset = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts/FieldKit/KitMechanism.cs"
        qa.compile_cs(
            out,
            [asset, Path(__file__).with_name("LidTrack.cs")],
            refs,
            [],
            executable=True,
        )
        out.with_suffix(".runtimeconfig.json").write_text(
            json.dumps(
                {
                    "runtimeOptions": {
                        "tfm": "net8.0",
                        "framework": {
                            "name": "Microsoft.NETCore.App",
                            "version": "8.0.0",
                        },
                    }
                }
            )
        )
        run = subprocess.check_output(
            [qa.DOTNET, out], cwd=work, env=qa.environment(), text=True
        )
        angles = list(map(float, run.splitlines()))
        assert len(angles) == 33 and angles[0] == 0 and angles[-1] == 104
        assert all(x < y for x, y in itertools.pairwise(angles))
        return angles


def setup(label):
    sc = bpy.context.scene
    sc.name = label
    sc.render.engine = "CYCLES"
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 1000
    sc.render.resolution_percentage = 100
    sc.render.threads_mode = "FIXED"
    sc.render.threads = 4
    sc.render.fps = 60
    sc.render.filepath = "//Proof-"
    sc.cycles.device = "CPU"
    sc.cycles.preview_samples = 12
    sc.cycles.use_preview_denoising = True
    sc.cycles.max_bounces = 4
    sc.camera.data.passepartout_alpha = 1
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    return sc


def write(name, subject):
    path = WORK / (name + ".blend")
    if path.exists():
        raise FileExistsError(path)
    select(subject)
    bpy.context.view_layer.update()
    assert "FINISHED" in bpy.ops.wm.save_as_mainfile(
        filepath=str(path), check_existing=False, compress=True
    )
    print("Saved", name, subject.name)


def bounds():
    """Check the visible gear itself, not unrelated lights or the studio floor."""
    scene = bpy.context.scene
    camera = scene.camera
    span = camera.data.ortho_scale
    height = span * scene.render.resolution_y / scene.render.resolution_x
    corners = []
    for obj in scene.objects:
        if obj.type != "MESH" or not obj.parent or obj.hide_render or obj.hide_get():
            continue
        local = camera.matrix_world.inverted() @ obj.matrix_world
        for vert in obj.data.vertices:
            v = local @ vert.co
            corners.extend([0.5 - abs(v.x) / span, 0.5 - abs(v.y) / height])
    return min(corners)


def open_case(wide=True):
    track = samples()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    preview.arrange("closed", preview.DEST)
    preview.setup_source()
    sc = setup("Response kit | Hinge test")
    sc.frame_start = 1
    sc.frame_end = len(track)
    cam = sc.camera
    focus = Vector((0, 0.085, 0.175))
    cam.location = (0.43, -1.31, 1.48)
    cam.rotation_euler = (focus - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = 1.55 if wide else 1.32
    if wide:
        cam.location += cam.rotation_euler.to_matrix() @ Vector((0, 0.05, 0))
    lid = bpy.data.objects["kit - Lid"]
    start = lid.rotation_euler.copy()
    for frame, value in enumerate(track, 1):
        lid.rotation_euler.x = start.x - math.radians(value)
        lid.keyframe_insert("rotation_euler", frame=frame, group="Case angle")
    lid.animation_data.action.name = "Response case | 60 Hz opening"
    sc.timeline_markers.new("Latch", frame=1)
    sc.timeline_markers.new("Access", frame=len(track))
    true_pivot = bpy.data.objects["Hinge"].matrix_world.translation.copy()
    margins = []
    for frame in range(1, len(track) + 1):
        sc.frame_set(frame)
        margins.append(bounds())
        assert (lid.matrix_world.translation - true_pivot).length < 1e-5
        assert (
            abs(lid.rotation_euler.x - start.x + math.radians(track[frame - 1])) < 1e-5
        )
    print(f"Minimum edge margin {min(margins):.2%}")
    if wide:
        assert min(margins) > 0.02, margins
    print("PASS 33 C# frames, 0 to 104 degrees. Hinge fixed throughout.")
    for frame, name in ((1, "case-closed"), (17, "case-travel"), (33, "case-ready")):
        sc.frame_set(frame)
        write(name + "-wide" if wide else name, lid)


def tools(name):
    label, part = TOOLS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    preview.arrange(name, preview.DEST)
    setup(label)
    pieces = [
        p
        for p in bpy.context.scene.objects
        if p.type == "MESH" and p.parent and not p.hide_get()
    ]
    current = next(
        (p for p in pieces if p.name.split(".")[0] == part),
        max(pieces, key=lambda x: len(x.data.polygons)),
    )
    assert bounds() > 0.02
    write("tools-" + name, current)


if __name__ == "__main__":
    if not bpy.app.background:
        raise RuntimeError("Use a private Blender Python process.")
    WORK.mkdir(exist_ok=True, parents=True)
    for item in sys.argv[1:]:
        if item in ("case", "initial"):
            open_case(item == "case")
        else:
            tools(item)
