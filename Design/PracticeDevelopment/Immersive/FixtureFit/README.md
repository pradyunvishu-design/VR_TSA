# Counter and table fit

**Offline development check.** Each image shows the inherited arrangement on the left and the fitted one on the right. These are magnified inspection views from project geometry, including Blender FBX reimports, the retained OBJ props, the existing venue materials and the wayfinding layer. They use the [venue review](../VenueReview/README.md) CPU renderer with approximate lighting. People, live activity, UI, physics, Unity batching and headset optics are absent. No Unity Editor captures are included.

## Changes

The cushions, benches, tables, markings and pickup positions stay fixed. Only the height of each selected decorative food mesh changes. Each inherited salad mesh contains a terracotta dish. In eight settings a separate white bowl surrounded that dish. The fitted copy hides just the redundant white renderer, keeps both transforms in the hierarchy, and settles the terracotta dish on its actual worktop.

| Offline inspection | Count | Before, mm | After, mm |
| --- | ---: | ---: | ---: |
| [Switchback espresso bar muffins](Switchback-Counter.jpg) | 2 | 12.76–13.46 above the tray | 0.50 |
| [Switchback reading bay muffins](Switchback-Coffee.jpg) | 2 | 12.10 above the plate | 0.50 |
| [Switchback sandwich](Switchback-Sandwich.jpg) | 1 | 8.59 above the plate | 0.50 |
| [Relay Hall apples](RelayHall-East.jpg) | 2 | 11.11 above the plate | 0.50 |
| [Relay Hall sandwiches](RelayHall-West.jpg) | 2 | 13.46 above the tray | 0.50 |
| [North stall salad platters](RelayHall-North.jpg) | 2 | 18.78 intersection with the white bowl | 0.50 above steel |
| [Family table salads](RelayHall-Salad.jpg) | 2 | 41.98 above the white bowl | 0.50 above wood |
| [Garden grill salads](RelayHall-South.jpg) | 4 | 49.27 above the white bowl | 1.50 above steel |

The last row allows for the original counter being 1 mm higher than its venue finish. The survey tests both. The targets keep the original scale and yaw, including the shallower platters at the north stalls. The supplied sandwich itself has four separated mesh layers. At café scale the internal gaps are 10.7, 6.5 and 4.4 mm. An eye nearly level with the plate can still see through them. A prop placement cannot close those gaps.

## Safeguards

- [FixtureFitBuild](../../../../New%20Unity%20Project/Assets/Practice/Editor/FixtureFit/FixtureFitBuild.cs) operates on the supplied copy for Player builds and Play Mode reloads. Unity documents the [scene processing callback](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Build.IProcessSceneWithReport.OnProcessScene.html) and [static batching](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Renderer-isPartOfStaticBatch.html). The Play Mode fallback is editor-only. There is no Player renderer scan, mesh creation, per-frame work or saved scene edit.
- [FixtureFit](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FixtureFit/FixtureFit.cs) requires a matching scene path, scenario ID, ancestor names, original mesh source and dimensions, food material, static flag, pose and independently matched dish. An already batched renderer or changed match is skipped. Each nested pair also requires the surveyed table or counter. The original counter and table colliders are checked read-only.
- No food or dish leaf may have any children or components beyond its transform, mesh filter and renderer. Its ancestors must be transform-only. The offline survey also checks the serialized references to the food, dishes and their wrappers. A second pass misses the original height by at least 8 mm, well beyond the 0.2 mm matching tolerance.
- An actual Unity build remains to be checked. In Play Mode, inspect `Location art → Dining architecture and furnishings → muffin` in the café. The two west-counter Y values should be 1.173039 and 1.173744 m. At the family table, inspect `Location art → South concourse → salad → salad(Clone) → default` for world Y 0.7905 m and the nearby white bowl's disabled renderer. Stop Play Mode and confirm the originals are unchanged. Repeat on a Player with static batching enabled.

## Tests

The [contact calculation](../../../../scripts/FixtureFit/measure.py) projects pairs of overlapping mesh triangles onto the tabletop. It checks vertices and edge crossings for first contact. A second check shoots rays from the lowest vertices after placement. Both agree within 0.01 mm for all 17 fitted settings. Only the expected support mesh enters the 2 mm inspection envelope around each corrected item in the reconstructed solids. Eight independent pickup poses and the spare parcel sit within 2 mm of their supports.

A [.NET fixture](../../../../scripts/FixtureFit/verify_cs.py) runs the production C# methods against a small substitute scene API using measured transforms and bounds. It checks 128 transforms, repeated scene callbacks, Play Mode fallback, wrong scenes, and 550 altered-input cases. The expected 17 moves and eight renderer changes occurred exactly once in each valid run. This checks the selection logic offline. Unity still needs to confirm the actual callback timing, asset paths and rendering.

The three baguettes already touch the rim of their trays. Four workbench vises and three drill presses sit within 0.51 mm of their respective tops. The fixed service wrench clears the bench by 1.16 mm. Three other wrenches belong to the marked hook activity, and a fourth belongs to the public worktop. No workshop or pickup object is changed by this package. Small 3.72 mm window sandwich and 5 mm glass gaps were left alone, along with the stacked dishes.

### Related workshop correction

The [activity code](../../../../New%20Unity%20Project/Assets/Practice/Scripts/ScenarioRoutine.cs) separately moved two pickup wrenches inward. The first now clears the [fitting bench](Fabrication-Fitting.jpg) by 1.46 mm instead of 13.29 mm. The second clears the [drill station](Fabrication-Drill.jpg) by 1.46 mm instead of 10.29 mm. It turns through 90 degrees to sit across the narrow ledge, entirely outside the machine guard. All 1,599 unique vertices of each wrench project onto the corresponding worktop. The left views reconstruct the previous anchors. The right views read the current activity placements. Hand motion and actual reach need a Play Mode check.

## Reproduce

Use the existing [Places](../Places/Validation.md) Python environment with Blender bpy, NumPy, SciPy, Pillow, PyYAML and Embreex. The C# fixture uses the installed .NET SDK through the project's offline compiler helper. Run from the repository root.

```sh
python -B scripts/FixtureFit/selection.py
python -B scripts/FixtureFit/check.py
python -B scripts/FixtureFit/verify_cs.py
python -B scripts/FixtureFit/detail.py --rooms 0 1 3 --shots Counter Coffee Sandwich East West North South Salad Fitting Drill --width 936 --aa 2
```

The last command writes inspection frames to `tmp/venue-review/fixturefit`. Use `--proof` only to replace the archived pairs. The survey command checks the stored C# data by default. Revisit the whitelist, material and scene matches and inspect new proofs before intentionally regenerating with `--write`.

No new visual or audio assets were imported. The [existing practice art and its source records](../Places/ArtSources.md) stay unchanged.
