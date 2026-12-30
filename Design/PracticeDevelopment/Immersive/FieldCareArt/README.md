# PULSE field care · workshop and trail

**Practice art review, 30 December 2026.** These six images are Blender Cycles renders of the FBXs reimported from the Unity project. Unity was closed. The images show geometry, material placement and fit. They cannot establish how the assets render in a headset or whether gameplay has been connected.

[Unity assets](../../../../New%20Unity%20Project/Assets/Practice/Resources/FieldCareArt) · [Visual adapters](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FieldCareArt) · [Blender authoring and checks](../../../../scripts/FieldCareArt)

## Workshop

![Open recovery case, folded cloth, covered parcel, open pouch and separate coolant tray.](Station.jpg)

The parcel stays opaque at every stage. The workshop contains no model of exposed tissue. The original PULSE insulated case now has a moving lid, a dry bay and a separately movable coolant pouch.

| Cloth applied, pouch open | Sealed package in the insulated case |
| --- | --- |
| ![Folded edges of the labelled cloth and orange zip pull on the open bag.](Wrapped.jpg) | ![Waterproof package and blue coolant pouch separated by a solid partition.](Packed.jpg) |

Mount `RecoveryArt.Create(parent)` once at the case base. Use a rigid attachment frame with +Y up and +Z toward the hinge. The adapter compensates for the parent's scale at mount time. Avoid sheared or animated scaling. Reserve at least **743 × 358 mm** on the worktop and **287 mm** above it, plus access for hands. From the case origin, the total sweep extends from −559 to +184 mm along X and −168 to +190 mm along Z.

| Transform | Case-local X, Y, Z in metres |
| --- | --- |
| `Parcel` at rest | −0.381, 0.035, 0 |
| `WrapGrip` | −0.381, 0.032, 0.104 |
| `SealGrip` | −0.263, 0.014, −0.126 |
| `Bay` | 0, 0.0545, 0.029 |
| `CoolantGrip` parked → inserted | 0, 0.0659, −0.140 → 0, 0.0853, −0.054 |
| `LidPivot` and closed `LidGrip` | 0, 0.093, 0.095 and 0, 0.151, −0.062 |

Call `Set(wrapped, sealedBag, packed, coolant, open01)` with the encounter state. The seal takes visual precedence over the cloth. The lid travels 0–100° about local +X. To carry a parcel, pass its absolute case-local pose in metres to `SetParcelOffset(position, rotation)`. A cancellation calls `ResetParcelOffset()`. Packing clears the override and seats the parcel at `Bay`.

For assisted placement with the lid fully open, lift the upright parcel centre to Y = 0.165 m, move across to X = 0 and Z = 0.029 m, then lower it to the bay. All 123 samples of this path cleared the board, case, lid and coolant. Each parcel state also cleared the moving lid at every whole degree. The sealed bag and coolant are 17 mm apart across the divider. Freehand paths require their own checks.

## Alpine trail

![Amara wearing the lined shoulder wrap over the winter jacket with an open front and room for both arms.](Wrap-Amara.jpg)

| Four individual gauze folds | Loose outer dressing |
| --- | --- |
| ![The spaces between all five fingers have separate gauze inserts.](Reach-Amara.jpg) | ![Overlapping dressing layers leave room at the wrist and clear the supporting hand.](CoveredReach-Amara.jpg) |

Call `TrailCareArt.Create(actor)` after fitting the adult's winter outfit. It binds three independently switchable meshes to the existing skeleton. Use `Set(insulated, separators, covered)` and clear all three flags before neutral motion or reassignment. The striped drape has a turned lining at the collar. The dressing has a cutaway on the little-finger side to clear the supporting palm.

`ShoulderGrip` is `ClothingTarget`. `HandGrip` is `ColdHandTarget`, a child of `Hand_L`. Every vertex with cold-mask weight above 0.10 on both body levels is weighted fully to that same joint. The Blender front view shows the treated wrist on screen-left. Use **affected hand** in instructions and match the marker and visible symptoms in Unity. The previews use the base skin texture. The game owns the cold colour effect.

Keep the existing clinical reach and torso-clearance passes. Hide the legacy loose hand cover only while the new art is valid. Both adapters provide `ValidatePack(out string problem)` and `Valid`. Retain the previous visuals on failure. The adapters do not sample input, move controllers, create colliders, alter symptoms or award credit.

## Fit evidence and limits

For each adult, the offline check replayed every integer frame in TrailOnset, TrailDistress, TrailShelter, TrailProtect and TrailMonitor. That covers **1,743 poses and 3,486 body and jacket evaluations**. The pads and cover cleared exposed skin, the supporting hand and both sleeves. The drape meets the collar, tucked hair and neck. It cleared the arms. This test excludes neutral motion, partial gesture blends, controller collisions, Unity import differences and runtime frame rate.

| Actor | Drape width at rest | Nearest pad vertex to hand at rest | Nearest strongly marked skin vertex to dressing during motion |
| --- | ---: | ---: | ---: |
| Amara | 559 mm | 0.94 mm | 3.81 mm |
| Olivia | 530 mm | 0.96 mm | 4.32 mm |
| Sofia | 514 mm | 0.95 mm | 4.15 mm |
| Evelyn | 524 mm | 0.99 mm | 3.93 mm |
| Ethan | 633 mm | 0.99 mm | 2.74 mm |
| Marcus | 641 mm | 0.97 mm | 2.62 mm |
| Daniel | 608 mm | 0.99 mm | 3.56 mm |

The two distance columns measure vertex-to-surface separations. The skin check uses cold-mask values above 0.85. An independent triangle intersection check tests moving geometry. Each trail export has 6,528 drape triangles, 1,152 separator triangles and 1,876 cover triangles with one renderer per layer. All use the existing FieldKit material. Roslyn compiled the runtime sources with Unity 6000.5.10f1 managed references for Mac, Windows, Android and Editor symbols. An isolated .NET test using stand-in transforms exercised 40,000 case state changes and all eight textile flag combinations.

## Reproduce

Use Python with bpy 5.3.1, NumPy, SciPy and Pillow from the repository root. Unity does not require those packages at runtime.

```sh
python -B scripts/FieldCareArt/check.py --samples 0
python -B scripts/FieldCareArt/build_care.py --preview
python -B scripts/FieldCareArt/preview.py Station Wrapped Packed Wrap-Amara Reach-Amara CoveredReach-Amara
```

The first command checks the actual project FBXs and writes `tmp/field-care-art/fit.json`. The other two produce working copies and images in that ignored folder. To regenerate the project assets deliberately, omit `--preview` from the build, rerun the check, then add `--full` to the render command. Existing metadata and GUIDs are preserved.

**Unity documentation checkpoints** — In Play mode, capture the workshop Scene view with Recovery station expanded in Hierarchy and the sealed parcel crossing into the open case. Then capture the packed case from above. In the trail, capture the same patient twice in Game view, once with separators visible and once covered. In Scene view, select the dressing's Skinned Mesh Renderer and expand `Hand_L → ColdHandTarget`. Check both detail levels, the supporting palm through shelter and onset, the fallback, the affected finger colour and a return to neutral.

## Credits and references

OpenAI Codex authored the new geometry, Blender scripts, adapters and previews for Pradyun Vishu's PULSE practice project. The case shell, lettering, atlas and shader reuse the project's [FieldKit](../FieldKit/Review.md). The previews use the supplied [Resting Cast, revision 2](../../../../scripts/CastPipeline/README.md), project winter outfits and existing practice motion. The garment exports contain only the new textiles and compatible bind joints. No external art, typeface or paid asset was added. This is AI-assisted practice work. Neither clinical sign-off nor TSA eligibility is established.

- [MedlinePlus, traumatic amputation, First Aid and Do Not](https://medlineplus.gov/ency/article/000006.htm) informed the damp cloth, sealed bag and indirect cooling. The divider is an illustrative design. It has no validated thermal performance. Handling a parcel must never delay urgent patient care.
- [AHA and American Red Cross, 2024 first-aid guidelines, §§7.7–7.8](https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines) and the Red Cross pages on [frostbite](https://www.redcross.org/take-a-class/resources/learn-first-aid/frostbite) and [hypothermia](https://www.redcross.org/take-a-class/resources/learn-first-aid/hypothermia) informed the loose dry dressing, separation of digits and shoulder insulation. The wrap is a visual cue. It does not simulate recovery or decide when rewarming is appropriate. See the [clinical review](../ClinicalReview.md) before changing the scenario.
