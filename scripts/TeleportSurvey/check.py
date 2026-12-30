"""Sample directed routes using actual venue geometry and the production landing policy.

Run from the project root in the existing places artist environment with -B.
Use --paths to print short paths in world XZ metres. This does not run Unity.
"""
from __future__ import annotations

from argparse import ArgumentParser
from collections import defaultdict
from tempfile import TemporaryDirectory

import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import breadth_first_order, dijkstra

from world import (UP, SCRIPTS, Box, Room, STATIONS, CASES, compile_policy, norm,
                   read, rotation, scenes, support, unit)

HEADS = (1.20, 1.65)
SIDES = (-1, 1)
NORTH = np.array((0.,0.,1.))
RING = np.array([rotation(a) @ NORTH*.25 for a in np.arange(0,360,9)])


def source_checks():
    """Fail on drift in the dimensions emulated by this geometric survey."""
    if not __debug__:
        raise SystemExit("Survey assertions must be enabled. Remove -O.")
    required = {
        "InputReview/LandingCursor.cs": ("23.471f", ".34f", ".053f", ".056f", ".017f", ".766f",
            "Segments=40", "Range=8f", "LandingPolicy.ExhibitsClear", "room.CastStage.Actors",
            "point+hit.normal*PreviewLift(point)", "centre+=normal*PreviewLift(centre)"),
        "InputReview/LandingHold.cs": ("Radius=.13f",),
        "SpatialPanel.cs": ("27f,Vector3.up", "1.85f", ".04f", ".00114f,1000,height", "876", "landingPreview"),
        "LobbyConnections.cs": ("newVector3(0,1.2f,-0.8f)", "newVector3(3,2.4f,2)"),
        "Gallery/GalleryStations.cs": ("5.325f,44f", "-5.325f,-44f", "0,-1.462f"),
        "FieldKit/ResponseKit.cs": ("-.025f,.075f", ".43f,.099f,.208f", "1.95f"),
        "FieldKit/TreatmentManager.Kits.cs": (".85f,.5f*top.localScale.y+.002f,.65f", "where,180f"),
    }
    for path, terms in required.items():
        compact = "".join(read(SCRIPTS / path).split())
        for term in terms:
            assert term in compact, f"Review {path} before reusing the survey assumption {term}"


def lift(room,points):
    if room.index==2:
        return .053
    if room.index==4:
        return np.where(np.abs(points[:,2]+23.471)<.34,.056,.017)[:,None]
    return .017


def workstations(room):
    """Add grabbable kit handle, taking positions from ResponseKit and InstrumentArt."""
    if room.index < 0:
        _, anchor, yaw, _ = STATIONS[1]
        turns = rotation(yaw)
        mounts = [("demo", turns @ (-.165,.882,-.138)+anchor, turns)]
    else:
        mounts = [("north" if z > -10 else "south", np.array([x+.85,y,z+.65]), rotation(180))
                  for x,y,z in room.carts]
    for label, origin, turns in mounts:
        name = label+" lid"
        room.targets[name] = Box(name, origin + turns @ (0., .164-.025, -.167+.075),
                                 np.array([.43,.099,.208])*.5,turns,True)
    if room.index < 0:
        # Aim at the UI centre, slightly in front of the unselectable physical display.
        for name, delta in zip(("ProgressConsole","EquipmentCounter"),
                               ((0.,1.470,-.328),(.780,1.229,.242))):
            _, anchor, yaw, _ = next(s for s in STATIONS if s[0]==name)
            turns = rotation(yaw)
            room.targets[name] = Box(name, turns @ delta + anchor, np.array([.01,.01,.004]),turns,True)


def candidates(room):
    points = {}
    def add(x,z, label=None):
        _, h = room.floor(x,z)
        slot = points.setdefault((round(x,6),h,round(z,6)),set())
        if label:
            slot.add(label)
    add(*room.spawn[[0,2]], "start")
    if room.index < 0:
        for x in np.arange(-12.,12.1,1.5):
            for z in np.arange(-8.,16.1,1.5):
                if 3.25 <= np.hypot(x,z-4) <= 12.2:
                    add(x,z)
        for box in room.targets.values():
            for offset in (-.6,0.,.6):
                for depth in (1.25,1.75,2.25,2.75):
                    x,_,z = box.center + box.axes @ (offset,0.,-depth)
                    add(x,z)
    else:
        for x in np.arange(-8.,8.1,1.5):
            for z in np.arange(-24.,9.1,1.5):
                add(x,z)
        for j,(x,z) in enumerate(room.marks):
            for distance in (.85,1.12,1.4):
                for angle in (-45,-25,0,25,45):
                    dx,_,dz = rotation(angle) @ (NORTH * distance)
                    add(x+dx,z-dz, f"patient {j+1}")
                    # Overlap of the two stance tests. Allows one landing before either action.
                    if room.index==1 and angle:
                        add(x+dx,z+dz, f"rear {j+1}")
        for x,_,z in room.carts:
            for side in SIDES:
                for depth in (1.53,2.03):
                    for across in (-.85,0,.85):
                        add(x+across,z+side*depth)
                        add(x+side*(depth+.3),z+across)
        portal = room.targets["return"].center
        for side in SIDES:
            add(portal[0],portal[2]+side*1.6)
        add(*(room.spawn+rotation(6)@NORTH*6)[[0,2]],"preview")
        if room.index==4:
            # Resolve both sides of the raised refuge threshold between the jambs.
            for x in (-5.7,-5.,-4.3):
                for z in (.25,.65,1.85,2.35):
                    add(x,z)
            for x in (-6.,-5.,-4.):
                for z in (2.,3.,4.,5.):
                    add(x,z,"deck")
    return np.array(list(points.keys())),list(points.values())


def clearance(room,dll):
    feet,labels = candidates(room)
    valid = support(dll, room, feet)
    for box in room.boxes:
        valid &= ~box.blocked(feet)
    if room.index==4:
        # Reserve both sides of a step so none of the support spokes hang over a lip.
        depth = np.max(np.abs(feet[:,[0,2]]-(-5.,4.02))-(2.55,2.93), axis=1)
        valid &= np.abs(depth)>.29
    # Reject visually occupied approach columns. The star is a finite sample only.
    for dx,dz in ((0,0),(.2,0),(-.2,0),(0,.2),(0,-.2)):
        base = feet+(dx, .045, dz)
        valid &= room.art.clear(base,base+1.84*UP)
    assert valid[0],f"{room.name} spawn blocked in approach envelope"
    groups = defaultdict(list)
    for i, parent in enumerate(np.flatnonzero(valid)):
        for label in labels[parent]:
            groups[label].append(i)
    return feet[valid], groups, len(feet)


def hands(eyes, goals):
    forward = unit((goals-eyes)*[1,0,1])
    for side in SIDES:
        yield eyes - .30 * UP + .25 * forward + side*.18*np.cross(UP,forward)


def visibility(room, starts, ends, baseline=False):
    # An edge must pass simultaneously from both hands, at both eye heights, with a clear ring.
    use = np.ones(len(starts),bool)
    shown = ends + UP * (.017 if baseline else lift(room,ends))
    forward = unit((ends-starts)*[1,0,1])
    pitch = np.radians(22.)
    look = np.cos(pitch)*forward - np.sin(pitch)*UP
    for height in HEADS:
        eye = starts + UP*height
        use &= (norm(eye-ends) <= 9.) & ((look*unit(ends-eye)).sum(axis=-1)>.766)
        use &= room.physics.clear(eye,shown)
        for hand in hands(eye, ends):
            use &= norm(hand-ends) <= 8.
            use &= room.physics.clear(eye,hand)
            use &= room.physics.clear(hand,ends+.001*UP)
    static = use.copy()
    for height in HEADS:
        eye = starts + UP*height
        use &= room.art.clear(eye,shown)
        for hand in hands(eye, ends):
            subset = np.flatnonzero(use)
            use[subset] &= room.art.clear(eye[subset],hand[subset])
        for offset in RING:
            subset = np.flatnonzero(use)
            a, b = eye[subset],shown[subset]+offset
            use[subset] &= room.art.clear(a,b) & room.physics.clear(a,b)
    return static,use


def adjacency(room,feet):
    src,dst = cKDTree(feet[:,[0,2]]).query_pairs(6.1,output_type="ndarray").T
    far = norm(feet[src]-feet[dst]) >= 1.2
    src,dst = np.r_[src[far],dst[far]],np.r_[dst[far],src[far]]
    static, clear = visibility(room,feet[src],feet[dst])
    def graph(mask):
        return csr_matrix((np.ones(mask.sum(),np.uint8),(src[mask],dst[mask])),shape=(len(feet),)*2)
    return graph(static),graph(clear)


def panel_clear(eyes, origins, targets):
    """The live nonmodal board has been recalled while looking horizontally at the target."""
    # FocusSurface intersects a plane even beyond the object. Its overlay uses ZTest Always.
    forward = unit((targets-eyes)*[1.,0.,1.]) @ rotation(27).T
    ray = targets-origins
    factor = (1.85 - np.sum((origins-eyes)*forward, axis=1))/np.maximum(1e-8,np.sum(ray*forward,axis=1))
    projected = origins + ray*factor[:,None] - eyes
    across = np.abs(np.sum(projected*np.cross(UP,forward),axis=1))
    return (factor<0) | (across>.57) | (np.abs(projected[:,1]+.04)>.49932)


def aperture(room,feet,name,box):
    # Station approach and ray tests are separate from travel. A portal trigger is
    # a selectable destination even though the volume itself cannot be landed in.
    if name.endswith(" lid"):
        reach, distance = 1.95, 1.95
    elif name in ("ProgressConsole","EquipmentCounter","return") or room.index<0:
        reach, distance = 3.5, 3.5
    else:
        reach, distance = 2.50, 2.70
    displacement = feet - box.center
    width = norm(displacement[:,[0,2]])
    candidates = (width>.72) & (width<distance)
    if name in ("ProgressConsole","EquipmentCounter") or room.index<0 or name.endswith(" lid"):
        candidates &= unit(displacement * [1,0,1]) @ box.axes[:,2] < -.65
    if name=="return":
        candidates &= displacement[:,2]<-.66
    for height in HEADS:
        eyes = feet+UP*height
        places = box.near_surface(eyes)
        candidates &= room.physics.clear(eyes,places) & room.art.clear(eyes,places)
        for hand in hands(eyes,box.center):
            hit = box.near_surface(hand)
            candidates &= norm(hit-hand)<reach
            candidates &= room.physics.clear(eyes,hand) & room.physics.clear(hand,hit)
            candidates &= room.art.clear(eyes,hand) & room.art.clear(hand,hit)
            if room.index>=0:
                candidates &= panel_clear(eyes,hand,hit)
    return np.flatnonzero(candidates)


def bfs(graph):
    order, predecessors = breadth_first_order(graph,0,directed=True,return_predecessors=True)
    distance = np.full(len(predecessors),np.inf)
    distance[0] = 0
    for i in order[1:]:
        distance[i] = distance[predecessors[i]]+1
    return distance,predecessors


def describe(points,ids):
    return " ".join(f"({points[i,0]:.2f},{points[i,2]:.2f})" for i in ids)


def overlay(room,feet,groups):
    """Prior board conflict. Test a 6 m landing 4° off its centre to avoid a reserved visitor lane."""
    assert len(groups["preview"])==1
    start, goal = feet[0], feet[groups["preview"][0]]
    toward = rotation(10) @ NORTH
    for height in HEADS:
        eye = start+height*UP
        ray = goal+RING+UP*.017-eye
        plane = ray*(1.85 / (ray @ toward))[:,None]
        assert np.max(np.abs(plane[:,1])) < .665
        assert np.max(np.abs(plane @ np.cross(UP,toward))) < .68
        assert min(unit(ray) @ (rotation(-14)@NORTH)) > .766
    _, clear = visibility(room,start[None],goal[None])
    return bool(clear[0])


def pitch_margin(feet,graph,degrees=1.):
    """Keep hops whose extrapolated floor hit drifts <=13 cm for the given flatter pitch.

    A synthetic sensitivity test, with the seated profile nearest to horizontal and hence
    the more sensitive of the two. Assumes a flat unbounded target plane for this estimate.
    """
    start,end = graph.nonzero()
    longitudinal = norm((feet[start]-feet[end])*[1,0,1])-.25
    distance = np.hypot(longitudinal,.18)
    vertical = feet[start,1]+min(HEADS)-.30-feet[end,1]
    error = vertical/np.tan(np.arctan2(vertical,distance)-np.radians(degrees))-distance
    keep = error<=.13
    return csr_matrix((np.ones(keep.sum()),(start[keep],end[keep])),shape=graph.shape)


def exhibit_tests(room,dll):
    sites = {2: ((.7,3.15),(2.4,3.43),(4.05,3.75),(-6.7,3.1),(4.74,-16.05)),
             4: ((-6.89,-.20),(4.,3.4))}
    if room.index not in sites:
        return
    probes = np.array([(x,0.,z) for x,z in sites[room.index]])
    gate = support(dll,room,probes,detail=True)
    assert (gate[:,0]==ord("x")).all() and (gate[:,1:]==ord("1")).all()
    if room.index==2:
        # The original road preview was below the raised crossing paint.
        start,end=np.array([[0.,0.,1.5]]),np.array([[1.647,0.,6.24]])
        old,visible = visibility(room,start,end,True)
        assert old[0] and not visible[0] and visibility(room,start,end)[1][0]
        assert support(dll,room,np.vstack([start,end])).all()
    else:
        # The metal threshold is visually above the old empty-floor preview.
        target = np.array([[1.,0.,-23.471]])
        high = target + UP*.18
        assert not room.art.clear(high,target+UP*.017)[0]
        assert room.art.clear(high,target+UP*lift(room,target))[0]


def deliveries(room,graph,groups,reachable):
    """Minimise travel from a valid pickup apron to each required aisle. No procedure replay."""
    if room.index<0:
        return []
    result = []
    for action in CASES[room.index][2].split():
        if action in ("epinephrine","preserve"):  # Patient pouch or fixed recovery station.
            continue
        stance = "rear" if action in ("backblows","thrusts") else "patient"
        for cart in ("north","south"):
            label = cart+" "+action
            starts = [i for i in groups[label] if reachable[i]]
            assert starts,label
            costs = dijkstra(graph,directed=True,indices=starts,unweighted=True,min_only=True)
            for j in range(1,9):
                destination = f"{stance} {j}"
                count = min(costs[i] for i in groups[destination] if reachable[i])
                assert np.isfinite(count), (label,destination)
                result.append((label,destination,int(count)))
    return result


def inspect(room,dll,verbose):
    workstations(room)
    exhibit_tests(room,dll)
    feet,groups,all_points = clearance(room,dll)
    static, graph = adjacency(room,feet)
    if room.index>=0:
        assert overlay(room,feet,groups),f"Investigate preview corridor in {room.name}"
    for name,box in room.targets.items():
        groups[name] = list(aperture(room,feet,name,box))
    labels = list(room.targets)
    if room.index>=0:
        labels += [f"patient {j+1}" for j in range(8)]
    if room.index==1:
        labels += [f"rear {j+1}" for j in range(8)]
    if room.index==4:
        labels.append("deck")
    expected = (8,19,31,25,27,26)[room.index+1]
    assert len(labels) == expected, f"Reconcile the sampled goals in {room.name}"
    distance,prev = bfs(graph)
    back,_ = bfs(graph.T.tocsr())
    shorter = pitch_margin(feet,graph)
    near,_ = bfs(shorter)
    reverse,_ = bfs(shorter.T.tocsr())
    passed,missing = [],[]
    for name in labels:
        ids = np.array(groups[name],int)
        reachable = ids[np.isfinite(distance[ids]+back[ids])]
        if not len(reachable):
            missing.append(name)
            print("  CHECK",name,"candidates",len(ids),describe(feet,ids[:2]))
            continue
        best = min(reachable, key=lambda i:(distance[i], back[i], i))
        short = ids[np.isfinite(near[ids]+reverse[ids])]
        if not len(short):
            missing.append(name+" short")
            continue
        passed.append((name,len(reachable),int(distance[best]),int(back[best]),int(min(near[short]))))
        route = [best]
        while route[-1]:
            route.append(prev[route[-1]])
        if verbose:
            label = name+" (slot)" if name.endswith(" preserve") else name
            print(f"  {label:25} approaches {len(reachable):3} hops {distance[best]:.0f}+{back[best]:.0f}",
                  describe(feet,route[::-1]))
    if not missing:
        trips = deliveries(room,graph,groups,np.isfinite(distance+back))
        if trips:
            short_trips = deliveries(room,shorter,groups,np.isfinite(near+reverse))
            assert len(trips)==len(short_trips)==(48 if room.index==0 else 80)
            print("  cart paths",len(trips),"max hops",max(t[2] for t in trips),
                  "short-hop max",max(t[2] for t in short_trips))
    if not passed:
        raise RuntimeError("No returnable goal in "+room.name)
    print(room.name," nodes",len(feet),"/",all_points," returnable",np.isfinite(distance+back).sum(),
          " edges",static.nnz,"->",graph.nnz, " goals",len(passed),"/",len(labels),
          " max hops out/back",max(v[2] for v in passed),max(v[3] for v in passed),
          " short-hop max out",max(v[4] for v in passed)," fewest approaches",min(v[1] for v in passed))
    return missing


if __name__=="__main__":
    p = ArgumentParser(description=__doc__)
    p.add_argument("--paths",action="store_true")
    p.add_argument("--room",type=int,choices=range(-1,5))
    args=p.parse_args()
    source_checks()
    with TemporaryDirectory(prefix="pulse-routes-") as temp:
        inputs = scenes()
        dll = compile_policy(temp)
        errors = {}
        for index in range(-1,5) if args.room is None else [args.room]:
            missed = inspect(Room(index,inputs),dll,args.paths)
            if missed:
                errors[index]=missed
        if errors:
            raise SystemExit(f"Review missing sampled routes {errors}")
