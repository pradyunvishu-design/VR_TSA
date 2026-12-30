"""Exercise the Editor preflight and receipt logic without a Unity session."""

import json
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa

PRACTICE = qa.DEFAULT_PROJECT / "Assets/Practice"
EDITOR = PRACTICE / "Editor"


def check_bindings():
    def read(name):
        return (EDITOR / (name + ".cs")).read_text()

    def before(name, first, next_call):
        code = read(name)
        if code.index(first) >= code.index(next_call):
            raise ValueError(f"{name} should check {first} before {next_call}")

    before(
        "PracticeBuilder",
        "PracticeSceneSafety.RequireClean()",
        "EditorSceneManager.NewScene",
    )
    before(
        "PracticeSystemsBuilder",
        "PracticeSceneSafety.RequireClean()",
        "EditorSceneManager.OpenScene",
    )
    before(
        "PracticeVerification",
        "WithSavedSetup(VerifyScenes)",
        "EditorSceneManager.OpenScene",
    )
    before("PracticeCheckpoint", "Application.isBatchMode", "File.ReadAllText(path)")
    before(
        "PracticeCheckpoint", "PracticeSceneSafety.Claim", "DocumentationCamera.Clear"
    )
    before(
        "PracticeCheckpoint",
        "PracticeSceneSafety.RequireClean()",
        "EditorSceneManager.OpenScene",
    )
    before(
        "RoutinePlayVerification",
        "!Application.isBatchMode",
        "EditorSceneManager.OpenScene",
    )
    if ".Close()" in read("DocumentationCamera"):
        raise ValueError("Focusing Game view should keep existing Editor windows")
    if "Design/PracticeDevelopment/logic-verification" in read("PracticeVerification"):
        raise ValueError("Keep historical test records separate")
    if read("RoutinePlayVerification").count("!Application.isBatchMode") < 2:
        raise ValueError("Never stop an interactive Editor after a batch test")


def main():
    check_bindings()
    with tempfile.TemporaryDirectory(prefix="pulse-scene-") as folder:
        work = qa.WORK = Path(folder)
        refs = list(
            (qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll")
        )
        target = work / "SceneSafety.dll"
        sources = [
            EDITOR / "PracticeSceneSafety.cs",
            PRACTICE / "Scripts/ScenarioCatalog.cs",
            HERE / "SceneSafety.cs",
        ]
        qa.compile_cs(target, sources, refs, [], executable=True)
        target.with_suffix(".runtimeconfig.json").write_text(
            json.dumps(
                {
                    "runtimeOptions": {
                        "tfm": "net8.0",
                        "framework": {
                            "name": "Microsoft.NETCore.App",
                            "version": "8.0.0",
                        },
                    }
                }
            )
        )
        subprocess.run(
            [qa.DOTNET, target, qa.DEFAULT_PROJECT],
            cwd=work,
            env=qa.environment(),
            check=True,
        )


if __name__ == "__main__":
    main()
