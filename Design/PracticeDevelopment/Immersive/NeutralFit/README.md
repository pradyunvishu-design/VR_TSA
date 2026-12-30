# Everyday movement and object contact

This AI-assisted practice revision adapts the standing cast to the room routines. A walker's elbow angles were being copied across skeletons with different resting poses. Replaying that transfer offline could drive a forearm through a vest or torso. The new path reads the walker's intent and solves the two arms from each character's own bind pose. The original routine rig remains available for fallback.

These review panels use the existing FBXs reimported into Blender and a Python reconstruction of the pose math. Unity Editor and headset review are pending.

![Matched Blender comparisons of Evelyn in the vest, Daniel carrying a wrench and Noah walking in a jacket](Stride.jpg)

## What changed

- `PulseCastActor.Neutral.cs` stores shoulder, elbow and wrist frames, fits the hands to the current activity and realigns carried objects after torso clearance. The gallery uses this correction only for standing visitors. Infants, seated people and active patients keep their authored poses.
- `RoutineWalker` supplies swing, reach, support and gesture intent. Pickup motion approaches a station for 0.68 s and lifts for 0.40 s. The parcel station moved 20 cm to give the hand room. Trolley uprights adjust to the grip height.
- The right hand can lift a sandwich off its tray. A small forward arc clears Evelyn's sleeve partway through the lift. Interrupted bites return the food to the tray. At incident onset the second patron's prop can settle on a static surface if the centre and four corners are supported, or near its owner's feet. This adds no rigid body or second incident sound.

![Blender fit checks for the mug, sandwich, map, parcel, trolley and closed response kit](Handling.jpg)

## Offline checks

| Probe | Finding |
| --- | --- |
| Standing, walking and gesturing across 11 mobile characters and two mesh levels | For the original driver, 772 of 774 reflected and 696 of 774 same-parity samples had an arm touching the torso. The replacement cleared all 1,548 samples under the same tests. These sample counts reflect two possible coordinate conventions. Play frequencies are unknown. |
| 7 adults × 5 rooms × 3 pickup positions × 2 mesh levels × 55 samples | All 11,550 poses at 50 Hz cleared the torso test. Minimum clearance over the proxy station was 0.26 mm. The proxy extends 182 mm from the item toward the actor. Actual scene geometry needs a play test. |
| Holds, meal and reading poses | 98 holds and 252 activity samples passed. The largest measured nearest contact gap at a tested grip was 3.88 mm. Fingers move as a group. |
| Sandwich lift | 602 samples at 10 ms intervals between 0.46 and 0.88 s had no distal arm or hand contact against the torso or clothing. |
| Return to authored posture | For 70 resets, arm, head, hip and foot positions matched the original pose within 0.01 mm. |

The mesh test checks visible, weighted forearm and hand triangles against torso and clothing. The shoulder seam is intentionally excluded. Skin weighting at Unity's lower quality setting, transitions, scene physics and clinical blending can differ from this reconstruction.

## Reproduce

From the repository root, use Python 3.13 with [these pinned dependencies](../../../../scripts/CastPipeline/requirements.txt). The full check writes measurements to `tmp/neutral-fit/neutral-full.json`. The panel generator uses FFmpeg with drawtext and the Arial, Arial Bold, Arial Black and Courier New Bold fonts. Set `PULSE_FFMPEG` and `PULSE_FONTS` if they are outside the default locations.

```sh
python -B scripts/NeutralFit/check.py --full
python -B scripts/NeutralFit/check_lift.py
python -B scripts/NeutralFit/panel.py
```

## Capture in Unity

1. In Play Mode, frame a walking worker near the parcel station. Capture **Scene** and **Hierarchy** with the actor selected, then repeat while the cart is moving and while a kit is carried. Check the handle height and both mesh levels.
2. At Relay Hall, capture **Game** as the sandwich leaves the tray. Interrupt the action and check that it settles, the peer releases the prop clear of the patient and there is only one emergency cue.
3. Select the patient in **Inspector** during the transition into care. Check the authored arm positions, unobstructed treatment sites, both hands during a turn and any sleeve contact. Check the same sequence in a headset.

## Source notes

The cast, clothing and field kit come from this practice project. The mug, rectangular plate and sandwich use Kenney's Food Kit, the parcel uses Kenney's Car Kit, and the adjustable wrench is by Mateusz Sadek. Their CC0 listings and local credits are in the [room asset register](../../Room-asset-register.md). The trolley and trail map follow the existing station dimensions. No new external art or sound was imported.
