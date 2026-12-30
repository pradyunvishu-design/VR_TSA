"""Replay measured gait contacts on North Ridge using the existing Trail callbacks."""
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SCRATCH = ROOT / "tmp/north-rhythm"
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa


def patched(source, dest, replacements):
    text = source.read_text()
    for key, value in replacements.items():
        assert text.count(key) == 1, key
        text = text.replace(key, value)
    dest.write_text(text)
    return dest


def exercise(work, steps):
    qa.WORK = work
    fixture = HERE.parent / "RoomCheck/Trail"
    spec = importlib.util.spec_from_file_location("north_trail", fixture / "check.py")
    base = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(base)
    base.anchors()
    # Extend the existing local test doubles without changing their shared sources.
    shell = patched(fixture / "Headless.cs", work / "Headless.cs", {
        "public Transform parent;": "public Transform parent; public int childCount => children.Count;\n"
                                    "        public Transform GetChild(int index) => children[index];",
        "struct Vector2 {": "struct Vector2 { public Vector2(float x,float y) { this.x=x;this.y=y; }",
        "Cross(Vector3 a, Vector3 b) => right;":
            "Cross(Vector3 a, Vector3 b) => new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);",
        "static class Mathf": "static partial class Mathf",
        "Lerp(a,b,t*t*(3-2*t))": "Lerp(a,b,Clamp01(t)*Clamp01(t)*(3-2*Clamp01(t)))",
        "class MeshRenderer :": "partial class MeshRenderer :",
        "class PulseCastActor :": "partial class PulseCastActor :",
        "class PulseCastStage :": "partial class PulseCastStage :",
    })
    cases = patched(fixture / "TrailChecks.cs", work / "TrailChecks.cs", {
        "static class TrailChecks": "static partial class TrailChecks",
        "var trail = new GameObject": "SupplySnow(art);\n            var trail = new GameObject",
        "public static void Main()\n        {": "public static void Main(string[] args)\n        {\n"
                                                "            CheckTracks(args[0]);",
    })
    layer = base.LAYER
    sources = [shell, cases, *HERE.glob("*.cs"), *layer.glob("*.cs"), *(layer / "Footing").glob("*.cs"),
               fixture.parent / "ControllerDouble.cs", layer.parent / "ScenarioLayer.cs", layer.parent / "ScenarioProp.cs"]
    sources += [base.SCRIPTS / name for name in (*base.RULES, "PracticeRoom.Layers.cs", "PracticePlayer.cs",
                                                 "VRInteractionManager.cs")]
    output = work / "NorthChecks.dll"
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    qa.compile_cs(output, sources, refs, ["PULSE_TESTS"], executable=True)
    output.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([qa.DOTNET, output, steps], cwd=work, env=qa.environment(), check=True)


if __name__ == "__main__":
    SCRATCH.mkdir(exist_ok=True, parents=True)
    source = ROOT / "tmp/gait-study/steps.tsv"
    if not source.exists():
        raise SystemExit("Run scripts/GaitStudy/reimport.py --steps first, using the local Blender Python.")
    with tempfile.TemporaryDirectory(dir=SCRATCH) as folder:
        exercise(Path(folder), source)
        subprocess.run([sys.executable, "-B", HERE / "terrain.py", folder], check=True)
