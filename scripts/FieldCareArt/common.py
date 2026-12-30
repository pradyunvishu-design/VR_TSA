"""Field care art sources. Only assets under the FieldCareArt paths are emitted."""
from pathlib import Path
import sys
import uuid

import bpy
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
ASSETS=ROOT/'New Unity Project/Assets/Practice'
RES=ASSETS/'Resources'
OUT=RES/'FieldCareArt'
CODE=ASSETS/'Scripts/FieldCareArt'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/FieldCareArt'
TEMP=ROOT/'tmp/field-care-art'
sys.path[:0]=[str(ROOT/'scripts/CastPipeline'),str(ROOT/'scripts/InstrumentArt')]
from form import Item, unit
from rig import CAST
ADULTS=[name for name,(age,_) in CAST.items() if age>=18]


def metadata(path):
    info=Path(str(path)+'.meta')
    if info.exists(): return
    key=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/pradyunvishu-design/VR_TSA/FieldCareArt/'+path.relative_to(ASSETS).as_posix()).hex
    header='fileFormatVersion: 2\nguid: '+key+'\n'
    if path.is_dir():
        body='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
    elif path.suffix=='.cs': body=''
    elif path.suffix=='.fbx':
        schema='FieldKit/preserve.fbx.meta' if path.stem=='Recovery' else 'PulseWardrobe/Amara_Gear.fbx.meta'
        body=(RES/schema).read_text().split('\n',2)[2]
        assert 'addColliders: 0' in body
    else: raise ValueError(path)
    info.write_text(header+body)


def mesh_part(name,batch,material=None):
    points,triangles=batch
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata((points[:,:3]*.001).tolist(),[],triangles.tolist(),shade_flat=False)
    if mesh.validate(verbose=False): raise ValueError('Invalid '+name)
    mesh.update()
    if points.shape[1]>=10:
        mesh.normals_split_custom_set_from_vertices(points[:,3:6].tolist())
        for label,k in [('Print',6),('Finish',8)]:
            layer=mesh.uv_layers.new(name=label)
            uv=points[triangles.ravel(),k:k+2]
            layer.uv.foreach_set('vector',np.asarray(uv,np.float32).ravel())
        mesh.uv_layers.active_index=0
        mesh.uv_layers[0].active_render=True
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(obj)
    if material: mesh.materials.append(material)
    return obj


def export(objects,file,rigged):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.context.view_layer.update()
    status=bpy.ops.export_scene.fbx(filepath=str(file),check_existing=False,use_selection=True,
        object_types={'MESH','ARMATURE'} if rigged else {'MESH','EMPTY'},
        use_mesh_modifiers=False,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS' if rigged else 'FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',use_triangles=True,use_metadata=False,add_leaf_bones=False,
        path_mode='STRIP',use_armature_deform_only=False,embed_textures=False)
    assert 'FINISHED' in status
    if file.parent==OUT: metadata(file)
    print(file.name,{ob.name:len(ob.data.loop_triangles) for ob in objects if ob.type=='MESH'},flush=True)


def world_points(ob,graph=None):
    mesh=ob.evaluated_get(graph).data if graph else ob.data
    p=np.empty(len(mesh.vertices)*3,np.float32)
    mesh.vertices.foreach_get('co',p)
    matrix=np.asarray(ob.matrix_world)
    return p.reshape(-1,3)@matrix[:3,:3].T+matrix[:3,3]


def load_case(folder):
    previous=set(bpy.context.scene.objects)
    bpy.ops.wm.fbx_import(filepath=str(folder/'Recovery.fbx'))
    bpy.context.view_layer.update()
    return {ob.name.split('.')[0]:ob for ob in set(bpy.context.scene.objects)-previous}
