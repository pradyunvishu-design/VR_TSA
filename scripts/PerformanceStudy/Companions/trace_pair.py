#!/usr/bin/env python3
"""Run the companion gesture, gaze and responder checks against measured rig marks."""

from pathlib import Path
import sys
import importlib.util
import filecmp
import re
import shutil

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
P = HERE.parent
spec = importlib.util.spec_from_file_location("pt", P / "trace.py")
t = importlib.util.module_from_spec(spec)
spec.loader.exec_module(t)
T = t.OUT
F = T / "companions"
S = t.SCRIPTS


def build(mode, *, output=F, probes=(), companion_arms=False):
    F = t.OUT = output
    F.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(T / "bones.tsv", F / "bones.tsv")
    g = t.geometry()
    g.write_text(
        g.read_text().replace(
            "        public Transform parent;",
            "        public Transform Find(string key) => null;\n        public Transform parent;",
        )
    )
    live = (S / "Cast/PulseCastActor.cs").read_text()
    face = (
        t.fragment("Cast/PulseCastActor", "        float Range(", "        void LateUpdate()")
        + live[live.index("        void Express(") :]
    )
    (F / "face.cs").write_text(
        "using UnityEngine;namespace First180.Practice{public sealed partial class PulseCastActor{\n" + face
    )
    k = "Cast/PulseCastActor.Neutral"
    arm = t.fragment(
        k, "    internal readonly struct VenueArmPose", "    public sealed partial class ScenarioRoutine"
    )
    arm += (
        "\npublic sealed partial class PulseCastActor {\n"
        + t.fragment(k, "        readonly struct VenueArm", "        bool AnimateHeldItem(")
        + "\n}}"
    )
    (F / "arm.cs").write_text("using UnityEngine;namespace First180.Practice{\n" + arm)
    src = (P / "SeatTrace.cs").read_text()
    boot = src[: src.index("        static float Ease(")]
    boot += src[
        src.index("        static readonly Dictionary<string, List") : src.index(
            "        static readonly FieldInfo Prop"
        )
    ]
    boot += "        int seatIndex;\n"
    boot += (
        src[src.index("        internal PulseCastActor(") : src.index("            Sit(cushion);")]
        .replace("Slot = CastRoster.Nursery + position + 1;", "Slot = position;")
        .replace("room.scenarioId, Slot, Member, true", "room.scenarioId, Slot, Member, false")
    )
    boot += "\n    room.actors.Add(Slot,this);\n}\n"
    boot += (
        src[src.index("        void Pose()") : src.index("        partial void Inspect(")]
        .replace("Mark(Prop.GetValue(guest) as Transform ?? Anchor);", "Mark(Anchor);")
        .replace(
            "            AnimateActivity(Time.deltaTime);",
            "            RetargetVenueArms(Time.deltaTime);\n            AnimateActivity(Time.deltaTime);",
        )
    )
    role_points = []
    anchors = (S / "ScenarioRoutine.Crowd.cs").read_text()
    for role, key in ((2, "Host"), (3, "Guest")):
        raw = re.search(rf"Add\({role}, (Floor\([^)]+\)), (Floor\([^)]+\))", anchors)
        assert raw[1] == raw[2]
        role_points.append(f"static Vector3 {key}Point()=>{raw[1]};")
    reactions = (S / "ScenarioRoutine.Reactions.cs").read_text()
    assert "slot == CastRoster.FamilyHost ? 0f : Mathf.PI;" in reactions
    assert "walker.chatting = role == 2 || role == 3;" in anchors
    assert "role == 2 ? Floor(-6.72f,-20.37f)" in anchors
    assert "role == 3 ? Floor(-7.55f,-19.48f)" in anchors
    gesture = t.fragment(
        "ScenarioRoutine",
        "                float gesture = witness.chatting",
        "                witness.walker.Pose(",
    )
    gesture = (
        gesture.split("? ")[1]
        .split(" : 0f;")[0]
        .replace("witness.gesturePhase", "(Slot==CastRoster.FamilyHost?0f:Mathf.PI)")
    )

    trigger = src[
        src.index("            foreach (var row in File.ReadAllLines") : src.index(
            "            using (var mesh"
        )
    ]
    person = (
        """
 static Vector3 Floor(float x, float z) => new Vector3(x,0f,z);
 """
        + "\n".join(role_points)
        + f"""
 float Gesture(float sceneTime) => {gesture};
 static void Import(string folder, string[] args) {{
 {trigger}
 }}
 }}
 }}"""
    )
    (F / "Fixture.cs").write_text(boot + person)
    files = [
        "Cast/PulseCastActor.Motion",
        "Cast/PulseCastActor.Clearance",
        "Cast/PalmClearance",
        "Cast/PulseCastActor.Speech",
        "Communication/PulseCastActor.Conversation",
        "Cast/PulseCastActor.Seated",
        "Cast/PulseCastActor.Resting",
    ]
    if mode != "original":
        files.append("Cast/PulseCastActor.Companions")
    if companion_arms:
        files.append("Cast/PulseCastActor.CompanionArms")
    t.build(
        "Companion",
        [
            g,
            F / "face.cs",
            F / "arm.cs",
            F / "Fixture.cs",
            HERE / "Pair.cs",
            *probes,
            *[S / (x + ".cs") for x in files],
        ],
        [mode],
    )


def verify_seats():
    """Build the ordinary seated fixture with and without the optional companion layer."""
    reference = F / "without-companion"
    for included in (False, True):
        t.OUT = F / "with-companion" if included else reference
        t.OUT.mkdir(exist_ok=True)
        shutil.copyfile(F / "bones.tsv", t.OUT / "bones.tsv")
        if included:
            t.SHARED.append("Cast/PulseCastActor.Companions")
        t.seated()
        t.seated(mirror=True)
    files = [p for p in reference.glob("*.tsv") if p.name != "bones.tsv"]
    assert len(files) == 6
    for original in files:
        assert filecmp.cmp(original, t.OUT / original.name, shallow=False), original.name
    print("Six seated, interruption and startle traces match with and without companion motion.")


if __name__ == "__main__":
    for tag in ("original", "current", "mirror"):
        build(tag)
    if "--seats" in sys.argv:
        verify_seats()
