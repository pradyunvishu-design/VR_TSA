"""Exercise the production witness response, trolley brake and helper pathfinder offline."""
import json
import re
import runpy
import subprocess
import sys
import tempfile
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.dont_write_bytecode = True
sys.path[:0] = [str(HERE.parent / item) for item in ("DiscoveryStudy", "ReachStudy", "ShowcaseLens")]
import visits
from visits import SCRIPTS, qa
from picking import patient
from traces import venues
import paths_cast
from world import Room, scenes, furniture, Rays


def floor_plan(work):
    paths_cast.WORK = work
    room = venues([patient(i) for i in range(5)])[2]
    for b in furniture(2):
        room["items"].append(dict(label=b.name,
            rect=[*b.center[[0, 2]], *b.half[[0, 2]], *b.axes[[0, 2], 0]]))
    for x, _, z, _, _ in paths_cast.benches(2):
        room["items"].append(dict(label="Staff chair", rect=[x, z, .263, .2775, 1, 0]))
    assert len(room["aprons"]) == 2 and len(room["marks"]) == 8
    (work / "floor.json").write_text(json.dumps(room))


def dock():
    from sets import location
    room = Room(2, scenes())
    pieces = [p for p in location(2) if p.mode in ("lit", "kit", "venue", "glass")]
    mesh = [p.data[:, :, :3] for p in pieces]
    static = np.concatenate(mesh)
    boxes = np.stack([box.vertices for box in room.boxes if not box.trigger and
                      not box.name.startswith("patient ") and box.name not in ("Visitor lane", "Seated visitor")])

    # Project the actual reimported triangles and scene obstacles onto the floor.
    # Exclude floor paint and overhead fittings. Dynamic visitors are separate.
    def swept(data):
        lo, hi = data.min(axis=1), data.max(axis=1)
        sel = ((lo[:, 1] <= 1.16) & (hi[:, 1] >= .045) & (lo[:, 0] <= 5) &
               (hi[:, 0] >= -.47) & (lo[:, 2] <= 3.75) & (hi[:, 2] >= 1.05))
        x, z = ((hi[sel] + lo[sel]) * .5)[:, [0, 2]].T
        w, h = ((hi[sel] - lo[sel]) * .5)[:, [0, 2]].T

        # Top-down separating axes. Enlarge the deck by 20 mm laterally and
        # by the measured handle reach range plus 12 mm endpoint tolerance.
        def gap(at, degrees):
            c, s = np.cos(np.radians(degrees)), np.sin(np.radians(degrees))
            dx = x - at - .65 * s
            dz = z - 2.4 - .65 * c
            a, b = .282, .372
            return np.maximum.reduce((
                abs(dx) - a * abs(c) - b * abs(s) - w,
                abs(dz) - a * abs(s) - b * abs(c) - h,
                abs(dx * s + dz * c) - b - w * abs(s) - h * abs(c),
                abs(dx * c - dz * s) - a - w * abs(c) - h * abs(s))).min()

        straight = min(gap(at, side * 90) for at in np.linspace(.88, 3.65, 278) for side in (-1, 1))
        turns = min(gap(end - side * .91 * max(0, angle - 90) / 220, side * 90 - angle)
                    for end, side in ((.88, -1), (3.65, 1)) for angle in range(181))
        return min(straight, turns)

    art, collision = swept(static), swept(boxes)
    assert art > .06 and collision > .06, (art, collision)

    # Check all three staff sightlines against mesh faces, including glass.
    rays = Rays(mesh)
    targets = ((-9.626, -6.195), (1.154, -25.61), (-1.112, -25.586))
    seats = paths_cast.benches(2)
    assert len(seats) == len(targets)
    for (x, _, z, *_), (a, b) in zip(seats, targets):
        src = np.array([[x, y, z] for y in (1., 1.25, 1.35)], "f")
        dst = np.array([[a, 1.05, b]] * 3, "f")
        distance = np.linalg.norm(dst - src, axis=1)
        hits = rays.bvh.run(src, (dst - src) / distance[:, None], query="DISTANCE")
        assert abs(hits - distance).max() < .004
    print(f"PASS dock sweep gaps {art:.3f} m static art and {collision:.3f} m colliders. "
          "9 seated rays reach the desk or window.")


def production(work):
    def source(path):
        return (SCRIPTS / (path + ".cs")).read_text()

    code = source("ScenarioRoutine.Reactions")
    routine = source("ScenarioRoutine")
    motion = source("ScenarioRoutine.Navigation")
    arm = source("Cast/PulseCastActor.Neutral")
    approach = source("Incidents/VenueNavigation")
    # Test the exact two movement gates and handoff. Other witnesses keep
    # their original head turn and activity choice based only on Attending.
    lock = visits.block(code, "if (person.trolley)")
    reserve = visits.block(code, "static void ReserveTrolley(")
    state, = re.findall(r"w\.noticed = response\.Attending[^;]*;", code)
    cue, = re.findall(r"if \((w\.trolley && w\.remaining [^)]+)\) w\.walker\.Face\(w.turn \? Vector3.forward : Vector3.back, dt\);", motion)
    assert code.index("LookForIncident(person.walker") < code.index(lock)
    assert "if (response.Attending)" in visits.block(code, "void Observe(")
    assert "if (w.noticed)" in visits.block(motion, "void MoveWitness(")
    assert motion.index("if (w.noticed)") < motion.index(cue)
    assert routine.count("witness.trolley && !witness.noticed") == 2
    assert "w.trolley && !w.noticed" in arm and "w.trolley || w.carried" in code
    assert "actor.trolley ? .78f : .61f" in motion
    assert "TryApproach(w.walker.Position, entrance, w.walker.Position - entrance, 1.16f" in motion
    assert "w.stationed || w.trolley || w.yielding" in motion
    assert "220f * dt" in source("RoutineWalker")
    assert "Floor(.88f,2.40f), Floor(3.65f,2.40f)" in routine
    assert "null, name, start, end, .91f, 1.65f" in routine
    assert "new Vector3(.50f,.065f,.60f)" in source("RoutineStations")
    helpers = (visits.HERE / "VisitStudy.cs").read_text().split("    static void Main(")[0] + "}\n"
    (work / "Visits.cs").write_text(visits.code())
    (work / "Helpers.cs").write_text(helpers)
    (work / "Brakes.cs").write_text("""
using UnityEngine;
using First180.Practice;
using System.Collections.Generic;
internal sealed class Approach {
    readonly WalkSurface surface;
    readonly List<GroundPoint> path = new();
    public Approach(WalkSurface map) => surface = map;
    """ + approach[approach.index("static GroundPoint Point("):approach.rindex("    }")] + """
}
internal static partial class VisitStudy {
    static bool TurnCart(bool cart, float seconds) {
        var w = (trolley:cart, remaining:seconds);
        return """ + cue + """;
    }
    struct Gate { public bool trolley, noticed; }
    static bool Braked(WitnessResponse response, bool forCare, bool cart) {
        var w = new Gate { trolley = cart };
        """ + state + """
        return w.noticed;
    }
    static bool Park(WalkSurface map, Vector3 worker, Transform cart) {
        var navigation = (Surface:map, test:true);
        var person = (noticed:false, trolley:cart, walker:(Position:worker, test:true));
        """ + lock + """
        return person.noticed;
    }
    """ + reserve + """
}
""")


def run(work):
    qa.WORK = work
    runpy.run_path(str(HERE.parent / "RoomCheck/Parcel/check.py"), run_name="__main__")
    floor_plan(work)
    production(work)
    relevant = ("ScenarioCatalog", "Incidents/ActivityCadence", "Incidents/EmergencyDirector",
                "Incidents/WitnessResponse", "Incidents/WalkSurface", "Incidents/WalkingMap", "Cast/CastRoster")
    src = [work / "Visits.cs", work / "Helpers.cs", work / "Brakes.cs", HERE / "Study.cs",
           HERE.parent / "PracticeQA/Fixtures/care/Geometry.cs"]
    src += [SCRIPTS / (name + ".cs") for name in relevant]
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    exe = work / "ParcelRhythm.dll"
    qa.compile_cs(exe, src, refs, [], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_bytes((work / "parcel/ParcelChecks.runtimeconfig.json").read_bytes())
    subprocess.run([qa.DOTNET, exe], cwd=work, env=qa.environment(), check=True)
    dock()
    subprocess.run([sys.executable, "-B", HERE / "grip.py"], cwd=ROOT, check=True)


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Remove -O to enable checks.")
    scratch = ROOT / "tmp/parcel-activity-audit"
    scratch.mkdir(exist_ok=True, parents=True)
    with tempfile.TemporaryDirectory(dir=scratch) as out:
        run(Path(out))
