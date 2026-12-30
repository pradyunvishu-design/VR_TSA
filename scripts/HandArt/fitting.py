"""Local attachment calibrations. Work in millimetres here, then bake metre references in each FBX."""
from functools import lru_cache
from typing import NamedTuple

import bpy
import numpy as np
from scipy.spatial.transform import Rotation

from surface import ASSETS
from workshop import geometry


def rotate(axis,degrees):
    return Rotation.from_euler(axis,degrees,degrees=True).as_matrix()


class Fit(NamedTuple):
    form: str
    tilt: float
    orientation: np.ndarray
    grip: tuple

    def local(self,left):
        mirror=np.diag((-1 if left else 1,1,1))
        return rotate('x',self.tilt) @ mirror @ self.orientation @ mirror,mirror @ self.grip


FORWARD=rotate('z',90) @ rotate('x',24)
READING=rotate('z',-90) @ rotate('x',180)
UPRIGHT=rotate('z',90)
FIT={
    'epinephrine': Fit('Barrel',0,FORWARD,(-4.05,15.5,-27)),
    'water': Fit('Bottle',0,FORWARD,(0,8,-44)),
    'call': Fit('Phone',62,READING,(0,16.7,-27.8)),
    'monitor': Fit('Flat',62,READING,(0,15,-27)),
    'pressure': Fit('Flat',90,UPRIGHT,(21,11,-41)),
    'protect': Fit('Flat',90,UPRIGHT,(6,9,-37)),
    'tourniquet': Fit('Flat',90,np.eye(3),(0,40,-36.4)),
    'preserve': Fit('Handle',0,rotate('x',12),(0,21.72,-19.83)),
    'safety': Fit('Press',0,rotate('x',180),(0,18,-36.1)),
    'shelter': Fit('Press',0,rotate('x',180),(0,51,-67.5)),
}


def load_fbx(path):
    previous=set(bpy.data.objects)
    result=bpy.ops.wm.fbx_import(filepath=str(path))
    if 'FINISHED' not in result:
        raise RuntimeError(path.name)
    bpy.context.view_layer.update()
    return {o.name.split('.')[0]:o for o in bpy.data.objects if o not in previous}


@lru_cache(maxsize=16)
def prop(key):
    data=load_fbx(ASSETS/'Resources/FieldKit'/(key+'.fbx'))
    local=data['Grip'].matrix_world.translation
    vertices=[]
    faces=[]
    n=0
    for name,obj in data.items():
        if obj.type!='MESH' or name in ('Connected','Lock','Riser'): continue
        mesh=obj.data
        v=np.asarray([obj.matrix_world @ p.co - local for p in mesh.vertices])*1000
        f=np.asarray([list(t.vertices) for t in mesh.loop_triangles])
        vertices.append(v)
        faces.append(f+n)
        n+=len(v)
    for obj in data.values(): bpy.data.objects.remove(obj,do_unlink=True)
    return np.vstack(vertices),np.vstack(faces)
