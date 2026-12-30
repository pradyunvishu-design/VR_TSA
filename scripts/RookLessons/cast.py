"""Reimport the supplied adult rigs and their original service, café and winter outfits."""
import numpy as np
import bpy
from studio import RES,world_points,triangles,surface,unit
from tailor import person
from review import material,load,pose,clinical_reach
from clearance import clear_torso
from rig import REFERENCE,CAST


def diner(name='Amara',clip='CafeDistress',frame=35):
    rig,body,_=person(name)
    for key in body[0].data.shape_keys.key_blocks:key.value=0
    body[1].hide_render=True
    material(body[0],RES/'PulseCast'/(name+'_Atlas.png'))
    if clip:
        source=REFERENCE.parent/'DiningMan.fbx' if clip=='ThroatGrasp' else REFERENCE
        driver,hidden=load(source,True)
        for ob in hidden.values():ob.hide_render=True
        anim=next(a for a in bpy.data.actions if a.name.endswith('|'+clip))
        pose(rig,driver,anim,frame)
        if clip=='ThroatGrasp':clinical_reach(rig,1)
        clear_torso(rig,CAST[name][1],None)
        body[0].data.shape_keys.key_blocks['Concern'].value=.60
    bpy.context.view_layer.update()
    return rig,body[0]


def landmark(rig,key):
    return np.array(rig.pose.bones[key].head)*1000


def skin(body):
    bpy.context.view_layer.update()
    graph=bpy.context.evaluated_depsgraph_get()
    return surface(world_points(body,graph)*1000,triangles(body))
