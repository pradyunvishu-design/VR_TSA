"""Measure against the aligned Blender reimports, room barriers and actual cast routes."""
from __future__ import annotations

import argparse
import csv
from io import StringIO
from tempfile import TemporaryDirectory

import numpy as np

from paths_cast import DOC, WORK, SEEDS, visits
from framing import SHOTS,basis,screen,at_time
from sets import location, read_fbx
from world import Room, scenes, support, compile_policy, Rays, UP

def portal(bay):
    # Two levels of the actual sign and the four corners of its image.
    a=np.radians((bay-2)*29)
    east=np.array((np.cos(a),0.,-np.sin(a)))
    at=np.array((0.,0.,4.))+11.46*np.array((np.sin(a),0.,np.cos(a)))
    return [at+x*east+y*UP for y in (1.49,2.57,3.05,4.05) for x in (-1.,1.)]


PINS={
    "hub_approach":[(x,y,.91) for x in (-.59,.59) for y in (.50,.81)],
    "hub_ring":portal(1)+portal(2),
    "hub_preview":portal(0),
    "cafe_order":[(-3.71,1.38,1.39),(-5.13,3.22,8.25)],
    "parcel_floor":[(-2.9,1.62,3.02),(2.92,1.56,2.46)],
    "workshop_guard":[(3,1.25,3.75),(4.52,1.68,3.92),(-3.6,1.53,3.75)],
    "ridge_refuge":[(-4.,1.15,1.26),(-.82,1.53,4.13),(3.99,1.32,3.25)],
}


def pins(shot,v,t):
    points=list(PINS.get(shot.id,()))
    if shot.id=="parcel_floor":
        x=.88+min(t*.91,3.65-.88)
        points.extend(((x,1.70,2.40),(x+.94,.28,2.4)))
    if shot.id=="cafe_order":
        x,z=at_time(v["paths"][1],t)
        # The walking barista goes behind the espresso machine. The primary
        # pins here are the two customers and the Switchback wall graphic.
        points.extend(((x,1.56,z),(x+.22,1.47,z)))
    if points:return np.array(points)
    p=next(p for p in v["paths"] if p["slot"]==0)
    x,z=at_time(p,t)
    points=[(x,y,z) for y in (.74,1.12,v["cast"][0]["height"])]
    points.extend(((x-.24,1.29,z),(x+.24,1.29,z)))
    if shot.id=="cafe_pickup":
        points.append((-7.8,1.026,-16.21))
    if shot.id!="relay_lunch" or t>=8.:
        points.append((x,.025,z))
    return np.array(points)


def gap(points,a,b):
    u=b-a
    q=np.clip((points-a)@u/max(1.e-8,u@u),0,1)
    return np.linalg.norm(points-a-q[:,None]*u,axis=1).min()


def lanes(v):
    for k,(start,end) in enumerate(v["lanes"]):
        yield "Lane "+str(k),np.array([start,end])
    if v["id"]>=0:
        for k,(x,y,z,u,w) in enumerate(v["seats"]):
            yield "Seat "+str(k),np.array([[x,z],[x,z]])
        for path in v["paths"]:
            yield "Errand "+str(path["slot"]),np.array(path["route"])
        for k,row in enumerate(v["marks"]):
            yield "Mark "+str(k),np.array([row,row])


def verify(shot,v,room,dll,parts,rays,extents):
    name=shot.id
    marks=[shot.at(s) for s in np.linspace(0.,1.,61)]
    eyes=np.array([p for p,_,_ in marks])
    travel=np.linalg.norm(eyes[-1]-eyes[0])
    assert travel<=1.5 and np.all((1.38<=eyes[:,1])&(eyes[:,1]<=1.76))
    assert np.ptp(eyes[:,1])<.001 and 40<=shot.vfov<=64
    f0,f1=(basis(p,q,shot.vfov)[0] for p,q,t in (marks[0],marks[-1]))
    turn=np.degrees(np.arccos(np.clip(f0@f1,-1,1)))
    assert turn<=15,(name,turn)
    feet=eyes.copy()
    feet[:,1]=[room.floor(x,z)[1] for x,_,z in eyes]
    fail=set()
    # Smoothstep traverses a straight segment. Its enclosing axis-aligned
    # box separates from every imported triangle's enclosing box by at
    # least this much, including between frame samples. Enclose all near
    # corners in an eye-centred sphere for an orientation-independent test.
    low,high=extents
    distance=np.maximum(0,np.maximum(low-eyes.max(0),eyes.min(0)-high))
    hull_gap=np.linalg.norm(distance,axis=1).min()
    near_radius=np.linalg.norm(.39*sum(basis(*marks[0][:2],shot.vfov)))
    if hull_gap<=near_radius:fail.add("Near plane overlaps conservative hull")
    supported=support(dll,room,feet)
    if not supported.all():fail.add("No floor")
    for box in room.boxes:
        if not box.trigger and box.name!="Tool body" and np.any(box.blocked(feet)):
            fail.add("Box "+box.name)
    gaps=[(gap(eyes[:,[0,2]],a,b),tag) for tag,chain in lanes(v) for a,b in zip(chain,chain[1:])]
    near,which=min(gaps)
    if near<.69:fail.add("Close "+which)
    origins=[]
    goal=[]
    crops=[]
    for eye,look,t in marks:
        f,r,u=basis(eye,look,shot.vfov)
        for x in (-1.,-.5,0,.5,1):
            for y in (-1.,0.,1.):
                origins.append(eye)
                goal.append(eye+.39*(f+x*r+y*u))
        aim=pins(shot,v,t)
        origins.extend([eye]*len(aim))
        goal.extend(aim)
        crops.extend(screen(eye,look,shot.vfov,aim))
    for p in feet:
        for a in np.linspace(0,2*np.pi,12,endpoint=False):
            b=p+(.25*np.cos(a),.052,.25*np.sin(a))
            origins.append(b)
            goal.append(b+UP*1.82)
        origins.append(p+.052*UP)
        goal.append(p+UP*1.87)
    origins,goal=np.array(origins),np.array(goal)
    mask=~rays.clear(origins,goal)
    if mask.any():
        start=origins[mask].astype("f")
        delta=(goal[mask]-origins[mask]).astype("f")
        result=rays.bvh.run(start,delta,output=1)
        offsets=np.cumsum([len(p.data) for p in parts])
        for k in np.unique(np.searchsorted(offsets,result["primID"],side="right")):
            fail.add("Hit "+parts[k].label)
    crops=np.array(crops)
    margin=np.minimum(crops,1-crops).min()
    if margin<.045: fail.add("Crop")
    print(f"{name}  dolly {travel:.2f}m  cast {near:.2f} ({which})  "
          f"bounds {crops.min(0).round(3)}..{crops.max(0).round(3)}  "+("PASS" if not fail else f"Check {sorted(fail)}"))
    return fail,dict(id=name,start_s=shot.local[0],end_s=shot.local[1],
                     still_s=f"{shot.at(shot.preview)[2]:.3f}",travel_m=f"{travel:.3f}",
                     turn_deg=f"{turn:.2f}",nearest_route_m=f"{near:.3f}",
                     minimum_pin_margin_pct=f"{100*margin:.2f}",poses=len(eyes),
                     floor_tests=9*len(eyes),volume_rays=13*len(eyes),near_rays=15*len(eyes),
                     subject_rays=len(crops),triangles=rays.count,
                     static_lower_bound_m=f"{np.floor(1000*hull_gap)/1000:.3f}",
                     near_sphere_m=f"{np.ceil(1000*near_radius)/1000:.3f}")


def table(path,rows,write):
    doc=StringIO(newline="")
    fields=list(rows[0])
    out=csv.DictWriter(doc,fields,lineterminator="\n")
    out.writeheader()
    out.writerows(rows)
    data=doc.getvalue()
    assert path.resolve()==path
    if write:
        DOC.mkdir(parents=True,exist_ok=True)
        path.write_bytes(data.encode("utf-8"))
    else:
        assert path.read_text(encoding="utf-8")==data,"Review changes to "+path.name


def schedule():
    assert len({s.id for s in SHOTS})==len(SHOTS)==10
    keys=("eye_x","eye_y","eye_z","look_x","look_y","look_z")
    for shot in SHOTS:
        for k,position in enumerate(shot.keys()):
            assert len(position)==len(keys) and np.isfinite(position).all()
            values={name:f"{n:.3f}" for name,n in zip(keys,position)}
            assert np.allclose(list(map(float,values.values())),position,atol=1e-6)
            yield dict(id=shot.id,scene=shot.scene,seed=SEEDS[shot.scene],key=k,**values,vfov=shot.vfov)


def run(ids,write):
    issues={}
    checks=[]
    visits_by_id=visits()
    layout=scenes()
    with TemporaryDirectory(dir=WORK) as path:
        dll=compile_policy(path)
        for index in ids:
            v=visits_by_id[index]
            room=Room(index,layout)
            pieces=location(index)
            full=np.concatenate([p.data[:,:,:3] for p in pieces])
            extents=(full.min(1),full.max(1))
            parts=[p for p in pieces if p.mode in ("lit","kit","venue","glass")]
            rays=Rays([p.data[:,:,:3] for p in parts])
            for shot in SHOTS:
                if shot.scene==index:
                    errors,results=verify(shot,v,room,dll,parts,rays,extents)
                    if errors:issues[shot.id]=errors
                    checks.append(results)
            read_fbx.cache_clear()
    if issues:raise SystemExit(f"Revise these cameras before use: {issues}")
    if tuple(ids)==tuple(SEEDS):
        assert [row["id"] for row in checks]==[shot.id for shot in SHOTS]
        table(DOC/"Marks.csv",list(schedule()),write)
        table(DOC/"Checks.csv",checks,write)
        print(f'PASS {len(checks)} cameras, {sum(c["poses"] for c in checks)} positions, all probes clear')


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions. Remove -O.")
    p=argparse.ArgumentParser()
    p.add_argument("rooms",nargs="*",type=int,help="Optional scene ID subset. Skips table comparison.")
    p.add_argument("--write",action="store_true",help="Refresh both CSVs after all rooms pass.")
    args=p.parse_args()
    if args.write and args.rooms:p.error("Check the entire sequence before writing.")
    if set(args.rooms)-set(SEEDS):p.error("Use scene IDs from -1 to 4.")
    run(args.rooms or SEEDS,args.write)
