# Foot contact during ordinary movement

![Amara before and after one step, reconstructed from a Blender FBX reimport](Step.jpg)

Amara walks at 1.18 m/s. The fixed line, camera, frame times and root positions match across rows. The labels measure the lower of the two shoes. These are Blender renders of the [team's cast](../Cast/README.md) using poses from a managed C# replay. Unity playback still needs review.

## What changed

The driver bent the supporting knee as the leg went back. Even on a level path, both shoes could leave the floor together. `PulseCastActor.Gait.cs` keeps a world-space point under the supporting shoe, rolls the sole across it, then lets the other leg swing through. It shortens steps for turns and lets the feet settle after a stop. Each shoe profile comes from both mesh levels of the actual body or fitted boots.

Only the two thigh, shin and foot rotations change. `PulseCastActor.cs` captures the bind pose once and applies this pass after ordinary activity. Seated poses and the first clinical frame release the points. Large jumps, turns above 56° in one update and frame gaps over 180 ms reset them. The existing walker, route, emergency animation, models and legacy fallback stay intact.

## Measured support

At 60 Hz, a supported interval requires at least one shoe within 8 mm of the floor in both frames, with a point on that sole moving horizontally at most 0.10 m/s. The test follows the same low vertex across each frame pair so an ankle moving over a planted toe still counts. Results are equal-weight means across the tested runs and both mesh levels. Only the straight walk excludes its first half second of acceleration.

| Route | Before | After |
| --- | ---: | ---: |
| Straight walk | 1.04% | 100.00% |
| Sudden stop, pivot, restart and corner | 24.26% | 96.32% |
| Gallery crossing and reversal | 46.44% | 97.02% |
| Café pickup and return | 9.37% | 95.59% |

Both shoes were more than 20 mm above the floor in 33.70% of straight-walk frames before the change and zero afterward. Across all four 60 Hz routes, the lowest sole went from −32.76 to +38.76 mm before the change to −6.04 to +6.32 mm afterward.

## Test coverage

- Blender reimported all 12 bodies. Seven adults and two teens exercised ordinary movement. Ava and Lucas walked only in the stress test. Isla's supine position was checked separately and her rig never walks.
- The fixture ran the production walker, joint mapper and gait with five legacy drivers and direct gallery poses. Speeds ranged from 0.79 to 1.57 m/s. It tested the gallery visitor with a simulated viewer ahead and behind, a short crossing, and a prolonged block that forced reversal.
- The café run used the original `CafeNeutral` clip, timed errand, unobstructed counter route, 1.16 m/s approach, 1.10 s pickup and 1.18 m/s return. Recorded root position, facing, distance, collection timing, hips, spine, chest, hands and assessment point matched exactly. The carry point, seated bypass, emergency handoff, idle stop and a 9 m jump also passed.
- The replay checked 614,592 frame and mesh-level combinations at 12, 24, 30, 60, 90 and 120 Hz plus mirrored 60 Hz. The sampled lower 34 mm sole hulls stayed separate and at least one sole stayed within 6.4 mm of the route plane. The closest hull gap was 0.14 mm. This does not establish clearance for trousers, uneven terrain or every possible turn. Abrupt sideways movement can briefly slide a shoe when keeping a fixed point would stretch the leg.
- At 60 Hz, 260 winter contacts matched the boot centres within 5.58 mm and lengths within 2.66 mm. `TryFootfall` is readable after actor update order 420 for that frame alone. It reports a serial, world centre, forward direction, side and length in metres. Pausing, standing turns and the last settling shuffle produce no prints.
- Two warmed 12,000-update C# runs measured 10.78 and 11.60 µs per moving actor with zero incremental managed allocations. These are fixture timings. Unity and headset profiling remain open.

## Footstep sound

Previously only witnesses requested footsteps, each time the walker covered 39% of its height. On straight 60 Hz walks, 315 of 551 simulated distance ticks fell more than 100 ms from a landing. The comparison excludes the ends of each walk, where no pair of landings brackets the tick.

Now all fitted walkers, including both people running errands, use the same contact in `PulseCastActor.Gait`. A heel can touch before a boot has settled flat enough to leave a snow print. A sharp turn can put the toe down first. In the 12 Hz turn test the contact could be 169 mm from the ankle, so the source moves to the heel or toe according to the rolling shoe profile. `ScenarioRoutine.SoundStep` sends the existing mono cue through the room mixer. Distance remains the fallback for witnesses without a fitted rig.

The [dense replay](../../../scripts/GaitStudy/footstep.py) tested 7,378 step requests against both mesh levels. The landing shoe was within 5.7 mm of the floor and the projected sound position within 58.2 mm horizontally of its lowest sampled vertex. No cue was requested for the gallery, a seated or withdrawn pose, a stationary pivot, a warp, a suspended room, or a source at 8 m. The fallback check exercised a mounted witness and then the same walker on the original rig. The mixer may drop simultaneous footsteps to protect speech and care sounds. These measurements cover requests before playback. They cannot measure speaker latency.

For a live check, follow a Switchback customer and a nearby witness. Capture a step at floor level with **Venue sound → Touch** selected in the Inspector. Check that the source follows the landing and listen for any double hit. Repeat after pausing, at a stationary turn and beside the North Ridge tracks.

## Reproduce

Run sequentially from the repository root. The first command uses the practice QA .NET 8 setup. The others use Python 3.13 with bpy 5.3.1, NumPy and SciPy. Rendering also uses FFmpeg with drawtext and the fonts configured by `scripts/NeutralFit/panel.py`. Set `PULSE_FFMPEG` and `PULSE_FONTS` if needed.

```sh
python3 -B scripts/GaitStudy/check.py
tmp/places-py/bin/python -B scripts/GaitStudy/reimport.py --steps
tmp/places-py/bin/python -B scripts/GaitStudy/reimport.py
tmp/places-py/bin/python -B scripts/GaitStudy/reimport.py --dense --render
```

The short contact export writes `tmp/gait-study/steps.tsv`. The normal replay checks the calibrated heel, toe and boot profiles, then runs 60 Hz. The last command adds the other rates and mirrored run and rebuilds this page's comparison.

**Unity checkpoint.** In Play mode, select the moving café lead under the object ending in `| animated cast`. Expand `Hips → Thigh_L → Shin_L → Foot_L` and its right counterpart. In a side-on Scene view at floor height, pause at heel strike and step to the counter pickup. Capture the planted sole, the second foot swinging and the hand on the item. Check a gallery reversal and a North Ridge stop in Game view. Confirm the clinical pose takes over without a lingering foot pin.
