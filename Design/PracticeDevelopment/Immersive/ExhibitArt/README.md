# PULSE progress console and equipment counter

These AI-assisted housings belong to the practice build. Keep them separate from any competition entry that requires student-created work.

## Before the live displays

These offline architectural views show the two cabinets, their spacing and the sightlines around the original tree. The screens are blank to isolate the geometry. The distant screens use the previous lobby photographs. The images carry an approximation label and do not document Unity playback.

![Arrival facing the central tree with both cabinets](Arrival.png)

| Progress plinth and screen | Equipment worktop and status display |
| --- | --- |
| ![Blank progress console at the left of the gallery](Progress.png) | ![Blank equipment display and open work surface](Equipment.png) |

[Counter detail](Counter.png)

## Integration

The [installation class](../../../../New%20Unity%20Project/Assets/Practice/Scripts/ExhibitArt/ExhibitDesign.cs) mounts each optional model below its own station origin. A successful installation returns `true`. The caller can retain its fallback display and interaction layer when installation fails. Both origins use unit scale. Each screen faces local −Z. Local +X points to the reader’s right, and +Y points up.

```csharp
bool consoleReady = First180.Practice.ExhibitDesign.InstallProgress(progressOrigin);
bool counterReady = First180.Practice.ExhibitDesign.InstallEquipment(equipmentOrigin);
```

| Station | World position in metres | Yaw | Model child |
| --- | --- | --- | --- |
| Progress | (−5.325, 0, −1.462) | −44° | `ProgressConsole housing` |
| Equipment | (5.325, 0, −1.462) | +44° | `EquipmentCounter housing` |

The housings add no physics, interface, kit, camera, light or audio components. The owner of each station attaches these independently to the station origin. This keeps the live components independent of the imported model’s axis correction. The original gallery and its scenes are unaffected.

### World-space Canvases

Use a centred pivot, identity local rotation and the following positions on the original station. Each dark backing lies 8 mm behind its Canvas. The available area includes the corners.

| Display | Local centre (x, y, z) in metres | Width × height | One suitable layout | Backing z |
| --- | --- | --- | --- | --- |
| Progress | (0, 1.470, −.328) | 2.048 × 1.152 m | 1024 × 576 at .002 scale | −.320 |
| Kit status | (.780, 1.229, .242) | .704 × .352 m | 704 × 352 at .001 scale | .250 |

### Suggested physical bounds

Use four unrotated, non-trigger boxes in the stations’ local coordinate systems. The upper boxes deliberately stop behind the interface planes. The broad plinths keep the player clear of the bezels.

| Location | Local centre | Size (x, y, z) |
| --- | --- | --- |
| Progress plinth | (0, .395, 0) | (2.370, .790, .880) |
| Progress screen | (0, 1.480, −.086) | (2.300, 1.380, .440) |
| Equipment counter | (0, .440, 0) | (2.440, .880, .900) |
| Kit status stand | (.780, 1.171, .316) | (.800, .582, .120) |

The countertop is flat at local y .880 m. The clear area runs from x −1.14 to +1.14 and z −.410 to +.188 m. To the left of x +.330, the clear surface extends to z +.385. This leaves space behind the kit for its lid. Keep commonly touched objects near the front edge. A standing approach around z −.83 to −.90 brings the front edge within roughly .38 to .45 m of the player’s centre. A farther viewing position at z −1.219 m was used for the gallery sightline study.

## Artwork and source record

The [authoring scripts](../../../../scripts/ExhibitArt) build rounded pressed housings, recessed glass, warm wood returns, brushed metal fittings, a pale composite top, a closed drawer bank, slotted vents and small identification plates. The maker mark uses the existing project name and a newly drawn pulse line. The white-on-green equipment mark is part of the model. The cabinet doors and drawers are fixed. The separate playable kit sits above them.

No purchased asset or third-party model is embedded. Both FBX files share the existing PULSE venue shader and grain texture, plus their own 1024-pixel print and lighting atlases. DM Sans by Colophon Foundry is rasterized into the fixed labels. The [typography record](../Places/ArtSources.md#typography) links the original Google Fonts revision and SIL Open Font License 1.1. The [gallery source list](../GalleryArt/README.md#sources-and-permissions) documents the architecture and visual references. Surrounding gallery artwork and signs appear only as context in the offline previews and lighting calculation.

## Offline checks

- Each housing fits inside its corresponding 2.72 × .96 m reserved rectangle. The kit counter’s thin front accent projects 5.5 mm beyond its cabinet collider. The progress and status screen trim may project up to 45.5 mm and 25 mm forward of the screen blockers. Both are inside their own plinth footprints.
- Across both blank faces, 32,760 eye rays and 16,380 controller rays reached the planned UI rectangles. A further 546 depth checks confirmed the 8 mm offset. The test uses sampled positions. Real controller input and hand tracking need separate verification.
- The bare counter passed 3,585 height probes. A representative 72 × 40 cm lid swept from 0° to 120° across 22,500 sampled movement segments. The test uses a hypothetical hinge from x −.440 to +.280 at y 1.022 and z .057. Check the actual kit, its grip and its contents in the live build.
- A further 81,897 geometric probes covered the 20 gallery routes and five original arrival views. These probes test only obstruction by the new models. The central tree’s existing silhouette is unchanged.
- The combined scene spacing check found no new close overlaps among 16,228 applicable flat faces. This test excludes organic and very small surfaces as described in the gallery verification record.
- Blender reimport verified 9,334 triangles in two progress groups and 10,158 triangles in three counter groups, all exported vertex positions, both UV channels, material IDs and metre markers. Eight unique metadata IDs and the material references passed.

## Editor documentation checklist

The eight offline views under `tmp/places-exhibits` show the housings before live UI or kit placement. Each carries a visible approximation banner. They provide an art review only.

| View to capture in Unity | Evidence |
| --- | --- |
| TrainingHub Game view at arrival, Hierarchy expanded | Both stations flank the walk and the five original exhibit directions remain visible. |
| Scene view at the progress console with the Canvas selected | The interface sits over the dark recess with space inside the bezel. Verify corner clicks and controller rays. |
| Side view of the equipment counter with its box selected | The collider top coincides with the work surface. Check the actual case with lid open and closed. |
| Game view facing the small screen at seated and standing heights | The live kit and hand positions leave the prompt visible. Check the edges from both sides. |
| Game view from the outer ring | The finished backs, vents and timber ends are visible and passing visitors remain clear. |

Play Mode, device performance and live interactions still require Unity and the integrated station controllers.
