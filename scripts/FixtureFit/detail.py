"""Offline contact studies of selected props. Close-up views use a narrow lens or lowered inspection eye."""
from __future__ import annotations
import argparse
from dataclasses import replace
from PIL import Image
import numpy as np
from measure import Scene, assemble, compare, WORK, DOC
from comparison import additions, combined, PACK
from views import Frame


SHOTS={
    0: {
        "Counter": ((-4.50,1.29,4.865),(-4.146,1.219,5.55),41),
        "Coffee": ((8.064,.937,-19.93),(8.78,.764,-19.82),29),
        "Sandwich": ((-.94,.90,2.35),(-1.21,.825,2.812),45),
        "Bread": ((4.4,1.18,-24.28),(4.8,1.143,-25.12),58),
    },
    1: {
        "West": ((-3.38,.93,2.33),(-3.32,.816,2.8),48),
        "East": ((5.68,.898,4.2),(6.02,.816,4.62),38),
        "South": ((-6.62,1.32,-24.61),(-6.25,1.125,-25),58),
        "North": ((6.33,1.485,7.232),(5.76,1.269,7.73),49),
        "Salad": ((3.89,1.18,-16.13),(3.29,.878,-16.34),46),
        "Glass": ((.926,1.114,-17.622),(.24,1.066,-17.61),65),
        "Stack": ((-5.36,1.37,6.86),(-5.37,1.244,7.73),52),
        "Left": ((-8.068,.916,-20.83),(-8.48,.785,-20.75),53),
    },
    3: {
        "Assembly": ((.685,1.139,-18.826),(0,1.095,-18.47),61),
        "Wrench": ((-4.35,1.1,3.763),(-4.15,.99,4.42),48),
        "Fitting": ((-3.933,1.185,4.053),(-3.402,.983,4.206),44),
        "Drill": ((3.615,1.25,3.348),(3.324,.99,3.878),47),
    }
}


def moved(parts, offsets, hidden=()):
    output=[]
    for item in parts:
        if item.obj_id in hidden:
            continue
        if item.obj_id in offsets:
            a=item.data.copy()
            a[:,:,1]+=offsets[item.obj_id]
            item=replace(item,data=a)
        output.append(item)
    return output


def workshop_original(pieces):
    # The two handled props were adjusted separately in the activity code.
    # Reconstruct their previous positions, leaving the new poses from assemble() intact.
    from activity import prop
    original=list(pieces)
    for old in ((-3.39,.996,4.15),(3.32,.993,3.86)):
        k,=[i for i,p in enumerate(original) if p.label=="RoutineProps/adjustable_wrench"
            and np.linalg.norm(p.bounds.mean(0)-old)<.18]
        original[k]=prop(4,old)
    return original


def render(index,shots,aa,width,probe,archive):
    scene=Scene(index)
    pieces=list(assemble(scene))
    additions_now=list(additions(scene,PACK))
    if probe:
        hidden=()
        offsets={m.item.obj_id:.0006-m.gap for m in compare(scene,pieces)
                 if m.item.obj_id and m.gap>.002 and m.gap<.09 and m.base in ("plate","plate-rectangle","bowl")}
    else:
        from selection import offsets_for
        offsets,hidden=offsets_for(scene,pieces)
    before=workshop_original(pieces) if index==3 and not probe else pieces
    for suffix,art in (("Original",before),("Test" if probe else "Fit",moved(pieces,offsets,hidden))):
        view=Frame(scene,art+additions_now)
        combined(view,PACK)
        for label,(eye,tgt,fov) in SHOTS[index].items():
            if label not in shots and "all" not in shots:
                continue
            view.render(suffix+"-"+label,eye,tgt,fov,width,aa,WORK)
        del view
    if archive:
        DOC.mkdir(parents=True,exist_ok=True)
        for label in SHOTS[index]:
            if label not in shots and "all" not in shots:
                continue
            with Image.open(WORK/f"{scene.name}-Original-{label}.png") as a, Image.open(WORK/f"{scene.name}-Fit-{label}.png") as b:
                out=Image.new("RGB",(width*2,a.height))
                out.paste(a,(0,0))
                out.paste(b,(width,0))
                out.save(DOC/f"{scene.name}-{label}.jpg",quality=94,subsampling=0,optimize=True)


if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--rooms",nargs="+",type=int,default=[0,1,3])
    p.add_argument("--shots",nargs="+",default=["all"])
    p.add_argument("--width",type=int,default=800)
    p.add_argument("--aa",type=int,default=1)
    p.add_argument("--probe",action="store_true")
    p.add_argument("--proof",action="store_true")
    args=p.parse_args()
    if args.probe and args.proof:
        p.error("Archive only the selected corrections")
    WORK.mkdir(parents=True,exist_ok=True)
    for index in args.rooms:
        render(index,args.shots,args.aa,args.width,args.probe,args.proof)
