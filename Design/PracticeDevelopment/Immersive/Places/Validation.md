# Five venue checks

These results cover the AI-assisted practice art on 30 December 2026 UTC. Unity Editor access on the Mac was blocked by Screen Time. No Unity or headset captures were made in this art pass. Images from the Python renderer are approximate views of the authored surfaces and lighting. They cannot show interaction, live motion, game UI or headset performance.

## Offline results

Each installed FBX was reopened with Blender 5.3.1. Mesh batches, dimensions, survey axes, UV channels, tint/finish attributes and required texture files passed. Every scene had eight checked patient marks. The approach test reconstructs 288 combinations of mark and station assignments per venue. Probes sample the resulting distinct route segments at intervals of at most 75 mm with a 220 mm radial clearance check. The reachable area is an estimate from a half-metre grid over the south side of the authored geometry. It excludes dynamic characters and is separate from the Unity physics test.

| Venue | Mesh batches | Triangles | Route probes | Extra approach probes | Reachable south grid | Seats within 5 mm |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Switchback Coffee | 23 | 84,082 | 787 | 1,741 | 239.0 m² | 4 |
| Relay Hall | 29 | 60,250 | 691 | 2,353 | 234.0 m² | 4 |
| Parcel Exchange | 35 | 34,164 | 708 | 1,462 | 241.0 m² | 3 |
| Fabrication Workshop | 25 | 53,684 | 713 | 1,084 | 239.5 m² | 3 |
| North Ridge | 27 | 108,978 | 692 | 1,587 | 239.2 m² | 4 |

- Both family venues passed 135 probes over the 0.40 × 0.81 m pram mattress with 0.24 m of overhead clearance.
- Parcel Exchange passed 1,690 swept probes for 13 moving cartons and their hidden wrap points.
- The fabrication gauge cleared its supports by at least 62 mm over 360 sampled poses. Two ceiling fan sweeps and four worktop anchors passed.
- North Ridge passed 1,008 checks along the 2 m wide route into the shelter. The deck is 0.20 m above the trail. The lowest measured overhead clearance was 2.12 m. The moving tram passed 64,515 body and 782 cable checks across 391 positions.
- The North Ridge junction opening clears the wind case by 39 mm. The test includes 252 mounting probes, 1,560 cup sweep probes, 12 reset-button sightlines and eight potential mitten landing points. A separate offline assembly placed the instrument and two ribbons at their existing scene anchors.
- The two venue shaders passed 48 standalone glslang stage checks against the local Unity 6000.5.10f1 headers. These checks cover selected Direct3D, Metal, GLES3 and Vulkan definitions. Target-specific compilation, import and driver behaviour still require Unity and the intended hardware.

## Unity capture list

Open `New Unity Project` in Editor 6000.5.10f1. Start each listed scene in **Play mode** so the art layer is present. In the Hierarchy, expand `Location art/Venue finishes` and its first child. For a still, pause the Editor after the scene loads, then frame the relevant selection in Scene view. Keep the Hierarchy and Inspector visible. Use Game view for a second image at the player’s eye level.

| Scene | What to frame | What to confirm in Play mode |
| --- | --- | --- |
| `Cafe_Anaphylaxis` | Espresso bar, bakery and west family group | Menu legibility, pram fit, chair contact and a clear passage to the original cart |
| `Dining_ObstructedAirways` | Service counter, station clock and train window | Hands rotate about the dial and the train exits behind the end screens |
| `Road_Hemorrhaging` | Dispatch board, bridge belt and receiving dock | Both belts run smoothly and each parcel disappears inside its hood |
| `Workshop_LostLimb` | Inspection window with `Robot probe` selected | The gauge follows the two arm links while the public drill presses stay idle |
| `Trail_Frostbite` | Timber entrance, junction, `Gondola 04` and `VenueWeather` | Walk onto the deck, view the dial, check the lift at both ends and confirm the refuge is sheltered |

Walk to each patient mark and both supply carts. Exercise both the desktop controls and actual XR interaction rays, including the return portal. Verify that the selected actor, hands and held equipment do not intersect the added art. Check moving shadows, XR readability, pause and resume, emitter timing, exterior breath, stereo rendering and frame time on the demonstration hardware. Save actual Editor captures separately from offline art previews.

[Rebuild commands and implementation conventions](../../../../scripts/Places/README.md) · [Art credits](ArtSources.md)
