"""Uncropped offline comparison, two desktop angles for each identical diner pose."""
import argparse
from io import BytesIO
import sys
import numpy as np
import bpy
from PIL import Image
from plan import DINER,DOC,WORK,HERE,FOV,cases,temp

sys.path.insert(0,str(HERE.parent/"ShowcaseLens"))
import paths_cast
paths_cast.WORK=WORK
from sets import location,read_fbx
from framing import Shot
from studio import setup,set_eye,save
from visitors import bench
from review import DEFAULT_OUTPUT,material
sys.path.insert(0,str(HERE.parent/"PressureFit"))
from instruments import material as field


def posed(key,part,mark,name):
    with np.load(temp(f"{key}-{part}.npz"),allow_pickle=False) as source:
        # The projected XZY points in diner.py are in actor FBX coordinates.
        # ShowcaseLens uses (-world X, -world Z, world Y) in the Blender scene.
        sign=(-1.,-1.,1.)
        x,z=mark
        xyz=source["xyz"]*sign+(-x,-z,0.)
        normals=source["normals"]*sign
        m=bpy.data.meshes.new(part)
        m.from_pydata(xyz.tolist(),[],source["faces"].tolist())
        m.polygons.foreach_set("use_smooth",np.ones(len(m.polygons),dtype=bool))
        m.normals_split_custom_set(normals.tolist())
        for uv in (("Atlas","ClinicalMask","WardrobeMask") if part=="body" else ("Print","Finish")):
            m.uv_layers.new(name=uv).data.foreach_set("uv",source[uv].astype(np.float32).ravel())
        m.uv_layers.active_index=0
        m.uv_layers[0].active_render=True
    obj=bpy.data.objects.new(part,m)
    bpy.context.scene.collection.objects.link(obj)
    if part=="body":
        coat=bpy.data.materials.new(name)
        if not coat.node_tree:coat.use_nodes=True
        m.materials.append(coat)
        material(obj,DEFAULT_OUTPUT/(name+"_Atlas.png"))
    else:m.materials.append(field())
    return obj


def render(draft):
    relay,=[v for v in cases() if v["id"]==1]
    relay["cast"]={p["slot"]:p for p in relay["cast"]}
    parts=location(1)
    scene,objects=setup(1,parts,608 if draft else 1152,4 if draft else 16)
    bench(relay,15)
    bench(relay,16)
    mark=relay["marks"][0]
    patient=np.array([mark[0],0.,mark[1]])
    for key,(height,before,after) in DINER.items():
        posed_meshes=[posed(key,p,mark,relay["cast"][0]["name"]) for p in ("body","hand")]
        for version,offset in zip(("before","after"),(before,after)):
            point=tuple(patient+offset)+tuple(patient+(0,height,0))
            shot=Shot(f"{key}-{version}",1,point,point,FOV,(0,0),0)
            set_eye(scene,shot,0)
            save(scene,temp(shot.id+("-draft.png" if draft else ".png")))
        for obj in posed_meshes:bpy.data.objects.remove(obj,do_unlink=True)
    read_fbx.cache_clear()


def verify(image,comment):
    assert image.size==(1152,648) and image.format=="JPEG"
    assert not image.getexif() and image.info["comment"]==comment
    lo,hi=image.convert("L").getextrema()
    assert hi-lo>145


def checks(write):
    images={}
    for key in DINER:
        for version in ("before","after"):
            label=f"{key}-{version}"
            tag=("PULSE / Relay 655 / Blender reimport / "+label+" / no Unity capture").encode()
            path=DOC/f"Blender-{label}.jpg"
            assert path.resolve()==path
            if write:
                with Image.open(temp(label+".png")) as im:
                    assert im.info["Camera"]=="Desktop" and int(im.info["cycles.ViewLayer.samples"])==16
                    buffer=BytesIO()
                    im.convert("RGB").save(buffer,"JPEG",quality=92,subsampling=0,optimize=True,comment=tag)
                    images[path]=buffer.getvalue()
                with Image.open(BytesIO(images[path])) as im:verify(im,tag)
            else:
                with Image.open(path) as im:verify(im,tag)
    for path,data in images.items():path.write_bytes(data)
    print("PASS 4 full-frame Blender reimports")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    parser=argparse.ArgumentParser()
    opts=parser.add_mutually_exclusive_group()
    opts.add_argument("--render",action="store_true")
    opts.add_argument("--draft",action="store_true")
    opts.add_argument("--write",action="store_true")
    args=parser.parse_args()
    if args.render or args.draft:render(args.draft)
    else:checks(args.write)
