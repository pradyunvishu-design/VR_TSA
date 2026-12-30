"""Reimport the actual FBXs and verify geometry, interpolated poses, grip frames and pack hygiene."""
import argparse
from pathlib import Path
import re
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

from anatomy import NAMES
from build import markers
from fitting import FIT,load_fbx,prop,rotate
from surface import ROOT,ART,SCRIPTS,REVIEW,ASSETS
from workshop import geometry


def positions(ob,verts):
    p=np.empty(len(verts)*3,np.float32)
    verts.foreach_get('co',p)
    m=np.asarray(ob.matrix_world)
    return 1000*(p.reshape((-1,3)) @ m[:3,:3].T+m[:3,3])


def topology(mesh):
    triangles=np.asarray([list(f.vertices) for f in mesh.polygons])
    assert triangles.shape==(19472,3)
    edges=np.vstack((triangles[:,(0,1)],triangles[:,(1,2)],triangles[:,(2,0)]))
    n=len(mesh.vertices)
    assert len(np.unique(edges[:,0]*n+edges[:,1]))==len(edges)
    assert np.array_equal(np.sort(edges[:,0]*n+edges[:,1]),np.sort(edges[:,1]*n+edges[:,0]))
    assert n-len(edges)//2+len(triangles)==2
    assert [m.name for m in mesh.uv_layers]==['Surface','Finish']
    for layer in mesh.uv_layers:
        uv=np.empty(2*len(mesh.loops),np.float32)
        layer.uv.foreach_get('vector',uv)
        assert np.all(np.isfinite(uv)) and uv.min()>=0 and uv.max()<=1
    return triangles


def import_hand(left):
    side='Left' if left else 'Right'
    data=load_fbx(ART/(side+'.fbx'))
    forms=[ob for ob in data.values() if ob.type=='MESH']
    assert len(forms)==1
    hand=forms[0]
    mesh=hand.data
    f=topology(mesh)
    keys=mesh.shape_keys.key_blocks
    assert keys.keys()==['Basis',*NAMES[1:]]
    exported={}
    for key,shape in zip(NAMES,keys):
        assert shape.value==0, (side,key,'non-neutral default')
        p=positions(hand,shape.data)
        expected=geometry(key,left)[0]
        assert p.shape==expected.shape and np.abs(p-expected).max()<.0001
        assert np.abs(p).max()<150
        exported[key]=p
    refs={}
    for key,reference in markers(left).items():
        refs[key]=np.array(data[key].matrix_world.translation)*1000
        assert np.abs(refs[key]-reference).max()<.001, (side,key)
    assert len(data)==len(refs)+1
    print(f'{side}  {len(mesh.vertices):,} control points  {len(f):,} triangles  {len(exported)} neutral and posed forms  {len(refs)} markers',flush=True)
    return exported,f,refs


def safe_pose(points,f,label):
    tri=points[f]
    area=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    assert np.linalg.norm(area,axis=1).min()>1e-6, (label,'zero area')
    assert np.sum(area*tri[:,0])>0, (label,'reversed volume')
    tree=BVHTree.FromPolygons(points,f,all_triangles=True)
    # Ignore the inevitable touching of triangles sharing a vertex.
    for a,b in tree.overlap(tree):
        if a<b and not set(f[a]) & set(f[b]): raise ValueError((label,'folded faces',a,b))


def tool_test(exported,f,refs,left):
    for key,fit in FIT.items():
        g=refs['Grip_'+key]
        z=(refs['Sight_'+key]-g)/40
        y=(refs['Dorsal_'+key]-g)/40
        # Blender has Y distal and Z up. This is the swizzled inverse of Unity LookRotation.
        a=np.array([np.cross(z,y),z,y])
        expected=fit.local(left)
        assert np.abs(a-expected[0]).max()<1e-5 and np.abs(g-expected[1]).max()<.001
        v,tri=prop(key)
        b=BVHTree.FromPolygons(v@rotate('x',fit.tilt).T,tri,all_triangles=True)
        # FieldInstrument.SetHeld(true) only rotates the item about its actual Grip reference.
        start=.93 if key=='epinephrine' else 1.
        for t in np.linspace(start,1,15 if start<1 else 1):
            p=(exported[fit.form]*t+exported['Cup']*(1-t)-g)@a.T
            if key=='epinephrine':
                # The cap can only slide farther back and the guard farther forward.
                # Axial coordinates are linear between the two allowed blend endpoints.
                assert p[:,1].min()>-59.9+1.8 and p[:,1].max()<44.8-1.8
            hand=BVHTree.FromPolygons(p,f,all_triangles=True)
            assert not hand.overlap(b), (key,'contact intersects',left,t)
        if key=='epinephrine':
            print(f'  Held injector envelope {p[:,1].min():.3f} to {p[:,1].max():.3f} mm',flush=True)
    print(f'  {len(FIT)} held tool assemblies  no triangle intersections',flush=True)


def hygiene():
    sys.path.insert(0,str(ROOT/'scripts/PracticeQA'))
    from check_asset_paths import ASSETS as SUFFIXES,inspect
    files=list(ART.iterdir())+list(SCRIPTS.iterdir())+list(REVIEW.iterdir())
    files += [ART.with_suffix('.meta'), SCRIPTS.with_suffix('.meta'), Path(__file__).with_name('ResponderHands.blend')]
    ids=set()
    seen=0
    for path in files:
        if path.suffix in SUFFIXES:
            assert inspect(path.read_bytes(),path.suffix),path.name
            seen+=1
        if path.suffix=='.meta':
            guid=re.search(r'^guid: ([0-9a-f]{32})$',path.read_text(),re.M)[1]
            assert guid not in ids and path.with_suffix('').exists()
            ids.add(guid)
        elif path.parent in (ART,SCRIPTS):
            assert Path(str(path)+'.meta').exists()
        if path.suffix=='.fbx':
            importer=Path(str(path)+'.meta').read_text()
            for option in ('importBlendShapes: 1','importAnimation: 0','addColliders: 0',
                           'importBlendShapeDeformPercent: 0','preserveHierarchy: 1','blendShapeNormalImportMode: 1'):
                assert option in importer
    mat=(ART/'ResponderGlove.mat').read_text()
    for ref in (ART/'GloveWeave.png.meta', ASSETS/'Resources/FieldKit/EquipmentPrint.shader.meta'):
        guid=re.search(r'^guid: (\w+)',ref.read_text(),re.M)[1]
        assert guid in mat
    print(f'PASS  {len(ids)} unique asset IDs  {seen} files checked for local profile paths',flush=True)


def check(steps):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    injector=load_fbx(ASSETS/'Resources/FieldKit/epinephrine.fbx')
    base=np.array(injector['Grip'].matrix_world.translation)*1000
    for name,near,far in [('Body',-60.52,62.6),('Cap',-81.45,-59.9),('Guard',44.8,83)]:
        ob=injector[name]
        axial=positions(ob,ob.data.vertices)[:,1]-base[1]
        assert abs(axial.min()-near)<.01 and abs(axial.max()-far)<.01
    count=0
    for left in (False,True):
        forms,f,refs=import_hand(left)
        tool_test(forms,f,refs,left)
        for key,points in forms.items():
            for t in (np.array([1.]) if key=='Cup' else np.linspace(0.,1.,steps+1)[1:]):
                safe_pose(points*t+forms['Cup']*(1-t),f,(left,key,t))
                count+=1
    print(f'PASS  {count} pose samples with no detected self-intersections',flush=True)
    hygiene()


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--steps',type=int,default=20)
    args=parser.parse_args()
    if args.steps<1: parser.error('Use at least one step')
    check(args.steps)
