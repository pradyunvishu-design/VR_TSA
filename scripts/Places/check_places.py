"""Check the authored geometry in isolation and catch route regressions before opening the Editor.

These tests sample original walk routes from source plus a conservative floor grid. They cannot
test CharacterController stepping, the XR interaction raycast, user input, or real device timing.
"""
from collections import deque
import argparse
import importlib
import re
import numpy as np
from PIL import Image

from baker import tracer
from geometry import ASSETS, TMP, OUT, vec, rotation, Y, ZERO
from printwork import prepare_fonts

VENUES = ("switchback","relay","parcel")
NUMBER = r"[-+]?(?:\d+(?:\.\d*)?|\.\d+)"
PAIR = rf"\(\s*({NUMBER})f?\s*,\s*({NUMBER})f?\s*\)"
SEATS = (ASSETS/"Scripts/Places/VenueSeats.cs").read_text()


def points(text, token):
    return [vec((float(x), 0, float(z))) for x,z in re.findall(token+PAIR, text)]


def patient_marks(index):
    source = (ASSETS/"Scripts/PracticeRoom.Patients.cs").read_text()
    rows = [line for line in source.splitlines() if line.count("new(")==6]
    marks = points(rows[index], "new")
    assert len(marks)==6
    marks += [vec((-3,0,-15)), vec((3,0,-21))]
    return marks


def paths(index):
    crowd = (ASSETS/"Scripts/ScenarioRoutine.Crowd.cs").read_text()
    routes=[]
    for text in crowd.splitlines():
        if re.search(r"Add\(\d+,\s*Floor\(", text):
            path = points(text,"Floor")
            if len(path)==2:
                routes.append(path)
    assert len(routes)>=7, "Review changes to the crowd route definitions"
    routine = (ASSETS/"Scripts/ScenarioRoutine.cs").read_text()
    pattern = r"case "+str(index)+r":" if index < 4 else r"default:"
    segments = [text.split("break;")[0] for text in re.split(pattern,routine)[1:]]
    for segment in segments:
        chain = points(segment, "Floor")
        if len(chain)==7:
            routes.extend((chain[:3],chain[3:5],chain[5:7]))
        elif len(chain)==3:
            routes.append(chain)
    routes.append([(-6.60,0,-13.40),(-7.14,0,-16.17),(-5,0,-16.17),(-5,0,-15),(-3,0,-15)])
    routes.append([(-5,0,-16.17),(-5,0,-21),(3,0,-21)])
    assert len(routes)>=13, "Review changes to the errand routes"
    return routes


def hits(scene, origins, direction=Y):
    return scene.run(np.ascontiguousarray(origins), np.ascontiguousarray(np.broadcast_to(direction, origins.shape)),
                     query="INTERSECT", output=1)


def sample_clearance(d, index):
    tri, links = d.triangles()
    env = tracer(tri)
    angles = np.linspace(0, np.pi*2, 16, endpoint=False)
    disc = vec([[0,0,0]]+[[r*np.cos(a),0,r*np.sin(a)] for r in (.115,.22) for a in angles])
    def open_cells(feet):
        origins=(feet[:,None,:]+disc[None,:,:]+Y*.09).reshape(-1,3)
        result=hits(env,origins)
        blocked = (result["tfar"]<1.67).reshape(len(feet),-1)
        return ~blocked.any(axis=1), result
    marks = patient_marks(index)
    samples=[vec(marks)]
    for road in paths(index):
        for a,b in zip(road,road[1:]):
            n = int(np.linalg.norm(vec(b)-vec(a))/.075)+2
            samples.append(vec(np.linspace(a,b,n)))
    probes = np.concatenate(samples)
    ok,result = open_cells(probes)
    if not np.all(ok):
        i = np.flatnonzero(~ok)[0]
        hit = np.argmin(result["tfar"][i*len(disc):(i+1)*len(disc)]) + i*len(disc)
        piece = links[result["primID"][hit]][0].piece
        raise AssertionError(f"Artist geometry blocks a walking lane at {probes[i]} in {piece}")
    # Reuse the same half-metre spacing and extent as EnvironmentRouteChecks.cs.
    cells = [(x,z) for x in range(-19,20) for z in range(-52,18)]
    feet = vec([(x*.5,0,z*.5) for x,z in cells])
    allowed, _ = open_cells(feet)
    clear = {cell for cell, free in zip(cells,allowed) if free}
    todo = deque([(10,-48)])
    seen = set()
    while todo:
        cell=todo.popleft()
        if cell in seen or cell not in clear:
            continue
        seen.add(cell)
        x,z=cell
        todo.extend(((x+1,z),(x-1,z),(x,z+1),(x,z-1)))
    zone = sum(z<-22 for _,z in seen)*.25
    assert zone >= 140, f"South concourse connectivity lost: {zone}"
    reachable = vec([(x*.5,0,z*.5) for x,z in seen])
    for site in marks + [vec((8,0,-5)),vec((-5.35,0,-3.35)),vec((-2.95,0,-18))]:
        nearest = np.linalg.norm(reachable-site, axis=1).min()
        assert nearest < (1.35 if site[0] > 0 else 1.70), f"No approach at {site}: {nearest}"
    print(f"  {len(marks)} patient marks, {len(probes)} clearance probes, ~{zone:.1f} m² south grid")

    lines = SEATS.split("case "+str(index)+":")[1].split("};")[0]
    entries = re.findall(r"Seat\(([^\)]+)\)",lines)
    assert 2<=len(entries)<=4
    for seat in entries:
        values = [float(s.strip().rstrip("f")) for s in seat.split(",")[:5]]
        origin = vec(values[:3])
        assert np.linalg.norm(origin[[0,2]]-vec(values[3:])) > .1
        ray = hits(env, (origin+Y*.10).reshape(1,3),-Y)
        gap = abs(float(ray["tfar"][0])-.10)
        assert gap < .005, f"Seat mark at {origin} misses its surface by {gap:.3f} m"
        assert hits(env,(origin+Y*.02).reshape(1,3))["tfar"][0] > .80, f"Seat obstructed at {origin}"
    print(f"  {len(entries)} manifest seats aligned within 5 mm, seated headroom clear")

    if index in (0,1):
        origin = vec([float(n) for n in re.findall(NUMBER, SEATS.split("PramMattress = new Vector3(")[1].split(")")[0])])
        yaw = float(SEATS.split("PramYaw = ")[1].split("f;")[0])
        pad = vec([[x,.003,z] for x in np.linspace(-.20,.20,9) for z in np.linspace(-.405,.405,15)])
        pts = origin+pad@rotation(yaw).T
        below = hits(env,pts,-Y)["tfar"]
        assert np.all(np.abs(below-.003)<.002), "Check mattress dimensions and height"
        above = hits(env,pts)["tfar"]
        assert np.all(above>.241), f"Check hood height over infant: {above.min():.3f} m"
        print(f"  {len(pts)} mattress probes, .40 × .81 m pad, .24 m unobstructed vertical space")


def belt_clearance(design):
    """Check every carton width against frames and reader, plus its hidden wrap point."""
    runtime = (ASSETS/"Scripts/Places/VenueMotion.cs").read_text()
    pieces = {}
    for face in design.faces:
        if face.piece.startswith("Loop "):
            pieces.setdefault(face.piece,[]).append(face.pts)
    tri,links = design.triangles()
    static = np.fromiter((not face.piece.startswith("Loop ") for face,_ in links),bool)
    scene=tracer(tri[static])
    total=0
    for belt,axis,visible in (("Bridge",0,(-9.435,9.435)), ("East",2,(-22.341,-10.481))):
        specs=re.search(r"Belt\("+belt.lower()+rf", Vector3\.\w+, ({NUMBER})f, ({NUMBER})f, ({NUMBER})f\);",runtime)
        assert specs, f"Update {belt} path check to match VenueMotion"
        spacing,start,speed=map(float,specs.groups())
        count=int(re.search(belt.lower()+r" = new MovingPart\[(\d+)\]",runtime).group(1))
        assert speed>0 and count==sum(key.startswith("Loop "+belt+" ") for key in pieces)
        centers=[]
        for i in range(count):
            pts=np.vstack(pieces["Loop "+belt+" "+str(i)])
            low,high=pts.min(axis=0),pts.max(axis=0)
            # The paper label and tape can bias the centre by up to 4 mm.
            center=(low[axis]+high[axis])*.5
            reach=(high[axis]-low[axis])*.5+.005
            centers.append(center)
            base=center-(start+spacing*i)
            assert base+reach<visible[0] and base+count*spacing-reach>visible[1], (i,base,reach,visible)
            assert reach*2<spacing
            # Sweep a cross-section just above the belt, stopping at both rubber seals.
            side=2-axis
            probes=[]
            for h in np.linspace(low[1]+.007,high[1]+.008,10):
                for w in np.linspace(low[side]-.009,high[side]+.009,13):
                    p=[0,h,0]
                    p[axis]=visible[0]
                    p[side]=w
                    probes.append(p)
            rays=hits(scene,vec(probes),np.eye(3,dtype=np.float32)[axis])
            if not np.all(rays["tfar"]>=visible[1]-visible[0]):
                hit=np.argmin(rays["tfar"])
                face=links[np.flatnonzero(static)[rays["primID"][hit]]][0]
                raise AssertionError(f"{belt} sweep hits {face.piece} near {face.pts.mean(axis=0)}")
            total+=len(probes)
        assert np.max(np.abs(np.diff(centers)-spacing)) < .005
    print(f"  {total} conveyor clearance sweeps, {len(pieces)} cartons, hidden wrap points pass")


def asset_check(design,directory):
    import bpy
    model = directory/(design.name+".fbx")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(model))
    objects = bpy.data.objects
    assert not any(o.type not in {"EMPTY","MESH"} or o.name.startswith("Proxy ") for o in objects)
    for label, mark in zip(("Origin","East","Sky","North"),((0,0,0),(-1,0,0),(0,0,1),(0,-1,0))):
        assert np.allclose(objects["Survey "+label].location, mark, atol=.0001)
    source = {}
    for face in design.faces:
        if face.piece.startswith("Proxy "):
            continue
        source.setdefault(face.piece,[]).append(face)
    assert set(source)=={o.name for o in objects if o.type=="MESH"}
    tris=0
    for label, pieces in source.items():
        obj=objects[label]
        mesh=obj.data
        assert mesh.uv_layers.keys()==["Finish","Irradiance"], label
        assert mesh.color_attributes.keys()==["Tint"], label
        expected = np.concatenate([f.pts for f in pieces])
        bounds = vec(obj.bound_box)[:,[0,2,1]] * vec((-1,1,-1))
        assert np.allclose(bounds.min(axis=0),expected.min(axis=0),atol=.0001), label
        assert np.allclose(bounds.max(axis=0),expected.max(axis=0),atol=.0001), label
        assert len(mesh.polygons)==sum(len(f.pts)-2 for f in pieces)
        tint=mesh.color_attributes["Tint"]
        data=np.empty(len(tint.data)*4,np.float32)
        tint.data.foreach_get("color_srgb",data)
        kinds=set(np.rint(data.reshape(-1,4)[:,3]*16).astype(int))
        assert kinds=={f.finish for f in pieces}, (label,kinds)
        tris += len(mesh.polygons)
    for file in ("Surface Grain",design.name+" Print",design.name+" Bounce"):
        texture=directory/(file+".png")
        with Image.open(texture) as img:
            img.verify()
    print(f"  Blender reimport: {len(source)} meshes, {tris:,} triangles, axes, bounds, finish IDs, UVs and textures pass")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("venue", choices=VENUES)
    parser.add_argument("--scratch",action="store_true")
    parser.add_argument("--geometry-only",action="store_true")
    args=parser.parse_args()
    prepare_fonts()
    design,_=importlib.import_module(args.venue).create()
    print(design.name)
    sample_clearance(design, VENUES.index(args.venue))
    if args.venue=="parcel":
        belt_clearance(design)
    if not args.geometry_only:
        asset_check(design,TMP if args.scratch else OUT)
