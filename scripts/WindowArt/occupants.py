"""Pose delivered cast meshes for ordinary moments before an incident."""

from math import radians, sqrt

import bpy
from mathutils import Matrix, Vector
import numpy as np

from interior import world
from review import DEFAULT_OUTPUT as PEOPLE, everyday_pose, load, material, outfit_visibility, wear

APPAREL = PEOPLE.parent / "PulseWardrobe"


def carry(rig):
    """Fit both wrists to the sides of the .38 m cross-dock carton in rig space."""
    bones = rig.pose.bones

    def steer(bone, start, goal):
        pivot = bone.head.copy()
        q = start.rotation_difference(goal)
        bone.matrix = (Matrix.Translation(pivot) @ q.to_matrix().to_4x4()
                       @ Matrix.Translation(-pivot) @ bone.matrix)
        bpy.context.view_layer.update()

    for side, sign in (("_L", -1), ("_R", 1)):
        upper, lower, hand = [bones[k + side] for k in ("UpperArm", "Forearm", "Hand")]
        shoulder = upper.head.copy()
        wrist = Vector((.219 * sign, -.311, 1.007))
        pole = Vector((sign * .43, .18, -1))
        axis = (wrist - shoulder).normalized()
        a, b, d = (lower.head - shoulder).length, (hand.head - lower.head).length, (wrist - shoulder).length
        assert abs(a - b) < d < a + b
        along = (a*a + d*d - b*b) / (2*d)
        elbow = axis * along + (pole - axis * pole.dot(axis)).normalized() * sqrt(a*a - along*along)
        steer(upper, lower.head - shoulder, elbow)
        steer(lower, hand.head - lower.head, wrist - lower.head)
        steer(hand, hand.tail - hand.head, Vector((-.012 * sign, -.12, -.018)))
        assert (hand.head - wrist).length < .0002


def bend(rig, name, angle, axis="X"):
    joint = rig.pose.bones[name]
    pivot = joint.head.copy()
    joint.matrix = (Matrix.Translation(pivot) @ Matrix.Rotation(radians(angle), 4, axis)
                    @ Matrix.Translation(-pivot) @ joint.matrix)
    bpy.context.view_layer.update()


def actor(name, at, yaw, wardrobe="", pose="stand", joints=()):
    rig, bodies = load(PEOPLE / f"{name}.fbx")
    body = bodies["Body_LOD0"]
    bodies["Body_LOD1"].hide_render = True
    coat = material(body, PEOPLE / f"{name}_Atlas.png")
    visible = [body]
    if wardrobe:
        pieces = wear(rig, APPAREL, name)
        outer = pieces[wardrobe + "_LOD0"]
        outer.hide_render = False
        visible.append(outer)
        material(outer, APPAREL / "Gear_Atlas.png")
        outfit_visibility(coat, wardrobe)
        bodies.update(pieces)
    rig.name = name
    for obj in bodies.values():
        obj.name = name + " " + obj.name

    if pose in ("walk", "sit", "carry"):
        everyday_pose(rig, pose == "sit")
    for change in joints:
        bend(rig, *change)
    if pose == "carry":
        carry(rig)
    bpy.context.view_layer.update()
    skin = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    vertices = np.array([skin.matrix_world @ v.co for v in skin.data.vertices])
    contact = vertices[:, 2].min()
    slide = 0
    if pose == "sit":
        # Exclude shoes tucked beneath the front edge of a chair.
        hip = rig.pose.bones["Hips"].head.z
        contact = vertices[(abs(vertices[:, 1]) < .18) & (vertices[:, 2] > hip - .19), 2].min()
        slide = .023
    rig.rotation_euler.z = -radians(yaw)
    rig.location = world(at) + rig.rotation_euler.to_matrix() @ world((0, -contact, slide))
    bpy.context.view_layer.update()
    sole = float(vertices[:,2].min()+rig.location.z)
    if pose == "sit" and not -.007 < sole < .14:
        raise RuntimeError(f"{name} seat mismatch. Sole at {sole:.3f}")
    print("Cast", name, wardrobe or "Everyday", pose, "sole", round(sole, 3))
    return visible
