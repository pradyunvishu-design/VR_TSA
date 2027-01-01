"""Run the room's observation, procedure and ROOK handoffs with offline scene doubles."""
import os
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent))
from ConsentStudy.check import qa, fixture, run


def check(out):
    qa.WORK = out
    code = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts"
    care = fixture.HERE / "Fixtures/care"

    def part(name, start, stop):
        text = (code / (name + ".cs")).read_text()
        begin = text.index(start)
        return text[begin:text.index(stop, begin)]

    # The main care suite uses a simplified TryAction and room messages. In a
    # disposable copy replace those with the same methods the player runs.
    scene = (care / "CareScene.cs").read_text()
    def replace_region(start, stop, replacement=""):
        nonlocal scene
        begin = scene.index(start)
        scene = scene[:begin] + replacement + scene[scene.index(stop, begin):]

    replace_region("public class Patient {", "public bool SelectingPatient", "public bool visible=true;\n")
    replace_region("public string Surroundings=>", "public string[] patientLabels")
    replace_region("public void ShowObservation(", "public Patient Primary")
    replace_region("public void CoachTechnique(", "public void EmitLocalCue(")
    replace_region("public bool TryAction(", "    public class ResponderHand", "}\n")
    scene = scene.replace("class Phone :", "partial class Phone :")
    scene_file = out / "CareScene.cs"
    scene_file.write_text(scene)

    drill = out / "Drill.cs"
    drill.write_text((care / "CareChecks.cs").read_text().split("    static void Main()")[0] + "}\n")
    methods = out / "FromProduction.cs"
    if "RefreshCheckCue();" not in part("RookInstructor", "void LateUpdate()", "bool visible ="):
        raise AssertionError("The binding must run before ROOK is displayed")
    methods.write_text(
        "using UnityEngine;\nnamespace First180.Practice { public partial class PracticeRoom {\n"
        + part("PracticeRoom.Care", "internal void CoachTechnique(", "public void Complete(")
        + part("PracticeRoom.UI", "internal string CurrentTrainingInstruction", "void DrawResult(")
        + part("PracticeRoom", "internal void RepeatInstruction()", "internal void AskRook()")
        + part("PracticeRoom", "void PresentInstruction(", "public const string SearchPrompt")
        + "} public partial class RookInstructor {\n"
        + part("RookInstructor", "public void Present(", "void Configure(")
        + part("RookMotion/RookInstructor.World", "internal void Repeat()", "internal void Ask()")
        + "} }\n")

    files = fixture.FIXTURES["care"] + [
        "Care/PracticeRoom.Observation", "Incidents/PatientFindings", "RookMotion/RookPose"]
    sources = [code / (name + ".cs") for name in files]
    sources += [care / name for name in ("Geometry.cs", "RecoveryArt.cs", "PocketChecks.cs")]
    sources += [scene_file, drill, methods, HERE / "Adapters.cs", HERE / "Checks.cs"]
    run(out, "HandoffPrompts", sources, ["UNITY_EDITOR"])


if __name__ == "__main__":
    root = qa.ROOT / "tmp/usability-sweep"
    root.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=root) as temp:
        os.environ["TMPDIR"] = os.environ["TEMP"] = os.environ["TMP"] = temp
        check(Path(temp))
