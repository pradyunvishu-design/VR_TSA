#!/usr/bin/env python3
"""Roundtrip an exported FBX and render review frames in Blender, never in Unity."""
import argparse
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
import numpy as np
from build import DEFAULT_OUTPUT
from clearance import clear_torso
from mathutils import Matrix, Quaternion, Vector
from rig import CAST, REFERENCE, coords
from tailoring import kinds_for

DINING = {"AirwayRelief", "CareReaction", "DistressLoop", "MealIdle", "MonitoringHold", "ThroatGrasp"}

DOCUMENTATION = {
    "Amara": ["face", "blink", "talk", "swelling", "CafeDistress=35", "far"],
    "Ethan": ["RoadPressure=24"],
    "Daniel": ["ThroatGrasp=26"],
    "Evelyn": ["WorkshopDistress=48"],
    "Sofia": ["TrailDistress=31"],
    "Maya": ["back", "sit"],
    "Noah": ["walk"],
}

GEAR_DOCUMENTATION = {
    "Cold": {"Amara": ["TrailDistress=31"], "Maya": ["back"], "Olivia": ["side"], "Ava": ["sit"]},
    "Work": {"Amara": ["face"], "Evelyn": ["WorkshopDistress=48"],
             "Ethan": ["RoadPressure=24"], "Sofia": ["back"]},
    "Cafe": {"Amara": ["back"], "Marcus": ["walk"]},
}

# The geometry profile in PulseDressing.MakeSleeve and the span in
# PulseCastActor.Clinical.cs. Keep these aligned when adjusting the cast masks.
CUFF_HEIGHT = np.array([-.5, -.493, -.46, -.38, -.23, -.19, .11, .18, .38, .475, .5])
CUFF_RADIUS = np.array([0, .79, .97, 1., .985, 1.014, .985, 1., .97, .78, 0])
CUFF_SIDES = 18


def cuff_width(height):
    return .084 * max(1., height / 1.73)


def load(path, with_anim=False):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(path.resolve()), use_anim=with_anim)
    loaded = set(bpy.context.scene.objects) - before
    root = next(o for o in loaded if o.type == 'ARMATURE')
    return root, {o.name: o for o in loaded if o.type == "MESH"}


def material(body, path):
    mat = body.data.materials[0]
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    source = nodes.new('ShaderNodeTexImage')
    source.image = bpy.data.images.load(str(path.resolve()))
    threshold = nodes.new("ShaderNodeMath")
    threshold.operation = 'GREATER_THAN'
    threshold.inputs[1].default_value = .34
    links.new(source.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(source.outputs["Alpha"], threshold.inputs[0])
    links.new(threshold.outputs[0], bsdf.inputs["Alpha"])
    coord = nodes.new('ShaderNodeUVMap')
    coord.uv_map = "Atlas"
    split = nodes.new('ShaderNodeSeparateXYZ')
    links.new(coord.outputs[0], source.inputs["Vector"])
    links.new(coord.outputs[0], split.inputs[0])
    def calc(op, a, b):
        node = nodes.new('ShaderNodeMath')
        node.operation = op
        for k, value in enumerate((a, b)):
            if isinstance(value, (int, float)):
                node.inputs[k].default_value = value
            else:
                links.new(value, node.inputs[k])
        return node.outputs[0]
    x, y = split.outputs["X"], split.outputs["Y"]
    hair = calc('MULTIPLY', calc('GREATER_THAN', x, .75),
                calc('MULTIPLY', calc('GREATER_THAN', y, .25), calc('LESS_THAN', y, .5)))
    trims = calc('MULTIPLY', calc('LESS_THAN', y, .125),
                 calc('MULTIPLY', calc('GREATER_THAN', x, .625), calc('LESS_THAN', x, .75)))
    hair = calc('MAXIMUM', hair, trims)
    eyes = calc('MULTIPLY', calc('LESS_THAN', x, .125), calc('LESS_THAN', y, .125))
    links.new(calc('ADD', calc('ADD', .64, calc('MULTIPLY', hair, .33)),
                   calc('MULTIPLY', eyes, -.24)), bsdf.inputs["Roughness"])
    links.new(calc('ADD', calc('ADD', .18, calc('MULTIPLY', hair, -.17)),
                   calc('MULTIPLY', eyes, .12)), bsdf.inputs["Specular IOR Level"])
    return mat


def wear(rig, path, name):
    """Rebind the optional FBX renderers and remove the temporary duplicate rig."""
    other, pieces = load(path / (name + '_Gear.fbx'))
    assert set(other.data.bones.keys()) == set(rig.data.bones.keys())
    for bone in other.data.bones:
        base = rig.data.bones[bone.name].matrix_local
        assert np.max(abs(np.array(base) - np.array(bone.matrix_local))) < 1.e-5, bone.name
    for part in pieces.values():
        part.parent = rig
        next(m for m in part.modifiers if m.type == 'ARMATURE').object = rig
        part.hide_render = True
    bpy.data.objects.remove(other, do_unlink=True)
    return pieces


def outfit_visibility(material, kind):
    if kind not in ('Work', 'Cold'):
        return
    nodes, links = material.node_tree.nodes, material.node_tree.links
    uv = nodes.new('ShaderNodeUVMap')
    uv.uv_map = "WardrobeMask"
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(uv.outputs[0], split.inputs[0])
    hide = nodes.new("ShaderNodeMath")
    hide.operation = 'LESS_THAN'
    hide.inputs[1].default_value = .5
    links.new(split.outputs['X' if kind == 'Work' else 'Y'], hide.inputs[0])
    alpha = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED').inputs["Alpha"]
    combine = nodes.new('ShaderNodeMath')
    combine.operation = 'MULTIPLY'
    links.new(alpha.links[0].from_socket, combine.inputs[0])
    links.new(hide.outputs[0], combine.inputs[1])
    links.new(combine.outputs[0], alpha)


def studio(samples):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 4
    scene.cycles.transparent_max_bounces = 48
    scene.cycles.use_denoising = True
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 5
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Review")
    scene.world.color = (.29, .34, .40)
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    for x, y, z, watts, diameter, color in [
        (-1.5, -2.5, 3.3, 135, 2.1, (1, .91, .81)),
        (1.7, -2., 2.1, 60, 1.4, (.83, .90, 1)),
        (1., 1.4, 2.6, 108, 1.3, (1, .94, .88)),
    ]:
        bpy.ops.object.light_add(type='AREA', location=(x, y, z))
        lamp = bpy.context.object
        lamp.rotation_euler = (Vector((0, 0, 1.2))-lamp.location).to_track_quat('-Z','Y').to_euler()
        lamp.data.energy = watts
        lamp.data.color = color
        lamp.data.shape = 'DISK'
        lamp.data.size = diameter
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = 'ORTHO'
    return scene


def pose(rig, driver, action, frame):
    driver.animation_data_create()
    driver.animation_data.action = action
    driver.animation_data.action_slot = action.slots[0]
    bpy.context.scene.frame_set(int(frame))
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
        source = driver.pose.bones.get(bone.name)
        if source:
            bone.rotation_mode = 'QUATERNION'
            bone.rotation_quaternion = source.matrix_basis.to_quaternion()
            if bone.name in ('Root', 'Hips'):
                bone.location = source.matrix_basis.to_translation()
    bpy.context.view_layer.update()


def everyday_pose(rig, seated):
    """Exercise hip, shoulder and knee weighting in armature space without adding clips."""
    def bend(name, angle, axis='X'):
        joint = rig.pose.bones[name]
        p = joint.head.copy()
        joint.matrix = (Matrix.Translation(p) @ Matrix.Rotation(math.radians(angle), 4, axis)
                        @ Matrix.Translation(-p) @ joint.matrix)
        bpy.context.view_layer.update()
    bpy.context.view_layer.update()
    if seated:
        bend("Spine", 5)
        bend("Head", -4)
        for side in ("_L", "_R"):
            bend("Thigh"+side, -88)
            bend("Shin"+side, 92)
            bend("Foot"+side, -4)
            bend("UpperArm"+side, -18)
            bend("Forearm"+side, -60)
    else:
        bend("Chest", 5, "Z")
        bend("Head", -9, "Z")
        for side, direction in (("_L", 1), ("_R", -1)):
            bend("Thigh"+side, -21 * direction)
            bend("Shin"+side, 7 if direction == 1 else 14)
            bend("Foot"+side, 10 if direction == 1 else -12)
            bend("UpperArm"+side, 17 * direction)
            bend("Forearm"+side, -8 if direction == 1 else -18)


def dressing_check(rig, mat, height):
    """Preview the agreed UV2 clipping threshold beneath an opaque test cuff."""
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    uv = nodes.new('ShaderNodeUVMap')
    uv.uv_map = 'ClinicalMask'
    xy = nodes.new('ShaderNodeSeparateXYZ')
    links.new(uv.outputs[0], xy.inputs[0])
    less = nodes.new('ShaderNodeMath')
    less.operation = 'LESS_THAN'
    less.inputs[1].default_value = .24
    links.new(xy.outputs[0], less.inputs[0])
    alpha = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED').inputs["Alpha"]
    combine = nodes.new('ShaderNodeMath')
    combine.operation = 'MULTIPLY'
    links.new(alpha.links[0].from_socket, combine.inputs[0])
    links.new(less.outputs[0], combine.inputs[1])
    links.new(combine.outputs[0], alpha)
    elbow, wrist = (rig.pose.bones[k].head.copy() for k in ('Forearm_R', 'Hand_R'))
    axis = wrist - elbow
    points, faces = [], []
    for level, (depth, radius) in enumerate(zip(CUFF_HEIGHT, CUFF_RADIUS)):
        for i in range(CUFF_SIDES):
            theta = math.tau * i / CUFF_SIDES
            r = cuff_width(height)*radius
            points.append((r*math.sin(theta), r*math.cos(theta), depth*.52*axis.length))
            if level:
                a, b = level*CUFF_SIDES + i, level*CUFF_SIDES + (i+1) % CUFF_SIDES
                faces.append((a-CUFF_SIDES, a, b, b-CUFF_SIDES))
    mesh = bpy.data.meshes.new("Cuff preview")
    mesh.from_pydata(points, [], faces)
    mesh.update()
    for p in mesh.polygons:
        p.use_smooth = True
    wrap = bpy.data.objects.new("Covered sleeve test", mesh)
    bpy.context.scene.collection.objects.link(wrap)
    wrap.location = elbow + axis*.25
    wrap.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()
    return wrap


def clinical_reach(rig, scenario, weight=1.):
    """Arm-only correction after sampling legacy clips, measured in each actor's proportions."""
    joint = rig.pose.bones
    def point(name):
        return joint[name].head.copy()
    def aim(a, b, direction):
        q = (point(b) - point(a)).rotation_difference(direction.normalized())
        if weight < 1.:
            q = Quaternion().slerp(q, weight)
        center = point(a)
        joint[a].matrix = (Matrix.Translation(center) @ q.to_matrix().to_4x4()
                           @ Matrix.Translation(-center) @ joint[a].matrix)
        bpy.context.view_layer.update()
    def reach(side, goal, hint):
        root = point("UpperArm"+side)
        upper = (point("Forearm"+side)-root).length
        lower = (point("Hand"+side)-point("Forearm"+side)).length
        direction = (goal-root).normalized()
        distance = np.clip((goal-root).length, abs(upper-lower)+.001, (upper+lower)*.985)
        bend = (hint-direction*hint.dot(direction)).normalized()
        along = (upper*upper-lower*lower+distance*distance)/(2*distance)
        elbow = direction*along + bend*math.sqrt(max(0, upper*upper-along*along))
        aim("UpperArm"+side, "Forearm"+side, elbow)
        aim("Forearm"+side, "Hand"+side, goal-point("Forearm"+side))
    shoulder = point("UpperArm_L")
    lateral = (point("UpperArm_R") - shoulder).normalized()
    up = (point("Neck") - point("Hips")).normalized()
    front = lateral.cross(up).normalized()
    if front.dot(point("AssessmentTarget") - point("Head")) < 0:
        front = -front
    first = (point("Forearm_L") - shoulder).length
    if scenario == 1:
        reach("_L", point("Neck") + first*(front*.60 - lateral*.34 + up*.065), front*.74-up*.90-lateral*.36)
        reach("_R", point("Neck") + first*(front*.57 + lateral*.34 - up*.16), front*.74-up*.90+lateral*.36)
        aim("Hand_L", "ColdHandTarget", lateral + up*.24 - front*.18)
        aim("Hand_R", "GripTarget_R", -lateral + up*.12 + front*.11)
    elif scenario == 2:
        aim("UpperArm_R", "Forearm_R", front*.4 - up*.9 + lateral*.12)
        aim("Forearm_R", "Hand_R", front*.72 - up*.40 - lateral*.36)
        aim("Hand_R", "GripTarget_R", front*.65 - up*.55 - lateral*.30)
        reach("_L", point("Chest") + first*(front*.82 - lateral*.36 - up*.26), front*.65-up*.72-lateral*.60)
        aim("Hand_L", "ColdHandTarget", lateral*.7 + front*.04 - up*.26)
    elif scenario == 3:
        aim("UpperArm_R", "Forearm_R", front*.58 - up*.79 + lateral*.04)
        aim("Forearm_R", "Hand_R", front*.5 - up*.6 - lateral*.56)
        goal = point("Forearm_R") + front*.32*first - lateral*.40*first
        reach("_L", goal, front*.74 - up*.91 - lateral*.27)
        aim("Hand_L", "ColdHandTarget", lateral + up*.14 - front*.18)
    elif scenario == 4:
        reach("_L", point("Chest") + first*(front - lateral*.21 + up*.09), front*.4-up*.9-lateral*.65)
        aim("Hand_L", "ColdHandTarget", front*.65+lateral*.34+up*.58)
        reach("_R", point("Hand_L") + first*(lateral*.43 + front*.04 - up*.24), front*.4-up*.9+lateral*.65)
        aim("Hand_R", "GripTarget_R", -lateral+up*.08-front*.11)


def shot(scene, rig, obj, target, angle, distance, path, dimensions, infant=False):
    center = Vector(target)
    theta = math.radians(angle)
    position = Vector((math.sin(theta), -math.cos(theta), .025)) if not infant else Vector((0., -.01, 1.))
    scene.camera.location = center + position * 4.
    scene.camera.rotation_euler = (center-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.ortho_scale = distance
    scene.render.resolution_x, scene.render.resolution_y = dimensions
    scene.render.filepath = str(path.resolve())
    bpy.ops.render.render(write_still=True)
    print("Rendered", path, flush=True)


def render_person(args, name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, meshes = load(args.assets / f"{name}.fbx")
    primary, far = meshes["Body_LOD0"], meshes["Body_LOD1"]
    mat = material(primary, args.assets / f"{name}_Atlas.png")
    far.data.materials[0] = mat
    if args.outfit:
        pieces = wear(rig, args.gear, name)
        main_layer, distant_layer = (pieces[f"{args.outfit}_LOD{i}"] for i in (0, 1))
        gear = material(main_layer, args.gear / "Gear_Atlas.png")
        distant_layer.data.materials[0] = gear
        outfit_visibility(mat, args.outfit)
    infant = name == 'Isla'
    workshop = any(key.startswith('Workshop') for key in args.views)
    dining = any(key.split("=")[0] in DINING for key in args.views)
    if not infant:
        driver, hidden = load(REFERENCE, True)
        for item in hidden.values():
            item.hide_render = True
        if workshop:
            worker, hidden = load(REFERENCE.parent/'PracticeWorkshopMan.fbx', True)
            for item in hidden.values():
                item.hide_render = True
        if dining:
            guest, hidden = load(REFERENCE.parent/'DiningMan.fbx', True)
            for item in hidden.values():
                item.hide_render = True
    scene = studio(args.samples)
    if args.jpeg:
        scene.render.image_settings.file_format = 'JPEG'
        scene.render.image_settings.quality = 92
    args.output.mkdir(parents=True, exist_ok=True)
    for key in args.views:
        for bone in rig.pose.bones:
            bone.matrix_basis = Matrix.Identity(4)
        for shape in primary.data.shape_keys.key_blocks:
            shape.value = 0.0
        primary.hide_render = key == "far"
        far.hide_render = not primary.hide_render
        if args.outfit:
            main_layer.hide_render = primary.hide_render
            distant_layer.hide_render = far.hide_render
        body = far if primary.hide_render else primary
        angle = {"three": -30, "side": 88, "back": 180, "face": -17, "swelling": -17, "talk": 12, "blink": 10,
                 "sit": 53, "walk": -42}.get(key, 0)
        if "=" not in key and key not in ('front','three','face','talk','blink','swelling','sit','walk','back','side','far'):
            raise ValueError("Unknown review view: " + key)
        close = key in ("face", "talk", "blink", "swelling")
        if key == 'swelling':
            primary.data.shape_keys.key_blocks["LipSwelling"].value = 1
        if key == 'talk':
            for k, value in (("Concern", .85), ("Speech", .9), ("GazeLeft", .7)):
                primary.data.shape_keys.key_blocks[k].value = value
        if key == 'blink':
            primary.data.shape_keys.key_blocks["Blink"].value = 1
        if key in ('sit', 'walk'):
            if infant:
                raise ValueError('No seated or walking clips for Isla.')
            everyday_pose(rig, key == "sit")
        is_workshop = key.startswith('Workshop')
        covered = is_workshop and not key.startswith('WorkshopNeutral')
        if "=" in key:
            if infant or CAST[name][0] < 18:
                raise ValueError('No emergency pose tests for minors.')
            clip, frame = key.split("=")
            action = next(a for a in bpy.data.actions if a.name.endswith("|"+clip))
            source = worker if is_workshop else guest if clip in DINING else driver
            pose(rig, source, action, int(frame))
            angle = 22
            if clip not in ("MealIdle", "Neutral") and not clip.endswith("Neutral"):
                primary.data.shape_keys.key_blocks['Concern'].value = .7
                clinical_reach(rig, 1 if clip in DINING else 2 if clip.startswith("Road") else
                               3 if is_workshop else 4 if clip.startswith("Trail") else 0)
            if not args.raw_hands:
                clear_torso(rig, CAST[name][1], args.outfit, covered)
            if covered:
                temporary = mat.copy()
                primary.data.materials[0] = temporary
                wrap = dressing_check(rig, temporary, CAST[name][1])
        bpy.context.view_layer.update()
        if close:
            eye = rig.pose.bones['Head'].head.copy()
            target = eye + (Vector((0, 0, .056)) if not infant else Vector((0, .04, 0)))
            scale = .383 if not infant else .277
            if args.outfit in ('Cold', 'Work'):
                target += Vector((0., 0., .025))
                scale = .43
            size = (args.resolution, args.resolution)
        else:
            p = coords(body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data)
            target = (p.min(0) + p.max(0)) / 2
            scale = float(np.ptp(p,0).max() * 1.115)
            size = (int(args.resolution*.62), args.resolution)
        label = key.replace('=', '-')
        ext = 'jpg' if args.jpeg else 'png'
        subject = f"{name}-{args.outfit}" if args.outfit else name
        shot(scene, rig, body, target, angle, scale, args.output / f"{subject}-{label}.{ext}", size, infant)
        if covered:
            primary.data.materials[0] = mat
            bpy.data.objects.remove(wrap, do_unlink=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('names', nargs='+', choices=list(CAST) + ['all'])
    p.add_argument('--assets', type=Path, default=DEFAULT_OUTPUT)
    p.add_argument('--gear', type=Path, default=DEFAULT_OUTPUT.parent/'PulseWardrobe')
    p.add_argument('--outfit', choices=['Cold', 'Work', 'Cafe'])
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--samples', type=int, default=12)
    p.add_argument('--raw-hands', action='store_true', help='Compare the same clip before torso clearance.')
    p.add_argument('--jpeg', action='store_true', help='Write compact JPEG documentation frames directly from Cycles.')
    p.add_argument('--resolution', type=int, default=640)
    p.add_argument('--views', nargs='+', default=['front', 'face', 'three'])
    p.add_argument('--documentation', action='store_true', help='Choose the documented views for each FBX.')
    options = p.parse_args()
    for person in (CAST if options.names == ['all'] else options.names):
        if options.outfit and options.outfit not in kinds_for(person):
            if options.names == ['all']:
                continue
            p.error(f"No {options.outfit} outfit for {person}.")
        if options.documentation:
            views = GEAR_DOCUMENTATION[options.outfit] if options.outfit else DOCUMENTATION
            options.views = ['front', *views.get(person, [])]
        render_person(options, person)
