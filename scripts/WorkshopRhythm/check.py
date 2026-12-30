"""Replay normal workshop attendance and the existing emergency and interaction fixtures."""
from pathlib import Path
import runpy
import subprocess
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "DiscoveryStudy"))
import visits
from visits import qa, SCRIPTS, ASSETS, block
import fixture


def setup(work):
    qa.WORK = fixture.WORK = work
    fixture.run(qa.DEFAULT_PROJECT, "delivery")
    runpy.run_path(str(HERE.parent / "RoomCheck/Workshop/check.py"), run_name="__main__")
    # The existing delivery fixture supplies the walker map, real role permissions
    # and Witness fields. Extend its scene double to expose landmarks to BindWorkshop.
    samples = HERE.parent / "PracticeQA/Fixtures"
    geometry = (samples / "care/Geometry.cs").read_text()
    geometry = geometry.replace("public Transform parent;", """
        readonly List<Transform> children = new();
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];
        public Transform Find(string name) => children.Find(t => t.gameObject.name == name);
        public Transform parent;""").replace("parent = p;", "parent = p; p?.children.Add(this);")
    geometry = geometry.replace("public static float Abs", "public static float Sin(float x) => MathF.Sin(x);\n        public static float Abs")
    (work / "Geometry.cs").write_text(geometry)

    routine = (SCRIPTS / "ScenarioRoutine.cs").read_text()
    reactions = (SCRIPTS / "ScenarioRoutine.Reactions.cs").read_text()
    movement = (SCRIPTS / "ScenarioRoutine.Navigation.cs").read_text()
    walk = (SCRIPTS / "RoutineWalker.cs").read_text()
    assert 'Floor(-.31f,4.7f), Floor(-.31f,7.01f)' in routine
    assert 'Floor(7.34f,-1.54f), Floor(7.34f,2.42f)' in routine
    assert "null, name, start, end, .91f, 1.65f" in routine
    assert "art.cast, name, start, end, .79f, 1.25f" in routine
    assert "if (room.scenarioId == 3) BindWorkshop();" in reactions
    assert "220f * dt" in walk and "if (room.Paused || room.result != null) return;" in routine
    # Turn on the former branch only for the simultaneous control run.
    check = "room.scenarioId == 3 && (w.slot == 3 || w.slot == 4)"
    assert movement.count(check) == 1
    (work / "Walk.cs").write_text(movement.replace(check, "!control && " + check))
    observe = block(reactions, "void Observe(Witness")
    assert observe.count("if (room.scenarioId != 3)") == 1
    observe = observe.replace("if (room.scenarioId != 3)", "if (control || room.scenarioId != 3)")
    # Keep the production wrist calculation, omitting only the other rigid bodies.
    cycle = block((SCRIPTS / "Places/VenueMotion.cs").read_text(), "void InspectionCycle()")
    cycle = "\n".join(line for line in cycle.splitlines() if ".Rotate(" not in line)
    cycle = cycle.replace("void InspectionCycle()", "static Vector3 ProbeShift(float seconds)")
    cycle = cycle.replace("probe.Move(elbowShift + toolShift);", "return elbowShift + toolShift;")
    # Exact ordinary steps, with stride animation omitted, plus the actual
    # witness action schedule. Emergency sensing is outside this controlled run.
    step = block(walk, "public bool Walk(").replace("actor.position", "Position")
    step = step[:step.index("            Distance +=")] + step[step.index("            return remaining - moved"):]
    loader = (samples / "delivery/Runner.cs").read_text()
    shell = loader[loader.index("    public class CrowdBystander"):loader.index("    public class RoutineWalker")]
    shell += loader[loader.index("    class Decision"):loader.index("        static int checks;")]
    shell = shell.replace("public int scenarioId;", """
        public int scenarioId;
        public VisitPlan Visit;
        public TestRoom gameObject = new();""")
    shell = shell.replace("float Between(float a,float b) => a;", """
        readonly Transform focalPoint = new();
        bool control;
        Random crowd;
        float Between(float a,float b) => a + (float)crowd.NextDouble() * (b - a);
        event Action<CrowdBystander> WitnessReacted;
        void LookForIncident(RoutineWalker a, WitnessResponse b, bool c, bool d) =>
            throw new InvalidOperationException("Expected the ordinary interval");""")
    (work / "Observers.cs").write_text("""
using System;
using UnityEngine;
namespace First180.Practice {
    public partial class RoutineWalker {
""" + step + "\n    }\n" + shell + observe + "\n" + cycle + "\n}}\n")
    (work / "Visits.cs").write_text(visits.code())
    helper = (visits.HERE / "VisitStudy.cs").read_text().split("    static void Main(")[0]
    (work / "Helpers.cs").write_text(helper + "}\n")
    src = [work / f for f in ("Geometry.cs", "Walk.cs", "Observers.cs", "Visits.cs", "Helpers.cs",
                              "fixtures/delivery/Routing.cs")]
    src += [HERE / "Study.cs", ASSETS / "Scenarios/Workshop/ScenarioRoutine.Workshop.cs"]
    src += [SCRIPTS / (name + ".cs") for name in fixture.FIXTURES["delivery"][1:] + ["Incidents/ActivityCadence"]]
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = work / "WorkshopRhythm.dll"
    qa.compile_cs(dll, src, refs, [], executable=True)
    dll.with_suffix(".runtimeconfig.json").write_bytes((work / "workshop/WorkshopTests.runtimeconfig.json").read_bytes())
    subprocess.run([qa.DOTNET, dll], cwd=work, env=qa.environment(), check=True)


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Remove -O to enable checks.")
    scratch = ROOT / "tmp/workshop-activity-audit"
    scratch.mkdir(exist_ok=True, parents=True)
    with TemporaryDirectory(dir=scratch) as folder:
        setup(Path(folder))
        subprocess.run([sys.executable, "-B", HERE / "sight.py", folder], cwd=ROOT, check=True)
