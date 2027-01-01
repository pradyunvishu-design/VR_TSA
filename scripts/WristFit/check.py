#!/usr/bin/env python3
"""Check mounting state and gaze thresholds without launching Unity."""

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
from compile import DEFAULT_PROJECT, NETSDK, DOTNET, MANAGED, SCRIPTING, compiler

OUT = ROOT / "tmp/wrist-fit"
G = DEFAULT_PROJECT / "Assets/Practice/Scripts"
KIT = G / "PersonalKit"
RUNTIME = KIT / "WristMount.cs"


def fixture():
    geometry = (QA / "Fixtures/care/Geometry.cs").read_text()
    extend = {
        "public struct Vector3": """public readonly struct Vector2 { public readonly float x,y; public Vector2(float x,float y) {this.x=x;this.y=y;} }
    public sealed class DisallowMultipleComponent : Attribute {}
    public struct Vector3""",
        "public static Vector3 forward =>": """public static Vector3 Scale(Vector3 a, Vector3 b) => new(a.x*b.x,a.y*b.y,a.z*b.z);
        public static Vector3 forward =>""",
        "public readonly Transform transform;": "public Transform transform;",
        "public static float Clamp(": """public static int Clamp(int x,int lo,int hi) => Math.Clamp(x,lo,hi);
        public static int FloorToInt(float x) => (int)MathF.Floor(x);
        public static float Clamp(""",
        "public GameObject gameObject = new();": """public GameObject gameObject = new();
        public Transform(){gameObject.transform=this;}
        public Vector3 localScale = new(1f,1f,1f);
        public string label;
        public Transform Find(string name) => parts.OfType<Transform>().FirstOrDefault(t=>t.label==name);
        public bool TryGetComponent<T>(out T value) where T:Object { value=GetComponent<T>(); return value; }""",
    }
    for old, new in extend.items():
        assert geometry.count(old) == 1, old
        geometry = geometry.replace(old, new)
    path = OUT / "Geometry.cs"
    path.write_text(geometry)
    return path


def run():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--source", type=Path, default=RUNTIME)
    p.add_argument("--compile-only", action="store_true")
    args = p.parse_args()
    OUT.mkdir(exist_ok=True, parents=True)
    source = args.source.resolve()
    for forbidden in [
        "Collider",
        "Physics.",
        "InputDevice",
        "Input.",
        "TryAction(",
        "Camera.main",
        "Resources.Load",
        "TreatmentTool",
        "AudioSource",
        "Time.",
    ]:
        assert forbidden not in source.read_text(), forbidden
    env = dict(
        os.environ,
        DOTNET_CLI_HOME=str(OUT),
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
        DOTNET_CLI_TELEMETRY_OPTOUT="1",
        DOTNET_NOLOGO="1",
    )
    base = [*compiler(), "-warnaserror"]
    runtime = [source, KIT / "WristUnit.cs"]
    refs = [SCRIPTING / "NetStandard/ref/2.1.0/netstandard.dll", MANAGED / "UnityEngine.CoreModule.dll"]
    subprocess.run(
        [
            *base,
            "-target:library",
            f"-out:{OUT / 'Glance.dll'}",
            *[f"-r:{r}" for r in refs],
            *runtime,
            KIT / "PersonalModel.cs",
            G / "Hands/ResponderHand.cs",
        ],
        env=env,
        cwd=ROOT,
        check=True,
    )
    print(
        "Production WristMount + WristUnit + PersonalModel + ResponderHand compiled with Unity references",
        flush=True,
    )
    if args.compile_only:
        return
    fixture_source = fixture()
    dll = OUT / "WristChecks.dll"
    refs = sorted((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    subprocess.run(
        [
            *base,
            "-target:exe",
            f"-out:{dll}",
            *[f"-r:{r}" for r in refs],
            *runtime,
            KIT / "WristDisplay.cs",
            HERE / "WristChecks.cs",
            HERE / "ReadoutChecks.cs",
            fixture_source,
        ],
        env=env,
        cwd=ROOT,
        check=True,
    )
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
    subprocess.run([str(DOTNET), str(dll)], env=env, cwd=ROOT, check=True)


if __name__ == "__main__":
    run()
