"""Export the authored glove shapes, measurement frames and a packed editable studio file."""
import argparse
from pathlib import Path
import re
import uuid

import bpy
import numpy as np
from scipy.spatial import cKDTree

from anatomy import NAMES
from fitting import FIT
from surface import ASSETS,ART,SCRIPTS,TEMP,preview_material,surface
from workshop import geometry,shaped


def meta(path):
    """Only initialize new Unity assets. A rerun never replaces Inspector choices or existing GUIDs."""
    side=Path(str(path)+'.meta')
    if side.exists():
        return re.search(r'^guid: (\w+)',side.read_text(),re.MULTILINE)[1]
    name=path.relative_to(ASSETS).as_posix()
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/pradyunvishu-design/VR_TSA/ResponderHands/'+name).hex
    data='fileFormatVersion: 2\nguid: '+guid+'\n'
    templates={'.fbx':'epinephrine.fbx.meta','.png':'FieldPrint.png.meta','.mat':'FieldSurface.mat.meta'}
    if path.suffix in templates:
        importer=(ASSETS/'Resources/FieldKit'/templates[path.suffix]).read_text().split('\n',2)[2]
        data+=importer.replace('importBlendShapes: 0','importBlendShapes: 1').replace(
            'importBlendShapeDeformPercent: 1','importBlendShapeDeformPercent: 0')
    elif path.is_dir():
        data+='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
    elif path.suffix!='.cs':
        raise ValueError(path)
    side.write_text(data)
    return guid


def markers(left):
    # The same surface samples follow each blend shape, including intermediate weights.
    pinch,q,_,rg=geometry('Pinch',left)
    index=np.unique(q[rg=='Index'])
    thumb=np.unique(q[rg=='Thumb'])
    gap,id1=cKDTree(pinch[index]).query(pinch[thumb])
    contact=(index[id1[gap.argmin()]],thumb[gap.argmin()])
    assert 0<gap.min()<2.0
    press=geometry('Press',left)[0]
    heel=np.argmin(np.linalg.norm(press-[(-1 if left else 1)*-16,-24,-22],axis=1))
    point=geometry('Point',left)[0]
    tip=index[np.argmax(point[index,1])]
    refs={'Origin':(0,0,0),'Right':(1000,0,0),'Forward':(0,1000,0),'Up':(0,0,1000)}
    for key in NAMES:
        coords=geometry(key,left)[0]
        refs['Palm_'+key]=coords[heel]
        refs['Pinch_'+key]=(coords[contact[0]]+coords[contact[1]])*.5
    refs['Pointer']=point[tip]
    # Each orthogonal grip frame is expressed in hand space. The held object keeps its own tilt.
    for key,fit in FIT.items():
        rotation,grip=fit.local(left)
        refs['Grip_'+key]=grip
        refs['Sight_'+key]=grip+rotation[1]*40
        refs['Dorsal_'+key]=grip+rotation[2]*40
    return refs


def export(left,folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    form=shaped(left)
    for name,xyz in markers(left).items():
        marker=bpy.data.objects.new(name,None)
        marker.location=np.array(xyz)*.001
        marker.empty_display_size=.0025
        bpy.context.scene.collection.objects.link(marker)
    bpy.context.view_layer.update()
    path=folder/('Left.fbx' if left else 'Right.fbx')
    result=bpy.ops.export_scene.fbx(filepath=str(path),check_existing=False,object_types={'MESH','EMPTY'},
        use_mesh_modifiers=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',use_triangles=True,use_metadata=False,add_leaf_bones=False)
    if 'FINISHED' not in result: raise RuntimeError(path.name)
    if folder==ART: meta(path)
    print(f'{path.name}  {len(form.data.shape_keys.key_blocks)} forms  {len(form.data.loop_triangles):,} triangles')


def editable(folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat=preview_material(folder/'GloveWeave.png')
    for left in (True,False):
        ob=shaped(left,mat)
        ob.location.x=-.093 if left else .093
        ob.select_set(True)
        bpy.context.view_layer.objects.active=ob
        ob.active_shape_key_index=1
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.context.scene.unit_settings.length_unit='MILLIMETERS'
    bpy.context.scene.render.filepath='//Grip.jpg'
    bpy.ops.file.pack_all()
    for im in bpy.data.images:
        if im.packed_file:
            im.filepath='//GloveWeave.png'
            for packed in im.packed_files: packed.filepath=im.filepath
    for screen in bpy.data.screens:
        for area in screen.areas:
            for space in area.spaces:
                if space.type=='FILE_BROWSER' and space.params:
                    space.params.directory=b'//'
                if space.type=='VIEW_3D':
                    space.region_3d.view_distance=.37
                    space.region_3d.view_rotation=(1,0,0,0)
                    space.region_3d.view_perspective='ORTHO'
                    space.shading.color_type='TEXTURE'
                    space.overlay.show_overlays=False
                    space.clip_start=.001
                if space.type=='PROPERTIES':
                    space.context='DATA'
    packed=TEMP/'ResponderHands.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(packed),compress=True,relative_remap=False)
    if folder==ART:
        packed.replace(Path(__file__).with_name(packed.name))


def build(folder):
    TEMP.mkdir(parents=True,exist_ok=True)
    folder.mkdir(parents=True,exist_ok=True)
    surface().save(folder/'GloveWeave.png')
    if folder==ART:
        meta(ART)
        meta(SCRIPTS)
        meta(SCRIPTS/'ResponderHand.cs')
        tex=meta(ART/'GloveWeave.png')
        mat=ART/'ResponderGlove.mat'
        if not mat.exists():
            schema=(ASSETS/'Resources/FieldKit/FieldSurface.mat').read_text()
            schema=schema.replace('m_Name: FieldSurface','m_Name: ResponderGlove')
            schema=re.sub(r'fileID: 2800000, guid: \w+','fileID: 2800000, guid: '+tex,schema)
            mat.write_text(schema)
        meta(mat)
    export(False,folder)
    export(True,folder)
    editable(folder)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--preview',action='store_true',help='Write only to tmp/hand-art')
    build(TEMP if cli.parse_args().preview else ART)
