# Personal gear for the practice build

## Visual check

These are Blender Cycles renders of reimported project FBXs. The tab views pose the real responder glove offline. They do not show Unity, a headset capture or a scored interaction.

| Closed on a standing adult | Open with the existing trainer | Fit over work clothes |
| --- | --- | --- |
| ![Plain zipped waist pouch on Amara](Shut-Amara-Everyday.jpg) | ![Same pouch opened with trainer in the cradle](Open-Amara-Everyday.jpg) | ![Sofia wearing the work vest with the test trainer](Open-Sofia-Work.jpg) |

| Left pinch | Right pinch |
| --- | --- |
| ![Woven zipper edge between the left thumb and index finger](PinchLeft-Amara-Everyday.jpg) | ![Woven zipper edge between the right thumb and index finger](PinchRight-Amara-Everyday.jpg) |

| Left wrist | Right wrist |
| --- | --- |
| ![Neutral glove with a blank wrist lens](GloveLeft.jpg) | ![Pointing glove with button on the opposite side](GloveRight.jpg) |

## Encounter integration

The components in `First180.Practice` create visual children only. They do not read input, decide who carries a device, score an action, add colliders, move controllers or supply interface content. Both classes have `ValidatePack(out string problem)`. Keep existing fallback interactions accessible if a mount returns null or `Valid` is false.

**Waist pouch**

- Call `PersonalPouch.Mount(actor)` once after the actor, wardrobe, seating and standing pose are established. The fitted band and opaque 196 × 78 mm pouch follow Hips. The offset is toward Thigh_L and away from the Thigh_R target. Children, teenagers and seated actors are skipped. Remount if replacing the wardrobe or changing standing status.
- Fit a patient and a few ordinary standing witnesses as appropriate. A closed pouch has no medical mark. Skip secondary injury actors using the waist-crossing BystanderHandCheck clip. The source hand path can intersect a worn bag. Other emergency patients and seated roles have no tested fitting.
- The owner can seat **one existing** prepared trainer under `DeviceSocket` at local zero, identity rotation and unit scale. The guard points toward local pouch +X. `tool.Art.SetHeld(true)` centers the existing art around its grip even while the tool is stowed. Restore this visual pose when returning it after a tray-style release. Unparent the real tool before removing its carrier. No trainer geometry is part of the pouch FBX.
- `SetOpen(0)` closes the zipper. During drag, project movement onto the world segment `ZipStart.position` to `ZipEnd.position` and multiply the clamped fraction by `PersonalPouch.ZipFraction` (0.57). The pull travels 131 mm toward local −X. `ZipGrip` moves with the pull. Release the tab before easing to `SetOpen(1)`, which folds the front down 74°. Reverse to shut.
- Suggested reach tolerance is 30–45 mm around the pull with either hand. Offer a simple reachable alternative to a precise pinch or drag. The tab is a visual cue. Do not require submillimetre finger alignment. Local −Z points away from the wearer. A straight outward path from the fully open cradle clears the capped trainer. The owner controls tool access, visibility and pickup.

**Wrist housing**

- Call `WristUnit.Mount(hand, left)` with the same side used for `ResponderHand.Mount`. The unit follows the moving glove frame. The shell and physical key are mirrored. `Screen` and `Control` remain right-handed.
- The centered `Screen` safe rectangle is `WristUnit.ScreenSize` (0.042 × 0.026 m). Use local XY, +Y toward the fingers and −Z outward for a world-space Canvas. The empty attachment plane is 0.41 mm above the lens. Fit any later content to that rectangle and provide a readable larger alternative.
- `Control` marks the center of the physical key. `SetControl(0…1)` animates 1.42 mm of button travel. A larger activation area or equivalent controller input can use the same anchor without modifying the glove.

## Offline verification

Both body detail meshes, visible wardrobe layers, the selected belt, four panel positions and the actual capped trainer were checked together against the current adult cast. The tests sampled rest, a stride pose and each integer frame of the Neutral driver. Everyday and café outfits also ran each frame of the five Café clips. The apron tests are a wardrobe stress check. They do not assign treatment to a worker.

| Outfit | Poses across seven adults | Nearest live thigh target | Nearest fallback marker |
| --- | ---: | ---: | ---: |
| Everyday | 3,241 | 218.1 mm | 140.3 mm |
| Café | 3,241 | 253.6 mm | 171.9 mm |
| Work | 798 | 249.2 mm | 175.6 mm |
| Cold | 798 | 259.0 mm | 185.0 mm |

Across 8,078 poses the tested panels and trainer cleared the visible cast surfaces. The waist band cleared arms and hands. The soft band intentionally tucks into the torso clothes near sleeves and the apron towel. Its garment contacts and the two rear mounting loops are outside the hard-panel clearance test. Distances are from target centers to the tested shell, pull and device. A separate out-of-role probe revealed the BystanderHandCheck restriction above.

- The trainer remained clear at 101 opening fractions and 150 one-millimetre withdrawal steps. The closed shell blocked 4,096 sampled interior rays.
- Both glove pinches cleared the case and zipper at three rotations and nine travel positions. The two nearest sampled finger vertices were approximately 0.42 mm from the woven tab. These are geometric examples. Actual hand reach and player comfort still require playtesting.
- Each wrist cleared the 11 glove shape endpoints and ten seated tools at both button travel limits. The wrist uses two meshes with 6,064 triangles. Only one fitted belt renders, bringing a worn pouch to four meshes and 11,656–12,040 triangles. Both use the shared FieldKit material.
- The runtime scripts compiled offline against the installed Unity assemblies with Mac, Windows, Quest and Editor symbols. Unity import, live clip blending, procedural activities, tracked hardware and near-plane occlusion remain untested. Capture the Unity Game and Hierarchy views with Hips → Personal zip pouch expanded at closed and open positions. Capture the wrist with Hand frame → Field wrist unit and its Display plane selected.

## Rebuild and check

Run from the repository root in a Python environment with bpy, NumPy, SciPy and Pillow. The asset generator reads the existing CastPipeline, InstrumentArt and FieldCareArt sources. It preserves existing metadata. The longer character checks store diagnostics under ignored `tmp/personal-kit`.

```sh
python3 -B scripts/PersonalKit/build_kit.py
python3 -B scripts/PersonalKit/check_kit.py
python3 -B scripts/PersonalKit/cast_check.py --samples 0
python3 -B scripts/PersonalKit/cast_check.py --samples 5 --extra-clips --output out-of-role.json
python3 -B scripts/PersonalKit/render_kit.py --full Shut-Amara-Everyday Open-Amara-Everyday Open-Sofia-Work PinchLeft-Amara-Everyday PinchRight-Amara-Everyday GloveLeft GloveRight
```

## Source and use

OpenAI Codex authored the original procedural accessory geometry, mounting code and review renders for this AI-assisted practice project. It reused the project's own field swatches and shader. PULSE cast models derived from the supplied Resting Cast, wardrobe layers, clip drivers, responder hands and FieldKit trainer appear in fit checks and previews. No purchased model, external texture, downloaded design, brand, new screen content or new medical label was introduced. The trainer's existing label is visible only in the open views. Retain the source records and permissions for those earlier project materials. These practice assets have no competition clearance.
