#!/usr/bin/env python3
"""Run the production seated scheduler, arm, leg, face and prop placement on real rig marks."""

import json
import os
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "tmp/performance-study"
QA = ROOT / "scripts/PracticeQA"
sys.path.insert(0, str(QA))
from compile import DEFAULT_PROJECT, NETSDK, DOTNET, compiler

SCRIPTS = DEFAULT_PROJECT / "Assets/Practice/Scripts"
SHARED = [
    "Encounter",
    "ScenarioCatalog",
    "Incidents/CaseMetrics",
    "Incidents/EmergencyDirector",
    "Incidents/WitnessResponse",
    "Incidents/PatientCourse",
    "Cast/CastRoster",
    "Cast/WardrobePlan",
    "Communication/CommandGrammar",
    "Communication/Exchange",
]


def geometry():
    raw = (QA / "Fixtures/care/Geometry.cs").read_text()
    replacements = {
        "public static Vector3 forward =>": """public static float SignedAngle(Vector3 a,Vector3 b,Vector3 n) =>
            Mathf.Rad2Deg * MathF.Atan2(Dot(n,Cross(a,b)),Dot(a,b));
        public static Vector3 forward =>""",
        "public static Quaternion identity =>": """public static Quaternion FromToRotation(Vector3 a,Vector3 b) {
            a=a.normalized;b=b.normalized;
            float dot=Vector3.Dot(a,b);
            if(dot<-.999999f) return AngleAxis(180,Math.Abs(a.x)<.7f?Vector3.Cross(a,Vector3.right):Vector3.Cross(a,Vector3.up));
            return From(Q.Normalize(new Q(Vector3.Cross(a,b).v,1f+dot)));
        }
        public static Quaternion LookRotation(Vector3 f)=>LookRotation(f,Vector3.up);
        public static Quaternion identity =>""",
        "public const float Deg2Rad =": """public const float PI=MathF.PI;
        public static int Max(int a,int b) => Math.Max(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
        public static float Sin(float t) => MathF.Sin(t);
        public static float Cos(float t) => MathF.Cos(t);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
        public static float InverseLerp(float a,float b,float t)=>a==b?0:Clamp01((t-a)/(b-a));
        public static float SmoothStep(float a,float b,float t){ t=Clamp01(t); return Lerp(a,b,t*t*(3-2*t)); }
        public static float MoveTowards(float x,float y,float dt)=>Math.Abs(y-x)<=dt?y:x+Math.Sign(y-x)*dt;
        public const float Deg2Rad =""",
        "public GameObject gameObject = new();": """public GameObject gameObject = new();
        public void SetPositionAndRotation(Vector3 p,Quaternion r){position=p;rotation=r;}""",
        "public static List<Object> scene = new();": """public static void Destroy(Object x){}
        public static List<Object> scene = new();""",
        "public readonly Collider collider;": """public Transform transform => collider.transform;
        public readonly Collider collider;""",
    }
    for before, after in replacements.items():
        assert raw.count(before) == 1, before
        raw = raw.replace(before, after)
    path = OUT / "Geometry.cs"
    path.write_text(raw)
    return path


def fragment(owner, start, stop):
    raw = (SCRIPTS / (owner + ".cs")).read_text()
    return raw[raw.index(start) : raw.index(stop, raw.index(start))]


def build(name, sources, args=()):
    OUT.mkdir(parents=True, exist_ok=True)
    dll = OUT / (name + ".dll")
    refs = sorted((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    env = dict(
        os.environ,
        DOTNET_CLI_HOME=str(OUT),
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
        DOTNET_CLI_TELEMETRY_OPTOUT="1",
        DOTNET_NOLOGO="1",
    )
    cmd = [
        *compiler(),
        "-target:exe",
        "-warnaserror",
        "-nowarn:0649,0169,0414",
        "-optimize+",
        f"-out:{dll}",
        *[f"-r:{r}" for r in refs],
        *[SCRIPTS / (c + ".cs") for c in SHARED],
        *sources,
    ]
    subprocess.run(cmd, env=env, cwd=ROOT, check=True)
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
    subprocess.run([str(DOTNET), str(dll), str(OUT), *args], env=env, cwd=ROOT, check=True)


def seated(mirror=False, baseline=False, first_fit=False):
    OUT.mkdir(parents=True, exist_ok=True)
    shared = OUT / "ActorMethods.cs"
    faces = (SCRIPTS / "Cast/PulseCastActor.cs").read_text()
    seats = (SCRIPTS / "Places/VenueSeats.cs").read_text()
    shared.write_text(
        "using UnityEngine; namespace First180.Practice { public sealed partial class PulseCastActor {\n"
        + fragment("Cast/PulseCastActor", "        float Range(", "        void LateUpdate()")
        + faces[faces.index("        void Express(") :]
    )
    layout = OUT / "VenueSeats.cs"
    layout.write_text(seats.split("        internal static void AddBoundaries")[0] + "    }\n}\n")
    arm = OUT / "VenueArm.cs"
    origin = "Cast/PulseCastActor.Neutral"
    arm.write_text(
        "using UnityEngine; namespace First180.Practice { public sealed partial class PulseCastActor {\n"
        + fragment(origin, "        readonly struct VenueArm", "        VenueArmPose armPose;")
        + "        Quaternion headAlignment;\n"
        + fragment(origin, "        void CaptureVenueArms()", "        void RetargetVenueArms(")
        + fragment(origin, "        void AimPalm(", "        bool AnimateHeldItem(")
        + "    }\n}\n"
    )
    cls = [
        "Cast/PulseCastActor.Motion",
        "Cast/PulseCastActor.Clearance",
        "Cast/PalmClearance",
        "Cast/PulseCastActor.Speech",
        "Communication/PulseCastActor.Conversation",
        "Cast/OpenBook",
    ]
    folder = SCRIPTS / "Cast"
    sources = [folder / "PulseCastActor.Seated.cs", folder / "PulseCastActor.Resting.cs"]
    hand = "mirror" if mirror else "normal"
    overlays = []
    if baseline or first_fit:
        # Replay the archived visitor registrations. Neither version opts into
        # the later lap fit. This keeps the earlier contact study reproducible.
        base = (
            "dc8b914fc97daa46f4fec8b3424d2fba20596225"
            if baseline
            else "30778d7eb7f46c45be44e481f48d28125ae16c4d"
        )
        src = folder / "SeatedVisitor.cs"
        original = OUT / "LegacyVisitor.cs"
        original.write_bytes(
            subprocess.check_output(
                ["git", "show", base + ":" + src.relative_to(ROOT).as_posix()], cwd=ROOT
            )
        )
        sources.append(original)
        output = "baseline-seated.tsv" if baseline else "first-fit.tsv"
    else:
        sources.extend([folder / "SeatedVisitor.cs", HERE / "Checks.cs", HERE / "Resting/Overlay.cs"])
        output = "mirror-seated.tsv" if mirror else "seated.tsv"
        overlays = [hand + "-startle.tsv"]
    build(
        "SeatTrace",
        [
            geometry(),
            shared,
            layout,
            arm,
            HERE / "SeatTrace.cs",
            *[SCRIPTS / (k + ".cs") for k in cls],
            *sources,
        ],
        [output + ".partial", hand, *overlays],
    )

    (OUT / (output + ".partial")).replace(OUT / output)


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description=__doc__)
    variant = parser.add_mutually_exclusive_group()
    variant.add_argument("--mirror", action="store_true")
    variant.add_argument("--baseline", action="store_true")
    args = parser.parse_args()
    seated(**vars(args))
    if args.baseline:
        seated(first_fit=True)
