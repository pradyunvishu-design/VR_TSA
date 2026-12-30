#!/usr/bin/env python3
"""Prepare rigged Unity FBX files and RGBA atlases from Resting_Cast_12 revision 2."""
import argparse
import json
import re
import sys
import uuid
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
import numpy as np
from detail import add_expressions, curl_shells, expression_names, groom, short_shell
from mathutils import Matrix
from rig import (
    BONES,
    CAST,
    PRACTICE,
    REFERENCE,
    Skeleton,
    assign_weights,
    coords,
    drape_hair,
    edges,
    loop_indices,
    smooth,
    tuck_underlayers,
)
from scipy.spatial import cKDTree
from surface import Atlas
from tailoring import wardrobe_mask

DEFAULT_OUTPUT = PRACTICE / "Resources" / "PulseCast"
DEFAULT_MASTERS = Path.home() / "Downloads" / "Resting_Cast_12" / "Models"

# Per-piece triangle targets. The closer level retains expression channels.
BUDGET = {
    'skin': (11500, 2350), 'eye': (490, 110), 'brows': (0, 0), 'lashes': (300, 0),
    'teeth': (1050, 0), 'tongue': (200, 0), 'outfit': (10500, 2550), 'hair': (3000, 950),
    'feet': (1550, 420), 'sock': (350, 110), 'sleeve': (105, 0), 'trim': (85, 0),
}


def role_of(name):
    if 'exposed skin' in name:
        return 'skin'
    lookup = (
        ("Eye ", "eye"), ("Brows", "brows"), ("Lashes", "lashes"),
        ("Teeth", "teeth"), ("Tongue", "tongue"), ("Hair", "hair"),
        ("Outfit", "outfit"), ("01 ", "outfit"), ("02 ", "outfit"),
        ("Socks", "sock"), ("04 ", "sock"), ("Sleeve", "sleeve"),
        ("Footwear", "feet"), ("Booties", "feet"), ("03 ", "feet"),
        ("05 ", "feet"), ("06 ", "feet"),
    )
    return next((role for start, role in lookup if name.startswith(start)), 'trim')


def select(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def source_parts():
    meshes, guides = [], []
    for obj in list(bpy.context.scene.objects):
        if obj.type == 'CURVES':
            guides.append(obj)
            continue
        if obj.type not in ('MESH', 'CURVE') or obj.name in ('Studio floor', 'Seamless backdrop', 'Corneal film'):
            # Studio set and refractive cornea film do not belong in the opaque game mesh.
            bpy.data.objects.remove(obj, do_unlink=True)
            continue
        if obj.type == 'CURVE':
            obj.data.bevel_resolution = 0
            obj.data.resolution_u = 2
            select([obj])
            bpy.ops.object.convert(target='MESH')
            obj = bpy.context.object
        obj.modifiers.clear()
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        obj.data.transform(obj.matrix_world)
        obj.matrix_world = Matrix.Identity(4)
        meshes.append(obj)
    meshes.sort(key=lambda o: role_of(o.name) != 'skin')
    return meshes, guides


def simplify(obj, target):
    triangles = len(obj.data.loop_triangles)
    if triangles <= target:
        return
    select([obj])
    decimate = obj.modifiers.new("Realtime geometry", 'DECIMATE')
    decimate.ratio = target / triangles
    decimate.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=decimate.name)


def retain_bends(obj):
    """Restore a joint ring where decimation left a long, sharply changing weighted edge."""
    import bmesh  # Registered by bpy on import.

    mesh = obj.data
    p = coords(mesh)
    e = edges(mesh)
    weights = np.zeros((len(p), len(obj.vertex_groups)), np.float32)
    for vertex in mesh.vertices:
        for group in vertex.groups:
            weights[vertex.index, group.group] = group.weight
    a, b = e.T
    changed = np.abs(weights[a]-weights[b]).max(1)
    split = np.flatnonzero((changed > .43) & (np.linalg.norm(p[a]-p[b], axis=1) > .032))
    if not len(split):
        return
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.edges.ensure_lookup_table()
    bmesh.ops.subdivide_edges(bm, edges=[bm.edges[i] for i in split], cuts=1)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def clinical_masks(body, rig):
    """Unity TEXCOORD1.x maps elbow to wrist on the right, .y maps cold fingers on the left."""
    mesh = body.data
    v = coords(mesh)
    uv = np.zeros((len(v), 2), np.float32)
    if rig.age >= 18:
        groups = {g.index: g.name for g in body.vertex_groups}
        right = np.zeros(len(v), bool)
        left = np.zeros(len(v), bool)
        for p in mesh.vertices:
            occupied = {groups[g.group] for g in p.groups if g.weight > .025}
            right[p.index] = bool(occupied & {'Forearm_R', 'Hand_R'})
            left[p.index] = 'Hand_L' in occupied
        elbow = rig.joints['Forearm_R']
        axis = rig.joints['Hand_R'] - elbow
        uv[right, 0] = np.clip((v[right]-elbow) @ axis / (axis @ axis), 0, 1)
        wrist = rig.joints['Hand_L']
        end = v[left][v[left, 2] <= np.quantile(v[left, 2], .13)].mean(0)
        axis = end - wrist
        uv[left, 1] = smooth(.36, .72, (v[left]-wrist) @ axis / (axis @ axis))
    channel = mesh.uv_layers.new(name="ClinicalMask", do_init=False)
    channel.uv.foreach_set("vector", uv[loop_indices(mesh)].ravel())
    mesh.uv_layers.active = mesh.uv_layers["Atlas"]
    mesh.uv_layers["Atlas"].active_render = True


def fit_accessories(parts, rig):
    """Bind trim, cuffs, fasteners and plackets to their actual original fabric."""
    garments = [o for o in parts if role_of(o.name) == 'outfit']
    weights = {o: rig.weights(o, 'outfit') for o in garments}
    points = np.vstack([coords(o.data) for o in garments])
    cloth = np.vstack([weights[o] for o in garments])
    arm_columns = [i for i, key in enumerate(BONES) if key.startswith(('UpperArm','Forearm','Hand'))]
    arm = cloth[:, arm_columns].sum(1) > .18
    surfaces = {is_arm: (cKDTree(points[arm == is_arm]), cloth[arm == is_arm]) for is_arm in [False, True]}
    for part in parts:
        role = role_of(part.name)
        if part in weights:
            continue
        if role in ('trim', 'sleeve'):
            # Some assets named "Sleeve edge" actually mark waist rivets or
            # trouser hems. Transfer from the nearest sewn layer, not the label.
            p = coords(part.data)
            cuff = role == 'sleeve' and np.ptp(p, axis=0).max() > .025
            cuff |= part.name.startswith(('Rolled hem 1', 'Rolled hem 2'))
            if rig.infant and p[:, 1].max() < -.15:
                cuff = False
            tree, layer = surfaces[cuff]
            distance, index = tree.query(p, k=3)
            blend = (distance+.0002)**-2
            blend /= blend.sum(1, keepdims=True)
            weights[part] = (layer[index] * blend[:, :, None]).sum(1)
        else:
            weights[part] = rig.weights(part, role)
    return weights


def make_body(base, locks, rig, lod, shader):
    parts = []
    for src in base:
        role = role_of(src.name)
        target = BUDGET[role][lod]
        if src.name.startswith("01 "):
            target = int(.67*target)
        if src.name.startswith("02 "):
            target = int(.33*target)
        if not target:
            continue
        obj = src.copy()
        obj.data = src.data.copy()
        bpy.context.scene.collection.objects.link(obj)
        simplify(obj, target)
        if role in ('outfit', 'skin'):
            retain_bends(obj)
        if role == 'hair':
            drape_hair(obj, rig)
        if not lod:
            add_expressions(obj, role, rig)
        parts.append(obj)
    for obj in locks:
        if obj is None:
            continue
        drape_hair(obj, rig)
        assign_weights(obj, rig.weights(obj, "hair"))
        if obj.name.startswith("Beard") and not lod:
            add_expressions(obj, "beard", rig)
        parts.append(obj)
    for obj in parts:
        obj.data.materials.clear()
        obj.data.materials.append(shader)
        for f in obj.data.polygons:
            f.material_index = 0
            f.use_smooth = True
    select(parts)
    bpy.ops.object.join()
    body = bpy.context.object
    body.name = f"Body_LOD{lod}"
    body.data.name = body.name
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=2 if lod else 4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    if not lod:
        assert list(body.data.shape_keys.key_blocks.keys())[1:] == list(expression_names(rig))
        body.active_shape_key_index = 0
        for key in body.data.shape_keys.key_blocks:
            key.value = 0.0
    assert len(body.data.materials) == 1, "A cast body must use a single shared atlas."
    assert len(body.data.uv_layers) == 1, "Remove unused source UVs."
    clinical_masks(body, rig)
    assert all(0 < len(v.groups) <= (2 if lod else 4) and abs(sum(g.weight for g in v.groups) - 1) < .001
               for v in body.data.vertices), "Invalid skin weighting"
    return body


def meta_for(path, template):
    # Existing GUIDs are authoritative. Never regenerate or replace an imported meta.
    target = Path(str(path) + ".meta")
    if target.exists():
        return
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'https://github.com/pradyunvishu-design/VR_TSA/PulseCast/' + path.name)
    template = re.sub(r"(?m)^guid: .*", f"guid: {guid.hex}", template)
    target.write_text("\n".join(line.rstrip() for line in template.splitlines()) + "\n")


def metas(dest, fbx, png):
    meta_for(dest, (PRACTICE / "Resources.meta").read_text())
    model = REFERENCE.with_suffix('.fbx.meta').read_text()
    model = re.sub(r"    clipAnimations:.*?    isReadable:", "    clipAnimations: []\n    isReadable:", model, flags=re.DOTALL)
    model = model.replace("importAnimation: 1", "importAnimation: 0").replace("optimizeBones: 1", "optimizeBones: 0")
    model = model.replace("preserveHierarchy: 0", "preserveHierarchy: 1")
    model = model.replace("importCameras: 1", "importCameras: 0").replace("importLights: 1", "importLights: 0")
    meta_for(fbx, model)
    tex = (REFERENCE.parent / 'ShirtIndigo.png.meta').read_text()
    for key, value in {"enableMipMap": 1, "filterMode": 2, "aniso": 2, "textureCompression": 1,
                       "alphaIsTransparency": 1, "alphaTestReferenceValue": .34}.items():
        tex = re.sub(r"(?m)^([ ]*" + key + ": ).*", r"\g<1>" + str(value), tex)
    meta_for(png, tex)


def portable_source_name(fbx):
    """Remove the absolute source path embedded by Blender's binary FBX writer.

    This FBX string is display metadata. Keep its byte count and all following
    node offsets identical. Refuse to guess if the pinned exporter format changes.
    """
    data = fbx.read_bytes()
    marker = b'Original|ApplicationNativeFileS\x07\0\0\0KStringS\0\0\0\0S\0\0\0\0S'
    if data.count(marker) != 1:
        raise ValueError("Check the Blender FBX native file field before exporting.")
    index = data.index(marker) + len(marker)
    size = int.from_bytes(data[index:index+4], 'little')
    start = index+4
    old = data[start:start+size]
    source = fbx.stem.encode('utf-8') + b'.blend'
    if not old.rstrip().endswith(source):
        raise ValueError("Unexpected Blender source name in the FBX header.")
    label = b'Resting_Cast_12/Models/' + source
    if len(label) > size:
        label = source
    portable = label.ljust(size, b' ')
    if old != portable:
        fbx.write_bytes(data[:start] + portable + data[start+size:])


def build(name, args):
    src = args.masters / (name + ".blend")
    dest = args.output.resolve()
    dest.mkdir(exist_ok=True, parents=True)
    fbx, atlas_path = dest / (name + ".fbx"), dest / (name + "_Atlas.png")
    bpy.ops.wm.open_mainfile(filepath=str(src.resolve()), load_ui=False, use_scripts=False)
    bpy.ops.object.select_all(action='DESELECT')
    parts, guides = source_parts()
    atlas = Atlas()
    textured = [o for o in parts if atlas.remap(o)]
    rig = Skeleton(name, parts)
    atlas.capture_roots(guides, name)
    locks = [[groom(o, rig, atlas, lod, args.size) for o in guides] for lod in [0, 1]]
    cap = next((o for o in parts if 'afro01' in o.name), None)
    if cap:
        for lod, mesh in enumerate(curl_shells(cap, guides[0], rig, atlas, args.size)):
            locks[lod].append(mesh)
        parts.remove(cap)
    if name in ('Marcus', 'Ethan', 'Daniel'):
        for lod, mesh in enumerate(short_shell(guides, rig, atlas, args.size)):
            locks[lod].append(mesh)
        parts = [o for o in parts if 'short04' not in o.name]
    for o in guides:
        bpy.data.objects.remove(o, do_unlink=True)
    if not args.reuse_texture or not atlas_path.exists():
        atlas.bake(textured, atlas_path, args.size)
    for part in parts:
        tuck_underlayers(part, role_of(part.name), rig)
    weights = fit_accessories(parts, rig)
    for part in parts:
        assign_weights(part, weights[part])
        part.data.uv_layers.remove(part.data.uv_layers['Source'])
        part.data.uv_layers.active = part.data.uv_layers['Atlas']
    shader = bpy.data.materials.new("PulseCast")
    bodies = [make_body(parts, locks[level], rig, level, shader) for level in (0, 1)]
    arm = rig.armature()
    for body in bodies:
        wardrobe_mask(body, arm, name)
        body.parent = arm
        body.modifiers.new('Practice skin', 'ARMATURE').object = arm
    select([arm, *bodies])
    bpy.ops.export_scene.fbx(
        filepath=str(fbx), use_selection=True, object_types={'MESH', 'ARMATURE'},
        axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        use_tspace=False, use_custom_props=False, embed_textures=False,
        path_mode='STRIP', use_armature_deform_only=False)
    portable_source_name(fbx)
    if dest == DEFAULT_OUTPUT:
        metas(dest, fbx, atlas_path)
    report = {
        "name": name, "height_m": rig.height, "age_years": rig.age,
        "bones": len(arm.data.bones), "lod_triangles": [len(b.data.loop_triangles) for b in bodies],
        "vertices": [len(b.data.vertices) for b in bodies],
        "dimensions_m": np.ptp(coords(bodies[0].data), axis=0).round(4).tolist(),
        "fbx_bytes": fbx.stat().st_size, "atlas_bytes": atlas_path.stat().st_size,
    }
    print(json.dumps(report), flush=True)
    if args.report:
        args.report.mkdir(parents=True, exist_ok=True)
        (args.report / f"{name}.json").write_text(json.dumps(report, indent=2) + "\n")


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('names', nargs='+', choices=list(CAST) + ["all"])
    p.add_argument('--masters', type=Path, default=DEFAULT_MASTERS)
    p.add_argument('--output', type=Path, default=DEFAULT_OUTPUT)
    p.add_argument('--size', type=int, default=2048, choices=[1024, 2048])
    p.add_argument('--report', type=Path)
    p.add_argument('--reuse-texture', action='store_true', help="For mesh iteration only. Rebuild after any swatch change.")
    options = p.parse_args()
    for person in (CAST if options.names == ['all'] else options.names):
        build(person, options)
