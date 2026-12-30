# PULSE · Keeping repeated faces apart

[Compare the café’s east window](Window.jpg) · [Hand and prop fit](../README.md) · [Resting posture](../Resting/README.md)

In café visit 180, Amara originally appeared in the window seat and at the start of the adjoining aisle. The two anchors are 1.24 m apart. Different sweater colours left the matching faces and hairstyles easy to spot. Olivia now occupies the window seat. The second Amara moves to the opposite side of the room. Neither seat, the table nor the aisle moves.

The panel uses the team’s actual FBXs, visit assignments and garment palette. It holds the camera and lighting fixed. The seated actor uses the first sampled posture, and the aisle actor uses the neutral standing pose at the first waypoint facing the next one. Blender evaluates the meshes. The offline renderer approximates lighting and fabric colour and omits the rest of the crowd. A Unity capture is pending.

## Implementation

`CastRoster.Seated` keeps the existing shuffle. It checks only the four available adults and swaps a guest when the same model would pass a nearby seat. It prefers an unused eligible guest in a three-seat room or a swap that separates two pairs. The call in `PulseCastStage.Visitors` supplies which counter the peer occupies. Without that information the layout keeps the second counter clear.

At the café, short window conversations can reach 3.48 m. A final seating check also separates the guest in seat 1 from both speakers on those lanes. If that guest matches either speaker, they trade seats with the guest in seat 2 or 3. Both of the walkers can occupy either of those seats without disrupting close pairs. In visit 180 Amara and Daniel change seats away from the east window. Sofia and Olivia remain in the same places. The [conversation study](../../SmallTalk/README.md) covers the replies and the independent duplicate check during play.

On the two work floors `CastRoster.Plan` exchanges the models assigned to walking lanes 5 and 9. Both lanes use adult workwear and carry no prop. Jobs, routes, treatment roles, the supervised family, clothing rules and random draws stay in place. There is no new per-frame work. In the managed fixture, 512 warmed calls for the café averaged 592 bytes per seating assignment both before and after the change.

## Route check

The fixture compares the roster in `30778d7` with the current one on identical director draws. Each room contributes 1,000 Training and 1,000 Certification visits. It measures horizontal separation between matching models’ normal routes, including the reserved southern counter. A visit counts once in each relevant column if the closest approach is under 3 m. The threshold is a visual review criterion.

| Room | Prior seat and route | Prior pair of walking routes | New minimum from a seat | New minimum between walks |
|---|---:|---:|---:|---:|
| Switchback Coffee | 1,371 | 0 | 3.84 m | 22.83 m |
| Relay Hall | 778 | 0 | 3.56 m | 19.45 m |
| Parcel Exchange | 504 | 489 | 3.58 m | 4.01 m |
| Workshop | 483 | 474 | 3.67 m | 4.01 m |
| North Ridge | 904 | 0 | 4.35 m | 18.54 m |

The revised assignments produced **zero visits under 3 m** for either comparison. All 18 seats still received all seven adults across the draws. The fixture also checks the 24 possible starting deck orders at each counter and all 288 combinations of destination marks, variants and counter choices per room. It tests the conservative fallback separately.

These are route clearances. Two visitors may reach a section at different times. A real player can also trigger detours, emergency assistance, deliveries or new interactions. Those paths and lines of sight require a playtest.

## Reproduce

Use the [parent Python environment](../README.md#reproduce) and a checkout containing the archived roster. The route comparison uses the real production director, seat anchors, witness lanes and the existing DiscoveryStudy route calculations. The first command creates the reports under ignored `tmp/performance-study/groups/seating`. The panel also needs cast marks and a current seated trace, so run the final three commands if preparing images from scratch.

```sh
P=scripts/PerformanceStudy
python -B "$P/Seating/check.py"
python -B "$P/cast.py"
python -B "$P/trace.py"
python -B "$P/Seating/proof.py" --detail
```

For full mesh checks run the parent seated and resting probes with the new roster. The earlier reports describe the first samples that covered every role. Different seating assignments can change which visits supply those samples. The comparison above keeps visit 180 separate from the 10,000 draws and verifies its walking roles, the east window and the new conversation seating.

## Editor checkpoint

In Switchback Coffee, capture the east window table, the guest in the adjacent aisle and the expanded Hierarchy showing both character names. Then check the south counter in Parcel Exchange or Workshop. Verify that the arriving worker and nearby passerby have different faces, that both have workwear and that neither walking lane holds the dispatch trolley.
