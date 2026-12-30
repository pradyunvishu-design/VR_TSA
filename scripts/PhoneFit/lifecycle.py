#!/usr/bin/env python3
"""Run the actual caller partial with managed visibility, role, equipment and transform doubles."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
QA = ROOT / "scripts/PracticeQA"
sys.path.insert(0, str(QA))
from compile import DEFAULT_PROJECT, NETSDK, DOTNET, compiler


def source_contract(source, check_hooks):
    def compact(path):
        return "".join(path.read_text().split())

    partial = compact(source)
    assert partial.count('FieldInstrument.Create("call",transform)') == 1
    assert 'room.encounter.Has("call")' in partial and "WitnessDuty.Call" in partial
    for name in (
        "AddComponent<",
        "Collider",
        "TreatmentTool",
        "TryAction(",
        "Dispatch(",
        "Input.",
        "Resources.Load",
        "Instantiate(",
    ):
        assert name not in partial, name
    scripts = DEFAULT_PROJECT / "Assets/Practice/Scripts"
    art = compact(scripts / "FieldKit/FieldInstrument.cs")
    # The visual factory builds two mesh renderers from the calibrated resource.
    assert '"call"=>new[]{"Body","Connected"}' in art
    assert "AddComponent<MeshFilter>()" in art and "AddComponent<MeshRenderer>()" in art
    assert "Collider>" not in art and "AddComponent<TreatmentTool>" not in art
    if not check_hooks:
        return
    actor = compact(scripts / "Cast/PulseCastActor.cs").split("voidLateUpdate()", 1)[1]
    hooks = [
        "CheckWitnessPhone();",
        "room.Paused",
        "RetargetVenueArms(dt);",
        "AnimateActivity(dt);",
        "ClearTorso();",
        "AlignVenueProp(dt);",
        "AlignWitnessPhone();",
    ]
    assert sorted(hooks, key=actor.index) == hooks
    motion = compact(scripts / "Cast/PulseCastActor.Motion.cs")
    act = motion.split("publicvoidAct(", 1)[1].split("publicvoidEndActivity()", 1)[0]
    end = motion.split("publicvoidEndActivity()", 1)[1].split("voidAnimateActivity(", 1)[0]
    assert "StowWitnessPhone();" in act and "StowWitnessPhone();" in end
    assert "caseVenueActivity.Phone:if(AnimateWitnessPhone(t))break;" in motion


def main():
    p = argparse.ArgumentParser(description=__doc__)
    path = DEFAULT_PROJECT / "Assets/Practice/Scripts/Cast/PulseCastActor.Phone.cs"
    p.add_argument("--source", type=Path, default=path)
    args = p.parse_args()
    source_contract(args.source, args.source.resolve() == path.resolve())
    out = ROOT / "tmp/neutral-fit/PhoneLifecycle"
    out.mkdir(parents=True, exist_ok=True)
    # Reuse the procedure fixture's System.Numerics transforms with three small
    # additions. No changes to shared tests, engine classes or runtime sources.
    geometry = (QA / "Fixtures/care/Geometry.cs").read_text()
    replacements = {
        "public bool activeInHierarchy = true;": "public bool activeInHierarchy = true; public bool activeSelf => activeInHierarchy;",
        "public const float Deg2Rad =": "public const float PI = MathF.PI; public static float Sin(float t) => MathF.Sin(t); public const float Deg2Rad =",
        "public void SetLocalPositionAndRotation(": "public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public void SetLocalPositionAndRotation(",
    }
    for start, end in replacements.items():
        assert geometry.count(start) == 1
        geometry = geometry.replace(start, end)
    adapter = out / "Geometry.cs"
    adapter.write_text(geometry)
    dll = out / "PhoneLifecycle.dll"
    refs = sorted((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    env = dict(
        os.environ,
        DOTNET_CLI_HOME=str(out),
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
        DOTNET_CLI_TELEMETRY_OPTOUT="1",
        DOTNET_NOLOGO="1",
    )
    command = [
        *compiler(),
        "-warnaserror",
        "-target:exe",
        f"-out:{dll}",
        *[f"-r:{r}" for r in refs],
        str(args.source.resolve()),
        str(adapter),
        str(HERE / "Lifecycle.cs"),
    ]
    subprocess.run(command, check=True, env=env, cwd=ROOT)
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
    subprocess.run([str(DOTNET), str(dll)], env=env, check=True, cwd=ROOT)


if __name__ == "__main__":
    main()
