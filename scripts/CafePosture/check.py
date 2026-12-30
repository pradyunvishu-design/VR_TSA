"""Compile the actual café arm path with the existing managed transform fixture."""

import importlib.util
import json
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "tmp/cafe-contact-review/posture"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/CafePosture"
spec = importlib.util.spec_from_file_location("trace", HERE.parent / "PerformanceStudy/trace.py")
trace = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trace)
trace.OUT = OUT
import compile as qa

qa.WORK = OUT
S = trace.SCRIPTS


def source_contract():
    actor = (S / "Cast/PulseCastActor.cs").read_text()
    hooks = [
        "if (motion == null || !room || room.Paused) return;",
        "foreach (var link in motion) link.Apply();",
        "AnimateActivity(dt);",
        "ClearTorso();",
        "if (patient)",
        "SettleCafeHand();",
        "UpdateClinicalPresentation();",
        "Acknowledge();",
    ]
    pose = actor.split("void LateUpdate()", 1)[1].split("void Express", 1)[0]
    assert sorted(hooks, key=pose.index) == hooks
    driver = (S / "CasePatientAnimation.cs").read_text()
    for key in (
        "public float PoseTime => poseTime;",
        "const float BlendSeconds = .16f;",
        "poseTime += dt * Rate(CurrentBeat);",
        "loop ? Mathf.Repeat(time, length)",
        "treatment.progress > 0f ? 0f : Time.deltaTime",
        "Mathf.Lerp(1.35f, 1f, state.stability / 100f)",
        "if (room.EmergencyActive && !sawEmergency)",
    ):
        assert key in driver, key
    view = (S / "Showcase/RecordingView.cs").read_text()
    assert "front*1.45f+Vector3.Cross(Vector3.up,front)*.20f+Vector3.up*1.49f;" in view
    assert 'return Position("assessment",stance,focus,53);' in view
    assert "CheckArea.Chest),care.ReferencePoint(0,CheckArea.Face),.36f);" in view
    care = (S / "Care/TreatmentManager.Observation.cs").read_text()
    assert "Vector3.Lerp(origin.position,edge,.78f)" in care
    assert "edge+=(neck.position-origin.position)*.15f;" in care


def build():
    source_contract()
    OUT.mkdir(parents=True, exist_ok=True)
    neutral = "Cast/PulseCastActor.Neutral"
    arm = OUT / "Arm.cs"
    # Include the exact rest-frame calibration and the actual two-bone reach.
    pose = (S / "Cast/PulseCastActor.Motion.cs").read_text()
    arm.write_text(
        "using UnityEngine; namespace First180.Practice { public sealed partial class PulseCastActor {\n"
        + trace.fragment(neutral, "        readonly struct VenueArm", "        VenueArmPose armPose;")
        + "        Quaternion headAlignment;\n"
        + trace.fragment(neutral, "        void CaptureVenueArms()", "        void RetargetVenueArms(")
        + pose[pose.index("        internal static void Reach(") :]
    )
    refs = sorted((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    sources = [
        arm,
        trace.geometry(),
        HERE / "Checks.cs",
        S / "Cast/PulseCastActor.Cafe.cs",
        S / "Cast/PulseCastActor.Clearance.cs",
        S / "Cast/PalmClearance.cs",
    ]
    dll = OUT / "Posture.dll"
    qa.compile_cs(dll, sources, refs, [], executable=True)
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


def run(cmd, packet):
    return subprocess.run(
        cmd, cwd=OUT, env=qa.environment(), input=packet, text=True, check=True, stdout=subprocess.PIPE
    ).stdout


if __name__ == "__main__":
    build()
