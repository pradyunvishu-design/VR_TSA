#!/usr/bin/env python3
"""Check reach, skinned hand visibility and pose invariants on reimported PULSE FBXs."""
import argparse
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

from build import DEFAULT_OUTPUT
from clearance import clear_torso, ease
from review import DINING, clinical_reach, load, pose, wear
from rig import CAST, REFERENCE, coords
from surface import texcoords

BASE = ('Hips', 'Spine', 'Chest', 'Neck', 'Head', 'AssessmentTarget', 'ClothingTarget',
        'Thigh_L', 'Shin_L', 'Foot_L', 'Thigh_R', 'Shin_R', 'Foot_R', 'ThighTarget')
COVERED = ('UpperArm_R', 'Forearm_R', 'Hand_R', 'GripTarget_R', 'WoundTarget', 'UpperArmTarget')
HANDS = ('Hand_L', 'Hand_R')


def cases(name, clip):
    """Eligible clinical, neutral and bystander combinations from WardrobePlan."""
    adult = CAST[name][0] >= 18
    if clip == 'Neutral' or clip.startswith('Bystander'):
        return ((None, 'Cold', 'Cafe', 'Work') if adult else (None, 'Cold')), -1
    if not adult:
        return (), -1
    if clip in DINING:
        return ((None, 'Cafe') if clip == 'MealIdle' else (None,)), 1
    if clip.startswith('Cafe'):
        return ((None, 'Cafe') if clip == 'CafeNeutral' else (None,)), 0
    for prefix, room in (('Road', 2), ('Workshop', 3), ('Trail', 4)):
        if clip.startswith(prefix):
            return (('Cold',) if room == 4 else ('Work',)), room
    raise ValueError(clip)


def skin(part):
    """Identify weighted torso faces and exposed hand vertices on the exported renderer."""
    mesh = part.data
    groups = [group.name for group in part.vertex_groups]
    t = np.zeros(len(mesh.vertices))
    hands = [[], []]
    for v in mesh.vertices:
        for weight in v.groups:
            key = groups[weight.group]
            if key in ('Hips', 'Spine', 'Chest', 'Neck'):
                t[v.index] += weight.weight
            if key in HANDS and weight.weight > .62:
                hands[HANDS.index(key)].append(v.index)
    tris = np.array([list(face.vertices) for face in mesh.loop_triangles])
    body = t[tris].min(1) > .63
    if mesh.uv_layers.get('WardrobeMask'):
        loops = np.array([list(face.loops) for face in mesh.loop_triangles])
        uv = texcoords(mesh.uv_layers['Atlas'])
        visible = np.zeros(len(t), dtype=bool)
        visible[tris[((uv[loops, 0] < .5) & (uv[loops, 1] > .5)).all(1)]] = True
        hands = [np.array(v)[visible[v]] for v in hands]
        assert all(len(v) > 15 for v in hands)
        mask = texcoords(mesh.uv_layers['WardrobeMask'])[loops].mean(1)
        return {None: tris[body], 'Cafe': tris[body], 'Work': tris[body & (mask[:, 0] < .5)],
                'Cold': tris[body & (mask[:, 1] < .5)]}, hands
    return tris[body]


class Visibility:
    """Sample exposed hand vertices behind the visible chest from the actor's front.

    This is a front-view visibility proxy, not a signed-volume collision test. Ignore
    the side silhouette, low hips and neck where the intended pose may overlap.
    """

    def __init__(self, body, layers):
        self.body = body
        self.layers = layers
        self.checked_uv = set()
        self.shirts, self.hands = skin(body)
        self.layers_tris = {kind: skin(obj) + len(body.data.vertices) for kind, obj in layers.items()}
        self.indices = {}
        for key in (None, *layers):
            triangles = self.shirts[key]
            if key:
                triangles = np.concatenate((triangles, self.layers_tris[key]))
            select, mapped = np.unique(triangles, return_inverse=True)
            self.indices[key] = (select, mapped.reshape(-1, 3))

    def check_uv(self, outfit):
        """Compare every atlas and mask loop after skinning at least once per moving layer."""
        if outfit in self.checked_uv:
            return
        dg = bpy.context.evaluated_depsgraph_get()
        parts = (self.body, self.layers[outfit]) if outfit else (self.body,)
        for part in parts:
            posed = part.evaluated_get(dg).data
            assert list(part.data.uv_layers.keys()) == list(posed.uv_layers.keys())
            for uv in part.data.uv_layers:
                assert np.array_equal(texcoords(uv), texcoords(posed.uv_layers[uv.name])), (part.name, uv.name)
        self.checked_uv.add(outfit)

    def measure(self, rig, height, outfit, covered):
        dg = bpy.context.evaluated_depsgraph_get()
        points = coords(self.body.evaluated_get(dg).data)
        if outfit:
            points = np.concatenate((points, coords(self.layers[outfit].evaluated_get(dg).data)))
        assert np.isfinite(points).all() and np.max(abs(points)) < height * 3
        bone = rig.pose.bones
        hip = bone['Hips'].head
        side = (bone['UpperArm_R'].head - bone['UpperArm_L'].head).normalized()
        up = (bone['Neck'].head - hip).normalized()
        front = side.cross(up).normalized()
        if front.y > 0:
            front = -front
        tree = None
        worst = 0.
        for hand in self.hands[:1 if covered else 2]:
            rel = (points[hand] - np.array(hip)) / height
            x, y, z = rel @ np.array(side), rel @ np.array(front), rel @ np.array(up)
            candidates = hand[(abs(x) < .108) & (y > .0) & (y < .135) & (z > -.005) & (z < .275)]
            if not len(candidates):
                continue
            if tree is None:
                select, tris = self.indices[outfit]
                tree = BVHTree.FromPolygons(points[select], tris, all_triangles=True)
            count = 0
            for p in points[candidates]:
                hit = tree.ray_cast(Vector(p) + front*.4, -front, .395)
                count += int(hit[0] is not None)
            worst = max(worst, 100*count/len(hand))
        return worst


def arm_lengths(bone):
    return np.array([(bone[child+s].head - bone[parent+s].head).length
                     for parent, child in (('UpperArm', 'Forearm'), ('Forearm', 'Hand'))
                     for s in ('_L', '_R')])


def sample(rig, height, clip, outfit, covered, visibility):
    bone = rig.pose.bones
    names = BASE + COVERED if covered else BASE
    fixed = [np.array(bone[key].matrix) for key in names]
    grips = [np.array(bone[key].matrix)[:3, :3] for key in HANDS]
    lengths = arm_lengths(bone)
    raw = visibility.measure(rig, height, outfit, covered) if visibility else 0.
    pushes = clear_torso(rig, height, outfit, covered)
    assert max(pushes) < .16*height
    if max(pushes) == 0:
        return pushes, raw, raw
    if visibility:
        visibility.check_uv(outfit)
    for name, original in zip(names, fixed):
        assert abs(np.array(bone[name].matrix) - original).max() < 1.e-5, (clip, name)
    for name, original in zip(HANDS, grips):
        assert abs(np.array(bone[name].matrix)[:3, :3] - original).max() < 1.e-4, (clip, name)
    assert np.max(abs(arm_lengths(bone) - lengths)) < 1.e-5, clip
    return pushes, raw, visibility.measure(rig, height, outfit, covered) if visibility else 0.


def verify(name, args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    age, height = CAST[name]
    rig, bodies = load(args.assets/(name+'.fbx'))
    if age < 2:
        # The supine infant exits LateUpdate before the arm pass.
        assert rig.pose.bones['Head'].head.z < .22 and not bpy.data.actions
        return dict(name=name, excluded='supine infant')
    gear = wear(rig, args.gear, name)
    suffix = '_LOD'+str(args.lod)
    layers = {k[:-len(suffix)]: obj for k, obj in gear.items() if k.endswith(suffix)}
    visibility = Visibility(bodies['Body'+suffix], layers)
    drivers = ('PracticeWoman', 'PracticeWorkshopMan', 'DiningMan') if age >= 18 else (
        'PracticeGirl' if name in ('Maya', 'Ava') else 'PracticeBoy',)
    rows = []
    for driver in drivers:
        before = set(bpy.data.actions)
        source, _ = load(REFERENCE.parent/(driver+'.fbx'), True)
        for action in sorted(set(bpy.data.actions)-before, key=lambda a: a.name):
            clip = action.name.split('|')[-1]
            roles, room = cases(name, clip)
            idle = clip.endswith('Neutral') or clip == 'MealIdle'
            covered = room == 3 and not idle
            onset = clip.endswith('Onset') or clip == 'ThroatGrasp'
            low, high = map(int, action.frame_range)
            times = range(low, high+1) if args.every_frame else np.unique(np.r_[
                np.linspace(low, high, 9).astype(int), low+3, low+5, low+7, low+12])
            for outfit in roles:
                row = dict(driver=driver, clip=clip, outfit=outfit, poses=0, measured=0, corrected_hands=0,
                           before=0., after=0., worst_frame=0, max_push_mm=0.)
                previous = None
                for frame in times:
                    pose(rig, source, action, int(frame))
                    if room > 0 and not idle:
                        # The clinical support ramps up at onset. It returns toward
                        # its treated value from full support when relief starts.
                        ramp = (frame-low+1)*1.45/30
                        treated = {1: 0., 2: .54, 3: .92, 4: .54}[room]
                        weight = ease(ramp) if onset else 1.
                        if 'Monitor' in clip:
                            weight = ease(treated)
                        if 'Relief' in clip:
                            weight = ease(max(treated, 1.-ramp))
                        if weight > 0:
                            clinical_reach(rig, room, weight)
                    measure = ((frame-low) % args.mesh_step == 0 or frame == high or onset or not args.every_frame)
                    if clip == 'Neutral':
                        elbows = [rig.pose.bones[key] for key in ('Forearm_L', 'Forearm_R')]
                        raw_elbows = np.array([b.head for b in elbows])
                    pushes, raw, solved = sample(rig, height, clip, outfit, covered, visibility if measure else None)
                    if clip == 'Neutral':
                        correction = np.array([b.head for b in elbows]) - raw_elbows
                        if previous is not None and frame == previous[0] + 1:
                            # A tiny wrist contact once introduced an 8 mm elbow tick.
                            delta = np.linalg.norm(correction - previous[1], axis=1).max()
                            assert delta < .002, (name, driver, frame, delta)
                        previous = frame, correction
                    row['poses'] += 1
                    row['measured'] += int(measure)
                    row['corrected_hands'] += sum(p > 0 for p in pushes)
                    row['max_push_mm'] = max(row['max_push_mm'], round(max(pushes)*1000, 2))
                    row['before'] = max(row['before'], round(raw, 2))
                    if solved > row['after']:
                        row['after'], row['worst_frame'] = round(solved, 2), int(frame)
                rows.append(row)
    assert rows and (age >= 18 or all(r['clip'].startswith(('Bystander', 'Neutral')) for r in rows))
    assert visibility.checked_uv == set(visibility.indices), (name, visibility.checked_uv)
    for row in rows:
        if row['clip'] in ('WorkshopNeutral', 'TrailNeutral'):
            assert row['after'] < 5, (name, row)
    return dict(name=name, poses=sum(r['poses'] for r in rows), measured=sum(r['measured'] for r in rows),
                before=max(r['before'] for r in rows), after=max(r['after'] for r in rows), clips=rows)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('names', nargs='+', choices=list(CAST)+['all'])
    p.add_argument('--assets', type=Path, default=DEFAULT_OUTPUT)
    p.add_argument('--gear', type=Path, default=DEFAULT_OUTPUT.parent/'PulseWardrobe')
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--every-frame', action='store_true')
    p.add_argument('--mesh-step', type=int, default=1, help='Visibility sample interval. Onsets are always measured.')
    p.add_argument('--lod', type=int, choices=(0, 1), default=0)
    args = p.parse_args()
    if args.mesh_step < 1:
        p.error('--mesh-step must be positive')
    args.output.mkdir(parents=True, exist_ok=True)
    for name in (CAST if args.names == ['all'] else args.names):
        result = verify(name, args)
        (args.output/f'{name}.json').write_text(json.dumps(result, indent=2)+'\n')
        print('PASS', {k: v for k, v in result.items() if k != 'clips'}, flush=True)
