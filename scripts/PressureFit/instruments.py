"""Reimport the applied devices and reproduce FieldInstrument's measured pivots and hardware motions."""
import math
import bpy
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree

from worker import KIT, basis
from rig import coords


def transform(fr, offset):
    out = np.eye(4)
    out[:3,:3] = fr
    out[:3,3] = offset
    return out


def material():
    mat = bpy.data.materials.get('Fitted equipment')
    if mat:
        return mat
    mat = bpy.data.materials.new('Fitted equipment')
    if not mat.node_tree:
        mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    atlas = nodes.new('ShaderNodeTexImage')
    atlas.image = bpy.data.images.load(str(KIT/'FieldPrint.png'),check_existing=True)
    uv = nodes.new('ShaderNodeUVMap')
    uv.uv_map = 'Finish'
    separate = nodes.new('ShaderNodeSeparateXYZ')
    bsdf = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
    links.new(atlas.outputs['Color'], bsdf.inputs['Base Color'])
    links.new(atlas.outputs['Color'], bsdf.inputs['Emission Color'])
    links.new(uv.outputs['UV'], separate.inputs['Vector'])
    links.new(separate.outputs['X'], bsdf.inputs['Roughness'])
    links.new(separate.outputs['Y'], bsdf.inputs['Emission Strength'])
    return mat


class Instrument:
    def __init__(self, name):
        self.name = name
        self.band = name == 'tourniquet_applied'
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(KIT/(name+'.fbx')), use_anim=False)
        scene = {o.name.split('.')[0]:o for o in set(bpy.context.scene.objects)-before}
        self.meshes = {k:o for k,o in scene.items() if o.type == 'MESH'}
        points = {k:np.array(o.matrix_world.translation) for k,o in scene.items()}
        origin = points['Origin']
        local = np.linalg.inv(transform(np.column_stack([points[k]-origin for k in ('Right','Up','Forward')]),origin))
        self.ref = {k:(local@np.r_[p,1.])[:3] for k,p in points.items()}
        self.rest = {k:local@np.array(o.matrix_world) for k,o in self.meshes.items()}
        self.vertices = {k:coords(o.data) for k,o in self.meshes.items()}
        self.faces = {k:np.array([t.vertices[:] for t in o.data.loop_triangles],int) for k,o in self.meshes.items()}
        assert np.max(np.abs(self.ref['Contact']-[0.,0.,-.046])) < 1.e-6
        for k,o in self.meshes.items():
            o.parent = None
            o.hide_render = True
            o.data.materials.clear()
            o.data.materials.append(material())
        self.fitted = {}

    def place(self, site, *, gap=0., locked=False, turns=0., radius=None, offset=(0.,0.)):
        if self.band:
            frame = basis(site.toward,site.outward)
            centre = np.asarray(site.centre)+frame@np.array([offset[0],0,offset[1]])
            size = site.band_radius if radius is None else radius
        else:
            frame = basis(site.axis,site.n)
            centre = np.asarray(site.middle)
            size = site.radius+.002 if radius is None else radius
        device = transform(frame,centre)
        scale = np.clip(size+gap,.025,.120)/.046
        outside = (.0497 if self.band else .0528)*(scale-1)
        mount = np.array([0,0,-outside])
        self.fitted = {}
        for k,o in self.meshes.items():
            o.hide_render = (k=='Lock' and not locked) or (k=='Riser' and locked)
            if o.hide_render:
                continue
            delta = np.eye(4)
            if k=='Body':
                delta[0,0] = delta[2,2] = scale
            elif k=='Return':
                p = self.ref['ReturnPivot']
                delta[:3,3] = p*(outside/np.linalg.norm(p))
            else:
                delta[:3,3] = mount
                if k=='Rod' and not locked:
                    seat = self.ref['Spindle']
                    rot = np.array(Matrix.Rotation(-turns*math.tau,3,'Z'))
                    delta[:3,:3] = rot
                    delta[:3,3] += seat-rot@seat+[0.,0.,-.012]
            world = device @ delta @ self.rest[k]
            assert np.linalg.det(world[:3,:3]) > 0
            o.matrix_world = Matrix(world)
            self.fitted[k] = self.vertices[k]@world[:3,:3].T+world[:3,3]
        bpy.context.view_layer.update()

    def tree(self, label):
        return BVHTree.FromPolygons(self.fitted[label],self.faces[label],all_triangles=True)
