"""Check the two front-of-counter sightlines against the shipped café and actor reimports."""
from pathlib import Path
import re
import sys
import bpy
import numpy as np


def check(scripts, work):
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"ShowcaseLens"))
    import paths_cast
    paths_cast.WORK=work
    from sets import location,read_fbx
    from world import Room,Rays,scenes
    room=Room(0,scenes())
    layers=location(0)
    rays=Rays([p.data[:,:,:3] for p in layers if p.mode in ("lit","kit","venue","glass")])
    assert any(p.label=="Switchback espresso bar" for p in layers)
    assert any(p.label=="Counter service" for p in layers)
    cast=(scripts/"Cast/CastRoster.cs").read_text()
    height=[]
    for name,age in re.findall(r'new CastMember\("(\w+)", (\d+),',cast):
        if int(age)<18:
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(scripts.parent/"Resources/PulseCast"/(name+".fbx")))
        rig,=[o for o in bpy.data.objects if o.type=="ARMATURE"]
        height.append(float((rig.matrix_world @ rig.data.bones["Head"].head_local).z))
    assert len(height)==7 and min(height)>1.3
    source=(scripts.parent/"Scenarios/Cafe/CafeActivity.Rhythm.cs").read_text()
    n=0
    for x,staff in ((-7.68,-7.35),(-4.12,-4.13)):
        assert f"new Vector3({staff}f, 1.53f, 6.71f)" in source
        # Approximate the shoulder line as the staff member walks past the
        # same marker. Test the camera target plus seven measured head heights.
        goals=np.array([(staff,h,6.71) for h in [1.53,*height]])
        for h in (1.20,1.65,1.95):
            eye=np.array((x,h,4.18))
            origin=np.broadcast_to(eye,goals.shape)
            sight=rays.clear(origin,goals)
            assert sight.all(),(x,staff,h,goals[~sight])
            assert np.linalg.norm(goals-origin,axis=1).max()<7
            assert not any(b.blocked(np.array([(x,0,4.18)]))[0] for b in room.boxes
                           if not b.trigger and not b.name.startswith("patient ") and b.name!="Visitor lane")
            n+=len(goals)
    group=np.array([-6.291,1.411,5.809])
    distance=np.linalg.norm((room.spawn-group)[[0,2]])
    speed=float(re.search(r"\n  speed: ([0-9.]+)",(scripts.parent/"Scenes/Cafe_Anaphylaxis.unity").read_text())[1])
    assert distance>31 and speed==4.2
    print(f"PASS {n} clear static counter rays. Group {distance:.2f} m from entrance, "
          f"unobstructed shortest time to 7 m at {speed} m/s {(distance-7)/speed:.2f} s.")
    read_fbx.cache_clear()
