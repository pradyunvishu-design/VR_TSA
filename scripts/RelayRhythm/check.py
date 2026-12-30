#!/usr/bin/env python3
"""Replay the existing input checks, then exercise the new queue and seated attention."""
import importlib.util
from pathlib import Path
import re
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "DiscoveryStudy"))
from visits import ASSETS, SCRIPTS, code, qa
from visits import HERE as DIRECTOR


def run(work):
    # Reuse the room's scene double and click/trigger checks without writing
    # anything into the original fixture's work directory.
    original = HERE.parent / "RoomCheck/Dining"
    spec = importlib.util.spec_from_file_location("dining_check", original / "check.py")
    fixture = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(fixture)
    qa.WORK = fixture.OUT = work
    fixture.run()
    # The director and timing adapter use the same route and crossing code as
    # DiscoveryStudy. Extract the actual dwell choice so other rooms are checked too.
    (work / "Visits.cs").write_text(code())
    reactions = (SCRIPTS / "ScenarioRoutine.Reactions.cs").read_text()
    dwell, = re.findall(r"w.face.Act\((room.scenarioId .*?),\s+w.remaining\);", reactions)
    helper = (DIRECTOR / "VisitStudy.cs").read_text().split("    static void Main(")[0]
    expr = dwell.replace("room.scenarioId", "room").replace("VenueActivity.", "First180.Practice.VenueActivity.")
    (work / "Helper.cs").write_text(helper + "    static First180.Practice.VenueActivity Dwell(int room) => " + expr + ";\n}\n")
    scene = (original / "SceneDouble.cs").read_text()
    for old, new in [
        ("static Camera main => null;", "static Camera main;"),
        ("Transform Head => transform;", "Transform Head = new GameObject(\"Head\").transform; public int scans, acts;"),
        ("duration) => subject = target;", "duration) { scans++; subject = target; }"),
        ("Activity = role; subject = target;", "Activity = role; acts++; LookAt(target, duration);")
    ]:
        assert scene.count(old) == 1
        scene = scene.replace(old, new)
    (work / "Signals.cs").write_text(scene)
    src = [HERE / "Study.cs", work / "Visits.cs", work / "Helper.cs", work / "Signals.cs"]
    src += [ASSETS / "Scenarios" / (k + ".cs") for k in
            ("ScenarioLayer", "ScenarioProp", "Dining/DiningActivity", "Dining/DiningMotion")]
    src += [SCRIPTS / (k + ".cs") for k in
            ("ScenarioCatalog", "Incidents/EmergencyDirector", "Cast/CastRoster", "Incidents/ActivityCadence")]
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    refs += [work / name for name in ("UnityEngine.CoreModule.dll", "Unity.Scripting.dll")]
    exe = work / "RelayRhythm.dll"
    qa.compile_cs(exe, src, refs, [], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_bytes((work / "DiningTests.runtimeconfig.json").read_bytes())
    subprocess.run([qa.DOTNET, exe], cwd=work, env=qa.environment(), check=True)
    for script in ("survey.py", "hands.py"):
        # Each FBX pipeline uses a distinct helper of the same name.
        subprocess.run([sys.executable, "-B", HERE / script, work], cwd=ROOT, check=True)


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Remove -O to enable checks.")
    scratch = ROOT / "tmp/relay-activity-audit"
    scratch.mkdir(exist_ok=True, parents=True)
    with tempfile.TemporaryDirectory(dir=scratch) as out:
        run(Path(out))
