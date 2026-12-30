# First contact geometry

Offline practice checks • 30 December 2026 • Unity and headset review pending

Run [the probe](../../../../scripts/FirstContact/check.py) from the repository root in a separate Python 3.13 process with the [cast pipeline packages](../../../../scripts/CastPipeline/requirements.txt). It reads the committed scenes, C# positions and FBXs. It resets the background Blender scene between actors and keeps the samples in memory.

```sh
tmp/cast-env/bin/python -B scripts/FirstContact/check.py
```

## Relay Hall cart

The second west mark moved 70 cm along +Z, from (−4.40, −1.65) to (−4.40, −0.95) metres in floor X,Z. The old position left 0.675 m to the worktop edge. The new one leaves 1.375 m.

The probe reimports all seven adult LOD0 bodies with the scene’s animation source, a 180° yaw and planted legs. It samples the 78° supported bend from `PositionDiner` with the project’s arm and hand adjustments. At `ThroatGrasp` frame 26, four actors intersected the old worktop. The other three came within 6–16 mm. At the new mark, no sampled vertex intersects either cart box. The closest vertex at that pose is 479 mm away.

Across **196 samples** the narrowest vertex clearance was 470 mm. All mesh vertices remained at least 447 mm in front of the cart’s leading plane. Each adult contributes four clip frames, five bend fractions per frame, and both reaction extremes at full bend. The program fails on overlap or loss of front separation.

## Seeing someone up close

We aimed at each fitted `AssessmentTarget` across five rooms. The probe compares the old 1.20 m torso point with allowing the fitted head, chest or torso. It uses the serialized 70° vertical field of view, eye heights 1.20, 1.60 and 1.65 m, and frontal separations 0.60, 0.80 and 1.20 m. The set includes the desktop camera and two example heights.

| Geometry tested | Fixed point missed | All three points missed |
| --- | ---: | ---: |
| 1.20 m eye at 0.60 m | 28/35 | 0/35 |
| 1.60 m eye at 0.60 m | 9/35 | 0/35 |
| All sampled combinations | 58/315 | 0/315 |

## Verify in Unity

Frame the west worktop from the side in Scene view with colliders visible. Check all seven adults through onset, looping distress, full support and release. Include moving hands, carried kit and the helper. Test direct and assisted controls. In Game view and both headset eyes, check that an unobstructed face can be observed from seated and standing positions. Move behind a wall and confirm only saved observations remain.

The numerical check covers sampled geometry and vertical projection. Clip blending, live gaze, equipment, occlusion, horizontal field of view, near clipping, tracking, controller reach and clinical technique still need separate review. These distances describe this layout only.
