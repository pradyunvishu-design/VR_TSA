"""Isolate the source pad and actual windlass on a level, simulated limb, never a real patient."""
from types import SimpleNamespace
import sys
import numpy as np
from mathutils import Vector

from studio import ROOT,Hand,Item,basis,frame,mesh_part,place,print_material,settle,shell,view
from bleeding import gauze
sys.path.append(str(ROOT/'scripts/PressureFit'))
from PressureFit.instruments import Instrument
from worker import PROFILES


def solid(item,motion=np.eye(4)):
    _,v,f=next(item.batches())
    obj=mesh_part(item.name,(v,f))
    place(obj,motion,print_material())
    return obj


def arm(radius,pad=False):
    # A neutral simulation limb fixed to a firm work surface. Dimensions
    # match the existing apparel survey for the windlass. No wound or skin.
    stand=Item('Practice bolster')
    orient=(-90,0,0)
    stand.disc((0,0,0),radius-.25,442,'grey',ang=orient,n=96,edge=7)
    for s in (-1,1):
        y=s*163
        stand.band((0,y,0),radius-.48,radius+1,7,'sea',ang=orient,n=64)
        stand.band((0,y-s*8,0),radius-.48,radius+.4,2,'ivory',ang=orient,n=64)
        stand.box((0,y,-radius*1.08),(radius*1.35,30,radius*.52),'rubber',4,2)
    stand.box((0,0,-radius*1.34-13),(324,450,26),'ink',13,6,seg=6,soft=3)
    if pad:
        stand.disc((0,0,radius),11,2,'brick',n=60,edge=.9)
    return solid(stand)


def pressure(index):
    holder=arm(60,True)
    item=Item('Gauze')
    gauze(item,90,82,13)
    item.stitches((-34,-35,13.25),(34,-35,13.25),'edge',12,1.2)
    item.stitches((-34,35,13.25),(34,35,13.25),'edge',12,1.2)
    cloth=solid(item,frame([0,0,61.2]))
    helper=Hand(False,'Press')
    rot=basis([-.88,.45,0],[0,0,1])
    dest=np.array([0,0,74.3])
    if index:
        pad=shell(cloth)
        settle(helper,rot,dest,helper.marks['Palm_Press'],[0,0,1],[shell(holder),pad])
        # Confirm that our fixed cover has the first contact over the mock
        # source at its center. This is a geometry check for this render.
        closest=helper.pts[np.argmin([pad.find_nearest(v)[-1] for v in helper.pts])]
        assert np.linalg.norm(closest[:2])<11 and abs(closest[2]-74.3)<.5
    else:helper.move(frame(dest+[0,0,65]-rot@helper.marks['Palm_Press'],rot))
    assert not helper.tree.overlap(shell(cloth)) and not helper.tree.overlap(shell(holder))
    view(349,(0,0,77),(-.28,-1.,1.05))


def tourniquet(index):
    radius=PROFILES['Olivia'][2]
    holder=arm(radius)
    site=SimpleNamespace(centre=Vector((0,0,0)),toward=Vector((0,1,0)),
                         outward=Vector((0,0,1)),band_radius=radius*.001)
    device=Instrument('tourniquet_applied')
    device.place(site,locked=index==2,turns=.14 if index==1 else 0.,gap=.008 if index==0 else 0.)
    meshes=[shell(holder)]+[shell(device.meshes[k]) for k in device.fitted]
    if index==0:
        mark=device.fitted['Return']*1000
        pointer=np.array([mark[:,0].min()-3.,0,mark[:,2].max()-7.])
        helper=Hand(True,'Point')
        rot=basis([.54,1.15,-.09],[0,0,1])
        settle(helper,rot,pointer,helper.marks['Pointer'],[-1,0,0],meshes)
        assert all(not helper.tree.overlap(piece) for piece in meshes)
        view(298,(-8,0,31),(-1,-.41,.85),(-.25,1.,.12))
    elif index==1:
        pts=device.fitted['Rod']*1000
        tip=pts[pts[:,0].argmax()]
        helper=Hand(False,'Point')
        rot=basis([-.88,.39,-.35],[0,0,1])
        helper.move(frame(tip+[8,0,3]-rot@helper.marks['Pointer'],rot))
        assert all(not helper.tree.overlap(piece) for piece in meshes)
        view(298,(0,0,35),(.18,-.73,1))
    else:
        view(298,(0,0,35),(.18,-.73,1))
