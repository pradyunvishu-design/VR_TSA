# PULSE cast joints and sockets

Measured on a clean Blender reimport of the Amara FBX. Coordinates are in metres in the armature rest frame. The other standing actors retain the same hierarchy and joint axes with positions fitted to their own bodies. The seven unweighted targets carry positions only. The 17 deforming joints exclude the root.

## Orientation

- Standing source geometry faces Blender −Y with +Z up. The inherited animation convention assigns _L to −X and _R to +X. Use these names consistently when mapping the original clips.
- Deduce the world-facing direction from Head toward AssessmentTarget projected onto the plane normal to character up. The shoulder direction goes from UpperArm_L toward UpperArm_R. This stays valid after FBX axis conversion, placement and yaw.
- GazeLeft moves the eyes toward the side marked _L. GazeRight moves them toward _R. Unity blendshape weights range from 0 to 100. Default weights are zero.
- For hand poses, aim Hand_R toward GripTarget_R or Hand_L toward ColdHandTarget. These named child vectors follow the mesh fingers even where the preserved practice bone axes differ from the visible limb.
- Isla has an independent supine rest pose. In Blender her head lies toward +Y with her face toward +Z. Use Head minus Hips projected onto the mattress plane for her longitudinal direction. Keep her out of standing, walking and patient logic.

## Joint centres and local axes

The parent offset is in the parent bone’s coordinate frame. Each local axis column is the corresponding unit direction expressed in armature space. The coordinates describe the Blender reimport. Unity import and hardware tracking still need an Editor test.

| Joint | Parent | Rest XYZ | Parent offset XYZ | Local +X | Local +Y | Local +Z |
| --- | --- | --- | --- | --- | --- | --- |
| Root | — | 0.000, 0.000, 0.000 | 0.000, 0.000, 0.000 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| Hips | Root | 0.000, -0.016, 0.893 | 0.000, 0.893, 0.016 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| Spine | Hips | 0.000, -0.021, 1.024 | 0.000, 0.131, 0.005 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| Chest | Spine | 0.000, -0.022, 1.190 | 0.000, 0.166, 0.002 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| Neck | Chest | 0.000, -0.027, 1.420 | 0.000, 0.230, 0.004 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| Head | Neck | 0.000, -0.027, 1.540 | 0.000, 0.121, 0.000 | 1.000, 0.000, 0.000 | 0.000, 0.000, 1.000 | 0.000, -1.000, 0.000 |
| AssessmentTarget | Head | 0.000, -0.173, 1.578 | 0.000, 0.038, 0.146 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| UpperArm_L | Chest | -0.183, -0.026, 1.387 | -0.183, 0.197, 0.004 | 0.892, 0.326, -0.312 | -0.326, -0.012, -0.945 | -0.312, 0.945, 0.095 |
| Forearm_L | UpperArm_L | -0.241, -0.004, 1.122 | 0.038, 0.269, 0.014 | 0.918, 0.267, -0.292 | -0.267, -0.126, -0.955 | -0.292, 0.955, -0.044 |
| Hand_L | Forearm_L | -0.250, -0.037, 0.887 | 0.052, 0.231, -0.018 | 0.834, 0.388, -0.394 | -0.388, -0.097, -0.917 | -0.394, 0.917, 0.070 |
| ColdHandTarget | Hand_L | -0.215, -0.052, 0.777 | 0.066, 0.090, -0.035 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| UpperArm_R | Chest | 0.183, -0.025, 1.387 | 0.183, 0.197, 0.002 | 0.892, -0.326, 0.312 | 0.326, -0.012, -0.945 | 0.312, 0.945, 0.095 |
| Forearm_R | UpperArm_R | 0.235, -0.034, 1.128 | -0.031, 0.262, -0.018 | 0.918, -0.267, 0.292 | 0.267, -0.126, -0.955 | 0.292, 0.955, -0.044 |
| Hand_R | Forearm_R | 0.239, -0.095, 0.898 | -0.047, 0.228, -0.047 | 0.834, -0.388, 0.394 | 0.388, -0.097, -0.917 | 0.394, 0.917, 0.070 |
| GripTarget_R | Hand_R | 0.209, -0.101, 0.798 | -0.063, 0.081, -0.024 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| WoundTarget | Forearm_R | 0.255, -0.135, 1.073 | 0.029, 0.071, -0.088 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| UpperArmTarget | UpperArm_R | 0.230, -0.104, 1.257 | 0.027, 0.139, -0.073 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| ClothingTarget | Chest | 0.000, -0.164, 1.209 | 0.000, 0.019, 0.142 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |
| Thigh_L | Hips | -0.085, -0.016, 0.893 | -0.085, 0.000, 0.000 | 1.000, 0.011, -0.011 | -0.011, 0.000, -1.000 | -0.011, 1.000, 0.000 |
| Shin_L | Thigh_L | -0.111, -0.065, 0.485 | -0.022, 0.408, -0.049 | 1.000, 0.005, -0.005 | -0.005, 0.000, -1.000 | -0.005, 1.000, 0.000 |
| Foot_L | Shin_L | -0.118, -0.046, 0.095 | -0.005, 0.390, 0.019 | 1.000, 0.000, 0.000 | 0.000, -0.935, -0.355 | 0.000, 0.355, -0.935 |
| Thigh_R | Hips | 0.085, -0.016, 0.893 | 0.085, 0.000, 0.000 | 1.000, -0.011, 0.011 | 0.011, 0.000, -1.000 | 0.011, 1.000, 0.000 |
| Shin_R | Thigh_R | 0.115, -0.050, 0.485 | 0.027, 0.408, -0.034 | 1.000, -0.005, 0.005 | 0.005, 0.000, -1.000 | 0.005, 1.000, 0.000 |
| Foot_R | Shin_R | 0.123, -0.020, 0.095 | 0.005, 0.390, 0.030 | 1.000, 0.000, 0.000 | 0.000, -0.935, -0.355 | 0.000, 0.355, -0.935 |
| ThighTarget | Thigh_R | 0.121, -0.124, 0.689 | 0.035, 0.204, -0.108 | -1.000, 0.000, 0.000 | 0.000, -1.000, 0.000 | 0.000, 0.000, 1.000 |

## Runtime use

| Socket | Parent | Intended use |
| --- | --- | --- |
| AssessmentTarget | Head | Face and assessment, including gaze reference |
| ThighTarget | Thigh_R | Fallback location for the simulated auto-injector. The fitted runtime interaction uses the outer thigh midpoint. |
| WoundTarget | Forearm_R | Reference for the covered right forearm. Use the centre of the dressing when it is present. |
| UpperArmTarget | UpperArm_R | Right upper arm treatment location |
| ClothingTarget | Chest | Upper body clothing reference |
| ColdHandTarget | Hand_L | Left fingers, cold exposure cue and left palm orientation |
| GripTarget_R | Hand_R | Right palm orientation for reach and prop alignment |

Unity UV0 contains the atlas. UV2 uses TEXCOORD1.x for right forearm distance, starting at the elbow and reaching one at the wrist. Clinical masking clips values greater than 0.24 inside a capped dressing. UV2.y is a feathered left fingertip tint. Both channels are zero for the five minors. No open wound geometry is present.

Body UV3 uses TEXCOORD2.x to hide sections under Work and TEXCOORD2.y for Cold. Values above 0.5 are covered. Activate only the channel belonging to a successfully mounted outfit. Leave both switches off for Cafe, everyday clothes, missing assets and the infant. The separate outfit mesh needs only UV0 and UV2.

The visible head and hands follow the retargeted rig. Raw legacy distress clips can move wrists through the larger torsos. The arm pass in review.py tests proportion-adjusted reach after the source clip. Recheck the blend-in and blend-out in Unity, including finger contact, clothing and the treatment sockets.
