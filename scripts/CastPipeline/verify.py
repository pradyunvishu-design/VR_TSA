#!/usr/bin/env python3
"""Read the exported FBXs back into Blender and test the actual skinned geometry."""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
import numpy as np
from build import DEFAULT_OUTPUT
from detail import EXPRESSIONS
from mathutils import Matrix
from PIL import Image
from review import (
    CUFF_HEIGHT,
    CUFF_RADIUS,
    CUFF_SIDES,
    clinical_reach,
    cuff_width,
    everyday_pose,
    load,
    pose,
)
from rig import BONES, CAST, REFERENCE, coords, edges
from surface import texcoords

SOCKETS = {
    "GripTarget_R": "Hand_R", "ColdHandTarget": "Hand_L", "AssessmentTarget": "Head",
    "WoundTarget": "Forearm_R", "UpperArmTarget": "UpperArm_R", "ClothingTarget": "Chest",
    "ThighTarget": "Thigh_R",
}


def vec(values, precision=5):
    return [round(float(v), precision) for v in values]


def assert_meta(path, wanted):
    if path.parent != DEFAULT_OUTPUT:
        return
    meta = Path(str(path) + '.meta').read_text()
    keys = {line.strip() for line in meta.splitlines()}
    for field, value in wanted.items():
        assert f"{field}: {value}" in keys, f"Check {field} on {path.name}"


def check_assets(root, name):
    fbx, atlas = root / (name+'.fbx'), root / (name+'_Atlas.png')
    payload = fbx.read_bytes()
    assert str(Path.home()).encode() not in payload, "Local path in FBX metadata."
    assert_meta(fbx, {"importBlendShapes": 1, "generateSecondaryUV": 0, "preserveHierarchy": 1, "importUVs": -1,
                          "optimizeGameObjects": 0, "optimizeBones": 0, "importAnimation": 0, "maxBonesPerVertex": 4})
    assert_meta(atlas, {"enableMipMap": 1, "alphaUsage": 1, "textureCompression": 1})
    with Image.open(atlas) as image:
        assert image.mode == 'RGBA' and image.width == image.height and image.width in [1024, 2048]
        assert image.getchannel('A').getextrema() == (0, 255)
        assert all(span[1] - span[0] > 100 for span in image.getextrema()[:3])
    return {"file_bytes": [fbx.stat().st_size, atlas.stat().st_size],
            "sha256": [hashlib.sha256(p.read_bytes()).hexdigest() for p in [fbx, atlas]]}


def section(mesh, mask, level=.24):
    """Mask-plane intersections. Linear interpolation matches the runtime cutout shader."""
    triangles = np.array([t.vertices for t in mesh.loop_triangles])
    loops = np.array([t.loops for t in mesh.loop_triangles])
    q = mask[loops, 0]
    active = (q.min(1) < level) & (q.max(1) >= level)
    a, q = triangles[active], q[active]
    b, r = np.roll(a, 1, 1), np.roll(q, 1, 1)
    mix = np.divide(level-q, r-q, out=np.zeros_like(q), where=(r != q))
    hit = (mix > 0) & (mix <= 1)
    return a[hit], b[hit], mix[hit, None]


def check_body(lod, body, rig, adult):
    assert body.parent == rig and len(body.data.materials) == 1
    assert any(m.type == 'ARMATURE' and m.object == rig for m in body.modifiers)
    mesh = body.data
    assert list(mesh.uv_layers.keys()) == ['Atlas', 'ClinicalMask', 'WardrobeMask'], list(mesh.uv_layers.keys())
    uv = texcoords(mesh.uv_layers[0])
    mask = texcoords(mesh.uv_layers[1])
    apparel = texcoords(mesh.uv_layers[2])
    assert np.isfinite(apparel).all() and apparel.min() >= -.001 and apparel.max() <= 1.001
    if rig.name == "Infant Rig":
        assert apparel.max() == 0
    else:
        assert apparel[:, 1].max() == 1
        if not adult:
            assert apparel[:, 0].max() == 0
    assert np.isfinite(uv).all() and uv.min() >= -.001 and uv.max() <= 1.001
    assert np.isfinite(mask).all() and mask.min() >= -.001 and mask.max() <= 1.001
    if adult:
        assert (mask.max(0) > .999).all() and np.max(mask[:, 0]*mask[:, 1]) == 0
    else:
        assert mask.max() == 0
    assert {g.name for g in body.vertex_groups} == set(BONES)
    assert all(0 < len(v.groups) <= (2 if lod else 4) and abs(sum(g.weight for g in v.groups)-1) < .002 for v in mesh.vertices)
    base = coords(mesh)
    neutral = coords(body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data)
    assert np.max(abs(neutral-base)) < .0001, "Residual pose or nonzero imported expression."
    count = len(mesh.loop_triangles)
    assert count < (45000 if lod == 0 else 11000), count
    assert np.isfinite(base).all()
    if not lod:
        expected = list(EXPRESSIONS) + (["LipSwelling"] if adult else [])
        shapes = mesh.shape_keys.key_blocks
        assert list(shapes.keys())[1:] == expected
        for key in expected:
            points = np.empty(base.size, np.float32)
            shapes[key].data.foreach_get("co", points)
            delta = np.linalg.norm(points.reshape(-1, 3) - base, axis=1)
            assert shapes[key].value == 0 and .0001 < delta.max() < .025, (key, delta.max())
    else:
        assert not mesh.shape_keys
    return section(mesh, mask)


def hierarchy(rig):
    out = {}
    for b in rig.data.bones:
        parent = b.parent
        position = parent.matrix_local.inverted() @ b.head_local if parent else b.head_local
        axes = b.matrix_local.to_3x3().transposed()
        out[b.name] = {
            "parent": parent.name if parent else "—", "origin": vec(b.head_local),
            "local": vec(position), "axes": [vec(row, 4) for row in axes],
        }
    return out


def exercise(name, rig, bodies, cuts, every_frame):
    age, height = CAST[name]
    radius, max_stretch, poses = 0., 0., 0
    clearance = float("inf")
    clip_names = []
    neutral = [coords(o.data) for o in bodies]
    links = [edges(o.data) for o in bodies]

    def measure(check_wrap=False):
        nonlocal radius, max_stretch, poses, clearance
        poses += 1
        graph = bpy.context.evaluated_depsgraph_get()
        for lod, body in enumerate(bodies):
            p = coords(body.evaluated_get(graph).data)
            assert np.isfinite(p).all()
            assert np.max(abs(p)) < 3 * height, "Runaway vertex"
            if check_wrap:
                a, b, mix = cuts[lod]
                edge = p[a] + (p[b]-p[a])*mix
                origin = np.array(rig.pose.bones["Forearm_R"].head)
                tip = np.array(rig.pose.bones["Hand_R"].head)
                assert len(edge) > 8
                axis = tip-origin
                t = (edge-origin) @ axis / np.dot(axis, axis)
                distance = np.linalg.norm((edge-origin)-t[:, None]*axis, axis=1)
                # Use the inscribed circle so the test is independent of seam orientation.
                cover = np.interp((t-.25)/.52, CUFF_HEIGHT, CUFF_RADIUS) * cuff_width(height)
                free = cover*np.cos(np.pi/CUFF_SIDES)-distance
                radius = max(radius, float(distance.max()))
                clearance = min(clearance, float(free.min()))
            # Check the actual mesh rather than the projected bone locations.
            if poses < 4 or poses % 9 == 0:
                a, b = links[lod].T
                current = np.linalg.norm(p[a] - p[b], axis=1)
                rest = np.linalg.norm(neutral[lod][a] - neutral[lod][b], axis=1)
                max_stretch = max(max_stretch, float((current-rest).max()))

    measure()
    if name != 'Isla':
        for seated in (False, True):
            for bone in rig.pose.bones:
                bone.matrix_basis = Matrix.Identity(4)
            everyday_pose(rig, seated)
            measure()
        if age >= 18:
            drivers = [REFERENCE, REFERENCE.parent/'DiningMan.fbx', REFERENCE.parent/'PracticeWorkshopMan.fbx']
        else:
            drivers = [REFERENCE.parent / ('PracticeGirl.fbx' if name in ('Ava','Maya') else 'PracticeBoy.fbx')]
        for file in drivers:
            existing = set(bpy.data.actions)
            driver, hidden = load(file, True)
            for obj in hidden.values():
                obj.hide_set(True)
            for action in sorted(set(bpy.data.actions) - existing, key=lambda a: a.name):
                clip = action.name.split('|')[-1]
                lo, hi = [int(v) for v in action.frame_range]
                samples = range(lo, hi+1) if every_frame else np.unique(np.linspace(lo, hi, 5).astype(int))
                clip_names.append(clip)
                scenario = 0
                if not clip.endswith('Neutral') and clip != "MealIdle":
                    if file.stem == "DiningMan":
                        scenario = 1
                    elif clip.startswith('Road'):
                        scenario = 2
                    elif clip.startswith('Workshop'):
                        scenario = 3
                    elif clip.startswith('Trail'):
                        scenario = 4
                for frame in samples:
                    pose(rig, driver, action, frame)
                    if scenario:
                        clinical_reach(rig, scenario)
                    measure(scenario == 3)
    assert clearance > 0, f"Uncovered mask on {name}: {clearance:.5f} m"
    return {"poses": poses, "clips": clip_names, "workshop_radius_m": round(radius, 5),
            "test_cuff_radius_m": round(cuff_width(height), 5) if age >= 18 else 0.,
            "minimum_clearance_m": round(clearance, 5) if age >= 18 else None,
            "sampled_max_edge_extension_m": round(max_stretch, 5)}


def verify(name, args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    root = args.assets.resolve()
    age, height = CAST[name]
    result = dict(name=name, age_years=age, barefoot_m=height, **check_assets(root, name))
    rig, meshes = load(root / (name+'.fbx'))
    assert rig.name == ('Infant Rig' if name == 'Isla' else 'Practice Rig')
    assert not bpy.data.actions
    bones = rig.data.bones
    assert set(bones.keys()) == set(BONES + ["Root"]) | set(SOCKETS), bones.keys()
    for b, expected in SOCKETS.items():
        assert bones[b].parent.name == expected, b
    assert set(meshes) == {"Body_LOD0", "Body_LOD1"}
    bodies = [meshes["Body_LOD0"], meshes["Body_LOD1"]]
    cuts = [check_body(i, body, rig, age >= 18) for i, body in enumerate(bodies)]
    p = coords(bodies[0].data)
    result["bounds_m"] = [vec(p.min(0)), vec(p.max(0))]
    result["triangles"] = [len(b.data.loop_triangles) for b in bodies]
    result["bones"] = hierarchy(rig)
    if name == "Isla":
        assert bones['Head'].head_local.y > bones['Hips'].head_local.y
        assert np.ptp(p, 1).max() < .68 and np.ptp(p, 0)[1] > .61
    else:
        assert bones['Head'].head_local.z > bones['Hips'].head_local.z
        assert bones['AssessmentTarget'].head_local.y < bones['Head'].head_local.y
        assert abs(p[:,2].min()) < .015 and abs(p[:,2].max() - height) < .095
    result.update(exercise(name, rig, bodies, cuts, args.every_frame))
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output/(name+'.json')).write_text(json.dumps(result, indent=2) + "\n")
    print(name, {k:result[k] for k in ('triangles','poses','workshop_radius_m','test_cuff_radius_m','sampled_max_edge_extension_m')}, flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('names', nargs='+', choices=list(CAST)+['all'])
    p.add_argument('--assets', type=Path, default=DEFAULT_OUTPUT)
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--every-frame', action='store_true', help='Exercise every integer FBX frame instead of five per clip.')
    opts = p.parse_args()
    for person in (CAST if opts.names == ['all'] else opts.names):
        verify(person, opts)
