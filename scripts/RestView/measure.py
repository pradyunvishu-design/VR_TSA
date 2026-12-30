"""Compare held FBX silhouettes with the live HUD and rehearsal readout, without rendering an image."""
from __future__ import annotations
from collections import defaultdict
from dataclasses import replace
from functools import lru_cache
import math
import sys

sys.dont_write_bytecode=True
import bpy
import numpy as np
from PIL import Image, ImageDraw
from scipy.spatial.transform import Rotation
from runtime import ART, SCREENS, probe


@lru_cache(maxsize=13)
def asset(item):
    if not bpy.app.background:
        raise RuntimeError("Use a separate Python process with the bpy wheel")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(ART/"Resources/FieldKit"/(item+".fbx")))
    objects=bpy.context.scene.objects
    markers={o.name:np.asarray(o.matrix_world.translation) for o in objects if o.type=="EMPTY"}
    axes=np.stack([markers[axis]-markers["Origin"] for axis in ("Right","Up","Forward")])
    if not np.allclose(axes @ axes.T,np.eye(3),atol=.00001):
        raise ValueError("Check the authored metre basis for "+item)
    tilt=(-62 if item in ("call","monitor") else -90 if item in ("pressure","tourniquet","protect")
          else 90 if item in ("backblows","thrusts","rub","loosen") else 0)
    basis=Rotation.from_euler("x",tilt,degrees=True).as_matrix() @ axes
    meshes={}
    for o in objects:
        if o.type!="MESH" or o.name in ("Connected","Lock","Riser"): continue
        matrix=np.asarray(o.matrix_world)
        vertices=np.empty((len(o.data.vertices),3),dtype=np.float32)
        faces=np.empty((len(o.data.loop_triangles),3),dtype=np.int32)
        o.data.vertices.foreach_get("co",vertices.ravel())
        o.data.loop_triangles.foreach_get("vertices",faces.ravel())
        local=(vertices @ matrix[:3,:3].T + matrix[:3,3]-markers["Grip"]) @ basis.T
        meshes[o.name]=(local,faces)
    if not meshes: raise ValueError(item)
    return meshes, basis @ (markers["Contact"]-markers["Grip"])


def rectangles(s,hint_width):
    # All coordinates are HUD units, even on sub-1600 windows.
    scale=min(s.width/1600,s.height/900)
    height=s.height/scale
    left=(1600-s.width/scale)/2
    boxes={}
    if s.mode=="play":
        centre=height/2
        boxes.update(task=(1150,103,1580,793), venue=(28,103,458,252), caption=(479,99,1129,222),
                     top=(left,0,1600-left,74), bottom=(left,height-60,1600-left,height),
                     hint=(800-hint_width/2,centre+24,800+hint_width/2,centre+62))
        if s.item in ("safety","monitor"):
            boxes["progress"]=(749,centre+13,851,centre+19)
    else:
        # Recording mode is framed at 16:9. The only shots sampled here have held props.
        if abs(height-900)>.01 or abs(left)>.01: raise ValueError("Only use 16:9 for the recording trace")
        if s.bar: boxes["bar"]=(1120 if s.stage in ("Take","ContactFrame") else 883,771,1568,863)
        boxes.update(brand=(32,28,622,105),time=(1368,28,1569,105),caption=(880,126,1568,273))
    if s.mode=="play" or s.item=="epinephrine":
        boxes["rook"]=(28+left,height-292,788+left,height-100)
    return boxes, (left,0,1600-left,height)


def project(s,part=None):
    eye=Rotation.from_quat(s.rot).as_matrix()
    centre=max(450.,800.*s.height/s.width)
    f=centre/math.tan(math.radians(s.fov/2))
    for name,(vertices,triangles) in asset(s.item)[0].items():
        if part and part!=name: continue
        if name=="Cap":
            if s.detached: continue
            vertices=vertices-[0,0,min(.09,max(0.,s.slide))]
        if name=="Guard" and s.extended: vertices=vertices+[0,0,.016]
        x,y,d=(vertices @ eye.T+s.pos).T
        if not np.all(np.isfinite(d)) or d.min()<=.05: raise ValueError(("near plane",s))
        yield np.column_stack((800+f*x/d,centre-f*y/d)),triangles


@lru_cache(maxsize=8192)
def shape(s,part=None,hint_width=560):
    geometry=list(project(s,part))
    points=np.concatenate([p for p,_ in geometry])
    lo=points.min(axis=0)
    hi=points.max(axis=0)
    l,t=np.floor(lo).astype(int)
    r,b=np.ceil(hi).astype(int)
    boxes,screen=rectangles(s,hint_width)
    def hits(rect):
        return l<rect[2] and r>rect[0] and t<rect[3] and b>rect[1]
    boxes={k:v for k,v in boxes.items() if hits(v)}
    outside=l<screen[0] or r>screen[2] or t<0 or b>screen[3]
    # Distance to the outer bounding box is a lower bound. Use actual triangle
    # coverage for items that could approach the reticle or overlap a window.
    centre=(800,screen[3]*.5)
    radial=np.linalg.norm(np.maximum(0,np.maximum(lo-centre,centre-hi)))
    losses={}
    if boxes or outside or radial<95:
        # Coverage is measured in a transient 1-bit-equivalent mask. No screenshots.
        mask=Image.new("L",(r-l+1,b-t+1))
        draw=ImageDraw.Draw(mask)
        for vertices,faces in geometry:
            for tri in (vertices-[l,t])[faces].reshape(-1,6).tolist():
                draw.polygon(tri,fill=255)
        foreground=np.asarray(mask)!=0
        pixels=foreground.sum()
        y,x=np.nonzero(foreground)
        x=x+l+.5; y=y+t+.5
        radial=np.sqrt(((x-centre[0])**2+(y-centre[1])**2).min())
        def inside(rect):
            return (x>=rect[0])&(x<rect[2])&(y>=rect[1])&(y<rect[3])
        blocked=~inside(screen)
        if outside: losses["off"]=100*blocked.sum()/pixels
        for key,rect in boxes.items():
            area=inside(rect)
            blocked|=area
            losses[key]=100*area.sum()/pixels
        losses["union"]=100*blocked.sum()/pixels
    return (int(l),int(t),int(r),int(b)),radial,losses


def measure(s,part=None,hint_width=560):
    # Frame and range index identify the sample, not its projection.
    return shape(replace(s,step=0),part,hint_width)


def verify(rows):
    # Conservative circular keep-out around the 8 x 8 HUD aiming point. Reject
    # drift well before the larger package can reach even its outside corners.
    expected={"epinephrine","call","monitor","safety","water","backblows","thrusts",
              "rub","loosen","tourniquet","pressure","shelter","protect"}
    for size in SCREENS:
        group=[s for s in rows if s.mode=="play" and f"{s.width}x{s.height}"==size]
        if {s.item for s in group if s.stage=="pickup"}!=expected or len(group)!=96:
            raise AssertionError("Missing desktop sample at "+size)
        for item in ("protect","shelter"):
            if {s.step for s in group if s.item==item and s.stage=="tuck"}!=set(range(70,151,2)):
                raise AssertionError("Incomplete tuck at "+size)
        for s in group:
            _,near,loss=measure(s)
            if near<41: raise AssertionError(("lost 40-unit reticle clearance",s))
            if s.stage=="guard" and not (s.extended and s.detached):
                raise AssertionError("The inspection must use an exposed guard")
            if s.height*4>s.width*3: continue  # Narrow stress is reported separately.
            # Limits are regression alarms for this model, not accessibility targets.
            if s.stage!="tuck": maximum=0
            elif s.item=="protect": maximum=.1
            elif s.width*10>=s.height*16: maximum=10
            else: maximum=16
            if loss.get("union",0)>maximum or loss.get("off",0):
                raise AssertionError(("desktop clipping",maximum,s,loss))
    for mode in ("take30","take60","take90"):
        group=[s for s in rows if s.mode==mode]
        for key in ("epinephrine","backblows","thrusts"):
            phases={s.stage for s in group if s.item==key}
            if not {"Take","ContactFrame"}<=phases: raise AssertionError((mode,key,phases))
        if not any(s.bar for s in group): raise AssertionError("Decision bar was never enabled")
        for s in group:
            _,_,loss=measure(s)
            if s.stage not in ("Take","AtSite","ContactFrame","Correction"):
                raise AssertionError(("unreviewed held shot",s))
            if loss.get("bar",0) or loss.get("off",0) or loss.get("union",0)>(0 if s.stage in ("Take","AtSite") else 2):
                raise AssertionError(("rehearsal clipping",s,loss))
    print(f"PASS {len(rows)} projection samples, {len(SCREENS)} windows and six managed rehearsal traces")


def report(rows,verbose=False):
    play=[s for s in rows if s.mode=="play"]
    desk=[s for s in play if s.width==1600 and s.height==900]
    old=lambda s:replace(s,pos=(.245,-.165,.46))
    print("Old / current task panel coverage at pickup in the 1600 x 900 reference")
    for sample in desk:
        if sample.stage!="pickup": continue
        for part in ([None,"Cap"] if sample.item=="epinephrine" else [None]):
            bounds,_,now=measure(sample,part)
            before=measure(old(sample),part)[2].get("task",0)
            if part=="Cap" and before<99: raise AssertionError("Old placement no longer reproduces the cap loss")
            print(f"  {part or sample.item:14} {before:5.1f}%  {now.get('task',0):5.1f}%  box {bounds}")
    def stats(group):
        losses=defaultdict(list)
        spacing=[]
        for s in group:
            box,near,cover=measure(s)
            for k,v in cover.items():
                if v>0: losses[k].append((v,s))
            spacing.append((near,s))
        worst={k:max(v,key=lambda pair:pair[0]) for k,v in losses.items()}
        gap,s=min(spacing,key=lambda pair:pair[0])
        msg=f"{len(group):4} samples   reticle ≥{max(0,gap-1):5.1f} ({s.item}, {s.step})   "
        msg+="  ".join(f"{key} {v:.2f}%" for key,(v,_) in sorted(worst.items())) or "clear"
        print(msg)
        if verbose:
            for key,(value,worst_case) in sorted(worst.items()):
                print(f"    {key} {value:.2f}% {worst_case}")
        return gap,worst
    print("Current interactive layout, aspect ≥ 4:3 and a full open training card")
    if len({(s.width,s.height) for s in play})!=len(SCREENS):
        raise AssertionError("Some screen sizes were not sampled")
    narrow=[s for s in play if s.width*3<s.height*4]
    play=[s for s in play if s.width*3>=s.height*4]
    for stage in ("pickup","guard"):
        print(f"  {stage:16}",end="")
        stats([s for s in play if s.stage==stage])
    for item in ("shelter","protect"):
        print(f"  {item:16}",end="")
        stats([s for s in play if s.stage=="tuck" and s.item==item])
        for w,h in ((1600,900),(1440,900),(1280,960)):
            print(f"    {w:4}x{h:3}    ",end="")
            subset=[s for s in play if s.stage=="tuck" and s.item==item and s.width==w and s.height==h]
            stats(subset)
            full,_,loss=measure(subset[-1])
            short=measure(subset[-1],hint_width=250)[2]
            print(f"      nearest at {subset[-1].step} cm {full}   max hint {loss.get('union',0):.2f}%  short {short.get('union',0):.2f}%")
    print("Narrow-window stress, below 4:3 through portrait 9:16")
    for stage in ("pickup","guard","tuck"):
        print(f"  {stage:16}",end="")
        stats([s for s in narrow if s.stage==stage])
    print("16:9 scripted samples with a held item, 30 / 60 / 90 Hz")
    for item in ("epinephrine","backblows","thrusts"):
        for label,stages in (("rest",("Take","AtSite")),("live",("ContactFrame","Correction"))):
            group=[s for s in rows if s.mode.startswith("take") and s.item==item and s.stage in stages]
            print(f"  {item:12} {label:4} ",end="")
            stats(group)


if __name__=="__main__":
    samples=probe({key:asset(key)[1] for key in ("epinephrine","backblows","thrusts")})
    report(samples,"--verbose" in sys.argv)
    verify(samples)
