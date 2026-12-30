"""Static support and grip studies. No impact, force, motion path, or timing."""
import bpy
from mathutils import Vector,Matrix
import numpy as np
from studio import Hand,basis,frame,settle,shell,unit,view,turn
from cast import diner,landmark,skin,CAST


def supported(name='Marcus'):
    rig,body=diner(name,'ThroatGrasp',26)
    hips=rig.pose.bones['Hips']
    legs=[(rig.pose.bones['Thigh_'+s],rig.pose.bones['Thigh_'+s].matrix.copy()) for s in 'LR']
    pivot=hips.head.copy()
    u=rig.pose.bones['Neck'].head-pivot
    angle=np.radians(78)-np.arctan2(-u.y,u.z)
    hips.matrix=Matrix.Translation(pivot) @ Matrix.Rotation(angle,4,'X') @ Matrix.Translation(-pivot) @ hips.matrix
    bpy.context.view_layer.update()
    for bone,world in legs:bone.matrix=world
    bpy.context.view_layer.update()
    up=unit(landmark(rig,'Neck')-landmark(rig,'Hips'))
    side=np.array([1.,0.,0.])
    front=unit(np.cross(side,up))
    def aim(parent,child,direction):
        p=rig.pose.bones[parent]
        v=rig.pose.bones[child].head-p.head
        q=v.rotation_difference(Vector(direction).normalized())
        p.matrix=Matrix.Translation(p.head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p.head) @ p.matrix
        bpy.context.view_layer.update()
    aim('UpperArm_R','Forearm_R',-up+side*.20+front*.17)
    aim('Forearm_R','Hand_R',-up*.57+side*.15+front*.78)
    aim('Hand_R','GripTarget_R',-up*.47+front*.88)
    return rig,body,up,side,front,CAST[name][1]*1000


def lift(glove,degrees):
    # Smooth extension through the wrist of the reimported gloved hand.
    # The forearm and cuff keep their calibration throughout.
    pivot=np.array([0.,-48.,0.])
    weight=np.clip((glove.pts[:,1]+67.)/36.,0,1)
    weight=weight*weight*(3-2*weight)
    pose=(glove.pts-pivot)@turn('x',degrees).T+pivot
    glove.pts=glove.pts+(pose-glove.pts)*weight[:,None]
    t=np.linalg.inv(np.array(glove.ob.matrix_world))
    local=glove.pts*.001@t[:3,:3].T+t[:3,3]
    shape=glove.ob.data.shape_keys.key_blocks['Press']
    shape.data.foreach_set('co',local.astype(np.float32).flatten())
    glove.ob.data.update()
    bpy.context.view_layer.update()


def backblows(index):
    rig,body,up,side,front,height=supported()
    chest=landmark(rig,'Chest')
    torso=skin(body)
    brace=Hand(False,'Press')
    rot=basis(-side+up*.40-front*.22,front)
    settle(brace,rot,chest+front*height*.083+up*45.+side*10.,brace.marks['Palm_Press'],front,[torso])
    assert not torso.overlap(shell(brace.arm))
    closest=brace.pts[np.argmin([torso.find_nearest(v)[-1] for v in brace.pts])]
    # Regression tolerances check this rig and posing only.
    assert abs(np.dot(closest-chest,side))<15 and 28<np.dot(closest-chest,up)<75
    assert -46<((closest-brace.motion[:3,3])@rot)[1]<0
    if index==1:
        goal=chest+up*(.052*height)
        tip=Hand(True,'Press')
        lift(tip,38)
        back=-front
        angle=basis(-side+up*.30+front*.32,back)
        settle(tip,angle,goal+back*height*.085+side*13,[0,-45,-17.],back,[torso])
        at=np.argmin([torso.find_nearest(v)[-1] for v in tip.pts])
        impact=(tip.pts[at]-tip.motion[:3,3])@angle
        assert -68<impact[1]<-24 and abs(impact[0])<24
        assert abs(np.dot(tip.pts[at]-goal,side))<34 and abs(np.dot(tip.pts[at]-goal,up))<22
        assert not torso.overlap(shell(tip.arm)) and not tip.tree.overlap(brace.tree)
        view(858,goal+back*57.,(.38,.74,1.48),[0.,0.,1.])
    else:
        view(1110,chest+up*47.,(.91,-.66,-.32))


def thrusts(index):
    fist=Hand(False,'Fist')
    centre=(fist.pts.min(0)+fist.pts.max(0))*.5
    centre[1]+=35
    rotation=basis([1.,0,0],[0.,0.,1.])
    fist.move(frame(-rotation@centre,rotation))
    if index:
        other=Hand(True,'Cup')
        rot=basis([-1.,.1,-.17],[0,-1.,.5])
        settle(other,rot,np.array([58.,-48.,6.]),other.marks['Palm_Cup'],[0.,-1.,.5],[fist.tree,shell(fist.arm)])
        assert not fist.tree.overlap(shell(other.arm)) and not shell(other.arm).overlap(shell(fist.arm))
    view(338,(0,0,0),(.84,-1.,.68))
