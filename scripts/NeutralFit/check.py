#!/usr/bin/env python3
"""Audit walk, pickup, gesture, prop fit and neutral restoration on the reimported actor and clothing."""

import argparse
from collections import Counter
import json
import math
import sys

sys.dont_write_bytecode = True
import bpy
import numpy as np

from venue_pose import ARMS, MOBILES, NEUTRAL, PICKUPS, ROOT, Stage, meal, spread
from venue_props import collisions, gap, held, item, place
from worker import ADULTS

PROFILES = ("Cafe", "Dining", "Road", "Workshop", "Trail")
HEIGHT = (0.053, 0.026, 0.165, 0.017, 0.008)


def source_contract():
    root = ROOT / "New Unity Project/Assets/Practice/Scripts"

    def read(name):
        return "".join((root / (name + ".cs")).read_text().split())

    live = read("Cast/PulseCastActor")
    hooks = [
        "GalleryWalk?.Pose(false);",
        "RetargetVenueArms(dt);",
        "AnimateActivity(dt);",
        "ClearTorso();",
        "UpdateClinicalPresentation();",
        "routine.AlignCastProp(this);",
        "AlignVenueProp(dt);",
    ]
    assert sorted(hooks, key=live.index) == hooks
    assert live.index("CaptureVenueArms();") < live.index("joint.Apply();")
    assert "AnimateHeldItem(t,w)" in read("Cast/PulseCastActor.Motion")
    rig = read("Cast/PulseCastActor.Neutral")
    assert all(
        k in rig
        for k in (
            "patient&&room.EmergencyActive",
            "if(seated||",
            "if(Member.Infant)return;",
            "outward*1.5f-up*.92f-front*.78f",
            "arm.RelaxTwist(blend)",
            "returnactivity==VenueActivity.Working;",
        )
    )
    assert "ArmPose=newVenueArmPose(left,carry,reach,support,gesture);" in read("RoutineWalker")
    routine = read("ScenarioRoutine")
    assert "Floor(-7.34f,-16.17f)" in routine and "PeerLanding()" in routine
    assert read("RoutineStations").count('"Sandwich",center+Vector3.up*.029f') == 2
    assert "CrowdProp(id,transform," in read("ScenarioRoutine.Crowd")


def check_actor(name, level, dense):
    actor = Stage(name, level)
    adult = name in ADULTS
    result = Counter()
    failures = []
    minimum = 1.0
    max_angle = max_gap = 0.0
    modes = [
        ("idle", 0.0, 0.0),
        ("walk", 0.47, 0.0),
        ("walk", -0.47, 0.0),
        ("walk", 1.0, 0.0),
        ("walk", -1.0, 0.0),
        ("idle", 0.0, 0.9),
    ]
    if dense:
        modes.extend([("walk", 0.78, 0.50), ("walk", -0.78, 0.50), ("walk", 0.15, 0.25)])
    profiles = [(0, None, "Neutral"), (4, "Cold", "Neutral")]
    if adult:
        profiles.extend([(-1, None, None), (0, "Cafe", "Neutral"), (2, "Work", "Neutral")])
    for case, style, clip in profiles:
        actor.outfit(case, style, clip)
        for kind, swing, talk in modes:
            for parity in (-1, 1):
                for corrected in (False, True):
                    actor.animate(
                        kind,
                        frame=1,
                        swing=swing,
                        gesture=talk,
                        axis=parity,
                        correct=corrected,
                        spread=spread(actor),
                    )
                    sides = actor.contacts()
                    tag = ("new" if corrected else "former") + ("Reflected" if parity < 0 else "SameParity")
                    result[tag + "Samples"] += 1
                    if any(sides):
                        result[tag + "Hits"] += 1
                        if corrected:
                            failures.append([case, style, kind, swing, talk, parity, *sides])
    for case in range(5) if adult else []:
        actor.outfit(case)
        actor.animate("raw")
        baseline = np.asarray([actor.point(k) for k in ARMS + ["Head", "Hips", "Foot_R", "Foot_L"]])
        actor.moment = 0.68
        kind = "load" if case in (1, 2, 4) else "carry"
        for model in [case, "trolley", "delivery"] if case == 2 else [case]:
            act = kind if model == case else model
            actor.animate(act, spread=spread(actor))
            objects = item(model)
            place(objects, actor, act)
            cs = collisions(actor, objects)
            distance = max(gap(actor, objects)[-1 if act == "carry" else 0 :])
            max_gap = max(max_gap, distance)
            result["held"] += 1
            if any(actor.contacts()) or cs.get("Torso", 0) or distance > 7.0:
                failures.append([case, act, "held", cs, distance])
            if case in (0, 1, 4):
                for seconds in (0.19, 0.36, 0.48, 0.6, 0.8, 0.95) if dense else (0.95,):
                    actor.animate(kind, spread=spread(actor), post=lambda x: meal(x, seconds))
                    held(actor, objects)
                    cs = collisions(actor, objects)
                    result["mealsAndReading"] += 1
                    if any(actor.contacts()) or cs.get("Torso", 0):
                        failures.append([case, "meal", seconds, *actor.contacts(), cs])
                    if seconds >= 0.9:
                        distance = max(gap(actor, objects)) if case == 4 else gap(actor, [objects[-1]])[-1]
                        max_gap = max(max_gap, distance)
                        if distance > 7.0:
                            failures.append([case, "meal", distance])
            for o in objects:
                bpy.data.objects.remove(o, do_unlink=True)

        # The station check uses a flat counter extending 182 mm from the item
        # towards the actor. This is an envelope, independent of prefab collision.
        for station, (d, y) in enumerate(PICKUPS[case]):
            previous = None
            samples = np.arange(0, 1.081, 0.02) if dense else (0.0, 0.14, 0.3, 0.48, 0.68, 0.8, 0.96, 1.08)
            for sec in samples:
                actor.moment = float(sec)
                kind = "pickup" if sec <= 0.68001 else "lift"
                actor.animate(kind, frame=1, spread=spread(actor), station=station)
                points = actor.geometry()
                hits = actor.contacts(points)
                result["counterPoses"] += 1
                if any(hits):
                    failures.append([case, station, round(sec, 3), "torso", *hits])
                for side in ("Arm_L", "Arm_R"):
                    pts = points[np.unique(actor.indices[side])]
                    pts = pts[pts[:, 1] < -d + 0.182]
                    if len(pts):
                        clearance = float(pts[:, 2].min()) + HEIGHT[case] - y
                        minimum = min(minimum, clearance)
                        if clearance < -0.002:
                            failures.append([case, station, round(sec, 3), side, round(clearance, 5)])
                now = [actor.bones[k].matrix.to_quaternion() for k in ARMS]
                if previous is not None and dense:
                    shift = max(
                        math.degrees(2 * math.acos(min(1.0, abs(a.dot(b))))) for a, b in zip(now, previous)
                    )
                    max_angle = max(max_angle, shift)
                    if shift > 50.0:
                        failures.append([case, station, round(sec, 3), "angular jump", round(shift, 1)])
                previous = now
        actor.animate("raw")
        restored = np.asarray([actor.point(k) for k in ARMS + ["Head", "Hips", "Foot_R", "Foot_L"]])
        assert np.max(abs(baseline - restored)) < 0.00001
        result["fullResets"] += 1
    print(
        "FIT",
        name,
        level,
        dict(result),
        "gaps",
        round(max_gap, 2),
        "mm",
        "issues",
        len(failures),
        flush=True,
    )
    return dict(
        person=name,
        lod=level,
        counts=result,
        clearanceMM=round(1000 * minimum, 2) if adult else None,
        worstDegrees=round(max_angle, 1) if dense and adult else None,
        largestGapMM=round(max_gap, 2),
        issues=failures,
    )


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--full", action="store_true", help="Both mesh levels and pickup motion at 50 Hz")
    p.add_argument("--name", choices=MOBILES)
    args = p.parse_args()
    source_contract()
    rows = [
        check_actor(n, l, args.full)
        for l in ((0, 1) if args.full else (0,))
        for n in ([args.name] if args.name else MOBILES)
    ]
    totals = sum((Counter(r["counts"]) for r in rows), Counter())
    NEUTRAL.mkdir(parents=True, exist_ok=True)
    filename = (args.name or "neutral") + ("-full" if args.full else "-sample") + ".json"
    (NEUTRAL / filename).write_text(json.dumps(dict(totals=totals, rows=rows), indent=2))
    print("TOTAL", dict(totals))
    bad = [r["person"] for r in rows if r["issues"]]
    if bad:
        raise SystemExit("Review failed for " + ", ".join(bad))


if __name__ == "__main__":
    main()
