#!/usr/bin/env python3
"""Reopen, rebind and exercise the role-specific wardrobe against its matching cast."""
import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
import numpy as np
from build import DEFAULT_OUTPUT
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from PIL import Image
from review import clinical_reach, everyday_pose, load, pose, wear
from rig import BONES, CAST, REFERENCE, coords, edges, loop_indices
from surface import texcoords
from tailoring import kinds_for, tile
from wardrobe import GEAR_OUTPUT, WALKING

LIMITS = {'Cold': (6500, 1900), 'Work': (4900, 1450), 'Cafe': (3500, 950)}


def assert_masks(body, adult):
    mesh = body.data
    assert list(mesh.uv_layers.keys()) == ['Atlas', 'ClinicalMask', 'WardrobeMask']
    uv, clinical, cover = (texcoords(layer) for layer in mesh.uv_layers)
    assert cover.max() <= 1.0001 and cover.min() >= -.0001
    assert (cover[tile(uv, 'Upper'), 1] > .5).all()
    assert not cover[tile(uv, 'Iris')].any()
    if adult:
        assert clinical[:, 0].max() > .99 and clinical[:, 1].max() > .99
        assert np.max(cover[clinical[:, 0] > 0., 0]) < .5
        assert np.max(cover[clinical[:, 1] > .5, 1]) < .5
        assert cover[:, 0].max() > .5
    else:
        assert not cover[:, 0].any()
    eye = np.zeros(len(mesh.vertices), bool)
    eye[loop_indices(mesh)[tile(uv, 'Iris')]] = True
    p = coords(mesh)[eye]
    eyes = []
    for side in (-1, 1):
        pts = p[p[:, 0]*side > 0]
        eyes.append((float(np.mean(pts[:, 0])), float(np.min(pts[:, 1])), float(np.mean(pts[:, 2]))))
    return eyes


def assert_outfit(part, rig, kind, lod, eyes):
    mesh = part.data
    assert part.parent == rig
    assert len(part.modifiers) == 1 and part.modifiers[0].object == rig
    assert len(mesh.materials) == 1 and not mesh.shape_keys
    assert {g.name for g in part.vertex_groups}.issubset(BONES)
    assert list(mesh.uv_layers.keys()) == ['Atlas', 'ClinicalMask']
    uv, clinical = (texcoords(layer) for layer in mesh.uv_layers)
    assert np.isfinite(uv).all() and .0 <= uv.min() and uv.max() <= 1.
    assert np.isfinite(clinical).all() and .0 <= clinical.min() and clinical.max() <= 1.
    if kind != 'Cold':
        assert not clinical.any()
    max_weights = 2 if lod else 4
    for v in mesh.vertices:
        assert 1 <= len(v.groups) <= max_weights
        assert abs(sum(g.weight for g in v.groups)-1.) < .001
    assert len(mesh.loop_triangles) <= LIMITS[kind][lod]
    original = coords(mesh)
    evaluated = coords(part.evaluated_get(bpy.context.evaluated_depsgraph_get()).data)
    residual = np.max(abs(original - evaluated))
    assert residual < .0001, (part.name, residual)
    # A central forward ray from each iris must clear helmet, guard and hat.
    shell = BVHTree.FromPolygons(evaluated, [list(face.vertices) for face in mesh.loop_triangles],
                                 all_triangles=True)
    for eye in eyes:
        hit = shell.ray_cast(Vector(eye), Vector((0., -1., 0.)), .25)
        assert hit[0] is None, (part.name, eye, hit)


def source_files(name):
    if CAST[name][0] >= 18:
        return [REFERENCE, REFERENCE.parent/'PracticeWorkshopMan.fbx']
    return [REFERENCE.parent/('PracticeGirl.fbx' if name in ('Ava', 'Maya') else 'PracticeBoy.fbx')]


def sample_roles(kinds, clip):
    if clip.startswith('Trail'):
        return ('Cold',), 4
    if clip.startswith(('Road', 'Workshop')):
        return ('Work',), 2 if clip.startswith('Road') else 3
    if clip.startswith('Bystander') or clip == 'Neutral':
        return kinds, 0
    return (), 0


def exercise(name, rig, pieces, every_frame):
    kinds = kinds_for(name)
    reports = {k: {'poses': 0, 'clips': 0, 'sampled_max_extension_mm': 0.,
                   'triangles': [len(pieces[k+'_LOD'+str(lod)].data.loop_triangles) for lod in (0, 1)]}
               for k in kinds}
    edges_by_part = {}
    for part in pieces.values():
        p = coords(part.data)
        a, b = edges(part.data).T
        edges_by_part[part.name] = (a, b, np.linalg.norm(p[a]-p[b], axis=1))

    def measure(roles):
        graph = bpy.context.evaluated_depsgraph_get()
        for k in roles:
            record = reports[k]
            record['poses'] += 1
            for lod in (0, 1):
                part = pieces[k + '_LOD' + str(lod)]
                p = coords(part.evaluated_get(graph).data)
                assert np.isfinite(p).all() and np.max(abs(p)) < CAST[name][1] * 3
                if record['poses'] < 4 or record['poses'] % 11 == 0:
                    a, b, reference = edges_by_part[part.name]
                    change = float(np.max(np.linalg.norm(p[a]-p[b], axis=1)-reference)) * 1000
                    record['sampled_max_extension_mm'] = max(round(change, 2), record['sampled_max_extension_mm'])

    measure(kinds)
    for seated in (False, True):
        for bone in rig.pose.bones:
            bone.matrix_basis = Matrix.Identity(4)
        everyday_pose(rig, seated)
        measure([kind for kind in kinds if not seated or kind != 'Cafe'])
    for file in source_files(name):
        before = set(bpy.data.actions)
        driver, _ = load(file, True)
        for action in sorted(set(bpy.data.actions)-before, key=lambda a: a.name):
            clip = action.name.split('|')[-1]
            roles, scenario = sample_roles(kinds, clip)
            if not roles:
                continue
            for kind in roles:
                reports[kind]['clips'] += 1
            low, high = map(int, action.frame_range)
            samples = range(low, high+1) if every_frame else np.unique(np.linspace(low, high, 5).astype(int))
            for frame in samples:
                pose(rig, driver, action, frame)
                if scenario and not clip.endswith('Neutral'):
                    clinical_reach(rig, scenario)
                measure(roles)
    for role, result in reports.items():
        assert result['clips'] > 0, (name, role)
    return reports


def verify(name, args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, meshes = load(args.assets / (name + '.fbx'))
    kinds = kinds_for(name)
    pieces = wear(rig, args.gear, name)
    assert set(pieces.keys()) == {f'{k}_LOD{lod}' for k in kinds for lod in (0, 1)}
    assert not bpy.data.actions and len(rig.data.bones) == 25
    bpy.context.view_layer.update()
    for lod in (0, 1):
        eyes = assert_masks(meshes[f'Body_LOD{lod}'], CAST[name][0] >= 18)
        for kind in kinds:
            assert_outfit(pieces[f'{kind}_LOD{lod}'], rig, kind, lod, eyes)
    fbx = args.gear/(name+'_Gear.fbx')
    if args.gear.resolve() == GEAR_OUTPUT:
        meta = fbx.with_suffix('.fbx.meta').read_text()
        for option in ['generateSecondaryUV: 0', 'optimizeGameObjects: 0', 'preserveHierarchy: 1',
                       'optimizeBones: 0', 'importAnimation: 0', 'maxBonesPerVertex: 4']:
            assert option in meta, (fbx, option)
    report = {'name': name, 'bytes': fbx.stat().st_size, 'sha256': hashlib.sha256(fbx.read_bytes()).hexdigest(),
              'roles': exercise(name, rig, pieces, args.every_frame)}
    args.output.mkdir(exist_ok=True, parents=True)
    (args.output/(name+'.json')).write_text(json.dumps(report, indent=2)+'\n')
    print(name, report['roles'], flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('names', nargs='+', choices=[*WALKING, 'all'])
    parser.add_argument('--assets', type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument('--gear', type=Path, default=GEAR_OUTPUT)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--every-frame', action='store_true')
    options = parser.parse_args()
    with Image.open(options.gear / 'Gear_Atlas.png') as atlas:
        assert atlas.size == (512, 512) and atlas.mode == 'RGB'
    for person in WALKING if options.names == ['all'] else options.names:
        verify(person, options)
