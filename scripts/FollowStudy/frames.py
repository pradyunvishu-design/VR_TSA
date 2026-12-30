"""Inspect the moving subject in the full 16:9 frame. CPU Cycles, local files only."""
import argparse
from math import cos,sin

import numpy as np

from marks import WORK,DOC,SHOTS,paths_cast,table
from stride import motion
from sets import location,read_fbx
from studio import setup,set_eye,save
from visitors import put,bench,family,hand,facing,OFFER,Vector,world
from people_check import measure
import bpy
import proof as prints


def pose(phase):
    # Principal stride angles from RoutineWalker.Pose. FBX-only upper arm approximation.
    left=sin(phase)
    joints=(("Thigh_L",-23*left),("Thigh_R",23*left),
            ("Shin_L",31*max(0.,-cos(phase))),("Shin_R",31*max(0.,cos(phase))),
            ("Foot_L",9*left),("Foot_R",-9*left),("Chest",3.5*left,"Z"),
            ("UpperArm_L",17*left),("Forearm_L",-14))
    return joints


def bystanders(v):
    family(v)
    bench(v,13)
    bench(v,14)
    put(v,11,v["lanes"][8][0],facing(-3.62,1.82),joints=OFFER)


def frame(scene,v,shot,moment,parts,objects):
    _,x,z,yaw,phase,_,_=moment
    rig=put(v,0,(x,z),yaw,joints=pose(phase))
    hand(rig,"R",Vector((.202,-.302,1.090)),Vector((-.235,-.982,.127)))
    target=rig.matrix_world@Vector((.155,-.383,1.103))
    centre=(-4.12,1.204,5.10)
    cup=[o for piece,o in zip(parts,objects) if piece.label in ("RoutineProps/mug","Cup print")
         and np.linalg.norm(piece.bounds.mean(0)-centre)<.2]
    assert len(cup)==2
    for obj in cup:obj.location=target-world(centre)
    bpy.context.view_layer.update()
    row=measure(scene,shot,0,v)
    assert row["head_ray"]=="clear"
    assert min(float(row["left"]),float(row["bottom"]),1-float(row["right"]),1-float(row["top"]))>.035
    eye=scene.camera.matrix_world.translation
    graph=bpy.context.evaluated_depsgraph_get()
    clearance=[]
    for xoffset,zoffset in ((0,0),(0,.032),(0,-.032),(.028,0),(-.028,0)):
        point=target+scene.camera.matrix_world.to_quaternion()@Vector((xoffset,zoffset,0.))
        hit,_,_,_,obj,_=scene.ray_cast(graph,eye,(point-eye).normalized(),distance=(point-eye).length+.03)
        if not hit:clearance.append("empty")
        elif obj in cup:clearance.append("clear")
        elif obj.find_armature()==rig:clearance.append("self")
        else:raise RuntimeError((shot.id,moment[0],"mug behind",obj.name))
    if abs(moment[0]-shot.at(shot.preview)[2])<.0001:
        assert clearance[0]=="clear",("Check hand placement",shot.id,clearance)
    row.update(time_s=f"{moment[0]:.3f}",root_x=f"{x:.3f}",root_z=f"{z:.3f}",
               heading=f"{yaw%360:.2f}",cup_ray=clearance[0],cup_clear=clearance.count("clear"))
    return row


def render(draft,measure_only,write):
    v=paths_cast.visits()[0]
    p,=[q for q in v["paths"] if q["slot"]==0]
    walk=motion(v,p)[60]
    parts=location(0)
    scene,objects=setup(0,parts,608 if draft else 1152,4 if draft else 16)
    bystanders(v)
    rows=[]
    rollup=[]
    for shot in SHOTS:
        for f in (0,1,shot.preview):
            t=set_eye(scene,shot,f)
        frames={round(t*60)}
        start,end=(round(k*60) for k in shot.local)
        if measure_only:
            frames.update(range(start,end,15))
            frames.add(end)
        all_frames=[]
        for k in (range(start,end+1) if measure_only else sorted(frames)):
            before=set(scene.objects)
            t=set_eye(scene,shot,(k-start)/(end-start))
            moment=walk[k]
            assert abs(moment[0]-t)<.00001
            sample=frame(scene,v,shot,moment,parts,objects)
            all_frames.append(sample)
            if k in frames:rows.append(sample)
            if not measure_only:
                save(scene,WORK/(shot.id+("-draft.png" if draft else ".png")))
            for obj in set(scene.objects)-before:
                bpy.data.objects.remove(obj,do_unlink=True)
            if k%12==0:bpy.data.orphans_purge(do_recursive=True)
            bpy.context.view_layer.update()
        if measure_only:
            borders=np.array([[float(r[l]) for l in ("left","bottom","right","top")] for r in all_frames])
            margins=np.minimum(borders,1.-borders).min(axis=1)
            rollup.append(dict(id=shot.id,hz=60,poses=len(all_frames),min_inset=f"{min(margins):.3f}",
                tightest_s=all_frames[margins.argmin()]["time_s"],
                min_height=f"{(borders[:,3]-borders[:,1]).min():.3f}",
                max_height=f"{(borders[:,3]-borders[:,1]).max():.3f}",
                head_clear=sum(r["head_ray"]=="clear" for r in all_frames),
                cup_centre_clear=sum(r["cup_ray"]=="clear" for r in all_frames),
                cup_any_clear=sum(r["cup_clear"]>0 for r in all_frames)))
    read_fbx.cache_clear()
    if measure_only:
        table("People.csv",rows,write)
        table("Framing.csv",rollup,write)
        print("PASS",sum(r["poses"] for r in rollup),"evaluated mesh checks")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    parser=argparse.ArgumentParser()
    p=parser.add_mutually_exclusive_group()
    p.add_argument("--draft",action="store_true")
    p.add_argument("--render",action="store_true")
    p.add_argument("--measure",action="store_true")
    parser.add_argument("--write",action="store_true")
    args=parser.parse_args()
    if args.draft or args.render or args.measure:
        if args.write and not args.measure:parser.error("Render first, verify proofs, then run --write.")
        render(args.draft,args.measure,args.write)
    else:
        prints.SHOTS,prints.DOC,prints.WORK=SHOTS,DOC,WORK
        prints.prints(args.write)
