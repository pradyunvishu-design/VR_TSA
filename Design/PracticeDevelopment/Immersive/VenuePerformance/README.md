# PULSE venue geometry and head turns

**The optional import layout reduced mean candidate art triangles by 26.1% across the four selected rooms in an offline camera study.** Their mean candidate draws fell from 14.9 to 11.4 per pose. The Editor switch is off. These numbers do not establish a frame rate, headset performance, load time or GPU saving.

[Full measurements](Evidence.md) · [Renderer contents](SlotMap.md) · [Source and checks](../../../../scripts/VenuePerformance/) · [Editor implementation](../../../../New%20Unity%20Project/Assets/Practice/Editor/VenuePerformance/)

![Offline estimate of triangles passing stereo frustum tests during a seated head turn](HeadTurns.svg)

## The issue

The original batches group furnishings by craft. One Relay Hall renderer carries 11,456 lunch-bay triangles across nearly the entire hall. Three North Ridge groups carry 44,855 tree triangles. Their wide bounding boxes can bring distant, unseen geometry into a frame. A visitor looking at a single table can submit all the tables on the opposite side of the room.

The optional importer keeps each triangle and its original attributes. It shifts complete groups of faces between existing static opaque renderer slots, giving the engine smaller, more local bounding boxes to test. The source files, number of renderers, material count, vertex count, collider layout, survey markers and transforms stay the same. Geometry remains at full detail at every distance. No per-frame script, camera change or custom stereo test runs in a player.

| Location | Route reduction in mean candidate triangles | Decision |
| --- | --- | --- |
| Switchback | 26.5–27.6% | Separate seating and overhead groupings so looking up brings in less table geometry. |
| Relay Hall | 33.1–33.8% | Divide lunch bays and communal tables by aisle. Keep the clock, moving hands and train independent. |
| Parcel Exchange | 24.1–24.5% | Divide shutter banks, racks and dispatch details. Keep the sorting scale and moving parcels independent. |
| Fabrication | 0% | Retain the original workshop. The tested alternative increased work at 47–54% of route poses. |
| North Ridge | 21.8–22.1% | Split spruce and snowbank groups at open gaps. Leave the moving gondola independent. |

The static renderer names remain stable. Some now contain different neighboring geometry. Consult the [slot map](SlotMap.md) before using a label to select a prop. The audio atlas uses fixed positions and original source labels. The scene controllers that use renderer bounds for dining gaze and the parcel activity retain their original meshes. Glass, prams, fans, moving machinery, people, treatment equipment and the gallery are outside the remap.

## Budget and scope

[PracticeSession](../../../../New%20Unity%20Project/Assets/Practice/Scripts/PracticeSession.cs) requests the scene asynchronously. [PracticeRoom.Start](../../../../New%20Unity%20Project/Assets/Practice/Scripts/PracticeRoom.cs) calls [VenueDesign](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Places/VenueDesign.cs), which synchronously loads the model and shared materials, aligns four survey markers and covers superseded scene art. The venue renderers use one opaque or glass pass, with shadow casting and both probe types off. A first-entry hitch could still come from material or texture residency, instantiation or other startup work. Profile those costs separately.

The largest art payload belongs to North Ridge, at 108,978 triangles and an estimated 12.07 MiB of vertex and index data. The daylight mip chain already uses 5.33 MiB on supported BC7 or ASTC 4×4 profiles. [Existing atlas and shader checks](../Places/RenderBudget.md) describe fallback formats. None of these budgets include Unity object overhead, shader variants, scene props, particle systems, cast, audio or live UI.

A first-hit survey found grain sampling on 85–99% of opaque hits and a reflection term on 59–81%. The opaque shader also branches on vertex finish, conditionally samples daylight and print, and supports scene shadows and fog. Glass uses two-sided blending. Smaller bounds can avoid submitting offscreen geometry. They leave the visible pixel shader and transparent overdraw costs in place. Shader branch counts describe paths through source code. Hardware texture traffic depends on the compiler and GPU.

## How it was measured

1. Reimport the five installed FBXs with Blender. Check all indexed triangle corners against position, normal, finish UV, daylight UV and tint. The planner searches for gaps wider than 20 mm on the horizontal axes and rejects cuts that cross triangles. Each venue uses 1,600 generic fitting views. Pairwise merges favor lower estimated triangle counts with a 250-triangle preference for removing a candidate draw. The preference is a design weight.
2. Run the actual portable C# mapping against the Blender data, then again with exactly matching vertices welded and the input order shuffled. Compare every oriented triangle and attribute bit-for-bit. Probe all four horizontal corners at ±8 mm from each vertex. Check invalid indices, cells, source identities, capacity, assignments, partial writes and failed rollback. Compile the Editor sources against the installed 6000.5.10f1 managed references with Mac and Windows symbols, both with and without the opt-in flag. Treat warnings as errors.
3. Sample the serialized player start, eight possible patient marks, and route endpoints and midpoints. After deduplication there are 51 locations in each venue. Use 12 headings at 30° intervals from 7°, pitches of −24°, 0° and +18°, and both 1.18 m and 1.65 m eyes. Across the two viewing modes and five venues this gives 36,720 route poses. The chart uses a separate seated, level 5° sweep.
4. Use the scene's 70° vertical field of view at 16∶9 for desktop and a square 100° per-eye model with 74 mm eye separation for stereo. Test each AABB against six planes, retaining any renderer seen by either eye. Check the calculation independently against all eight corners. The near and far planes are 0.05 m and 150 m. Moving parts stay at their imported poses. These estimates model frustum rejection only. Depth occlusion, driver batching, exact headset projections and the rest of a gameplay frame require real measurements.
5. Add 20,480 independent desktop and wide-stereo poses across the five venues. Sample positions against serialized static footprints and a 24 cm clearance disc using the art geometry. Pitch spans −60° to +40°. Wide stereo uses 110° per eye, 64 mm separation and roll up to ±24°. These are viewing probes, with no guarantee of runtime path reachability. The shader survey uses 192 × 108 rays from each of the 51 locations and counts the first opaque hit.
6. Report regressions as well as the averages. In the four proposed rooms, 0.43% of route poses submitted more candidate triangles. The largest route increase was 8,616. An earlier café candidate added 19,118 triangles in its worst desktop sweep. Including steep upward and downward views while planning reduced that sweep's largest increase to 5,300. The separate floor tests have their own worst cases in the [evidence tables](Evidence.md).

## Editor validation still needed

No Unity process was started for this work. The chart comes from geometric tests. A real import, Frame Debugger comparison, device timing and screenshots remain open.

1. In a test checkout, keep `PULSE_VENUE_CELLS` absent and stop Play Mode. Use **PULSE → Diagnostics → Check venue import layout**. This checks the original imports and computes a dry run in memory. Capture the original profile, renderer counts and visible scene at matched locations.
2. Add `PULSE_VENUE_CELLS` to the test target's scripting defines. After compilation, reimport only `Switchback.fbx`, `RelayHall.fbx`, `ParcelExchange.fbx` and `NorthRidge.fbx` in `Assets/Practice/Resources/Places`. Unity may independently refresh models when an import callback changes. Rerun the diagnostic to confirm the installed triangle counts and renderer bounds. The same test is available as `First180.Practice.Editor.VenueCellVerification.ValidatePack(out string problem)`.
3. Use **Game view + Hierarchy** with `Location art/Venue finishes` expanded and **Frame Debugger** on the same frame. Capture Relay Hall from the entrance and across the lunch bays, Switchback looking up and across the library, the dispatch shutters, and North Ridge facing the lookout. Compare outlines, text, floor marks, contact light, transparent surfaces and moving pieces. Check both eyes while turning and leaning. Verify train and clock gaze, the scale, conveyor, gondola, occupied seats and all interaction reaches.
4. Record the same traversal with identical quality, scene, encounter seed and hardware. Compare CPU render-thread and GPU times, visible vertices and triangles, batches, memory and frame pacing. Check cold entry separately from a warm pass. Test desktop and the actual headset independently. Keep the option disabled for distribution until the device tests support it.
5. To restore normal imports, remove the define, recompile, reimport the four models and repeat the dry run. No source FBX or importer settings need restoring.

## Scope guards and reproduction

Only four exact paths and SHA-256 fingerprints are eligible. Unknown files pass through. A changed source, importer, hierarchy, vertex layout, matrix, material, topology or triangle count that fails the guards keeps the original layout. The adapter prepares all output arrays before touching a mesh, checks readback and renderer bounds, and restores touched meshes on failure. A failed restore raises an import error. Unity documents temporary mesh access in [OnPostprocessModel](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityeditor/assetpostprocessor/onpostprocessmodel), Editor-only access to [non-readable mesh data](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/mesh/isreadable) and preserving the existing vertex layout through [Mesh.Clear](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/mesh/clear).

Use the [venue authoring environment](../../../../scripts/Places/README.md) and installed project Editor's standalone Roslyn compiler. From the repository root, the full profile also runs all geometry and compiler checks.

```sh
tmp/places-py/bin/python -B scripts/VenuePerformance/profile_venues.py
```

On Windows, substitute `tmp\places-py\Scripts\python.exe`. Use `PULSE_UNITY_HOME` for a nonstandard installation. To examine a changed source, run `plan_cells.py --preview` with that interpreter. The candidate catalog goes only to `tmp/venue-performance`. Review the new slot assignments, external references, exclusions and measurements before adopting any plan. `profile_venues.py --preview` writes refreshed reports to the same scratch directory. Ordinary verification checks against the committed tables. Changes to Blender or ray-tracing libraries can change the results.

The models, materials and artwork use the existing [venue art sources](../Places/ArtSources.md). The analysis, chart, import code and tests are original tooling for this practice project. No additional art, runtime dependency or paid service is involved.
