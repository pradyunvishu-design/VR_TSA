"""PULSE practice-only discovery survey. Run using the TeleportSurvey Python environment."""
from __future__ import annotations

from collections import Counter
from dataclasses import dataclass
import re

import bpy
import numpy as np

from visits import ASSETS, SCRIPTS, read, visits
from route import walk
from world import FACES, Room, Rays, scenes, norm, unit

SAMPLES = 1024
SPOTS = ((0., -18.5), (0., -10.5), (0., -7.5), (0., -4.5))
# Exclude stress proxies that reserve all actors or landmarks at once.
IGNORE = {"Visitor lane", "Seated visitor", "Register", "Trail map"}


def skeletons(names):
    # Vertical Z in Blender. Central joints only, lean/pose in a running player may differ.
    result = {}
    for name in sorted(set(names)):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(ASSETS / "Resources/PulseCast" / (name+".fbx")))
        rig, = [o for o in bpy.data.objects if o.type == "ARMATURE"]
        def point(joint):
            x, y, z = rig.matrix_world @ rig.data.bones[joint].head_local
            return (x, z, y)
        head, chest = point("Head"), point("Chest")
        assert 1.30 < head[1] < 1.88 and .88 < chest[1] < head[1]
        result[name] = np.array([head, chest, (0., 1.28, 0.)])
    return result


def verify(label, filename, snippets):
    source = re.sub(r"\s+", "", read(SCRIPTS / filename))
    for clause in snippets:
        if re.sub(r"\s+", "", clause) not in source:
            raise AssertionError(f"Check {label} assumptions for {filename}: {clause}")


def guard():
    verify("projection", "PracticeRoom.cs", [
        "actor.Head.position", "actor.Chest.position", "onset?1.28f:1.2f",
        "screen.z<=eye.nearClipPlane", "screen.x<.27f||screen.x>.71f||screen.y<.15f||screen.y>.83f",
        "Physics.Linecast(origin,subject", "QueryTriggerInteraction.Ignore", "3.2f*3.2f"])
    # The historical projection below is an upper bound. Current runtime additionally
    # tests distance, visible panels and the physical top of two opaque fixtures.
    verify("discovery window", "Incidents/OrientationWalk.cs", [
        'const float Radius=9f','new Vector2(.45f,-13.7f)','new Vector2(0,-4.55f)',
        'clearTime>=.15f', 'sightRequired && !seen', 'atStop ? 1f : .8f'])
    verify("arrival", "PracticeRoom.Orientation.cs", [
        "session.landingPreview", "Talk.BusyAtArrival", "Visit.RequiresSight", "opportunity.Advance"])
    verify("sources", "PracticeAudio.cs", [
        'patient,1.05f,14f', 'patient,1.45f,10f', 'patient,.85f,48f',
        'source.minDistance=3f', 'source.spatialBlend=1f', 'AudioRolloffMode.Linear'])
    verify("walking", "Interface/PracticeOptions.cs", ["0=>.55f,1=>.80f,_=>1f"])


@dataclass
class Optics:
    basis: np.ndarray
    near: float
    tangent: float

    def project(self, delta, aspect):
        x, y, z = (delta @ self.basis).transpose(2,0,1)
        size = self.tangent * np.maximum(z, self.near) * 2
        u, v = .5+x/(aspect*size), .5+y/size
        return (z>self.near) & (u>=.27) & (u<=.71) & (v>=.15) & (v<=.83)


def obstruction(room,eye):
    # Room.art creates triangles in Blender object order. This direct probe names
    # what crosses the line from the entrance to 1.50 m on the west concourse mark.
    target = np.array([-3.,1.50,-15.])
    direction = unit(target-eye)
    origins = np.array([eye],np.float32)
    directions = np.array([direction],np.float32)
    distance = room.art.bvh.run(origins,directions,query="DISTANCE")[0]
    if distance>=norm(target-eye):
        return
    index = room.art.bvh.run(origins,directions,query="INTERSECT")[0]
    mesh = [o for o in bpy.data.objects if o.type=="MESH"]
    ends = np.cumsum([len(o.data.loop_triangles) for o in mesh])
    assert ends[-1]==room.art.count
    obj = mesh[np.searchsorted(ends,index,side="right")]
    print("  entry to SW sample hits",obj.name,np.round(eye+distance*direction,3))


def path_clear(rays, eye, points):
    p = points.reshape(-1,3)
    return rays.clear(np.broadcast_to(eye,p.shape),p).reshape(points.shape[:2])


def info(values):
    return "/".join(f"{x:.1f}" for x in np.percentile(values,[5,50,95,100]))


def case_profile(id, data, models, all_scenes):
    room = Room(id, all_scenes)
    scene = all_scenes[id+1]
    cam, = scene.components(20)
    basis, origin, active = scene.world(cam.ref("m_GameObject"))
    assert active and np.isclose(origin[1]-room.spawn[1],1.65)
    optics = Optics(np.array(basis),float(cam.attr("near clip plane")),
                    np.tan(np.deg2rad(float(cam.attr("field of view"))/2)))
    desktop, = scene.components(114, "PracticePlayer")
    headset, = scene.components(114, "VRInteractionManager")
    xr = float(headset.attr("moveSpeed"))
    pc = float(desktop.attr("speed"))
    boxes = [b for b in room.boxes if not b.trigger and not b.name.startswith("patient ")
             and b.name not in IGNORE]
    physics = Rays([b.vertices[FACES] for b in boxes])
    positions = np.array([(x,0.,z) for x,z in room.marks])
    print(f"\n{room.name}   x/z {room.marks}")
    speeds = (("desktop",pc*data["speed"][0]), ("XR",xr*data["speed"][0]), ("slow XR",xr*.55))
    obstruction(room,np.array(origin))
    walk(room,models,physics,data,speeds)
    train = data[data["scored"]==0]
    cert = data[data["scored"]==1]
    for label, v in [("T",train), ("C",cert)]:
        south, peer_south = v["mark"]>=6, v["other"]>=6
        assert len(v)==SAMPLES and len(set(v["mark"]))==8
        assert set(v["label"])=={"A","B","C"} and len(set(v["lead"]))==len(models)
        assert np.all(v["muted"]==1) and np.all(v["audible"]==int(label=="T"))
        assert (v["lead"][1:]!=v["lead"][:-1]).all()
        assert len(set(v["sound"]))==3
        print(f"  {label} begin p05/p50/p95/max {info(v['begin'])}s >18s {sum(v['begin']>18)}"
              f" ready>window {sum(v['ready']+v['reaction'] > v['opening'])}"
              f" southern errand carrier lead {sum(south)}/{sum(south|peer_south)}"
              f" labels {sorted(Counter(map(str,v['label'])).items())}")
    feet = positions[train["mark"].astype(int)]
    points = feet[:,None] + np.stack([models[k] for k in train["lead"]])
    start = np.array(origin)
    for index, xz in enumerate((tuple(start[[0,2]]), *SPOTS)):
        x, z = xz
        floor = room.floor(x,z)[1]
        blocked = [b.name for b in boxes if b.blocked(np.array([[x,floor,z]]))[0]]
        if blocked:
            print("  blocked", xz, sorted(set(blocked)))
            continue
        for height in (1.65,1.2):
            eye = start.copy() if not index else np.array([x,floor+1.65,z])
            eye[1] += height-1.65
            delta = points-eye
            depth = delta @ optics.basis[:,2]
            physical = path_clear(physics, eye, points)
            art = path_clear(room.art, eye, points)
            gate = optics.project(delta, 16/9) & physical
            accepted = np.any(gate, axis=1)
            joint = (gate & art).any(axis=1)
            both = (art & physical).any(axis=1)
            far = norm((feet-eye)[:,[0,2]]) > 14
            small = 1080*.2/(2*optics.tangent*np.maximum(.05,depth[:,0]))
            print(f"  {x:4.1f}/{z:6.2f} eye={height:4.2f}"
                  f" gate16:9 {sum(accepted):4} square {sum((optics.project(delta,1.)&physical).any(axis=1)):4}"
                  f" >14m {sum(accepted & far):4} art gap {sum(accepted & ~joint):4}"
                  f" after turn {sum(both):4} smallest 20cm {np.min(small[accepted],initial=np.inf):4.1f}px"
                  f" visible {sorted(set(train['mark'][accepted].astype(int).tolist()))}")
    listener = start.copy()
    distance = norm((positions-listener)[:,[0,2]])
    incident = norm(positions+[0,.85,0]-listener)
    action = np.maximum(0.,distance-3.2)
    print("  entrance horizontal", np.round(distance,2),"m")
    print("  incident relative linear attenuation",np.round(np.clip((48-incident)/45,0,1),3))
    print("  unattended first decline p05/p50/p95/max",info(cert["decline"]),
          "min",np.nanmin(cert["decline"]), "halt", np.nanmin(cert["halt"]) if np.isfinite(cert["halt"]).any() else "none")
    for pace, speed in speeds:
        seconds = action[cert["mark"].astype(int)]/speed
        print(f"  {pace} ideal walk min/max {seconds.min():.1f}..{seconds.max():.1f}s,"
              f" first decline before contact {sum(cert['decline']<seconds)},"
              f" +3s orientation {sum(cert['decline']<seconds+3)}")


def main():
    assert bpy.app.background, "Use a fresh headless Python process"
    print("Baseline uncapped sight vs hypothetical 9 m route. No game or hardware was launched.")
    guard()
    data = visits(SAMPLES)
    models = skeletons(data["lead"])
    print("Patients",", ".join(models),"visits",len(data))
    all_scenes = scenes()
    for i in range(5):
        case_profile(i,data[data["room"]==i],models,all_scenes)


if __name__ == "__main__":
    main()
