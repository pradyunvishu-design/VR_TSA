"""Integrate existing Blender survey fixtures for inspection only. No Unity asset writes."""
from __future__ import annotations

import sys

import numpy as np
from PIL import Image

from paths_cast import ASSETS, HERE, WORK
from world import art
from layout import MODELS
sys.path.insert(0,str(HERE.parent/"FixtureFit"))
from measure import Scene, assemble
from selection import fits
from FixtureFit.detail import moved, additions, PACK
from reimport import Piece, read_fbx
from geometry import Design
from survey import Survey
from proxies import context


def portraits(sheet):
    # The gallery context supplies label coverage. Replace all five old thumbnails
    # with the room's current two-layer materials at 0 drift and 92% centre crop.
    for n,name in enumerate(MODELS):
        folder=ASSETS/"Resources/WindowArt"
        with Image.open(folder/f"{name} Room.png") as room, Image.open(folder/f"{name} Detail.png") as detail:
            result=Image.alpha_composite(room.convert("RGBA"),detail.convert("RGBA")).convert("RGB")
            w,h=result.size
            uv=sheet.plates[f"Photo{n}"]
            x=round(uv[:,0].min()*sheet.size)
            y=round((1-uv[:,1].max())*sheet.size)
            width,height=np.rint(np.ptp(uv,axis=0)*sheet.size).astype(int)
            pic=result.resize((width,height),Image.Resampling.LANCZOS,box=(.04*w,.04*h,.96*w,.96*h))
            sheet.sheet.paste(pic,(x,y))
    WORK.mkdir(parents=True,exist_ok=True)
    sheet.sheet.save(WORK/"Serialized Print.png")


def gallery():
    for path,rotation,position in art(-1):
        frame=np.eye(4)
        frame[:3,:3]=rotation
        frame[:3,3]=position
        for piece in read_fbx(ASSETS/"Resources"/(path+".fbx")).values():
            yield piece.place(frame,path.split("/")[0]+"/")
    site=Survey()
    design=Design("Context",180)
    sheet=context(design,site)
    portraits(sheet)
    xyz,refs=design.triangles()
    data=np.zeros((*xyz.shape[:2],14),np.float32)
    keys=[]
    for idx,(face,k) in enumerate(refs):
        tri=[0,k,k+1]
        data[idx,:,:3]=xyz[idx]
        data[idx,:,3:6]=face.normals[tri]
        data[idx,:,6:8]=face.uv[tri]
        data[idx,:,10:13]=face.base
        data[idx,:,13]=face.finish/16.
        keys.append(face.piece)
    labels=np.array(keys)
    for label in sorted(set(keys)):
        yield Piece("Serialized/"+label,data[labels==label],"venue")


def location(index):
    if index<0:
        return list(gallery())
    scene=Scene(index)
    pieces=list(assemble(scene))
    adjustments=fits(scene,pieces)
    applied={r.item:r.change for r in adjustments}
    hidden={r.dish for r in adjustments if r.table}
    return moved(pieces,applied,hidden)+list(additions(scene,PACK))
