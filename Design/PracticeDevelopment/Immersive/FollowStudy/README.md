# Switchback · Amara’s walk

**Desktop recording only.** Insert two cuts between [`cafe_pickup` and `cafe_arrival`](../ShowcaseLens/README.md) for Training 41. These full-frame Blender reimports show the camera composition at two instants. Unity playback and the final recording still need verification.

| 5.25–9.65 s · `cafe_aisle` | 9.65–14.10 s · `cafe_cross` |
| --- | --- |
| ![Blender reimport of Amara carrying a mug past the book club poster and a family](Blender-cafe_aisle.jpg) | ![Blender reimport of Amara walking past the response station toward the bakery](Blender-cafe_cross.jpg) |
| **8.467 s** · Hold the family to the left. The camera moves 1.381 m alongside the reading aisle as Amara approaches the turn. | **13.367 s** · Cut as Amara starts east. The camera backs toward the bakery by 1.437 m, keeping the cart behind her. |

## Edit

[Marks.csv](Marks.csv) uses the existing camera format. Count seconds from the start of the café visit. Use world XYZ metres, Y up, square pixels, 16:9 and a level horizon. Ease **both** the eye and sight point with `u²(3−2u)` where `u` is elapsed time divided by shot length. Aim from the new eye to the new sight point. Cut directly between setups. Moving between them would cross an untested strip of the floor. Leave the headset view alone.

| ID | Eye start → end | Sight point start → end | Vertical FOV |
| --- | --- | --- | --- |
| `cafe_aisle` | (−4.15, 1.51, −22.18) → (−2.77, 1.51, −22.24) | (−6.65, 1.08, −18.09) → (−5.48, 0.70, −19.30) | 54° |
| `cafe_cross` | (0.12, 1.45, −22.67) → (0.91, 1.45, −23.87) | (−3.51, 1.02, −19.22) → (−1.31, 0.76, −20.44) | 49° |

At 60 Hz use visit frames **315–578** and **579–845**, starting at frame zero. At 30 Hz cut on frames **158**, **290** and **423**. Keep 14.10 s for the existing arrival view. Avoid digital push-ins or lower-third graphics at the turn.

## What the checks cover

* [Camera clearance](Checks.csv) covers 122 camera poses, 1,098 support samples on the authored floor and 1,830 near-plane rays. The path boxes clear all static triangle boxes by at least 1.45 m. The largest near-plane sphere is 0.563 m at a 0.39 m clip. The nearest reserved lane centreline is 0.81 m from the camera.
* [Walking test](Walk.csv) adapts the actual `Errand.Advance` and `RoutineWalker.Walk` methods to a planar .NET transform at 24, 30, 60 and 120 Hz. The authored seed places Amara at the west counter and ultimately at (3, 0, −21). Time-based reference and stepped positions agree within 2 cm. All 24,912 rays to 12 points per pose cleared the static room, including allowance for toes and the cup on either side. The smallest edge inset was 3.92%. The centre sightline stays at least 0.81 m horizontally from the other reserved lanes and seats. These distances measure nominal routes, independent of when a person walks past.
* [Cast framing](Framing.csv) and [selected moments](People.csv) project Amara’s supplied body mesh at 60 Hz. Both endpoints are included, so the turn is tested from both sides. Her full body stayed in frame and all **533** rays toward the head joint reached her first. Her closest shoe came within **4.5% of the lower edge at 9.65 s**. Keep that cut clean. Bounds use a bottom-left origin.
* The cup centre was visible in 525 of 533 checks. Amara’s own pose covered its centre for eight samples as she turned away from pickup. At least one of five points on the cup was visible in every check. In the selected moments, `cup_ray` identifies the centre hit and `cup_clear` counts the visible points.

The Blender scene reuses the [showcase survey](../ShowcaseLens/README.md), Switchback FBX, serialized furniture, surface adjustments, service details, wayfinding and the supplied cast. It samples stride, foot and chest angles in a grounded pose. The arm grip, selected stationary guests, lighting and materials are approximations. It omits runtime animation blending, reactive walkers, guidance and UI. Check those layers, captions and the final crop in the desktop player. These are AI-assisted practice references. See the [source inventory](../Sources/README.md).

## Recheck locally

Use the [existing offline environment](../../../../scripts/Places/README.md) and project .NET tools described in [ShowcaseLens](../ShowcaseLens/README.md). Each command runs in a separate Python process.

```sh
tmp/places-py/bin/python -B scripts/FollowStudy/check.py
tmp/places-py/bin/python -B scripts/FollowStudy/frames.py --measure
tmp/places-py/bin/python -B scripts/FollowStudy/frames.py
```

The first two commands compare the CSVs. Add `--write` to those only after reviewing an intended change. To reproduce the stills, run `frames.py --render`, review the two PNGs in `tmp/follow-study/`, then run `frames.py --write`. The last check above validates the full-frame JPEG dimensions, origin tags and tonal range. No Unity project files are written.
