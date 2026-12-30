# PULSE teleport route survey

Practice prototype, 30 December 2026. Offline geometry and source checks only. No Unity session, headset, microphone or clinical procedure was run.

## Findings

The survey found round trips from spawn to **136 of 136 sampled locations**. Those include 134 approaches to points of interest and two archived Workshop cart positions. There were also **368 of 368 cart-to-patient routes** with both standard and shorter hops. A route shows available floor space and sight lines. It cannot prove a working grip, successful treatment or comfortable headset interaction.

| Area | Surveyed floor points | Clearance passed | Round trips to spawn | Directed hops with clear previews | Locations reached | Cart trips | Most hops to a goal, standard / shorter |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Training hub and gallery | 297 | 238 | 238 | 9,302 | 8 | — | 4 / 12 |
| Switchback | 425 | 352 | 349 | 15,996 | 19 | 48 | 5 / 14 |
| Relay Hall | 521 | 429 | 429 | 24,203 | 31 | 80 | 6 / 15 |
| Parcel Exchange | 425 | 347 | 347 | 14,912 | 25 | 80 | 5 / 14 |
| Fabrication | 425 | 362 | 362 | 16,051 | 27 | 80 | 5 / 14 |
| North Ridge | 447 | 379 | 379 | 15,618 | 26 | 80 | 5 / 15 |
| **Total** | **2,540** | **2,107** | **2,104** | **96,082** | **136** | **368** | **6 / 15** |

Three optional café points at X 7 and Z 0, 1.5 and 3 failed under the full-lane stress assumption. These sit east of a walking route that the survey keeps continuously occupied. All required approaches remained reachable. A real walker moves, so check this aisle in play.

The hub includes five entrance triggers, the record console, equipment display and demo case. Each room includes the return panel, both cart lids, individual equipment locations and eight patient marks. Relay Hall adds eight rear approaches compatible with both stance tests. North Ridge adds the raised refuge deck. Reach a location outside a portal trigger and select the portal. A landing inside its trigger is deliberately invalid.

Cart trips cover both stations and eight possible patient marks for each of 23 portable tool and scenario combinations. The longest cart trip took four standard hops or eleven shorter ones. The personal injector belongs at the patient. Workshop recovery uses a separate bedside stand. The original two `preserve` cart slots are geometry references only, excluded from cart trips. A stationary case must never be treated as a portable tool.

## Reproduce

Use a fresh process in the existing [Places environment](../../../../scripts/Places/README.md) and the .NET SDK bundled with Unity 6000.5.10f1. Run from the repository root. The script reads the committed FBX files and scene text, resets its own in-memory Blender scene and compiles the policy in a temporary directory. It requires no asset generation or downloads.

```sh
tmp/places-py/bin/python -B scripts/TeleportSurvey/check.py
tmp/places-py/bin/python -B scripts/TeleportSurvey/check.py --paths --room 1
```

On Windows use `tmp\places-py\Scripts\python.exe`. Room −1 is the hub and 0 through 4 follow the table. `--paths` prints XZ coordinates in metres and the number of hops each way. The [probe](../../../../scripts/TeleportSurvey/check.py) exits unsuccessfully for missing sampled approaches or failed regressions.

## What the survey models

- [Scene reader](../../../../scripts/TeleportSurvey/world.py) loads the configured scene order, rig spawn, active transformed colliders, cart positions, entrance triggers and additional furniture boundaries. It reimports eight FBX files and maps each to Unity metres through its survey markers. Display surfaces, seats and crowd lanes use conservative volumes. All eight patient marks and the complete programmed walking lanes are reserved at once.
- [Floor sampler](../../../../scripts/TeleportSurvey/FloorProbes.cs) runs the actual [landing policy](../../../../New%20Unity%20Project/Assets/Practice/Scripts/InputReview/LandingPolicy.cs) on the centre and eight spokes at 0.21 m. The exhibit exclusion runs once at the centre. The body envelope is 1.95 m high with 0.28 m radius. Five vertical samples also test the art for intrusion. This leaves margins around the controller and the refuge step.
- Each directed hop spans roughly 1.2–6.1 m. Both 1.20 and 1.65 m eye heights must clear the path with either pointer 0.18 m sideways, 0.25 m forward and 0.30 m below the eye. Look toward the destination with 22° down pitch. Tests include the 0.766 view threshold, 8 m pointer and 9 m eye limits, eye-to-hand, hand-to-floor, eye-to-centre and all 40 ring vertices. Mesh occlusion and foreground reservations reduced 101,023 candidate sight lines to 96,082. Cart and portal aim tests also account for the side card after recentering toward the target.
- Shorter hops additionally constrain predicted drift to the 13 cm preview tolerance for a one-degree shallower pitch on a flat landing plane. This is a sensitivity check. Actual controller shake, animation, trigger timing, mesh transparency, PhysX hit ordering and runtime framerate remain unmeasured.

## Regression checks and device handoff

1. **High floor paint.** In Parcel Exchange, aim from (0, 1.5) to (1.647, 6.24). The former 17 mm preview disappeared below the crossing. At 53 mm the centre and ring clear the art. North Ridge's metal seam at Z −23.471 covers the old plane. The new 56 mm lift clears it. Keep the physical feet on the support surface.
2. **Occupation.** All five loading cones and both trail fixtures pass the ground rule and fail the exhibit check. Try the two chatting guests at (4.461, 6.660) and (4.784, 5.612) from (1.5, 7). A live occupant entering during release should invalidate the destination. Repeat against the walkers. Verify no trigger fires before an intentional portal entry or selection.
3. **Side controls.** From a room spawn, aim 6 m along world yaw +6°. The earlier side board hid the ring. Confirm the board and ROOK disappear during preview and return after release. A separate close-range check uses eye (0, 1.65, 0), left pointer (−0.18, 1.35, 0.25) and a foreground target at (0, 1.368, 0.60) after recentering toward +Z. Extending that ray to the 27° side card crosses pixel (265, 598). Verify a press on the visible foreground person cannot select a panel action behind them. Compare right-hand input and a hidden card.
4. **Interrupted contact.** Use the far right aisle in both worker scenes. After fastening the band, release grip, interrupt tracking and resume beside the same patient. Confirm phase retention and a nearby re-grab without an equipment trip. Test a headset pause with a held grip, then release and intentionally resume. Neither returning tracking nor changing hands should commit a jump or a treatment.
5. **Hardware.** Repeat seated and standing on standalone Quest and Windows Link. Check either controller by itself, both together, the prescribed pouch laser versus physical pinch, idle carry, active contact, snap turn, recentering and controller loss. Check the Mac desktop fallback separately. Controller profile configuration alone cannot establish hardware behavior.
