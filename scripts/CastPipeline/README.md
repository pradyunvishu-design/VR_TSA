# PULSE cast pipeline

These scripts prepare the twelve supplied **Resting Cast revision 2** masters for the practice project. The FBXs and textures are already in the Unity project. Running Blender or this pipeline is unnecessary for ordinary play.

## Local setup

Use Python 3.13 and a virtual environment. Run the commands below from the repository root. The examples use macOS or Linux shell syntax and the local `uv` package manager. A standard Python virtual environment and `pip` work too. On Windows substitute the environment’s `Scripts/python.exe` for `bin/python`.

```sh
uv venv --python 3.13 tmp/cast-env
uv pip install --python tmp/cast-env/bin/python -r scripts/CastPipeline/requirements.txt
PY=tmp/cast-env/bin/python
```

Keep the original archive separate from the repository. The builder expects a `Models` directory containing one `<Name>.blend` file per cast member with packed source textures. Its default is `~/Downloads/Resting_Cast_12/Models`. Supply `--masters "/path/to/Models"` to override that location. Blender opens each file in memory with embedded scripts disabled. It never saves over the source.

## Review an isolated character

```sh
"$PY" scripts/CastPipeline/build.py Amara --output tmp/cast-pilot --report tmp/cast-build
"$PY" scripts/CastPipeline/verify.py Amara --assets tmp/cast-pilot --output tmp/cast-pilot-check --every-frame
"$PY" scripts/CastPipeline/review.py Amara --assets tmp/cast-pilot --output tmp/cast-review \
  --views front face talk blink swelling far walk sit CafeDistress=35 WorkshopDistress=48
```

The first command writes its results to a scratch directory. Imported motion comes from the existing practice FBXs. The review command uses Cycles on the CPU to inspect the exported FBX under studio lights. The expressions are set on the reimported mesh. Walk and sitting frames use independent test poses. The clinical clips apply the reach corrections in `review.py` after sampling the selected source frame. For the workshop, a covered test cuff matches the geometry and threshold in the practice runtime. No Editor or headset capture is produced.

## Check hands against clothing

The older neutral clips put hands inside the thicker winter jacket and the work vest. In `PulseCastActor.Clearance.cs` the final hand pose is checked after ordinary activities and clinical support, before fitting treatment sockets or props. Three probes per hand use the wrist and the two existing palm markers to estimate how far the hand has entered the torso. A necessary correction reuses the arm solver and restores the grip rotation. The covered workshop forearm and the supine infant are excluded.

Use the same source frame, camera and studio setup to compare the two poses. Run these commands from the repository root with `PY` set as above.

```sh
for mode in before after; do
  raw=""
  if [ "$mode" = before ]; then raw="--raw-hands"; fi
  "$PY" scripts/CastPipeline/review.py Daniel --outfit Cold --views TrailNeutral=35 $raw --output "tmp/cast-motion/$mode"
  "$PY" scripts/CastPipeline/review.py Amara --outfit Work --views WorkshopNeutral=35 $raw --output "tmp/cast-motion/$mode"
done
"$PY" scripts/CastPipeline/check_palm_math.py
"$PY" scripts/CastPipeline/verify_clearance.py all --every-frame --lod 0 --output tmp/cast-motion/check-near
"$PY" scripts/CastPipeline/verify_clearance.py all --every-frame --lod 1 --output tmp/cast-motion/check-far
```

The math test uses the .NET SDK configured in `scripts/PracticeQA/compile.py`. It compares the production C# probes with the Blender implementation and times two hand checks. Unity transform access, skinning and arm solving require a separate runtime profile. Each actor update needs at most six surface probes and two arm solves. A hand with adequate clearance needs no solve.

The FBX check covers age-appropriate neutral, bystander and adult clinical takes. It checks arm lengths, grip orientation, fixed joints, the covered arm, atlas coordinates and visibility masks. The per-clip `before` and `after` percentages count the largest share of one hand's skin vertices obscured by at least 5 mm of torso in a frontal projection. Side silhouettes and neck contact are excluded. This measures visibility from one direction. It cannot establish collision-free motion at every angle. Use `--mesh-step 3` to sample visibility every third pose while retaining every onset frame and all pose checks.

In Unity, inspect the switch between the two mesh levels, changing lighting and shadows, and the transitions into and out of the clinical support pass. Recheck hand contact while seated and while holding the cup, book or phone. The Blender test samples individual authored clips independently of Unity's clip mixer.

## Rebuild the full set

The following commands intentionally replace the generated FBX and PNG assets under `New Unity Project/Assets/Practice/Resources/PulseCast` and `PulseWardrobe`. The existing Unity metadata and GUIDs remain authoritative. Review your local changes and use the isolated workflow first when adjusting a file.

```sh
"$PY" scripts/CastPipeline/build.py all --report tmp/cast-build
"$PY" scripts/CastPipeline/wardrobe.py all
"$PY" scripts/CastPipeline/verify.py all --every-frame --output tmp/cast-verified
"$PY" scripts/CastPipeline/verify_gear.py all --every-frame --output tmp/cast-outfit-check
"$PY" scripts/CastPipeline/report.py tmp/cast-verified --gear-reports tmp/cast-outfit-check
"$PY" scripts/CastPipeline/review.py all --documentation --jpeg --resolution 640 --samples 18 \
  --output Design/PracticeDevelopment/Immersive/Cast/Frames
for role in Work Cafe Cold; do
  "$PY" scripts/CastPipeline/review.py all --outfit "$role" --documentation --jpeg \
    --resolution 640 --samples 16 --output Design/PracticeDevelopment/Immersive/Cast/Outfits
done
```

The verifier checks both mesh levels, weights, default shape values and deltas, hierarchy, UV channels, atlas format, Unity importer settings and actual deformed coordinates. The quicker default without `--every-frame` samples five frames per clip. Use the full run when updating the published verification table. The per-character JSON files stay in the ignored scratch directory.

To check the published assets without rebuilding, use the hashes from the same revision of the evidence pack.

```sh
ROOT="$PWD"
(cd "New Unity Project/Assets/Practice/Resources/PulseCast" && \
  shasum -a 256 -c "$ROOT/Design/PracticeDevelopment/Immersive/Cast/SHA256SUMS")
(cd "New Unity Project/Assets/Practice/Resources/PulseWardrobe" && \
  shasum -a 256 -c "$ROOT/Design/PracticeDevelopment/Immersive/Cast/WardrobeSHA256SUMS")
```

The hashes identify the specific checked files. A fresh Blender export can differ in metadata, ordering or bake sampling. Judge regeneration using the reimport tests and visual review.

## Editing the pipeline

- `rig.py` fits joint centres from source landmarks. It retains the practice bone convention and computes weights along the clothing surface. Isla’s geometry stays supine.
- `surface.py` packs skin, facial features, clothes, shoes and transparency into one 2048-pixel RGBA texture per actor. Fine Cycles displacement and original strand lighting do not transfer to the runtime.
- `detail.py` converts grooms to shells and ribbons and builds the facial channels used by the near mesh.
- `build.py` binds, optimizes and exports two levels on one rig, preserving the named treatment sockets. It transfers accessory weights from adjacent cloth and replaces the absolute Blender source path in the FBX header with a portable source name. The optional `--reuse-texture` flag is only suitable when material and chart assignments are unchanged.
- `verify.py`, `review.py` and `report.py` exercise the exported files and produce the [cast evidence pack](../../Design/PracticeDevelopment/Immersive/Cast/README.md).
- `wardrobe.py` reopens the fitted model and exports the optional role meshes. `tailoring.py` measures garment sections and calculates occlusion. `cloth.py` builds the shared fabric atlas and indexed panels. The garment files implement cold-weather layers, footwear, headgear, work vests and café aprons. `verify_gear.py` removes the duplicate test skeleton after rebinding and exercises both levels.

If the source rig, atlas layout, clinical reach, dressing mesh or alpha clipping changes, update the corresponding runtime and review code together. Character actions must respect the roster’s age and venue restrictions.

## Wardrobe integration

Load `PulseWardrobe/<Name>_Gear` for the actor with that exact name. The skinned objects are named `Cold_LOD0` and `Cold_LOD1`, with corresponding `Work` and `Cafe` pairs for adults only. Isla has no overlay. Children and teens have only Cold. Use Cafe for standing and walking staff. Select the pair for the active role and mirror the active body level. Remap the imported bones to matching names on the body while retaining the garment’s own bind poses. The matching FBXs use identical armature rest transforms.

All clothing layers share `PulseWardrobe/Gear_Atlas`. Keep body tint, reaction, hand pallor, stain, woven treatment and coverage switches neutral on the garment material. The light bands, knit and metal trims are swatches from the same atlas. The two skinned garment meshes have UV0 for the atlas and UV2 for clinical compatibility.

Body UV3 stores two additional visibility fields. A value above 0.5 in X hides parts covered by work gear. Y does the same for cold-weather gear. Set only the active role’s switch, and only after mounting its meshes successfully. Apply the same decision in the shadow pass. Keep both switches off for Cafe, ordinary visitors, Isla and the missing-gear fallback. The clinical UV2 channel remains independent.

To inspect gear in isolation, feed the pilot output to the garment builder.

```sh
"$PY" scripts/CastPipeline/wardrobe.py Amara --assets tmp/cast-pilot --output tmp/cast-gear
"$PY" scripts/CastPipeline/verify_gear.py Amara --assets tmp/cast-pilot --gear tmp/cast-gear \
  --every-frame --output tmp/cast-gear-check
"$PY" scripts/CastPipeline/review.py Amara --assets tmp/cast-pilot --gear tmp/cast-gear \
  --outfit Work --views front back face WorkshopDistress=48 --output tmp/cast-review
```
