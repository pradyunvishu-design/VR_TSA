"""Export only the newly drawn care textiles and compatible bind joints."""
import bpy
import numpy as np

from common import RES,OUT,export,mesh_part
from rig import BONES,CAST,assign_weights,smooth
from review import load,wear
from padding import dress
from mantle import Shoulders


def reference(name):
    arm,objects=load(RES/'PulseCast'/(name+'.fbx'))
    body=[objects['Body_LOD0'],objects['Body_LOD1']]
    outfits=wear(arm,RES/'PulseWardrobe',name)
    gear=[outfits['Cold_LOD0'],outfits['Cold_LOD1']]
    return arm,body,gear


def make(name,arm,body,gear):
    height=CAST[name][1]
    wrist=np.array(arm.data.bones['Hand_L'].head_local)*1000
    mat=bpy.data.materials.new('FieldCare')
    blanket=Shoulders(gear,body,arm,height)
    models=blanket.make(),*dress(body,arm)
    parts=[]
    for model in models:
        _,v,f=next(model.batches())
        obj=mesh_part(model.name,(v,f),mat)
        if model.name=='ShoulderDrape':
            weights=blanket.bind(v[:,:3])
        else:
            length=wrist[2]-v[:,2]
            transition=smooth(-18*height,18*height,length)
            weights=np.zeros((len(v),len(BONES)))
            weights[:,BONES.index('Hand_L')]=transition
            weights[:,BONES.index('Forearm_L')]=1.-transition
        order=np.argsort(weights,axis=1)
        np.put_along_axis(weights,order[:,:-4],0.,axis=1)
        weights/=weights.sum(1,keepdims=True)
        quant=np.rint(weights*255).astype(int)
        quant[np.arange(len(quant)),weights.argmax(axis=1)]+=255-quant.sum(axis=1)
        assign_weights(obj,quant/255)
        obj.parent=arm
        obj.modifiers.new('Existing actor','ARMATURE').object=arm
        parts.append(obj)
    return parts


def build(name,folder=OUT):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm,body,gear=reference(name)
    layers=make(name,arm,body,gear)
    export([arm,*layers],folder/('Trail_'+name+'.fbx'),True)
