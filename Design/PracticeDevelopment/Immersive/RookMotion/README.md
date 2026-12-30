# ROOK · silent training gestures

[Open the comparison at full size](RookMotion.jpg)

The first frame shows the team’s original `Characters/Rook.obj`. The remaining seven show the articulated FBX reimported in Blender, with poses sampled by the production C# code. All frames use the original `CharacterPalette.png` under the same studio lights. The panel shows the model, joint positions and eye shapes. Unity lighting, timing, controller rays and headset comfort still need a live review.

## What changed

- The original OBJ, prefab, scenes, palette and instructor portraits stay in place. The new `Resources/RookMotion/RookRig.fbx` binds each of the 66 existing mesh islands to one joint. Fourteen joints drive one skinned mesh with two eye shapes. The heart and center lamp keep their original mint swatches.
- `Scripts/RookMotion/RookPose.cs` samples a small hover, blink, heartbeat, nod, explanation, corrective shake, celebration and directional point. The hover travels up to 8 mm either side of rest. The celebration adds up to 22 mm before settling. The arm follows a moving object when given a transform. It stops short of the shell for targets directly overhead or behind the body.
- `Scripts/RookMotion/RookMotion.cs` binds the live carrier and applies the pose. `Resources/RookMotion/RookCeramic.shader` adds a soft ceramic highlight and a local pulse on the two green swatches. The existing material is the fallback. This component has no audio, speech, input, UI or camera movement.

## Integration

Use the existing `PracticeAudio.robot` transform. In Training, call `RookMotion.Mount(audio.robot)` once after `PracticeAudio.Awake` has hidden the carrier. The caller owns carrier placement and activation. Keep it inactive throughout Certification. Repeated mounts return the same ready component. A failed mount returns null and preserves the original renderer.

The pivot is at the center of the 0.56 m model. At rest it faces local **−Z** through the lamp with **+Y** up. For a standing learner, orient the carrier’s positive Z away from the eyes. Nesting is supported under translated, rotated, positive uniform scales. Avoid reflected or nonuniform parents.

| Call or property | Effect |
| --- | --- |
| `Cue(RookGesture.Attend, 1.5f)` | Acknowledge a change of focus once. The same API accepts `Explain`, `Correct`, `Celebrate` and `Idle`. |
| `PointAt(subject, 3f)` | Follow a live transform, or use a world-space `Vector3` for a fixed target. A missing target ends the point. Arm selection has a dead band at the centerline. |
| `ReducedMotion = true` | Use static cues and remove hover, blink, shake, heartbeat and bounce. A tracked target can still change direction. |
| `Paused = true` | Freeze the pose and timers. Cues otherwise use unscaled time. |
| `ResetPose()` | Clear the target and return to neutral before a new case. |
| `IsReady`, `CurrentGesture` | Inspect the binding and cue state. |

Issue cues on events. Calling a cue every frame restarts its timer. Non-idle durations are limited to 0.35–30 seconds. Pointing requires `PointAt`. Disabling the component restores the original mesh visibility and the previous enabled states of the five named placeholder colliders. The parent remains under the instructor’s control.

## Offline checks

- Native Blender imports matched all 6,768 source positions, 13,217 unique triangles and their palette UVs. The source stores 13,283 face entries including 66 repeated triangles. Its original shell seams remain visible.
- The calibration test used 512 nested transform configurations both with the original markers and with a fallback calculated from the weighted feet and lamp. The arm checks included 20,030 targets, centerline crossings, high and low targets and interrupted gestures. The .NET sampler allocated zero managed bytes in 10,000 point and blend steps. This measurement excludes Unity transforms, rendering and skinning.
- The first pass put the free hand inside the torso during correction and explanation. The revised arm angles and tip limits leave at least 18.39 mm of clearance from the torso hull across the twelve Blender test poses. The short upper hinge pieces retain their original overlap at the joint. These samples cannot prove every moving target is clear.
- Both runtime files compiled against the installed Unity references for six target definitions. The ceramic shader passed 24 offline stage checks including stereo. No Unity Editor or headset ran for this review.

## Capture in Unity

In Play Mode, enter Training and expand **ROOK / medical training companion → ROOK | hover → ROOK | articulated shell** in the Hierarchy. During a point, include the target and ROOK in Game view and select **Shell** to show its Skinned Mesh Renderer. Capture a separate celebration with the smiling eye shape. Check that world interaction still reaches the object behind ROOK, that pausing freezes the cue, and that the carrier stays inactive in Certification.

## Reproducing the checks

Use the [cast pipeline environment](../../../../scripts/CastPipeline/README.md) with Python 3.13 and the pinned Blender package. The tests use the installed .NET SDK through `scripts/PracticeQA/compile.py`. Run from the repository root.

```sh
PY=tmp/cast-env/bin/python
"$PY" -B scripts/RookMotion/check_pose.py
"$PY" -B scripts/RookMotion/review.py --render --quality 16
"$PY" -B scripts/RookMotion/panel.py
```

The panel script uses FFmpeg with drawtext and local Arial fonts. Use `PULSE_FFMPEG` and `PULSE_FONTS` to override their paths. To regenerate the FBX deliberately, run `"$PY" -B scripts/RookMotion/build.py` before the checks. The converter pins the existing OBJ and palette hashes, retains existing Unity GUIDs and rejects absolute home paths in the export. A revised master needs its island map reviewed before conversion.
