#!/usr/bin/env python3
"""Reimport the practice cast to measure fitted sightlines and the diner bend in memory."""
from __future__ import annotations

import functools
import math
import os
from pathlib import Path
import re
import sys

sys.dont_write_bytecode = True
for variable in ('OMP_NUM_THREADS', 'OPENBLAS_NUM_THREADS', 'VECLIB_MAXIMUM_THREADS'):
    os.environ[variable] = '1'
ROOT = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(ROOT / 'scripts' / name) for name in ('PracticeQA', 'CastPipeline')]

import bpy
import numpy as np
from mathutils import Matrix
from check_scenes import CASES, REF, parse_scene, require
from scene_layout import add, matrix_product, mul, trs, vector
from review import DEFAULT_OUTPUT, clinical_reach, load, pose
from clearance import clear_torso
from rig import CAST, PRACTICE, coords

ADULTS = [name for name, (age, _) in CAST.items() if age >= 18]
ORIGINAL = (-4.4, -1.65)
# Initial study matches the measured poses in the art probes. Sample the sustained
# choking loop separately, since players can reach the person after onset.
SAMPLES = (('distress', 35), ('onset', 26), ('distress', 24), ('distress', 24), ('distress', 31))


def diner_settings():
    """Read the actual north aisle slot and the runtime's full bend and reaction amplitude."""
    scripts = PRACTICE / 'Scripts'
    text = (scripts / 'PracticeRoom.Patients.cs').read_text(encoding='utf-8-sig')
    lines = [x for x in text.splitlines() if x.lstrip().startswith('{ new(')]
    require(len(lines) == 5, 'Review the authored patient marks')
    pairs = re.findall(r'new\(([-+.\d]+)f?,\s*([-+.\d]+)f?\)', lines[1])
    require(len(pairs) == 6, 'Review the diner slots')
    motion = (scripts / 'Cast/PulseCastActor.Airway.cs').read_text(encoding='utf-8-sig')
    bend = re.search(r'correction = \(([.\d]+)f - current\) \* engagement', motion)
    pulse = re.search(r'AngleAxis\(correction \+ ([.\d]+)f \* reaction', motion)
    require(bend and pulse, 'Review PositionDiner before sampling these poses')
    return tuple(map(float, pairs[1])), float(bend[1]), float(pulse[1])


def cart_bounds(docs, transforms):
    """Use both enabled solid boxes belonging to the north instrument station."""
    @functools.lru_cache(None)
    def world(key):
        t, obj = transforms[key], docs[key]
        name = obj.attr('m_Name')
        active = obj.attr('m_IsActive') == '1'
        matrix, pos = trs(t)
        parent = REF.match(t.attr('m_Father'))[1]
        if parent == '0':
            return matrix, pos, name, active
        above, offset, label, visible = world(docs[parent].ref('m_GameObject'))
        return (matrix_product(above, matrix), add(offset, mul(above, pos)),
                label + '/' + name, active and visible)

    boxes = []
    for d in docs.values():
        if d.kind not in (65, 135, 136) or 'm_GameObject:' not in d.fields:
            continue
        if d.attr('m_IsTrigger') == '1' or d.attr('m_Enabled') == '0':
            continue
        matrix, pos, path, active = world(d.ref('m_GameObject'))
        if not active or not path.startswith('Location art/Response cart/'):
            continue
        # A world AABB is exact for the unchanged axis-aligned boxes.
        require(d.kind == 65 and np.allclose(matrix, np.diag(np.diag(matrix))),
                'Review rotated or non-box cart shapes')
        centre = np.array(add(pos, mul(matrix, vector(d.attr('m_Center')))))
        half = np.abs(matrix) @ np.array(vector(d.attr('m_Size'))) / 2
        boxes.append((path.split('/')[-1], centre - half, centre + half))
    require(sorted(x[0] for x in boxes) == ['Enamel drawer housing', 'Instrument worktop'],
            'Review the two north cart boxes')
    return boxes


def scene_inputs(index):
    label = CASES[index][0]
    docs = parse_scene((PRACTICE / 'Scenes' / (label + '.unity')).read_text(encoding='utf-8-sig'))
    transforms = {d.ref('m_GameObject'): d for d in docs.values() if d.kind == 4 and 'm_GameObject:' in d.fields}
    camera, = [d for d in docs.values() if d.kind == 20 and d.attr('m_Enabled') == '1']
    eye = trs(transforms[camera.ref('m_GameObject')])[1][1]
    fov = float(camera.attr('field of view'))
    lead, = [d for d in docs.values() if d.kind == 114 and 'Practice.PracticePatient' in d.fields
             and d.attr('patientId') == '0']
    obj = lead.ref('m_GameObject')
    require(np.allclose(trs(transforms[obj])[0], np.eye(3)) and
            REF.match(transforms[obj].attr('m_Father'))[1] == '0', 'Review the actor root')
    player, = [d for d in docs.values() if d.kind == 114 and 'Practice.CasePatientAnimation' in d.fields
               and d.ref('m_GameObject') == obj]
    animator = docs[player.ref('animator')]
    prefab = docs[animator.ref('m_PrefabInstance')]
    props = dict(re.findall(r'propertyPath: (\S+)\s+value: ([^\n]+)', prefab.fields))
    rotation = [float(props['m_LocalRotation.' + key]) for key in 'xyzw']
    origin = [float(props['m_LocalPosition.' + key]) for key in 'xyz']
    require(np.allclose(rotation, [0, 1, 0, 0], atol=1e-6) and np.allclose(origin, 0),
            'Review imported FBX axes and local offset')
    source = PRACTICE / 'Characters' / (props['m_Name'] + '.fbx')
    meta = Path(str(source) + '.meta').read_text(encoding='utf-8-sig')
    guid = re.search(r'^guid: (\w+)', meta, re.M)[1]
    takes = {}
    for key in ('onset', 'distress'):
        require('guid: ' + guid in player.attr(key), 'Review animation source for ' + label)
        clip = re.search(r'takeName: [^\n]+\|([^\n]+)\s+internalID: ' + player.ref(key) +
                         r'\s+firstFrame: 0\s+lastFrame: (\d+)', meta)
        require(clip, 'Cannot resolve ' + label + ' ' + key)
        takes[key] = (clip[1], int(clip[2]))
    return label, source, takes, eye, fov, cart_bounds(docs, transforms) if index == 1 else []


def angle(forward, target):
    """Absolute vertical angle after yawing and pitching a level camera at the live face."""
    right = np.cross((0., 0., 1.), forward)
    up = np.cross(forward, right / np.linalg.norm(right))
    return abs(math.degrees(math.atan2(target @ up, target @ forward)))


def visibility(rig, eye, fov, distance):
    # In Blender the character looks down -Y. +Z is up. Sight lines are relative to the actor.
    origin = np.array((0., -distance, eye))
    face, head, chest = (np.array(rig.pose.bones[key].head) for key in ('AssessmentTarget', 'Head', 'Chest'))
    direction = face - origin
    require(-.45 < face[1] < -.04 and 1.1 < face[2] < 2, 'Unexpected upright face socket')
    direction /= np.linalg.norm(direction)
    angles = [angle(direction, point - origin) for point in (np.array((0., 0., 1.2)), head, chest)]
    return face[2], angles[0] > fov / 2, min(angles) > fov / 2


def bend_pose(rig, height, target, fraction, reaction):
    """Approximate PositionDiner, followed by the project's two arm fitting passes."""
    bones = rig.pose.bones
    hips = bones['Hips']
    pivot = hips.head.copy()
    legs = [(bones['Thigh_' + s], bones['Thigh_' + s].matrix.copy()) for s in 'LR']
    axis = bones['Neck'].head - pivot
    correction = (math.radians(target) - math.atan2(-axis.y, axis.z)) * fraction
    correction += math.radians(reaction)
    hips.matrix = Matrix.Translation(pivot) @ Matrix.Rotation(correction, 4, 'X') @ Matrix.Translation(-pivot) @ hips.matrix
    bpy.context.view_layer.update()
    for bone, prior in legs:
        bone.matrix = prior
    bpy.context.view_layer.update()
    clinical_reach(rig, 1)
    clear_torso(rig, height, None)
    bpy.context.view_layer.update()


def clearance(body, boxes, mark):
    cloud = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    world = np.asarray(cloud.matrix_world)
    points = coords(cloud.data) @ world[:3, :3].T + world[:3, 3]
    # The FBX is exported with -Z forward, Y up and a half-turn on the Unity source.
    # Reflection across lateral X has no influence on front-plane separation here.
    placed = points[:, [0, 2, 1]] + np.array([mark[0], 0., mark[1]])
    require(np.isfinite(placed).all(), 'Invalid mesh sample')
    inside, nearest, gap = 0, math.inf, math.inf
    for _, low, high in boxes:
        delta = np.maximum(np.maximum(low - placed, placed - high), 0.)
        inside += np.all(delta == 0, axis=1).sum()
        nearest = min(nearest, np.linalg.norm(delta, axis=1).min())
        # A positive front-plane separation also excludes faces between vertices.
        gap = min(gap, placed[:, 2].min() - high[2])
    return inside, nearest, gap


def check():
    require(bpy.app.background, 'Run in an isolated background Python process')
    require(len(ADULTS) == 7, 'Review the intended adult roster')
    current, target, reaction = diner_settings()
    rooms = [scene_inputs(i) for i in range(len(CASES))]
    old, moved = {}, {}
    sweep, vertical = [], {}
    for index, (label, source, takes, eye, fov, boxes) in enumerate(rooms):
        observations = {}
        first, frame = SAMPLES[index]
        require(frame <= takes[first][1], 'Review sampled frame')
        for name in ADULTS:
            bpy.ops.wm.read_factory_settings(use_empty=True)
            rig, parts = load(DEFAULT_OUTPUT / (name + '.fbx'))
            body = parts['Body_LOD0']
            for key in body.data.shape_keys.key_blocks:
                key.value = .6 if key.name == 'Concern' else 0
            driver, _ = load(source, True)
            clips = {key: next(a for a in bpy.data.actions if a.name.endswith('|' + take))
                     for key, (take, _) in takes.items()}
            pose(rig, driver, clips[first], frame)
            for y in sorted({1.20, 1.60, eye}):
                for r in (.60, .80, 1.20):
                    observations.setdefault((y, r), []).append(visibility(rig, y, fov, r))
            if index != 1:
                continue
            frames = [(first, frame)] + [('distress', round(k * takes['distress'][1])) for k in (.25, .5, .75)]
            for key, tick in frames:
                fractions = [(k / 4, 0.) for k in range(5)] + [(1., -reaction), (1., reaction)]
                for weight, impulse in fractions:
                    pose(rig, driver, clips[key], tick)
                    bend_pose(rig, CAST[name][1], target, weight, impulse)
                    sample = clearance(body, boxes, current)
                    sweep.append(sample)
                    if key == first and weight == 1. and impulse == 0.:
                        old[name] = clearance(body, boxes, ORIGINAL)
                        moved[name] = sample
        print(f'{label} | {takes[first][0]} frame {frame} | vertical FOV {fov:g} deg')
        for (y, r), sample in observations.items():
            vertical.setdefault((y, r), []).extend(sample)
            heights, torso, combined = zip(*sample)
            print(f'  eye {y:.2f} m, front {r:.2f} m, face {min(heights):.3f}–{max(heights):.3f} m, '
                  f'outside vertical view: fixed {sum(torso)}/{len(ADULTS)}, '
                  f'head/chest/fixed {sum(combined)}/{len(ADULTS)}')
    fixed_misses = combined_misses = checks = 0
    for (y, r), sample in sorted(vertical.items()):
        _, torso, combined = zip(*sample)
        fixed_misses += sum(torso)
        combined_misses += sum(combined)
        checks += len(sample)
        print(f'All venues | eye {y:.2f} m, front {r:.2f} m, vertical misses '
              f'{sum(torso)}/{len(sample)} fixed, {sum(combined)}/{len(sample)} head/chest/fixed')
    print(f'{checks} sightlines | fixed misses {fixed_misses} | head/chest/fixed misses {combined_misses}')
    print(f'Diner cart comparison | x,z {ORIGINAL} to {current} | {target:g} degree bend')
    for name in ADULTS:
        before, now = old[name], moved[name]
        print(f'  {name}: inside {before[0]} to {now[0]}, nearest sampled vertex '
              f'{before[1]:.3f} to {now[1]:.3f} m, new front gap {now[2]:.3f} m')
    print(f'{len(sweep)} diner samples | minimum vertex clearance {min(x[1] for x in sweep):.3f} m | '
          f'minimum front gap {min(x[2] for x in sweep):.3f} m')
    require(not any(x[0] or x[2] <= 0 for x in sweep), 'Review diner placement against north cart')
    require(not combined_misses, 'Review close-range projection of fitted sight targets')
    print('PASS sampled front clearance and vertical projection. Geometry estimates only.')


if __name__ == '__main__':
    check()
