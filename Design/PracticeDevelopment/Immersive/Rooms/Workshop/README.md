# PULSE · First Aid in VR | Fabrication Workshop

Integration base `52c766c`. Bring over `New Unity Project/Assets/Practice/Scenarios/Workshop/` and `Workshop.meta`. `PracticeRoom.Workshop.cs` installs `WorkshopActivity` in room 3. `WorkshopHardware.cs` mounts the FBX and material from `Resources/PulseWorkshop`. The serialized scene requires no edit.

![Offline model proof from the reimported FBX with a stand-in tabletop and guard upright](Workshop-Offline.jpg)

## Checkpoints

| Change | Evidence and refinement |
| --- | --- |
| Optional inspection | From the island’s east side, aim at the gold grip within 1.55 m. Click, E or either trigger swings the North Ridge bracket 76° in 0.56 s onto the pins and back on the next press. The 249 × 195 mm fixture occupies the loose-part space at (0.31, 0.981, −17.83). Review caught and removed an overlapping lip face. |
| Ordinary work | Slot 11 uses the shared Working gesture and gaze to examine the existing spanner. Visit-seeded checks yield to speech or an occupied actor and skip missing rigs and props. The shared routine owns hand alignment and release. |
| Incident | When the incident starts, the grip locks, the hinge holds its angle and the inspection stops. The east guard pilot goes dark and the contact opens immediately, settling over 0.14 s. Review added a protective rim around the pointer. The display is passive. Aid never depends on this activity. |
| Footprint | Five meshes, 3,272 triangles, one material using Places shader and grain, one trigger. Reimport passed 153 bracket poses, 43 contact poses, six eye/hand rays, and drawing, vice, isolator and spanner checks. Across 2,440 mark and route samples, minimum horizontal distances from centerlines to swept bounds were 3.045 m at the island and 0.755 m at the guard. |

## Student Foley brief

Connect `PracticeRoom.LocalCue` to the shared mixer for playback, distance, mute and captions. Use short original mono recordings made with safe desk props. Keep the incident cue audible and omit music during emergencies.

| Cue ID | Suggested file | Trigger and sound |
| --- | --- | --- |
| `workshop.bracket_seat` | `Workshop_BracketSeat.wav` | At the completed downstroke, a small double metal tick on the two shoulders. Suppress if interrupted. |
| `workshop.bracket_lift` | `Workshop_BracketLift.wav` | At release from the seated position, a quiet hinge rub with a short spring click. |
| `workshop.contact_trip` | `Workshop_ContactTrip.wav` | Once at the guard when the pilot goes out, a compact mechanical clack under the shared spindle tail. |
| `workshop.spanner_floor` | `Workshop_SpannerFloor.wav` | Once as the existing collected tool reaches floor height, a light ring with a short rebound at its measured position. |

## Offline reproduction

Run from the isolated Workshop checkout. The last two commands use the provided read-only Places environment. The proof command writes `tmp/workshop/Workshop-Offline.jpg`. `hardware.py` is the optional source for regenerating the FBX.

```sh
python3 -B scripts/PracticeQA/compile.py mac mac-new win quest
python3 -B scripts/PracticeQA/check_scenes.py
python3 -B scripts/PracticeQA/test_scenes.py
python3 -B scripts/PracticeQA/logic_tests.py
python3 -B scripts/RoomCheck/Workshop/check.py
tmp/places-py/bin/python -B scripts/RoomCheck/Workshop/inspect_model.py
tmp/places-py/bin/python -B scripts/RoomCheck/Workshop/proof.py
```

All four targets compiled against 6000.5.10f1. Seven scenes, 435 distinct GUIDs, eight scene tests and 414,440 shared assertions passed. The real layer, prop and dispatch branches passed 1,679 assertions with synthetic hits and engine doubles, covering both modes, pause/loading, interrupted strokes, duplicate input, missing assets and frame-rate variation. Switching the test from sequential seeds to 128 seeded random draws expanded coverage from six to seven adult leads, with all eight marks. Blender 5.3.1 reopened the FBX for checks and proof.

## Pending Unity captures and device checks

Use `Assets/Practice/Scenes/Workshop_LostLimb.unity` with the merged venue art. Positions are world metres. FOV values are vertical for 16:9 review cameras.

| View | Eye → aim | Capture |
| --- | --- | --- |
| Assembly island | (1.21, 1.62, −17.83) → (0.31, 1.06, −17.83), 44° | Raised, halfway and seated. Include the cobalt drawing, grip and vice. Check rest height and the existing spanners. |
| Tool inspector | (5.20, 1.55, −22.59) → (6.67, 1.27, −22.62), 48° | First inspection and release. Check grip alignment, gaze and interruption during speech. |
| Guard outside the line | (4.30, 1.66, 2.17) → (4.40, 1.44, 3.98), 38° | Before onset, first incident frame and +0.20 s. Verify the mount against the east post and keep the original isolator visible. |
| Responder approach | (1.28, 1.62, −22.80) → (3, 1.10, −21), 60° | On a visit using this mark, capture the tool landing, covered presentation, clear approach and pressure interaction. Repeat from the north aisle on a second visit. |

Verify desktop click/E, both tracked triggers, simultaneous presses, a paused stroke, resume, onset mid-stroke, and a full run skipping inspection. Check guided visibility and muted discovery, unassisted Certification, denied-microphone fallback, pressure, results, return to hub and a fresh visit. Confirm cue routing, actual lighting, depth in stereo, device reach and Quest frame time. Unity, live audio and hardware checks remain pending.

## Sources and scope

- The geometry and code are original AI-assisted practice work. Student and advisor review remains required under [EventReview](../../EventReview.md). The integration contract is [SceneActivity](../../SceneActivity.md). Atlas context came from `Agent Context.md` and `projects/VR-TSA - ce8835.md`. Current scene transforms, `ScenarioRoutine`, `RoutineStations`, `PulseCastActor`, `VisitPlan` and `VenueSeats` determine placement and ownership.
- The locating fixture illustrates the relief used to avoid binding on a second hole. [Carr Lane, Types of Locating Pins](https://www.carrlane.com/engineering-resources/technical-information/manual-workholding/locating-devices/locating-pins)
- The contact window depicts the scenario's shutdown. Actual hazardous-energy isolation requires separate verification by authorized personnel. The intended viewpoint is outside the cell. Scene safety remains a shared step. [OSHA, Machine Guarding](https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.212) · [OSHA, Control of Hazardous Energy](https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.147) · [American Red Cross, First Aid Steps](https://www.redcross.org/take-a-class/first-aid/performing-first-aid/first-aid-steps)
