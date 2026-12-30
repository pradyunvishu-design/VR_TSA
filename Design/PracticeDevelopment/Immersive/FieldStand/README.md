# Workshop folding stand

The stand is a single deployed fixture for the PULSE practice workshop. Two offset scissor frames share an axle. A rear cross brace leaves the front open, and four wide shoes stay inside the worktop perimeter. The top has a rounded wipe-clean surface, recessed catches and a handle under each short side. There are no rails above the working surface.

## Review views

These Blender Cycles renders use the actual reimported stand and existing recovery station. The reach example poses the original glove and wrist unit offline. Unity, live hand tracking and the bystander movement still need a separate playtest.

| Open station | After packing |
| --- | --- |
| ![The working stand with the kit open and each item at its start position](Setup.jpg) | ![The same stand supporting the closed case](Packed.jpg) |

| Working surface | Gloved reach |
| --- | --- |
| ![The covered bundle, sealable pouch and separate compartments on the worktop](Reach.jpg) | ![A posed right glove approaching the bag closure](Approach.jpg) |

## Placement

Call `First180.Practice.FieldStand.Mount(root)` on a rigid floor-level transform centered under the complete table. Pass its return value to `RecoveryArt.Create`. The root's +Y is up and +Z faces the case hinge. Put the player at the −Z side. Repeated mounts return the same seat. Missing artwork or a degenerate parent scale yields null. Keep the encounter's fallback if either mount fails. `FieldStand.ValidatePack(out string problem)` checks the FBX, surface and seat without creating a scene object.

- The worktop is 820 × 430 mm at 895 mm above the floor. The case seat is local (0.187, 0.895, 0) m. The board sits to the left of the case. Side handles are centered at (±0.394, 0.796, 0) m.
- All tested equipment movement fits between −372 and +371 mm along X and −168 to +189.7 mm along Z. The highest part reaches 1,181.6 mm above the floor. Reserve space beyond the table for approaching hands, bodies and the path of the helper.
- The artwork shows the folding hardware deployed. The owner moves or hides the complete root. It does not animate individual hinges, spawn a helper, add colliders, poll input or affect scoring.

## Offline checks

The stand uses one shared mesh, 3,820 triangles and the existing FieldKit material. Reimport tests checked all four floor contacts and support under the board and case. The tested lid sweep ran from 0° to 100° in 1° increments. Each parcel stage fit. The sealed parcel and coolant each cleared a 123-sample lift, traverse and lower path with a 165 mm transfer height above the case base. Arbitrary hand offsets remain under gameplay control.

Both actual responder gloves and wrist housings cleared both carry handles at five roll angles. Pointing tests covered eight surface approaches from the front or above at three slopes and three hover heights. A steep reach from behind the dry bay can cross the existing open lid. Keep the player on the front side. These are geometric checks, without physical controller or reach calibration.

Offline C# compilation passed using the installed Unity references with Mac, Windows, Quest and Editor symbols. In a later Unity session, capture the Game view with the lid open and the Hierarchy expanded to Folding recovery stand → Recovery case seat → Recovery station. Check the feet against the floor, the worker's reach, collision clearance, the straight-on seated alternative and pickup during actual motion.

## Sources and rebuild

OpenAI Codex authored the original stand geometry, adapter, tests and review scenes for this AI-assisted practice project. The stand reuses the existing project FieldKit finish and PULSE authoring helpers. All equipment, text on that equipment, hand and wrist geometry in these renders come from existing FieldCareArt, ResponderHands and PersonalKit resources. The stand FBX contains no copies of those objects. No outside models or purchased assets were used. Retain the underlying project source records. Competition clearance is unverified.

Run from the repository root with bpy, NumPy, SciPy and Pillow available.

```sh
python3 -B scripts/FieldStand/stand.py
python3 -B scripts/FieldStand/check_stand.py
python3 -B scripts/FieldStand/preview_stand.py --full Setup Reach Approach Packed
```
