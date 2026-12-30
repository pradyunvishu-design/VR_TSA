# PULSE · Looking at a companion

[Compare the poses in three rooms](Companions.jpg)

At the current family positions, Marcus and Lucas differ in eye height by about 70 cm. The same head motion that works for two adults left Marcus looking over Lucas. The taller visitor now inclines the neck slightly while the shorter visitor looks up. The existing nods and glances still play over the movement.

## What changed

- A partial hook in `PulseCastActor.Express` applies `PulseCastActor.Companions.cs` immediately after the ordinary head turn. It adds only the missing tilt, with the combined target clamped to 28° in either direction.
- The extra movement is limited to the standing adult and child during an active exchange with each other in Switchback Coffee, Relay Hall and North Ridge. It releases when focus changes, an emergency starts, the activity ends or reduced motion is enabled.
- The existing cast update throttle still applies. Each actor holds one additional float. An active companion checks the current partner and applies at most one extra neck rotation. The change adds no new scene objects, audio, assets or frame allocations.

## How to read the panel

The top row compares café visit 206 at the same frame with the partial omitted and included. Below, Relay Hall visit 188 shows both standing guests next to Isla in the existing bassinet. North Ridge visit 190 shows the same movement with winter collars.

The panels are **offline Blender FBX reimports**. They use the real venue, clothing, measured bones, cast assignments, starting positions and source arm gestures. The managed fixture triggers two 2.2-second turns to compare the movement. The offline renderer approximates shading and excludes the surrounding crowd. These frames do not show live audio, the random conversation schedule, Unity rendering or headset tracking.

## Verification

Seven adults paired with Ava and Lucas yield 14 combinations per room and 42 total. Each controlled exchange runs for 315 frames at 60 Hz. The angular check compares the vertical head direction with the line between the two eye regions. The rig’s moving eye vertices supply the eye centres. This measures alignment while allowing the eyes to glance sideways.

| Measure | Earlier pose | With companion adjustment |
|---|---:|---:|
| Median vertical miss | 11.51° | 1.67° |
| 95th percentile | 18.57° | 4.72° |
| Largest sampled miss | 22.87° | 7.63° |

- The angular check uses 1,008 samples per pass during the settled portions of both turns. The two horizontal import orientations agree to the reported precision. Recorded joint positions and rotations outside the neck, head and assessment marker remained identical.
- Each orientation passed 420 interruption checks covering voiced replies, silent nods, emergency onset, switching on reduced motion and cancelling a turn. The largest extra neck change was 2.33° per 60 Hz frame. After 400 ms of release, the largest residual tilt was 0.18°. The worker pair and guests starting with reduced motion retained their original neck motion.
- The geometry check sampled 8,064 individual poses across the two mesh levels and both import orientations. The minimum projected separation was 213 mm between companions and 464 mm from the pram and its occupant. The sampled meshes cleared the nearby furniture. The face patch cleared the upper garment and winter collar. The forearm and hand regions cleared the torso.
- The geometry checks omit the intended shared skin seams and overlapping hair ribbons. They do not certify individual finger contacts, live player movement or unsampled frames. All six existing seated, interruption and startle traces matched byte for byte with and without the new partial.

## Reproduce

Use the [parent Python environment](../README.md#reproduce), the existing managed fixture and FFmpeg with drawtext. Reports and intermediate frames stay under ignored `tmp/performance-study/companions`.

```sh
P=scripts/PerformanceStudy
python -B "$P/cast.py"
python -B "$P/Companions/trace_pair.py" --seats
python -B "$P/Companions/angles.py"
python -B "$P/Companions/contacts.py"
python -B "$P/Companions/proof.py"
```

## Unity checkpoint

In Play Mode, frame the companions from the side near the café bookcase. Expand the adult’s **Chest → Neck → Head** in the Hierarchy and leave the Scene view visible. Capture them looking at each other, then turn to address one of them. Confirm that the speaker looks toward the player and that the extra tilt releases at onset. Check the same interaction next to the pram in Relay Hall and at the snowy overlook with reduced motion enabled.
