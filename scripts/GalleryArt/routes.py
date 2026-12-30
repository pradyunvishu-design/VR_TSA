"""Measured free space for the two optional display fixtures and unobtrusive gallery visitors."""
import numpy as np
from survey import Survey,along,barrier,rotation,vec

# World-space footprint centres. A yawed local -Z is the side facing arriving players.
WEST=(-5.325,0,-1.462)
EAST=(5.325,0,-1.462)
YAW=44
# These conservative boxes reserve space for the separate interaction layer.
FIXTURES=(barrier("Training progress",WEST,2.72,.96,-YAW),barrier("Equipment case",EAST,2.72,.96,YAW))

VISITORS={
    "West": ((-8.07,-1.692),(-8.51,1.841),(-8.123,4.801),(-8.64,6.4)),
    "East": ((8.753,-2.157),(8.551,1.012),(7.791,4.827)),
    "Pair A": ((4.461,6.66),),
    "Pair B": ((4.784,5.612),),
    "Seated": ((.0,7.4),)
}


def xyz(xz):
    return vec((xz[0],0,xz[1]))


def samples(chain):
    if len(chain)==1: return vec([xyz(chain[0])])
    return np.concatenate([along(xyz(a),xyz(b)) for a,b in zip(chain,chain[1:])])


def routes(site):
    for idx,gate in enumerate(site.exhibits):
        side=-1 if idx<2 else 1
        # Walk between the kiosk and the tree, then hold a consistent radius in the gallery.
        path=[(0,-7),(1.507*side,-3.771),(2.617*side,-1.355),(4.232*side,.586),
              (5.442*side,2.501),(6.119*side,4.988)]
        if idx in (1,2,3): path.extend(((5.646*side,7.184),(4.391*side,9.36)))
        if idx==2: path.extend(((2.121,10.045),(0,10.701)))
        path.append(tuple(gate.at((0,0,-2.446))[[0,2]]))
        yield gate.name,samples(path)
    for label,side,anchor in (("Progress",-1,WEST),("Equipment",1,EAST)):
        for i in (-1,0,1):
            endpoint=vec(anchor)+rotation(YAW*side)@vec((.803*i,0,-1.219))
            yield label+" "+str(i),along((0,0,-7),endpoint)
    for name,path in VISITORS.items():
        if name!="Seated": yield "Visitor "+name,samples(path)


def check(site):
    import re
    from survey import ASSETS, SOURCE, SITE, read_scene
    root = next(f for f in read_scene(SOURCE) if f.path == SITE)
    assert np.linalg.norm(root.center) < .00001 and np.allclose(root.basis,np.eye(3))
    code = (ASSETS/"Scripts/Gallery/GalleryVisits.cs").read_text()
    lane = re.findall(r"new GalleryPoint\(([-.\d]+)f,([-.\d]+)f\)",code)
    measured = [point for path in VISITORS.values() for point in path]
    assert np.allclose(np.array(lane,dtype=float),measured), "In-game guest waypoints differ from survey"
    print("Clearance to serialized floor obstacles, live trigger volumes and two optional display footprints")
    for name,points in routes(site):
        nearest,label=site.nearest(points,FIXTURES)
        print(f"{name:32} {nearest:.3f} m from {label}")
        assert nearest>=site.radius+.10
    visitors=[samples(route) for route in VISITORS.values()]
    # A visitor and a player could both have a clear route but meet at its end.
    # Retain one metre of centre-line separation along the measured approaches.
    approaches = [p for label,p in routes(site) if not label.startswith("Visitor ")]
    checks = [np.linalg.norm(a[:,None]-v[None,:],axis=2).min() for v in visitors for a in approaches]
    print(f"{len(checks)} player/guest path pairs • minimum separation {min(checks):.3f} m")
    assert min(checks) > 1.0
    for i,left in enumerate(visitors):
        for right in visitors[i+1:]:
            assert np.linalg.norm(left[:,None]-right[None,:],axis=2).min()>1
    # Every portal must be directly approachable after this point.
    for gate in site.exhibits:
        chain=along(gate.at((0,0,-2.446)),gate.at((0,0,-.922)))
        nearest,label=site.nearest(chain,FIXTURES,triggers=False)
        assert nearest>=site.radius+.10, (gate.name,nearest,label)


if __name__=="__main__":
    check(Survey())
