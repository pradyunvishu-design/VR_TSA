"""Reimport the project assets for a Blender-only mechanics and fit review."""
import argparse
import sys

import bpy
import numpy as np
from mathutils import Matrix

from kit import ROOT,RES,TEMP,DOC,TARGET,imported,split,transform
from pouch import pose
from survey import glove,attachment,prop,injector,finger_states,pull_pose
from tailor import person,waist,offset
from review import material,outfit_visibility
from clearance import clear_torso
from rig import CAST
sys.path.insert(0,str(ROOT/'scripts'))
from FieldCareArt.preview import print_material,place_material,stage


def place(ob,at,mat):
    t=at.copy()
    t[:3,3]*=.001
    ob.matrix_world=Matrix(t)@ob.matrix_world
    place_material(ob,mat)


def bag(folder,state,position,mat,waist_key=None):
    meshes,points=split(imported(folder/'Pouch.fbx'))
    for k,mesh in meshes.items():
        if k.startswith('Belt_'):
            if k!='Belt_'+str(waist_key): mesh.hide_render=True
            else: place(mesh,position,mat)
    for key,m in pose(state).items():
        place(meshes[key],position@m,mat)
    hardware,g=prop('epinephrine')
    seat=injector(points['Socket'],g)
    for obj in hardware.values():
        place(obj,position@seat,mat)
    return transform(points['Zip'],pose(state)['Slide'])


def on_cast(folder,name,style,kind):
    arm,base,outfits=person(name)
    mat=print_material()
    for key in base[0].data.shape_keys.key_blocks:key.value=0
    outfit_visibility(material(base[0],RES/'PulseCast'/(name+'_Atlas.png')),style)
    base[1].hide_render=True
    if style!='Everyday':
        coat=outfits[style+'_LOD0']
        coat.hide_render=False
        material(coat,RES/'PulseWardrobe/Gear_Atlas.png')
    clear_torso(arm,CAST[name][1],style if style!='Everyday' else None)
    bpy.context.view_layer.update()
    rigs=imported(folder/'Pouch.fbx')
    anchor=np.array(rigs[name+'_'+style].matrix_world.translation)*1000
    axis=np.array(rigs['Axis_'+name+'_'+style].matrix_world.translation)*1000
    for obj in rigs.values():bpy.data.objects.remove(obj,do_unlink=True)
    location=offset(waist(arm.pose.bones),anchor,axis)
    t={'Open':1.,'Shut':0.,'PinchLeft':.32,'PinchRight':.32}[kind]
    tab=bag(folder,t,location,mat,name+'_'+style)
    if kind.startswith('Pinch'):
        left=kind=='PinchLeft'
        gauntlet(folder,left,'Pinch',location,tab)
        focus=transform(tab,location)*.001
        side=1.06 if left else -1.06
        stage(.236,focus+np.array([side,-1.11,.13]),focus,ground=-.02)
        return
    focus=location[:3,3]*.001+np.array([0.,-.04,.03])
    stage(.716,focus+np.array([-.48,-1.12,.40]),focus,ground=-.02)


def gauntlet(folder,left,state,position=np.eye(4),tab=None):
    mat=print_material()
    hand,marks=glove(left)
    if tab is not None:
        align,_=pull_pose(finger_states(hand)['Pinch'],marks['Pinch_Pinch'],left,tab)
        position=position@align
    if state!='Rest':hand.data.shape_keys.key_blocks[state].value=1.
    fibre=print_material()
    ink=next(node for node in fibre.node_tree.nodes if node.type=='TEX_IMAGE')
    ink.image=bpy.data.images.load(str(RES/'ResponderHands/GloveWeave.png'),check_existing=True)
    place(hand,position,fibre)
    meshes,_=split(imported(folder/'Wrist.fbx'))
    for key,at in attachment(left).items(): place(meshes[key],position@at,mat)


def setup(view,folder):
    if view.startswith('Glove'):
        left='Left' in view
        gauntlet(folder,left,'Rest' if left else 'Point')
        stage(.314,(.38 if left else -.38,-.36,1.27),(0,-.009,.009),ground=-.113)
    elif '-' in view:
        kind,name,style=view.split('-')
        on_cast(folder,name,style,kind)
    elif view=='Open':
        bag(folder,1.,np.eye(4),print_material())
        stage(.283,(.22,-1.2,1.14),(0,-.044,-.003),ground=-.103)
    elif view=='Shut':
        bag(folder,0.,np.eye(4),print_material())
        stage(.269,(-.42,-1.06,.44),(0,-.021,.002),ground=-.074)
    else: raise ValueError(view)


def render(view,full):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup(view,TARGET if full else TEMP)
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.render.threads_mode='FIXED'
    scene.render.threads=2
    scene.cycles.samples=10 if full else 4
    scene.cycles.max_bounces=4
    scene.cycles.transparent_max_bounces=16
    scene.cycles.use_denoising=True
    scene.render.resolution_x=1430 if full else 870
    scene.render.resolution_y=round(scene.render.resolution_x*.707)
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.image_settings.file_format='JPEG' if full else 'PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.render.image_settings.quality=94
    scene.render.use_stamp=False
    scene.render.use_stamp_filename=False
    scene.render.filepath=str((DOC if full else TEMP)/(view+('.jpg' if full else '.png')))
    bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--full',action='store_true')
    p.add_argument('views',nargs='+')
    args=p.parse_args()
    (DOC if args.full else TEMP).mkdir(exist_ok=True,parents=True)
    for view in args.views: render(view,args.full)
