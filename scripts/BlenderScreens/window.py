"""Capture one separate Blender inspection window, without desktop access or source edits."""

import re
import sys
import time
import traceback
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
HERE = ROOT / "tmp/blender-mac"
PROJECT = Path(bpy.data.filepath).resolve()
LABEL = sys.argv[sys.argv.index("--") + 1]
if PROJECT.parent != HERE or not re.fullmatch(r"[a-zA-Z0-9_-]+", LABEL):
    raise RuntimeError("Only a private inspection copy is eligible.")
FILE = HERE / (LABEL + ".png")
TICKET = HERE / (LABEL + ".txt")
RIG = PROJECT.stem in {"amara", "rook"}
FACE = PROJECT.stem == "face"
CLOSE_UP = PROJECT.stem.startswith(("case-", "tools-", "gait-"))
WINDOW = bpy.context.window_manager.windows[0]


def note(message):
    with TICKET.open("a") as log:
        print(time.strftime("%H:%M:%S"), message, file=log)


def context(area):
    region = next(r for r in area.regions if r.type == "WINDOW")
    return bpy.context.temp_override(window=WINDOW, area=area, region=region)


def dedicated():
    return (
        Path(bpy.data.filepath).resolve() == PROJECT
        and len(bpy.context.window_manager.windows) == 1
    )


def finish():
    if dedicated():
        note("Closing the inspection window")
        bpy.ops.wm.quit_blender()


def capture():
    if not dedicated():
        return
    try:
        area = next(a for a in WINDOW.screen.areas if a.type == "VIEW_3D")
        with context(area):
            if FILE.exists():
                raise FileExistsError(FILE)
            note(
                str(bpy.ops.screen.screenshot(filepath=str(FILE), check_existing=False))
            )
    except (
        RuntimeError,
        ValueError,
        OSError,
        TypeError,
        StopIteration,
        AttributeError,
        IndexError,
    ):
        note(traceback.format_exc())
    bpy.app.timers.register(finish, first_interval=1.5)


def setup():
    if not dedicated():
        return
    try:
        area = next(a for a in WINDOW.screen.areas if a.type == "VIEW_3D")
        with context(area):
            space = area.spaces.active
            space.show_gizmo = False
            space.overlay.show_overlays = RIG
            space.overlay.show_relationship_lines = False
            space.overlay.show_outline_selected = False
            space.overlay.show_extras = False
            space.overlay.show_floor = False
            space.overlay.show_axis_x = space.overlay.show_axis_y = False
            space.overlay.show_cursor = False
            space.overlay.show_object_origins = False
            space.region_3d.view_perspective = "CAMERA"
            space.region_3d.view_camera_zoom = 20 if RIG or FACE or CLOSE_UP else 12
            space.shading.type = "RENDERED"
            space.shading.use_scene_world_render = True
            space.shading.use_scene_lights_render = True
            if RIG:
                bpy.ops.object.mode_set(mode="POSE")
            note(
                f"{len(WINDOW.scene.objects)} objects. {WINDOW.scene.name}. "
                f"{bpy.context.view_layer.objects.active.name}. Frame {WINDOW.scene.frame_current}."
            )
            area.tag_redraw()
        for editor in WINDOW.screen.areas:
            if editor.type == "PROPERTIES" and (RIG or FACE):
                with context(editor):
                    editor.spaces.active.context = "DATA"
                    editor.tag_redraw()
            if editor.type == "DOPESHEET_EDITOR" and (
                PROJECT.stem == "amara" or PROJECT.stem.startswith(("case-", "gait-"))
            ):
                with context(editor):
                    if bpy.ops.action.view_all.poll():
                        bpy.ops.action.view_all()
        bpy.app.timers.register(
            capture, first_interval=21 if RIG or FACE or CLOSE_UP else 32
        )
    except (
        RuntimeError,
        ValueError,
        OSError,
        TypeError,
        StopIteration,
        AttributeError,
        IndexError,
    ):
        note(traceback.format_exc())
        bpy.app.timers.register(finish, first_interval=2)


note("Opening the inspection window")
bpy.app.timers.register(setup, first_interval=1.4)
