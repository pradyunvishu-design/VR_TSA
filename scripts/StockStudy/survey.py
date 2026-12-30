"""Survey two stations in each PULSE scenario against the exported art, without Unity.

Use the existing art environment with bpy, embreex, numpy and scipy. Optional --routes uses
the already installed .NET SDK and the real C# floor policy. The Unity Editor stays closed.
"""
from argparse import ArgumentParser
from collections import Counter, defaultdict
from itertools import combinations
from tempfile import TemporaryDirectory
import sys

from layout import (HERE, GESTURES, PLAN, CARTS, CASE_AT, TURN,
                    Model, Item, Box, FACES, Rays, Room, UP, NORMAL, rotation, norm, unit, np,
                    routes, boundary, station, lid, check_source, check_scene, scenes)

HEIGHTS=(1.04,1.2,1.65,1.82)
CASE_STOCK=("safety","pressure","tourniquet","call","protect","monitor")


def ends(v):
    points=v.reshape(-1,3)
    return points.min(axis=0),points.max(axis=0)


def gaps(a,b):
    lo,hi=ends(a)
    low,high=ends(b)
    return np.maximum(lo-high,low-hi)


def support(models):
    # Conservative world-axis bounds. Include all moving lid vertices and check underside.
    for layout in ("loose","strip"):
        items=station(models,layout)
        extents=[]
        for it in items:
            v=[it.hit.vertices,it.plate.vertices]
            if it.stock:
                v.append(it.art.reshape(-1,3))
                assert gaps(it.art,it.plate.vertices).max()>.01, it.key
            points=np.concatenate(v)
            margin=min(np.min([1.31,1.025]-np.abs(points[:,::2])),1.)
            assert points[:,1].min()>=.895 and margin>=.025,(it.key,margin,points[:,1].min())
            extents.append((it.key,points))
        spacing=min((gaps(av,bv).max(),a,b) for (a,av),(b,bv) in combinations(extents,2))
        assert spacing[0]>.001,(layout,spacing)
        body=models["kit"].meshes["Body"] @ TURN.T+CASE_AT
        clearances=[]
        for step in range(105):
            hit,handle,tri=lid(models,step)
            case=np.concatenate([body.reshape(-1,3),tri.reshape(-1,3),hit.vertices])
            clearances.extend((gaps(points,case).max(),key,step) for key,points in extents)
        closest=min(clearances)
        assert closest[0]>.01,(layout,closest)
        tri=sum(len(it.art) for it in items)
        meshes=sum(len(list(models[it.key].visible())) for it in items if it.stock)
        print(f"{layout:6} minimum separation {spacing[0]*1e3:.1f} mm {spacing[1:]}, "
              f"case {closest[0]*1e3:.1f} mm {closest[1:]}, {tri:,} visible tool triangles / {meshes} groups")


def case_items(models,mode):
    if mode=="away":return [],[]
    kit=models["kit"]
    hit,handle,tri=lid(models,0 if mode=="shut" else 104)
    items=[Item("lid",hit,None,handle, -NORMAL,False)]
    solids=[kit.meshes["Body"] @ TURN.T+CASE_AT,tri]
    if mode=="open":
        for j,key in enumerate(CASE_STOCK):
            at=TURN @ kit.points["Slot"+str(j)]+CASE_AT
            box=boundary("kit_"+key,at-.047*UP,(.168,.078,.17),180,True)
            items.append(Item(box.name,box,None,models[key].tri @ TURN.T+at-.083*UP,-NORMAL,True))
    return items,solids


class Cart:
    def __init__(self,models,layout,mode):
        extras,solids=case_items(models,mode)
        self.items=station(models,layout)+extras
        self.centres={}
        self.targets={}
        objects=[]
        for item in self.items:
            key=item.key
            if key=="lid":centre=item.art
            else:centre=item.focus
            self.centres[key]=centre
            self.targets[key]=item.hit
            if item.stock:objects.append((key,item.art))
            if item.plate is not None:objects.append((key,item.plate.vertices[FACES]))
        surfaces=objects+[("shell",mesh) for mesh in solids]
        vis=[mesh for _,mesh in surfaces]
        self.art=Rays(vis)
        self.ids=np.repeat(np.array([key for key,_ in surfaces]),[len(a) for a in vis])
        self.mode=mode
        self.layout=layout
        self.primitives={key:box.vertices[FACES] for key,box in self.targets.items()}

    def visible(self,starts,goals,key):
        """Aim at the nominated object. A label or tool surface both count for that item."""
        delta=goals-starts
        start=np.ascontiguousarray(starts,np.float32)
        direction=np.ascontiguousarray(unit(delta),np.float32)
        result=self.art.bvh.run(start,direction,query="INTERSECT")
        same=(result>=0)&(self.ids[result]==key)
        # The handle is part of the lid. Do not mistake the lid itself for another tool.
        if key=="lid":same|=(result>=0)&(self.ids[result]=="shell")
        return same|self.art.clear(starts,goals)

    def clear(self,starts,goals,key,limit,art=True):
        near=self.targets[key]
        d=goals-starts
        local=(starts-near.center) @ near.axes
        # Slab intersection permits off-centre aiming and rejects a ray that begins inside.
        velocity=d @ near.axes
        velocity=np.where(np.abs(velocity)<1e-9,1e-9,velocity)
        a,b=(-near.half-local)/velocity,(near.half-local)/velocity
        u=np.minimum(a,b).max(axis=1)
        v=np.maximum(a,b).min(axis=1)
        yes=(u>0)&(u<=v)&(u*norm(d)<limit)
        end=starts+d*u[:,None]-.002*unit(d)
        if art:yes &= self.visible(starts,goals,key)
        return yes & self.other[key].clear(starts,end),end

    def cast(self):
        self.other={key:Rays([v for k,v in self.primitives.items() if k!=key])
                    for key in self.targets}
        return self


def sites(unitCart,reach,axes,heights,provider):
    # Parallel batches of centre rays. Every local test will be rechecked against each scene.
    checks=[]
    for item in unitCart.items:
        if item.key=="lid" and reach=="far":continue
        if item.key.startswith("kit_") and reach=="far":continue
        key=item.key
        point=unitCart.centres[key]
        for variant,target in (("tool",point),("label",item.plate.center-item.plate.axes[:,2]*.006 if item.plate is not None else None)):
            if target is None: continue
            if key in GESTURES and unitCart.layout=="strip" and variant=="label":continue
            if variant=="label" and reach=="far":continue
            for height in heights:
                for axis in axes:
                    feet,eyes,hands=provider(item,point,height,axis)
                    group=(key,variant,height,axis)
                    goal=np.repeat(target[None],len(feet),axis=0)
                    hit_limit=1.95 if key=="lid" else 3.
                    allowed,ends=unitCart.clear(eyes,goal,key,hit_limit)
                    xr=[]
                    for h in hands:
                        fit,end=unitCart.clear(h,goal,key,min(hit_limit,2.5))
                        xr.append((h,end,fit&routes.panel_clear(eyes,h,goal)))
                    checks.append((group,feet,eyes,ends,goal,allowed,xr))
    return checks


def apron(item,point,y,axis):
    # Vary sidestep and distance independently for both approaches. 0 = nearest item edge.
    outward = item.edge if axis==0 else axis*np.array((0.,0.,1.))
    tangent = np.cross(UP,outward)
    side=np.argmax(abs(outward))
    margin=(1.31,0,1.025)[side]
    t,s=np.meshgrid([.316,.40,.53,.69,.90],np.arange(-.54,.55,.135))
    feet=(margin+t.ravel()[:,None])*outward+(s.ravel()+np.dot(tangent,point))[:,None]*tangent
    eye=feet+y*UP
    hands=list(routes.hands(eye,point))
    # Also inspect unlifted controllers. The first pair are at least 13 cm over the tray.
    lifted=[h.copy() for h in hands]
    for values in lifted:values[:,1]=np.maximum(values[:,1],1.025)
    return feet,eye,lifted+hands


def far(item,point,y,axis):
    # Actual 3.00 m sight line to model centre. A first hit on the near face is closer.
    # To compare both range limits, also put the hand pointer at 2.45 and at 3.00 m.
    radial=np.array([rotation(a)@item.edge for a in np.arange(-35,36,5)])
    def origins(height,depth):
        return point+(height-point[1])*UP+radial*np.sqrt(depth**2-(height-point[1])**2)
    eyes=origins(y,3.)
    hands=[origins(max(y-.3,1.025),depth) for depth in (2.45,3.0)]
    return eyes-y*UP,eyes,hands



def concatenate(entries):
    """Merge batches before Embree scene tests for fast, identical ray checks."""
    tags,feet,eyes,ends,goals,allowed,hands=zip(*entries)
    poses=list(zip(*hands))
    hands=[tuple(np.concatenate(a) for a in zip(*hand)) for hand in poses]
    return (tags,np.concatenate(feet),np.concatenate(eyes),np.concatenate(ends),
            np.concatenate(goals),np.concatenate(allowed),hands)


def results(local,room,offset,far=False):
    labels,feet,eyes,ends,goals,allowed,hands=local
    feet,eyes,ends,goals=[q+offset for q in (feet,eyes,ends,goals)]
    ok=np.ones(len(feet),bool)
    for box in room.boxes:ok &= ~box.blocked(feet)
    for dx,dz in ((0,0),(.2,0),(-.2,0),(0,.2),(0,-.2)):
        base=feet+(dx,.045,dz)
        ok &= room.art.clear(base,base+1.84*UP)
    def clear(a,b):
        return room.physics.clear(a,b) & room.art.clear(a,b)
    view=ok & clear(eyes,goals)
    desktop=view & allowed & clear(eyes,ends)
    reach=[]
    for wrist,end,hits in hands:
        wrist,end=wrist+offset,end+offset
        reach.append(view & hits & clear(eyes,wrist) & clear(wrist,end))
    n=len(labels)
    data=[desktop,*reach] if far else [desktop,reach[0]&reach[1],desktop&reach[0]&reach[1],desktop&reach[2]&reach[3]]
    return zip(labels,np.stack(data,axis=1).reshape(n,-1,len(data)),feet.reshape(n,-1,3))


def audit(room,origin,wing,groups,counters,reasons,aprons):
    for (mode,distance),batch in groups.items():
        for (key,feature,h,axis),valid,feet in results(batch,room,origin,distance=="far"):
            passed=valid.any(axis=0)
            is_stock=key in PLAN
            label="main" if is_stock else "lid" if key=="lid" else "case"
            category=(mode,distance,axis,label,feature)
            if category not in counters:counters[category]=np.zeros(len(passed)+1,dtype=int)
            counters[category]+=np.r_[1,passed]
            if distance=="far":
                if passed[-1]:raise AssertionError(("3m VR",key,mode))
                if not passed[:2].all():
                    reasons["far"].append((room.index,wing,mode,key,h,tuple(passed[:2].astype(int))))
                continue
            if axis:continue
            # Test the same direction aligned with the item at every stance depth.
            if is_stock and mode=="shut" and feature=="tool":
                exact=counters.setdefault(("shut","aligned"), np.zeros(6,dtype=int))
                exact+=np.r_[1,valid[20:25,2]]
            if is_stock and feature=="tool" and mode=="shut" and passed[2] and h in (1.20,1.65):
                choice=feet[valid[:,2]]
                aprons[wing,key,h]={tuple(np.round(p,5)) for p in choice}
            if not passed[2]:
                reasons[label].append((room.index,wing,mode,key,feature,h,tuple(passed[:2].astype(int))))
            if is_stock and not passed[3]:
                reasons["low"].append((room.index,wing,mode,key,feature,h))


def transport(room,aprons,dll):
    # Reuse the frozen room study's graph and candidate checks, with the
    # overlay pickup apertures added. Keep the original module read-only.
    add=[]
    for wing in range(2):
        for key in PLAN:
            shared=aprons[wing,key,1.2] & aprons[wing,key,1.65]
            assert shared,(room.name,wing,key)
            group=f"stock {wing} {key}"
            origin=np.asarray(CARTS[wing])
            focus=origin+np.array([PLAN[key][0],0.,PLAN[key][1]])
            # Compact sample includes an aligned point, both sides and two distances.
            pool=sorted(shared,key=lambda p:(norm(focus-p),p))
            for i in {0,len(pool)//3,2*len(pool)//3,len(pool)-1}:
                add.append((pool[i],group))
    base=routes.candidates
    def merge(world):
        xyz,labels=base(world)
        return np.concatenate([xyz,np.array([p for p,label in add])]),labels+[{label} for p,label in add]
    routes.candidates=merge
    try:
        feet,groups,_=routes.clearance(room,dll)
    finally:
        routes.candidates=base
    _,graph=routes.adjacency(room,feet)
    outward,_=routes.bfs(graph)
    inward,_=routes.bfs(graph.T.tocsr())
    ready=np.isfinite(outward+inward)
    actionable=[]
    transfer=[]
    for wing in range(2):
        for key in PLAN:
            dest=[d for d in groups[f"stock {wing} {key}"] if ready[d]]
            assert dest,(room.name,wing,key)
            actionable.append(int(min(outward[dest])))
            required=routes.CASES[room.index][2].split()
            if key not in required:continue
            kind="rear" if key in ("backblows","thrusts") else "patient"
            costs=routes.dijkstra(graph,directed=True,indices=dest,unweighted=True,min_only=True)
            for j in (range(1,7) if not wing else (7,8)):
                candidates=[d for d in groups[f"{kind} {j}"] if ready[d]]
                hops=min(costs[d] for d in candidates)
                assert np.isfinite(hops),(key,j,wing)
                transfer.append(int(hops))
    print(" ",room.name,"routes",len(actionable),"spawn to stock max hops",max(actionable),
          "local deliveries",len(transfer),"max hops",max(transfer))


def motion(scene,base):
    # Distance from the patient centre to a cart pickup pivot, prior to
    # deducting reach or introducing detours. This is a geometry comparison.
    out=[]
    for key in routes.CASES[scene.index][2].split():
        if key not in PLAN:continue
        x,z,_=PLAN[key]
        for mark,(px,pz) in enumerate(scene.marks):
            origin=CARTS[int(mark>=6)]
            before=norm((origin+base[key])[::2]-(px,pz))
            after=norm((origin+(x,0,z))[::2]-(px,pz))
            out.append((key,before,after,mark+1))
    return out


def run(dll,detail):
    check_source()
    inputs=scenes()
    models={key:Model.load(key) for key in [*PLAN,"kit"]}
    support(models)
    metrics=Counter()
    groups={}
    for mode in ("shut","open","away"):
        cart=Cart(models,"strip",mode).cast()
        axes=(0,-1,1) if mode=="shut" else (0,)
        groups[mode,"near"]=concatenate(sites(cart,"near",axes,HEIGHTS,apron))
        if mode=="shut":groups[mode,"far"]=concatenate(sites(cart,"far",(0,),HEIGHTS,far))
    totals={}
    reasons=defaultdict(list)
    for j,scene in enumerate(inputs[1:6]):
        base=check_scene(scene,j)
        room=Room(j,inputs)
        # Exclude only retired stock. The case lid and its slots are checked
        # locally against physical triangles. Keep all other scene obstacles.
        room.boxes=[b for b in room.boxes if b.name!="Tool body"]
        room.physics=Rays([b.vertices[FACES] for b in room.boxes if not b.trigger])
        aprons={}
        for wing,offset in enumerate(CARTS):
            audit(room,offset,wing,groups,totals,reasons,aprons)
        if dll:transport(room,aprons,dll)
        extent=motion(room,base)
        if detail:
            for key in sorted(set(row[0] for row in extent)):
                values=[row for row in extent if row[0]==key]
                print(f"  {key:10s} max original {max(row[1] for row in values):.2f}, proposed {max(row[2] for row in values):.2f}")
        metrics["rooms"]+=1
        metrics["old slots"]+=2*len(base)
        metrics["new slots"]+=2*len(PLAN)
    print(dict(metrics))
    print("mode, distance, approach (0 = assigned), group, aim | total desktop dual raised both+desktop both low")
    print("  aligned = total / .316 / .40 / .53 / .69 / .90 m from the edge")
    print("  far = total desktop-3m VR-2.45m VR-3m")
    for key,values in totals.items():print(" ",key,*values.tolist())
    for k,v in reasons.items():
        print(k,len(v),"by eye height",dict(Counter(round(row[4 if k=="far" else 5],2) for row in v)))
        if detail:print(" samples",v[:8])
    assert not reasons["main"] and not reasons["lid"],"Check near access"
    assert not reasons["far"],"Check the long-range proxy or geometry before release"


if __name__=="__main__":
    p=ArgumentParser(description=__doc__)
    p.add_argument("--routes",action="store_true")
    p.add_argument("--detail",action="store_true")
    a=p.parse_args()
    if not __debug__:sys.exit("Run without -O to enable geometry and source checks")
    with TemporaryDirectory(dir=HERE) as work:
        run(routes.compile_policy(work) if a.routes else None,a.detail)
