# PULSE · Relay Hall | Obstructed Airways

Practice prototype on isolated base `52c766c`. Codex-assisted implementation, modelling and offline checks. Student and advisor review follows [EventReview](../../EventReview.md).

## Handoff

Bring across `New Unity Project/Assets/Practice/Scenarios/Dining.meta`, its sibling `Dining/` tree, `scripts/RoomCheck/Dining/` and this folder. The scene hook is `PracticeRoom.Dining.cs`. In Play Mode look under **Scenario systems / Obstructed Airways → DiningActivity | local activity**. The layer uses the existing Relay Hall finish and the original scene, cast, clock, train and pickup routine.

- Floor inlays follow both menu approaches and the Garden Grill line. Existing slots 3, 4 and 10 turn their attention to orders on arrival. Slots 6 and 11 carry lunch. The family pair check on one another and the pram, a seated guest reacts to the train, and the waiting diner looks toward the clock or reaches toward lunch. The shared roster supplies all 17 people when fully loaded.
- Before onset, use click, E or either controller trigger within 1.65 m. Pick up the front roll at Hot Plates or Garden Grill to put it on a tray. The second roll slides forward. Return the loose tray on the west shelf to the six-tray stack. Each station accepts one use per visit. The optional controls close at onset. A transfer in progress settles quietly.
- Both adults collect a sandwich and clementine. Each real pickup releases the next order at its assigned shelf, including the family counter. The clinical tray hitting the floor releases its fruit over the rim. The shared system supplies the throat gesture, breathing, loss of speech, assessment and recovery. Local activity adds no patient speech, answers, performance cues, music or care prerequisites.

## Inspection and fixes

The tall return boundary could intercept a ray aimed at a tray in the middle of the shelf. The grip now projects over its front edge. The shared plate has a recessed bed. A folded sleeve supports the sandwich and the fruit rests beside it. Witness meals continue following their trays after the fruit stops rolling.

These are offline FBX views with example food placement. They omit live characters, shared overlays, some serialized props and Unity lighting. The meal close-up includes the existing OBJ plate and sandwich.

| North lanes | Garden Grill |
| --- | --- |
| [![North lanes](Queue.jpg)](Queue.jpg) | [![Garden Grill](Grill.jpg)](Grill.jpg) |
| **West return** | **Meal at tray impact** |
| [![West return](Return.jpg)](Return.jpg) | [![Meal at tray impact](Meal.jpg)](Meal.jpg) |

## Reproduce offline

Run from the Dining checkout. The geometry check uses the shared Places Python environment read-only.

```sh
places_python=tmp/places-py/bin/python
python3 -B scripts/RoomCheck/Dining/check.py
"$places_python" -B scripts/RoomCheck/Dining/check_art.py --preview
python3 -B scripts/PracticeQA/compile.py mac mac-new win quest
python3 -B scripts/PracticeQA/check_scenes.py
python3 -B scripts/PracticeQA/test_scenes.py
python3 -B scripts/PracticeQA/logic_tests.py
```

| Check | Observed offline |
| --- | --- |
| Dining harness | 192 simulated visits across 64 seeds, all eight discovery marks, both modes and 15/72/90 Hz. Real layer, prop and selection branches with injected hits and stand-ins for native objects. Checked reach, repeat selection, pickup, stack clearance, missing rigs/art, family and train attention, pause, loading, impact and results. |
| Blender reimport and ray probes | Nine groups, 3,848 source triangles, one existing finish. At full population, 22 added mesh instances and 10,682 triangles before culling. Three trigger boxes. 36 nominal hand/eye rays, 691 route samples, eight marks, four seats and 135 pram probes passed. The route probe includes all three possible standby orders. |
| Project | All four Unity 6000.5.10f1 runtime symbol sets compiled. Seven serialized scenes, 434 GUIDs, eight scene tests and 414,440 shared logic assertions passed. Dining retained three patient records, twelve tools, 27 target groups and the hub portal. |

`service_art.py` builds a scratch FBX by default. Only `--install` writes the Dining model. `check_art.py --preview` writes the offline views under `tmp/dining/`. The ray probes use imported model triangles and sampled origins. Unity input, collision queries, final importer orientation, grip alignment, sound playback and Quest frame time require live checks.

## Student Foley brief

Record short original mono takes, with permission, on a quiet surface. The shared mixer needs to register these exact `LocalCue` IDs. This checkout has the event and emitters only. Keep the shared chair scrape at onset distinct from the lighter rim impact. No voice, music, alarm or success chime.

| Event | Proposed filename | Physical trigger |
| --- | --- | --- |
| `dining.paper` | `relay-roll-paper.wav` | Wax-paper rustle as a roll lifts |
| `dining.plate` | `relay-roll-settle.wav` | Soft wrapped roll landing on the tray liner |
| `dining.slide` | `relay-tray-slide.wav` | Short enamel scrape at the west shelf |
| `dining.stack` | `relay-tray-stack.wav` | Hollow nested tray contact |
| `dining.lift` | `relay-lunch-lift.wav` | A diner lifts their plate at the actual service point |
| `dining.rim` | `relay-rim-tile.wav` | Light rim clack at the fallen tray, followed by a muted fruit tap |

## Later Unity and device checks

1. In `Dining_ObstructedAirways`, capture the north lanes from `(0.03,1.67,1.16)` toward `(0,1.15,6.61)`. Check both walkers, the menu fronts and the open approach. From `(1.05,1.60,-14.72)` toward `(4.1,1.15,-16.75)`, capture lunch and the moving train through the glazing. Check the clock from `(3.07,1.71,-5.53)` toward `(3.80,3.22,-2.23)`.
2. Capture the Garden Grill from `(-5.62,1.59,-23.91)` toward `(-6,1.14,-24.68)`, Hot Plates from `(-6.57,1.62,6.52)` toward `(-6.23,1.28,7.48)`, and the return from `(-7.69,1.51,-6.16)` toward `(-8.78,1.09,-6.52)`. Show the selected ScenarioProp in Inspector. Test just inside and outside 1.65 m, both triggers, E and click, a held tool, double selections and a mid-transfer pause.
3. Run guided and Certification visits with microphone permission denied. Check each point of service, a second visit with fresh trays, and a skipped food interaction. For the south mark at `(3,0,-21)`, capture from `(3,1.52,-22.9)` toward `(3,1.08,-21)` before distress and at tray impact. Verify silent severe obstruction, unobstructed treatment from the side and behind, guided help, unassisted assessment, recovery, results and return to the hub. Check on-device timing and spatial sound separately.

## Sources

- Local design and ownership follow [SceneActivity](../../SceneActivity.md), [venue credits](../../Places/ArtSources.md), `scripts/Places/relay.py`, `relay_print.py`, `ScenarioRoutine`, `VenueSeats`, `VenueMotion` and `SeatedVisitor`. The layer uses original generated geometry and the existing Relay atlas. The practice plate and sandwich come from Kenney Food Kit 2.0 under CC0, recorded in `Assets/Practice/Art/Interiors/Food/License.txt`.
- Severe obstruction can prevent speech and effective coughing. The physical change is environmental evidence while the clinical presentation stays with the cast. [American Red Cross, Adult & Child Choking](https://www.redcross.org/take-a-class/resources/learn-first-aid/adult-child-choking)
- Shared rays include triggers. Moving food and local groups retain separate pivots and reuse a single material. [Unity, QueryTriggerInteraction.Collide](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QueryTriggerInteraction.Collide.html) · [Unity, combining meshes](https://docs.unity3d.com/6000.0/Documentation/Manual/combining-meshes.html)
