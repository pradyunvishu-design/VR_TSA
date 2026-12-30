"""Winter clothing and gauze on the same exported left hand in both views."""
import bpy
import numpy as np

from studio import Hand,RES,print_material,gear,place,view,frame,turn,unit,basis,settle,shell,triangles,surface,world_points
from cast import landmark
from preview_trail import rebind,driver,patient
from review import material,outfit_visibility


def hiker(wrap,steps,name='Amara'):
    arm,body,coats,layers=rebind(name,RES/'FieldCareArt')
    mat=print_material()
    for k,ob in layers.items():
        ob.data.materials.clear()
        ob.data.materials.append(mat)
        ob.hide_render=not dict(ShoulderDrape=wrap,Separators=steps>0,Dressing=steps>1)[k]
    for key in body[0].data.shape_keys.key_blocks:key.value=0
    material(coats[0],RES/'PulseWardrobe/Gear_Atlas.png')
    outfit_visibility(material(body[0],RES/'PulseCast'/(name+'_Atlas.png')),'Cold')
    body[1].hide_render=True
    coats[1].hide_render=True
    coats[0].hide_render=False
    source,actions=driver()
    patient(name,arm,source,next(a for a in actions if a.name.endswith('|TrailDistress')),31)
    body[0].data.shape_keys.key_blocks['Concern'].value=.55
    return arm,body[0],coats[0],layers


def protect(index):
    arm,person,coat,parts=hiker(True,index+1)
    assert arm.data.bones['ColdHandTarget'].parent.name=='Hand_L'
    cover=parts['Dressing']
    markers=world_points(cover,bpy.context.evaluated_depsgraph_get())*1000
    focus=(markers.max(0)+markers.min(0))*.5
    view(331,focus,(-.49,-.74,.33))


def shelter(index):
    if index==0:
        mesh,refs=gear('shelter')
        bundle=mesh['Body']
        mat=print_material()
        place(bundle,np.eye(4),mat)
        box=surface(world_points(bundle)*1000,triangles(bundle))
        # The bottom layer rests on the two open hands, ready to unfold.
        hands=[]
        for s in (-1,1):
            helper=Hand(s==-1,'Press')
            rotation=turn('z',s*69)@turn('y',180)
            v=helper.pts@rotation.T
            at=np.array([s*113,-9,.87-v[:,2].max()])
            helper.move(frame(at,rotation))
            assert not helper.tree.overlap(box)
            hands.append(helper)
        assert not hands[0].tree.overlap(hands[1].tree)
        view(369,(0,0,42),(.09,-1,1.38))
    else:
        rig,body,coat,layers=hiker(True,0)
        center=landmark(rig,'Chest')+[0.,-53.,171.]
        solids=[shell(ob) for ob in (body,coat,layers['ShoulderDrape'])]
        for s in (-1,1):
            helper=Hand(s==-1,'Cup',.30)
            direction=np.array([s*.52,-.76,.4])
            aim=landmark(rig,'UpperArm_L' if s<0 else 'UpperArm_R')
            target=np.array(solids[-1].ray_cast(aim+direction*345,-direction)[0])
            reach=basis([-s*.78,.65,.25],[s*.32,-.16,.88])
            settle(helper,reach,target,helper.marks['Pinch_Cup'],direction,solids)
        view(1080,center,(-.16,-1.,.11))
