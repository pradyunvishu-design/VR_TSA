"""Offline inspection of the exported workshop and the seven adult wardrobes."""
import argparse
from collections import Counter,defaultdict
import json
from pathlib import Path

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from scipy.spatial.transform import Rotation
from common import ADULTS,OUT,TEMP,load_case,world_points
from preview_trail import rebind,driver,patient
from rig import BONES,CAST,coords,loop_indices
from tailoring import skin_matrix
from surface import texcoords


def faces(obj):
    return np.asarray([t.vertices[:] for t in obj.data.loop_triangles])


def surface(p,f):
    return BVHTree.FromPolygons(p,f,all_triangles=True)


def verify_uv(mesh):
    assert list(mesh.uv_layers.keys())==['Print','Finish']
    for layer in mesh.uv_layers:
        uv=texcoords(layer)
        assert np.isfinite(uv).all() and uv.min()>=0 and uv.max()<=1,mesh.name


def recovery(folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    all_parts=load_case(folder)
    meshes={k:v for k,v in all_parts.items() if v.type=='MESH'}
    anchors={k:np.asarray(o.matrix_world.translation)*1000 for k,o in all_parts.items() if o.type=='EMPTY'}
    assert len(meshes)==9
    for key in ('Bay','SealGrip','WrapGrip','Home','Hinge','Handle','CoolantHome','CoolantGrip'):
        assert key in anchors
    p={k:world_points(o)*1000 for k,o in meshes.items()}
    f={k:faces(o) for k,o in meshes.items()}
    for mesh in meshes.values(): verify_uv(mesh.data)
    bay=anchors['Bay']-anchors['Home']
    shift=anchors['CoolantHome']-anchors['CoolantGrip']
    case=surface(p['Body'],f['Body'])
    lid=p['Lid']-anchors['Hinge']
    layers=('Covered','Wrapped','Sealed')
    parked=p['Coolant']+shift
    coolant=surface(p['Coolant'],f['Coolant'])
    board=surface(p['Board'],f['Board'])
    assert not case.overlap(coolant)
    assert not board.overlap(surface(parked,f['Coolant']))
    low=[]
    high=[]
    for tag in ('Folded','EmptyBag',*layers):
        assert not board.overlap(surface(p[tag],f[tag])),tag
    for tag in layers:
        bag=p[tag]+bay
        part=surface(bag,f[tag])
        assert not case.overlap(part),tag
        assert not coolant.overlap(part),tag
        for angle in range(101):
            open_lid=lid@Rotation.from_euler('x',-angle,degrees=True).as_matrix().T+anchors['Hinge']
            bounds=surface(open_lid,f['Lid'])
            assert not bounds.overlap(part) and not bounds.overlap(coolant),(tag,angle)
            low.append(open_lid.min(axis=0))
            high.append(open_lid.max(axis=0))
    # Validate one optional assisted-placement path with the lid fully open.
    # The carry centre rises clear of both case walls before moving sideways.
    open_lid=lid@Rotation.from_euler('x',-100,degrees=True).as_matrix().T+anchors['Hinge']
    open_shell=surface(open_lid,f['Lid'])
    path=[anchors['Home'],np.array([-381,0,165]),np.array([0,29,165]),anchors['Bay']]
    for a,b in zip(path,path[1:]):
        for center in np.linspace(a,b,41):
            part=surface(p['Sealed']+center-anchors['Home'],f['Sealed'])
            assert all(not solid.overlap(part) for solid in (case,board,open_shell,coolant)),center
    envelope=np.vstack([*p.values(),parked,np.array(low),np.array(high)])
    size=np.ptp(envelope,axis=0)
    gap=np.min((p['Sealed']+bay)[:,1])-np.max(p['Coolant'][:,1])
    assert gap>16.9 and size[0]<=780 and size[1]<=380
    print('Case footprint including handle',size.round(1),'mm, channel gap',round(gap,1),'mm',flush=True)
    return dict(footprint=size.tolist(),min=env_min(envelope),max=env_max(envelope),gap=float(gap))


def env_min(p): return p.min(axis=0).round(2).tolist()
def env_max(p): return p.max(axis=0).round(2).tolist()


class Body:
    def __init__(self,obj):
        mesh=obj.data
        tri=faces(obj)
        loops=np.array([t.loops[:] for t in mesh.loop_triangles])
        layer=texcoords(mesh.uv_layers['WardrobeMask'])[:,1]
        self.tri=tri[layer[loops].min(axis=1)<=.5]
        weights=skin_matrix(obj)
        self.tags=weights[self.tri].mean(axis=1).argmax(1)
        cold=texcoords(mesh.uv_layers['ClinicalMask'])[:,1]
        self.mask=np.unique(loop_indices(mesh)[cold>.10])
        self.strong=np.unique(loop_indices(mesh)[cold>.85])
        assert len(self.strong)>10
        idx=BONES.index('Hand_L')
        self.wrist=float(weights[self.mask,idx].min())
        assert self.wrist>.999,('cold control linked to wrong wrist',self.wrist)


def evaluate(name,folder,samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm,body,coat,pieces=rebind(name,folder)
    graph=bpy.context.evaluated_depsgraph_get()
    assert arm.data.bones['ColdHandTarget'].parent.name=='Hand_L'
    marker=arm.pose.bones['ColdHandTarget']
    assert 'Hand_L' in pieces['Separators'].vertex_groups
    assert all(g.name in ('Hand_L','Forearm_L') for o in ('Dressing','Separators') for g in pieces[o].vertex_groups)
    assert [g.name for g in pieces['Separators'].vertex_groups]==['Hand_L']
    prepared=[Body(o) for o in body]
    for ob in pieces.values():
        verify_uv(ob.data)
        assert len(ob.data.materials)==1
        assert max(abs(coords(ob.data)-coords(ob.evaluated_get(graph).data)).ravel())<.0001
        for v in ob.data.vertices:
            assert 1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.001
    source,actions=driver()
    report={'clips':{},'poses':0,'collisions':{},'mask_weights':min(b.wrist for b in prepared)}
    stats=defaultdict(list)
    impacts=defaultdict(Counter)
    face={k:faces(v) for k,v in pieces.items()}
    coats=[faces(v) for v in coat]
    owners=[skin_matrix(c)[f].mean(axis=1).argmax(axis=1) for c,f in zip(coat,coats)]
    # The double lining at the top of the shawl turns back inside the winter collar.
    # Allow it to meet the original collar, tucked hair and neck only in this region.
    heights=coords(pieces['ShoulderDrape'].data)[face['ShoulderDrape'],2].mean(axis=1)/CAST[name][1]
    raw_pads=coords(pieces['Separators'].data)*1000
    for b,model in zip(body,prepared):
        # Check inter-finger fit in bind space against the treated hand only. A
        # standing hand hangs beside the thigh before the clinical reach pass.
        original=surface(coords(b.data)*1000,model.tri[model.tags==BONES.index('Hand_L')])
        stats['pad_vertex_clearance'].extend(original.find_nearest(point)[-1] for point in raw_pads)
    assert min(stats['pad_vertex_clearance'])>.80,(name,'gauze too close')
    for action in actions:
        clip=action.name.split('|')[-1]
        if clip.endswith('Neutral'): continue
        lo,hi=map(int,action.frame_range)
        frames=np.unique(np.linspace(lo,hi,samples).round().astype(int)) if samples else range(lo,hi+1)
        for frame in frames:
            patient(name,arm,source,action,int(frame))
            graph=bpy.context.evaluated_depsgraph_get()
            points={k:world_points(v,graph)*1000 for k,v in pieces.items()}
            layers={k:surface(v,face[k]) for k,v in points.items()}
            for tag,p in points.items():
                assert np.isfinite(p).all()
                stats[tag+'_extent'].append(np.ptp(p,axis=0).max())
            assert not layers['Separators'].overlap(layers['Dressing']),(name,clip,frame,'pad overlap')
            assert not layers['ShoulderDrape'].overlap(layers['Dressing']),(name,clip,frame,'drape overlap')
            target=np.array(arm.matrix_world@marker.head)*1000
            for i,(b,c,info) in enumerate(zip(body,coat,prepared)):
                skin=world_points(b,graph)*1000
                clothes=world_points(c,graph)*1000
                masked=skin[info.strong]
                stats['mask_centre'].append(np.linalg.norm(target-masked.mean(axis=0)))
                stats['nearest_mask'].append(np.linalg.norm(masked-target,axis=1).min())
                stats['coverage'].extend(layers['Dressing'].find_nearest(point)[-1] for point in masked)
                visible=surface(skin,info.tri)
                jacket=surface(clothes,coats[i])
                for label,part in layers.items():
                    impact=part.overlap(visible)
                    contact=part.overlap(jacket)
                    for pairs,kind,tags in ((impact,'body',info.tags),(contact,'coat',owners[i])):
                        if not pairs: continue
                        groups=Counter(BONES[tags[k]] for _,k in pairs)
                        key='.'.join((clip,label,kind,str(i)))
                        impacts[key].update(groups)
                        if label=='ShoulderDrape':
                            # Identify every exception and verify no low hem or sleeve contacts.
                            assert set(groups)<=set(('Neck','Head','Chest')),(name,key,frame,groups)
                            touched=heights[np.array(pairs)[:,0]]
                            assert touched.min()>.80 and touched.max()<.90,(name,key,frame,touched.min())
                            stats['tucked_contact_height'].extend([touched.min(),touched.max()])
                        else:
                            raise AssertionError((name,key,frame,groups))
            report['poses']+=1
        report['clips'][clip]=len(frames)
    report['collisions']={k:dict(v) for k,v in sorted(impacts.items())}
    for key,values in stats.items(): report[key]=[float(min(values)),float(max(values))]
    print(name,report['poses'],'active frames, mask',np.round(report['mask_centre'],2),
          'mm, clear sleeves, fingers and supporting hand',flush=True)
    return report


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--preview',action='store_true')
    cli.add_argument('--samples',type=int,default=5,help='Frames per clip or 0 for every integer frame')
    cli.add_argument('--output',default='fit.json')
    cli.add_argument('names',nargs='*')
    args=cli.parse_args()
    TEMP.mkdir(exist_ok=True,parents=True)
    folder=TEMP if args.preview else OUT
    names=args.names or ['Recovery',*ADULTS]
    data={}
    for name in names:
        if name=='Recovery': data[name]=recovery(folder)
        elif name in ADULTS:data[name]=evaluate(name,folder,args.samples)
        else: raise ValueError(name)
        (TEMP/Path(args.output).name).write_text(json.dumps(data,indent=2)+'\n')
