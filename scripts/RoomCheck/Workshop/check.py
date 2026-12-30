"""Run the real Workshop layer and prop dispatch against offline .NET test doubles."""
import json
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / "PracticeQA"))
from compile import DEFAULT_PROJECT, NETSDK, DOTNET, WORK, compile_cs, environment

practice = DEFAULT_PROJECT / "Assets/Practice"
scripts = practice / "Scripts"
layer = practice / "Scenarios"
out = WORK / "workshop"
out.mkdir(exist_ok=True, parents=True)

# Execute the production prop branches after a synthetic hit. Fail if the entry points drift.
desktop = (scripts / "PracticePlayer.cs").read_text()
vr = (scripts / "VRInteractionManager.cs").read_text()
assert "QueryTriggerInteraction.Collide" in desktop and "QueryTriggerInteraction.Collide" in vr
assert "trigger&&!oldTrigger" in vr and "if (panelOnly) return;" in vr
start = desktop.index("var prop = hit.collider.GetComponentInParent<ScenarioProp>();")
mouse = desktop[start:desktop.index("var button=", start)]
start = vr.index("if (!triggerDown) return;", vr.index("internal void ApplyHand("))
trigger = vr[start:vr.index("var portal=", start)]
dispatch = out / "Dispatch.cs"
dispatch.write_text("""
using UnityEngine;
using First180.Practice;
static partial class WorkshopTests
{
    static void Desktop(bool click, bool key, float distance, TreatmentManager care = null)
    {
        PracticeInput.pressed = key;
        var hit = (collider: grip, distance);
        string targetLabel = null;
        """ + mouse + """
    }
    static void Tracked(bool triggerDown, float hitDistance)
    {
        var hit = grip;
        """ + trigger + """
    }
}
""")
sources = [scripts / name for name in (
    "PracticeRoom.Layers.cs", "Encounter.cs", "ScenarioCatalog.cs",
    "Cast/CastRoster.cs", "Incidents/EmergencyDirector.cs", "Incidents/CaseMetrics.cs")]
sources += [layer / "ScenarioLayer.cs", layer / "ScenarioProp.cs",
            layer / "Workshop/WorkshopActivity.cs", layer / "Workshop/PracticeRoom.Workshop.cs",
            HERE / "Doubles.cs", HERE / "WorkshopTests.cs", dispatch]
runtime = out / "WorkshopTests.dll"
refs = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
compile_cs(runtime, sources, refs, [], executable=True)
runtime.with_suffix(".runtimeconfig.json").write_text(json.dumps({
    "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
}))
subprocess.run([str(DOTNET), str(runtime)], cwd=out, env=environment(), check=True)
