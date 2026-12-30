"""Offline checks on both actual reimports. Rays stay in Unity metres."""
from argparse import ArgumentParser
from collections import Counter
import numpy as np
from scipy.spatial import cKDTree
from waypoints import (WORK, PACK, DOOR, CART, LEDGES, LOG, CHART, targets)
from layout import Scene
from reimport import assemble, unit
from comparison import additions
from audit import Rays


def common_faces(a,b):
    # 3D separating axes in their common plane, requiring overlap deeper than 0.1 mm on every edge.
    normal = unit(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]))
    sides = np.concatenate([np.roll(v,1,axis=1)-v for v in (a,b)],axis=1)
    axes = unit(np.cross(sides,normal[:,None,:]))
    s = a @ axes.transpose(0,2,1)
    t = b @ axes.transpose(0,2,1)
    return np.all(np.minimum(s.max(1),t.max(1))-np.maximum(s.min(1),t.min(1))>.0001,axis=1)


def planar(trim,others):
    """Test same-facing coplanar surfaces, including the trim against itself."""
    lo,hi=trim.bounds
    near = [p for p in others if p is not trim and np.all(p.bounds[0]<hi+.003)
            and np.all(p.bounds[1]>lo-.003)]
    all_items=[trim]+near
    triangles=np.concatenate([p.data[:,:,:3] for p in all_items]).astype("d")
    label=np.repeat(np.arange(len(all_items)),[len(p.data) for p in all_items])
    valid=np.all(triangles.min(1)<=hi+.003,1)&np.all(triangles.max(1)>=lo-.003,1)
    tri=triangles[valid]
    normals=unit(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]))
    planes=np.concatenate([normals, ((tri[:,0]-lo)*normals).sum(1,keepdims=True)],1)
    a,b=[],[]
    n=len(trim.data)
    for x,row in enumerate(cKDTree(planes).query_ball_point(planes[:n],.00017)):
        for y in row:
            if y>x:
                a.append(x)
                b.append(y)
    if not a:
        return []
    a,b=map(np.array,(a,b))
    ok=common_faces(tri[a],tri[b])
    return [(i, label[valid][j], all_items[label[valid][j]].label, tri[i],tri[j]) for i,j in zip(a[ok],b[ok])]


def rect(x,y,z,w,h):
    u,v=np.meshgrid(np.linspace(-.4,.4,9),np.linspace(-.42,.42,5))
    return np.stack([x+w*u,y+h*v,z+u*0],2).reshape(-1,3)


def exposure(scene,base,extra):
    nominal = Rays(base)
    after = Rays(base+extra)
    total,remaining,legible = 0,0,0
    positions=list(targets(scene))
    for code,center in positions[:3]:
        door=code==DOOR
        if door:
            eye = center + (-1.38,0,2.65)
            rear = center + rect(0,1.615,.091,1.502,1.156)
            front = scene.find("Return label").center + rect(0,0,0,1.406,.758)
        else:
            eye = center + (.14,0,2.53)
            rear = center + rect(0,.631,1.011,1.343,.224)
            front = center + rect(0,.65,-1.02,1.308,.18)
        for height in (1.18,1.65):
            at=eye+(0,height,0)
            blocked,which=after.test(at,rear)
            assert blocked==0,(code,center,height,which)
            legible+=len(rear)
            at[2]=2*center[2]-at[2]
            old=nominal.test(at,front)[0]
            new=after.test(at,front)[0]
            assert old==new==0,(code,center,height,old,new)
            total+=len(front)
    for item in base:
        if item.mode!="ink":
            continue
        if item.label.endswith("Equipment label"):
            origin=item.points.mean(0)+(0,.77,-.62)
        elif item.label.endswith("RIDGE LOOP") or item.label.endswith("TRAIL REGISTER"):
            origin=item.points.mean(0)+(0,.21,-1.45)
        else:
            continue
        target = np.vstack([item.points, item.points.mean(0)])
        a=nominal.test(origin,target)
        b=after.test(origin,target)
        assert a[0]==b[0],(item.label,a,b)
        remaining+=len(target)
    print(f"{scene.name} • {legible} clear rear / {total} clear front / {remaining} surrounding label probes unchanged")


def envelope(scene, trim):
    for piece,(code,origin) in zip(trim,targets(scene)):
        lo,hi=piece.bounds-origin
        if code==DOOR:
            limit=(.90,2.60,.109)
        elif code==CART:
            limit=(1.322,.869,1.035)
        elif code in LEDGES:
            limit=(.3441,.917,.6641)
        elif code==CHART:
            limit=(.794,1.899,.340)
            assert hi[2]<.181
        elif code==LOG:
            limit=(.418,1.323,.278)
            assert hi[2]<.204
        assert (np.maximum(hi,-lo)<=limit).all() and lo[1]>=-.0001,(piece.label,lo,hi)
    assert len(trim)==(6 if scene.index==4 else 4)


def validate(i,folder,probe=False):
    scene=Scene(i)
    base=list(assemble(scene))
    trim=list(additions(scene,folder))
    envelope(scene,trim)
    exposure(scene,base,trim)
    print(" Submitted trim",len(trim),"groups",sum(len(x.data) for x in trim),"triangles")
    for item in trim:
        conflicts=planar(item,base+trim)
        if conflicts:
            print(" Overlap", item.label, len(conflicts), Counter(x[2] for x in conflicts))
            for a,_,name,one,two in conflicts[:4]:
                print(a, name, np.round(one.mean(0),5),np.round(two.mean(0),5),np.round(unit(np.cross(one[1]-one[0],one[2]-one[0])),3))
            if not probe:
                raise AssertionError(item.label+" needs coplanar clearance")
    return trim


if __name__=="__main__":
    args=ArgumentParser(description=__doc__)
    args.add_argument("--installed",action="store_true")
    args.add_argument("--probe",action="store_true")
    args.add_argument("--rooms",nargs="+",type=int,default=range(5))
    opt=args.parse_args()
    for i in opt.rooms:
        validate(i,PACK if opt.installed else WORK,opt.probe)
