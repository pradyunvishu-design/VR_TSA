# North Ridge winter layers

30 December 2026 · PULSE practice build · Offline review

[Compare Amara’s wrap and Marcus’s gauze](WinterLayers.jpg). Each pair shows the same Blender reimport, camera, pose and lighting at frame 35 of TrailDistress. The original folded wrap cut through the sleeve. The patient’s fingers also passed through the gauze packet.

On desktop, the [cast profile](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Cast/PulseCastActor.Trail.cs) positions the wrap at the upper shoulder and lets the gauze follow the fingertips. The [presentation path](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Trail.cs) clears the raised hand on approach and withdrawal. The desktop tuck starts within 1.32 m for the folded wrap and 1.08 m for the gauze. The pack turns to expose its edges and takes a wider path around the sleeve when viewed from the side. Scoring sites, treatment steps, fitted layers and tracked grips stay unchanged.

## Offline checks

- The [geometry study](../../../../scripts/TrailGrip/reimport.py) reimported all seven adult rigs, both detail levels, winter outfits, treatment layers and held meshes. In 854 wrap and 1,498 gauze placements, intersecting poses fell from **2,352 to zero**. Moving the packs inward by at most 7 mm reached a surface in every pose.
- At frame 35, 672 approaches and returns produced **29,736 samples with zero intersections**. The managed fixture drove the near meshes at 30 and 90 Hz, from straight ahead and 45° on either side, over distances of 0.80–1.40 m and eye heights of 1.20 and 1.65 m. The test released the wrap early to keep it visible.
- The [desktop visibility revision](../RestView/README.md) also covers an expanded sweep for the bulky wrap, including the original endpoint angles and new 60° side views. There were zero mesh overlaps in the additional 53,508 samples across 1,176 round trips. All sampled vertices remained at least 60.8 mm in front of the lens, beyond the 50 mm near plane. These are static camera and moving equipment tests. A large aiming label can still cover part of the folded wrap.
- A separate 30 Hz stress check kept the packs visible through entire moving clips. The previous update’s placement cleared all 2,352 subsequent poses. During rapid hand movement in TrailShelter the pack briefly trailed its fitted position by up to 25.02 mm.
- [196 managed sequences](../../../../scripts/TrailGrip/LayerChecks.cs) covered both modes at seven rates from 15 to 144 Hz. The largest stationary error at each step was 0.51 mm. Checks also covered wrong sites, interruption, tracked transforms and unsupported actors.

## Reproduce and capture

Use Python 3.13 with the [cast dependencies](../../../../scripts/CastPipeline/requirements.txt), the project’s .NET 8 test prerequisites and FFmpeg with drawtext. Run from the repository root.

```sh
python -B scripts/TrailGrip/check.py
python -B scripts/TrailGrip/reimport.py --wide
python -B scripts/TrailGrip/proof.py
```

**Unity capture still needed.** In Trail_Frostbite Play Mode, capture Game view with the selected wrap in the Hierarchy just before transfer. Then pause at Separated and show the gauze and fingers. Check fast camera turns, close approaches, animation blends and physical grips in the headset. Offline tests use fixed cameras and managed transform doubles.
