"""Run real activity, prop and input dispatch code against an offline scene double."""
from pathlib import Path
import json
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
from compile import NETSDK, DOTNET, MANAGED, DEFAULT_PROJECT, compile_cs, environment

HERE = Path(__file__).resolve().parent
OUT = ROOT / "tmp/dining/check"
SCRIPTS = DEFAULT_PROJECT / "Assets/Practice/Scripts"
LAYERS = SCRIPTS.parent / "Scenarios"


def dispatch():
    # Exercise the two actual selection branches with injected hits. Leave input polling,
    # physics and medical tool handling to the full-project compiler and device checks.
    desktop = (SCRIPTS / "PracticePlayer.cs").read_text()
    xr = (SCRIPTS / "VRInteractionManager.cs").read_text()
    patients = (SCRIPTS / "PracticeRoom.Patients.cs").read_text()
    marks = patients[patients.index("static readonly Vector2[,] patientMarks"):patients.index("void PlacePatients()")]
    for source in (desktop, xr):
        assert "QueryTriggerInteraction.Collide" in source
    assert "trigger&&!oldTrigger" in xr
    mouse = desktop[desktop.index("var prop = hit.collider"):desktop.index("var button=hit.collider")]
    trigger = xr[xr.index("if (!triggerDown) return;"):xr.index("var portal=hit.GetComponentInParent")]
    return """
    using UnityEngine;
    namespace First180.Practice
    {
        partial class PracticeRoom
        {
            const int scenarioId = 1;
            """ + marks + """
        }
        static class Dispatch
        {
            public static string targetLabel;
            public static void Desktop((Collider collider, float distance) hit, bool click, Care care)
            {
                """ + mouse + """
            }
            public static void Hand(Collider hit, float hitDistance, bool triggerDown)
            {
                """ + trigger + """
            }
        }
    }
    """


def run():
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "Dispatch.cs").write_text(dispatch())
    sources = [HERE / "DiningTests.cs", HERE / "SceneDouble.cs", OUT / "Dispatch.cs",
               LAYERS / "ScenarioProp.cs", LAYERS / "ScenarioLayer.cs",
               LAYERS / "Dining/DiningActivity.cs", LAYERS / "Dining/DiningMotion.cs",
               SCRIPTS / "Cast/CastRoster.cs", SCRIPTS / "Incidents/EmergencyDirector.cs",
               SCRIPTS / "ScenarioCatalog.cs"]
    refs = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    for library in ("UnityEngine.CoreModule.dll", "Unity.Scripting.dll"):
        refs.append(Path(shutil.copy(MANAGED / library, OUT)))
    output = OUT / "DiningTests.dll"
    compile_cs(output, sources, refs, [], executable=True)
    output.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([str(DOTNET), str(output)], env=environment(), cwd=OUT, check=True)


if __name__ == "__main__":
    run()
