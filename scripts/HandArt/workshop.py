"""Construct both Blender responders from the same parametric topology."""
from functools import lru_cache

import bpy
import numpy as np

from anatomy import make, NAMES


@lru_cache(maxsize=16)
def posed(key):
    return make(key).subdivide()


def geometry(key,left=False):
    pts,quads,uv,regions=posed(key)
    if left:
        pts=pts*[-1,1,1]
        quads=quads[:,::-1]
        uv=uv[:,::-1]
    return pts,quads,uv,regions


def object_for(key='Rest',left=False,material=None):
    label='Glove L' if left else 'Glove R'
    pts,quads,uv,_=geometry(key,left)
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata((pts*.001).tolist(),[],quads.tolist(),shade_flat=False)
    if mesh.validate(verbose=False):
        raise ValueError('Invalid geometry '+key)
    mesh.update()
    finish=np.zeros_like(uv)
    finish[:,:,0]=np.where(uv[:,:,1]<.15,.84,.55)
    for name,data in [('Surface',uv),('Finish',finish)]:
        layer=mesh.uv_layers.new(name=name)
        layer.uv.foreach_set('vector',np.asarray(data,np.float32).ravel())
    mesh.uv_layers.active_index=0
    mesh.uv_layers[0].active_render=True
    obj=bpy.data.objects.new(label,mesh)
    bpy.context.scene.collection.objects.link(obj)
    if material:
        mesh.materials.append(material)
    return obj


def shaped(left=False,material=None):
    ob=object_for(left=left,material=material)
    ob.shape_key_add(name='Basis',from_mix=False)
    for key in NAMES[1:]:
        shape=ob.shape_key_add(name=key,from_mix=False)
        shape.data.foreach_set('co',np.asarray(geometry(key,left)[0]*.001,np.float32).ravel())
    for key in ob.data.shape_keys.key_blocks: key.value=0.
    return ob
