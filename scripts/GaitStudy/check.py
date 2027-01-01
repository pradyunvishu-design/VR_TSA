"""Compile the real walker, timed pickup, joint mapper and gait against managed transforms."""

import importlib.util
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "tmp/gait-study/managed"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/GaitStudy"
spec = importlib.util.spec_from_file_location("trace", HERE.parent / "PerformanceStudy/trace.py")
trace = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trace)
trace.OUT = OUT
import compile as qa

qa.WORK = OUT
S = trace.SCRIPTS


def contracts():
    live = (S / "Cast/PulseCastActor.cs").read_text()
    hooks = [
        "CaptureVenueArms();",
        "CaptureFeet();",
        "foreach (var joint in motion) joint.Apply();",
        "if (motion == null || !room || room.Paused) return;",
        "GalleryWalk?.Restore();",
        "foreach (var link in motion) link.Apply();",
        "GalleryWalk?.Pose(false);",
        "RetargetVenueArms(dt);",
        "AnimateActivity(dt);",
        "FitFeet(dt);",
        "ClearTorso();",
        "UpdateClinicalPresentation();",
    ]
    assert sorted(hooks, key=live.index) == hooks
    arms = (S / "Cast/PulseCastActor.Neutral.cs").read_text()
    assert "armPose = default;" in arms and "(patient && room.EmergencyActive)) return;" in arms
    for owner, phrases in {
        "RoutineWalker": ["(Height - .16f) * .82f", "dt * 220f", "distance-driven steps"],
        "ScenarioRoutine": [
            "Floor(-6.45f, 4.28f)",
            "Floor(-4.35f, 4.73f)",
            "Floor(-4.35f, 2.48f)",
            "new Vector3(-4.12f, 1.204f, 5.10f)",
            "aisle, -1.62f",
            "1.16f : 1.18f",
            "1f / 24f",
        ],
        "PracticeRoom.Patients": ["new(.75f, .75f)"],
        "Gallery/GalleryVisits": ["1.02f : .93f", "1.45f * dt"],
        "Gallery/GalleryVisitors": ["GalleryVisits.Crossing(", "gait.Facing) >= .87f", "gait.Rest(dt);"],
        "ScenarioRoutine.Navigation": ["1.39f : 1.57f", ".83f, dt"],
        "ScenarioRoutine.Crowd": ["Between(.73f, 1.05f) * room.Visit.activity"],
    }.items():
        source = (S / (owner + ".cs")).read_text()
        for phrase in phrases:
            assert phrase in source, (owner, phrase)
    leg = (S / "Cast/PulseCastActor.Gait.cs").read_text()
    for phrase in (
        ".position =",
        ".localPosition =",
        ".localScale =",
        "Physics.",
        "Resources.",
        "GetComponent",
        "Instantiate(",
    ):
        assert phrase not in leg, phrase


def geometry():
    g = trace.geometry()
    raw = g.read_text()
    for key, val in {
        "public class Transform : Object": """public class Animator : MonoBehaviour {}
    public static class Time { public static int frameCount; }
    public struct Pose { public Vector3 position; public Quaternion rotation; }
    public class Transform : Object""",
        "public GameObject gameObject = new();": """public GameObject gameObject = new();
        public string name;
        public Vector3 lossyScale=>new(1f,1f,1f);
        public Vector3 TransformDirection(Vector3 v)=>rotation*v;
        public Vector3 InverseTransformDirection(Vector3 v)=>Quaternion.Inverse(rotation)*v;
        public T[] GetComponentsInChildren<T>(bool active) where T:Object =>parts.OfType<T>().ToArray();""",
        "public static Quaternion FromToRotation(Vector3 a,Vector3 b)": """public static float Angle(Quaternion a,Quaternion b) =>
            2f*Mathf.Rad2Deg*MathF.Acos(Math.Min(1,Math.Abs(Q.Dot(a.q,b.q))));
        public static Quaternion RotateTowards(Quaternion a,Quaternion b,float d)
        { float t=Angle(a,b); return t<=d?b:Slerp(a,b,d/t); }
        public static Quaternion FromToRotation(Vector3 a,Vector3 b)""",
        "From(a.q*b.q);": "From(Q.Normalize(a.q*b.q));",
    }.items():
        assert raw.count(key) == 1, key
        raw = raw.replace(key, val)
    g.write_text(raw)
    return g


def build():
    contracts()
    OUT.mkdir(parents=True, exist_ok=True)
    link = OUT / "Runtime.cs"
    # Skip only the time estimator, which is not invoked by the live step.
    link.write_text(
        "using UnityEngine; namespace First180.Practice {\n"
        + trace.fragment(
            "Cast/PulseCastActor.Neutral",
            "    internal readonly struct VenueArmPose",
            "    public sealed partial class ScenarioRoutine",
        )
        + "    public sealed partial class ScenarioRoutine {\n"
        + "        internal void Fallback(Witness witness) {\n"
        + trace.fragment(
            "ScenarioRoutine", "                if (!witness.face && witness.walker.Distance", "\n            }\n"
        )
        + "}\n"
        + trace.fragment(
            "ScenarioRoutine", "        internal void SoundStep(", "        void LateUpdate()"
        )
        + "}\n    public sealed partial class PulseCastActor {\n"
        + trace.fragment(
            "Cast/PulseCastActor",
            "        readonly struct JointLink",
            "        [SerializeField] string character;",
        )
        + trace.fragment(
            "ScenarioRoutine", "        sealed class Errand", "            public Vector3 PositionAt"
        )
        + trace.fragment(
            "ScenarioRoutine",
            "            public void Advance(float dt)",
            "        internal void AlignCastProp",
        )
        + "} }"
    )
    src = [
        geometry(),
        link,
        HERE / "Checks.cs",
        S / "RoutineWalker.cs",
        S / "Cast/PulseCastActor.Gait.cs",
        S / "Gallery/GalleryVisits.cs",
    ]
    refs = sorted((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = OUT / "Gait.dll"
    qa.compile_cs(dll, src, refs, [], executable=True)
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
    build()
