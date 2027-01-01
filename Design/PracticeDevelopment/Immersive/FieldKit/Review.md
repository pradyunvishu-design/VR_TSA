# PULSE field equipment review

[Updated equipment stations and portable case • Unity before and after](InstrumentDeck/README.md)

**Practice build · Blender 5.3.1 · Unity import and headset testing pending**

These are Blender studio renders made by reopening the actual FBX files from the Unity project. Lighting, texture compression and draw order can differ on the headset. No Unity Editor screenshot was captured for this pass.

![Full equipment library arranged beside the open case](catalog.jpg)

[Editable Blender master](../../../../scripts/InstrumentArt/FieldKit.blend) · [Runtime adapter](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FieldKit/FieldInstrument.cs) · [Asset folder](../../../../New%20Unity%20Project/Assets/Practice/Resources/FieldKit) · [Regeneration and integration notes](../../../../scripts/InstrumentArt/README.md)

## What changed

| Review render | What it demonstrates | Next Unity capture |
| --- | --- | --- |
| [Closed case](closed.jpg) and [open case](case.jpg) | A molded enclosure, visible orange handle, two hinges, accessible six-slot tray and shallow lid pockets. | Scene view from the user side, Hierarchy expanded through the hinge and the six slots. Repeat with the lid open. |
| [Injector and phone](trainer.jpg) | A solid, needle-free trainer with its cap fitted and removed. The lower guard is extended. The phone is visibly simulated. | Game view at natural hand distance. In the Hierarchy select the cap grip, guard slide and contact marker in turn. |
| [Bleeding supplies](trauma.jpg) and [windlass close-up](windlass.jpg) | Folded and wrapped states. The moving rod clears the bracket before the keeper closes over it. The blank tab provides a place to discuss timing. | Scene view with the arm socket selected. Check hardware orientation and width on the smallest and largest eligible adults. |
| [Recovery kit](recovery.jpg) | A damp-cloth packet, opaque sealed parcel and external cooling channel separated by an insulated wall. | Scene view above the open container with its hinge and lid grip selected. |
| [Cold-weather items](winter.jpg) | Folded dry layers and hat, bulky dry gauze and five separate soft strips. | Game view beside the trail supplies. Check the text and contrast in the snow lighting. |
| [Practice hands](hands.jpg) and [communication props](tools.jpg) | Two gloves, hand shapes for existing action IDs, observation clipboard, simulated connected phone and water bottle. | Inspect the original treatment colliders alongside the new visual child. Verify the scene remains usable without a glove or clipboard pickup. |

The practice hand poses preserve the existing action identifiers, including distractors. They are not required supplies. The field kit does not score a response or control patient state. The phone has no telephony code. The art adapter does not trigger real calls, decide a diagnosis, enforce an action sequence or set a medical timer.

## Close-up checks

![Simulated emergency phone and two needle-free trainer states](trainer.jpg)

The trainer’s safety features remain distinct by shape as well as color. The ribbed blue end pulls axially and the solid orange guard can extend. Physical print identifies this as a practice device and contains no medication claim.

![Six-slot case showing the tray and the hinged lid](case.jpg)

The tray accepts any of 12 standard-size tools. The recovery container and folded winter layers have larger footprints and stay beside it. Labels and the orange handle use a shared visual key. The case artwork adds no physical barrier between the learner and urgent care.

![Two states of a practice tourniquet with free and secured windlass](windlass.jpg)

The rod and clip retain their modeled dimensions when the fabric conforms to a different arm radius. The two poses illustrate the mechanism. The number of turns shown carries no clinical meaning.

## Evidence and limits

The [offline check record](Validation.txt) includes per-model measurements and code checks.

| Offline check | Result |
| --- | --- |
| Original geometry and print | 17 FBX files, 81,010 triangles across the entire library. Imported positions, winding, custom normals, both UV channels and marker coordinates matched the source within test tolerance. |
| Editable master | Reopened 17 collections, calibrated hinges and a packed atlas. Blender reported no external file paths. |
| Registration | 23 unique metadata GUIDs within the pack. Material and texture references resolved on disk. The adapter's names matched the exported files. |
| Clearance | A conservative envelope around the 12 fitting tools cleared all six slots through 105 sampled lid poses. Each slot had 550 mm of vertical pickup clearance with the lid open. The two recovery channels cleared 105 sampled lid poses. |
| Mechanisms | The cap cleared the body at 90 one-millimetre pull samples. The guard retained contact with the body after 16 mm of travel. Two rods cleared their brackets at 180 sampled rotation angles each. Both wraps were checked at eight radii from 25 to 120 mm. |
| Managed code and shader | Unity 6000.5.10f1 reference assemblies compiled the adapter with the existing treatment tool under macOS, Windows, Quest and Editor symbols. glslang accepted 48 shader stage variants using the pinned Unity headers. |

During inspection the initial sleeve text curved out of view, the glove palm normals were inconsistent and the lid clearance was too small for tall tools. The reviewed version moves the print onto the visible barrel, fixes the palm winding, raises the roof and tests the resulting clearance.

These checks cover exported geometry and code compilation. They do not verify Unity's importer, a loaded scene, reach comfort, legibility in both eyes, runtime performance, or clinical competence. On the target build, run `FieldInstrument.ValidatePack(out string problem)`, inspect both left- and right-hand grips, test the seated alternative, confirm that a missing model retains the existing tool, and watch the patient during placement. Confirm that direct aid can begin without collecting an instrument, opening a kit or using a menu.

## Credits and source register

OpenAI Codex authored the geometry, markings, stroke alphabet, tool scripts, shader, material, texture atlas and Blender review scenes for Pradyun Vishu's PULSE practice project. Existing project action identifiers, cart pivots and Unity importer metadata guided integration. No downloaded models, scanned textures, stock artwork, external typefaces, manufacturer logos or purchased assets were incorporated. The source pack is AI-assisted practice material. Do not present these assets as wholly student-authored work or as cleared for TSA competition.

| Source used for factual reference | Design decision |
| --- | --- |
| [DailyMed, EpiPen Trainer, “Using the Trainer,” steps 1–4](https://dailymed.nlm.nih.gov/dailymed/drugInfo.cfm?setid=7560c201-9246-487c-a13b-6295db04274a) | Gray practice body, removable blue safety top, orange working end, no needle or medicine, three-second practice hold after activation, and visible end travel. The silhouette and graphics are original. Dimensions are scene design choices. |
| [American Red Cross, “Windlass Rod Tourniquet”](https://www.redcross.org/take-a-class/resources/articles/how-to-apply-a-tourniquet) and [AHA and American Red Cross 2024 first-aid guidelines, §9.1](https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines) | Separate strap, return buckle, rod and clip. Keep direct pressure distinct from a secured dressing after bleeding control. The model does not establish the clinical endpoint. |
| [MedlinePlus, Traumatic amputation, First Aid](https://medlineplus.gov/ency/article/000006.htm) | Show the protective cloth, sealed parcel and external cooling separately. Keep the contents covered. Never depict tissue exposed directly to ice or water. |
| [MedlinePlus, Frostbite, First Aid](https://medlineplus.gov/ency/article/000057.htm) and [AHA and American Red Cross 2024 first-aid guidelines, Frostbite](https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines) | Dry layers, loose protective gauze and separate strips for the digits. Avoid a compression motif on cold-injury supplies. |
| [National 911 Program, Calling 911](https://www.911.gov/calling-911/) | The U.S. practice scenario identifies the emergency number, with a simulated-only display and no network or telephone action. |

Clinical context and points requiring qualified review are in the [adult first-aid review](../ClinicalReview.md). No clinical or competition approval is claimed.
