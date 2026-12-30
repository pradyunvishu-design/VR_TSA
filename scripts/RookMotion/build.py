#!/usr/bin/env python3
"""Articulate the team's single Rook.obj. Keep the existing geometry and palette."""
import hashlib
import re
import sys
import uuid
from pathlib import Path

sys.dont_write_bytecode = True
import bpy
import numpy as np
from mathutils import Vector
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components

ROOT = Path(__file__).resolve().parents[2]
PRACTICE = ROOT/'New Unity Project/Assets/Practice'
SOURCE = PRACTICE/'Characters/Rook.obj'
PALETTE = PRACTICE/'Characters/CharacterPalette.png'
DEST = PRACTICE/'Resources/RookMotion'
CODE = PRACTICE/'Scripts/RookMotion'
RIG = DEST/'RookRig.fbx'
SOURCE_SHA = 'c71c9745f6285100730b088ce75d68d9dd524945e852c5b19d2e0d7018e61162'
PALETTE_SHA = 'bb6040c4bad713015d488ef0eb92d95f6dbf0dc609442b64cdf438fa800ec5d8'


def source():
    # This island map is specific to the team's mesh. A revised model needs a
    # reviewed mapping, especially around the shoulder shell and badge.
    assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == SOURCE_SHA
    assert hashlib.sha256(PALETTE.read_bytes()).hexdigest() == PALETTE_SHA
    lines = SOURCE.read_text().splitlines()

    def values(prefix):
        return np.array([list(map(float, line.split()[1:])) for line in lines if line.startswith(prefix)])

    vertices, normals, uv = values('v '), values('vn '), values('vt ')
    indices = np.array([[list(map(int, corner.split('/'))) for corner in line.split()[1:]]
                        for line in lines if line.startswith('f ')]) - 1
    faces, tex, normal = indices.transpose(2, 0, 1)
    assert np.array_equal(normal, faces) and len(vertices) == len(normals) == 6768
    assert faces.shape == (13283, 3) and np.min(indices) >= 0
    edges = np.vstack((faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]))
    graph = csr_matrix((np.ones(len(edges)), edges.T), shape=(len(vertices),)*2)
    count, islands = connected_components(graph, directed=False)
    assert count == 66
    assert np.all(islands[faces] == islands[faces[:, :1]]) and np.all(tex == tex[:, :1])
    return vertices, normals, faces, uv[tex], islands


def to_blender(points, normals=False):
    # OBJ +Y is up, -Z points out through the optics. Shift the source by
    # the same 28 cm as the five live scene carriers. No scale or mirroring.
    p = np.asarray(points, float).copy()
    if not normals:
        p[..., 1] -= .28
    return p[..., [0, 2, 1]] * [-1., 1., 1.]


def skeleton():
    bones = {
        'Body': (None, (0., .28, 0.)),
        'Head': ('Body', (0., .281, 0.)),
        'Crown': ('Head', (0., .56, 0.)),
        'FaceCenter': ('Head', (0., .401, 0.)),
        'Lamp': ('Head', (0., .401, -.148)),
        'Badge': ('Body', (0., .216, -.116)),
    }
    for side, sign in (('A', 1), ('B', -1)):
        bones['Shoulder'+side] = 'Body', (.096*sign, .237, .006)
        bones['Elbow'+side] = 'Shoulder'+side, (.139*sign, .199, .002)
        bones['Tip'+side] = 'Elbow'+side, (.167*sign, .137, -.002)
        bones['Foot'+side] = 'Body', (.058*sign, .086, .003)
    return bones


def group(index):
    if index in (0, 35, 36) or 2 <= index <= 17:
        return 'Head'
    if 18 <= index <= 20:
        return 'Lamp'
    if 28 <= index <= 32:
        return 'Badge'
    if 40 <= index < 52:
        return ('Shoulder' if (index-40) % 6 < 2 else 'Elbow') + ('A' if index < 46 else 'B')
    if index >= 52:
        return 'Foot' + ('A' if index < 59 else 'B')
    return 'Body'


def robot():
    points, normals, faces, uv, islands = source()
    mesh = bpy.data.meshes.new('Shell')
    mesh.from_pydata(to_blender(points), [], faces)
    mesh.update()
    for f in mesh.polygons:
        f.use_smooth = True
    mesh.normals_split_custom_set_from_vertices(to_blender(normals).tolist())
    layer = mesh.uv_layers.new(name='Palette')
    layer.uv.foreach_set('vector', uv.astype(np.float32).ravel())
    mesh.materials.append(bpy.data.materials.new('Cast colours'))
    obj = bpy.data.objects.new('Shell', mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.shape_key_add(name='Basis')
    eyes = (islands >= 14) & (islands <= 17)
    x = (abs(points[eyes, 0]) - .084) / .035
    for label, opening, arc in (('Blink', .115, .001), ('Smile', .53, .013)):
        pose = points.copy()
        pose[eyes, 1] = .401 + (points[eyes, 1]-.401)*opening + arc*(.50-x*x)
        key = obj.shape_key_add(name=label)
        key.data.foreach_set('co', to_blender(pose).astype(np.float32).ravel())

    arm = bpy.data.armatures.new('Rook joints')
    rig = bpy.data.objects.new('Rook joints', arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key, (parent, center) in skeleton().items():
        bone = arm.edit_bones.new(key)
        bone.head = Vector(to_blender(center))
        bone.tail = bone.head + Vector((0., 0., .022))
        if parent:
            bone.parent = arm.edit_bones[parent]
        bone.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    labels = np.array([group(i) for i in islands])
    for label in np.unique(labels):
        obj.vertex_groups.new(name=label).add(np.where(labels == label)[0].tolist(), 1., 'REPLACE')
    obj.parent = rig
    obj.modifiers.new('Rigid panels', 'ARMATURE').object = rig
    obj.select_set(True)
    return obj, rig


def metadata(path, template='fileFormatVersion: 2\nguid: pending\n'):
    meta = Path(str(path)+'.meta')
    if meta.exists():
        return
    key = 'https://github.com/pradyunvishu-design/VR_TSA/' + path.relative_to(ROOT).as_posix()
    guid = uuid.uuid5(uuid.NAMESPACE_URL, key).hex
    cleaned = '\n'.join(line.rstrip() for line in template.splitlines())+'\n'
    meta.write_text(re.sub('(?m)^guid: .*', 'guid: '+guid, cleaned))


def metas():
    for folder in (CODE, DEST):
        metadata(folder, (PRACTICE/'Resources.meta').read_text())
    template = (PRACTICE/'Resources/PulseCast/Amara.fbx.meta').read_text()
    template = template.replace('weldVertices: 1', 'weldVertices: 0').replace('maxBonesPerVertex: 4',
                                                                             'maxBonesPerVertex: 1')
    metadata(RIG, template)
    for path in [*CODE.glob('*.cs'), *DEST.glob('*.shader')]:
        metadata(path)


def main():
    DEST.mkdir(exist_ok=True, parents=True)
    CODE.mkdir(exist_ok=True, parents=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obj, rig = robot()
    bpy.ops.export_scene.fbx(
        filepath=str(RIG), use_selection=True, object_types={'MESH', 'ARMATURE'},
        axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        use_tspace=False, use_custom_props=False, embed_textures=False,
        path_mode='STRIP', use_armature_deform_only=False)
    raw = RIG.read_bytes()
    assert all(p not in raw for p in (b'/Users/', b'/home/', b':\\Users\\', b'file:///'))
    metas()
    print(RIG.name, len(obj.data.vertices), 'vertices', len(obj.data.polygons), 'faces',
          len(rig.data.bones), 'pivots', len(raw), 'bytes')


if __name__ == '__main__':
    main()
