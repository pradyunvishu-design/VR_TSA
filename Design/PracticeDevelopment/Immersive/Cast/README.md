# PULSE character handoff

**60 Blender review frames** show the actual exported practice FBXs after reimport, lit in a Cycles studio. This page contains 25 body views. The [wardrobe gallery](Wardrobe.md) contains 35 additional views. Screen Time prevented a Unity Editor run on this Mac. These frames document geometry, binding and pose checks only. The exact Editor captures still needed are listed below.

[Joint and socket map](BoneMap.md) · [Reimport results](Verification.md) · [Checked file hashes](SHA256SUMS) · [Rebuild instructions](../../../../scripts/CastPipeline/README.md)

## 1. Cast and proportions

The twelve supplied Blender characters retain their own clothing, proportions, facial features and hairstyles. The studio frames scale to fit each character separately. Use the measured heights in the [verification table](Verification.md) to compare stature. Adult actors can take patient roles. Younger characters stay in public areas as family members or guests.

| Amara | Olivia | Sofia | Evelyn |
| --- | --- | --- | --- |
| ![Amara](Frames/Amara-front.jpg) | ![Olivia](Frames/Olivia-front.jpg) | ![Sofia](Frames/Sofia-front.jpg) | ![Evelyn](Frames/Evelyn-front.jpg) |
| **Ethan** | **Marcus** | **Daniel** | **Maya** |
| ![Ethan](Frames/Ethan-front.jpg) | ![Marcus](Frames/Marcus-front.jpg) | ![Daniel](Frames/Daniel-front.jpg) | ![Maya](Frames/Maya-front.jpg) |
| **Noah** | **Ava** | **Lucas** | **Isla, overhead** |
| ![Noah](Frames/Noah-front.jpg) | ![Ava](Frames/Ava-front.jpg) | ![Lucas](Frames/Lucas-front.jpg) | ![Isla on her back](Frames/Isla-front.jpg) |

Isla keeps the original supine rest position in her own rig. Her reimported near mesh measures approximately 251 × 654 × 221 mm across, along and above the lying plane. The lowest vertex sits 18.6 mm above the source origin. In Blender the head lies toward +Y. In Unity align the hips-to-head direction with the length of the bassinet. Verify the booties, fingers and back of the head against the actual mattress.

## 2. Expressions

The near mesh has separate speech, blink, concern and two gaze channels. Adults also have a subtle lip-swelling channel. These comparisons use exactly the same FBX and texture. The runtime may blend channels at smaller weights.

| Rest | Blink | Speech, concern and gaze | Lip swelling |
| --- | --- | --- | --- |
| ![Neutral expression](Frames/Amara-face.jpg) | ![Closed eyelids](Frames/Amara-blink.jpg) | ![Speaking with a side glance](Frames/Amara-talk.jpg) | ![Lip swelling](Frames/Amara-swelling.jpg) |

## 3. Body motion and distance

Each FBX has two skinned mesh levels with a shared atlas. The far level omits facial shapes and reduces the maximum joint influences from four per vertex to two. The walk and sit checks use static joint poses to exercise the weighting around shoulders, hips and knees. They do not measure foot sliding, seat height or transitions.

| Far mesh | Walking pose | Seated pose | Hair and rear detail |
| --- | --- | --- | --- |
| ![Amara far mesh](Frames/Amara-far.jpg) | ![Noah stride](Frames/Noah-walk.jpg) | ![Maya seated](Frames/Maya-sit.jpg) | ![Maya braid](Frames/Maya-back.jpg) |

## 4. Existing emergency animation tracks

The practice FBXs supply the original motion tracks. Each frame uses the indicated take and frame number after transfer to the new body. The review applies the proportion-adjusted reach at full weight where needed. The workshop cover uses the same 18-sided profile as the runtime dressing. The source actors are hidden. Furniture, scene lighting, treatment props and event effects are outside this isolated check.

| Café · 35 | Dining · 26 | Loading floor · 24 | Workshop · 48 | Trail · 31 |
| --- | --- | --- | --- | --- |
| ![Amara CafeDistress](Frames/Amara-CafeDistress-35.jpg) | ![Daniel ThroatGrasp](Frames/Daniel-ThroatGrasp-26.jpg) | ![Ethan RoadPressure](Frames/Ethan-RoadPressure-24.jpg) | ![Evelyn WorkshopDistress](Frames/Evelyn-WorkshopDistress-48.jpg) | ![Sofia TrailDistress](Frames/Sofia-TrailDistress-31.jpg) |
| CafeDistress | ThroatGrasp | RoadPressure | WorkshopDistress | TrailDistress |

The Blender test evaluates 16,741 body poses across the cast at both detail levels. The smallest measured margin inside the test cuff is 3.5 mm on Evelyn. The test checks mesh bounds and the clipped sleeve edge. Finger contact, cloth intersections in extreme poses, motion transitions, lighting and performance still need hands-on review.

## 5. Unity documentation to capture

1. In **Project → Assets → Practice → Resources → PulseCast**, expand Amara and select the imported model. Capture the two mesh levels, the rig hierarchy and the model import options in the Inspector.
2. In Play Mode, select the character’s **Body_LOD0 → Skinned Mesh Renderer**. Capture the blendshape controls at rest and during a witness response. Confirm the distant renderer replaces the near one.
3. In **Scene** and **Game**, capture a moving guest, a seated guest and the supervised infant with the bassinet visible. Check height, shoe contact, chair clearance and lighting.
4. Capture each clinical pose in its actual room. For the workshop inspect the opaque dressing from above and below during onset, treatment and recovery. Check both hand targets, both mesh levels and the approach to the patient.
5. Record the headset, build, frame timing and visible actor count with the Unity Profiler. This pipeline has no headset timing data.

## Source and reuse record

- The supplied **Resting Cast 12, revision 2** archive contains packed Blender 5.3.1 masters and a `Credits.txt` handoff. Retain those credits and the text blocks inside the individual files with the original project records.
- The archive credits MakeHuman Community, Data Collection AB, Joel Palmius and Jonas Hauquier. It identifies [MPFB2](https://github.com/makehumancommunity/mpfb2) and the [MakeHuman system asset pack](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) as sources of the base shapes, UVs, skin, eyes, teeth, hair, clothing and related elements, with [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) specified for the source assets. This is the supplied attribution record.
- This practice adaptation uses AI-assisted code to fit a rig, transfer garment weights, reconstruct strand silhouettes, bake material detail, create expression controls, simplify meshes, add treatment masks and validate exported files. The original Blender masters remain unchanged. The existing project’s practice animations and character-specific modifications have separate provenance.
- These records do not establish competition eligibility or clear rights to any material beyond its own terms. Keep practice development separate from restricted student-authored submissions.
