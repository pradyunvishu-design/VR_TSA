"""Calibrated paired offline reimports. Never a Unity, headset or runtime capture."""
import argparse
import numpy as np
from PIL import Image

from waypoints import WORK, DOC, PACK, NAME, PRINT, LAYOUT, targets
from layout import Scene
from reimport import assemble, read_fbx, affine
from views import cameras, Frame, FOV


def additions(scene, folder):
    art=read_fbx(folder/(NAME+".fbx"))
    for name,position in targets(scene):
        placement=affine(position-LAYOUT[name])
        yield art[name].place(placement,"Wayfinding/")


def combined(frame,folder):
    # Join the two actual print atlases in the reference ray caster only. UV derivatives and light UVs stay intact.
    one=frame.print
    with Image.open(folder/PRINT) as f:
        two=np.asarray(f.convert("RGB"))
    n,m=one.shape[0],two.shape[0]
    assert one.shape==(n,n,3) and two.shape==(m,m,3)
    combined=np.zeros((n+m,max(n,m),3),dtype="uint8")
    combined[:n,:n]=one
    combined[n:,:m]=two
    printed=np.isin(frame.kind,(8,9,15))
    trim=np.array([m.label.startswith("Wayfinding/") for m in frame.parts])[frame.part]
    frame.geometry[printed&trim,:,3] *= m/max(n,m)
    frame.geometry[printed&trim,:,4] *= m/(m+n)
    frame.geometry[printed&~trim,:,3] *= n/max(n,m)
    frame.geometry[printed&~trim,:,4] *= n/(m+n)
    frame.geometry[printed&~trim,:,4] += m/(m+n)
    frame.print=combined


def points(index):
    yield from cameras(index)
    yield "Ledge", (-6.147,1.28,-16.75), (-8.0,.79,-16.1)
    yield "Cart", (-3.03,1.38,-1.25), (-5.35,.68,-3.35)
    yield "Door", (7.05,1.29,-2.67), (8,1.4,-5)
    if index==4:
        yield "Map", (4.35,1.41,1.65), (4.,1.31,3.4)
        yield "Forms", (-6.46,1.24,-1.46), (-6.89,1.12,-.2)


def proof(scene,shots,width,aa,folder,pairs,archive):
    base=list(assemble(scene))
    extra=list(additions(scene,folder))
    for kind,parts in ([("Baseline",base)] if pairs else [])+[("Trim",base+extra)]:
        frame=Frame(scene,parts)
        if kind=="Trim":
            combined(frame,folder)
        for label,eye,target in points(scene.index):
            if label not in shots and "all" not in shots:
                continue
            frame.render(kind+"-"+label,eye,target,FOV,width,aa,WORK)
        del frame
    if archive:
        DOC.mkdir(exist_ok=True,parents=True)
        for label,_,_ in points(scene.index):
            if label not in shots and "all" not in shots:
                continue
            images=[]
            for kind in ("Baseline","Trim"):
                with Image.open(WORK/f"{scene.name}-{kind}-{label}.png") as source:
                    images.append(source.copy())
            sheet=Image.new("RGB",(width*2,images[0].height))
            for i,side in enumerate(images):
                sheet.paste(side,(width*i,0))
            sheet.save(DOC/f"{scene.name}-{label}.jpg",quality=92,optimize=True,subsampling=0)


if __name__=="__main__":
    arg=argparse.ArgumentParser(description=__doc__)
    arg.add_argument("--rooms",nargs="+",type=int,default=[0])
    arg.add_argument("--shots",nargs="+",default=["Exit","Front","Cart","Ledge"])
    arg.add_argument("--width",type=int,default=960)
    arg.add_argument("--aa",type=int,default=1)
    arg.add_argument("--pairs",action="store_true")
    arg.add_argument("--proof",action="store_true")
    arg.add_argument("--installed",action="store_true")
    args=arg.parse_args()
    if args.proof and not args.installed:
        arg.error("Archive only installed geometry.")
    WORK.mkdir(exist_ok=True,parents=True)
    for i in args.rooms:
        proof(Scene(i),args.shots,args.width,args.aa,PACK if args.installed else WORK,args.pairs or args.proof,args.proof)
