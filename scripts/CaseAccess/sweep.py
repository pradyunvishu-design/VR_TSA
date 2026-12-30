"""Check the actual lid, shelf inserts, dividers, six tools and pick volumes."""
from itertools import combinations
from sight import (np, Model, CASE_STOCK, TURN, CASE_AT, FRONT, BACK, ANGLE, WIDTH,
                   DEPTH, FACES, UP, Box, boundary, case_items, tilt, lid)
from mathutils.bvhtree import BVHTree

def bvh(verts):
    vertices=verts.reshape(-1,3)
    ids=np.arange(len(vertices)).reshape(-1,3)
    return BVHTree.FromPolygons(vertices.tolist(),ids.tolist(),all_triangles=True)

def easing(degrees,start=.38,end=.96):
    f=min(1,max(0,(degrees/104-start)/(end-start)))
    return f*f*(3-2*f)

def sweep(models,start,end):
    kit=models["kit"]
    body=bvh(kit.meshes["Body"]@TURN.T+CASE_AT)
    failures=[]
    oldpose=case_items(models,"open")[0][1:]
    # A lift must stay connected to the authored deck and seat its tool.
    for item in oldpose:
        seat=item.hit.center-.036*UP
        below=body.ray_cast(seat+UP*.044,-UP,.055)[0]
        assert below is not None and abs(seat[1]-below.y)<.0001,item.key
        assert abs(item.art.reshape(-1,3)[:,1].min()-seat[1])<.0002,item.key
    for degree in range(105):
        p=easing(degree,start,end)
        _,_,lidmesh=lid(models,degree)
        moving=bvh(lidmesh)
        groups=[]
        for j,item in enumerate(oldpose):
            key=CASE_STOCK[j]
            seat=item.hit.center-.036*UP
            r=TURN@tilt(-ANGLE*p if j>=3 else 0.)
            rise=p*(FRONT if j<3 else BACK)
            pos=seat+rise*UP
            v=models[key].tri@r.T+pos
            elements=[v]
            if p>0:
                height=rise-.003*p
                stem=boundary("stem",seat+UP*height*.5,(.127,height,.018),180,False)
                top=Box("shelf",pos-r@UP*.003*p,np.array([WIDTH,.006*p,DEPTH])*.5,r)
                elements.extend((stem.vertices[FACES],top.vertices[FACES]))
            group=bvh(np.concatenate(elements))
            groups.append(group)
            if group.overlap(moving):failures.append((degree,key,"lid"))
            # Ignore contact with the seat by adding 0.1 mm to the deck test only.
            if body.overlap(bvh(np.concatenate(elements)+UP*.0001)):failures.append((degree,key,"deck"))
        for a,b in combinations(range(6),2):
            if groups[a].overlap(groups[b]):failures.append((degree,CASE_STOCK[a],CASE_STOCK[b]))
    print(f"Hinge sweep • {round(start*100)}–{round(end*100)}% raise window, 105 angles, {len(failures)} conflicts")
    if failures:print(failures[:3],failures[-3:])
    return failures


if __name__=="__main__":
    if not __debug__:raise SystemExit("Remove -O before testing")
    models={k:Model.load(k) for k in [*CASE_STOCK,"kit"]}
    assert not sweep(models,.38,.96)
