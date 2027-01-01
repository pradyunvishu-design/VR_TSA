# PULSE • Start here

**AI-assisted practice branch, 1 January 2027 UTC** · [New map areas and Scout route](CourtReview/README.md) · [Treatment challenges and CPR](SkillReview/README.md) · [Panels and ROOK in motion](PanelReview/README.md) · [16 Mac Unity captures](MacReview/PULSE-Unity-Mac.pdf) · [Latest Play Mode checks](SkillReview/PlayMode.txt) · [Illustrated report](../ScenarioRoutines/PULSE-development-report.pdf) · [Full screenshot archive](../ExpandedVenues/PULSE-documentation-and-screenshots.zip) · [Change log](Checkpoints.md)

The first challenge is noticing when an everyday activity turns into an emergency. Pick a location in the gallery, follow a customer or worker and look for a change. In Training, ROOK travels with you, then offers one step at a time when the incident is visible. In Certification, a sound can draw attention from outside your view. The robot stays out of the scene.

## Open a clean review copy

The overhaul is on `codex/pulse-immersive-practice`. Keep your current work intact by cloning into a new directory from a parent folder outside your other project. Anyone on the team with repository access can use the same command in Terminal or PowerShell.

```sh
git clone --branch codex/pulse-immersive-practice https://github.com/pradyunvishu-design/VR_TSA.git PULSE-Practice
```

1. Use Unity Hub to add the **New Unity Project** folder inside **PULSE-Practice**. It contains `Assets`, `Packages` and `ProjectSettings`. Use the pinned **Unity 6000.5.10f1** Editor. Keep each computer’s Library local.
2. After the first import, check the Console. Open **Assets/Practice/Scenes/TrainingHub.unity** and press Play. The rig and controls start here. The separate **FIRST180_Lobby** scene contains the additive artwork.
3. Walk toward the Switchback window or select it. Open the pause panel to adjust comfort, display and interaction options. Return to the gallery to try a different place.
4. To refresh this separate review copy later, save and close the Editor. Run `git status -sb` in PULSE-Practice. Confirm the branch name and that your edits are safe before `git pull --ff-only`. Stop for review if branches have diverged. There is no need to commit machine-specific changes or copy another laptop’s Library.

The repository includes the models Unity needs to import. Blender source archives, optional development voices, API keys and other devices’ caches are unnecessary. A successful GitHub Actions check verifies the project link only. Each machine imports the project locally.

## Try one complete loop

| Goal | Desktop |
| --- | --- |
| Move and aim | WASD to move. Click the floor or press Tab for mouse look. Press Tab to use the cursor. Left and right arrows turn. I and K aim up and down. |
| Use the menus | Press Esc for Movement, Access and Sound. Use Reduce motion under Movement to skip ROOK's turns. In the gallery, H opens the training record. |
| Practice CPR rhythm | Press H in the gallery and choose CPR practice. Start a 30-second round with Space or click. This separate timing exercise gives no case credit. |
| Focus on a patient | Move close after choosing a patient. Use the left tray, fold it or select Back to room. A personal device stays with its owner. During Certification, retrieve equipment or ask a helper for a kit and open it. |
| Review technique | Look for the white marker and the bracket on the Training meter. Each case has an independent precision score. Only five perfect care results unlock Certification. |
| Manage the care panel | Choose Details for the patient record and additional controls. Collapse restores the compact view. A controller ray highlights the active control. Press the trigger to select. |
| Choose a location | Approach an entrance, use E or select the corresponding window. The five Training topics are available in any order. |
| Scout a map | Before an emergency, press M or choose Scout route. Collect three gold rings or press M again to leave. Training only. |
| Look for a change | Explore freely or follow the optional route. Watch for changes in motion and breathing. Try again muted to compare the visual cues. |
| Ask a person | Face them and tap C. Choose a question or delegate a job. On supported players, hold V for a short request. The Mac Editor uses the manual controls. |
| Examine and use objects | E to inspect or pick up. F to check or use. Follow ROOK’s placement and motion instructions. Press H to repeat a Training prompt. T opens the simulated phone. It cannot dial a live number. |
| Finish a case | Return to the gallery. Earn a personal best of 100% in each of the five Training cases to unlock the independent run. Check the [scoring rules](PracticeScoring.md). |
| Rehearse a demonstration | In the desktop gallery use **Esc → Rehearse 2:30**. Four ordinary-speed preparation cases run before the countdown. Record the timed part externally. Esc cancels. This scripted rehearsal gives no learner credit. |

## Follow the evidence

| Location | Environment | What to watch |
| --- | --- | --- |
| Switchback Coffee | [Café window](BlenderScreens/01-Switchback.png) | [Ordering and pickup](CafeRhythm/README.md), [contact and sound timing](CafeContact/README.md) |
| Relay Hall | [Lunch hall](BlenderScreens/02-Relay-Hall.png) | [Tray handling and sightlines](RelayRhythm/README.md), [glove placement](DinerFit/README.md) |
| Parcel Exchange | [Dispatch floor](BlenderScreens/03-Parcel-Exchange.png) | [Cart stop and crossing](ParcelRhythm/README.md), [pressure handoff](WorkerFit/README.md) |
| Fabrication Workshop | [Guarded workstations](BlenderScreens/04-Fabrication.png) | [Inspection and incident](Rooms/Workshop/README.md), [access to equipment](CaseAccess/README.md) |
| North Ridge | [Open-air trail](BlenderScreens/05-North-Ridge.png) | [Wind and route markers](Rooms/Trail/Handoff.md), [winter layers](TrailGrip/README.md) |

- [Mac Blender register](BlenderScreens/README.md) explains the first 11 actual Blender windows. The [equipment screenshots](InteractionScreens/README.md) add 11 Blender windows and specify the Unity tests still required. The [earlier Windows records](../ScenarioRoutines/README.md) show a different revision. The [review layouts](ReviewStudio/README.md) use synthetic test values.
- [Cast data](Cast/README.md), [ROOK gestures](RookMotion/README.md), [discovery checks](DiscoveryStudy/notes.md) and [rehearsal framing](ShowcaseLens/README.md) describe the motion and interaction checks.
- [Recording workbook](AudioList/PULSE-Audio.xlsx), [sound and music plan](AudioList/README.md), [dialogue recording list](DialogueList/README.md) and [local listening notes](DialogueList/Listening.md) separate the team’s deliverables from temporary voices. ROOK uses text and gestures. [Voice input](Speech/Validation.md) is optional.
- [Platform setup](Platform/Quest-and-desktop.md), [frame study](FrameStudy/README.md) and [test tools](../../../scripts/PracticeQA/README.md) explain the remaining checks. Unity on Mac passed the desktop Play Mode checks. Use **PULSE → Build Mac practice player** to produce a locally signed app under `output/Mac`. Its window still says “New Unity Project”. OpenXR, physical controllers, microphones and frame timing need separate device tests.
- [Clinical review](ClinicalReview.md), [event review](EventReview.md) and [source inventory](Sources/README.md) list open human decisions. This exercise cannot certify real first-aid skills. Have an instructor check the scenarios and an advisor confirm student contribution and permissions before using any part for an event.
