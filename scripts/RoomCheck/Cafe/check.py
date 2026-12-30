"""Run genuine layer/prop and selected input dispatch code with simulated hits, outside Unity."""
import json
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
from compile import DEFAULT_PROJECT, DOTNET, NETSDK, WORK, compile_cs, environment

practice = DEFAULT_PROJECT / "Assets/Practice"
scripts = practice / "Scripts"
scenarios = practice / "Scenarios"
out = WORK / "cafe"
out.mkdir(parents=True, exist_ok=True)

# Isolate the real prop dispatch branches. No native camera, device, raycast or hand tracking.
desktop = (scripts / "PracticePlayer.cs").read_text()
xr = (scripts / "VRInteractionManager.cs").read_text()
assert "QueryTriggerInteraction.Collide" in desktop and "QueryTriggerInteraction.Collide" in xr
assert "if (panelOnly) return;" in xr and "if (holding)" in xr
block = desktop[desktop.index("var prop = hit.collider"):desktop.index("var button=hit.collider")]
hand = xr[xr.index("if (!triggerDown) return;"):xr.index("var portal=hit.GetComponentInParent")]
dispatch = out / "Dispatch.cs"
dispatch.write_text("""
using UnityEngine;
namespace First180.Practice
{
    public static class Dispatch
    {
        enum KeyCode { E }
        static class PracticeInput { public static bool down; public static bool Down(KeyCode key) => down; }
        class Care : UnityEngine.Object { public bool held; }
        public static string targetLabel;
        public static void Desktop(Collider shape, float distance, bool click, bool key, bool held = false)
        {
            PracticeInput.down = key;
            var hit = (collider: shape, distance: distance);
            var care = new Care { held = held };
""" + block + """
        }
        public static void Hand(Collider hit, float hitDistance, bool triggerDown)
        {
""" + hand + """
        }
    }
}
""")
sources = [HERE / "OfflineScene.cs", HERE / "Checks.cs", dispatch,
           scenarios / "ScenarioLayer.cs", scenarios / "ScenarioProp.cs",
           scenarios / "Cafe/CafeActivity.cs", scenarios / "Cafe/PracticeRoom.Cafe.cs",
           scripts / "PracticeRoom.Layers.cs", scripts / "Incidents/EmergencyDirector.cs",
           scripts / "Cast/CastRoster.cs", scripts / "ScenarioCatalog.cs"]
references = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
binary = out / "CafeChecks.dll"
compile_cs(binary, sources, references, [], executable=True)
binary.with_suffix(".runtimeconfig.json").write_text(json.dumps({
    "runtimeOptions": {"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}
}))
subprocess.run([str(DOTNET), str(binary)], cwd=ROOT, env=environment(), check=True)
