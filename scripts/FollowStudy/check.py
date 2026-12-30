"""Deterministic offline route coverage and occupancy tests, with no Editor launch."""
import argparse
import csv
from tempfile import TemporaryDirectory

import numpy as np

from marks import WORK,DOC,FROZEN,SHOTS,paths_cast,at_time,screen,table
from scan import verify,lanes,gap
from sets import location,read_fbx
from world import Room,scenes,compile_policy,Rays
from stride import motion,RATES


def closest_lanes(eyes,subjects,v):
    """Minimum length from any sampled centre sightline to any other actor route."""
    # In XZ, two closed segments either cross or their nearest pair includes
    # an endpoint. Check both projections and intersections, including seats.
    def cross(u,w):
        return u[...,0]*w[...,1]-u[...,1]*w[...,0]

    lines=subjects-eyes
    lengths=(lines**2).sum(axis=1)
    assert lengths.min()>.01
    def point_gap(point):
        t=np.clip(((point-eyes)*lines).sum(axis=1)/lengths,0,1)
        return np.linalg.norm(point-eyes-t[:,None]*lines,axis=1).min()

    result=[]
    for tag,chain in lanes(v):
        if tag in ("Errand 0","Mark 0"):continue
        for a,b in zip(chain,chain[1:]):
            crossing=(cross(lines,a-eyes)*cross(lines,b-eyes)<0)&(
                      cross(b-a,eyes-a)*cross(b-a,subjects-a)<0)
            assert not crossing.any(),tag
            result.append((min(gap(eyes,a,b),gap(subjects,a,b),point_gap(a),point_gap(b)),tag))
    return min(result)


def moving(shot,v,path,rate,data,rays):
    t0,t1=shot.local
    samples=data[(data[:,0]>=t0)&(data[:,0]<=t1)]
    expected=int(np.floor(t1*rate)-np.ceil(t0*rate)+1)
    assert len(samples)==expected
    eyes=[]
    goals=[]
    screens=[]
    delta=[]
    for t,x,z,yaw,_,_,_ in samples:
        eye,look,_=shot.at((t-t0)/(t1-t0))
        delta.append(np.linalg.norm(at_time(path,t)-(x,z)))
        theta=np.radians(yaw)
        forward=np.array((np.sin(theta),0.,np.cos(theta)))
        side=np.array((np.cos(theta),0.,-np.sin(theta)))
        # Allow toe extension and the cup on either apparent side of the
        # imported skeleton. Insets are deliberately larger than a static root.
        pins=[(x,.77,z),(x,1.15,z),(x,1.56,z),(x,1.83,z)]
        for sign in (-1,1):
            pins.append((x,1.29,z)+sign*.28*side)
            pins.append((x,1.09,z)+sign*.20*side+.41*forward)
            for step in (-.39,.42):
                pins.append((x,.022,z)+sign*.13*side+step*forward)
        eyes.append(eye)
        goals.extend(pins)
        screens.extend(screen(eye,look,shot.vfov,np.asarray(pins)))
    eyes=np.array(eyes)
    uv=np.array(screens)
    margin=np.minimum(uv,1-uv).min()
    clear=rays.clear(np.repeat(eyes,len(pins),axis=0),np.array(goals))
    gap_m,who=closest_lanes(eyes[:,[0,2]],samples[:,1:3],v)
    print(shot.id,rate,"Hz",len(samples),"frames",round(margin,4),"inset",
          round(gap_m,3),who,"blocked",np.sum(~clear),"max trajectory error",round(max(delta),4))
    assert np.isfinite(uv).all() and margin>=.035
    assert clear.all(),(shot.id,rate,np.argwhere(~clear.reshape((-1,len(pins))))[:12])
    assert gap_m>=.70 and max(delta)<.030
    return dict(id=shot.id,hz=rate,poses=len(samples),rays=len(goals),
                max_path_delta_m=f"{max(delta):.4f}",minimum_pin_margin_pct=f"{100*margin:.2f}",
                lane_gap_m=f"{gap_m:.3f}",nearest=who,
                left=f"{uv[:,0].min():.3f}",bottom=f"{uv[:,1].min():.3f}",
                right=f"{uv[:,0].max():.3f}",top=f"{uv[:,1].max():.3f}")


def plan():
    first=next(s for s in FROZEN if s.id=="cafe_pickup")
    last=next(s for s in FROZEN if s.id=="cafe_arrival")
    chain=(first,*SHOTS,last)
    assert all(a.local[1]==b.local[0] for a,b in zip(chain,chain[1:]))
    assert all(s.scene==0 and s.local[1]>s.local[0] for s in chain)
    assert not {s.id for s in SHOTS}.intersection(s.id for s in FROZEN)
    columns=("eye_x","eye_y","eye_z","look_x","look_y","look_z")
    marks=[]
    for shot in SHOTS:
        for k,position in enumerate(shot.keys()):
            assert np.isfinite(position).all() and len(position)==len(columns)
            values={label:f"{x:.3f}" for label,x in zip(columns,position)}
            assert np.allclose(list(map(float,values.values())),position,atol=1e-6)
            marks.append(dict(id=shot.id,scene=0,seed=41,key=k,**values,vfov=shot.vfov))
    with (DOC.parent/"ShowcaseLens"/"Marks.csv").open() as f:
        assert list(marks[0])==next(csv.reader(f))
    return marks


def world_checks(write):
    rows,paths,keys=[],[],plan()
    v=paths_cast.visits()[0]
    assert v["id"]==0 and v["seed"]==41 and v["cast"][0]["name"]=="Amara"
    path,=[p for p in v["paths"] if p["slot"]==0]
    data=motion(v,path)
    room=Room(0,scenes())
    pieces=location(0)
    full=np.concatenate([p.data[:,:,:3] for p in pieces])
    extents=(full.min(1),full.max(1))
    parts=[p for p in pieces if p.mode in ("lit","kit","venue","glass")]
    rays=Rays([p.data[:,:,:3] for p in parts])
    with TemporaryDirectory(dir=WORK) as tmp:
        dll=compile_policy(tmp)
        for shot in SHOTS:
            issues,row=verify(shot,v,room,dll,parts,rays,extents)
            assert not issues,issues
            rows.append(row)
            for rate in RATES:
                paths.append(moving(shot,v,path,rate,data[rate],rays))
    read_fbx.cache_clear()
    table("Marks.csv",keys,write)
    table("Checks.csv",rows,write)
    table("Walk.csv",paths,write)
    print("PASS",sum(p["poses"] for p in paths),"moving poses and",sum(p["rays"] for p in paths),"rays")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    parser=argparse.ArgumentParser()
    parser.add_argument("--write",action="store_true")
    world_checks(parser.parse_args().write)
