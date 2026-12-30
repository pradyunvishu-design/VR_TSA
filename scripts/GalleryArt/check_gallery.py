"""Prove clear walking lanes, sightlines and level offsets without running the Editor."""
from collections import defaultdict
from itertools import product
import argparse
import numpy as np
from survey import X,Y,Z,rotation,vec,along,OUT,WORK,ASSETS,SITE,ARCH,TREE,BAYS,CLINIC
from pathlib import Path
import re
from PIL import Image
from pilot import design
from routes import routes,check,EAST,WEST,YAW
from baker import tracer
from export import guid
from printwork import prepare_fonts


class TestRays:
    def __init__(self,model):
        triangles,self.refs=model.triangles(include_glass=True,include_proxy=False)
        self.scene=tracer(triangles)
        self.rays=0
        self.tests=0

    def clear(self,name,starts,vectors):
        origins=np.ascontiguousarray(starts,np.float32)
        directions=np.ascontiguousarray(np.broadcast_to(vectors,origins.shape),np.float32)
        result=self.scene.run(origins,directions,query="INTERSECT",output=1)
        blocked=np.where((result["tfar"]<.9999)&(result["primID"]>=0))[0]
        if blocked.size:
            i=blocked[0]
            piece=self.refs[result["primID"][i]][0].piece
            point=origins[i]+directions[i]*result["tfar"][i]
            raise ValueError(f"{name}: hit {piece} at {point.round(4)} on {blocked.size} probes")
        self.rays+=len(origins)
        self.tests+=1

    def between(self,name,origins,targets):
        starts=np.repeat(vec(origins),len(targets),axis=0)
        ends=np.tile(vec(targets),(len(origins),1))
        self.clear(name,starts,ends-starts)


def passage(site,rays):
    # A 30 cm body radius exceeds the TrainingHub capsule by 5 cm.
    offsets=[Y*.043]+[Y*.043+r*(X*np.sin(a)+Z*np.cos(a))
                      for r,n in ((.144,12),(.30,24)) for a in np.linspace(0,np.pi*2,n,endpoint=False)]
    lanes=list(routes(site))
    for p in site.exhibits:
        lanes.append((p.name+" entry",along(p.at((0,0,-2.446)),p.at((0,0,-.922)))))
    for label,points in lanes:
        origins=(points[:,None]+vec(offsets)[None,:]).reshape(-1,3)
        rays.clear(label,origins,1.899*Y)
    for anchor,yaw,title in ((WEST,-YAW,"Progress"),(EAST,YAW,"Equipment")):
        axes=rotation(yaw)
        def local(x,y,z):
            return anchor+axes@vec((x,y,z))
        footprint=[local(x,.031,z) for x,z in product(np.linspace(-1.36,1.36,56),np.linspace(-.48,.48,21))]
        rays.clear(title+" footprint",footprint,Y*2.31)
        eyes=[local(x,y,-1.22) for x,y in product((-.83,0,.83),(1.08,1.67,1.91))]
        controls=[local(x,y,-.32) for x,y in product((-1.19,0,1.19),(.91,1.47,2.06))]
        rays.between(title+" sight",eyes,controls)
    # Verify physical seat top under the two hips rather than under the cushion seam.
    seat=site.parts["Radial Bench 02"]
    assert np.allclose(seat.center,[0,.48,7.4]) and abs(seat.yaw)<.01
    probes=vec([(.145,.9,7.4),(-.145,.9,7.4)])
    result=rays.scene.run(probes,vec([-Y,-Y]),query="DISTANCE")
    assert np.max(np.abs(.9-result-.594))<.001, result
    rays.clear("Rear seat",[(x,.611,7.39+z) for x,z in product((-.249,0,.249),(-.11,0,.312))],Y*1.41)
    print(f"{len(lanes)} routes, two 2.72 x .96 m display envelopes and rear seat verified")


def sightlines(site,rays):
    for p in site.exhibits:
        eyes=[p.at(v) for v in product((-.678,0,.678),(1.084,1.647,1.904),(-2.28,-4.2,-6.203))]
        windows=[p.at((x,y,-.268)) for x,y in product(np.linspace(-1.06,1.06,5),np.linspace(3.02,4.08,5))]
        rays.between(p.name+" window",eyes,windows)
        labels=[p.at((x,y+dy,-.25)) for y,w,h in ((1.08,.78,.137),(1.55,1.211,.164),(2.58,1.236,.352),(4.52,.578,.147))
                for x,dy in product((-w,0,w),(-h,0,h))]
        rays.between(p.name+" letters",eyes,labels)
    eyes=[(x,y,-7) for x,y in product((-1.09,0,1.09),(1.06,1.65,1.904))]
    for key in ("Planter PULSE plaque","Centre name"):
        p=site.parts[key]
        rays.between(key,eyes,[p.at((x,y,0)) for x,y in product((-.5,0,.5),(-.5,0,.5))])
    for key in ("SCENARIOS 01-03","SCENARIOS 03-05"):
        p=site.parts[key]
        eyes=[p.at(xyz) for xyz in product((-.541,0,.541),(1.21,1.64,1.922),(-1.4,-3.92))]
        faces=[p.at((x,y,-.101)) for x,y in product((-1.88,0,1.88),(1.88,2.25,2.59))]
        faces.extend([p.at((x,y,-.272)) for x,y in product((-.69,0,.69),(.58,.81,1.041))])
        rays.between(key,eyes,faces)
    print(f"{rays.rays:,} probes across {rays.tests} tests, all windows, labels and cabinet fronts clear")


def overlapping(a,b):
    """Separating-axis test on convex 2D polygons. Ignore shared edges."""
    for face in (a,b):
        ab=np.roll(face,-1,axis=0)-face
        axes=np.column_stack((-ab[:,1],ab[:,0]))
        axes/=np.maximum(np.linalg.norm(axes,axis=1,keepdims=True),.000001)
        left=a@axes.T
        right=b@axes.T
        gap=np.minimum(left.max(axis=0),right.max(axis=0))-np.maximum(left.min(axis=0),right.min(axis=0))
        if gap.min()<.00025: return False
    return True


def layers(model):
    """Find overlapping flat faces on the floor, wall lining, sill trim and sign frames."""
    planes=defaultdict(list)
    omit=("Ginkgo ","Copperwood ","Limestone mulch","Fern bed","Proxy Amber Leaf","Proxy Primary Branch",
          "Proxy Secondary Branch","Proxy Tree Trunk")
    for f in model.faces:
        if f.piece.startswith(omit): continue
        normal=f.normals[0]
        if (np.ptp(f.normals,axis=0)>.0001).any(): continue
        h=f.pts@normal
        if np.ptp(h)>.00001: continue
        pts=np.delete(f.pts,np.argmax(np.abs(normal)),axis=1)
        lo,hi=pts.min(axis=0),pts.max(axis=0)
        if (hi-lo).prod()<.0002: continue
        key=tuple(np.rint(normal*10000).astype(int))
        planes[key].append((float(h.mean()),f,pts,lo,hi))
    collisions=defaultdict(list)
    for entries in planes.values():
        entries.sort(key=lambda e:e[0])
        starts=np.array([a for _,_,_,a,_ in entries])
        ends=np.array([b for _,_,_,_,b in entries])
        offsets=np.array([h for h,*_ in entries])
        for i,(z,a,pts,lo,hi) in enumerate(entries):
            stop=np.searchsorted(offsets,z+.00148)
            if stop<=i+1: continue
            mask=np.all((ends[i+1:stop]>lo+.00025)&(starts[i+1:stop]<hi-.00025),axis=1)
            for j in np.flatnonzero(mask)+i+1:
                h,b,other,_,_=entries[j]
                if a.piece.startswith("Proxy ") and b.piece.startswith("Proxy "): continue
                if overlapping(pts,other):
                    key=tuple(sorted((a.piece,b.piece)))
                    collisions[key].append((h-z,a.pts.mean(axis=0),b.pts.mean(axis=0)))
    for pair,items in sorted(collisions.items()):
        print(f"{len(items):4} near {pair}")
        for h,a,b in items[:2]:
            print(f"  gap {h:.6f} at {a.round(4)} and {b.round(4)}")
    print(f"Checked {sum(map(len,planes.values())):,} applicable broad faces, {sum(map(len,collisions.values())):,} close pairs")
    assert not collisions, "Review overlapping planes closer than 1.48 mm"


def anchors(site):
    """Repeat the guard conditions exercised by GalleryDesign.Apply against serialized scenes."""
    catalog=(ASSETS/"Scripts/ScenarioCatalog.cs").read_text()
    titles=re.findall(r'id=\d+, title="([^"]+)"',catalog)
    assert len(titles)==5
    parts={p.path:p for p in site.gallery}
    for key,pos in ((ARCH+"/Inset Floor",(0,-.055,4)),(TREE+"/Tree Well",(0,.16,3.75)),
                    (CLINIC+"/Simulation centre plaque",(0,.57,1.01))):
        assert np.linalg.norm(parts[SITE+"/"+key].center-pos)<.002
    for idx,title in enumerate(titles):
        root=SITE+"/"+BAYS+f"/{idx+1:02} - {title.upper()}"
        r=rotation((idx-2)*29)
        center=vec((0,0,4))+r@vec((0,0,11.8))
        assert np.linalg.norm(parts[root].center-center)<.002
        assert np.allclose(parts[root].orientation,r,atol=.0001)
        assert np.linalg.norm(parts[root+"/Glass Face"].center-center-r@vec((0,2.75,-.18)))<.002
    print("Source matches runtime gallery guard, all five ScenarioCatalog titles and positions")


def verify(site,d):
    anchors(site)
    check(site)
    rays=TestRays(d)
    passage(site,rays)
    sightlines(site,rays)
    layers(d)


def assets(model,folder):
    """Round-trip deployed or staged geometry through Blender's native FBX reader."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(folder/(model.name+".fbx")))
    source=defaultdict(list)
    for f in model.faces:
        if not f.piece.startswith("Proxy "): source[f.piece].append(f)
    objects=bpy.data.objects
    assert len(objects)==len(source)+4
    assert set(source)=={obj.name for obj in objects if obj.type=="MESH"}
    for key,pos in zip(("Origin","East","Sky","North"),((0,0,0),(-1,0,0),(0,0,1),(0,-1,0))):
        marker=objects["Survey "+key]
        assert marker.type=="EMPTY" and np.allclose(marker.location,pos,atol=.0001)
    tris=count=largest=0
    for label,faces in source.items():
        mesh=objects[label].data
        assert mesh.uv_layers.keys()==["Finish","Irradiance"]
        assert mesh.color_attributes.keys()==["Tint"]
        points=np.concatenate([f.pts for f in faces])
        bounds=vec(objects[label].bound_box)[:,[0,2,1]]*vec((-1,1,-1))
        assert np.allclose(bounds.min(axis=0),points.min(axis=0),atol=.0001),label
        assert np.allclose(bounds.max(axis=0),points.max(axis=0),atol=.0001),label
        assert len(mesh.polygons)==sum(len(f.pts)-2 for f in faces),label
        tint=mesh.color_attributes["Tint"]
        data=np.empty(len(tint.data)*4,np.float32)
        tint.data.foreach_get("color_srgb",data)
        ids=np.rint(data.reshape(-1,4)[:,3]*16).astype(int)
        assert set(ids)=={f.finish for f in faces},label
        for channel in mesh.uv_layers:
            values=np.empty(len(channel.uv)*2,np.float32)
            channel.uv.foreach_get("vector",values)
            assert np.isfinite(values).all()
            if channel.name=="Irradiance":
                assert values.min()>=0 and values.max()<=1
                assert (values.max()>0)==any(f.mapped for f in faces),label
        tris+=len(mesh.polygons)
        count+=len(mesh.vertices)
        largest=max(largest,len(mesh.vertices))
    assert largest<65535
    for name in ("Print","Bounce"):
        with Image.open(folder/f"Gallery {name}.png") as image:
            assert image.size==(2048,2048)
            image.verify()
    print(f"Blender FBX reimport passed, {len(source)} groups, {tris:,} triangles, {count:,} vertices, largest group {largest:,}")


def metadata():
    shared=ASSETS/"Resources/Places"
    shade=OUT/"Gallery Finish.mat"
    references=re.findall(r"guid: (\w+)",shade.read_text())
    expected=[shared/"VenueSurface.shader",shared/"Surface Grain.png",OUT/"Gallery Print.png",OUT/"Gallery Bounce.png"]
    assert references==[guid(p) for p in expected]
    folders=(OUT,ASSETS/"Scripts/GalleryArt")
    wanted=[p for folder in folders for p in (folder,*folder.glob("*")) if p.suffix!=".meta"]
    ids={guid(p):p for p in wanted}
    assert len(ids)==len(wanted)
    for path in ASSETS.parent.rglob("*.meta"):
        key=re.search(r"(?m)^guid: (\w+)",path.read_text(errors="ignore"))
        if key and key[1] in ids: assert path==Path(str(ids[key[1]])+".meta"),path
    importer=(OUT/"Gallery.fbx.meta").read_text()
    for line in ("addColliders: 0","generateSecondaryUV: 0","preserveHierarchy: 1","importAnimation: 0",
                 "importLights: 0","importCameras: 0","materialImportMode: 0"):
        assert line in importer,line
    for f in ("Gallery Bounce.png.meta","Gallery Print.png.meta"):
        txt=(OUT/f).read_text()
        assert "sRGBTexture: 0" in txt and "enableMipMap: 1" in txt
    print(f"{len(ids)} unique project metadata IDs, shared shader, atlas links and importer settings verified")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--geometry-only",action="store_true")
    parser.add_argument("--scratch",action="store_true")
    args=parser.parse_args()
    prepare_fonts()
    site,d,_,_=design()
    verify(site,d)
    if not args.geometry_only:
        assets(d,WORK if args.scratch else OUT)
        if not args.scratch: metadata()
