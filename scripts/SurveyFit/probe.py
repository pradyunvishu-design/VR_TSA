"""Reimport the practice models and measure visible field-check regions in memory."""
from __future__ import annotations

import math
import os
from pathlib import Path
import re
import sys

sys.dont_write_bytecode = True
for variable in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS", "VECLIB_MAXIMUM_THREADS"):
    os.environ[variable] = "1"

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(SCRIPTS))
from FirstContact.check import ADULTS, bend_pose, diner_settings, scene_inputs
from check_scenes import CASES, REF, parse_scene, require
from rig import CAST, PRACTICE, coords
from review import DEFAULT_OUTPUT, load, pose, wear
from verify_clearance import skin
sys.path.insert(0, str(SCRIPTS / "PressureFit"))
from worker import WARDROBE, Worker
from instruments import Instrument
from measure import Patch, fit, trees
from PressureFit.check import require_runtime

import bpy
from mathutils import Vector
import numpy as np

from survey_metrics import report, verify_runtime
from static_routes import check_positions


def scene(index):
    """Resolve each runtime clip against the actual scene's lead animation references."""
    label, source, takes, eye, fov, _ = scene_inputs(index)
    docs = parse_scene((PRACTICE / "Scenes" / (label + ".unity")).read_text(encoding="utf-8-sig"))
    roots = {d.ref("m_GameObject"): d.attr("patientId") for d in docs.values()
             if d.kind == 114 and "Practice.PracticePatient" in d.fields}
    transforms = {d.ref("m_GameObject"): d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields}
    pressure = []
    for target in docs.values():
        if target.kind != 114 or "Practice.TreatmentTarget" not in target.fields or "pressure" not in target.items("actions"):
            continue
        obj = target.ref("m_GameObject")
        require(target.attr("m_Enabled") == "1", "Disabled pressure target")
        while obj not in roots:
            require(docs[obj].attr("m_IsActive") == "1", "Inactive pressure target")
            parent = REF.match(transforms[obj].attr("m_Father"))[1]
            obj = docs[parent].ref("m_GameObject")
        require(docs[obj].attr("m_IsActive") == "1" and roots[obj] == target.attr("patientId"),
                "Pressure target inactive or belongs to another patient")
        pressure.append(roots[obj])
    require(sorted(pressure) == ["0", "1", "2"], label + " missing or duplicate pressure bindings")
    lead, = [d for d in docs.values() if d.kind == 114 and "Practice.PracticePatient" in d.fields
             and d.attr("patientId") == "0"]
    player, = [d for d in docs.values() if d.kind == 114 and "Practice.CasePatientAnimation" in d.fields
               and d.ref("m_GameObject") == lead.ref("m_GameObject")]
    meta = Path(str(source) + ".meta").read_text(encoding="utf-8-sig")
    require(math.isclose(eye, 1.65) and math.isclose(fov, 70), label + " camera changed")
    guid = re.search(r"^guid: (\w+)", meta, re.M)[1]
    for key in ("careReaction", "relief", "monitor", "followUp"):
        if player.attr(key) == "{fileID: 0}":
            continue
        require(guid in player.attr(key), "Animation source changed for " + key)
        clip = re.search(r"takeName: [^\n]+\|([^\n]+)\s+internalID: " + player.ref(key) +
                         r"\s+firstFrame: 0\s+lastFrame: (\d+)", meta)
        require(clip, label + " cannot resolve " + key)
        takes[key] = (clip[1], int(clip[2]))
    return source, takes


class Surface:
    """Trace measured front landmarks on skinned head and shirt geometry, excluding arms."""

    def __init__(self, body, rig, name, worker, index):
        self.body = body
        self.bones = rig.pose.bones
        outfit = "Work" if worker else "Cold" if index == 4 else None
        self.gear = worker.uniform if worker else wear(rig, WARDROBE, name)["Cold_LOD0"] if index == 4 else None
        torso, _ = skin(body)
        triangles = torso[outfit]
        if self.gear:
            triangles = np.concatenate((triangles, skin(self.gear) + len(body.data.vertices)))
        self.torso = Patch(triangles)
        weights = {g.index for g in body.vertex_groups if g.name == "Head"}
        selected = np.array([any(g.group in weights and g.weight > .5 for g in v.groups)
                             for v in body.data.vertices])
        faces = np.array([list(t.vertices) for t in body.data.loop_triangles], int)
        self.skull = Patch(faces[selected[faces].all(axis=1)])

        # Invert the artist's rest markers in CastPipeline/rig.py. Use the same
        # formula from a second axis to detect a changed authoring convention.
        head = self.bones["Head"]
        delta = self.bones["AssessmentTarget"].head - head.head
        ratio = (-delta.y - .049) / .097
        require(abs((delta.z + .036) / .074 - ratio) < .002, "Recalibrate face landmarks")
        local = head.matrix.to_quaternion().inverted()
        self.eye = local @ Vector((0., -.097 * ratio, .074 * ratio))
        self.mouth = local @ Vector((0., -.097 * ratio + .004, .027 * ratio))

    def evaluate(self):
        def bone(name):
            return self.bones[name].head.copy()

        deps = bpy.context.evaluated_depsgraph_get()
        body = coords(self.body.evaluated_get(deps).data)
        points = np.concatenate((body, coords(self.gear.evaluated_get(deps).data))) if self.gear else body
        torso, skull = self.torso(points), self.skull(body)
        head, chest, neck = bone("Head"), bone("Chest"), bone("Neck")
        shirt = bone("ClothingTarget")
        row = dict(head=head, chest=chest, neck=neck, face=bone("AssessmentTarget"), shirt=shirt)
        axis = (neck - chest).normalized()
        front = ((shirt - chest) - axis.dot(shirt - chest) * axis).normalized()
        for key, ratio in (("sternum", .28), ("lower", .08)):
            centre = chest + (neck - chest) * ratio
            row[key] = torso.ray_cast(centre + front * .4, -front, .45)[0]

        rot = self.bones["Head"].matrix.to_quaternion()
        eyes, mouth = head + rot @ self.eye, head + rot @ self.mouth
        up = (eyes - mouth).normalized()
        front = ((mouth - head) - up.dot(mouth - head) * up).normalized()
        for name, point in (("eyes", eyes), ("mouth", mouth), ("forehead", eyes + (eyes - mouth) * .75)):
            row[name] = skull.ray_cast(point + front * .2, -front, .35)[0]
        require(all(point is not None for point in row.values()), "Missing surface landmark")
        return {key: tuple(point) for key, point in row.items()}


def worker_regions(actor, row, band, pad):
    """Record fitted wound site, actual sleeve/pad surface and visibility of its centre."""
    site = actor.site
    row["pressure"] = tuple(site.pad)
    row["normal"] = tuple(site.n)
    if row["phase"] not in ("careReaction", "holding", "relief", "monitor", "followUp"):
        return
    geometry = trees(actor, *actor.geometry())
    exposed = geometry.pop("cover")
    # The band and secured pad are mutually exclusive outcomes in the road scenario.
    if row["phase"] in ("relief", "monitor", "followUp"):
        band.place(site, locked=True, **fit(actor))
        geometry.update({name: band.tree(name) for name in band.fitted if name != "Riser"})
    overlays = {"sleeve": (exposed,)}
    if pad and row["phase"] != "holding":
        pad.place(site)
        overlays["dressing"] = tuple(pad.tree(k) for k in pad.fitted)
    for key, faces in overlays.items():
        origin = site.pad + site.n * .12
        hits = [face.ray_cast(origin, -site.n, .21) for face in faces]
        nearest = min((hit for hit in hits if hit[0] is not None), key=lambda hit: hit[3])
        row[key] = tuple(nearest[0])

    checks = []
    for yaw in range(-90, 91, 15):
        for height in (.90, 1.20, 1.65):
            # One horizontal metre from the patient's origin, facing the worker.
            eye = Vector((math.sin(math.radians(yaw)), -math.cos(math.radians(yaw)), height))
            toward = (eye - site.pad).normalized()
            front = toward.dot(site.n) > 0.
            blocked = {}
            for kind in overlays:
                target = Vector(row[kind])
                direction = target - eye
                bodies = {k: v for k, v in geometry.items() if kind == "sleeve" or k in ("arm", "hand", "other", "vest")}
                blocked[kind] = any(t.ray_cast(eye, direction.normalized(), direction.length - .017)[0] is not None
                                    for t in bodies.values())
            checks.append((yaw, height, front, blocked))
    row["sight"] = checks


def sample(index, name, source, takes, bend):
    if index in (2, 3):
        worker = Worker(name, index)
        rig, body = worker.rig, worker.body
        band = Instrument("tourniquet_applied")
        pad = Instrument("pressure_applied") if index == 2 else None
    else:
        worker = None
        bpy.ops.wm.read_factory_settings(use_empty=True)
        rig, parts = load(DEFAULT_OUTPUT / (name + ".fbx"))
        body = parts["Body_LOD0"]
        driver, _ = load(source, True)
    surf = Surface(body, rig, name, worker, index)

    def take(phase, frame):
        row = dict(index=index, actor=name, phase=phase, frame=frame, **surf.evaluate())
        if worker:
            worker_regions(worker, row, band, pad)
        return row

    poses = []
    for key, (clip, end) in takes.items():
        action, = [a for a in bpy.data.actions if a.name.endswith("|" + clip)]
        times = {"onset": (.35, .88), "distress": (.05, .35, .62, .90)}.get(key, (.26, .78))
        for fraction in times:
            frame = round(end * fraction)
            if worker:
                strength = .98 if key in ("relief", "monitor", "followUp") else .65 if key == "onset" else 1.
                motion = clip[len("Road" if index == 2 else "Workshop"):]
                require(worker.actions[motion] == action, "PressureFit driver mismatch")
                worker.sample(motion, frame, strength, 0.)
            else:
                pose(rig, driver, action, frame)
            poses.append(take(key, frame))
            if index == 1 and key == "distress":
                bend_pose(rig, CAST[name][1], bend, 1., 0.)
                poses.append(take("supported", frame))
            elif worker and key == "careReaction":
                worker.sample("Pressure", frame, 1., 1.)
                poses.append(take("holding", frame))
    return poses


def run():
    require(bpy.app.background, "Run in an isolated Python process")
    require_runtime()
    require(len(ADULTS) == 7, "Review adult roster")
    _, bend, _ = diner_settings()
    rows = []
    for index, (name, _, _) in enumerate(CASES):
        source, clips = scene(index)
        prior = len(rows)
        for actor in ADULTS:
            rows.extend(sample(index, actor, source, clips, bend))
        print(f"{name} • {len(rows)-prior} poses • {', '.join(v[0] for v in clips.values())}", flush=True)
    report(rows)
    check_positions(rows)
    if "--verify-runtime" in sys.argv:
        verify_runtime(rows)


if __name__ == "__main__":
    run()
