"""Offline fixture and movement test in each adult's actual waist frame."""
import argparse
from collections import Counter
import json
import sys
from pathlib import Path
import bpy
import numpy as np

from kit import ADULTS,CAST,TARGET,TEMP,OUTFITS,split,imported,mesh_data,world_points,transform,triangles,unit
from pouch import pose
from survey import surface,prop,injector
from tailor import person,waist,offset
from review import load,pose as animate,everyday_pose
from clearance import clear_torso
from rig import BONES,REFERENCE
from tailoring import skin_matrix
from surface import texcoords
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from ClinicalFit.offsets import trainer_offset


class Layer:
    def __init__(self,ob,style):
        mesh=ob.data
        self.ob=ob
        tri=triangles(ob)
        if style in ('Cold','Work') and 'WardrobeMask' in mesh.uv_layers:
            rows=np.array([t.loops[:] for t in mesh.loop_triangles])
            layer=texcoords(mesh.uv_layers['WardrobeMask'])[:,int(style=='Cold')]
            tri=tri[layer[rows].min(axis=1)<.5]
        self.f=tri
        self.bones=skin_matrix(ob)[tri].mean(axis=1).argmax(axis=1)

    def region(self,graph,frame):
        points=world_points(self.ob,graph)*1000
        local=(points-frame[:3,3])@frame[:3,:3]
        active=(local[:,2]>-89)&(local[:,2]<95)
        keep=active[self.f].any(axis=1)
        return surface(local,self.f[keep]),self.bones[keep]


def evaluate(folder,name,samples,styles,extra):
    arm,body,gear=person(name)
    bone=arm.pose.bones
    face=np.asarray(bone['AssessmentTarget'].head)-np.asarray(bone['Head'].head)
    forward=unit(face*(1,1,0))
    assert -waist(bone)[:3,1]@forward>.98
    objects,markers=split(imported(folder/'Pouch.fbx'))
    v,f=mesh_data(objects)
    solver=[(key,transform(v[key],motion)) for key,motion in pose(0).items()]
    solver += [(key,transform(v[key],motion)) for k in (.57,.77,1.)
               for key,motion in pose(k).items() if key!='Body' and not (k==.57 and key=='Flap')]
    structures=[]
    for i,(key,p) in enumerate(solver):
        selected=f[key]
        # The two small belt loops extend behind the panel and meet the garment.
        if key=='Body':selected=selected[p[selected,1].max(axis=1)<.01]
        structures.append((key+str(i),surface(p,selected)))
    hardware,g=prop('epinephrine')
    seat=injector(markers['Socket'],g)
    for k,ob in hardware.items():
        device=surface(transform(world_points(ob)*1000,seat),triangles(ob))
        structures.append(('Trainer'+k,device))
    previous=set(bpy.data.actions)
    driver,_=load(REFERENCE,True)
    actions=sorted(set(bpy.data.actions)-previous,key=lambda a:a.name)
    result={}
    for style in styles:
        # WardrobePlan assigns the café lead their everyday clothes. The café
        # apron belongs to staff and the other two uniforms to other scenes.
        radius,front=trainer_offset(name,CAST[name][1],cafe_lead=style=='Everyday')
        actor_key=name+'_'+style
        points=markers[actor_key]
        belt='Belt_'+actor_key
        band=surface(v[belt],f[belt])
        metrics=Counter()
        active=[]
        for i,ob in enumerate(body):
            active.append((i,'skin',Layer(ob,style)))
            if style!='Everyday':active.append((i,'coat',Layer(gear[style+'_LOD'+str(i)],style)))
        frames=0
        thigh=[]
        markers_gap=[]
        def sample(label):
            nonlocal frames
            clear_torso(arm,CAST[name][1],style if style!='Everyday' else None)
            bpy.context.view_layer.update()
            graph=bpy.context.evaluated_depsgraph_get()
            origin=offset(waist(arm.pose.bones),points,markers['Axis_'+actor_key])
            # Account for both the live surface target and the rig's fallback.
            out=unit((np.array(bone['Thigh_R'].head)-np.array(bone['Thigh_L'].head))*(1,1,0))
            middle=(np.array(bone['Thigh_R'].head)+np.array(bone['Shin_R'].head))*.5
            actual=middle+out*radius+forward*front
            for p,gap in [(actual,thigh),(np.asarray(bone['ThighTarget'].head),markers_gap)]:
                target=(p*1000-origin[:3,3])@origin[:3,:3]
                gap.append(min(part.find_nearest(target)[-1] for _,part in structures))
            for i,source,layer in active:
                tree,tags=layer.region(graph,origin)
                for k,test in [*structures,('Belt',band)]:
                    hit=test.overlap(tree)
                    if not hit:continue
                    for g in set(BONES[tags[j]] for _,j in hit):
                        key='.'.join((label,k,g,source,str(i)))
                        metrics[key]+=1
            frames+=1
        for mode in ('Rest','Walk'):
            for joint in arm.pose.bones: joint.matrix_basis=Matrix.Identity(4)
            bpy.context.view_layer.update()
            if mode=='Walk': everyday_pose(arm,False)
            sample(mode)
        for action in actions:
            label=action.name.split('|')[-1]
            supported=label=='Neutral' or (label.startswith('Cafe') and style in ('Everyday','Cafe'))
            probe=label.startswith('Bystander') or (label=='RoadNeutral' and style=='Work') or (
                label=='TrailNeutral' and style=='Cold')
            if not (supported or (extra and probe)):continue
            lo,hi=map(int,action.frame_range)
            frameset=np.unique(np.linspace(lo,hi,samples).round().astype(int)) if samples else range(lo,hi+1)
            for n in frameset:
                animate(arm,driver,action,int(n))
                sample(label)
        result[style]=dict(poses=frames,nearest_thigh=min(thigh),fallback=min(markers_gap),overlaps=dict(metrics))
        panel=Counter()
        for k,n in metrics.items():
            _,part,group,*_=k.split('.')
            if part=='Belt' and group in ('Hips','Thigh_L','Thigh_R','Chest','Spine'):continue
            panel[part+' '+group]+=n
        result[style]['interferences']=dict(panel)
        print(name,style,frames,'frames, nearest target/marker',round(min(thigh),1),
              round(min(markers_gap),1),dict(panel),flush=True)
    return result


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--preview',action='store_true')
    p.add_argument('--extra-clips',action='store_true',help='Probe out-of-role arm sweeps separately.')
    p.add_argument('--samples',type=int,default=3)
    p.add_argument('--output',default='wardrobe.json')
    p.add_argument('--outfits',default=','.join(OUTFITS))
    p.add_argument('names',nargs='*')
    args=p.parse_args()
    TEMP.mkdir(parents=True,exist_ok=True)
    results={}
    for name in args.names or ADULTS:
        results[name]=evaluate(TEMP if args.preview else TARGET,name,args.samples,args.outfits.split(','),args.extra_clips)
        (TEMP/Path(args.output).name).write_text(json.dumps(results,indent=2)+'\n')
    if not args.extra_clips:
        for name,rows in results.items():
            for style,row in rows.items():
                assert not row['interferences'],(name,style,row['interferences'])
                assert min(row['nearest_thigh'],row['fallback'])>110,(name,style)
