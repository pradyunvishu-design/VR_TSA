"""Static rays and collisions for the cart insert and the original helper floor pose."""
from itertools import combinations
from collections import defaultdict
import re
from sight import (PLAN, CASE_STOCK, HEIGHTS, FRONT, BACK, ANGLE, WIDTH, DEPTH, SCRIPTS, UP,
                   Model, Access, Room, scenes, CARTS, FACES, Item, Rays, NORMAL,
                   check_scene, boundary, read, results, sites, apron, floor_view, concatenate, np, aligned, norm, gaps)
from sweep import sweep


def source_checks():
    clip=read(SCRIPTS/"FieldKit/CaseAccessTray.cs")
    compact="".join(clip.split())
    for term in ("Front=.026f","Rear=.104f","Tilt=13f","Start=.38f","End=.96f","Seat=.083f",
                 "newVector3(.169f,.006f*amount,.116f)","newVector3(.127f,post,.018f)",
                 "t*t*(3f-2f*t)","delivered?0f:Mathf.Clamp01", "room.scenarioId<0"):
        assert term in compact, term
    assert (FRONT,BACK,ANGLE,WIDTH,DEPTH)==(.026,.104,13.,.169,.116)
    code=read(SCRIPTS/"FieldKit/ResponseKit.cs")
    assert re.findall(r'\("(\w+)", "',code.split("};")[0])==list(CASE_STOCK)
    assert code.count("PositionLid();")==2 and "tray?.Follow(motion.Fraction, Delivered);" in code
    assert "Vector3.up * .003f" in code and "item.SetAccessible(motion.CanTake)" in code
    assert "Vector3(.168f, .078f, .17f)" in code
    assert "motion.CanTake" in code and "motion.Grab(hand, Angle(point), EquipmentOut)" in code


def validate_kit_sources(scene):
    names=("Instrument worktop","Enamel drawer housing")
    for label in names:
        objects=[k for k in scene.transforms if scene.docs[k].attr("m_Name")==label]
        assert len(objects)==2
        for go in objects:
            shape,=[d for d in scene.docs.values() if d.kind==33 and "m_GameObject:" in d.fields and d.ref("m_GameObject")==go]
            assert "fileID: 10202" in shape.attr("m_Mesh")
            surface,=[d for d in scene.components(23) if d.ref("m_GameObject")==go]
            assert "fileID: 2100000" in surface.fields.split("m_Materials:")[1].splitlines()[1]


def batch(cart):
    return concatenate(sites(cart,"near",(0,),HEIGHTS,apron))


def clearances(models):
    for offsite in (False,True):
        cart=Access(models,0 if offsite else FRONT,0 if offsite else BACK,floor=offsite)
        gap=min(gaps(a.hit.vertices,b.hit.vertices).max() for a,b in combinations(cart.items,2))
        handle=cart.items[0].art
        reach=min(norm(np.maximum(abs((handle-b.hit.center)@b.hit.axes)-b.hit.half,0))
                  for b in cart.items[1:])
        assert gap>.003 and reach>.14
        placement="floor" if offsite else "cart"
        print(f"{placement} open • box gap ≥ {gap*1e3:.1f} mm, closest pick to lid grip {reach:.3f} m")


def common(inputs,room,offset):
    support={h:[] for h in HEIGHTS}
    for (key,part,h,_),rays,_ in results(inputs,room,offset):
        support[h].append(rays[:,2])
    assert all(len(v)==8 for v in support.values())
    return np.array([np.count_nonzero(np.all(v,axis=0)) for v in support.values()])


def shared_batch(models,legacy=None):
    samples=[]
    for state in ("shut","open"):
        unit=Access(models,FRONT,BACK,state=state,legacy=legacy)
        samples.extend(sites(unit,"near",(0,),HEIGHTS,aligned))
    return concatenate(samples)


def counts(room,offset,inputs):
    out=defaultdict(lambda:np.zeros(4,int))
    for (key,part,h,_),rays,_ in results(inputs,room,offset):
        group="handle" if key=="lid" else "inside" if key.startswith("kit_") else "fixed"
        if part=="label":group="labels"
        out[group]+=np.r_[1,rays[:,:3].any(axis=0)]
        if group=="inside":out[f"height {h}"]+=np.r_[1,rays[:,:3].any(axis=0)]
    return out


def report(collection):
    for phase,totals in collection.items():
        print(phase)
        for group,v in totals.items():
            print(f"  {group:<15} combinations {v[0]:3d}  desktop {v[1]:3d}  controllers {v[2]:3d}  shared {v[3]:3d}")
            if phase!="before":assert v[0]==v[3],(phase,group,v)


def deployment(models):
    all_targets=defaultdict(list)
    for state in ("open","shut"):
        flat=Access(models,0,0,floor=True,state=state)
        tests=sites(flat,"near",(0,),HEIGHTS,floor_view)
        totals=defaultdict(lambda:np.zeros(3,int))
        for (key,part,h,_),feet,eyes,ends,goals,desk,hands in tests:
            common=desk & hands[0][2] & hands[1][2]
            assert common.any(),(state,key,h)
            all_targets[h].append(common)
            totals["lid" if key=="lid" else "items"]+=np.array([len(feet),desk.sum(),common.sum()])
        for label,v in totals.items():
            print(f"floor {state} {label} {v[0]} probes, {v[1]} desktop, {v[2]} shared")


    floor=[int(np.logical_and.reduce(all_targets[h]).sum()) for h in HEIGHTS]
    assert min(floor)>0
    print("Shared floor stances out of 49, closed and open handle plus all six",floor)


def run():
    source_checks()
    maps=scenes()
    models={k:Model.load(k) for k in [*PLAN,"kit"]}
    assert not sweep(models,.38,.96)
    clearances(models)
    deployment(models)
    totals=defaultdict(lambda:defaultdict(lambda:np.zeros(4,int)))
    records={
        "before":batch(Access(models,0.,0.)),
        "certification":batch(Access(models,FRONT,BACK,whole=True)),
        "closed":batch(Access(models,0.,0.,state="shut",whole=True)),
        "helper removed":batch(Access(models,0.,0.,state="away",whole=True)),
    }
    centred=shared_batch(models)
    footholds=[]
    for j,scene in enumerate(maps[1:6]):
        base=check_scene(scene,j)
        validate_kit_sources(scene)
        room=Room(j,maps)
        old=[]
        for k,p in base.items():
            if k in ("epinephrine","preserve"):continue
            old.append(Item(k,boundary(k,p,(.26,.12,.22)),None,models[k].tri+p-.083*UP,NORMAL,True))
        room.boxes=[b for b in room.boxes if b.name!="Tool body"]
        room.physics=Rays([b.vertices[FACES] for b in room.boxes if not b.trigger])
        records["training"]=batch(Access(models,FRONT,BACK,legacy=old))
        taught=shared_batch(models,old)
        for offset in CARTS:
            footholds.extend(common(batch_,room,offset) for batch_ in (centred,taught))
            for name,inputs in records.items():
                for group,v in counts(room,offset,inputs).items():totals[name][group]+=v
    report(totals)
    assert np.shape(footholds)==(20,4) and np.min(footholds)>0
    assert totals["certification"]["fixed"][0]==480 and totals["training"]["inside"][0]==240
    print("Shared stances out of 45, closed and open handle plus all six",np.min(footholds,axis=0))


if __name__=="__main__":
    if not __debug__:raise SystemExit("Remove -O before testing")
    run()
