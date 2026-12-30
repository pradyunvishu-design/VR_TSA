# PULSE · First Aid in VR — Switchback Coffee

AI-assisted practice prototype, isolated base `52c766c`. Student and advisor review is pending under [EventReview](../../EventReview.md). This log records development evidence only.

## Changes and integration

- Copy `New Unity Project/Assets/Practice/Scenarios/Cafe.meta` and the adjacent `Cafe/` tree together. Keep `scripts/RoomCheck/Cafe/` and `Design/PracticeDevelopment/Immersive/Rooms/Cafe/` with this change. [SceneActivity](../../SceneActivity.md) defines the hook. `PracticeRoom.Cafe.cs` installs one `CafeActivity` in the existing scene. `CafeServiceArt.cs` fits `Resources/SwitchbackService.fbx` to the installed venue survey. Missing finishes or an invalid survey skip the enhancement.
- The barista acknowledges the customer on the main approach when present. An outward pass starts the first extraction. A guest near the bakery takes a sip. The two actual mug pickups uncover rings, including visits redirected to the reading-room ledge. Broken pastry on paper, crumbs, a pencil and reading list, folded glasses and a teaspoon sit beside the existing table settings.
- At **ORDER HERE**, select the ochre cup key with click, E or either controller trigger within 1.65 m. The key depresses 6 mm. Ticket 47 feeds in two advances. Select the paper to tear it off and lay it on the stone. The printed order enables a second shot on a subsequent available pass. The ticket is fictional and can be skipped. Service yields to the incident immediately, including during a pour. Paper already in motion settles with both triggers off.
- The routine already drops both mugs. Only after the active mug reaches the floor does coffee scatter and spread over 0.83 s. Nearby idle witnesses may glance down at staggered times. The shared cast supplies the patient's change. Both modes see the same environmental detail. The layer makes no ingredient claim or assessment decision. ROOK, equipment, patient contacts, routes, timing and results stay with the shared systems.

## Offline checkpoint

Run at checkout root. For the last command, `PLACES_PY` denotes the existing read-only Places interpreter with bpy 5.3.1, NumPy, SciPy, Pillow and Embreex.

```sh
python3 -B scripts/RoomCheck/Cafe/check.py
python3 -B scripts/PracticeQA/compile.py mac mac-new win quest
python3 -B scripts/PracticeQA/logic_tests.py
python3 -B scripts/PracticeQA/check_scenes.py
"$PLACES_PY" -B scripts/RoomCheck/Cafe/check_art.py --preview
```

| Check | Evidence |
| --- | --- |
| Input and timing | 9,794 assertions passed. 64 deterministic draws × 2 modes × 15, 72 and 120 fps produced 384 runs, covering all seven adult leads, eight marks and six route assignments. Includes overreach, simultaneous selection, pause/loading, interruption, skipped order, results and missing assets. The harness compiles production layer and prop code plus the desktop and XR prop branches with simulated hits, transforms, actors and pickup flags. |
| Integration | Roslyn passed all four runtime targets with Unity 6000.5.10f1 references. Shared rules passed 414,440 assertions. Seven serialized scenes and 433 distinct asset GUIDs passed, including three café patients, ten tools and 27 target groups. |
| Geometry | Reimported both FBXs in background bpy. 11 new mesh batches, 4,153 source triangles, two reused meshes for the second cup surface and ring, one shared material, two trigger colliders. 48 geometric sightlines to key and ticket, paper landing and ledge clearances passed. Shared sampling passed 787 route probes, eight marks, four seats and 135 pram probes. |
| Refinement | Checked the two groups against the grate and nozzle positions. Added the player-ordered second shot because the initial pour can finish before a player walks from the bakery. Simplified crumbs, foam and drops, reducing 5,295 triangles to 4,153. Switched the seed sample to deterministic scattered draws after consecutive seeds missed cast coverage. |

The preview command writes **offline** Ticket, Shot, Window and Spill views under `tmp/cafe/`. These are inspected, staged FBX renders. They omit the live cast, carry props, controls and audio. Rebuild the prop asset only when editing the art with `"$PLACES_PY" -B scripts/RoomCheck/Cafe/author.py --export`. Preserve its adjacent meta.

## Student Foley brief

The layer emits these IDs via `PracticeRoom.LocalCue`. The shared mixer still needs recordings, mapping, spatial levels and caption checks. Record original, short mono sounds. Keep the shared cup impact and patient sounds distinct. Silence music during emergencies.

| Requested filename / cue ID without extension | Source and timing |
| --- | --- |
| `cafe_ticket_press.wav` | Reader key, one dry click then two paper roller strokes at +0.12 and +0.42 s. |
| `cafe_ticket_tear.wav` | Printer slot, perforation rip and light paper flick on the second selection. |
| `cafe_espresso_pull.wav` | Active group head, pump engage and thin pour up to 3.7 s. Stop the tail at onset. |
| `cafe_cup_lift.wav` | Once per collected mug at its starting point, quiet ceramic lift. |
| `cafe_coffee_splash.wav` | Actual landing point, liquid patter only after floor contact. |

## Later Unity capture and device checks

World metres, eye → target. Capture each in the existing enclosed café.

| View | Eye → target and moment |
| --- | --- |
| Arrival | (4.90, 1.64, −23.95) → (6.67, 1.40, −22.62), bakery guest lifting the mug. |
| Till | (−7.651, 1.603, 4.679) → (−7.525, 1.247, 5.252), before use, +0.30 s, +0.70 s and after tear. |
| Staff | (−5.923, 1.637, 6.595) → (−6.245, 1.418, 5.838), inspect extraction during each pass with an Editor inspection camera. Check hand clearance during motion from (−4.2, 1.65, 3.6) toward the staff lane. |
| Pickups | (−3.52, 1.53, 4.02) → (−4.12, 1.22, 5.10), (7.33, 1.36, 3.92) → (7.58, 0.77, 4.48) and (−6.78, 1.46, −15.54) → (−7.80, 0.95, −16.21), just before and after lift on applicable visits. |
| Change | Relative to actual care mark M, M + (0.3, 1.56, −2.1) → M + (0.18, 0.86, 0.10). Compare pre-onset, mug contact, +0.83 and +2.1 s. Check splash depth, gaze and clinical silhouette. |

Unity import, live inputs, Foley playback, physical reach and device frame time remain open. Run two visits across guided and Certification with microphone denied. Try desktop click/E, both OpenXR hands, a pause during printing, an interruption during extraction and a visit ignoring the counter. Verify ROOK visibility, uninterrupted assessment and treatment, both equipment approaches, return to hub and clean replay. Check stereo depth and frame budget on Quest.

## Sources

- Authored original small props with the project's `scripts/Places/geometry.py` and `export.py`. Reused the Switchback mark, finish and original venue measurements from `switchback.py` and `switchback_print.py`. See [venue provenance](../../Places/ArtSources.md). The existing mug is Kenney Food Kit 2.0, CC0, per `Assets/Practice/Art/Interiors/Food/License.txt`.
- Unity Technologies, [Transform.SetParent](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Transform.SetParent.html) and [QueryTriggerInteraction.Collide](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QueryTriggerInteraction.Collide.html). Preserve imported world poses at the pivots and use the existing trigger-aware input rays.
- American Red Cross, [Allergic Reaction and Anaphylaxis](https://www.redcross.org/take-a-class/resources/learn-first-aid/allergic-reaction-anaphylaxis). Multiple possible triggers informed the choice to keep the food evidence neutral.
