# PULSE reach and targeting review

30 December 2026 · Practice build · Offline geometry and source tests

**Every patient location had a route from the entrance.** The new targeting rule selected the intended site on all 66,640 ideal centred rays. The most important remaining checks are how the player understands a hidden abdominal contact, whether a tall player can comfortably reach the low trainer target and whether the workshop pad is easy to select at close range.

## Reproduce

Run [the probe](../../../../scripts/ReachStudy/probe.py) from the repository root in a fresh Python 3.13 process with [the existing Blender environment](../../../../scripts/CastPipeline/requirements.txt) and the .NET SDK provided with Unity 6000.5.10f1.

```sh
tmp/cast-env/bin/python -B scripts/ReachStudy/probe.py
```

The probe resets its own in-memory Blender scene. It uses PracticeQA to compile the C# checks in a temporary directory, which is removed on exit. For an alternate installation, set `PULSE_UNITY_HOME` to the installation root used by [PracticeQA](../../../../scripts/PracticeQA/compile.py). No Unity process, headset or microphone is required.

[Sampling](../../../../scripts/ReachStudy/sample.py) uses the five scenes’ lead animation references, seven adult LOD0 FBXs, five frames per distress take, the actor’s treatment landmarks, the fitted pressure sleeves, both gloves and five equipment models. The 875 pose samples include the diner’s initial, bent and upright states, four reaction extremes and fourteen transition samples per distress frame. The transition isolates the posture change by freezing the underlying distress frame.

[The harness](../../../../scripts/ReachStudy/Check.cs) compiles the actual `AirwayPractice.cs`, `WalkSurface.cs` and `WalkingMap.cs`. It also copies the current aim, near, area label, stance, assisted support, posture gate and guidance code into a temporary C# class. Stand-ins supply vectors, room state, transforms and explicit visibility. **322,700 selector and stance traces agreed with the numerical study.** These consist of 266,560 displaced holds, 27,580 desktop observations across two pitch limits and 28,560 offset controller observations. Sixty gesture sequences passed at 30, 60, 72, 90 and 120 Hz. The harness checks overlap, occlusion, patient filtering, stance, a missing support input, release and re-arming. It also checks the same anatomical label in both modes and verifies that Assessment does not send a coaching line through `Report`.

## Assisted aim and camera limits

[The picker](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Contacts.cs) ranks perpendicular distance to the ray, breaking exact ties by depth. A continuing press can retain its site by 12.5 mm. The test uses eye heights of 1.20 and 1.65 m and hand origins of 0.90 and 1.30 m, at horizontal distances of 0.6, 0.8, 1.0, 1.2, 1.6, 2.0 and 2.2 m. Frontal bearings cover ±45° in 15° increments. Diner bearings are 30°–90° on either side of rear for the back and ±60° from rear for the abdomen.

| Probe | Result |
|---|---|
| Centred rays before pitch or wall limits | Prior distance and trigger bias displaced 1,624 of 66,640. The current rule displaced zero. |
| 10 mm drift in four directions | 498 switches with a fresh press, zero on a continuing press. |
| 20 mm drift in four directions | 2,643 fresh switches, 345 while held, out of 266,560. The prior site clears on release. |
| Offset hands | 28,560 of 28,560 centres selected from 0.8, 1.12 or 1.4 m. Each hand starts 25 cm forward, 18 cm sideways and 30 cm below the eye. |
| Far diner, 2.45 m from the floor mark | The 2.6 m true-distance limit excluded 490/700 eye and 430/700 hand rays at the back, plus 334/630 eye and 157/630 hand rays at the abdomen. Stance alone cannot establish reach. |

The [desktop camera](../../../../New%20Unity%20Project/Assets/Practice/Scripts/PracticePlayer.cs) retains 65° upward travel. At 1.65 m eye height, 13,790 positions clear of the six patient boxes were tested at 0.30, 0.40, 0.50, 0.60, 0.80, 1.12 and 1.40 m. Increasing downward travel from 70° to 82° reduced clipped rays from 808 to 111. After applying the target cone, losses dropped from 123 to 5. Road pad losses fell from 30 to zero, workshop from 34 to five, and both trail sites from a combined 59 to zero.

**Reproduce the five misses.** In Workshop use Amara at distress frames 4, 22, 44, 66 or 84. Place the eye 0.50 m away, 30° toward imported +X from the front. Pitch straight down toward the pad as far as allowed. The ray selects the hand. Recheck from 0.60 m and 0.80 m. All sampled desktop positions at 0.60 m or farther passed. Keep the neutral area label so the player can see where the pointer lands.

## Diner transition and visibility

The [actor bend](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Cast/PulseCastActor.Airway.cs) moves the back site 425–513 mm and the supporting chest site 308–388 mm. At 60 Hz a pointer held still from the initial back centre remained eligible through frame 12 on 1,168/2,100 eye and 1,277/2,100 controller traces. By frame 30 none were still aligned. The [updated posture gate](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Airway.cs) rejects the early press, waits for the pose to settle and requires a release. The source test also checks that starting outside reach fails and walking out of stance and reach clears support.

At 1.12 m, rays from both eye heights intersected the actor mesh more than 30 mm before the back centre on 15/700 views. **All 630 rear abdominal views hit the visible body 143–343 mm before the marker**, with a median of 252 mm. The patient’s own collider is allowed by the targeting code. Verify that the area label remains readable behind the actor and accurately identifies an intentionally wrong aim. Avoid revealing which location is correct in Assessment.

## Direct reach

[The reach model](../../../../scripts/ReachStudy/direct.py) pairs 35 patient poses with the seven characters’ arm proportions, producing 245 cases per eye height. It tries either controller at 0.30–0.90 m in 20 mm increments and bearings every 3°, excluding positions within the 0.25 m player radius of the six fixed patient boxes. The arm boxes extend 0.416 m to either side even while the fitted torso bends. Controller offsets are measured on the exported glove and tool contact frames. Distances are game geometry. They have no clinical or human-performance meaning.

| Placement proxy | 1.20 m | 1.45 m | 1.65 m | 1.82 m |
|---|---:|---:|---:|---:|
| Café trainer at centre with valid axis | 245 | 245 | 55 | 0 |
| Café trainer with up to 112 mm of the allowed proximity | 245 | 245 | 195 | 20 |
| Diner back, centred and shoulders square | 97 | 147 | 80 | 17 |
| Diner back, allowing shoulder yaw and contact offset | 245 | 245 | 245 | 122 |
| Diner abdomen, centred and shoulders square | 245 | 245 | 105 | 7 |
| Diner abdomen, allowing shoulder yaw and contact offset | 245 | 245 | 245 | 108 |
| Each road, workshop and trail primary centre | 245 | 245 | 245 | 245 |

Diner samples include initial support and the current pivot allowance. The alternate test adds ±30° shoulder yaw and up to 55 mm lateral and 34 mm vertical displacement within the existing contact corridor. At 1.65 m, requiring the supporting palm to follow the final chest point reduced square back placements from 80 to 70. The trainer calculation includes its 135 mm grip-to-tip offset and actual axis cone. Other primary placements allow unrestricted wrist orientation and exclude subsequent buckle, pull and drape operations. Passing a length check cannot establish that both controllers, elbows and torso can safely share that space. Arm proportions come from stylized meshes, eye heights are deliberately crossed with all sizes and the model omits body lean, joint limits, tracking loss and player comfort. Preserve assisted pointing and verify that changing modes is easy before asking a player to reach low.

## Routes and remaining checks

[Route tests](../../../../scripts/ReachStudy/Routes.cs) combine static scene footprints, the lead's patient boxes and copies of that footprint at both variants of every other slot. This overstates simultaneous occupancy by fixed patient positions. The tests check paths from spawn and a clear static line to the patient at 0.8, 1.12 and 1.4 m. All 40 marks had an approach and all 80 routes to the two cart access points passed. Overall 1,091/1,128 approaches passed, including 230/240 diner back and 216/216 diner rear. The second west workshop mark at (−3.75, −1.55) was tightest with 9/21. Road and trail had 16/21 and 12/21 respectively at their second west marks.

The numerical ray model omits intersections with a collider containing its origin and estimates the trigger radius using the largest transformed axis. See Unity’s [Physics.Raycast](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Physics.Raycast.html) and [SphereCollider.radius](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SphereCollider-radius.html). The exact trigger, visibility and route tests are independent. They do not execute PhysX, animated crowds, procedural props, wardrobe shaders, the final camera or live input.

In Unity, inspect these three views before treating the study as confirmed.

1. **Diner Game and Scene views** with both controllers visible. Repeat from either side and behind, press during the bend, release and retry, move too far away, then return. Verify area names, re-arming, pose timing and the lack of Assessment coaching.
2. **Workshop Game view** with the west cart, Amara’s pad, selected area and pitch visible. Repeat at 0.50, 0.60 and 0.80 m with a moving witness. Check the recovery stand after delivery.
3. **Seated and standing headset views** for the low café trainer, both worker devices, the trail wrap and the finger dressing. Check both hands, one-controller pointing, available clear space, actual equipment pickup and uninterrupted holds. Record any early release or controller collision. No Unity screenshots or physical test results were produced by this probe.
