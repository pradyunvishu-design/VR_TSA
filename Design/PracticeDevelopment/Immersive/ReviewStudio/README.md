# PULSE review studio

30 December 2026 UTC · AI-assisted practice build

The display sits between a window onto a small courtyard and an upholstered reading bay. The room carries the gallery’s oak, limestone, bronze, teal, ginkgo leaves and round overhead diffuser into a quieter setting. The drawing above the bench recalls North Ridge. A coat seat and a closed studio door complete the view behind the player.

![Stamped Blender Cycles view of the reimported room and blank adjustable screen](Blender-Approach.jpg)

**Blender reimport proof.** This frame shows both installed FBXs, the baked lighting, surface textures and a blank mounting surface. The analytics interface belongs to the application. Unity Editor and headset testing are still pending. Keep the practice artwork separate from submissions requiring student-only authorship.

[Production dashboard controls and offline layout checks](BoardQA.md)

## Mounting the dashboard

[ReviewStudio.cs](../../../../New%20Unity%20Project/Assets/Practice/Scripts/ReviewStudio/ReviewStudio.cs) provides the factory in `First180.Practice`. The caller supplies a separate, unit-scale parent for the dashboard and controls when the room appears and disappears. The factory leaves the original lobby, camera, player, lighting and UI untouched.

1. Check `ReviewStudio.ValidatePack(out string problem)` in preflight. It checks both models, the four alignment markers in each, render groups, surface material, texture links and active rectangle.
2. Call `ReviewStudio.Create(parent)` when the dashboard opens. The returned room is at the parent’s local origin. Keep the existing UI fallback if the factory returns null. Place the player's feet at room-local (0, 0, 0), facing +Z.
3. Get the direct child with `room.Find(ReviewStudio.Screen)`. Set its local position to (0, centerY, 1.562). Use the measured eye height minus 0.04 m, clamped between 1.10 and 1.75 m. Typical centers are 1.14 m seated and 1.61 m standing.
4. Place the world-space Canvas 12 mm toward the player at display-local (0, 0, −0.012). Keep its center pivot at (0.5, 0.5) and its face toward −Z. The control rectangle measures 1.82 × 1.06 m. With a 1820 × 1060 canvas, a uniform scale of 0.001 gives exactly that size.

The uninterrupted room footprint for the player and controls extends from x −1.22 to 1.22 m and z −1.42 to 1.65 m before the display mounts. The full scenery including the exterior sky stays within x and z ±10 m, y −2 to 11.84 m. Use a separate part of the hub so the courtyard clears existing scenery. The package adds no physical barriers, player movement, listeners, cameras, live lights, colliders or control logic.

## Verification

| Offline check | Result |
| --- | --- |
| Display travel | The 0.65 m sweep clears the room apart from the intended rail connections. Every one of 1,215 surface probes measured 12 mm behind the Canvas. |
| Visibility and pointing | 656,100 sight and controller paths tested against the stationary and moving models at five heights. Eye samples include 74 mm separation and lateral offsets. The center view fits the hub’s 70° vertical field at 4:3 and 16:9. |
| Surface stability | 2,468 eligible flat faces checked for overlaps under 1.48 mm. An 11 mm adjustment to the oak backing blocked all 1,179 rays aimed at a previously visible light strip. Both sides of 9,268 leaf pairs share a tint. |
| Screen glare | The unlit screen held a constant `#14282b` for 139,728 sampled pixels over 48 viewpoints. The backing wall near the letters peaked at 230 out of 255 including independent compression trials. |
| Raised PULSE letters | After switching to dark matte lettering, the conservative contrast estimate on the original textures rose from 3.53 to 8.61 in Gamma, and from 3.56 to 8.81 in Linear. At simulated quarter luminance the final values were 3.27 and 3.29. |
| Thin details | At 540, 720 and 1080 vertical pixels, sampled subpixel shifts changed letter coverage by at most 1.72%. Average wall color change was at most 2.97 levels out of 255. |
| Structure and code | Eight distinct metadata IDs, shared shader, texture references and importer settings checked. The factory compiled with warnings treated as errors against the installed Unity 6000.5.10f1 Core, Physics and Animation modules and .NET Standard 2.1. |

The contrast test compares the 90th percentile letter luminance to the 10th percentile nearby wall luminance using a 0.05 offset. It scales linear luminance to 25% for a deliberately dim comparison. These numbers cover the architectural lettering only. The analytics text, actual headset black level, stereo judgment, anti-aliasing, color management and real-time performance still require device testing.

## Reimport and mobile budget

| Model | Groups | Raw vertices | Triangles |
| --- | ---: | ---: | ---: |
| ReviewAlcove | 8 | 95,726 | 40,936 |
| ReviewDisplay | 2 | 3,116 | 1,792 |
| Total | 10 | 98,842 | 42,728 |

The largest batch contains 63,120 source vertices. One opaque material and the existing gallery surface shader serve all ten batches. The moving screen has a fixed finish and casts no baked silhouette on the wall. The room has 44 light charts with six-pixel gutters. The two 1024² texture sheets use an estimated 2.67 MiB together including mipmaps under BC7 or ASTC 4×4. The fallback upper estimate is 10.67 MiB for RGBA32. The shared grain texture and driver overhead are additional. A top-level independent compression trial measured at most 0.423 channel levels RMS error for both sheets across both formats.

[Rebuild and inspection instructions](../../../../scripts/ReviewStudio/README.md) include the offline Blender and software checks. A second local full bake and the installed Blender reimport produced the same geometry, color, UV and pixel signature.

```
dd860ab803a46c839aaad451d16171617bbd93f447930ed53f5f6c66781a1c00
```

## Editor documentation still needed

- **Game and Hierarchy** — Complete a practice certification, then show the existing hub and the separate `Review studio` group. Capture the live analytics controls with both side views visible.
- **Scene and Inspector** — Select `Review studio/Adjustable display`. Capture seated and standing positions and the Canvas offset. Verify that the control corners stay inside the frame and that both pointer rays select them.
- **Headset and Frame Debugger** — Turn toward the courtyard and the reading bay. Check lettering and slats in each eye, reduced brightness, display height, material passes and the real frame budget. Leave the dashboard and confirm the studio is removed or disabled and the original lobby works.

## Sources

The modeling scripts define the new mesh geometry, lettering, fixtures, mountain illustration and lighting. They reuse the project’s [gallery geometry and style](../GalleryArt/README.md), [station construction](../ExhibitArt/README.md) and [shared surface and typography pipeline](../Places/ArtSources.md). DM Sans by Colophon Foundry provides the metal letters and room plaque. Fraunces by Undercase Type, Phaedra Charles and Flavia Zimbardi appears on the notebook. The cited font record includes the SIL Open Font License 1.1 sources and pinned revisions. No font files, downloaded models or photos were added. The [independent codec tools](../Places/RenderBudget.md) remain outside the game.
