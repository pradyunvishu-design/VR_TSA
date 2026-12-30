"""Reuse the original PULSE case. Split the coolant off and create a staged, always-covered parcel."""
import bpy
import numpy as np

from common import Item,OUT,export,mesh_part
from cases import recovery


def base():
    # Classify separate authored mesh islands using the exact internal bay dimensions.
    # Fail closed if the original model changes. The FieldKit FBX and source are untouched.
    model=recovery()
    model.name='Recovery'
    case=[]
    coolant=[]
    previous=[]
    for v,f in model.groups['Body']:
        lo=v[:,:3].min(axis=0)
        hi=v[:,:3].max(axis=0)
        if (lo>=[-165.6,-75.1,24.4]).all() and (hi<=[165.6,-32.9,83.6]).all():
            coolant.append((v.copy(),f))
        elif (lo>=[-166.1,-19.1,21.9]).all() and (hi<=[166.1,77.1,89.6]).all():
            previous.append((v,f))
        else:
            case.append((v,f))
    assert (len(case),len(coolant),len(previous))==(81,31,16)
    model.groups['Body']=case
    # The earlier fixed display stored a second cloth here. Keep the hardware and put
    # the field kit identity plate in its place. Only one damp cloth is selectable.
    label,_=model.groups['Lid'].pop()
    assert len(label)==4 and np.allclose(label[:,2],94.78)
    with model.at(parent='Lid'):
        model.panel((0,0,94.78),(155,33.6),'case',(180,0,0))
    # Lift the cold pouch just clear of the case floor. Leave the partition between both bays.
    for v,_ in coolant: v[:,2]+=1.8
    model.groups['Coolant']=coolant
    return model


def station(a):
    with a.at((-381,0,0),parent='Board'):
        a.box((0,0,3),(356,330,6),'web',21,2.8)
        a.box((0,0,6),(349,323,1.4),'flap',17,.64)
        for side in (-1,1):
            a.box((0,side*56,6.8),(312,1.4,.6),'stitch',.52,.24)
            a.box((side*169,0,7),(3,272,.88),'mint',1,.25)
            for y in (-104,0,104):
                a.box((side*169,y,7.3),(5,19,1.3),'cuff',1,.5)
        for x in (-141,141):
            for y in (-148,148):
                a.box((x,y,6.75),(29,2.5,.7),'ice',1,.29)
    with a.at((0,-140,0),parent='Board'):
        a.box((0,0,3),(354,56,6),'seal',8,2.7)
        a.box((0,0,6),(350,52,1.4),'cold',8,.61)
        for x in (-172,172):
            a.box((x,0,9),(6,43,8),'sea',2,.8)
    # The centre of the transport parcel, not the hinge of the case, is its grab pivot.
    a.mark('Home',(-381,0,35))
    a.mark('Bay',(0,29,54.5))
    a.mark('WrapGrip',(-381,104,32))
    a.mark('SealGrip',(-263,-126,14))
    a.mark('CoolantGrip',(0,-54,85.3))
    a.mark('CoolantHome',(0,-140,65.9))
    with a.at((-381,104,0),parent='Folded'):
        for i,tilt in enumerate((-1,1.1,-.4)):
            a.box((0,-i,11.3+i*7.8),(293-i*3,67,9.1),'pad' if i!=1 else 'sterile',7.5,4.15,
                  ang=(0,0,tilt),soft=2)
        for k in (-1,1):
            a.box((k*131,0,30.8),(3,57,1.7),'teal',.7,.62)
            a.stitches((k*122,-26,31.13),(k*122,26,31.13),'edge',6,.93)
        a.panel((0,0,31.62),(113,40.45),'cloth')
    with a.at((-381,-106,0),parent='EmptyBag'):
        # Open pouch, back seam lifted. The sealed label only appears on the closed version.
        a.box((0,0,8),(318,76,2.58),'ice',8,1.23)
        a.box((0,2,10),(312,66,3),'glove2',6,1.45)
        a.box((0,7,11.8),(306,51,2.35),'frost',5,1.09)
        a.box((0,-18,14.1),(309,5,4.3),'teal',1.9,1.45)
        a.box((0,-31,10.2),(306,3.1,1.8),'teal',1.35,.63)
        a.box((118,-20,14.8),(26,12,5.5),'ink',3,1.4)
        a.box((118,-20,17.6),(12,5,.93),'amber',1,.4)
        for x in (-147,147):
            a.box((x,9,13.08),(3,41,1.1),'mint',1,.45)


def layers(a):
    # Every stage is an opaque neutral training bundle. No tissue geometry is present.
    with a.at((-381,0,35),parent='Covered'):
        a.box((0,0,-4.1),(268,71,47.9),'stitch',25,22,soft=4,seg=6)
        a.box((0,4,10),(251,57,24),'frost',16,11.8,soft=3)
        a.box((0,0,19),(242,37,9),'glove',11,4.3,soft=2,ang=(0,0,-1.4))
        for s in (-1,1):
            a.stitches((-97,s*14.4,23.41),(97,s*14.4,23.41),'stitch',12,.76)
            a.box((s*81,0,12),(19,68,22),'sea',9,8.9,soft=3)
            a.box((s*81,0,23.36),(13,37,.95),'stitch',2,.44)
    with a.at((-381,0,35),parent='Wrapped'):
        a.box((0,0,-2.05),(291,81,52.1),'pad',23,20,soft=4,seg=5)
        a.box((0,2,13),(278,67,24),'sterile',12,11.7,soft=3)
        a.box((0,-12,19),(269,43,14),'pad',9,6.6,ang=(0,0,1.2),soft=2)
        for s in (-1,1):
            # Keep the returned folds proud of the larger cloth panel below. Two
            # coplanar fabric tops can flicker in the learner's close view.
            a.box((s*115,0,15.7),(26,71,22),'sterile',11,10.5,soft=3)
            a.box((s*115,0,27),(3,50,1.1),'teal',1,.51)
            a.stitches((s*105,-26,26.96),(s*105,26,26.96),'edge',7,.89)
        a.panel((0,-6,26.11),(98,35.1),'cloth')
    with a.at((-381,0,35),parent='Sealed'):
        a.box((0,0,-2),(318,90,52),'teal',16,13.5,soft=3,seg=5)
        a.box((0,0,18.1),(307,81,19.5),'ice',12,9.2,soft=3)
        for sign in (-1,1):
            a.box((0,-27+sign*2.2,28),(285,2.3,2.4),'teal',1.1,1.04)
            a.box((sign*145,2,27.6),(5,54,1.8),'mint',2,.72)
        a.box((-117,-27,29.6),(24,11,5.2),'ink',3,1.3)
        a.box((-117,-27,32.2),(12,4,.86),'amber',1,.36)
        a.panel((0,3,27.98),(107,38.3),'bag')


def make():
    a=base()
    station(a)
    layers(a)
    return a


def build(folder=OUT):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    model=make()
    objects=[mesh_part(label,(points,faces)) for label,points,faces in model.batches()]
    for label,point in model.pivots.items():
        obj=bpy.data.objects.new(label,None)
        obj.location=point*.001
        obj.empty_display_size=.006
        bpy.context.scene.collection.objects.link(obj)
        objects.append(obj)
    export(objects,folder/'Recovery.fbx',False)
