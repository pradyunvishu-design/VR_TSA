# Review studio authoring

The Unity project reads the finished models and material under `Assets/Practice/Resources/ReviewStudio`. Blender and the offline tools are only needed to inspect or modify the artwork. [The integration and check record](../../Design/PracticeDevelopment/Immersive/ReviewStudio/README.md) gives the exact mounting coordinates.

## Reproduce the pack

Run from the repository root. The tested local Python 3.13 environment has `bpy` 5.3.1, NumPy 2.6.0, SciPy 1.18.1, Pillow 13.0.0, PyYAML 6.0.5 and Embreex 4.4.0.post1. Restore the three fonts from the [existing gallery pipeline](../GalleryArt/README.md) under `tmp/places-out/font` for a rebuild or geometric comparison. The [shared print utility](../Places/printwork.py) verifies the cached files against pinned hashes. No download runs here.

```sh
python -B scripts/ReviewStudio/check_studio.py
python -B scripts/ReviewStudio/readability.py
python -B scripts/ReviewStudio/build_studio.py --proof Standing Seated Approach
python -B scripts/ReviewStudio/check_studio.py --scratch
```

The first two commands inspect the installed pack. The third constructs the room, tests the display paths, bakes the surface colors and light charts and checks the newly exported FBXs. Generated files stay in `tmp/review-studio`. The last command reopens the scratch FBXs. Compare the printed signatures to check reproducibility. The fingerprint covers the imported positions, vertex indices, quantized color data, both UV sets, group names and decoded texture pixels. It excludes container metadata such as export timestamps.

For quicker iterations, `build_studio.py --draft --proof Reading Daylight` uses fewer lighting samples. To install a reviewed full bake, run `python -B scripts/ReviewStudio/build_studio.py --install`. The installer leaves existing GUIDs in place. It does not write to shared resources or Unity scenes. The flag cannot be combined with `--draft`.

## Blender proof

These commands reimport the installed FBXs into Blender without loading the modeling sources or external fonts. The first writes eight stamped views under `tmp/review-studio`. The second intentionally refreshes the single developer document image.

```sh
python -B scripts/ReviewStudio/blender_proof.py --samples 24 --width 1536 Standing Seated Approach Reading Daylight Entrance Turn Up
python -B scripts/ReviewStudio/blender_proof.py --samples 24 --width 1536 --document Approach
```

Add `--scratch` to the first command to inspect the newly baked pair instead. Cycles reconstructs the diffuse part of the shared venue material, using the reimported vertex colors and UVs. The optional CPU ray previews from `build_studio.py --proof` also estimate view-dependent reflections. Neither path runs the dashboard, player or Unity lighting.

## Editing guide

- `studio.py` contains the independent coordinate frame, camera views, expected mesh groups and adjustable screen dimensions. Keep these synchronized with the runtime constants.
- `interior_studio.py`, `atrium.py` and `seating.py` define the shell, enclosed courtyard, window, furniture and rear door. `prints.py` draws the mountain illustration and printing plates.
- `instrument.py` builds the fixed acoustic wall and movable display. Keep the display face at local z 0, normal −Z. Keep the rails behind the entire housing throughout its vertical motion.
- `check_studio.py` tests the clear volume and control rays with the existing gallery intersection tools. It checks FBX scale and orientation, materials, metadata, duplicate IDs and texture settings.
- `readability.py` exercises the bare screen, raised letters and nearby backing at several effective resolutions and display transfers. The optional `--codec` check requires the [test-only codecs](../../Design/PracticeDevelopment/Immersive/Places/RenderBudget.md) on the local Python path. These tools are absent from the Unity package.
