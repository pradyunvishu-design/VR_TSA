"""Offline fit checks and poses measured from reimports of the actual project resources."""
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from scipy.spatial.transform import Rotation
from kit import RES,imported,split,turn,frame,unit

FRAMES=('Rest','Cup','Fist','Point','Pinch','Press','Barrel','Phone','Flat','Handle','Bottle')
TOOLS={'epinephrine':0,'water':0,'call':62,'monitor':62,'pressure':90,'protect':90,
       'tourniquet':90,'preserve':0,'safety':0,'shelter':0}


def surface(p,f):
    return BVHTree.FromPolygons(p,f,all_triangles=True)


def glove(left):
    parts,anchors=split(imported(RES/'ResponderHands'/('Left.fbx' if left else 'Right.fbx')))
    assert len(parts)==1
    return next(iter(parts.values())),anchors


def finger_states(obj):
    shapes=obj.data.shape_keys.key_blocks
    assert list(shapes.keys())==['Basis',*FRAMES[1:]]
    states={}
    basis=np.asarray(obj.matrix_world)
    for name,key in zip(FRAMES,shapes):
        p=np.empty(len(key.data)*3,np.float32)
        key.data.foreach_get('co',p)
        states[name]=(p.reshape((-1,3))@basis[:3,:3].T+basis[:3,3])*1000
    return states


def attachment(left,press=0.):
    direction=1. if left else -1.
    matrix=frame([-direction*1.7,0.,0.],np.diag([direction,1,1]))
    return {'Body':matrix,'Key':matrix@frame((0,0,-1.42*press))}


def prop(id):
    models,refs=split(imported(RES/'FieldKit'/(id+'.fbx')))
    for key in ('Connected','Lock','Riser'):
        if key in models: models.pop(key).hide_render=True
    return models,refs['Grip']


def injector(socket,grip):
    # Unity local +Z points from the cap toward the guard. Lay the trainer along X.
    orient=turn('z',-90)@turn('y',43)
    return frame(socket-orient@grip,orient)


def prop_seat(refs,key):
    g=refs['Grip_'+key]
    sight=(refs['Sight_'+key]-g)/40
    dorsal=(refs['Dorsal_'+key]-g)/40
    return np.array([np.cross(sight,dorsal),sight,dorsal]),g


def pull_pose(vertices,mark,left,target,yaw=80):
    """Offline gesture only. Never change a tracked hand or force its pose at runtime."""
    tips=np.argsort(np.linalg.norm(vertices-mark,axis=1))[:2]
    normal=unit(vertices[tips[1]]-vertices[tips[0]])
    orient=Rotation.align_vectors([[0.,0.,1.]],[normal])[0].as_matrix()
    orient=turn('z',yaw if left else -yaw)@orient
    return frame(target-orient@mark,orient),tips
