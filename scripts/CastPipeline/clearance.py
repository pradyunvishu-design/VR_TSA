"""Reproduce PulseCastActor.Clearance in Blender armature space for review."""
import math

import bpy
from mathutils import Matrix, Quaternion

DEPTH = {None: .127, 'Cafe': .127, 'Work': .127, 'Cold': .132}


def ease(value):
    value = min(1., max(0., value))
    return value * value * (3. - 2. * value)


def offset(x, y, z, dx, dy, dz, depth):
    """Mirror PalmClearance.Offset. Inputs and the result are in units of height."""
    def probe(u, v, w):
        if abs(u) >= .136 or v < -.015 or w <= -.056 or w >= .32:
            return 0.
        front = (depth + .009 * ease((.145-w)/.08)) * math.sqrt(1.-(u/.136)**4)
        front -= .029 * ease((w-.235)/.065)
        return max(0., front-v) * ease((w+.056)/.053) * ease((.32-w)/.04) * ease((v+.015)/.045)

    lift = z + max(0., 1.48*dz)
    if lift <= .004 or min(z, z + 1.48*dz) >= .32:
        return 0.
    push = max(probe(x+t*dx, y+t*dy, z+t*dz) for t in (0., .78, 1.48))
    return push * ease((lift-.004)/.018)


def clear_torso(rig, height, outfit, covered=False):
    """Resolve visible hands after the source pose and the clinical reach pass."""
    joints = rig.pose.bones

    def point(name):
        return joints[name].head.copy()

    def aim(a, b, direction, weight):
        if direction.length_squared < .00001:
            return
        change = (point(b) - point(a)).rotation_difference(direction.normalized())
        if weight < 1.:
            change = Quaternion().slerp(change, weight)
        center = point(a)
        joints[a].matrix = (Matrix.Translation(center) @ change.to_matrix().to_4x4()
                            @ Matrix.Translation(-center) @ joints[a].matrix)
        bpy.context.view_layer.update()

    origin = point('Hips')
    side = (point('UpperArm_R') - point('UpperArm_L')).normalized()
    up = (point('Neck') - origin).normalized()
    front = side.cross(up).normalized()
    if front.y > 0:  # All standing FBXs face -Y before scene placement.
        front = -front
    axes = (side, front, up)
    result = [0., 0.]
    for i, (suffix, marker) in enumerate((('_L', 'ColdHandTarget'), ('_R', 'GripTarget_R'))):
        if covered and i == 1:
            continue
        a, b, c = ('UpperArm'+suffix, 'Forearm'+suffix, 'Hand'+suffix)
        wrist = point(c)
        relative = wrist - origin
        finger = point(marker) - wrist
        push = offset(*(v.dot(axis)/height for v in (relative, finger) for axis in axes), DEPTH[outfit])
        if push <= .00015:
            continue
        weight = ease(push/.005)
        result[i] = height * push
        orientation = joints[c].matrix.to_quaternion()
        root = point(a)
        upper, lower = point(b)-root, wrist-point(b)
        current = (wrist-root).normalized()
        hint = upper - current*upper.dot(current)
        goal = wrist + front * result[i]
        axis = (goal-root).normalized()
        if hint.length_squared < .00001:
            aim(a, c, goal-root, weight)
        else:
            bend = hint - axis*hint.dot(axis)
            if bend.length_squared < .00001:
                bend = upper - axis*upper.dot(axis)
            if bend.length_squared >= .00001:
                maximum = (upper.length+lower.length)*.985
                d = max(abs(upper.length-lower.length)+.001, min(maximum, (goal-root).length))
                along = (upper.length_squared-lower.length_squared+d*d)/(2*d)
                aim(a, b, axis*along + bend.normalized()*math.sqrt(max(0., upper.length_squared-along*along)), weight)
                aim(b, c, goal-point(b), weight)
        joints[c].matrix = Matrix.Translation(point(c)) @ orientation.to_matrix().to_4x4()
        bpy.context.view_layer.update()
    return result
