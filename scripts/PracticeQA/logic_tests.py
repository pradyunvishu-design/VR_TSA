"""Compile the simulation's portable rules as a small .NET test executable."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import subprocess

from compile import DEFAULT_PROJECT, NETSDK, DOTNET, WORK, compile_cs, environment
from scene_layout import all_floors

RULES = (
    "ResponderProgress.cs", "Care/SkillRehearsal.cs", "TutorialPace.cs",
    "Showcase/RecordingRun.cs", "Showcase/RecordingTimeline.cs", "Showcase/RecordingShots.cs", "Showcase/RecordingShots.Marks.cs",
    "../Editor/VerificationSteps.cs",
    "Acoustics/CueDirectory.cs", "Acoustics/SoundPolicy.cs", "Acoustics/RehearsalFoley.cs",
    "Incidents/ActivityCadence.cs", "Incidents/OrientationWalk.cs",
    "Debrief/ReviewBoard.cs", "Debrief/ReviewBoard.Cases.cs",
    "Debrief/ReviewBook.cs",
    "Interface/PanelMode.cs",
    "Hands/ControllerLayout.cs", "InputReview/LandingHold.cs",
    "Interface/PracticeOptions.cs",
    "Interface/DesktopFocus.cs",
    "Care/VisualCheck.cs",
    "Incidents/DeliveryPoint.cs",
    "RookLessons/TechniqueFrame.cs",
    "Incidents/PatientFindings.cs", "Interface/PointerFocus.cs",
    "Communication/Exchange.cs", "Communication/PracticeDial.cs",
    "ScenarioCatalog.cs", "Encounter.cs", "AnalyticsManager.cs", "Cast/CastRoster.cs", "Cast/WardrobePlan.cs",
    "Incidents/EmergencyDirector.cs", "Incidents/WalkingMap.cs", "Incidents/WalkSurface.cs",
    "Incidents/WitnessResponse.cs", "Incidents/CaseMetrics.cs", "Incidents/PatientCourse.cs",
    "Communication/CommandGrammar.cs", "FieldKit/KitMechanism.cs", "Care/InjectorPractice.cs", "Care/AirwayPractice.cs", "Care/PressurePractice.cs", "Care/BandPractice.cs", "Gallery/GalleryVisits.cs", "Gallery/GalleryRecord.cs", "Gallery/FieldWingProgress.cs", "RookMotion/RookGuide.cs", "RookMotion/RookBrief.cs",
    "Care/TrailPractice.cs", "Care/PocketMechanism.cs", "Care/RecoveryPractice.cs", "Incidents/RecoveryBerth.cs",
)


def run(project: Path, extra: list[str]) -> None:
    source = project / "Assets/Practice/Scripts"
    tests = Path(__file__).resolve().parent / "Tests"
    cases = [source / name for name in RULES]
    cases += list(tests.glob("*.cs"))
    references = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    output = WORK / "logic/PulseLogic.dll"
    compile_cs(output, cases, references, ["PULSE_TESTS"], executable=True)
    output.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    scene_map = output.with_suffix(".floors.json")
    scene_map.write_text(json.dumps(all_floors(project)))
    subprocess.run([str(DOTNET), str(output), str(scene_map), *extra], env=environment(), check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=DEFAULT_PROJECT)
    args, remaining = parser.parse_known_args()
    run(args.project.absolute(), remaining)
