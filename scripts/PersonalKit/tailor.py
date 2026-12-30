"""Derive the waist fit for each supplied adult and all four of the existing outfits."""
import bpy
import numpy as np
from scipy.spatial import ConvexHull
from scipy.ndimage import gaussian_filter1d
from kit import ADULTS,CAST,RES,OUTFITS,unit,frame,world_points
from kit import turn
from rig import BONES
from review import load,wear,everyday_pose
from tailoring import skin_matrix


def person(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm,base=load(RES/'PulseCast'/(name+'.fbx'))
    gear=wear(arm,RES/'PulseWardrobe',name)
    return arm,[base['Body_LOD0'],base['Body_LOD1']],gear


def waist(joints):
    hip=np.asarray(joints['Hips'].head)*1000
    right=unit(np.array(joints['Thigh_R'].head)-np.array(joints['Thigh_L'].head))
    spine=np.array(joints['Spine'].head)*1000-hip
    forward=unit(np.cross(right,spine))
    up=unit(np.cross(forward,right))
    return frame(hip,np.stack((right,-forward,up),axis=1))


def offset(hip,ref,side):
    x=unit(side-ref)
    return hip@frame(ref,np.array([[x[0],-x[1],0],[x[1],x[0],0],[0,0,1]]))


def useful(ob):
    regions=[BONES.index(s) for s in ('Spine','Chest','Hips','Thigh_L','Thigh_R')]
    return skin_matrix(ob)[:,regions].sum(1)>.80


def belt(points,anchor,basis,arms,margin):
    # An outfit-specific woven web runs through both loops and wraps the whole waist.
    # Build the contour around all garment points in the waistband and the two tabs.
    section=points[np.abs(points[:,2]-anchor[2])<21,:2]
    tabs=(np.array([[-70,7,0],[70,7,0]])@basis.T+anchor)[:,:2]
    planes=ConvexHull(np.vstack((section,tabs))).equations
    a=np.linspace(0,2*np.pi,49)
    rays=np.column_stack((np.sin(a),-np.cos(a)))
    den=rays@planes[:,:2].T
    distance=np.min((4.2-planes[:,2])/np.maximum(.001,den),axis=1)
    assert np.all((distance>68)&(distance<334))
    # The supplied layers can already touch a sleeve at the waist. Tuck just
    # those portions of the web under the outer garment and emerge at the back.
    arms=arms[np.abs(arms[:,2]-anchor[2])<31,:2]
    if len(arms):
        depth=rays@arms.T
        width=np.abs((rays[:,::-1]*(1,-1))@arms.T)
        stop=np.min(np.where((depth>0.)&(width<margin),depth,1.e4),axis=1)
        tuck=np.clip(distance-stop+margin*.55,0.,62.)
        tuck=np.maximum(tuck,gaussian_filter1d(tuck,.5,mode='wrap')*1.05)
        distance-=tuck
    outline=(rays*distance[:,None]-anchor[:2])@basis[:2,:2]
    return outline


# Lateral and vertical offsets in per mille of standing height. Measured against
# the animated hand paths for the current cast. Depth is solved from both LODs.
MOUNTS={
    'Amara': ((10,-9,7),(15,-14,7),(15,12,7),(16,14,7)),
    'Olivia':((10,-14,0),(12,6,5),(15,31,20),(19,13,4)),
    'Sofia': ((10,-14,0),(14,-14,0),(12,8,0),(15,11,0)),
    'Evelyn':((10,-14,0),(10,-14,0),(13,4,0),(16,15,0)),
    'Ethan': ((10,16,7),(10,6,7),(20,15,7),(20,11,0)),
    'Marcus':((10,31,7),(15,21,7),(18,9,7),(25,9,9)),
    'Daniel':((10,31,7),(15,16,7),(17,8,7),(22,15,9))
}


def fit(name):
    arm,bodies,gear=person(name)
    h=CAST[name][1]
    base=waist(arm.pose.bones)
    surfaces={style:[] for style in OUTFITS}
    arms={style:[] for style in OUTFITS}
    for move in (False,True):
        if move: everyday_pose(arm,False)
        graph=bpy.context.evaluated_depsgraph_get()
        for style in OUTFITS:
            outer=[] if style=='Everyday' else [gear[style+'_LOD'+str(i)] for i in (0,1)]
            for ob in bodies+outer:
                points=(world_points(ob,graph)*1000-base[:3,3])@base[:3,:3]
                keep=useful(ob)
                surfaces[style].append(points[keep])
                arms[style].append(points[~keep])
    result={}
    for style in OUTFITS:
        x,z,yaw=MOUNTS[name][OUTFITS.index(style)]
        points=np.vstack(surfaces[style])
        anchor=np.array([-x*h,-85*h,z*h])
        basis=turn('z',-yaw)
        for _ in range(4):
            local=(points-anchor)@basis
            region=(np.abs(local[:,0])<101)&(np.abs(local[:,2])<44)
            front=local[region,1].min()
            allowance=17. if style=='Cold' and name=='Ethan' else 7.
            anchor[1]+=(front-allowance)/basis[1,1]
        anchor=np.round(anchor,2)
        still=np.vstack(surfaces[style][:len(surfaces[style])//2])
        margin=20. if (name,style) in {('Amara','Cold'),('Olivia','Cold'),('Evelyn','Cafe')} else 12.
        strap=belt(still,anchor,basis,np.vstack(arms[style]),margin)
        # These sleeves brush the towel at onset and relief. Pass part of the
        # web under the apron on that side, leaving the pouch itself in front.
        if style=='Cafe' and name in ('Evelyn','Amara','Sofia'):
            taper=[0.,0.,0.,.3,1.,1.,1.,1.,.76,.48,.2,0.] if name=='Evelyn' else [
                0.,0.,0.,0.,0.,.4,1.,1.,1.,.95,.5,0.]
            strap[:36:-1,1]+=25.*np.array(taper)
        result[name+'_'+style]=anchor,strap,anchor+100*basis[:,0]
    return result


def measurements():
    points={}
    for name in ADULTS: points.update(fit(name))
    return points
