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

## Rebuild the full set

The following commands intentionally replace the generated FBX and PNG assets under `New Unity Project/Assets/Practice/Resources/PulseCast`. The existing Unity metadata and GUIDs remain authoritative. Review your local changes and use the isolated workflow first when adjusting a file.

```sh
"$PY" scripts/CastPipeline/build.py all --report tmp/cast-build
"$PY" scripts/CastPipeline/verify.py all --every-frame --output tmp/cast-verified
"$PY" scripts/CastPipeline/report.py tmp/cast-verified
"$PY" scripts/CastPipeline/review.py all --documentation --jpeg --resolution 640 --samples 18 \
  --output Design/PracticeDevelopment/Immersive/Cast/Frames
```

The verifier checks both mesh levels, weights, default shape values and deltas, hierarchy, UV channels, atlas format, Unity importer settings and actual deformed coordinates. The quicker default without `--every-frame` samples five frames per clip. Use the full run when updating the published verification table. The per-character JSON files stay in the ignored scratch directory.

To check the published assets without rebuilding, use the hashes from the same revision of the evidence pack.

```sh
ROOT="$PWD"
(cd "New Unity Project/Assets/Practice/Resources/PulseCast" && \
  shasum -a 256 -c "$ROOT/Design/PracticeDevelopment/Immersive/Cast/SHA256SUMS")
```

The hashes identify the specific checked files. A fresh Blender export can differ in metadata, ordering or bake sampling. Judge regeneration using the reimport tests and visual review.

## Editing the pipeline

- `rig.py` fits joint centres from source landmarks. It retains the practice bone convention and computes weights along the clothing surface. Isla’s geometry stays supine.
- `surface.py` packs skin, facial features, clothes, shoes and transparency into one 2048-pixel RGBA texture per actor. Fine Cycles displacement and original strand lighting do not transfer to the runtime.
- `detail.py` converts grooms to shells and ribbons and builds the facial channels used by the near mesh.
- `build.py` binds, optimizes and exports two levels on one rig, preserving the named treatment sockets. It transfers accessory weights from adjacent cloth. The optional `--reuse-texture` flag is only suitable when material and chart assignments are unchanged.
- `verify.py`, `review.py` and `report.py` exercise the exported files and produce the [cast evidence pack](../../Design/PracticeDevelopment/Immersive/Cast/README.md).

If the source rig, atlas layout, clinical reach, dressing mesh or alpha clipping changes, update the corresponding runtime and review code together. Character actions must respect the roster’s age and venue restrictions.
