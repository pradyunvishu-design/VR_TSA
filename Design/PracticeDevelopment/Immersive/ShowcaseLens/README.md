# PULSE · Desktop showcase camera marks

[Camera coordinates](Marks.csv) · [Path and sightline checks](Checks.csv) · [Cast framing checks](People.csv) · [Rehearsal timing](../ShowcaseStudy/README.md)

**These ten images are offline Blender reimports.** Use them to frame a desktop recording. Unity playback, a headset view and the final 150-second edit still need separate verification. Keep these camera moves off the tracked view.

## Frame guide

| Start in the gallery | Approach Switchback |
| --- | --- |
| ![Blender lobby view with the planter, lettering and upper canopy](Blender-hub_approach.jpg) **hub_approach** · Hold the tree and PULSE plaque together in the wide view. | ![Blender side view of several gallery windows](Blender-hub_ring.jpg) **hub_ring** · Slide left of the trunk to expose the central entrances. |
| ![Blender view of the café entrance and a passing guest](Blender-hub_preview.jpg) **hub_preview** · Hold Module 01 long enough to read its location. The passing guest enters at lower left in a three-quarter crop. | ![Blender reimport of the café counter and window table](Blender-cafe_order.jpg) **cafe_order** · Establish the bar and the collection at the street window. The worker crosses behind the espresso machine. |
| ![Blender view of Amara at the reading room coffee ledge](Blender-cafe_pickup.jpg) **cafe_pickup** · Cut to the reading room before Amara lifts the cup. Leave room for her to turn into the aisle. | ![Blender view of Amara beside the occupied reading tables](Blender-cafe_arrival.jpg) **cafe_arrival** · From the bakery side, catch Amara reaching her mark with the reading tables, family and return route visible. |
| ![Blender view of Evelyn carrying a tray in Relay Hall](Blender-relay_lunch.jpg) **relay_lunch** · Keep Evelyn on the right of the frame and the lunch tables behind her. Move closer before assessment. | ![Blender view of Daniel moving a trolley through the loading lane](Blender-parcel_floor.jpg) **parcel_floor** · Follow the trolley across the loading stripe with both van bays readable. |
| ![Blender view of the tool bench and guarded workshop station](Blender-workshop_guard.jpg) **workshop_guard** · Keep the bench on the left and the lockout and guard on the right. | ![Blender view of the open trail, refuge and map](Blender-ridge_refuge.jpg) **ridge_refuge** · Hold the shelter entrance, passing walkers and east trail map in one open-air frame. |

## Use the marks

* Each `id` has keys 0 and 1. Set `eye_x/y/z` and `look_x/y/z` in **Unity world metres**, with Y up. Use the supplied vertical FOV in degrees at 16:9, a level horizon and a near clip at or below 0.39 m. The study used 0.08 m. At normalized shot time `t`, interpolate both points with `t*t*(3-2*t)`, then aim from eye toward look. Cut between IDs. Interpolating directly between different IDs can cross solid scenery.
* `scene` is the practice scenario ID, with −1 for the gallery. `seed` is the gallery cast seed or a direct rehearsal draw. Use Training 41 for Switchback, Assessment 655 for Relay and Assessment 180 for each montage location. The time fields in Checks are local study windows measured in seconds from the start of the visit. The recording director owns the final timing.
* In Switchback, Marcus reaches the east window around 1.33 s. Cut to Amara at about 2.1 s. She reaches **(−7.34, −16.17)** in XZ at 2.47 s and leaves at 3.57 s. A separate moving follow can cover roughly 5.25–14.1 s via **(−5, −16.17)** and **(−5, −21)**. Amara reaches **(3, −21)** around 16.43 s. Cut to the response view before care.
* In Relay, Evelyn collects at **(6.76, 6.89)** around 1.59 s, crosses at **(7.52, 0.72)** and reaches **(4.85, 0.70)** around 10.44 s. The wide view leaves space for that approach. Check the cut against actual readiness, attention and onset in the player. The montage frames show ordinary activity.

## Evidence and limits

The offline check sampled 61 poses per move. All 610 positions passed **5,490 floor tests**, 7,930 vertical clearance rays, 9,150 near-view rays and 3,682 subject rays. The nearest camera sample was about 1 m from a reserved lane, seat, errand or assigned mark, measured horizontally to its centre or path. The moves span 0.48–1.07 m at eye heights of 1.54–1.62 m. Sampled points of interest stay at least 7.7% inside the frame.

For a continuous clearance bound, the entire straight camera path fits in a box defined by its endpoints. Its smallest separation from the boxes enclosing the imported scene triangles was at least 0.964 m. The largest sphere needed to contain all four near corners at 0.39 m was 0.589 m. Moving actors and held items need a separate check.

[People.csv](People.csv) measures projected cast mesh extents at the illustrated instants. Coordinates run from 0 to 1 with origin at bottom left. All 19 selected head rays reached the intended person. The negative lower bound for the foreground visitor by Module 01 is intentional. The people are posed for scale from the [supplied cast](../Cast/README.md) and their actual assignments. Walking, reactions, gaze, clothing tints, carried items and seat contact are approximations. The frames include selected people. Runtime crowd timing, text overlays, live instruments, ROOK, interaction prompts and the progress and equipment interfaces are omitted.

The study combines [gallery geometry](../GalleryArt/README.md), [window layers](../WindowArt/README.md) at zero drift, booth housings, venue FBXs, measured scene furniture, [fixture adjustments](../FixtureFit/README.md) and [wayfinding](../Wayfinding/README.md). Original Unity primitives and TextMesh are reconstructed from surveyed positions. Cycles approximates the lighting and material response. These AI-assisted practice references have no independent competition approval. See the [source inventory](../Sources/README.md).

## Reproduce from the repository root

Use the [Places environment](../../../../scripts/Places/README.md) with the existing font cache, supplied actor exports and the local project .NET toolchain. The scripts use disposable Blender scenes in their own Python process. On Windows, use the environment’s Scripts directory and set `PULSE_UNITY_HOME` to the installed project version folder.

```sh
tmp/places-py/bin/python -B scripts/ShowcaseLens/scan.py
tmp/places-py/bin/python -B scripts/ShowcaseLens/people_check.py
tmp/places-py/bin/python -B scripts/ShowcaseLens/proof.py --check
```

After an intentional revision to [framing.py](../../../../scripts/ShowcaseLens/framing.py), use `scan.py --write` and `people_check.py --write` to refresh the three CSVs. Use `proof.py cafe_pickup` for a quick preview in `tmp/showcase-lens`. Use `proof.py --stills` to rebuild the ten 1152 × 648 reference JPEGs at 16 Cycles samples. Repeat the checks and inspect the images before integration.
