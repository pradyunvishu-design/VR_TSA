"""Run managed integration fixtures with test doubles. The Unity Editor is never launched."""
import argparse
import json
from pathlib import Path
import subprocess

from compile import NETSDK, DOTNET, WORK, DEFAULT_PROJECT, compile_cs, environment

HERE = Path(__file__).resolve().parent
FIXTURES = {
    "recording": ["Showcase/RecordingRun","Showcase/PracticeSession.Recording","PracticeSession",
                  "Gallery/FieldWingProgress",
                  "Showcase/RecordingTimeline","Showcase/RecordingDirector","Showcase/RecordingDirector.Playback",
                  "Interface/PracticeOptions","Interface/PracticeSession.Options",
                  "PracticePortal","Interface/PanelMode","Interface/PracticeRoom.Pause",
                  "Debrief/ReviewBook","Debrief/ReviewBoard","Debrief/ReviewBoard.Cases","Encounter",
                  "ScenarioCatalog","AnalyticsManager","Incidents/CaseMetrics","Incidents/EmergencyDirector",
                  "Cast/CastRoster","Incidents/PatientCourse","Incidents/WitnessResponse"],
    "sound": ["PracticeAudio", "Acoustics/PracticeAudio.Places", "Acoustics/ClipShelf",
              "Acoustics/PracticeAudio.Interface", "Acoustics/PracticeSession.Sound",
              "Acoustics/PracticeAudio.Dialogue", "Acoustics/DialogueShelf",
              "Acoustics/VoiceEnvelope","Acoustics/EditorTake",
              "Acoustics/SoundSpots", "Acoustics/SoundPolicy", "Acoustics/CueDirectory",
              "Acoustics/RoomBus", "Acoustics/RehearsalFoley", "Interface/PracticeOptions"],
    "landing": ["InputReview/LandingPolicy", "InputReview/LandingHold","InputReview/LandingCursor"],
    "delivery": ["ScenarioRoutine.Navigation", "Incidents/WitnessResponse", "Incidents/EmergencyDirector",
                 "Incidents/WalkSurface", "Incidents/WalkingMap", "Incidents/RecoveryBerth",
                 "Incidents/DeliveryPoint", "ScenarioCatalog", "Cast/CastRoster"],
    "talk": ["Encounter", "ScenarioCatalog", "Incidents/CaseMetrics", "Incidents/EmergencyDirector",
             "Incidents/WitnessResponse", "Incidents/PatientCourse", "Cast/CastRoster",
             "Communication/RoomTalk", "Communication/RoomTalk.Input", "Communication/CommandGrammar",
             "Communication/Exchange", "Communication/PracticeDial"],
    "controllers": ["Hands/ControllerHands", "Hands/HeadTracking", "Hands/ControllerAim", "TreatmentTool"],
    "care": ["Encounter", "ScenarioCatalog", "Incidents/CaseMetrics", "TreatmentTarget",
             "TreatmentManager", "TreatmentTool", "Care/ToolFrame", "Care/TreatmentTool.Presentation",
             "Care/TreatmentManager.HandActions","Showcase/RecordingStroke","Showcase/RecordingSequence","Showcase/RecordingResponder",
             "Showcase/RecordingRun","Showcase/RecordingReadout","Showcase/RecordingReview","Showcase/RecordingView","Showcase/RecordingView.Supplies",
             "Showcase/RecordingShots","Showcase/RecordingShots.Marks",
             "Communication/CommandGrammar","Communication/PracticeDial","Communication/Exchange",
             "Incidents/WitnessResponse","Interface/PanelMode",
             "Care/TreatmentSkill", "Care/TreatmentManager.Skill",
             "Care/TreatmentManager.Contacts", "Care/InjectorPractice", "Care/TreatmentManager.Injector",
             "Care/VisualCheck", "Care/TreatmentManager.Observation", "Care/PracticeRoom.TrainingFinish",
             "Care/PracticeProcedureQa", "Incidents/EmergencyDirector", "Cast/CastRoster",
             "Care/AirwayPractice", "Care/TreatmentManager.Airway", "Incidents/PatientCourse",
             "Care/PressurePractice", "Care/TreatmentManager.Pressure",
             "Care/BandPractice", "Care/TreatmentManager.Band",
             "Care/TrailPractice", "Care/TreatmentManager.Trail",
             "Care/RecoveryPractice", "Care/TreatmentManager.Recovery",
             "Care/PocketMechanism", "Care/TreatmentManager.Pocket"],
}


def run(project, name):
    folder = HERE / "Fixtures" / name
    sources = [project / "Assets/Practice/Scripts" / (part + ".cs") for part in FIXTURES[name]]
    sources.extend(sorted(folder.glob("*.cs")))
    refs = list((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    out = WORK / "fixtures" / name / (name + ".dll")
    out.parent.mkdir(exist_ok=True, parents=True)
    flags = ["PULSE_TESTS"] + (["UNITY_EDITOR"] if name in ("care","sound") else [])
    if name=="controllers":
        flags.append("ENABLE_INPUT_SYSTEM")
    if name == "delivery":
        # Keep the real approach planner and eligibility code. Replace the scene
        # collider collector with a controlled floor and the animation rig with a walker.
        root = project / "Assets/Practice/Scripts"
        nav = (root / "Incidents/VenueNavigation.cs").read_text()
        behavior = (root / "ScenarioRoutine.Reactions.cs").read_text()
        routine = (root / "ScenarioRoutine.cs").read_text()
        adapter = out.parent / "Routing.cs"
        adapter.write_text(
            nav[:nav.index("        internal VenueNavigation(PracticeRoom room)")]
            + nav[nav.index("        static GroundPoint Point("):]
            + "\nnamespace First180.Practice { public sealed partial class ScenarioRoutine {\n"
            + "#pragma warning disable 0649 // Only the gameplay attributes required for the fixture are assigned.\n"
            + routine[routine.index("        sealed class Witness"):routine.index("        Witness AddWitness(")]
            + "#pragma warning restore 0649\n"
            + behavior[behavior.index("        Witness Person("):behavior.index("        public bool AssignDuty(")]
            + "\n}}\n")
        sources.extend([HERE / "Fixtures/care/Geometry.cs", adapter])
    compile_cs(out, sources, refs, flags, executable=True)
    out.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([str(DOTNET), str(out)], env=environment(), check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=DEFAULT_PROJECT)
    parser.add_argument("cases", nargs="*")
    args = parser.parse_args()
    for spec in args.cases or FIXTURES:
        if spec not in FIXTURES:
            parser.error("Unknown fixture " + spec)
        run(args.project.absolute(), spec)
