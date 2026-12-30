# PULSE practice venue authoring

The checked-in FBX models, materials and textures are ready for the project in `New Unity Project`. Only people working on the art need the Python tools. [Art credits](../../Design/PracticeDevelopment/Immersive/Places/ArtSources.md) describe the artwork and licences. [Validation](../../Design/PracticeDevelopment/Immersive/Places/Validation.md) records the offline checks and the remaining Unity work.

## Preview a change

From the repository root on macOS, with `uv` available, the following commands reproduce the authoring setup. On Windows use `tmp\places-py\Scripts\python.exe` for the interpreter. The first run with `--fonts` downloads three OFL typefaces and their licence and author metadata from a pinned Google Fonts revision. Each font is checked against the digest in `printwork.py`. The local cache lives under `tmp/places-out/font`.

```sh
uv venv tmp/places-py --python 3.13
uv pip install --python tmp/places-py/bin/python bpy==5.3.1 embreex==4.4.0.post1 numpy==2.6.0 pillow==13.0.0 scipy==1.18.1 requests==2.34.2 pyyaml==6.0.5
tmp/places-py/bin/python -B scripts/Places/build.py switchback --fonts --preview Arrival Espresso --width 1350 --aa 2
tmp/places-py/bin/python -B scripts/Places/check_places.py switchback --geometry-only
```

`build.py` defaults to scratch output in `tmp/places-out`. For all of a room’s cameras, use `--preview all`. For a scratch round trip, use `--quality --fbx` on the build and `--scratch` on the check. The banner on each offline preview distinguishes it from an Editor capture. Preview-only contact proxies stand in for some existing Unity props. The preview has no live activity layer, characters, headset output, UI or particle systems.

| Argument | Unity scene | Useful close views |
| --- | --- | --- |
| `switchback` | `Cafe_Anaphylaxis` | `Espresso Bakery Pram Booth` |
| `relay` | `Dining_ObstructedAirways` | `Platform Clock Grill Pram` |
| `parcel` | `Road_Hemorrhaging` | `Bridge Dock Scale Office` |
| `fabrication` | `Workshop_LostLimb` | `Machine Window Fitting Plan` |
| `ridge` | `Trail_Frostbite` | `Hut Inside Gear Lookout Lift` |

## Rebuild the project art

`--install` writes the chosen venue’s FBX, print sheet, light atlas, material and common glass material to `New Unity Project/Assets/Practice/Resources/Places`. Use it only for an intentional asset update. Existing Unity GUIDs and import settings are retained. Add `--grain` only to regenerate the common grain texture. A regular check reads the installed assets, imports the FBX into an empty private Blender process, checks its mesh and texture layout and samples important routes.

```sh
tmp/places-py/bin/python -B scripts/Places/build.py ridge --install --preview all --width 1350 --aa 2
tmp/places-py/bin/python -B scripts/Places/check_places.py ridge
```

A shader preflight can use the standalone Khronos glslang executable with Unity’s local include files. It parses selected HLSL configurations without opening the Editor.

```sh
tmp/places-py/bin/python -B scripts/Places/check_shaders.py /path/to/glslang /Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/Resources/CGIncludes
```

## Rendering checks

The [render budget](../../Design/PracticeDevelopment/Immersive/Places/RenderBudget.md) records the camera sample, compression settings, estimated memory, optional test codecs and targets for device review. These two read-only checks use the tools above and the checked-in assets. Keep the existing texture GUIDs when regenerating artwork.

```sh
tmp/places-py/bin/python -B scripts/Places/check_render_cost.py
tmp/places-py/bin/python -B scripts/Places/check_atlases.py
```

To run the slower codec comparison add `--encode` to the second command with the listed test packages on the Python path. It runs offline. Neither Python nor the test codecs are needed by the game.

## Editing conventions

- Use metres, +X right, +Y up, +Z north. The four `Survey` markers preserve this frame through FBX axis conversion. Leave them in the file.
- Author a named mesh batch with `Design.at`. Give panes the `Glass ` prefix. `Proxy ` groups only contribute to the preview and contact bake. Update `VenueMotion` and the appropriate clearance test together when moving a mechanical pivot. Keep moving objects out of the shadow bake.
- `Finish` is the first UV set. `Irradiance` is the second. A zero irradiance coordinate selects baked vertex lighting. The `Tint` attribute stores RGB and a material ID in alpha. Keep the shader ID list in sync with `geometry.py`.
- Signed panels and artwork use a per-venue 2048-pixel print sheet. `Press` enforces six pixels of edge bleed per side. The script supports a smaller draft lighting bake and a 2048-pixel final bake.
- `VenueDesign.Apply` runs at scene startup. If required art, shaders, anchors or axis references are missing, the existing scenery remains. Live tools, targets, room logic and scene colliders stay in place. Additional solid furniture uses `Location art/Furniture boundaries` so a model import scale cannot change its footprint.
- `VenueSeats.For` returns seat-top positions, facing vectors and activity descriptions in world coordinates. Update the manifest, visual model, supplementary footprints and checks together. The optional wind layer can use `VenueWeather.SetSpeed` to supply its simulated speed.
