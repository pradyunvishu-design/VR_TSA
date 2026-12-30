"""Read the display-only offsets from the production diner pose."""

import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "New Unity Project/Assets/Practice/Scripts"
SOURCE = (SCRIPTS / "Cast/PulseCastActor.Airway.cs").read_text(encoding="utf-8-sig")
METHOD = SOURCE[
    SOURCE.index("        DinerHandFit IDinerDisplay.FitHand(") : SOURCE.index("        // Pose relative")
]
PROFILES = {
    actor: tuple(float(d.strip().removesuffix("f")) for d in row.split(","))
    for actor, row in re.findall(r'"(\w+)"\s*=>\s*\(([^)]+)\)', METHOD)
}
assert all(len(d) == 4 for d in PROFILES.values())


def fit(actor, key):
    back, pitch, yaw, fist = PROFILES[actor]
    return (back, pitch, yaw) if key == "backblows" else (fist, 0.0, 0.0)


def contract():
    for file, markers in {
        "Care/TreatmentManager.Airway.cs": (
            "if (frame.assisted && held.Desktop && frame.pressed)",
            "SupportEngaged && stable && frame.target == site && chosen == 0",
            "actor && actor is IDinerDisplay model ? model.FitHand(abdominal, up) : default",
            "held.PresentAt(frame.target, inward, frame.dt, false, fit)",
            "float depth = Vector3.Dot(offsetTip,inward)",
        ),
        "Cast/PulseCastActor.Clinical.cs": (
            "chest.position + DinerUp * (.052f * standingHeight) - DinerFront * (.085f * standingHeight)",
            'Vector3.Lerp(Bone("Spine").position, chest.position, .15f) + DinerFront * (.089f * standingHeight)',
        ),
        "FieldKit/FieldInstrument.cs": (
            '"backblows" or "thrusts" or "rub" or "loosen" => 90',
            "pose.localPosition = held ? -(pose.localRotation * GripPoint.localPosition)",
        ),
        "TreatmentTool.cs": ("Glove = Desktop ? null", "Gesture && Glove ? Glove.Palm"),
        "Care/TreatmentTool.Presentation.cs": (
            "if (!Held || !Desktop || !transform.parent) return;",
            "var origin = target.transform.position - rotation * tip;",
            "if (fitted) origin += axis * hand.Inset;",
        ),
    }.items():
        source = (SCRIPTS / file).read_text(encoding="utf-8-sig")
        for marker in markers:
            assert marker in source, (file, marker)
