"""Check what was exported, including per-tool sizing and moving interfaces, without launching Unity."""
from __future__ import annotations

import argparse
import itertools
from pathlib import Path
import re

import bpy
from mathutils.bvhtree import BVHTree
import numpy as np
from PIL import Image

from build import CS, DEST, models
from form import rotation, unit
from printwork import atlas


class Surface:
    def __init__(self, v, f):
        self.v = np.asarray(v, dtype=np.float64)
        self.f = np.asarray(f, dtype=np.int32)

    def bvh(self):
        return BVHTree.FromPolygons(self.v, self.f, all_triangles=True)

    def spin(self, centre, degrees, offset=(0,0,0)):
        return Surface((self.v-centre) @ rotation(degrees).T + centre + offset, self.f)

    def translate(self, offset):
        return Surface(self.v+offset,self.f)


def expect(a, b, label, tolerance=.0002):
    assert np.allclose(a, b, atol=tolerance, rtol=0), (label, np.max(np.abs(np.asarray(a)-np.asarray(b))))


def box(low, high):
    verts=np.array(list(itertools.product(*zip(low,high))))
    faces=[]
    for base in ([0,1,3,2],[0,1,5,4],[0,2,6,4],[1,3,7,5],[2,3,7,6],[4,5,7,6]):
        a,b,c,d=base
        faces.extend([[a,b,c],[a,c,d]])
    return Surface(verts,faces)


class Export:
    def __init__(self, item):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.key=item.name
        self.parts={}
        self.markers={}
        path=DEST/(item.name+'.fbx')
        bpy.ops.wm.fbx_import(filepath=str(path))
        for ob in bpy.context.scene.objects:
            if ob.type=='EMPTY':
                self.markers[ob.name]=np.array(ob.matrix_world.translation)*1000.
                continue
            assert ob.type=='MESH', (item.name,ob.name,ob.type)
            mesh=ob.data
            assert len(mesh.uv_layers)==2
            assert [uv.name for uv in mesh.uv_layers]==['Print','Finish']
            assert not mesh.materials, 'Mesh contains an external material'
            points=np.empty((len(mesh.vertices),3),np.float32)
            mesh.vertices.foreach_get('co',points.ravel())
            mtx=np.array(ob.matrix_world)
            points=(points @ mtx[:3,:3].T + mtx[:3,3]) * 1000
            indices=np.empty((len(mesh.polygons),3),np.int32)
            mesh.polygons.foreach_get('vertices',indices.ravel())
            st=np.empty((len(indices)*3,2),np.float32)
            mesh.uv_layers[0].uv.foreach_get('vector',st.ravel())
            assert np.isfinite(st).all() and st.min()>0 and st.max()<1, item.name
            uv2=np.empty_like(st)
            mesh.uv_layers[1].uv.foreach_get('vector',uv2.ravel())
            assert .04<uv2[:,0].min() and uv2[:,0].max()<=1, item.name
            assert 0<=uv2[:,1].min() and uv2[:,1].max()<=.5, item.name
            # Compare per-corner positions, print and varnish independently of vertex welding.
            orig,tri=next((data,f) for name,data,f in item.batches() if name==ob.name)
            actual=points[indices]
            assert len(tri)==len(indices)
            expect(actual,orig[tri,:3],item.name+' positions')
            expect(st,orig[tri.ravel(),6:8],item.name+' UV')
            expect(uv2,orig[tri.ravel(),8:10],item.name+' roughness/illumination')
            n=np.cross(actual[:,1]-actual[:,0],actual[:,2]-actual[:,0])
            assert np.min(np.linalg.norm(n,axis=1))>1e-5,(item.name,'zero area')
            assert np.all(np.linalg.norm(orig[:,3:6],axis=1)>.97),(item.name,'zero normal')
            normals=np.empty((len(mesh.loops),3),np.float32)
            mesh.corner_normals.foreach_get('vector',normals.ravel())
            assert mesh.has_custom_normals
            assert np.min((orig[tri.ravel(),3:6]*normals).sum(axis=1))>.999, (item.name,'normal loss')
            facing=(unit(n)*normals.reshape(-1,3,3).mean(axis=1)).sum(axis=1)
            assert facing.min()>.025,(item.name,ob.name,'backwards surface',facing.min())
            self.parts[ob.name]=Surface(points,indices)
        assert self.parts.keys()==item.groups.keys()
        assert self.markers.keys()==item.pivots.keys()
        for name,point in self.markers.items():
            expect(point,item.pivots[name],item.name+' '+name)
        self.all=np.vstack([part.v for part in self.parts.values()])
        lower=self.all.min(axis=0); upper=self.all.max(axis=0)
        dimensions=upper-lower
        assert np.max(dimensions)<680,(item.name,dimensions)
        if not item.name.endswith('_applied'):
            assert -.25<=lower[2]<=1.5,(item.name,'floor offset',lower[2])
        self.tris=sum(len(part.f) for part in self.parts.values())
        assert self.tris<=16000
        print(f'PASS {item.name:<20} {self.tris:>6,d} triangles   {len(self.parts)} groups  '+
              ' × '.join(f'{size:.1f}' for size in dimensions)+' mm')


def case_sweep(all_items):
    case=all_items['kit']
    hinge=case.markers['Hinge']
    sizes=[i.all for k,i in all_items.items() if k not in ('kit','preserve','shelter') and not k.endswith('_applied')]
    lo=np.vstack(sizes).min(axis=0); hi=np.vstack(sizes).max(axis=0)
    slots=[]
    deck=case.parts['Body'].bvh()
    for i in range(6):
        at=case.markers['Slot'+str(i)] - np.array([0,0,83])
        expect(at,[(i%3-1)*202,(i//3*2-1)*94,31],'case registration')
        # Single conservative envelope containing *every* fitting tool, including the tallest.
        # Leave the 1 mm moulded registration marks free on the deck.
        floor=at+lo-[1,1,0]
        floor[2]=at[2]+1.1
        shell=box(floor,at+hi+[1,1,1])
        assert not shell.bvh().overlap(deck),(i,'tray intersects tool envelope')
        assert not any(s.bvh().overlap(shell.bvh()) for s in slots), (i,'slot overlap')
        slots.append(shell)
    packed=[s.bvh() for s in slots]
    for degree in range(105):
        lid=case.parts['Lid'].spin(hinge,[-degree,0,0]).bvh()
        for i,s in enumerate(packed):
            assert not lid.overlap(s),('lid intersects slot',i,degree)
    for i,s in enumerate(slots):
        lift=box(s.v.min(axis=0),s.v.max(axis=0)+[0,0,550]).bvh()
        assert not lift.overlap(lid),('blocked vertical path',i)
    print(f'PASS {len(sizes)} tools × 6 slots, 105 lid poses, 550 mm clear vertical pickup path')
    recovery=all_items['preserve']
    # Covered coolant pocket and sealed pouch are on opposite sides of an insulated wall.
    for low,high in [((-152,-73,25),(152,-34,85)),((-147,-15,25),(147,76,89))]:
        obj=box(low,high).bvh()
        for degree in range(105):
            lid=recovery.parts['Lid'].spin(recovery.markers['Hinge'],[-degree,0,0]).bvh()
            assert not obj.overlap(lid),('recovery lid collision',degree)
    print('PASS sealed bag and cooling channel clear of lid at 105 poses')


def moving_parts(all_items):
    pen=all_items['epinephrine']
    body=pen.parts['Body'].bvh()
    expect(pen.markers['Contact'][1],pen.parts['Guard'].v[:,1].max(),'contact axis')
    for d in range(1,91):
        cap=pen.parts['Cap'].translate([0,-d,0]).bvh()
        assert not cap.overlap(body),('cap catches body',d)
    # The telescoping section intentionally nests inside the handle.
    tip=pen.parts['Guard'].translate([0,16,0])
    expect(tip.v[:,1].max(),98,'extended trainer tip')
    assert tip.v[:,1].min()<pen.parts['Body'].v[:,1].max(),'guard separated from handle'
    print('PASS cap clears barrel at 90 pull distances, 16 mm extended solid guard, +Z Unity contact')
    for key in ('tourniquet','tourniquet_applied'):
        tq=all_items[key]
        applied=key.endswith('_applied')
        part=tq.parts['Mount' if applied else 'Body'].bvh()
        centre=tq.markers['Spindle']
        rod=tq.parts['Rod']
        clasp=tq.parts['Lock'].bvh()
        assert not clasp.overlap(rod.bvh()),(key,'closed fastener into rod')
        for angle in range(0,360,2):
            free=rod.spin(centre,(0,angle,0) if applied else (0,0,angle),
                          (0,-12,0) if applied else (0,0,12))
            assert not free.bvh().overlap(part),(key,'bar catches bracket',angle)
    for key in ('tourniquet_applied','pressure_applied'):
        item=all_items[key]
        radial=np.linalg.norm(item.parts['Body'].v[:,:2],axis=1)
        expect(radial.min(),46,key+' inside radius')
        for radius in [25,35,46,60,84,94,104,120]:
            factor=radius/46
            expect(radial.min()*factor,radius,'resize')
            outside=49.7 if key.startswith('tourniquet') else 52.8
            part=item.parts['Mount'].translate((0,-outside*(factor-1),0))
            delta=np.min(np.linalg.norm(part.v[:,:2],axis=1))-radial.min()*factor
            assert delta>-.5,(key,radius,'mount intrudes into limb',delta)
            assert delta<(radial.max()-46)*factor+.5,(key,radius,'mount floating',delta)
    print('PASS 360 sampled windlass poses across two devices, lock clearance and 8 test radii on each wrap')


def registration(items):
    code=(CS/'FieldInstrument.cs').read_text()
    registered=set(re.findall('"([a-z_]+)"',code.split('string[] Models =')[1].split('};')[0]))
    assert registered==set(items)=={p.stem for p in DEST.glob('*.fbx')}, 'Unity runtime and assets disagree'
    assert 'GuardTravel = .016f' in code and '104f * Mathf.Clamp01' in code and 'Tray = -.083f' in code
    assert len({p.stem.lower() for p in DEST.iterdir() if p.suffix!='.meta'})==len(items)+3
    unique={}
    for asset in [DEST,CS,CS/'FieldInstrument.cs',*[p for p in DEST.iterdir() if p.suffix!='.meta']]:
        meta=Path(str(asset)+'.meta').read_text()
        guid=re.search(r'^guid: ([0-9a-f]{32})$',meta,re.MULTILINE)[1]
        assert guid not in unique
        unique[guid]=asset.name
        if asset.suffix=='.fbx':
            for key in ('materialImportMode: 0','addColliders: 0','preserveHierarchy: 1','importAnimation: 0'):
                assert key in meta, (asset,key)
    mat=(DEST/'FieldSurface.mat').read_text()
    ids=re.findall('guid: ([0-9a-f]{32})',mat)
    assert {unique[i] for i in ids}=={'EquipmentPrint.shader','FieldPrint.png'}
    expect(np.asarray(Image.open(DEST/'FieldPrint.png')),np.asarray(atlas()[0]),'printed atlas')
    print(f'PASS {len(unique)} unique metadata IDs, atlas, material links, runtime manifest and importer settings')


def source_file(items):
    path=Path(__file__).with_name('FieldKit.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False,use_scripts=False)
    assert not bpy.utils.blend_paths(absolute=False,packed=False,local=True)
    assert bpy.data.images['FieldPrint.png'].packed_file
    assert set(bpy.data.collections.keys())==set(items)
    assert bpy.context.scene.camera
    for key,model in items.items():
        objects=bpy.data.collections[key].objects
        exported={ob.name.split(' - ',1)[-1]:ob for ob in objects if ob.type=='MESH'}
        assert set(exported)==set(model.parts)
        for name,surface in model.parts.items():
            assert len(exported[name].data.polygons)==len(surface.f)
        if key in ('kit','preserve'):
            pivot=bpy.data.objects[key].matrix_world.inverted() @ exported['Lid'].matrix_world
            expect(np.asarray(pivot.translation)*1000,model.markers['Hinge'],'editable lid hinge')
    print('PASS packed Blender master, 17 editable collections, calibrated hinges, zero external file paths')


def verify(check_source):
    output={item.name:Export(item) for item in models()}
    triangles=sum(i.tris for i in output.values())
    print(f'PASS {len(output)} FBX assets, {triangles:,} triangles and all exported print / finish coordinates')
    registration(output)
    case_sweep(output)
    moving_parts(output)
    if check_source: source_file(output)


if __name__=='__main__':
    if not __debug__:
        raise SystemExit('Assertions must be enabled')
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--source',action='store_true',help='Also reopen the packaged Blender master')
    verify(cli.parse_args().source)
