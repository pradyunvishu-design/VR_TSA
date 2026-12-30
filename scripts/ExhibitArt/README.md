# Lobby station authoring

The installed models are in `New Unity Project/Assets/Practice/Resources/ExhibitArt`. See [the mounting record](../../Design/PracticeDevelopment/Immersive/ExhibitArt/README.md) for the Unity API, suggested physics bounds and live Canvas coordinates.

The offline workflow uses the [gallery authoring environment](../GalleryArt/README.md), including the existing gallery package and the pinned fonts. Run these from the repository root.

```sh
tmp/places-py/bin/python -B scripts/ExhibitArt/build_exhibits.py --fonts --draft --proof Arrival Progress Equipment
tmp/places-py/bin/python -B scripts/ExhibitArt/check_exhibits.py --scratch
tmp/places-py/bin/python -B scripts/ExhibitArt/check_exhibits.py
```

A build stages two local FBX models and two atlases under `tmp/places-exhibits`. It verifies UI sightlines, user paths, suggested bounds, worktop height and a sample lid swing. The optional `--fonts` switch downloads missing OFL fonts through the existing pinned authoring tool. Use the scratch check for the staged files and the regular check for the installed package. The latter also verifies metadata and material links.

For an intentional change to the installed resources, use a full-quality build. Existing Unity metadata stays in place.

```sh
tmp/places-py/bin/python -B scripts/ExhibitArt/build_exhibits.py --install --proof Arrival Progress Equipment Counter Casework Service Display Plaza
```

- `stations.py` holds the dimensional contract, cabinet geometry, maker labels and two model origins. The working units are metres. The front of both exhibits faces −Z.
- `showroom.py` fits copies to the original room for lighting and art review. The installed gallery FBX supplies the existing artwork’s vertex colours and second UV channel. The station light charts are repacked into one small atlas. The surrounding gallery, its source signs and its materials remain outside the new models.
- `check_exhibits.py` samples the two UI rectangles and the bare table and checks placement against the gallery routes. `--geometry-only` skips the FBX import. For a full check, Blender reads both files and compares all exported positions, marker axes, mesh groups and material IDs to the authoring model.
- `build_exhibits.py` combines the checks and the export. Preserve the four `Survey` markers and named mesh groups when changing the FBX. The installer validates the groups before revealing the housing. If a new group is added, update the corresponding mesh count in `ExhibitDesign.cs`.

The offline proofs show blank surfaces awaiting the separately controlled UI and kit. They are labelled computer renders. For genuine documentation, follow the Editor capture checklist in the mounting record.
