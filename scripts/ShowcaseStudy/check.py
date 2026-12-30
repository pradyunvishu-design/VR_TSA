"""Rehearsal timing and static shot placement. No Editor, recordings or saved results."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

import numpy as np

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "DiscoveryStudy"))
from visits import ASSETS, SCRIPTS, code, qa, read
from world import FACES, UP, Rays, Room, boundary, scenes

SOURCES = """
ScenarioCatalog Encounter Incidents/CaseMetrics Incidents/OrientationWalk
Incidents/ActivityCadence Incidents/PatientCourse Incidents/EmergencyDirector
Incidents/WitnessResponse Cast/CastRoster Interface/PanelMode Communication/CommandGrammar
Communication/Exchange Communication/PracticeDial Care/InjectorPractice Care/VisualCheck
Care/BandPractice Care/AirwayPractice Care/PocketMechanism Care/PressurePractice
Care/TrailPractice Care/RecoveryPractice
""".split()

# World-space film framing proxies in metres, not anatomical contact selectors.
PROBES = np.array([(0, 1.54, 0), (0, 1.17, 0), (0, 1.28, 0), (.22, .70, 0),
                   (.23, 1.03, -.16), (.21, 1.22, 0), (0, 1.25, .1), (0, 1.05, -.16)])
BODY = np.array([(0, .06, 0), (.2, .06, 0), (0, .06, .2), (-.2, .06, 0), (0, .06, -.2)])


def verify_sources():
    # Guard values that are shared with Unity-facing code outside the portable sample.
    required = {
        "RoutineWalker.cs": ("rotation,initialRotation,220f*dt",),
        "PracticeSpatialQa.cs": ("newVector3(0,.35f,-.95f)", "-.85f*forward",
                                 "-.47f*forward+.78f*Vector3.Cross(Vector3.up,forward)"),
        "Communication/RoomTalk.Input.cs": ("room.Visit.seed+3",),
        "Cast/PulseCastActor.Airway.cs": ("1.65f*dt",),
        "Care/TreatmentManager.Airway.cs": ("actor.DinerBend<.10f", "actor.DinerBend>.90f"),
        "Care/TreatmentManager.Band.cs": ("frame.dt,room.elapsed,room.Visit.story",),
        "PracticeRoom.Orientation.cs": ("ActivityCadence.MinimumActivity", "opportunity.Advance"),
        "PracticeRoom.Care.cs": ("handoff.Confirm(elapsed)",),
    }
    for name, fragments in required.items():
        src = "".join(read(SCRIPTS / name).split())
        for part in fragments:
            assert part in src, f"Review rehearsal assumptions in {name}: {part}"
    root = ASSETS.parents[1]
    build = read(root / "ProjectSettings/EditorBuildSettings.asset")
    enabled = re.findall(r"enabled: 1\s+path: (.*)\n\s+guid: (\w+)", build)
    ids = {Path(k).stem for k, _ in enabled}
    names = {"TrainingHub", "FIRST180_Lobby", *re.findall(r'scene="(\w+)"', read(SCRIPTS / "ScenarioCatalog.cs"))}
    assert ids == names and len(enabled) == 7, "Expected the seven shipped scenes"
    for scene, guid in enabled:
        asset = root / scene
        assert asset.exists() and ("guid: " + guid) in read(Path(str(asset) + ".meta")), scene


def timing():
    # The existing extractor reuses the real route and crossing code with value-type substitutions.
    old = qa.WORK
    try:
        with TemporaryDirectory(prefix="pulse-rehearsal-") as folder:
            qa.WORK = Path(folder)
            route = qa.WORK / "Routes.cs"
            route.write_text(code(), encoding="utf-8")
            sources = [SCRIPTS / (name + ".cs") for name in SOURCES]
            sources += [route, HERE / "Rehearsal.cs", HERE / "Procedures.cs"]
            refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
            exe = qa.WORK / "Rehearsal.dll"
            qa.compile_cs(exe, sources, refs, [], executable=True)
            exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
                "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
            result = subprocess.run([str(qa.DOTNET), str(exe)], cwd=folder, env=qa.environment(),
                                    capture_output=True, text=True, encoding="utf-8")
    finally:
        qa.WORK = old
    shots = {}
    for line in result.stdout.splitlines():
        if not line.startswith("SHOT "):
            print(line)
            continue
        room, seed, at, other, extra = map(int, line.split()[1:])
        shots[(room, seed)] = (at, other, extra)
    if result.returncode:
        raise SystemExit(result.stderr or "Failed to run the rehearsal fixture")
    assert len(shots) == 4
    return shots


def clear(eye, target, room, solids, rays):
    floor = np.array([[eye[0], 0, eye[2]]])
    if any(box.blocked(floor)[0] for box in solids):
        return False
    base = floor + BODY
    if not room.art.clear(base, base + UP*1.82).all():
        return False
    ends = target + PROBES
    start = np.broadcast_to(eye, ends.shape)
    return bool(rays.clear(start, ends).all() and room.art.clear(start, ends).all())


def place(shots, angles):
    source = scenes()
    for i in range(5):
        room = Room(i, source)
        solids = [b for b in room.boxes if not b.trigger and not b.name.startswith("patient ")
                  and b.name not in ("Visitor lane", "Tool body")]
        rays = Rays([box.vertices[FACES] for box in solids])
        marks = [np.array((x, 0., z)) for x, z in room.marks]
        for mark in marks:
            near = (.45, 1.65, -13.7) if mark[2] < -11 else (0, 1.65, -4.55)
            views = [near, mark + (0., 1.55, -.95)]
            if i == 1:
                # QA offsets for an adult facing -Z. The live stance follows the animated actor.
                views.extend([mark + (-.78, 1.52, .47), mark + (0., 1.52, .85)])
            for eye in views:
                assert clear(np.asarray(eye), mark, room, solids, rays), (room.name, mark, eye)
        for (venue, seed), (at, other, extra) in shots.items():
            if venue != i:
                continue
            occupied = solids + [boundary("Second patient", marks[j]+.92*UP, (.64, 1.84, .52))
                                 for j in (other, extra)]
            view = Rays([box.vertices[FACES] for box in occupied])
            for distance in (1.18, 2.20):
                valid = []
                for yaw in range(-180, 180, 15):
                    r = np.radians(yaw)
                    eye = marks[at] + (np.sin(r)*distance, 1.52, np.cos(r)*distance)
                    if clear(eye, marks[at], room, occupied, view):
                        valid.append(yaw)
                print(f"{room.name} {seed} at {distance:.2f} m: {len(valid)}/24" +
                      (f" clear yaw {valid}" if angles else ""))
                if (venue, seed) in ((0, 41), (1, 655)):
                    assert len(valid) == 24, "Check the planned capture view"
    print("PASS static probes for 40 marks, both Relay Hall stance offsets and selected camera rings")


def main():
    if not __debug__:
        raise SystemExit("Enable assertions. Remove -O.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--timing-only", action="store_true", help="Skip the static venue import.")
    parser.add_argument("--angles", action="store_true", help="Print clear yaw angles measured from +Z.")
    args = parser.parse_args()
    verify_sources()
    shots = timing()
    if not args.timing_only:
        place(shots, args.angles)


if __name__ == "__main__":
    main()
