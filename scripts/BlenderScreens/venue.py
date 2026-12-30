"""Assemble private, native Blender inspection copies. All external inputs are read only."""

import sys

sys.dont_write_bytecode = True
from pathlib import Path

import bpy

root = Path(__file__).resolve().parents[2]
here = root / "tmp/blender-mac"
if not bpy.app.background:
    raise RuntimeError("Use an isolated bpy process only.")
here.mkdir(exist_ok=True, parents=True)
sys.path.insert(0, str(root / "scripts/ShowcaseLens"))
from framing import SHOTS
from paths_cast import visits
from sets import location, read_fbx
from studio import set_eye, setup
from visitors import people

packs = visits()
for key in sys.argv[1:]:
    shot = next(s for s in SHOTS if s.id == key)
    i = shot.scene
    parts = location(i)
    scene, objects = setup(i, parts, 1728, 8)
    t = set_eye(scene, shot, shot.preview)
    scene.cycles.preview_samples = 6
    scene.cycles.use_preview_denoising = True
    scene.cycles.device = "CPU"
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 4
    scene.render.filepath = "//Preview-"
    with people(packs[i], shot, t, parts, objects):
        for o in scene.objects:
            if o.hide_render:
                o.hide_viewport = True
            o.select_set(False)
        scene.camera.select_set(True)
        bpy.context.view_layer.objects.active = scene.camera
        bpy.context.view_layer.update()
        out = here / (key + ".blend")
        assert not out.exists()
        bpy.ops.wm.save_as_mainfile(
            filepath=str(out), compress=True, check_existing=False
        )
        print(
            "SAVED",
            out.name,
            len(scene.objects),
            "objects",
            len(bpy.data.armatures),
            "armatures",
            flush=True,
        )
    read_fbx.cache_clear()
