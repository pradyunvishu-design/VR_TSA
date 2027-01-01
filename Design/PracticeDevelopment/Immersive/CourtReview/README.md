# PULSE • Five places to explore

**1 January 2027 UTC · AI-assisted practice build · Unity 6000.5.10f1**

Enter a Training room. Follow the arrows to play normally, or press **M** before an incident to try **Scout route**. In VR, select it on the floating arrival panel. The optional walk holds the emergency until you finish or leave the walk. People keep going about their routines.

1. Look for a gold diamond beside a local landmark. Walk or teleport into the ring underneath it. The first side can change on another visit.
2. Follow the chevron through the arch. Find the response cart and step into the ring in front of it.
3. Look down the aisle for the last ring. After 3/3, watch the people around you. The emergency can now happen.

**M** or **End walk and train** releases the emergency at any point. You can resume before an incident. The three stamps are for this visit only. They grant no treatment credit, change no mastery scores and never appear in Certification. Reduced motion disables the marker bob.

## Unity Play Mode captures

The images below come from a scripted run of the Mac Unity Editor Game view. The test walked each doorway in both directions with the character controller, positioned the player for the views, and teleported to the three stops to test scoring isolation. They show desktop rendering. Controller reach and stereo comfort still need a physical headset.


### Switchback Coffee

A book exchange with shelves and reading tables opens into the café. The final ring is at the coffee counter.

| Arrival area | Scout route |
| --- | --- |
| ![View back into the extension after crossing the doorway.](0-return.jpg) | ![First landmark with a collectible gold ring and the route counter.](0-scout.jpg) |

### Relay Hall

An orchard stall with striped awnings frames the route to the lunch line. The final ring is at the dining hall.

| Arrival area | Scout route |
| --- | --- |
| ![View back into the extension after crossing the doorway.](1-return.jpg) | ![First landmark with a collectible gold ring and the route counter.](1-scout.jpg) |

### Parcel Exchange

Pallets and numbered lanes lead to the sorting floor. The final ring is at the dispatch floor.

| Arrival area | Scout route |
| --- | --- |
| ![Training spawn, arch, movement prompt and ROOK briefing.](2-entry.jpg) | ![First landmark with a collectible gold ring and the route counter.](2-scout.jpg) |

### Fabrication Workshop

A truss model introduces the design studio before the working benches. The final ring is at the assembly floor.

| Arrival area | Scout route |
| --- | --- |
| ![Training spawn, arch, movement prompt and ROOK briefing.](3-entry.jpg) | ![First landmark with a collectible gold ring and the route counter.](3-scout.jpg) |

### North Ridge

An open lift deck overlooks the mountains. The railing leads into the snow trail. The final ring is at the refuge approach.

| Arrival area | Scout route |
| --- | --- |
| ![Training spawn, arch, movement prompt and ROOK briefing.](4-entry.jpg) | ![The third ring at refuge approach.](4-end.jpg) |

### Route progress and mode comparison

| Second stop | 3/3 and return to Training | Certification arrival |
| --- | --- | --- |
| ![Response cart](0-cart.jpg) | ![ROOK confirms completion](0-done.jpg) | ![Certification with no route](cert.jpg) |

## Development log

Each extension measures 12 × 7.6 m including furniture and boundaries. The five footprints total 456 m². Training starts in the new area. Certification keeps its original start and access to the extra space. The scripted recording path stays on its existing layout.

- The landmark navigation takes inspiration from exploring Hyrule in *The Legend of Zelda: Breath of the Wild*. The optional three-stop walk borrows the idea of short, visible side objectives from *Super Mario Odyssey*. No game art, level data or audio from those games was used.
- `scripts/Places/approaches.py` builds the five sets with the [existing art and font pipeline](../Places/ArtSources.md). The FBX, lighting and sign atlases ship under `Resources/Places`. In Play Mode, expand **Location art → Arrival court art** for the model and **Arrival court** for boundaries. The lobby and authored scenario scenes are unchanged.
- `ArrivalCourt` connects the spaces on load. The first review caught a reversed floor arrow and rocks protruding through the lift deck. The updated version points toward the main venue and trims the old rock surface beneath the boards.
- `PracticeRoom.Explore` manages the optional walk, `ScoutBeacon` renders the route in the world, and both the desktop and floating panels use the same command. `LandingCursor` enables the new floor and threshold only after the connection is installed.
- The Editor-only `PracticeSmokeTests.ScoutWalk` exercises entry, return, collecting, leaving and resuming. The landing regression checks cover both the original closed boundary and the active doorway. See [Start here](../StartHere.md) to reproduce the walkthrough.

## Verification results

[Selected Play Mode test lines](RouteChecks.txt) • The rendered integration run passed 682 checks. The full routine rerun passed 1,943 checks over 11 visits. These are automated test results, not a learner’s performance.

| Starting area | Character controller steps to the original venue |
| --- | ---: |
| Cafe_Anaphylaxis | 64 half-metre steps |
| Dining_ObstructedAirways | 67 half-metre steps |
| Road_Hemorrhaging | 73 half-metre steps |
| Workshop_LostLimb | 69 half-metre steps |
| Trail_Frostbite | 73 half-metre steps |

The landing policy passed 2,133 checks. The Mac app launched and registered five lobby entrances. The Mac, Windows and Quest code paths compiled. Only the Mac player was built and launched.

The first routine run lost the workshop audio clip after an audio device reset. Both workshop visits passed on the repeat. A separate graphics-disabled run failed the ROOK correction visual check. With graphics enabled, ROOK was ready, selected the correction gesture and had zero enabled colliders. The isolated Editor also logged a Quick Search indexing exception at startup. No active OpenXR runtime was available to test the headset.
