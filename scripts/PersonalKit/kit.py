"""Author original personal practice gear in millimetres. Recover Unity metres from reference nodes."""
from pathlib import Path
import sys
import uuid

import bpy
import numpy as np
from scipy.spatial.transform import Rotation

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'scripts/FieldCareArt'))
from common import ASSETS,ADULTS,RES,CAST,Item,unit,mesh_part,world_points,export
from form import perimeter,cross_section

TARGET=RES/'PersonalKit'
CODE=ASSETS/'Scripts/PersonalKit'
TEMP=ROOT/'tmp/personal-kit'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/PersonalKit'
OUTFITS=('Everyday','Cafe','Work','Cold')


def meta(file):
    destination=Path(str(file)+'.meta')
    if destination.exists():return
    uid=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/pradyunvishu-design/VR_TSA/'+file.relative_to(ASSETS).as_posix()).hex
    header='fileFormatVersion: 2\nguid: '+uid+'\n'
    if file.suffix=='.fbx':
        data=(RES/'FieldKit/epinephrine.fbx.meta').read_text().split('\n',2)[2]
        assert 'addColliders: 0' in data and 'importAnimation: 0' in data
    elif file.suffix=='.cs': data=''
    elif file.is_dir():
        data='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
    else:raise ValueError(file)
    destination.write_text(header+data)


def write(model,folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    meshes=[mesh_part(key,(p,f)) for key,p,f in model.batches()]
    for name,ref in model.pivots.items():
        ob=bpy.data.objects.new(name,None)
        ob.location=ref*.001
        ob.empty_display_size=.003
        bpy.context.scene.collection.objects.link(ob)
        meshes.append(ob)
    path=folder/(model.name+'.fbx')
    export(meshes,path,False)
    if folder==TARGET: meta(path)


def imported(path):
    original=set(bpy.data.objects)
    status=bpy.ops.wm.fbx_import(filepath=str(path))
    if 'FINISHED' not in status: raise RuntimeError(path.name)
    bpy.context.view_layer.update()
    return {ob.name.split('.')[0]:ob for ob in set(bpy.data.objects)-original}


def turn(axis,angle):
    return Rotation.from_euler(axis,angle,degrees=True).as_matrix()


def split(data):
    meshes={k:v for k,v in data.items() if v.type=='MESH'}
    anchors={k:np.array(ob.matrix_world.translation)*1000 for k,ob in data.items() if ob.type=='EMPTY'}
    return meshes,anchors


def mesh_data(meshes):
    return {k:world_points(v)*1000 for k,v in meshes.items()}, {k:triangles(v) for k,v in meshes.items()}


def triangles(o):
    return np.array([t.vertices[:] for t in o.data.loop_triangles])


def frame(position,rotation=np.eye(3)):
    value=np.eye(4)
    value[:3,:3]=rotation
    value[:3,3]=position
    return value


def transform(points,matrix):
    return points@matrix[:3,:3].T+matrix[:3,3]
