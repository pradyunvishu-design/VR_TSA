"""Rebind exported layers to their original actors and render the stock trail clip."""
import bpy
import numpy as np
from mathutils import Vector

from common import RES
from trail import reference
from review import load,material,pose,clinical_reach,outfit_visibility
from clearance import clear_torso
from rig import REFERENCE,CAST


def rebind(name,folder):
    arm,bodies,clothes=reference(name)
    other,layers=load(folder/('Trail_'+name+'.fbx'))
    assert set(layers)=={'ShoulderDrape','Separators','Dressing'}
    assert set(arm.data.bones.keys())==set(other.data.bones.keys())
    for b in other.data.bones:
        deviation=np.abs(np.array(b.matrix_local)-np.array(arm.data.bones[b.name].matrix_local)).max()
        assert deviation<1.e-5,(name,b.name,deviation)
    for ob in layers.values():
        ob.parent=arm
        next(m for m in ob.modifiers if m.type=='ARMATURE').object=arm
    bpy.data.objects.remove(other,do_unlink=True)
    bpy.context.view_layer.update()
    return arm,bodies,clothes,layers


def driver():
    source,hidden=load(REFERENCE,True)
    for ob in hidden.values(): ob.hide_render=True
    actions=[a for a in bpy.data.actions if '|Trail' in a.name]
    assert actions
    return source,actions


def patient(name,arm,source,action,frame):
    pose(arm,source,action,frame)
    if not action.name.endswith('Neutral'): clinical_reach(arm,4)
    clear_torso(arm,CAST[name][1],'Cold')
    bpy.context.view_layer.update()


def trail(view,folder,mat,stage):
    name,next_id=(view.split('-')+['Amara'])[:2]
    arm,body,coat,layers=rebind(next_id,folder)
    for ob in layers.values():
        ob.data.materials.clear()
        ob.data.materials.append(mat)
    for key in body[0].data.shape_keys.key_blocks: key.value=0
    material(coat[0],RES/'PulseWardrobe/Gear_Atlas.png')
    outfit_visibility(material(body[0],RES/'PulseCast'/(next_id+'_Atlas.png')),'Cold')
    body[1].hide_render=True
    coat[1].hide_render=True
    coat[0].hide_render=False
    if name in ('Wrap','Trail','Reach','CoveredReach'):
        source,clips=driver()
        clip=next(a for a in clips if a.name.endswith('|TrailDistress'))
        patient(next_id,arm,source,clip,31)
        body[0].data.shape_keys.key_blocks['Concern'].value=.64
    if name in ('Wrap','Trail','Back'):
        center=arm.pose.bones['Chest'].head+Vector((0,-.067,.175))
        offset=Vector((-.86,-1.75,.19)) if name!='Back' else Vector((.8,1.65,.26))
        stage(.698*CAST[next_id][1],center+offset,center,ground=-.006)
        layers['Dressing'].hide_render=name=='Trail'
    elif name in ('Reach','CoveredReach'):
        center=arm.pose.bones['ColdHandTarget'].head.copy()
        stage(.47,center+Vector((-.45,-.74,.38)),center,ground=-.006)
        layers['Dressing'].hide_render=name=='Reach'
    elif name in ('Fingers','Protect'):
        center=arm.pose.bones['ColdHandTarget'].head+Vector((0,.003,-.006))
        stage(.354,center+Vector((-.75,-.2,-.02)),center,ground=-.006)
        layers['Dressing'].hide_render=name=='Fingers'
    else:
        raise ValueError(view)
