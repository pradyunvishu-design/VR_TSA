"""Geometry checks for the decorative housings, remapped art and protected interaction volumes."""
from collections import defaultdict
from itertools import product
import argparse
import re
import numpy as np
from PIL import Image
from stations import ASSETS,WORK,OUT,STATIONS,EQUIPMENT,exhibits,Y,vec
from geometry import Design,Z
from survey import along
from showroom import scene
from routes import check,routes
from check_gallery import TestRays,layers
from export import guid,to_blender
from printwork import prepare_fonts


def panels(key,model):
    rays=TestRays(model)
    points=np.concatenate([f.pts for f in model.faces])
    assert points[:,1].min()>=-.0002 and points[:,1].max()<=2.34
    assert np.abs(points[:,0]).max()<=1.36 and np.abs(points[:,2]).max()<=.48
    # Only the display frames project farther than the 6 mm worktop fascia. Their blockers
    # stay behind the Canvas, while the full-depth plinth protects a player standing in front.
    gaps=[]
    for center,extent in key.solids:
        delta=np.abs(points-vec(center))-.5*vec(extent)
        gaps.append(np.linalg.norm(np.maximum(0,delta),axis=1))
    distance=np.min(gaps,axis=0)
    base=key.solids[0][1]
    display=points[:,1]>base[1]+.002
    assert distance[~display].max()<=.006
    assert distance[display].max()<=.046
    assert (np.abs(points[display][:,[0,2]])<=.5*vec((base[0],base[2]))).all()

    cx,cy,cz=key.canvas
    w,h=key.size
    window=vec([(cx+x,cy+y,cz) for x,y in product(np.linspace(-w/2,w/2,21),np.linspace(-h/2,h/2,13))])
    eyes=[(x,y,z) for x,y,z in product(np.linspace(-1.05,1.05,5),(1.06,1.42,1.68,1.92),(-.812,-1.219,-2.156))]
    rays.between(key.name+" Canvas",eyes,window)
    hands=[(x,y,z) for x,y,z in product((-.98,-.479,0,.731,.98),(.953,1.276,1.624),(-.52,-.731))]
    rays.between(key.name+" controller ray",hands,window)
    # Check the entire panel faces the player and the promised 8 mm physical stand-off is consistent.
    hit=rays.scene.run(np.ascontiguousarray(window),np.tile(Z,(len(window),1)),query="INTERSECT",output=1)
    assert np.max(abs(hit["tfar"]-.008))<.0001
    assert (hit["Ng"][:,2]<0).all()
    for c,e in key.solids:
        if abs(c[1]-cy)<(h+e[1])*.5: assert c[2]-.5*e[2]>cz+.01

    # A standing player can move laterally along the front without approaching the fascia too closely.
    path=along((-1.19,0,-.812),(1.19,0,-.812),.025)
    halo=vec([(.3*np.sin(a),.043,.3*np.cos(a)) for a in np.linspace(0,2*np.pi,24,endpoint=False)])
    rays.clear(key.name+" hand range",(path[:,None]+halo[None,:]).reshape(-1,3),1.893*Y)
    print(f"{key.name}: {len(window)*len(eyes):,} sight and {len(window)*len(hands):,} controller rays, "
          f"{len(window)} recess depths, max visual overhang {distance.max():.4f} m")


def top(model):
    rays=TestRays(model)
    hand=[(x,2.16,z) for x,z in product(np.linspace(-1.14,1.14,94),np.linspace(-.410,.188,31))]
    hinge=[(x,2.16,z) for x,z in product(np.linspace(-1.14,.33,61),np.linspace(.188,.385,11))]
    high=vec(hand+hinge)
    hit=rays.scene.run(high,np.tile(-Y,(len(high),1)),query="INTERSECT",output=1)
    assert np.max(abs(hit["tfar"]-(2.16-.88)))<.0001
    assert all(rays.refs[i][0].piece=="Equipment worktop" for i in hit["primID"])
    assert (hit["Ng"][:,1]>0).all()
    # The live lid is not part of this model. Sweep a 72 x 40 cm example through a generous arc.
    theta=np.radians(np.arange(0,121,2))
    samples=vec([(-.44+x,1.022+r*np.sin(a),.057-r*np.cos(a)) for x,r,a in
                 product(np.linspace(0,.72,25),np.linspace(0,.4,15),theta)]).reshape(-1,len(theta),3)
    rays.clear("Example lid sweep",samples[:,:-1].reshape(-1,3),np.diff(samples,axis=1).reshape(-1,3))
    # With the kit absent, sight to the top and to equipment-handling positions stays open.
    eyes=[(x,y,-.854) for x,y in product((-1.01,-.517,0,.541,1.01),(1.086,1.667,1.899))]
    targets=[(x,.905,z) for x,z in product(np.linspace(-1.14,1.14,11),(-.395,-.187,.106))]
    rays.between("Equipment reach",eyes,targets)
    print(f"Bare worktop at y .880 m verified on {len(high):,} points, {samples.shape[0]*(len(theta)-1):,} sample lid segments clear")


def placement(site,placed):
    check(site)
    # TestRays accepts the standard Design triangle table. Only the two new models are occluders.
    world=Design("Exhibits",33)
    world.faces=[f for group in placed.values() for f in group]
    rays=TestRays(world)
    lanes=list(routes(site))
    lanes.extend((gate.name,along(gate.at((0,0,-2.446)),gate.at((0,0,-.922)))) for gate in site.exhibits)
    halo=vec([(.3*np.sin(a),.043,.3*np.cos(a)) for a in np.linspace(0,2*np.pi,24,endpoint=False)])
    for label,path in lanes:
        rays.clear(label,(path[:,None]+halo[None,:]).reshape(-1,3),1.907*Y)
    eyes=vec([(0,y,-7) for y in (1.06,1.65,1.89)])
    for bay in site.exhibits:
        targets=[bay.at((x,y,-.268)) for x,y in product((-.999,0,.999),(1.55,2.58,3.05,3.55,4.05))]
        rays.between(bay.name+" approach sight",eyes,targets)
    print(f"Station-only occlusion checks on {len(lanes)} original routes and all arrival views, {rays.rays:,} rays")


def checks(site,room,local,placed):
    for key,model in local.items():
        panels(key,model)
        layers(model)
    top(local[EQUIPMENT])
    placement(site,placed)
    layers(room)


def reimport(local,directory):
    import bpy
    for key,model in local.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(directory/(model.name+".fbx")))
        objects=bpy.data.objects
        for label,offset in zip(("Origin","East","Sky","North"),((0,0,0),(-1,0,0),(0,0,1),(0,-1,0))):
            marker=objects["Survey "+label]
            assert marker.type=="EMPTY" and np.allclose(marker.location,offset,atol=.0001)
        groups=defaultdict(list)
        for f in model.faces: groups[f.piece].append(f)
        assert len(objects)==len(groups)+4
        triangles=points=0
        for label,faces in groups.items():
            mesh=objects[label].data
            assert mesh.uv_layers.keys()==["Finish","Irradiance"]
            assert mesh.color_attributes.keys()==["Tint"]
            assert len(mesh.vertices)<65535
            expected=to_blender(np.concatenate([f.pts for f in faces]))
            loaded=np.empty(len(mesh.vertices)*3,np.float32)
            mesh.vertices.foreach_get("co",loaded)
            assert np.allclose(loaded.reshape(-1,3),expected,atol=.0001),label
            assert len(mesh.polygons)==sum(len(f.pts)-2 for f in faces)
            ids=np.empty(len(mesh.color_attributes["Tint"].data)*4,np.float32)
            mesh.color_attributes["Tint"].data.foreach_get("color_srgb",ids)
            assert set(np.rint(ids.reshape(-1,4)[:,3]*16).astype(int))=={f.finish for f in faces}
            uv=mesh.uv_layers["Irradiance"].uv
            values=np.empty(len(uv)*2,np.float32)
            uv.foreach_get("vector",values)
            assert values.min()>=0 and values.max()<=1
            triangles+=len(mesh.polygons)
            points+=len(mesh.vertices)
        print(f"Blender round trip {key.name}, {len(groups)} groups, {points:,} points, {triangles:,} triangles")
    for suffix in ("Print","Bounce"):
        with Image.open(directory/("Exhibit "+suffix+".png")) as img:
            assert img.width in (512,1024) and img.height==img.width
            img.verify()


def metadata():
    shared=ASSETS/"Resources/Places"
    material=(OUT/"Exhibit Finish.mat").read_text()
    expected=[shared/"VenueSurface.shader",shared/"Surface Grain.png",OUT/"Exhibit Print.png",OUT/"Exhibit Bounce.png"]
    assert re.findall(r"guid: (\w+)",material)==[guid(p) for p in expected]
    roots=(OUT,ASSETS/"Scripts/ExhibitArt")
    files=[p for folder in roots for p in (folder,*folder.glob("*")) if p.suffix!=".meta"]
    ids={guid(p):p for p in files}
    assert len(ids)==len(files)
    for path in ASSETS.parent.rglob("*.meta"):
        key=re.search(r"(?m)^guid: (\w+)",path.read_text(errors="ignore"))
        if key and key[1] in ids: assert str(path)==str(ids[key[1]])+".meta"
    for station in STATIONS:
        txt=(OUT/(station.name+".fbx.meta")).read_text()
        for field in ("addColliders: 0","generateSecondaryUV: 0","preserveHierarchy: 1","importAnimation: 0",
                      "importCameras: 0","importLights: 0","materialImportMode: 0"):
            assert field in txt
    print(f"{len(ids)} metadata IDs, material, atlas and FBX importer links verified")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--geometry-only",action="store_true")
    parser.add_argument("--scratch",action="store_true")
    args=parser.parse_args()
    prepare_fonts()
    local,_=exhibits()
    site,room,placed,_=scene(local)
    checks(site,room,local,placed)
    if not args.geometry_only:
        reimport(local,WORK if args.scratch else OUT)
        if not args.scratch: metadata()
