# Switchback Coffee trainer activation

30 December 2026 · PULSE practice build · Offline review

[Compare the first click from two angles](TrainerClick.jpg). The first row uses the guided camera. The second shows those same instants from the front. Both sides start at the current desktop grip with Amara on frame 35 of CafeDistress. These are Blender reimports of the project FBXs.

The former desktop interaction started the sound and timer on the first press. At 60 Hz the orange tip was still **369 mm from the fitted target** with the final narrow-lens carry height. The [updated controller](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Injector.cs) moves the trainer around the leg over an 80 ms approach. The first update that seats the tip starts the click and the full three-second hold. The tip follows the moving seam.

Releasing before contact cancels the reach. Interrupting it requires a fresh press. After activation, an early release or a switch to another site still spends the simulated device and logs the error. The physical controller paths, [thigh profile](../ClinicalFit/README.md), treatment rules and rehearsal durations are unchanged.

## Evidence

- [588 desktop paths](../../../../scripts/CafeContact/reimport.py) covered seven adults, twelve rates from 10 to 144 Hz, the guided camera and six additional viewpoints. Each path used the FBX tip and hip markers. Across 2,401 travel samples the trainer cleared the body, belt and open pouch. At every click the orange guard alone met the clothing on both mesh levels.
- [24 managed tests](../../../../scripts/CafeContact/ContactChecks.cs) moved and rotated the target, interrupted the approach and checked the consequences of switching sites. The full care fixture passed 288 scripted runs, including 144 with the recording camera, at fixed and uneven rates. The desktop hold checks reject credit even one frame before three seconds.
- The comparison replays the former first interpolation step from the same grip used by the current run. It measures emitted sound events. Actual speaker latency, animated skinning between frames and controller tracking need a live check.

## Reproduce and capture

Use Python 3.13 with the [cast dependencies](../../../../scripts/CastPipeline/requirements.txt), the project’s .NET 8 test prerequisites and FFmpeg with drawtext. Run from the repository root.

```sh
python -B scripts/CafeContact/check.py
python -B scripts/CafeContact/reimport.py --render
```

**Unity capture still needed.** In Cafe_Anaphylaxis Play Mode, pause at the guided activation sound. Show the Game view beside a front Scene view with the selected trainer and right thigh visible. Record the subsequent hold, lift and guard check. Repeat manually with desktop and tracked controls.
