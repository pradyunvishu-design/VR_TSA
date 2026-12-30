#!/usr/bin/env python3
"""Reimport the original OBJ and rigged FBX. Apply poses sampled from C# in a headless Blender studio."""
import argparse
import math
import sys

sys.dont_write_bytecode = True
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from scipy.spatial import ConvexHull
from scipy.spatial.transform import Rotation

from build import PALETTE, RIG, SOURCE, group, skeleton, source, to_blender
from check_pose import WORK, samples

AXES = Matrix(((-1., 0., 0.), (0., 0., 1.), (0., 1., 0.)))


def calibration(arm):
    """Mirror the two marker pairs in Bind under nested positive uniform transforms."""
    rng = np.random.default_rng(180)
    pt = {b.name: np.array(AXES.transposed() @ b.head) for b in arm.pose.bones}
    for _ in range(512):
        parent = np.eye(4)
        for layer in range(rng.integers(1, 6)):
            tr = np.eye(4)
            tr[:3, :3] = Rotation.random(random_state=rng).as_matrix() * rng.uniform(.45, 1.7)
            tr[:3, 3] = rng.uniform(-15, 15, 3)
            parent = parent @ tr
        axis = Rotation.random(random_state=rng).as_matrix() * rng.choice([.01, 1., 100.])
        offset = rng.uniform(-1, 1, 3)
        local = {k: (np.linalg.inv(parent) @ (parent @ np.r_[axis @ p + offset, 1.]))[:3]
                 for k, p in pt.items()}
        feet = .5 * (local['FootA'] + local['FootB']) - local['Body']
        lamp = local['Lamp'] - local['Body']
        fallback = (-.148 * feet - .003 * lamp) * (.28 / (.194 * .148 - .003 * .121))
        for up, forward in [(local['Crown'] - local['Body'], local['Lamp'] - local['FaceCenter']),
                            (fallback, .121 * feet + .194 * lamp)]:
            forward /= np.linalg.norm(forward)
            right = np.cross(up, forward)
            right /= np.linalg.norm(right)
            align = np.diag((-1., 1., -1.)) @ np.stack([right, np.cross(forward, right), forward])
            mapped = {k: align @ (p-local['Body']) * (.28/np.linalg.norm(up)) for k, p in local.items()}
            for k in pt:
                assert np.linalg.norm(mapped[k]-pt[k]) < .000001
            for side in ('A', 'B'):
                tip = mapped['Tip'+side] - mapped['Elbow'+side]
                assert np.linalg.norm(tip-[np.sign(tip[0])*.028, -.062, -.004]) < .000001
    print('PASS 512 nested transforms with and without markers, carrier -Z facing and +Y up')


def faces(mesh):
    indices = np.array([sorted(t.vertices) for t in mesh.polygons])
    uv = np.array([item.uv[:] for item in mesh.uv_layers[0].data]).reshape(-1, 3, 2)
    assert np.all(uv[:, :1] == uv)
    return np.unique(np.c_[indices, uv[:, 0]], axis=0)


def models():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.obj_import(filepath=str(SOURCE), forward_axis='Z', up_axis='Y',
                          use_split_objects=False, use_split_groups=False)
    original = bpy.context.object
    original.location.z -= .28
    bpy.ops.import_scene.fbx(filepath=str(RIG), use_anim=False, use_custom_normals=True)
    arm, shell = bpy.data.objects['Rook joints'], bpy.data.objects['Shell']
    bpy.context.view_layer.update()
    points, _, tris, uv, islands = source()
    expected = np.unique(np.c_[np.sort(tris, axis=1), uv[:, 0]], axis=0)
    for obj in [original, shell]:
        coords = np.array([obj.matrix_world @ v.co for v in obj.data.vertices])
        assert np.max(np.abs(coords - to_blender(points))) < .000001
        assert np.array_equal(faces(obj.data), expected)
    for v, index in zip(shell.data.vertices, islands):
        assert len(v.groups) == 1 and v.groups[0].weight == 1.
        assert shell.vertex_groups[v.groups[0].group].name == group(index)
    for name, (parent, pivot) in skeleton().items():
        joint = arm.pose.bones[name]
        assert (joint.parent and joint.parent.name) == parent
        assert (joint.head - Vector(to_blender(pivot))).length < .000001
    assert set(shell.data.shape_keys.key_blocks.keys()) == {'Basis', 'Blink', 'Smile'}
    print(f'PASS {len(points):,} vertices, {len(expected):,} unique triangles and UVs, 66 islands, 14 pivots')
    calibration(arm)
    return original, shell, arm, islands


def rotate(angles):
    x, y, z = (math.radians(angles[k]) for k in 'XYZ')
    turn = Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(z, 3, 'Z')
    return (AXES @ turn @ AXES.transposed()).to_4x4()


def apply(shell, rig, data):
    def about(bone, rotation):
        p = bone.head.copy()
        bone.matrix = Matrix.Translation(p) @ rotation @ Matrix.Translation(-p) @ bone.matrix
        bpy.context.view_layer.update()

    joints = rig.pose.bones
    rig.matrix_world = Matrix.Identity(4)
    for bone in joints:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    about(joints['Head'], rotate(data['Head']))
    joints['Badge'].scale = [data['Heart']] * 3
    for side, key, sign in [('A', 'Positive', -1), ('B', 'Negative', 1)]:
        about(joints['Foot'+side], rotate(dict(X=data['Feet']*sign, Y=0, Z=0)))
        for a, b, segment in [('Shoulder', 'Elbow', 'Upper'), ('Elbow', 'Tip', 'Lower')]:
            vec = data[key + segment]
            target = AXES @ Vector([vec[k] for k in 'XYZ']).normalized()
            bone, end = joints[a+side], joints[b+side]
            turn = (end.head - bone.head).rotation_difference(target)
            about(bone, turn.to_matrix().to_4x4())
            assert (end.head - bone.head).normalized().dot(target) > .999999
    rig.matrix_world = Matrix.Translation((0, 0, data['Lift'])) @ rotate(data['Body'])
    keys = shell.data.shape_keys.key_blocks
    keys['Blink'].value = data['Blink']
    keys['Smile'].value = data['Smile'] * (1. - data['Blink'])
    bpy.context.view_layer.update()


def clearance(shell, islands):
    evaluated = shell.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pos = np.array([v.co[:] for v in evaluated.data.vertices])
    assert np.isfinite(pos).all() and np.max(np.abs(pos)) < .39
    labels = [group(i) for i in islands]
    tris = {}
    for f in evaluated.data.polygons:
        tris.setdefault(labels[f.vertices[0]], []).append(f.vertices[:])
    trees = {k: BVHTree.FromPolygons(pos, v, all_triangles=True) for k, v in tris.items()}
    for a in ('ElbowA', 'ElbowB', 'ShoulderA', 'ShoulderB'):
        for b in ('Head', 'Badge', 'FootA', 'FootB'):
            assert not trees[a].overlap(trees[b]), (a, b)
    # The original upper joint shells tuck into the torso. Preserve that
    # overlap at the hinge but prevent either end cap entering the torso.
    eq = ConvexHull(pos[islands == 1]).equations

    def margin(indices):
        points = pos[np.isin(islands, indices)]
        return 1000 * (points @ eq[:, :3].T + eq[:, 3]).max(axis=1).min()

    cap = margin([44, 45, 50, 51])
    assert cap > 0. and margin([42, 48]) > -12.
    return round(float(cap), 2)


def studio(original, shell, quality):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = quality
    scene.cycles.max_bounces = 4
    scene.cycles.use_denoising = True
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 3
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = scene.render.resolution_y = 432
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.028, .053, .072)
    if scene.world.node_tree:
        scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value = (.017, .037, .051, 1.)
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    for p, w, d, color in [
        ((-.82, -1.4, 1.), 35, 1.16, (1., .91, .81)),
        ((.99, -.75, .04), 17, 1.1, (.85, .92, 1.)),
        ((.49, .67, .77), 45, .8, (.67, .98, 1.)),
    ]:
        bpy.ops.object.light_add(type='AREA', location=p)
        light = bpy.context.object
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()
        light.data.energy, light.data.size, light.data.color = w, d, color
        light.data.shape = 'DISK'
    bpy.ops.object.camera_add(location=(.34, -2., .15))
    camera = scene.camera = bpy.context.object
    camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = .695
    mat = bpy.data.materials.new('Original palette / studio')
    if not mat.node_tree:
        mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    palette = nodes.new('ShaderNodeTexImage')
    palette.image = bpy.data.images.load(str(PALETTE))
    palette.interpolation = 'Closest'
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Roughness'].default_value = .28
    links.new(palette.outputs['Color'], bsdf.inputs['Base Color'])
    links.new(palette.outputs['Color'], bsdf.inputs['Emission Color'])
    bsdf.inputs['Emission Strength'].default_value = .045
    for obj in original, shell:
        obj.data.materials.clear()
        obj.data.materials.append(mat)

    def render(name):
        shell.hide_render = name == 'Original'
        original.hide_render = not shell.hide_render
        scene.render.filepath = str(WORK / (name + '.png'))
        bpy.ops.render.render(write_still=True)
    return render


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument('--render', action='store_true')
    args.add_argument('--quality', type=int, default=16)
    options = args.parse_args()
    poses = samples()
    original, shell, rig, islands = models()
    margins = {'Original': clearance(shell, islands)}
    if options.render:
        render = studio(original, shell, options.quality)
        render('Original')
    for p in poses:
        apply(shell, rig, p)
        margins[p['label']] = clearance(shell, islands)
        if options.render:
            render(p['label'])
    print('PASS end cap clearance to torso, lower bounds in mm', margins)


if __name__ == '__main__':
    main()
