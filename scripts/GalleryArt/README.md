# PULSE gallery artwork

The regular Unity project reads the installed resources. These scripts are only for an artist rebuilding or auditing the decorative lobby layer. [Gallery notes](../../Design/PracticeDevelopment/Immersive/GalleryArt/README.md) record the source assets, dimensions, proof limits and capture plan.

## Offline workflow

Use the [venue environment](../Places/README.md) and add the PyYAML reader below. Run these commands from the repository root. Use `tmp\places-py\Scripts\python.exe` as the Python path on Windows.

```sh
uv pip install --python tmp/places-py/bin/python pyyaml==6.0.5
tmp/places-py/bin/python -B scripts/GalleryArt/build_gallery.py --fonts --proof Arrival Window Planter
tmp/places-py/bin/python -B scripts/GalleryArt/check_gallery.py --scratch
tmp/places-py/bin/python -B scripts/GalleryArt/check_gallery.py
```

The first command adds the scene reader. The second verifies geometry, builds into `tmp/places-gallery`, reimports the staged FBX and renders three labelled, approximate views. The shared typography tool checks the three cached OFL fonts against their pinned SHA-256 digests. The optional `--fonts` argument downloads missing fonts, with metadata and licences, to `tmp/places-out/font`. The two checks inspect the staged package and the installed package respectively.

Use `--install` on the build command only when intentionally updating the four resources under `New Unity Project/Assets/Practice/Resources/GalleryArt`. It retains existing metadata and reuses the venue shader and grain texture. The original Unity scenes and the files under `Resources/Places` remain untouched. `--geometry-only` on the check command skips the Blender import. Adding `--proof` accepts named views from `pilot.py`. Standard builds skip the previews.

## Iteration

```sh
tmp/places-py/bin/python -B scripts/GalleryArt/survey.py
tmp/places-py/bin/python -B scripts/GalleryArt/routes.py
tmp/places-py/bin/python -B scripts/GalleryArt/pilot.py --views Entry Gate Cabinet Upper
tmp/places-py/bin/python -B scripts/GalleryArt/pilot.py --plain --views Entry
```

The pilot renders a lower-resolution lighting draft. The plain pilot contains proxy scenery only. Rebuild before checking the staged FBX again so that its light atlas matches. The pilot and proof use existing portal views and the wordmark strictly as preview context.

- `survey.py` reads active transforms and collider data from the serialized lobby and player scenes. `routes.py` records the reserved lanes and two station footprints in Unity metres.
- `proxies.py` approximates the existing geometry, signs and lights for the daylight calculation. Export omits groups whose names begin with `Proxy `.
- `architecture.py` fits floor and ceiling details, window reveals and mitred perimeter runs. `garden.py` fits the existing trunk, leaf clusters, soil, planter and benches.
- `entrances.py` frames the original exhibits. `clinical.py` fits wayfinding hardware and two illustrated posters. `materials.py` holds the palette and artwork. The shared print atlas reserves six pixels of bleed per edge.
- The shared [venue tools](../Places) supply geometry, typography, diffuse lighting, preview and Blender export. Retain all four FBX survey markers, both UV channels and the RGBA vertex attribute. The importer uses the colour alpha channel to select each finish.
- If the source lobby moves, update the measured anchors and runtime guard together. Verify changed sightlines and seat heights in the Editor before sign-off.
