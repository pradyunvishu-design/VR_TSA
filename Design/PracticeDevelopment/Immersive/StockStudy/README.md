# PULSE · Certification cart review

**Practice build.** Both carts now offer the same choices in all five Certification venues. Training retains its original equipment. Run the room in Play mode to see the change. The ten serialized carts, portable case, player, treatment rules and imported art are unchanged.

## Layout

[StationStock.Install](../../../../New%20Unity%20Project/Assets/Practice/Scripts/StationStock/StationStock.cs) runs after the room installs both cases, fits personal equipment and prepares the workshop. Each top measures 2.62 × 2.05 m and stands 0.895 m high. The north cart centres at X/Z (−5.35, −3.35) and the south cart at (−2.95, −18.00). Coordinates below are relative to the centre of each top in metres.

| Approach | Items in increasing coordinate order | Positions |
| --- | --- | --- |
| −Z | Water, simulation phone, dry gauze, dry layers | Z −0.710, X −0.690 to +0.690 in 0.460 steps |
| −X | Observation card, protective gloves | X −1.015, Z −0.237 and +0.237 |
| +X | Tourniquet trainer, pressure dressing | X +1.015, Z −0.495 and −0.095 |
| +Z | Rub gesture, band release, abdominal thrust, back blow | Z +0.805, X −1.050 to +0.165 in 0.405 steps |
| +Z | Existing portable case | X +0.850, Z +0.650, yaw 180° |

Aim at the item or its label and press **E** or grip. Return with **Q** or release. The four flat gesture choices work the same way. They include deliberately inappropriate choices for assessment. The controls never indicate that an action is appropriate. [StationGesture](../../../../New%20Unity%20Project/Assets/Practice/Scripts/StationStock/StationGesture.cs) hides its display glove while parked. On pickup the original desktop model or the tracked glove takes over. A fitted band remains on the patient.

The eight loose items keep essentials available if a helper takes a case. There is no case-opening delay for a loose item. The assisted case takes up to 0.52 seconds to open. No stock pickup is required for the empty-hand survey. Keep bedside options available. Even the revised diner thrust control can be 10.93 m from a remote diner in plan view. At the default 1.44 m/s VR walking pace, an 11 m walk alone would take about 7.6 seconds.

### Fallback

Both shelves must pass validation before either original is hidden. An absent case, missing model or label material, unsupported inventory, changed worktop or failed café owner mount retains the old setup. The existing owner-device logic alone determines whether the legacy trainers remain available. The replacement never spawns an injector or a workshop recovery control. Those belong to the patient's pouch and delivered stand. A fallback visit can expose scenario-specific stock. Investigate the room warning before using the visit for assessment.

## Offline evidence

| Check | Observed result |
| --- | --- |
| Five scenes, two carts each | 66 original tool placements read. 120 uniform choices modelled across the ten carts. |
| Near, from each item's own edge | A common desktop and raised left/right ray stance existed in all 480 item and height combinations for each case state, shut, open or away. All 320 separate physical labels had a suitable stance. |
| Same position facing each item, case shut | At 0.69 m from the edge, 480/480 passed. At 0.316 m, 350/480 passed. Reposition if the panel or counter interferes. |
| Only one long edge | From −Z, 330/480 passed the combined test. From +Z, 370/480 passed. Keep both ends walkable and use +Z for the case. |
| Long range, case shut | At least one sampled view passed for each of 480 desktop centre lines at 3.00 m and controller lines at 2.45 m. Zero controller lines at 3 m passed. The actual first collision must be closer than 3 m desktop or 2.5 m VR. The lid control has its own 1.95 m limit. |
| Case contents | Only 120/240 passed the combined test. The rim and front row can obscure the rear at low heights. Reach for the fixed alternatives or reposition. |
| Sampled teleport graph | All 120 stock locations had outbound and return routes. At most six hops from spawn, five on North Ridge. 184 same-wing stock-to-care paths each took at most three hops. |
| Mesh and hit bounds | At least 37 mm between neighbouring stock envelopes and 138 mm to the case through 105 sampled lid angles. The four flat controls save 7,916 visible triangles and four equipment mesh groups per cart against a twelve-object layout. |

After moving the pressure dressing 52 mm along the edge, the lowest long-range sightline at Relay Hall's south station cleared the water stand from a diagonal. The angle is narrow. Prefer a closer approach there. The measured case handle in kit coordinates is (0, 0.189, −0.167). Its closed collider centre is (0, 0.164, −0.092).

The [survey](../../../../scripts/StockStudy/survey.py) reads actual scene transforms and FBX triangles. It samples eye heights of 1.04, 1.20, 1.65 and 1.82 m, five edge distances, nine lateral offsets and 15 long-range directions. Near controllers sit 0.25 m forward, 0.18 m left/right and 0.30 m below the eye, raised to at least 1.025 m for the primary test. Without raising them, the lowest height lost all 120 item tests. The seat, traffic and patient reservations, side panel proxy and [teleport model](../../../../scripts/TeleportSurvey/check.py) are static estimates. The geometry study cannot measure real comfort, movement, occlusion under animation or frame time.

## Repeat and capture

From the repository root, use the installed art Python environment with Blender, NumPy, SciPy and Embreex. The managed check uses the local .NET SDK and Unity reference assemblies.

```sh
python3 -B scripts/StockStudy/managed.py --compile
OPENBLAS_NUM_THREADS=1 tmp/places-py/bin/python -B scripts/StockStudy/survey.py --routes --detail
```

The [managed fixture](../../../../scripts/StockStudy/Fixture.cs) passed 4,095 assertions including 51 installation checks, five repeated calls and 480 grabs and returns. It runs the actual stock, tool and encounter classes against scene doubles. Runtime compilation passed for both Mac input configurations, Windows and Quest.

Unity and hardware testing remain open. In Play mode, capture **Hierarchy → Location art → Response cart → Assessment supplies**, then **South concourse → South response station → Response cart**. Compare the same view in Training. Test the case shut, open and carried off, both grips and a seated approach. Verify text fit, wrist shortcuts, tracking loss, wrong actions, used-band removal from stock, personal equipment and workshop delivery. Check the Profiler with both carts visible. No Unity screenshots or frame-time measurements were produced here.
