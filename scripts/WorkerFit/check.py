"""Run the pressure handoff test with the existing managed care fixture in isolation."""

import json
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa

qa.WORK = ROOT / "tmp/cast-interaction-review/worker/managed"
import fixture


def check():
    scripts = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts"
    sources = [scripts / (part + ".cs") for part in fixture.FIXTURES["care"]]
    sources.extend(sorted((fixture.HERE / "Fixtures/care").glob("*.cs")))
    sources.append(Path(__file__).with_name("TransferChecks.cs").resolve())
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = qa.WORK / "Transfers.dll"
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
    subprocess.run([str(qa.DOTNET), str(dll)], cwd=qa.WORK, env=qa.environment(), check=True)


if __name__ == "__main__":
    check()
