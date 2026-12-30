"""Exact vertical separation of imported, retained static fixtures. Every coordinate is in metres."""
from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
import sys

import numpy as np

HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE.parent / path) for path in ("VenueReview","Wayfinding","Places")]
from layout import Scene, TMP, guids
from reimport import Piece, assemble
from grounding import check as check_errand

WORK=TMP/"fixturefit"
DOC=HERE.parents[1]/"Design/PracticeDevelopment/Immersive/FixtureFit"
DISHES={"plate","plate-rectangle","bowl"}
FOOD={"sandwich","apple","muffin","salad","loaf-baguette"}


def det(a,b):
    return a[...,0]*b[...,1]-a[...,1]*b[...,0]


def project(tri):
    p=tri[:,:,(0,2,1)].astype("d")
    return p[np.abs(det(p[:,1]-p[:,0], p[:,2]-p[:,0])) > 1.e-12]


def gaps(a,b):
    """For each pair of triangles the gap is linear in the projected overlap polygon.

    Its minimum is at a contained corner or a crossing of projected edges.
    Vertical faces have zero projected area. The input meshes have closed undersides.
    """
    gap=np.full(len(a),np.inf)
    eps=1.e-7
    for first,second,sense in ((a,b,1),(b,a,-1)):
        u,v=second[:,1]-second[:,0],second[:,2]-second[:,0]
        denom=det(u,v)
        for i in range(3):
            p=first[:,i]-second[:,0]
            x,y=det(p,v)/denom, det(u,p)/denom
            valid=(x>=-eps)&(y>=-eps)&(x+y<=1+eps)
            h=(p[:,2]-x*u[:,2]-y*v[:,2])*sense
            gap[valid]=np.minimum(gap[valid],h[valid])
    for i in range(3):
        u=a[:,i]-a[:,i-1]
        for j in range(3):
            v=b[:,j]-b[:,j-1]
            denom=det(u,v)
            valid=np.abs(denom)>1.e-13
            denom[~valid]=1
            delta=b[:,j-1]-a[:,i-1]
            x=det(delta,v)/denom
            y=det(delta,u)/denom
            valid &= (x>=-eps)&(x<=1+eps)&(y>=-eps)&(y<=1+eps)
            h=x*u[:,2] - y*v[:,2] - delta[:,2]
            gap[valid]=np.minimum(gap[valid],h[valid])
    return gap


def separation(obj, support):
    bottom=obj.bounds[0,1]
    a=project(obj.data[:,:,:3])
    a=a[a[:,:,2].min(1)<bottom+.09]
    b=project(support.data[:,:,:3])
    b=b[(b[:,:,2].max(1)>bottom-.13)&(b[:,:,2].min(1)<bottom+.10)]
    if not (len(a) and len(b)):
        return np.inf
    lo,hi=obj.bounds[:,(0,2)]
    b=b[np.all(b[:,:,:2].min(1)<=hi,1)&np.all(b[:,:,:2].max(1)>=lo,1)]
    if not len(b):
        return np.inf
    l,r=b[:,:,:2].min(1),b[:,:,:2].max(1)
    distance=np.inf
    batch=max(1,130000//len(b))
    for start in range(0,len(a),batch):
        chunk=a[start:start+batch]
        x,z=chunk[:,:,:2].min(1),chunk[:,:,:2].max(1)
        k,j=np.where(np.all(x[:,None,:]<=r[None,:,:],2)&np.all(z[:,None,:]>=l[None,:,:],2))
        if len(k):
            distance=min(distance,gaps(chunk[k],b[j]).min())
    return float(distance)


def inherited(scene,parts):
    out=[]
    for item in parts:
        if item.mode!="lit" or not item.texture or not item.label.startswith("Location art/"):
            continue
        obj=scene.objects.get(item.obj_id)
        if obj:
            file=guids().get(obj.geo.get("guid"))
            if not file or file.suffix!=".obj":
                continue
            name=file.stem
        else:
            name=item.label.split("/")[-1]
        out.append((item,name))
    return out


@dataclass
class Match:
    item: Piece
    name: str
    support: Piece
    base: str
    gap: float

    @property
    def label(self):
        return f"{self.name:18} {str(self.item.obj_id):>10} {self.item.bounds.mean(0).round(3)}"


def compare(scene,parts):
    source=inherited(scene,parts)
    surfaces=[p for p in parts if p.mode=="venue"]
    surface_bounds=[p.bounds for p in surfaces]
    for item,name in source:
        bottom=item.bounds[0,1]
        location=item.bounds.mean(0)
        support=[]
        if name in FOOD or name in DISHES:
            for plate,kind in source:
                if kind not in DISHES or item is plate or plate.bounds[0,1]>=bottom:
                    continue
                delta=(location-plate.bounds.mean(0))[[0,2]]
                if np.linalg.norm(delta)<.26:
                    support.append((separation(item,plate),plate,kind))
        if not any(np.isfinite(h) for h,_,_ in support):
            lo,hi=item.bounds
            for part,box in zip(surfaces,surface_bounds):
                if np.any(box[0]>hi) or np.any(box[1]<lo-(0,.13,0)):
                    continue
                gap=separation(item,part)
                if gap>-.09 and np.isfinite(gap):
                    support.append((gap,part,part.label))
        if not support:
            yield Match(item,name,None,"<unknown>",np.inf)
        else:
            gap,part,kind=min(support,key=lambda x:x[0])
            yield Match(item,name,part,kind,gap)


def test_math():
    # Two projected triangles in a crossed configuration, with neither containing the other's vertices.
    a=np.array([[[-2,-1,1],[2,-1,1],[0,2,1]]],dtype="d")
    b=np.array([[[-2,1,0],[2,1,0],[0,-2,0]]],dtype="d")
    assert np.isclose(gaps(a,b),1).all()
    assert np.isclose(gaps(b,a),-1).all()
    assert np.isinf(gaps(a,b+np.array([8,0,0]))).all()
    c=b.copy()
    c[:,:,2]=.1+.25*c[:,:,1]
    assert np.isclose(gaps(a,c),.65).all()
    a[0,1,2]=.25
    assert np.isclose(gaps(a,a),0).all()


if __name__=="__main__":
    test_math()
    for i in range(4):
        check_errand(i)
    for index in (0,1,3):
        scene=Scene(index)
        print(scene.name)
        for match in compare(scene,list(assemble(scene))):
            print(match.label, "%+.3f mm"%(1000*match.gap),match.base)
