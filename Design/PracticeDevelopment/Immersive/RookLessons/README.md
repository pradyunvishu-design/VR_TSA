# ROOK · Training demonstrations

These 20 stills are Blender renders for a private practice build. They show the PULSE props and supplied adult cast. They are neither Unity screenshots nor a complete first-aid course. A clinician and the instructor who will use this material still need to review every sequence. Do not use this work as evidence of student authorship or competition eligibility.

![Four columns of ROOK study frames in playback order](ContactSheet.jpg)

Read each row from left to right. The numbers below are one-based positions in the sheet. All API indices start at zero. Each row lists the review performed on the indicated frames. The open questions require a qualified reviewer. The sources below are technique references only. No outside art or published medical illustrations were reproduced.

## Frame register

| Sheet | Clip and step | Reference and section | Visual review and limits |
|---|---|---|---|
| 1–2 | `epinephrine` · hold the grey practice device upright, then lift its blue safety cap straight off | [DailyMed trainer instructions][trainer], Using the Trainer, step 1 and [manufacturer preparation][device] | Checked both grips against the imported cap, guard and barrel. Fingers stay away from the orange end. Applies only to this style of prescribed device. The simulated trainer contains no medicine or needle. |
| 3–4 | `thigh` · orange end on the clothed outer mid-thigh, then lift away with the guard extended | [DailyMed trainer instructions][trainer], steps 2 and 3 and [manufacturer placement][device] | Checked the tip direction using the clothing surface and hip-to-knee midpoint on Amara. Show the lifted still only when the device-specific hold is complete. No dosage or timing can be inferred from a still. |
| 5–6 | `shelter` · folded dry layers, then open shoulder coverage | [Red Cross hypothermia][warm], general care and [AHA and Red Cross first aid][joint], §7.7 | Checked the bundle on both palms and the drape on the trail outfit. This is a visual example of insulation. The stills omit transfer to shelter, wet clothing removal and further whole-body care. |
| 7–8 | `protect` · separate digits with dry gauze, then add a loose outer dressing | [AHA and Red Cross first aid][joint], §7.8, recommendation 8 and [Red Cross frostbite][frost], general care | Reimported the same Hand_L and ColdHandTarget for both views. The joint guidance covers frozen and thawed tissue. Confirm the trail’s refreezing-risk context with a clinician. No heat source, rubbing or rewarming procedure appears here. |
| 9 | `preserve` · clean damp cloth and a separate empty sealable bag | [MedlinePlus traumatic amputation][recovery], First Aid | Checked the cloth, mouth of the bag and seal on the Workshop equipment. The opaque parcel stands for a completely detached part. Keep the focus on the patient, activating help and controlling life threats first. |
| 10–11 | `preserve` · sealed inner bag, then placement in a separate cooled compartment | [MedlinePlus traumatic amputation][recovery], First Aid and Do Not | Reviewed seal position and the dividing wall. Contents stay protected from coolant, direct ice and freezing. The depicted case is a visual abstraction with no validated cooling performance. |
| 12–13 | `pressure` · clean pad over a simulated source, then sustained palm contact | [Red Cross external bleeding][pressure], Applying Direct Pressure to Control Bleeding | Reviewed a single folded pad on a level supported practice limb, with the glove centered over the pad. The stills cannot depict firmness or duration. Hold the second frame during care. |
| 14 | `tourniquet` · identify the free strap at its orange end | [Red Cross windlass guidance][band], Windlass Rod Tourniquet, pull step | Checked the open strap, pointer and buckle. This close-up begins after site choice for life-threatening limb bleeding. It does not demonstrate anatomical placement or show a completed pull. |
| 15–16 | `tourniquet` · identify the turning rod, then see it secured under the time tab | [Red Cross windlass guidance][band], turn, secure and record steps | Used the actual moving rod, clip and lock on a practice cylinder. The rod angle only distinguishes the parts. The stills specify no turn count, force or elapsed time. Keep the blank time tab distinct from recording the actual time. |
| 17–18 | `backblows` · diagonal support with the diner bent forward, then a rear view of the heel position | [Red Cross choking][airway], How do I give back blows, and [AHA adult FBAO][fbao] | Matched the bend and target to Marcus, checked the support palm against the front of the shirt and the heel against the upper back. No strike, force, treatment count or timing is animated. The reverse angle obscures the supporting hand, which stays in place. Review the visual angle with a trainer. |
| 19–20 | `thrusts` · one gloved fist, then the other hand covering it | [Red Cross choking][airway], How do I give abdominal thrusts, and [AHA adult FBAO][fbao] | Checked both meshes and sleeve clearance. The clothed cast has no visible navel landmark. These frames deliberately show the grip alone. A complete lesson needs separate information about eligibility, stance, location, sequence, exceptions and stop conditions. |

The diner studies cover the responsive adult exercise only. Do not teach forces by replaying poses or practice impacts or thrusts on another person. Adapted pathways, deterioration and emergency activation belong to the clinical scenario. Keep the written guidance available if a still is missing or difficult to read. Compare with [the practice clinical review](../ClinicalReview.md) before changing any art or explanation.

[trainer]: https://dailymed.nlm.nih.gov/dailymed/drugInfo.cfm?setid=7560c201-9246-487c-a13b-6295db04274a
[device]: https://www.epipen.com/epipen-for-anaphylaxis/using-your-epipen
[warm]: https://www.redcross.org/take-a-class/resources/learn-first-aid/hypothermia
[joint]: https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines
[frost]: https://www.redcross.org/take-a-class/resources/learn-first-aid/frostbite
[recovery]: https://medlineplus.gov/ency/article/000006.htm
[pressure]: https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external
[band]: https://www.redcross.org/take-a-class/resources/articles/how-to-apply-a-tourniquet
[airway]: https://www.redcross.org/take-a-class/resources/learn-first-aid/adult-child-choking
[fbao]: https://cpr.heart.org/-/media/CPR-Files/CPR-Guidelines-Files/2025-Algorithms/Algorithm-BLS-Adult-FBAO-250630.pdf?sc_lang=en

## Training integration

Use `First180.Practice.RookLessons.FrameCount(clip)` to check for a known key. `RookLessons.TryFrame(clip, index, out Texture2D atlas, out Rect uv)` returns a shared texture with normalized bottom-left UVs. Display it in a roughly 1.27 to 1 window using that UV rectangle. No Y flip or CPU texture copy is required. Supply only the exact lowercase IDs in the register. Unknown IDs, invalid indices and unavailable resources return false with empty outputs. `ValidatePack(out string problem)` checks resource presence and dimensions. The static cache remembers a failed load until the scripting domain or player restarts.

The caller owns Training mode checks, accessibility text, ordering, hold times, replay and dismissal. Never reveal these images in assessment. Choose a frame for the current step. A reversing loop would imply reinserting the cap, interrupting pressure or loosening equipment. For the injector action, the preparation frames belong to Covered and Pulling, and the thigh frames to placement and completed withdrawal. Keep the contact view throughout the hold. A graphic cannot establish success.

The 2048 × 2048 RGB PNG contains four columns and five rows of 488 × 384 images. A minimum 12-pixel extrusion protects each edge. UVs extend between the centers of the outer image pixels. The import uses sRGB, trilinear filtering, clamped UVs, mipmaps and no CPU-readable copy. The Android override requests ASTC 6×6. Theoretical GPU payload with all mips is 2.38 MiB for ASTC 6×6, or 2.67 MiB if desktop automatic import selects BC1. Those figures exclude engine overhead and have not been measured in a player.

## Provenance and rebuild

OpenAI Codex assisted with original Blender staging, supporting sleeves, practice bolster, lighting, camera framing, code, geometry checks and this review record. The scenes use the project's supplied Amara and Marcus character rigs, the project's wardrobe and animation sources, FieldKit instruments and lettering, ResponderHands glove meshes, FieldCareArt case and winter items, and the PressureFit device pivots and Olivia size profile. The exercise used the existing project permissions for private practice. It did not establish distribution rights. No external meshes, artwork, fonts, photographs or purchased components were added.

The Python sources under `scripts/RookLessons` reconstruct each Blender scene from the existing exported models. The pipeline was run from the repository root with the existing Blender Python environment. Use a Python environment with compatible bpy, NumPy, SciPy and Pillow. The separate offline C# test uses the same installed .NET SDK and managed references as PracticeQA.

```sh
python3 -B scripts/RookLessons/make_lessons.py --full
python3 -B scripts/RookLessons/pack.py
python3 -B scripts/RookLessons/check.py
```

For a quick pilot omit `--full` and add one or more clip names. Pilot and full-size renders stay in `tmp/rook-lessons`. Packing writes only the atlas and contact sheet and preserves existing importer identities. The checks can also run from a clean checkout without render masters. Matching RGB pixels are compared when those masters are present.

## Verification boundary

The initial offline run confirmed 20 distinct frames in the expected top-to-bottom order. C# returned the correct rectangle for every slot and every extracted crop matched its downsampled render exactly. The test also checked all edge pixels, absent and malformed resources, repeated reads, six unique Unity GUIDs, the Android importer format and local path metadata. The Unity 6000.5.10f1 references compiled the runtime scripts with Mac, Windows, Quest and Editor symbols. No Editor, player or headset was launched.

Capture the **Unity Game view** with ROOK visible beside each Training action after integration. Verify upright orientation, crop, eye comfort, legibility at the lowest supported quality, and that the caption survives a missing texture. Inspect **Gestures.png in the Texture Importer** for dimensions, Android compression and preview mip levels. Check both eyes on the headset. Retest Certification for absence of hints. Those screenshots and a qualified clinical review are still outstanding.
