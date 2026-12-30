"""Stage existing character data in NEW private inspection copies using bpy 5.3."""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

SCRIPTS = Path(__file__).resolve().parents[1]
WORK = SCRIPTS.parent / "tmp/blender-mac"


def orient(scene, center, scale, angle=0):
    center = Vector(center)
    theta = math.radians(angle)
    camera = scene.camera
    camera.location = center + 4 * Vector((math.sin(theta), -math.cos(theta), 0.013))
    camera.rotation_euler = (
        (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = scale
    camera.data.passepartout_alpha = 1
    scene.render.resolution_x = 1616
    scene.render.resolution_y = 1024
    scene.render.resolution_percentage = 100
    scene.cycles.preview_samples = 9
    scene.cycles.use_preview_denoising = True
    scene.cycles.device = "CPU"
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 4
    scene.render.filepath = "//Proof-"


def rig_copy(rig, body, label):
    second = rig.copy()
    second.data = rig.data.copy()
    second.name = label
    bpy.context.collection.objects.link(second)
    skin = body.copy()
    skin.data = body.data.copy()
    skin.name = label + " body"
    bpy.context.collection.objects.link(skin)
    skin.parent = second
    for mod in skin.modifiers:
        if mod.type == "ARMATURE":
            mod.object = second
    second.show_in_front = False
    second.hide_set(True)
    return second, skin


def select(active):
    for obj in bpy.context.scene.objects:
        obj.select_set(False)
    active.select_set(True)
    bpy.context.view_layer.objects.active = active


def person(face):
    sys.path.insert(0, str(SCRIPTS / "CastPipeline"))
    from review import (
        DEFAULT_OUTPUT,
        REFERENCE,
        clinical_reach,
        load,
        material,
        pose,
        studio,
    )

    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm, meshes = load(DEFAULT_OUTPUT / "Amara.fbx")
    body = meshes["Body_LOD0"]
    body.name = "Amara | near"
    meshes["Body_LOD1"].hide_render = True
    meshes["Body_LOD1"].hide_viewport = True
    material(body, DEFAULT_OUTPUT / "Amara_Atlas.png")
    scene = studio(8)
    scene.world.color = (0.085, 0.143, 0.174)
    arm.name = "Amara | Practice Rig"
    arm.data.display_type = "STICK"
    if face:
        neutral, _ = rig_copy(arm, body, "Neutral reference")
        neutral.location.x = -0.136
        arm.location.x = 0.136
        arm.hide_set(True)
        shapes = body.data.shape_keys.key_blocks
        assert "LipSwelling" in shapes and "Concern" in shapes
        shapes["LipSwelling"].value = 0.93
        shapes["Concern"].value = 0.82
        body.active_shape_key_index = list(shapes.keys()).index("LipSwelling")
        bpy.context.view_layer.update()
        origin = arm.matrix_world @ arm.pose.bones["Head"].head
        orient(scene, (0, origin.y, origin.z + 0.041), 0.603)
        scene.name = "Amara | Face controls"
        select(body)
        return
    driver, hidden = load(REFERENCE, True)
    driver.hide_render = True
    for item in hidden.values():
        item.hide_viewport = item.hide_render = True
    action = next(a for a in bpy.data.actions if a.name.endswith("|CafeDistress"))
    # Sample the authored body motion exactly as the existing Blender reimport
    # study does. Baked curves are for inspection only, never exported to Unity.
    frames = list(range(1, 85, 2)) + [84]
    for f in frames:
        pose(arm, driver, action, f)
        clinical_reach(arm, 0)
        for bone in arm.pose.bones:
            bone.keyframe_insert("rotation_quaternion", frame=f, group=bone.name)
            if bone.name in {"Root", "Hips"}:
                bone.keyframe_insert("location", frame=f, group=bone.name)
    arm.animation_data.action.name = "Amara | CafeDistress | Inspection bake"
    scene.frame_start, scene.frame_end = 1, 84
    scene.frame_set(35)
    driver.hide_viewport = True
    arm.show_in_front = True
    body.data.shape_keys.key_blocks["Concern"].value = 0.7
    before, _ = rig_copy(arm, body, "Neutral")
    before.animation_data_clear()
    from mathutils import Matrix

    for bone in before.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    before.location.x = -0.88
    after, _ = rig_copy(arm, body, "Distress profile")
    after.location.x = 0.88
    after.rotation_euler.z = -0.91
    bpy.context.view_layer.update()
    scene.name = "Amara | CafeDistress"
    orient(scene, (0, 0, 0.91), 3.12)
    arm.data.bones.active = arm.data.bones.get("Forearm_R")
    select(arm)


def robot():
    sys.path.insert(0, str(SCRIPTS / "RookMotion"))
    from review import apply, models, samples, studio

    poses = samples()
    original, shell, arm, _ = models()
    studio(original, shell, 12)
    original.hide_viewport = original.hide_render = True
    shell.hide_render = False
    scene = bpy.context.scene
    arm.show_in_front = True
    arm.data.display_type = "STICK"
    pair = (("Attend", -0.49), ("Correct", 0.49))
    for label, offset in pair:
        apply(shell, arm, next(p for p in poses if p["label"] == label))
        duplicate, _ = rig_copy(arm, shell, label)
        duplicate.location.x += offset
    apply(shell, arm, next(p for p in poses if p["label"] == "Explain"))
    scene.name = "ROOK | Instructor cues"
    arm.data.bones.active = arm.data.bones.get("Badge")
    select(arm)
    orient(scene, (0, 0, 0), 1.57)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("subject", choices=("face", "amara", "rook"))
    args = parser.parse_args()
    if not bpy.app.background:
        raise RuntimeError(
            "Use the isolated bpy package outside the interactive application."
        )
    WORK.mkdir(exist_ok=True, parents=True)
    file = WORK / (args.subject + ".blend")
    if file.exists():
        raise FileExistsError(
            "Choose a new inspection directory before rebuilding a copy."
        )
    if args.subject == "rook":
        robot()
    else:
        person(args.subject == "face")
    bpy.context.view_layer.update()
    assert "FINISHED" in bpy.ops.wm.save_as_mainfile(
        filepath=str(file), check_existing=False, compress=True
    )
    print("Saved inspection copy", file.name)
