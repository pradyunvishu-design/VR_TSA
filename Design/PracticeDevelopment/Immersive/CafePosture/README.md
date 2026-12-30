# Switchback Coffee · A hand at the ribs

[Compare three patients before and after the change](Reaction.jpg). Each column uses the same clip frame, patient, face settings, light and guided assessment lens. These are centre crops of Blender FBX reimports. The colour reaction approximates the project shader. The stills omit room art, witnesses and UI.

The first reach already reads clearly. During the repeating breathing animation, both hands used to hover low and nearly mirror each other. The guided view hides some of the distance. A player walking alongside the customer could see up to 81 mm between a hand and the shirt.

The café lead now settles one hand against the upper ribs. The other hand keeps its original gesture. The neck and centre of the chest stay visible. The existing concern, jaw, lip swelling, rash, spoken replies and breathing continue independently.

## What changed

After general arm clearance and before treatment sockets update, `PulseCastActor.Cafe.cs` fits the `Hand_L` chain to the moving chest frame. It blends in over 0.46 seconds of the distress clip clock. The initial reach stays intact. A treatment hold freezes the pose clock and a loop boundary does not restart the movement. The correction eases away over the first 0.40 seconds of relief.

The fit is limited to the seven adults in their everyday outfits. Evelyn’s jacket needs a wider elbow. Ethan and Marcus start their longer reaches a little lower to keep the chest visible from a seated angle. Missing markers, unsupported outfits and unrecognised names keep the existing animation. No source FBX, medical state, scoring, patient timing or equipment was changed.

## Fit checks

The table gives the range of the closest sampled exposed hand vertex to the animated torso triangles, in millimetres. It combines both mesh levels across the sustained loop. The small allowance prevents fingers from cutting into fabric as the model changes detail.

| Customer | Before | Fitted |
|---|---:|---:|
| Amara | 19.4–54.9 | 3.4–5.1 |
| Daniel | 48.1–81.4 | 3.0–4.8 |
| Ethan | 45.7–81.3 | 3.1–3.9 |
| Evelyn | 0.0–28.1 | 5.6–6.8 |
| Marcus | 55.3–80.5 | 3.8–4.6 |
| Olivia | 30.2–65.1 | 3.9–4.4 |
| Sofia | 13.4–46.7 | 3.8–4.7 |

The 60 Hz check replayed 3,780 poses in both coordinate orientations and evaluated 6,846 mesh poses. Neither distal sleeve nor hand crossed the torso or opposite forearm. The moving arm stayed at least 106 mm above the waist kit in the pouch frame and 520 mm from the thigh target. All 383,376 face and chest rays from seven player views and 21 additional approaches cleared the fitted arm. The pull tab and device seat remained visible from the pouch camera.

A second sweep at 120 Hz included a third clip speed and checked 17,976 mesh poses. All 1,006,656 face and chest rays cleared the arm. No sleeve, hand or kit intersections appeared during entry, breathing or release. The largest sampled joint or marker step fell from 20.3 mm or less at 60 Hz to 10.2 mm at 120 Hz, including the 1.35× clip rate.

The managed transform fixture took about 6–7 microseconds per active solve, with zero managed allocations in 20,000 warmed calls per adult. Native Unity, skinning, rendering and headset timing still need profiling.

## Reproduce

From the repository root, use the Python environment for the cast probes with Blender Python 5.3.1, NumPy and SciPy. The fixture also uses the .NET SDK from the pinned Unity installation. Rendering the comparison uses FFmpeg and the same fonts as the other pose studies.

```sh
python3 -B scripts/CafePosture/check.py
python3 -B scripts/CafePosture/reimport.py
python3 -B scripts/CafePosture/reimport.py --dense --render
```

The first command compiles the isolated C# fixture. The reimport commands execute the production arm solve on the imported joints, then apply those measured transforms to both skinned bodies. Tests include the 0.16-second clip mix, loop seam, a held pose, releases from four points in a breath, inactive cases and missing references. The denser run adds an intermediate speed and samples at 120 Hz.

For a Unity checkpoint, use guided café seed 41, select Amara’s animated cast in the Hierarchy and frame the upper body in the Game view before opening the pouch. Check the reach, repeated breath and release from the side too. The offline checks cannot verify Unity’s final clip interpolation, room occlusion or tracked input.
