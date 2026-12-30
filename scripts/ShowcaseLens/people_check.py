"""Measure projected supplied cast at the specific instants shown in the study."""
from __future__ import annotations

import argparse

import bpy
import numpy as np

from paths_cast import DOC, SEEDS, visits
from scan import table
from sets import location,read_fbx
from framing import SHOTS
from studio import setup,set_eye
from visitors import people


# Selected subjects whose upper bodies are part of the intended composition.
# Other lane visitors may enter and leave the edge, particularly by the portal.
SELECTED={
    "hub_approach":(2,3),
    "hub_ring":(),
    "hub_preview":(0,),
    "cafe_order":(1,2,4),
    "cafe_pickup":(0,7,8),
    "cafe_arrival":(0,13),
    "relay_lunch":(0,16),
    "parcel_floor":(3,),
    "workshop_guard":(2,3),
    "ridge_refuge":(1,2,3),
}


def measure(scene,shot,slot,v):
    graph=bpy.context.evaluated_depsgraph_get()
    lens=scene.camera
    project=lens.calc_matrix_camera(graph,x=1152,y=648)@lens.matrix_world.inverted()
    rig,=[o for o in scene.objects if o.type=="ARMATURE" and o.get("lens_slot")==slot]
    screens=[]
    for obj in scene.objects:
        if obj.type!="MESH" or obj.get("lens_slot")!=slot or obj.hide_render:continue
        mesh=obj.evaluated_get(graph)
        positions=np.empty((len(mesh.data.vertices),3),np.float32)
        mesh.data.vertices.foreach_get("co",positions.ravel())
        clip=np.column_stack((positions,np.ones(len(positions))))@np.array(project@mesh.matrix_world).T
        assert np.all(clip[:,3]>.39),(shot.id,slot,"Near clip")
        screens.append(.5+.5*clip[:,:2]/clip[:,3:4])
    uv=np.concatenate(screens)
    assert np.isfinite(uv).all()
    # Solid first hit towards the head bone. Hidden LOD or clothing belongs
    # to the same person. This tests geometry, independent of transparency.
    eye=lens.matrix_world.translation
    b=rig.pose.bones["Head"]
    aim=rig.matrix_world@((b.head+b.tail)*.5)
    hit,point,_,_,obj,_=scene.ray_cast(graph,eye,(aim-eye).normalized(),distance=(eye-aim).length+.04)
    if not hit:raise ValueError(f"No head sample for {shot.id} / {slot}")
    owner=obj.find_armature()
    clear=bool(owner and owner.get("lens_slot")==slot)
    name=v["cast"][slot]["name"]
    bounds=np.r_[uv.min(0),uv.max(0)]
    print(shot.id,name,slot,bounds.round(3),"visible" if clear else "behind "+obj.name)
    return dict(id=shot.id,slot=slot,character=name,
                left=f"{bounds[0]:.3f}",bottom=f"{bounds[1]:.3f}",
                right=f"{bounds[2]:.3f}",top=f"{bounds[3]:.3f}",head_ray="clear" if clear else "blocked")


def main(ids,write):
    roster=visits()
    results=[]
    assert set(SELECTED)=={s.id for s in SHOTS}
    for i in ids:
        v=roster[i]
        parts=location(i)
        scene,objects=setup(i,parts,1152,1)
        for shot in SHOTS:
            if shot.scene!=i:continue
            t=set_eye(scene,shot,shot.preview)
            with people(v,shot,t,parts,objects):
                for slot in SELECTED[shot.id]:
                    results.append(measure(scene,shot,slot,v))
        read_fbx.cache_clear()
    for item in results:
        assert item["head_ray"]=="clear",item
        assert min(float(item["left"]),1-float(item["right"]),1-float(item["top"]))>=.02,item
        if item["id"]!="hub_preview":
            assert float(item["bottom"])>=.02,item
    if tuple(ids)==tuple(SEEDS):
        table(DOC/"People.csv",results,write)
        print(f"PASS {len(results)} selected head rays and projected mesh bounds")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions. Remove -O.")
    p=argparse.ArgumentParser()
    p.add_argument("rooms",nargs="*",type=int)
    p.add_argument("--write",action="store_true",help="Update the measured framing table.")
    args=p.parse_args()
    if args.rooms and args.write:p.error("Use all rooms before writing.")
    main(args.rooms or SEEDS,args.write)
