"""Export original, measured PULSE equipment FBX files with separate interaction pivots."""
import argparse
from pathlib import Path
import re
import uuid

import bpy
import numpy as np

import devices
import bleeding
import cases
import textiles
from printwork import atlas

ROOT=Path(__file__).resolve().parents[2]
ART=ROOT/'New Unity Project/Assets/Practice'
DEST=ART/'Resources/FieldKit'
CS=ART/'Scripts/FieldKit'
WORK=ROOT/'tmp/instrument'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/FieldKit'


def models():
    yield from (devices.trainer(),devices.phone(),devices.observation(),devices.water(),
                bleeding.strap(),bleeding.strap(True),bleeding.pressure(),bleeding.pressure(True),
                cases.case(),cases.recovery(),textiles.safety(),textiles.dry(),textiles.winter())
    for name in ('backblows','thrusts','rub','loosen'):
        yield textiles.hand(name)


def meta(p):
    """Generate import settings once. Preserve any existing GUIDs and Inspector overrides."""
    p=Path(p)
    side=Path(str(p)+'.meta')
    if side.exists():
        return re.search(r'^guid: (\w+)',side.read_text(),re.MULTILINE)[1]
    key=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/pradyunvishu-design/VR_TSA/FieldKit/'+p.relative_to(ART).as_posix()).hex
    header='fileFormatVersion: 2\nguid: '+key+'\n'
    if p.suffix in ('.fbx','.png'):
        # Use only the Unity importer schema of this checkout, without importing other artwork or GUIDs.
        template=ART/('Resources/Places/Switchback.fbx.meta' if p.suffix=='.fbx' else 'Resources/Places/Switchback Print.png.meta')
        contents=template.read_text().split('\n',2)[2]
        if p.suffix=='.png':
            contents=contents.replace('sRGBTexture: 0','sRGBTexture: 1').replace('textureCompression: 2','textureCompression: 1')
            contents=contents.replace('compressionQuality: 75','compressionQuality: 95')
    elif p.suffix=='.mat':
        contents='NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n'
    elif p.is_dir():
        contents='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
    elif p.suffix in ('.cs','.shader'):
        contents=''
    else:
        raise ValueError(p)
    if p.suffix=='.mat' or p.is_dir():
        contents+='  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
    side.write_text(header+contents)
    return key


def finish():
    meta(DEST)
    meta(CS)
    meta(CS/'FieldInstrument.cs')
    shader=meta(DEST/'EquipmentPrint.shader')
    png=DEST/'FieldPrint.png'
    atlas()[0].save(png)
    image=meta(png)
    mat=DEST/'FieldSurface.mat'
    mat.write_text("""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: FieldSurface
  m_Shader: {fileID: 4800000, guid: """+shader+""", type: 3}
  m_Parent: {fileID: 0}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: {fileID: 2800000, guid: """+image+""", type: 3}
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}
    m_Ints: []
    m_Floats: []
    m_Colors: []
  m_BuildTextureStacks: []
  m_AllowLocking: 1
""")
    meta(mat)


def mesh_object(name, data, tris):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata((data[:,:3]*.001).tolist(),[],tris.tolist(),shade_flat=False)
    if mesh.validate(verbose=False):
        raise ValueError('Invalid mesh '+name)
    mesh.update()
    mesh.normals_split_custom_set_from_vertices(data[:,3:6].tolist())
    for layer,k in [('Print',6),('Finish',8)]:
        uvs=mesh.uv_layers.new(name=layer)
        coords=data[tris.reshape(-1),k:k+2]
        uvs.uv.foreach_set('vector',np.asarray(coords,np.float32).ravel())
    mesh.uv_layers.active_index=0
    mesh.uv_layers[0].active_render=True
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def export(item,folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    triangles=0
    for name,data,tris in item.batches():
        mesh_object(name,data,tris)
        triangles+=len(tris)
    for name,xyz in item.pivots.items():
        marker=bpy.data.objects.new(name,None)
        marker.location=xyz*.001
        marker.empty_display_size=.005
        bpy.context.scene.collection.objects.link(marker)
    bpy.context.view_layer.update()
    path=folder/(item.name+'.fbx')
    status=bpy.ops.export_scene.fbx(filepath=str(path),check_existing=False,object_types={'MESH','EMPTY'},
                use_mesh_modifiers=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',
                axis_forward='-Z',axis_up='Y',use_triangles=True,use_metadata=False,add_leaf_bones=False)
    if 'FINISHED' not in status:
        raise RuntimeError(item.name)
    if folder==DEST:
        meta(path)
    print(f'{item.name:<22} {triangles:>5,d} triangles   {len(item.groups)} mesh groups   {len(item.pivots)} markers')


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('ids', nargs='*', help='Only regenerate selected FBXs')
    cli.add_argument('--preview', action='store_true', help='Build in ignored tmp only')
    flags=cli.parse_args()
    folder=WORK if flags.preview else DEST
    folder.mkdir(parents=True,exist_ok=True)
    if flags.preview:
        atlas()[0].save(folder/'FieldPrint.png')
    else:
        finish()
    missing=set(flags.ids)
    for item in models():
        if not flags.ids or item.name in flags.ids:
            export(item, folder)
            missing.discard(item.name)
    if missing: raise KeyError(missing)
