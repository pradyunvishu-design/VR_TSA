"""Run managed integration fixtures with test doubles. The Unity Editor is never launched."""
import argparse
import json
from pathlib import Path
import subprocess

from compile import NETSDK, DOTNET, WORK, DEFAULT_PROJECT, compile_cs, environment

HERE = Path(__file__).resolve().parent
FIXTURES = {
    "controllers": ["Hands/ControllerHands", "TreatmentTool"],
}


def run(project, name):
    folder = HERE / "Fixtures" / name
    sources = [project / "Assets/Practice/Scripts" / (part + ".cs") for part in FIXTURES[name]]
    sources.extend(sorted(folder.glob("*.cs")))
    refs = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    out = WORK / "fixtures" / name / (name + ".dll")
    out.parent.mkdir(exist_ok=True, parents=True)
    compile_cs(out, sources, refs, ["PULSE_TESTS"], executable=True)
    out.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([str(DOTNET), str(out)], env=environment(), check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=DEFAULT_PROJECT)
    parser.add_argument("cases", nargs="*")
    args = parser.parse_args()
    for spec in args.cases or FIXTURES:
        if spec not in FIXTURES:
            parser.error("Unknown fixture " + spec)
        run(args.project.absolute(), spec)
