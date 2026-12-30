# Fabrication Workshop • The inspection walk

The technician used to reach into empty space at both ends of the inspection aisle. The seven adult rigs measured up to 0.983 m from the standing axis to an extended right hand. At the south and north stops the closest work-height surfaces were 1.971 m and 1.354 m away.

The technician now turns toward the rack or drill guard at the south end and checks the corresponding posted notice at the loading doors. The side changes on the next circuit. Across the workshop, the visitor pauses to check the status board and follows the moving gauge through the observation glass. A small transform attached to the existing wrist mesh follows its actual motion.

The new logic is in `Scenarios/Workshop/ScenarioRoutine.Workshop.cs`. `ScenarioRoutine.Navigation.cs` calls it only at the two workshop roles’ existing stops. `ScenarioRoutine.Reactions.cs` binds the landmarks and skips the unreachable work gesture. The inspection yields to conversation, nearby player attention and the incident. The separate tool inspector, training controls, care sequence and scoring are unchanged.

## Offline checks

| Check | Result |
| --- | --- |
| 4,096 training and 4,096 scored visits at 15, 72 or 90 Hz | Each simulation showed both a technician inspection and a gauge observation. The former branch requested 23,874 unsupported reaches. The new branch requested zero. Positions, travel legs, remaining pauses and next action times matched at every sample. |
| Attention priority | 192 interruptions covering the incident, speech, a competing gesture and a nearby player produced no new inspection glance. Missing scenery also left the stops functional. |
| Reimported adult rigs and workshop meshes | 45 landmark rays, 56 sightlines to the observers and 1,536 rays through the glass reached the intended targets. The gauge test sampled 96 positions on the moving robot. All eight possible patient positions were reserved together. |
| Existing fixtures | 1,679 workshop checks and 4,480 delivery checks passed. Café, Relay Hall and Parcel Exchange regression suites also passed independently. |

Run `python -B scripts/WorkshopRhythm/check.py` from the repository root using the project's Blender Python environment and PracticeQA managed SDK. The script creates a temporary folder in `tmp/workshop-activity-audit`. It replays the ordinary walk and gesture branches with the production director, opening bounds, two errand routes and gauge calculation. Each trial ends at the earlier of 16 seconds or the earliest modeled onset. The test uses sampled dwell times and an unobstructed aisle. An observation requires an active gaze target and body direction within about 20° of it. It does not measure pupil motion, live crowd interference, glass rendering or headset tracking.

## Suggested Unity captures

Use Game view, first with a 1.18 m eye height, then at 1.65 m. These X and Z coordinates are in metres. Each view shows the actor and landmark together with 16.1–48.9° horizontal separation across the tested shots. The three standing spots passed the floor occupancy check.

| Stand at X, Z | Capture |
| --- | --- |
| −0.25, 2.77 | Face the loading doors. Catch the technician turning toward the Bay 04 number or isolation notice at the first pause. |
| 5.12, −3.50 | Aim between the visitor and the inspection window. Record the display glance, the probe moving behind the glass and the return to the aisle. |
| −1.20, 1.40 | Watch the technician return toward z 4.70 and scan the rack or the D04 guard. Keep the empty hands and equipment in frame. |

Repeat during a conversation and an incident to check the interruption. These are capture instructions. No Unity screenshot was produced by this study.
