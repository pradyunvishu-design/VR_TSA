"""Bake two short foot-contact inspections from matching C# transform traces.

Requires the full GaitStudy reimport and the isolated Blender Python environment.
Copies go to tmp only. No GameObject, imported clip or Unity asset is changed.
"""

import sys

from inspect_rigs import SCRIPTS, WORK, orient, select

sys.path.insert(0, str(SCRIPTS / "GaitStudy"))
# Import the replay first. It registers the rig and venue helper paths.
from reimport import bpy, cases

# isort: split
from mathutils import Vector
from proof import (
    DEFAULT_OUTPUT,
    Stage,
    floor,
    joints,
    material,
    outfit_visibility,
    pose,
    studio,
    take,
)

BONES = ("Hips", "Thigh_L", "Shin_L", "Foot_L", "Thigh_R", "Shin_R", "Foot_R")
FOCUS = 76


def prepare(revision):
    file = WORK / ("gait-" + revision + ".blend")
    if file.exists():
        raise FileExistsError("Select a fresh private directory before re-running.")
    case = next(
        v
        for v in cases(60, False, False)
        if v.actor == "Amara" and v.route == "flat" and v.source == "PracticeWoman"
    )
    clip = joints(take(case, revision))
    actor = Stage(case.actor)
    actor.outfit(-1, style=None, clip=None)
    skin = material(actor.body, DEFAULT_OUTPUT / (actor.name + "_Atlas.png"))
    outfit_visibility(skin, actor.style)
    scene = studio(12)
    orient(scene, (0, -1.46, 0.31), 1.34, -90)
    focus = Vector((0, -1.46, 0.31))
    camera = scene.camera
    camera.location = focus + Vector((-3.60, -0.12, 0.279))
    camera.rotation_euler = (
        (focus - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (
        0.06,
        0.093,
        0.109,
        1,
    )
    floor()
    bpy.context.object.name = "Fixed line at 1.25 m"
    for item in scene.objects:
        if item.hide_render:
            item.hide_viewport = True
    rig = actor.rig
    rig.name = "Amara | " + ("fitted steps" if revision == "after" else "previous walk")
    scene.name = "Amara | " + revision
    scene.render.fps = 60
    scene.frame_start, scene.frame_end = 45, 107
    for i in range(scene.frame_start, scene.frame_end + 1):
        scene.frame_set(i)
        pose(actor, clip[i - 1])
        for name in BONES:
            bone = actor.bones[name]
            bone.keyframe_insert("location", frame=i, group=name)
            bone.keyframe_insert("rotation_quaternion", frame=i, group=name)
    rig.animation_data.action.name = rig.name + " | inspection"
    scene.frame_set(FOCUS)
    bpy.context.view_layer.update()
    # Compare the keyed armature to all seven sampled joint positions.
    for idx, name in zip((6, 0, 1, 2, 3, 4, 5), BONES, strict=True):
        x, y, z = clip[FOCUS - 1, idx, :3]
        assert (actor.bones[name].head - Vector((x, z, y))).length < 0.00003, name
    select(rig)
    assert "FINISHED" in bpy.ops.wm.save_as_mainfile(
        filepath=str(file), check_existing=False, compress=True
    )
    print("PASS", file.name, "seven keyed bones at sample", FOCUS)


if __name__ == "__main__":
    if not bpy.app.background:
        raise RuntimeError("Only run in a separate Blender Python process.")
    WORK.mkdir(exist_ok=True, parents=True)
    prepare("before")
    prepare("after")
