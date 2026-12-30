"""Exercise the actual Parcel layer and desktop/XR input dispatch with offline scene doubles."""
import json
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / "PracticeQA"))
from compile import DEFAULT_PROJECT, DOTNET, NETSDK, WORK, compile_cs, environment

practice = DEFAULT_PROJECT / "Assets/Practice"
sources = [practice / "Scripts" / filename for filename in (
    "Cast/CastRoster.cs", "Incidents/EmergencyDirector.cs", "ScenarioCatalog.cs",
    "PracticeRoom.Layers.cs", "Interface/PointerFocus.cs", "Interface/DesktopFocus.cs", "Interface/PracticeOptions.cs", "Hands/ControllerLayout.cs", "PracticePlayer.cs", "VRInteractionManager.cs",
)]
scenarios = practice / "Scenarios"
sources += [scenarios / "ScenarioLayer.cs", scenarios / "ScenarioProp.cs"]
sources.extend((scenarios / "Parcel").glob("*.cs"))
sources.extend(HERE.glob("*.cs"))
sources.append(HERE.parent / "ControllerDouble.cs")
refs = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
output = WORK / "parcel/ParcelChecks.dll"
compile_cs(output, sources, refs, [], executable=True)
output.with_suffix(".runtimeconfig.json").write_text(json.dumps({
    "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
}))
subprocess.run([str(DOTNET), str(output)], env=environment(), check=True)
