"""Static blocking of selected supplied people. The runtime animators stay authoritative."""
from __future__ import annotations

from contextlib import contextmanager
from math import atan2,degrees,sqrt

import bpy
from mathutils import Matrix,Vector
import numpy as np

from framing import at_time
from interior import world
from occupants import actor
from activity import block,prop,north_anchors
from reimport import affine
from studio import build

IDLE=(("Head",5,"Z"),("UpperArm_L",-3),("Forearm_L",-17),("Forearm_R",-7))
OFFER=(("Spine",4),("Head",-5),("UpperArm_R",-13),("Forearm_R",-51),("UpperArm_L",-4),("Forearm_L",-12))
STROLL=(("Head",5,"Z"),("Forearm_R",-5),("Forearm_L",-3))


def steer(rig,bone,source,dest):
    b=rig.pose.bones[bone]
    point=b.head.copy()
    turn=source.rotation_difference(dest)
    b.matrix=Matrix.Translation(point)@turn.to_matrix().to_4x4()@Matrix.Translation(-point)@b.matrix
    bpy.context.view_layer.update()


def hand(rig,side,wrist,direction):
    # Local wrist fit for scale proofs. Let the elbow fall underneath the palm.
    bones=rig.pose.bones
    arm,lower,end=[name+"_"+side for name in ("UpperArm","Forearm","Hand")]
    first=bones[arm].head.copy()
    a=(bones[lower].head-first).length
    b=(bones[end].head-bones[lower].head).length
    axis=(wrist-first).normalized()
    distance=min((wrist-first).length,a+b-.001)
    reach=first+axis*distance
    along=(a*a+distance*distance-b*b)/(2*distance)
    pole=Vector((-.6 if side=="L" else .6,.23,-1))
    elbow=first+axis*along+(pole-axis*pole.dot(axis)).normalized()*sqrt(max(0,a*a-along*along))
    steer(rig,arm,bones[lower].head-first,elbow-first)
    steer(rig,lower,bones[end].head-bones[lower].head,reach-bones[lower].head)
    steer(rig,end,bones[end].tail-bones[end].head,direction)
    return (bones[end].head-wrist).length


def facing(dx,dz):
    return degrees(atan2(dx,dz))


def put(visit,slot,xz,yaw,pose="stand",joints=IDLE,seat=0):
    person=visit["cast"][slot]
    style=person["outfit"]
    x,z=xz
    bodies=actor(person["name"],(x,seat,z),yaw,wardrobe="" if style=="Everyday" else style,pose=pose,joints=joints)
    rig=bodies[0].find_armature()
    rig["lens_slot"]=slot
    for obj in bodies:
        obj["lens_slot"]=slot
    print("Role",slot,person["name"],round(x,2),round(z,2),"facing",round(yaw,1))
    return rig


def bench(v,slot):
    x,y,z,u,w=v["seats"][slot-13]
    adjust={"Marcus":3,"Sofia":17,"Evelyn":24,"Amara":14,"Olivia":10}[v["cast"][slot]["name"]]
    joints=(("Spine",6),("Head",8),("Head",6,"Z"),("UpperArm_L",-6),("UpperArm_R",-5),
            ("Forearm_L",11),("Forearm_R",8),("Forearm_L",23,"Z"),("Forearm_R",-22,"Z"),
            ("Thigh_L",adjust),("Thigh_R",adjust),("Foot_L",4+adjust),("Foot_R",4+adjust))
    return put(v,slot,(x,z),facing(u-x,w-z),"sit",joints,y)


def stroll(v,slot,t):
    assert slot in (3,4)
    a,b=np.asarray(v["lanes"][slot-3])
    speed=.91 if slot==3 else .79
    dwell=(1.65 if slot==3 else 1.25)+.41
    leg=np.linalg.norm(b-a)/speed
    if int(t/(leg+dwell))%2:a,b=b,a
    fraction=min(1,t%(leg+dwell)/leg)
    position=a+(b-a)*fraction
    yaw=facing(*(b-a))
    if fraction>=1:
        if slot==3 and v["id"] in (0,1,3):
            yaw=90 if v["id"]==1 else 180
        return put(v,slot,position,yaw,joints=OFFER if slot==3 else IDLE)
    return put(v,slot,position,yaw,"walk",STROLL)


def home(v,t):
    for slot,path in enumerate(v["walks"]):
        k=round(t/.05)
        xz=np.asarray(path[k])
        direction=np.asarray(path[k+1])-xz
        if np.linalg.norm(direction)<.0001:
            put(v,slot,xz,42 if slot==0 else -48,joints=IDLE)
        else:
            put(v,slot,xz,facing(*direction),"walk",STROLL)
    for slot,friend in ((2,3),(3,2)):
        xz=np.asarray(v["lanes"][slot+3][0])
        forward=np.asarray(v["lanes"][friend+3][0])-xz
        put(v,slot,xz,facing(*forward),joints=OFFER if slot==2 else IDLE)
    # The reader on the far side of the planter stays outside these shots.


def path(v,slot,t):
    q=next(x for x in v["paths"] if x["slot"]==slot)
    return at_time(q,t)


def family(v):
    for role,friend in ((7,8),(8,7)):
        xz=np.asarray(v["lanes"][role-3][0])
        toward=np.asarray(v["lanes"][friend-3][0])-xz
        put(v,role,xz,facing(*toward),joints=OFFER if role==7 else IDLE)


def coffee(v,t,name,parts,objects):
    # Use the cast and service counter of the selected rehearsal. A south
    # order carries the mug and its one print with it, leaving the spare.
    items=[o for p,o in zip(parts,objects) if p.label in ("RoutineProps/mug","Cup print")
           and np.linalg.norm(p.bounds.mean(0)-(-4.12,1.204,5.10))<.2]
    assert len(items)==2
    origin=world((-4.12,1.204,5.10))
    if name=="cafe_order":
        for o in items:o.hide_render=True
        stroll(v,3,t)
        stroll(v,4,t)
        put(v,1,v["marks"][1],140,joints=IDLE)
        rig=put(v,2,path(v,2,t),-11,joints=(("Spine",12),("Head",18),("Forearm_L",-14)))
        target=rig.matrix_world.inverted()@world((7.85,.814,3.99))
        hand(rig,"R",target+Vector((.067,.084,.056)),Vector((-.36,-1,-.44)))
        return
    if name=="cafe_pickup":
        family(v)
        rig=put(v,0,path(v,0,t),-96,joints=(("Spine",9),("Head",17),("Forearm_L",-15)))
        target=world((-7.8,.996,-16.21))
        wrist=rig.matrix_world.inverted()@target+Vector((.061,.084,.049))
        hand(rig,"R",wrist,Vector((-.36,-1,-.44)))
    else:
        family(v)
        bench(v,13)
        bench(v,14)
        put(v,11,v["lanes"][8][0],facing(-3.62,1.82),joints=OFFER)
        rig=put(v,0,path(v,0,t),180,joints=(("Chest",-6,"Z"),("Head",9,"Z"),("Forearm_L",-11)))
        hand(rig,"R",Vector((.202,-.302,1.090)),Vector((-.235,-.982,.127)))
        target=rig.matrix_world@Vector((.155,-.383,1.103))
    for item in items:item.location+=target-origin


def lunch(v,t,parts,objects):
    # After their two independent counter errands, both adults are carrying
    # their own tray. The measured attachment follows a level two-handed grip.
    for slot,anchor in zip((1,0),north_anchors(1)):
        xz=path(v,slot,t)
        rig=put(v,slot,xz,180,joints=(("Head",6,"Z"),("Spine",3)))
        height=.605*v["cast"][slot]["height"]
        for side,sign in (("L",-1),("R",1)):
            hand(rig,side,Vector((.17*sign,-.293,height-.035)),Vector((-.43*sign,-.91,.12)))
        target=rig.matrix_world@Vector((0,-.364,height))
        items=[o for p,o in zip(parts,objects)
               if p.label in ("RoutineProps/plate-rectangle","RoutineProps/sandwich","Clementine","Sandwich sleeve")
               and np.linalg.norm(p.bounds.mean(0)-anchor)<.19]
        assert len(items)==4
        for item in items:
            item.location+=target-world(anchor)
    stroll(v,3,t)
    stroll(v,4,t)
    bench(v,15)
    bench(v,16)


def trolley():
    # Direct dimensions from RoutineStations.DispatchTrolley and loaded item 3.
    for x in (-.21,.21):
        for z in (.08,.43):
            yield block("Caster",(x,.063,z),(.12,.027,.12),"charcoal",(0,0,90),True)
        yield block("Handle upright",(x,.50,0),(.033,.74,.033),"metal")
    yield block("Parcel platform",(0,.15,.25),(.50,.065,.60),"enamel")
    yield block("Grip",(0,.86,0),(.46,.044,.044),"charcoal")
    yield prop(3,(0,.30,.26),floor=.1825)


def parcel(v,t):
    a,b=np.asarray(v["lanes"][0])
    x,z=a+(b-a)*min(1,t*.91/np.linalg.norm(b-a))
    rig=put(v,3,(x,z),90,"walk",(("Spine",6),("Head",-4)))
    grip=.593*v["cast"][3]["height"]
    for side,sign in (("L",-1),("R",1)):
        hand(rig,side,Vector((.164*sign,-.308,grip+.04)),Vector((0,-1,-.43)))
    transform=affine((x+.376,0,z),(0,90,0),(1,grip/.86,1))
    for piece in trolley():
        build(piece.place(transform),None)
    put(v,2,v["marks"][2],127,joints=OFFER)
    put(v,0,path(v,0,t),-51,"walk",STROLL)
    stroll(v,4,t)


def workshop(v,t):
    put(v,1,v["marks"][1],191,joints=OFFER)
    put(v,2,path(v,2,t),22,joints=(("Spine",6),("Head",13),("UpperArm_R",-19),("Forearm_R",-40)))
    stroll(v,3,t)
    stroll(v,4,t)


def alpine(v,t):
    put(v,1,v["marks"][1],-35,joints=IDLE)
    put(v,2,path(v,2,t),20,joints=(("Head",8),("UpperArm_L",-12),("Forearm_L",-29)))
    stroll(v,3,t)
    stroll(v,4,t)
    bench(v,16)


@contextmanager
def people(v,shot,t,parts,objects):
    before=set(bpy.context.scene.objects)
    state=[(obj,obj.location.copy(),obj.hide_render) for obj in objects]
    try:
        if v["id"]<0:
            home(v,t)
        elif v["id"]==0:
            coffee(v,t,shot.id,parts,objects)
        elif v["id"]==1:
            lunch(v,t,parts,objects)
        elif v["id"]==2:
            parcel(v,t)
        elif v["id"]==3:
            workshop(v,t)
        else:
            alpine(v,t)
        bpy.context.view_layer.update()
        yield
    finally:
        for obj,position,hidden in state:
            obj.location=position
            obj.hide_render=hidden
        for obj in set(bpy.context.scene.objects)-before:
            bpy.data.objects.remove(obj,do_unlink=True)
        bpy.context.view_layer.update()
