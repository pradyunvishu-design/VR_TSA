"""Exercise the exact desktop pose and the care flow with isolated managed fixtures."""

import json
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "tmp/cast-interaction-review/trail"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/TrailGrip"
SCRIPTS = ROOT / "New Unity Project/Assets/Practice/Scripts"
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa

qa.WORK = OUT / "managed"
import fixture


def compile_positions():
    # Attach the unchanged cast partial to the scene double. The regular
    # fixture's Actor still tests the fallback with no fitted profile.
    out = qa.WORK / "positions"
    out.mkdir(parents=True, exist_ok=True)
    model = out / "FittedActor.cs"
    model.write_text(
        """using UnityEngine;
namespace First180.Practice
{
    public sealed partial class PulseCastActor : Actor
    {
        readonly string character;
        internal PulseCastActor(string name) => character = name;
        Transform rightUpperArm => Bone("UpperArm_R");
        Transform torsoSocket => Bone("ClothingTarget");
        Transform wristSocket => Bone("ColdHandTarget");
        Transform leftHand => Bone("Hand_L");
    }
}
"""
    )
    sources = [SCRIPTS / (part + ".cs") for part in fixture.FIXTURES["care"]]
    sources += sorted((fixture.HERE / "Fixtures/care").glob("*.cs"))
    sources += [model, HERE / "LayerChecks.cs", SCRIPTS / "Cast/PulseCastActor.Trail.cs"]
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = out / "LayerChecks.dll"
    qa.compile_cs(dll, sources, refs, ["PULSE_TESTS", "UNITY_EDITOR"], executable=True)
    dll.with_suffix(".runtimeconfig.json").write_text(
        json.dumps(
            {
                "runtimeOptions": {
                    "tfm": "net8.0",
                    "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"},
                }
            }
        )
    )
    return [str(qa.DOTNET), str(dll)]


if __name__ == "__main__":
    cmd = compile_positions()
    subprocess.run(cmd, check=True, cwd=qa.WORK, env=qa.environment())
