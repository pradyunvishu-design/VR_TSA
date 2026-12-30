"""Share the measured trainer profile with the independent reach and kit checks."""

import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "New Unity Project/Assets/Practice/Scripts"
SOURCE = (SCRIPTS / "Cast/PulseCastActor.Clinical.cs").read_text(encoding="utf-8-sig")
METHOD = SOURCE[
    SOURCE.index("        static (float radius, float front) TrainerOffset(") : SOURCE.index(
        "        void FitTreatmentSockets("
    )
]
assert "if (scenario != 0 || participant != 0) return fallback;" in METHOD
assert "_ => fallback" in METHOD
assert "TrainerOffset(character, standingHeight, room.scenarioId, patient.patientId);" in SOURCE
assert "thigh.position = midpoint + outer * trainerOffset.radius + forward * trainerOffset.front;" in SOURCE
assert "if (outer.sqrMagnitude < .01f) thigh.position = thighSocket.position;" in SOURCE
assert "var fallback = (.062f * standingHeight, .019f);" in METHOD
PROFILES = {
    name: (float(radius), float(front))
    for name, radius, front in re.findall(r'"(\w+)" => \((\.[0-9]+)f, (\.[0-9]+)f\)', METHOD)
}


def trainer_offset(name, height, *, cafe_lead):
    fallback = (0.062 * height, 0.019)
    return PROFILES.get(name, fallback) if cafe_lead else fallback
