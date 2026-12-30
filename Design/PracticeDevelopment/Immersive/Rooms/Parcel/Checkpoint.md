# PULSE | Parcel Exchange

AI-assisted practice prototype at `52c766c`. Student and advisor review is pending under [EventReview](../../EventReview.md). The new model and scripts are practice work. This log records automated checks and offline image review.

## What changed

- From the green walkway, match the top paper slip to receiving pocket **01** or **02** on the near pallet. Use a click, E or either trigger within 2.1 m. The order varies with the visit seed. A mismatch slides back. Both filed headers stay visible. The slip numbers follow the morning dock plan. Parked vehicles and guarded equipment have no controls.
- The existing handcart carries a clipped manifest that swings at the lane edge and settles when the crew stops. The guarded east reader moves the west dock-plan pointer to the passing carton’s route. Bridge and cart sounds follow observed movement. Idle seated clerks glance at the three existing schedules.
- At onset both pocket triggers shut off immediately. A moving slip or pointer settles silently. The room owns the latch sound, dropped parcels, crew reactions, covered injury, sight and timing gates, scene safety and care. Sorting has no effect on patient choice, assessment or score. The optional layer adds two trigger surfaces and zero solid colliders.

## Integration

Take the following paths from the isolated Parcel checkout, preserving all metadata. All paths are relative to the repository root.

- `New Unity Project/Assets/Practice/Scenarios/Parcel.meta` and `New Unity Project/Assets/Practice/Scenarios/Parcel/` including `PracticeRoom.Parcel.cs`, `ParcelActivity.cs`, `Resources/ParcelDispatch/RiversideFile.fbx` and child metas.
- `scripts/RoomCheck/Parcel/` contains authoring and test sources. This checkpoint and its previews are in `Design/PracticeDevelopment/Immersive/Rooms/Parcel/`.

The ID 2 hook mounts at runtime in `Road_Hemorrhaging`. The six meshes use 1,516 triangles, the existing Parcel Exchange material and its print atlas. The importer settings and survey frame match the room FBX. The layer depends on the existing pallet, transfer names and handcart hierarchy. A missing venue skips the activity. A missing folio suppresses its input surfaces.

## Offline evidence

The CPU previews use reimported FBXs, authored poses and simplified cart proxies. The checker caught overlapping lower seams on the pockets. Recessing the folded returns removed the visible artifacts. The four views below show the revised mesh. [Walkway](ParcelExchange-Walkway.png) · [Both slips filed](ParcelExchange-Filed.png) · [Trolley](ParcelExchange-Trolley.png) · [Dock plan](ParcelExchange-DockPlan.png)

Run from the isolated checkout. The last command uses the supplied read-only Blender Python environment. Add `--preview` to write proof images under `tmp/places-out`. The authoring source `rack.py` defaults to scratch output. Its `--install` option regenerates the owned model.

```sh
python3 -B scripts/RoomCheck/Parcel/check.py
python3 -B scripts/PracticeQA/compile.py mac mac-new win quest
python3 -B scripts/PracticeQA/check_scenes.py
TMPDIR="$PWD/tmp" python3 -B scripts/PracticeQA/test_scenes.py
python3 -B scripts/PracticeQA/logic_tests.py
tmp/places-py/bin/python -B scripts/RoomCheck/Parcel/geometry_check.py
```

- **Interaction** — 1,646 checks passed. The real layer, room hook, ScenarioProp, PracticePlayer and VRInteractionManager ran with simulated scene objects, inputs and ray hits. The 96 runs cover both modes, four input paths and 15/72/120 Hz. Twelve interruption cases, dual selection, reach, pause, loading, results, missing art, absent cast and three 100-second transfer runs passed.
- **Geometry** — 72 sampled sightlines reached pocket faces. The closest sampled rack vertex was 3.76 m in plan from a patient mark. All eight marks, 708 route probes, three seats and 1,690 conveyor probes passed. The clip cleared the grip, deck and load in 51 combinations of cart height and pitch.
- **Project** — All four runtime compiler targets passed using Unity 6000.5.10f1 references. The serialized checks found seven enabled scenes and 433 unique GUIDs, with 14 tools and 27 target groups in Road. Eight scene tests and 414,440 shared rules assertions passed.

## Student Foley brief

Register these IDs on the shared `PracticeRoom.LocalCue` path. Record short original mono sounds with safe tabletop props. Keep them quiet and local. Stop dispatch tails at the shared latch cue. No emergency music. The layer emits events only. Audio files, registration, captions and mixing remain with the main team.

| Cue | Requested file | Physical trigger and recording |
| --- | --- | --- |
| `parcel.paper_lift` | `parcel_paper_lift.wav` | Top slip starts moving. Brush a single card across another sheet. |
| `parcel.paper_seat` | `parcel_paper_seat.wav` | Card settles into either sleeve. Soft cloth tuck with one paper tap. |
| `parcel.casters` | `parcel_casters.wav` | Trolley crosses the east edge of the walkway. Roll a small wheel over a narrow taped join. |
| `parcel.reader` | `parcel_reader.wav` | Carton centre passes the enclosed east reader. A muted mechanical tick behind glass. |
| `parcel.bridge` | `parcel_bridge.wav` | Box crosses the overhead support at x = 3.11. Light cardboard roll over two dowels. |

## Later Unity and device checks

World positions are in metres. Capture an unobstructed frame at each eye and aim point, then test at the player’s actual height.

| View | Eye → aim | Check |
| --- | --- | --- |
| Arrival | (4.90, 1.685, −23.95) → (0, 1.95, −8.64) | Enclosed roof, green lane and moving bridge |
| Sorting | (1.28, 1.66, −19.46) → (0.03, 0.93, −18.50) | Try a mismatch, pause mid-slide, resume and file both slips |
| Schedule | (−7.14, 1.63, −17.67) → (−9.79, 2.405, −16.74) | Record the pointer over several reader passes |
| Crossing | (0.173, 1.655, −4.834) → (0, 1.1, 4.6) | Both receiving vans, manifest through a turn, latch and crew stop |
| South approach | (1.53, 1.65, −19.12) → (−2.95, 1.05, −18) | Reach the south kit and return to the sampled person |

In guided mode check the visibility gate, ROOK and the covered arm from the active mark plus (0, 1.60, −1.35), looking at the mark plus (0, 1.12, 0). Repeat in Certification, skip sorting, deny the mic, use the supported fallback, check scene safety independently, perform a treatment and return to the hub. Repeat with each tracked hand, a muted run, an interruption mid-sort and a second visit in the other area. Verify real ray occlusion, hand comfort, the two cart approaches, stereo readability, sound priority and Quest frame time. Unity import, gameplay, live audio and hardware remain unverified.

## Sources

The project profile in Atlas Brain (`projects/VR-TSA - ce8835.md`) and `Agent Context.md` provided checkout context. The original rack, pointer and docket use the project's [venue artwork and font provenance](../../Places/ArtSources.md), `scripts/Places/parcel.py`, `parcel_print.py` and the shared exporter. Separation of the pedestrian activity from vehicle lanes follows [HSE workplace transport guidance](https://www.hse.gov.uk/workplacetransport/separating.htm). Keeping scene safety and aid independent of dispatch follows the [American Red Cross external bleeding guidance](https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external). The ray behavior follows the project's two input paths and [Unity trigger query semantics](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QueryTriggerInteraction.html).
