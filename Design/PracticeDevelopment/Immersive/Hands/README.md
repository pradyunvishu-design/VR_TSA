# Responder gloves · practice prototype

These are **Blender Cycles renders of the exported FBX files**. They document the hand models, poses and prop fits. Unity import, headset tracking and in-game appearance still need an Editor and a device check.

![Right hand with the trainer, left hand with the simulated call phone, pressure dressing and bottle.](Equipment.jpg)

The trainer points along controller +Z. Both ends remain clear of the holding hand. The phone faces the user, with the thumb beside its screen. The pressure dressing sits against a broad palm.

![Neutral, palm, point, pinch, fist and intermediate curled hand, left to right by row.](Poses.jpg)

The palm, finger webs, thumb pads, rolled glove lip and dark cuff share one continuous mesh. A midway curl keeps the index finger from folding into itself when moving between a point and a fist.

![Folded strap, insulated case handle, observation pad and dry dressing.](Carry.jpg)

## Integration

1. Call `ResponderHand.Mount(grip, left)` once per tracked controller under a metre-scale rig. Keep the existing fallback if the result is null or `!hand.Valid`. `ResponderHand.ValidatePack(out string issue)` checks both resources without spawning objects.
2. Pass `hand.Pose(gripAmount, triggerAmount, actionId, pointing, dt)` after tracking. Use normalized amounts and seconds. Pass the held item ID, a gesture ID or null. Empty hands point when requested. Otherwise the stronger control closes a grip or a trigger pinch. The first held frame seats the glove directly on the equipment. Free changes and release are blended.
3. Parent a held FieldKit item to `hand.ToolAnchor` at local zero and identity, with the original scale. Call `FieldInstrument.SetHeld(true)`. Remove any earlier grab offset. The anchor stays 52 mm forward of the grip. Detach the item before clearing its ID. The hand script never reparents equipment itself.
4. Use `Palm.position` for the heel and `Palm.forward` for its outward normal. `Pinch.position` follows the thumb and index contact midpoint. The controller retains its own ray. Bare gestures are `press` or `rub` for palm down, `backblows` for a forward palm, `fist` or `thrusts` for a closed hand, and `pinch` or `loosen` for opposing fingertips. Suppress any legacy duplicate glove prop while using these gestures.

Equipment IDs are `epinephrine`, `water`, `call`, `monitor`, `pressure`, `protect`, `tourniquet`, `preserve`, `safety` and `shelter`. They describe visual fits only. Hand art never gates care, validates placement, moves a controller, polls input, generates collisions or scores actions.

## Checks and limits

- Each side has one closed 9,738-vertex FBX mesh with 19,472 triangles, a neutral shape, ten blend shapes and 57 calibration markers. Both share a 1024² texture and the existing FieldKit shader. The adapter uses one skinned renderer, one material, no shadow casting and at most two active keys per hand. Actual GPU draws and frame time need profiling.
- Both hands cleared the ten FieldKit assemblies in offline triangle checks. Across the injector’s permitted 93–100% closing blend the holding glove stays within approximately −58.0 to +42.9 mm along the barrel. The cap ends at −59.9 mm and the guard starts at +44.8 mm. Both travel away from that interval. This clearance assumes a correctly mounted, unscaled item. A separately tracked free hand can still cross the device.
- Roslyn compiled the adapter against installed Unity 6000.5.10f1 assemblies for Mac, Windows, Android/Quest and Editor symbols. A temporary .NET harness exercised the pose logic with 40,000 interrupted or invalid inputs using stand-ins for rendering and transforms. It checked bounded weights, pose selection and contact interpolation.
- The packed Blender file reopened with both hands neutral and its texture embedded. The asset path checker found no local profile paths. This is original AI-assisted practice artwork authored with the scripts in `scripts/HandArt`. The props and shader come from this project's [FieldKit](../FieldKit/). No outside hand models, textures, motion clips or paid assets were used. No competition or clinical approval is implied.

## Reproduce

Use the repository root and a Python environment with the Blender module, NumPy, SciPy and Pillow. Tested with bpy 5.3.1, NumPy 2.6.0, SciPy 1.18.1 and Pillow 13.0.0. Unity requires none of these packages at runtime.

```sh
python -B scripts/HandArt/check.py --steps 48
python -B scripts/HandArt/build.py --preview
python -B scripts/HandArt/preview.py Equipment Poses Carry
```

The first command checks the Unity asset files directly, sampling 962 hand shapes including intermediates. The remaining commands write drafts in ignored `tmp/hand-art`. To update the masters intentionally, run `build.py` without `--preview`, rerun the checks, then add `--full` to the preview command. The builder regenerates both FBXs, the texture and `scripts/HandArt/ResponderHands.blend` from the Python source. Keep separate copies of manual Blender edits.

**Editor checkpoint** — In Play mode, frame both tracked grips in the Scene view. Expand each responder in Hierarchy and select **Hand frame → Glove**. Capture the Skinned Mesh Renderer blend weights while pointing and holding the trainer. In Game view, check both hands with the phone, trainer cap on and off, guard extended and case handle. Verify labels, clear fingertips, alignment, release, tracking loss, stereo visibility and the fallback. Check the Frame Debugger on the target device before reporting draw counts.
