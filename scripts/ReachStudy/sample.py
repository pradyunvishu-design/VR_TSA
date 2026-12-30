"""Sample the clinical frames and reconstruct the same body sites as the practice rig."""
from pathlib import Path
import os
import math
import sys
import re

sys.dont_write_bytecode = True
for variable in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS", "VECLIB_MAXIMUM_THREADS"):
    os.environ[variable] = "1"

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(SCRIPTS), str(SCRIPTS / "SurveyFit")]
from SurveyFit.probe import scene
from ClinicalFit.offsets import trainer_offset
from FirstContact.check import ADULTS, bend_pose, diner_settings
from worker import Worker
from measure import fit
from rig import CAST, coords, PRACTICE
from review import clinical_reach, load, pose, DEFAULT_OUTPUT
from clearance import clear_torso
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from picking import angles
import bpy

UP = Vector((0., 0., 1.))
FRONT = Vector((0., -1., 0.))


def landmarks(rig, height, worker=None, *, name, index):
    def p(name):
        return rig.pose.bones[name].head.copy()

    spine, chest = p("Spine"), p("Chest")
    up = (p("Neck") - p("Hips")).normalized()
    front = (FRONT*up.dot(UP) - UP*up.dot(FRONT)).normalized()
    outer = p("Thigh_R") - p("Thigh_L")
    outer.z = 0.
    radius, forward = trainer_offset(name, height, cafe_lead=index == 0)
    thigh = (p("Thigh_R") + p("Shin_R"))*.5 + outer.normalized() * radius + FRONT*forward
    sites = {
        "safety": p("AssessmentTarget"),
        "epinephrine": thigh,
        "pressure": p("WoundTarget"),
        "tourniquet": p("UpperArmTarget"),
        "backblows": chest + up*(.052*height) - front*(.085*height),
        "thrusts": spine.lerp(chest, .15) + front*(.089*height),
        "shelter": p("ClothingTarget"),
        "protect": p("ColdHandTarget"),
    }
    frame = dict(outward=outer.normalized(), brace=chest + front*(.083*height), front=front, up=up, head=p("Head"), chest=chest)
    if worker:
        site = worker.site
        fit_data = fit(worker)
        centre, n = site.centre.copy(), site.outward
        if site.upper:
            lateral, depth = fit_data["offset"]
            # PressureFit.fit has already oriented the fit in the right-handed FBX basis.
            centre += site.toward.cross(n)*lateral - n*depth
        sites["tourniquet"] = centre + n*(fit_data.get("radius", site.band_radius)+.012)
        sites["pressure"] = site.pad
        frame.update(normal=site.n, band=n)
    return {k:tuple(v) for k,v in {**sites, **frame}.items()}


def sample(index):
    source, takes = scene(index)
    _, bend, reaction = diner_settings()
    motion = (PRACTICE / "Scripts/Cast/PulseCastActor.Airway.cs").read_text()
    speed = float(re.search(r"DinerBend = .*?([0-9.]+)f\*dt",motion)[1])
    for name in ADULTS:
        height = CAST[name][1]
        if index in (2, 3):
            worker = Worker(name, index)
            rig = worker.rig
        else:
            worker = None
            bpy.ops.wm.read_factory_settings(use_empty=True)
            rig, parts = load(DEFAULT_OUTPUT / (name + ".fbx"))
            driver, _ = load(source, True)

        clip, end = takes["distress"]
        action, = [a for a in bpy.data.actions if a.name.endswith("|" + clip)]
        phases = [("distress", None, 0.)]
        if index == 1:
            phases = [("initial", None, 0.), ("supported", bend, 0.), ("standing", 0., 0.)]
            for sign in (-1, 1):
                phases.extend((("back pulse", bend, sign*reaction), ("fist pulse", 0., sign*reaction)))
            for frame in (*range(1,13),19,30):
                phases.append((f"bend {frame}",bend,0.))
        for tick in (round(k*end) for k in (.05, .25, .50, .75, .95)):
            for phase, degrees, pulse in phases:
                if worker:
                    worker.sample("Distress", tick, 1., 0.)
                else:
                    pose(rig, driver, action, tick)
                    if degrees is not None:
                        t = min(1.,int(phase.split()[1])*speed/60) if phase.startswith("bend ") else 1.
                        bend_pose(rig, height, degrees, t*t*(3.-2.*t), pulse)
                    else:
                        clinical_reach(rig, index)
                        clear_torso(rig, height, "Cold" if index == 4 else None)
                        bpy.context.view_layer.update()
                row = dict(index=index, name=name, tick=tick, phase=phase, pulse=pulse,
                           **landmarks(rig, height, worker, name=name, index=index))
                if index==1 and phase in ("standing","supported"):
                    row["occlusion"] = silhouette(parts["Body_LOD0"],row)
                yield row


def silhouette(body, row):
    """Distance between each target and the first dressed body surface on its sightline."""
    mesh = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    triangles = [list(t.vertices) for t in mesh.loop_triangles]
    shell = BVHTree.FromPolygons(coords(mesh).tolist(),triangles,all_triangles=True)
    action = "thrusts" if row["phase"]=="standing" else "backblows"
    target = Vector(row[action])
    rays = []
    for height in (1.20,1.65):
        for angle in angles(action):
            yaw = math.radians(angle)
            eye = Vector((1.12*math.sin(yaw),1.12*math.cos(yaw),height))
            delta = target - eye
            _,_,_,first = shell.ray_cast(eye,delta.normalized(),delta.length)
            rays.append((height,angle,delta.length-first if first is not None else 0.))
    return rays


def dimensions():
    """Measure fixed body proportions and local contact offsets from the exported meshes."""
    import numpy as np
    bodies, offsets = {}, {}
    for name in ADULTS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        rig, _ = load(DEFAULT_OUTPUT / (name+".fbx"))
        def p(key):
            return rig.pose.bones[key].head
        arm = (p("UpperArm_R")-p("Forearm_R")).length + (p("Forearm_R")-p("Hand_R")).length
        width = .5*(p("UpperArm_R")-p("UpperArm_L")).length
        # AssessmentTarget is authored 36 mm below the eye plane.
        drop = p("AssessmentTarget").z + .036 - p("UpperArm_R").z
        grip = (p("GripTarget_R")-p("Hand_R")).length
        bodies[name] = (arm+grip,width,drop)

    def markers(subfolder, name):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        fbx = PRACTICE / "Resources" / subfolder / (name+".fbx")
        bpy.ops.import_scene.fbx(filepath=str(fbx),use_anim=False)
        pts = {o.name:np.array(o.matrix_world.translation) for o in bpy.context.scene.objects}
        zero = pts["Origin"]
        basis = np.column_stack([pts[k]-zero for k in ("Right","Up","Forward")])
        return {k:np.linalg.solve(basis,q-zero) for k,q in pts.items()}

    def reach(delta, rotated):
        x,y,z = delta
        local = [x,z,-y] if rotated else [x,y,z]
        return float(np.linalg.norm(np.array(local)+[0,0,.052]))

    for hand in ("Right","Left"):
        pts = markers("ResponderHands",hand)
        for k,form in (("backblows","Press"),("thrusts","Fist"),("support","Press")):
            value = reach(pts["Palm_"+form],k=="backblows")
            if k in offsets:
                assert abs(offsets[k]-value) < .0001
            offsets[k] = value
    for key in ("epinephrine","pressure","tourniquet","shelter","protect"):
        pts = markers("FieldKit",key)
        offsets[key] = reach(pts["Contact"]-pts["Grip"],key in ("pressure","tourniquet","protect"))
    return bodies, offsets
