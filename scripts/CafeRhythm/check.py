"""Run the old dispatch fixture and a separate camera, service and arrival study. No Editor."""
import json
from pathlib import Path
import runpy
import subprocess
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BASE = HERE.parent/"RoomCheck/Cafe"
sys.path.insert(0,str(HERE.parent/"DiscoveryStudy"))
sys.dont_write_bytecode = True
import visits
from visits import SCRIPTS, ASSETS, qa

CAFE = ASSETS/"Scenarios/Cafe"


def adapted_fixture(work):
    # Extend the earlier offline simulator, retaining its actual input dispatch.
    stand = (BASE/"OfflineScene.cs").read_text()
    for old,new in (
        ("class Camera : MonoBehaviour { public static Camera main => null; }",
         "partial class Camera : MonoBehaviour { public static Camera main; }"),
        ("public Transform Head => transform;", "public Transform Head => head;"),
        ("float seconds) => focus = target;", "float seconds) { focus = target; if (target==Camera.main.transform) eyeLooks++; }"),
        ("{ Activity = act; focus = target; }","=> Record(act,seconds,target);"),
        *((f"class {name} ",f"partial class {name} ") for name in ("Transform","PulseCastActor","ScenarioRoutine")),
        ("class PracticeSession\n","partial class PracticeSession\n"),
        ("struct Vector3\n","partial struct Vector3\n")
    ):
        assert stand.count(old)==1,old
        stand=stand.replace(old,new)
    stub=work/"ExtendedScene.cs"
    stub.write_text(stand)
    # Journey lengths and crossing delays come from the same production route
    # extraction as the visibility study, with unaltered Director and CastRoster.
    routes=work/"Routes.cs"
    routes.write_text(visits.code())
    helper=work/"Moves.cs"
    prefix=(visits.HERE/"VisitStudy.cs").read_text().split("    static void Main(")[0]
    helper.write_text(prefix+"}\n")
    return [stub,helper,routes,work/"cafe/Dispatch.cs"]


def run(work):
    qa.WORK=work
    runpy.run_path(str(BASE/"check.py"),run_name="__main__")
    src=adapted_fixture(work)
    src.extend([
        HERE/"Observer.cs", HERE/"Study.cs",
        ASSETS/"Scenarios/ScenarioLayer.cs", ASSETS/"Scenarios/ScenarioProp.cs",
        CAFE/"PracticeRoom.Cafe.cs", CAFE/"CafeActivity.cs", CAFE/"CafeActivity.Rhythm.cs"
    ])
    src.extend(SCRIPTS/(p+".cs") for p in (
        "PracticeRoom.Layers","Incidents/EmergencyDirector","Cast/CastRoster","ScenarioCatalog",
        "Incidents/ActivityCadence","Incidents/PatientCourse","Interface/PracticeOptions"))
    refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    exe=work/"CafeRhythm.dll"
    qa.compile_cs(exe,src,refs,[],executable=True)
    exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
        "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
    subprocess.run([qa.DOTNET,exe],cwd=work,env=qa.environment(),check=True)
    import sight
    sight.check(SCRIPTS,work)


if __name__=="__main__":
    if not __debug__:raise SystemExit("Remove -O to enable checks.")
    scratch=ROOT/"tmp/cafe-final-audit"
    scratch.mkdir(exist_ok=True,parents=True)
    with TemporaryDirectory(dir=scratch) as folder:run(Path(folder))
