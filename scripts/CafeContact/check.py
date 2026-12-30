"""Run the desktop click and hold regression in an isolated care fixture."""

import json
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SCRIPTS = ROOT / "New Unity Project/Assets/Practice/Scripts"
OUT = ROOT / "tmp/cafe-contact-review"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/CafeContact"

sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa

qa.WORK = OUT / "regression"
import fixture


def compile_tests():
    work = qa.WORK
    work.mkdir(parents=True, exist_ok=True)
    sources = [SCRIPTS / (key + ".cs") for key in fixture.FIXTURES["care"]]
    sources.extend(sorted((fixture.HERE / "Fixtures/care").glob("*.cs")))
    sources.append(HERE / "ContactChecks.cs")
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = work / "ContactChecks.dll"
    qa.compile_cs(dll, sources, refs, ["PULSE_TESTS", "UNITY_EDITOR"], executable=True)
    runtime = {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    dll.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": runtime}))
    return [str(qa.DOTNET), str(dll)]


def run(cmd, packet=None):
    if packet is not None:
        cmd = [*cmd, "--poses"]
    result = subprocess.run(
        cmd,
        check=True,
        text=True,
        cwd=qa.WORK,
        env=qa.environment(),
        input=packet,
        stdout=subprocess.PIPE if packet is not None else None,
    )
    return result.stdout


if __name__ == "__main__":
    run(compile_tests())
