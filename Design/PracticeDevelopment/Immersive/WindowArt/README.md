# PULSE gallery windows

30 December 2026 UTC · AI-assisted practice build

The five windows show ordinary moments before an incident. These are game textures rendered in Blender from local project models. Unity Editor screenshots and headset checks are still pending. Keep this work separate from any submission requiring student-only authorship.

## Five views into the venues

The cameras below exist only in the offline renderer. Positions and targets use the Unity rooms’ world coordinates in metres. The vertical angles describe the final composition after cropping.

| ID and material | Activity | Camera → target | Vertical view | Measured near / far | Near layer behind glass |
| --- | --- | --- | ---: | ---: | ---: |
| 0 · Switchback | Two readers talk over coffee while a customer orders. Four people. | (−1.046, 1.755, −2.215) → (−3.263, 1.393, 5.56) | 37.5° | 4.994 / 11.332 m | 18.949 mm |
| 1 · RelayHall | A customer crosses the aisle between the two kitchens. Seven people. | (0.874, 1.733, −3.343) → (0.12, 1.971, 7.8) | 49.7° | 7.247 / 10.792 m | 28.875 mm |
| 2 · ParcelExchange | A worker carries a carton along the marked path at Riverside. Four people. | (3.956, 1.521, −4.279) → (−2.925, 1.966, 4.693) | 41.4° | 5.058 / 12.854 m | 16.920 mm |
| 3 · Fabrication | Two workers confer at the fitting bench opposite the locked drill. Four people. | (0.587, 1.693, −3.043) → (−0.156, 1.812, 5.416) | 44.6° | 8.167 / 11.721 m | 29.961 mm |
| 4 · NorthRidge | Maya waves to two walkers approaching the warming hut. Three people. | (−2.18, 1.454, −2.87) → (−3.766, 2.036, 2.215) | 70.7° | 3.386 / 4.799 m | 30.334 mm |

[Shot layouts](../../../../scripts/WindowArt/frames.py) record the lights, placement, poses, mesh groups and anchors. The café pendants hang 191 mm lower in the render to keep the subtitle clear. The project models stay untouched. Selected details include extra cups and a plant reused from the café, fitted grips on the carton, seating aligned to the supplied cast, and a folded trail map.

## Inspect the five panes

These are the still views reconstructed by the offline shader check from the actual room and foreground textures. Rendering uses the center eye with reduced motion. Run `scripts/WindowArt/check.py --proof` after rebuilding the Blender references to reproduce these PNGs.

![Coffee counter at Switchback](Previews/Switchback.png)

![Two kitchen queues at Relay Hall](Previews/RelayHall.png)

![Riverside parcel dispatch](Previews/ParcelExchange.png)

![Guarded workshop](Previews/Fabrication.png)

![Shelter on the outdoor trail](Previews/NorthRidge.png)

## Using the materials

TrainingHub's Lobby Connections binds the five pairs after the original lobby finishes loading. Its **Use Scene Photos** checkbox previews the older single-layer photographs, including any new captures from the Editor menu. The original photo assets and the serialized lobby remain intact. An unsupported material falls back to its photograph, then to the original exhibit symbol. Switching to reduced motion holds each view still. No additional selection target or collider covers the existing door.

[WindowViews](../../../../New%20Unity%20Project/Assets/Practice/Scripts/WindowArt/WindowViews.cs) lives in `First180.Practice`.

- Assign `WindowViews.Load(sceneId)` to the existing pane’s `sharedMaterial`. A missing or unsupported view returns null so the caller can keep its original fallback. Retain the 2.12 × 1.06 m quad at local (0, 3.55, −0.268), facing −Z.
- Call `WindowViews.SetReducedMotion(windowRenderer, reduced)` on bind and when the preference changes. This uses the renderer’s property block. Other windows and shared materials remain unchanged. Both settings use the same full composition at rest.
- Call `WindowViews.ValidatePack(out string problem)` to check the five imported materials, shader, texture references, UV wrapping, mipmaps, dimensions and depth settings. Shader support is checked when a graphics device exists.

For each view, Cycles renders the room behind the foreground and the foreground with transparency. Hiding the other group only from camera rays preserves contact shadows and reflected light. The foreground’s distance relative to the rear anchor is preserved as the scene is compressed to 43 mm behind the pane. A smooth blend keeps the room floor attached to the nearest feet and furniture.

[The window shader](../../../../New%20Unity%20Project/Assets/Practice/Resources/WindowArt/VenueWindow.shader) uses a single opaque pass with two texture samples. Eye position controls a bounded shift with a 1.45 m minimum denominator. The central 92% of each image leaves margin for side views. No timers, scene cameras, audio, animation updates, extra triggers or new geometry are required.

## Rebuild and checks

Use Python 3.13 with Blender `bpy` 5.3.1, Pillow, NumPy, SciPy and PyYAML from the repository root. For a re-render, restore the original verified `tmp/places-out/font/barlowcondensed-BarlowCondensed-SemiBold.ttf` used by the [venue print sheets](../../../../scripts/Places/printwork.py). The window tools read local files only. A checkout with the finished textures can run `check.py` without Blender, reference frames or fonts.

```sh
python -B scripts/WindowArt/check.py
python -B scripts/WindowArt/render.py Switchback --preview --width 768 --samples 12
python -B scripts/WindowArt/render.py
python -B scripts/WindowArt/install.py
python -B scripts/WindowArt/check.py --proof
```

The preview command creates a separate file. Full rendering writes the five 1024 × 512 reference frames, room and detail layers, and depth measurements to ignored `tmp/places-windows`. The installer validates the complete group before writing under `Resources/WindowArt` and preserves GUIDs. Reinstalling the finished files reproduced the same package hashes.

| Offline check | Result |
| --- | --- |
| Serialized scene survey, layer imports and links | 19 unique Unity GUIDs. Five materials and ten textures. |
| Both eyes at 74 mm separation across the gallery, five eye heights, side angles and positions through the pane | 279,180 finite samples across five panes. Minimum horizontal and vertical source margins 26.47 and 14.34 px. Maximum eye-to-eye difference 1.059 source texels. |
| Still, left and right compositions | All five disabled views exactly matched the centered view in the CPU simulation. Review files go to `tmp/places-windows/Checks`. |
| Recombined source layers against full Cycles renders, project Gamma color space | Mean absolute error 0.063–0.312 per 255 channel levels. Largest 99th percentile error 6 levels. |
| Standalone shader and managed code compilation | 24 shader stage checks using the project’s [offline checker](../../../../scripts/PracticeQA/check_hlsl.py). C# compiled against the installed Unity CoreModule and .NET Standard 2.1 references with warnings treated as errors. |
| Optional `python -B scripts/WindowArt/check_compression.py` with the [verified, test-only codecs](../Places/RenderBudget.md) | Ten BC7 / ASTC 4×4 comparisons. Largest RMS error 1.147 levels, 99.9th percentile 10, and 99th percentile along partial-alpha edges 16. |

The ten source PNGs total 4.25 MiB. Estimated GPU storage including mipmaps is 6.67 MiB at 8 bits per pixel on BC7 or ASTC 4×4 and up to 26.67 MiB for RGBA32. These estimates exclude driver overhead. The offline codec tests cover the top mip and approximate transparent-edge color dilation. Unity import, real display filtering, physical comfort and frame timing require on-device checks.

## Unity documentation checkpoint

1. Open `TrainingHub` in Play mode. Expand `FIRST180_Lobby → PULSE - TRAINING LOBBY → 03 - Scenario Exhibitions`. Choose a numbered exhibit’s location window. Capture the Hierarchy and Inspector with the material, its two textures and the renderer visible. This documents the active binding.
2. Capture each pane in Game view from the walk-up path and at a side angle. Toggle reduced motion and compare nearby furniture, shoes, lettering and borders. Check both headset eyes and the Frame Debugger where available.
3. Enter each portal and return to the hub. Confirm the matching room, intact entrance selection, unchanged walking paths and the absence of diagnosis clues in the window images. Save actual Play mode captures separately.

## Asset record

- [Venue sources and lettering](../Places/ArtSources.md) cover the five local FBXs, surface data, wayfinding and illustration. Routine station signs reuse Jeremy Tribby’s Barlow Condensed SemiBold under SIL OFL 1.1. The venue sheets also contain Fraunces and DM Sans. The font files stay outside the build.
- [Resting Cast 12, revision 2](../Cast/README.md) and [wardrobe](../Cast/Wardrobe.md) supply the people and clothing. The supplied record credits MakeHuman Community, Data Collection AB, Joel Palmius and Jonas Hauquier for MPFB2 and system assets identified as CC0. Ten characters appear in 22 placements. Poses and wrist fitting apply only during rendering.
- [Kenney Food Kit](https://kenney.nl/assets/food-kit) supplies the mug, tray and sandwich. [Kenney Car Kit](https://kenney.nl/assets/car-kit) supplies the dispatch cart cartons. Both are CC0 according to the local [food](../../../../New%20Unity%20Project/Assets/Practice/Art/Interiors/Food/License.txt) and [car](../../../../New%20Unity%20Project/Assets/Practice/Art/Field/car-kit/License.txt) records.
- The [room asset register](../../Room-asset-register.md) and [field credits](../../../../New%20Unity%20Project/Assets/Practice/Art/Field/Credits.txt) identify the local CC0 Poly Haven drill press by Viktor, bench vice by Antanas Kep and Yann Kervran, adjustable wrench by Mateusz Sadek, stool by Ulan Cabanilla and tool chest by John Hutcheson and Yann Kervran. The drill contact comes from the project's `WorkshopHardware.fbx`. Utility carts, the tool rail and trail register follow the existing routine geometry and materials.
