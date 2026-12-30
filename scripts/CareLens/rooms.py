"""Reimported scene, physical clearances and visibility to moving sockets in six rehearsal cases."""
import json
import re
import sys
from tempfile import TemporaryDirectory

import numpy as np
from plan import ACTIONS,DINER,FOV,HERE,SCRIPTS,WORK,cases,temp,table

sys.path.insert(0,str(HERE.parent/"ShowcaseLens"))
import paths_cast
paths_cast.WORK=WORK
from scan import gap
from framing import basis,screen
from sets import location,read_fbx
from world import Room,scenes,lanes,support,compile_policy,Rays,UP

FRONT=np.array((0.,0.,-1.))
RIGHT=np.cross(UP,FRONT)


def flat(v):
    q=v.copy()
    q[1]=0.
    return q/np.linalg.norm(q) if q@q>.05 else FRONT


def shots(v):
    i=v["id"]
    rows=json.loads(temp("sites-"+v["label"]+".json").read_text())
    frames=[r for r in rows if r["phase"]=="standing"]
    def point(r,key):return np.array(r[key])[[0,2,1]]
    def positions(group,keys):return np.array([point(r,k) for r in group for k in keys])
    keys=["observe_face","observe_chest"]
    if i in (2,3):keys.append("pressure")
    pins=positions(frames,keys)
    # Test a still shot set from any sampled pose against the full cue sweep.
    for s in (1,-1):
        stand=FRONT*1.45+RIGHT*.20*s+UP*1.49
        for r in frames:
            face=point(r,"observe_face")
            focus=point(r,"observe_chest")*.64+face*.36
            label="assessment" if s==1 else "assessment opposite"
            yield label,stand,focus,53,pins
            # Negative control. Following face translations can put the eye
            # over the cart even when it can see through to the contact.
            yield "face origin "+str(s),stand+face*(1,0,1),focus,53,pins
    yield "arrival at mark",FRONT*(1.45 if i==2 else 2.35)+RIGHT*(.20 if i==2 else 0.)+UP*(1.49 if i==2 else 1.52),UP*1.19,54,pins
    if i==2:yield "long arrival",FRONT*2.35+UP*1.52,UP*1.19,54,pins
    if i==3 and v["recoveryAvailable"]:
        # RecoveryBerth first tries the side opposite the worker's right.
        # Case socket is .187 m to the right of the centre of the stand.
        tray=np.array(json.loads(temp("tray.json").read_text()))
        hinge=-RIGHT
        side=np.cross(UP,hinge)
        middle=hinge*1.58+UP*.895
        controls=middle+side*.187+tray@np.stack([side,UP,hinge])
        yield "worktop preferred",middle-hinge*.68+UP*.645,middle+UP*.075,54,controls
    if i==0:
        for r in frames:
            eye=point(r,"pouch_eye")
            for key in ("pull","socket"):
                yield "pouch "+key,eye,point(r,key),47,positions(frames,["pull","socket"])
    if i==1:
        for key,(height,before,after) in DINER.items():
            poses=[r for r in rows if r["phase"] in ("standing",key)]
            targets=positions(poses,[key])
            for version,offset in zip(("before","after"),(before,after)):
                yield key+" "+version,np.array(offset),UP*height,FOV,targets
        return
    for action in ACTIONS[i]:
        targets=positions(frames,[action])
        for r,p in zip(frames,targets):
            if action=="tourniquet":
                for kind in ("forward","flat-band","raised"):
                    yield "band "+kind,point(r,"band_"+kind),p+.035*UP,FOV,targets
            else:
                axis={"pressure":"normal","epinephrine":"outward"}.get(action)
                normal=flat(point(r,axis)) if axis else FRONT
                eye=p+.98*normal+UP*(.58 if action=="epinephrine" else .34)
                yield action,eye,p+.035*UP,FOV,targets


def check(v,room,rays,dll):
    root=np.array([v["marks"][0][0],0.,v["marks"][0][1]])
    views=list(shots(v))
    eyes=np.array([p+root for _,p,_,_,_ in views])
    feet=eyes.copy()
    feet[:,1]=[room.floor(x,z)[1] for x,_,z in feet]
    floor=support(dll,room,feet)
    problems=[[] for _ in views]
    for box in room.boxes:
        if box.trigger or box.name=="Tool body":continue
        for k in np.flatnonzero(box.blocked(feet)):problems[k].append(box.name)
    offsets=np.array([(0,0,0)]+[(.25*np.cos(a),0,.25*np.sin(a)) for a in np.arange(12)*np.pi/6])
    base=(feet[:,None,:]+offsets[None,:,:]).reshape(-1,3)
    up=rays.clear(base+UP*.055,base+UP*1.88).reshape(-1,13)
    nearest=np.full(len(views),np.inf)
    for a,b in [*lanes(v["id"]),*[(m,m) for m in v["marks"][1:]],
                *[((x,z),(x,z)) for x,y,z,_,_ in v["seats"]]]:
        a,b=np.array(a),np.array(b)
        for j,eye in enumerate(eyes):
            nearest[j]=min(nearest[j],gap(eye[None,[0,2]],a,b))
    groups={}
    for j,(key,eye,focus,fov,pts) in enumerate(views):
        uv=screen(eye,focus,fov,pts)
        f,side,u=basis(eye,focus,fov)
        near=eyes[j]+np.array([.30*(f+side*x+u*y) for x in (-1.,-.5,0,.5,1.) for y in (-1.,0.,1.)])
        goals=np.vstack([near,pts+root])
        clear=rays.clear(np.repeat(eyes[j:j+1],len(goals),axis=0),goals)
        if not floor[j]:problems[j].append("support")
        if not up[j].all():problems[j].append("column")
        if not clear.all():problems[j].append("optics")
        margin=np.minimum(uv,1.-uv).min()
        if margin<.055:problems[j].append("crop")
        if nearest[j]<.69:problems[j].append("lane")
        if not key.startswith(("face origin","long arrival")):
            assert not problems[j],(v["label"],key,eye,problems[j])
        groups.setdefault(key,[]).append((j,margin,len(pts),np.linalg.norm(pts-eye,axis=-1).max()))
    for label,results in groups.items():
        ids=[r[0] for r in results]
        xyz=np.median(eyes[ids],axis=0)
        yield dict(shot=label,scene=v["id"],seed=v["seed"],lead=v["cast"][0]["name"],
            eye_x=f"{xyz[0]:.3f}",eye_y=f"{xyz[1]:.3f}",eye_z=f"{xyz[2]:.3f}",vfov=views[ids[0]][3],
            tested=len(ids),clear=sum(not problems[i] for i in ids),
            notes=" / ".join(sorted({s for k in ids for s in problems[k]})),
            route_gap_m=f"{nearest[ids].min():.3f}",socket_rays=sum(r[2] for r in results),
            max_reach_m=f"{max(r[3] for r in results):.3f}",min_margin_pct=f"{100*min(r[1] for r in results):.1f}")


def lunch(v,rays):
    # The post-onset visitor code uses a head transform and a physics linecast.
    # Test the seat axis and static sightline only, not a live witness decision.
    assert v["id"]==1
    visitors=(SCRIPTS/"Cast/PulseCastStage.Visitors.cs").read_text()
    assert "actor.Sit(location.seat)" in visitors and "SeatedVisitor>().Configure(actor, room, i, art)" in visitors
    roles=(SCRIPTS/"Cast/SeatedVisitor.cs").read_text()
    assert "offset.sqrMagnitude < 81f" in roles and "Vector3.Dot(actor.Facing, offset.normalized) > .17f" in roles
    script=(SCRIPTS/"Places/VenueSeats.cs").read_text().split("case 1:")[1].split("};")[0]
    labels=re.findall(r'Seat\(.*?, "([^"]+)"\)',script)
    actors={a["slot"]:a["name"] for a in v["cast"]}
    target=np.array(v["marks"][0])
    for index,((x,y,z,fx,fz),label) in enumerate(zip(v["seats"],labels,strict=True)):
        match=re.search(r"\(1, "+str(index)+r"\) => Occupation\.(\w+)",roles)
        occupation=match.group(1) if match else "Rest"
        assert "_ => Occupation.Rest" in roles
        origin=np.array([x,z])
        direction=np.array([fx,fz])-origin
        delta=target-origin
        gap=np.linalg.norm(delta)
        cosine=direction@delta/np.linalg.norm(direction)/gap
        start=np.array([[x,1.30,z]])
        end=np.array([[target[0],1.30,target[1]]])
        clear=bool(rays.clear(start,end)[0])
        yield dict(seed=v["seed"],slot=13+index,name=actors[13+index],
            activity=label,role=occupation,x=x,y=y,z=z,lead_gap_m=f"{gap:.3f}",
            toward_dot=f"{cosine:.3f}",static_sight=clear,inside_view_test=bool(gap<9 and cosine>.17 and clear))


def run(write):
    output=[]
    seats=[]
    layout=scenes()
    with TemporaryDirectory(dir=WORK) as tmp:
        dll=compile_policy(tmp)
        for i in range(5):
            room=Room(i,layout)
            pieces=location(i)
            rays=Rays([p.data[:,:,:3] for p in pieces if p.mode in ("lit","kit","venue","glass")])
            for v in cases():
                if v["id"]!=i:continue
                output.extend(check(v,room,rays,dll))
                if i==1:seats.extend(lunch(v,rays))
            read_fbx.cache_clear()
    table("Clearance",output,write)
    table("Seating",seats,write)
    selected=[r for r in output if not r["shot"].startswith(("face origin","long arrival","band flat-band",
              "band forward","assessment opposite")) and not r["shot"].endswith(" before")]
    tests=sum(r["tested"] for r in selected)
    assert len(selected)==27 and sum(r["clear"] for r in selected)==tests
    print("PASS",tests,"selected camera trials,",sum(r["socket_rays"] for r in selected),"static sight rays")
    print("PASS",len(output),"camera groups including comparative positions and",len(seats),"Relay Hall seats")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    run("--write" in sys.argv)
