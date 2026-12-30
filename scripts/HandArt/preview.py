"""Render unbranded hand forms at physical scale, using two CPU threads."""
import argparse
import math

import bpy
import numpy as np
from mathutils import Vector, Matrix, Euler

from surface import ASSETS,ART,TEMP,REVIEW,preview_material
from fitting import FIT,load_fbx


def mm(xyz):
    return Matrix.Translation(Vector(xyz)*.001)


def orient(deg):
    return Euler(tuple(map(math.radians,deg)),'XYZ').to_matrix().to_4x4()


def stage(width,direction,focus=(0,0,.03),dark=True):
    scene=bpy.context.scene
    lens=bpy.data.cameras.new('Grip study')
    lens.type='ORTHO'
    lens.ortho_scale=width
    lens.clip_start=.002
    camera=bpy.data.objects.new('Hand camera',lens)
    scene.collection.objects.link(camera)
    camera.location=direction
    camera.rotation_euler=(Vector(focus)-Vector(direction)).to_track_quat('-Z','Y').to_euler()
    scene.camera=camera
    scene.world=bpy.data.worlds.new('Ambient')
    scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.36,.41,.48,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.42
    bpy.ops.mesh.primitive_plane_add(size=10,location=(0,0,-.0001))
    mat=bpy.data.materials.new('Backdrop')
    mat.use_nodes=True
    shade=mat.node_tree.nodes['Principled BSDF']
    shade.inputs['Base Color'].default_value=(.043,.071,.092,1) if dark else (.47,.56,.56,1)
    shade.inputs['Roughness'].default_value=.78
    bpy.context.object.data.materials.append(mat)
    for label,at,size,watts,tint in (
            ('North window',(-.6,-.19,.84),(.59,.62),24,(1,.93,.82)),
            ('High softbox',(.41,.59,.61),(.65,.16),16,(.73,.9,1)),
            ('Distant fill',(.45,-.69,.43),(.67,.81),5.1,(.9,.95,1))):
        data=bpy.data.lights.new(label,type='AREA')
        data.energy=watts
        data.shape='RECTANGLE'
        data.size,data.size_y=size
        data.color=tint
        light=bpy.data.objects.new(label,data)
        scene.collection.objects.link(light)
        light.location=at
        light.rotation_euler=(Vector(focus)-Vector(at)).to_track_quat('-Z','Y').to_euler()


def glove(folder,form,material,left):
    items=load_fbx(folder/('Left.fbx' if left else 'Right.fbx'))
    mesh=next(ob for ob in items.values() if ob.type=='MESH')
    refs={n:ob.matrix_world.translation*1000 for n,ob in items.items() if ob.type=='EMPTY'}
    for ob in items.values():
        if ob!=mesh: bpy.data.objects.remove(ob,do_unlink=True)
    mesh.data.materials.clear()
    mesh.data.materials.append(material)
    for shape in mesh.data.shape_keys.key_blocks:
        shape.value=1. if shape.name==form else 0.
    return mesh,refs


def place(members,x,y,angles):
    rotation=orient(angles)
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    floor=min((rotation @ member.matrix_world @ v.co).z for member in members
              for v in member.evaluated_get(deps).data.vertices)
    for obj in members:
        obj.matrix_world=mm((x,y,-floor*1000)) @ rotation @ obj.matrix_world


def held(folder,gloves,finish,key,left,x,y,angles):
    fit=FIT[key]
    hand,refs=glove(folder,fit.form,gloves,left)
    seat=refs['Grip_'+key]
    up=(refs['Dorsal_'+key]-seat).normalized()
    forward=(refs['Sight_'+key]-seat).normalized()
    rotation=Matrix([forward.cross(up),forward,up]).to_4x4()
    hand.matrix_world=rotation @ mm(-seat) @ hand.matrix_world
    members=[hand]
    data=load_fbx(ASSETS/'Resources/FieldKit'/(key+'.fbx'))
    pivot=data['Grip'].matrix_world.translation.copy()
    for name,item in data.items():
        if item.type!='MESH' or name in ('Connected','Lock','Riser'):
            bpy.data.objects.remove(item,do_unlink=True)
            continue
        item.data.materials.clear()
        item.data.materials.append(finish)
        item.matrix_world=orient((fit.tilt,0,0)) @ Matrix.Translation(-pivot) @ item.matrix_world
        members.append(item)
    place(members,x,y,angles)


def setup(name,folder):
    material=preview_material(folder/'GloveWeave.png')
    finish=preview_material(ASSETS/'Resources/FieldKit/FieldPrint.png')
    if name=='Poses':
        for key,left,x,y,r in [('Rest',False,-200,111,(0,0,-16)),('Press',False,-42,119,(0,167,9)),
                          ('Point',True,148,112,(0,25,10)),('Pinch',True,-168,-130,(0,137,-10)),
                          ('Fist',False,0,-120,(0,171,-10)),('Cup',False,152,-122,(0,-58,9))]:
            hand,_=glove(folder,key,material,left)
            place([hand],x,y,r)
        stage(.755,(.04,-.35,1.3),(0,.008,.025))
    elif name=='Equipment':
        for key,left,x,y,r in [('epinephrine',False,-168,107,(6,-33,-21)),('call',True,144,97,(-52,-5,-16)),
                          ('pressure',True,-132,-99,(-71,5,-22)),('water',False,82,-90,(-6,28,11))]:
            held(folder,material,finish,key,left,x,y,r)
        stage(.598,(0,-.39,1.7),(0,0,.045))
    elif name=='Carry':
        for key,left,x,y,r in [('preserve',False,82,123,(0,0,-6)),('tourniquet',True,-213,152,(-60,-21,11)),
                          ('monitor',False,-174,-168,(-36,0,19)),('protect',False,120,-135,(-62,-11,3))]:
            held(folder,material,finish,key,left,x,y,r)
        stage(.89,(0,-.66,1.6),(0,0,.05))
    else:
        raise ValueError(name)


def render(name,large=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup(name,ART if large else TEMP)
    sc=bpy.context.scene
    sc.render.use_stamp=False
    sc.render.use_stamp_filename=False
    sc.render.engine='CYCLES'
    sc.render.threads_mode='FIXED'
    sc.render.threads=2
    sc.cycles.device='CPU'
    sc.cycles.samples=14 if large else 5
    sc.cycles.max_bounces=4
    sc.cycles.use_denoising=True
    sc.render.resolution_x=1536 if large else 1056
    sc.render.resolution_y=round(sc.render.resolution_x*.725)
    sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.image_settings.file_format='JPEG' if large else 'PNG'
    sc.render.image_settings.color_mode='RGB'
    sc.render.image_settings.quality=95
    sc.render.filepath=str((REVIEW if large else TEMP)/(name+('.jpg' if large else '.png')))
    bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('scenes',nargs='+')
    parser.add_argument('--full',action='store_true')
    args=parser.parse_args()
    TEMP.mkdir(exist_ok=True,parents=True)
    if args.full: REVIEW.mkdir(exist_ok=True,parents=True)
    for scene in args.scenes:
        render(scene,args.full)
