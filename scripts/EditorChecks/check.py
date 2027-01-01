"""Exercise Editor-only smoke guards offline. Run python3 -B scripts/EditorChecks/check.py.

Requires the .NET SDK supplied with the pinned Unity install, but never starts Unity.
Compile the actual guard methods with isolated scene doubles in a temporary directory.
"""
from pathlib import Path
import json
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa


def between(text, first, after):
    start = text.index(first)
    return text[start:text.index(after, start)]


def methods():
    root = qa.DEFAULT_PROJECT / "Assets/Practice"
    ui = (root / "Scripts/PracticeRoom.UI.cs").read_text()
    orientation = (root / "Scripts/PracticeRoom.Orientation.cs").read_text()
    room = (root / "Scripts/PracticeRoom.cs").read_text()
    smoke = (root / "Scripts/PracticeSmokeTests.cs").read_text()
    session = (root / "Scripts/PracticeSession.cs").read_text()
    checkpoint = (root / "Editor/PracticeCheckpoint.cs").read_text()
    spatial = (root / "Scripts/PracticeSpatialQa.cs").read_text()
    routine = (root / "Editor/RoutinePlayVerification.cs").read_text()
    attempt = between(smoke, "float before=primary.Course.Stability;", "var instructor=wrongRoom")
    before, _ = attempt.split("yield return null;")
    assert "PracticeProcedureQa.Exercise(wrongCare,wrongTarget)" in before
    assert "primary.Course.Stability==before" in before and "!primary.treated" in before
    assert "wrongRoom.Visit.stability-1" not in smoke
    for source in (smoke, routine):
        assert "PracticeSpatialQa.RequiredRecoveryTool(room,care)" in source
    assert "using var isolated = new PracticeSession.VerificationScope(session)" in routine
    assert "if (!session.CanCertify) yield break;" in smoke
    assert smoke.count("if (!started) yield break;") == 2
    assert 'bool smoke=c.action is "smoke" or "smokecaptures";' in checkpoint
    assert 'if(!smoke && c.action!="inspect") DocumentationCamera.Clear();' in checkpoint
    gate = 'if (!PracticeSmokeTests.TryQueue(c.action=="smokecaptures")) return;'
    assert checkpoint.index("PracticeSceneSafety.Claim") < checkpoint.index(gate) < checkpoint.index("CHECKPOINT_COMMAND_DONE=")
    assert "AddComponent<PracticeSmokeTests>" not in checkpoint
    assert "Design/PracticeDevelopment/runtime-verification" not in smoke
    # Only the MonoBehaviour exercise body and engine data are doubled. Capture the
    # production iterator pump, try/finally path, completion log and temp file helper.
    return "\n".join([
        "using System; using System.Collections; using System.Collections.Generic;",
        "using System.IO; using System.Linq; using UnityEngine;",
        "using Flat=System.Numerics.Vector2; using First180.Practice;",
        "using PracticeSmokeTests=SmokeChecks; using PlayerPrefs=Storage;",
        between(spatial, "public partial class PracticeSession", "// Uses the live board"),
        "public partial class PracticeSession {",
        between(session, "public void Record(", "public void Next("),
        between(session, "public void Export()", "internal string WriteReport("),
        between(session, "public void ResetTraining()", "\n    }"),
        "}",
        "partial class OrientationChecks {",
        between(room, "void TickVisit()", "public void BeginEmergency()"),
        between(orientation, "void WalkOrientation()", "bool BlockedAtArrival("),
        "}",
        "partial class DesktopChecks {",
        between(ui, "bool Button(float", "void OnGUI()"),
        "void Paint(){",
        between(ui, "bool prior=GUI.enabled;", "DrawConversation();"),
        "DrawConversation();}",
        between(ui, "bool careDetails;", "// Both displays identify"),
        "}",
        "partial class SmokeChecks {",
        between(smoke, "bool ownsHost, documentCorrection;", "IEnumerator Exercise(PracticeSession"),
        between(smoke, "static string TemporaryReport(", "void CheckReport(PracticeSession"),
        between(smoke, "IEnumerator WaitForLoad(", "IEnumerator LoadFinished("),
        between(spatial, "public static TreatmentTool RequiredRecoveryTool(", "public static void AtRecoveryTable("),
        # Stop at the next method. The carousel test needs live Unity components.
        between(spatial, "static bool AttachedTo(", "public static void CheckCarousel("),
        "}"
    ])


def main():
    if not __debug__:
        raise SystemExit("Remove -O to enable source checks.")
    with tempfile.TemporaryDirectory(prefix="pulse-editor-checks-") as directory:
        work = qa.WORK = Path(directory)
        source = work / "Guards.cs"
        source.write_text(methods(), encoding="utf-8")
        refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        target = work / "SmokeChecks.dll"
        walk = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts/Incidents/OrientationWalk.cs"
        pace = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts/TutorialPace.cs"
        wing = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts/Gallery/FieldWingProgress.cs"
        qa.compile_cs(target, [source, HERE / "SmokeChecks.cs", HERE / "SmokeLaunchChecks.cs", HERE / "DesktopChecks.cs",
                               HERE / "OrientationChecks.cs", walk, wing, pace], refs, [], executable=True)
        target.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
            "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
        subprocess.run([str(qa.DOTNET), str(target)], cwd=work, env=qa.environment(), check=True)


if __name__ == "__main__":
    main()
