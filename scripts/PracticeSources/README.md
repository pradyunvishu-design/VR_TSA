# Practice source register

This offline review reads the approved project under `New Unity Project` from one Git index listing. It joins reviewed public asset names to source, adaptation and permission records. [Read the current register](../../Design/PracticeDevelopment/Immersive/Sources/README.md).

## Update

Use Python 3.10+ and Git at the repository root. No extra Python packages, downloads, Unity Editor or credentials are needed.

```sh
python3 -B scripts/PracticeSources/test_inventory.py
python3 -B scripts/PracticeSources/inventory.py --write
python3 -B scripts/PracticeSources/inventory.py --check
```

- First review which project changes are staged. Working-tree edits and untracked files cannot update the input data. `--write` refreshes only five report files in the working tree. It performs no staging.
- Before committing, stage the reviewed source scripts and report separately from unrelated work. Run `python3 -B scripts/PracticeSources/inventory.py --check --staged-report` to compare report blobs in the index and confirm the local generator matches its staged source. With `--head --staged-report`, it compares the committed snapshot. Use a matching generator revision.
- The plain `--check` compares the working report with a new in-memory render. Add `--head` to select committed input blobs. The report fingerprint is SHA-256 over the exact UTF-8, LF-terminated bytes of `files.csv`, `sources.csv`, `packages.csv` and `software.csv` in that order. File and importer IDs are Git blob identifiers.

## What is covered

- The Trail instrument now uses the same verified Barlow Condensed SemiBold as the venues. The generator checks the font pin, Trail source and reviewed print blob together. If the print changes, rerun the [Trail art checks](../../Design/PracticeDevelopment/Immersive/Rooms/Trail/Handoff.md#checkpoints-and-reproduction), review the lettering and update `TRAIL_BLOB` in `inventory.py` with the Git object ID of the reviewed PNG.
- `catalog.py` names each reviewed model, image, material, shader, prefab, scene and configuration. Mapped audio and native integration files are also explicit. To add a new asset, inspect the original listing or supplied record, document the creator, public URL or supplied filename, use, edits, applicable terms and remaining permission questions. Register each reviewed public path. Unknown non-audio asset types fail closed. Investigate a changed blob even if its name is unchanged.
- `files.csv` lists paths relative to the Unity project. Each direct input comes from a serialized GUID between mapped assets. C# references, runtime instances and ingredients baked into rendered layers require separate review. `sources.csv` records upstream inputs by collection. A collection-level input does not mean each file contains every element.
- `software.py` separates the package requests, resolved records, creator toolchain and platform dependencies. Seven package notices were checked against publisher copies during the review. Unity XR files came from the already verified package cache, the Input System licence came from the Editor package archive, and the uGUI and Multiplayer Center licences came from built-in packages. Compare the raw bytes of each applicable `LICENSE.md` and `Third Party Notices.md` with the SHA-256 fields in `packages.csv`. New versions require a new check. No claim is made that all modules, editor extensions or tool dependencies ship in the Player.
- Source scripts, text notices, native integrations, legacy media and documentation have different roles. The file table omits code, raw text files and metadata as separate assets. Metadata is attached by importer ID. The report omits screenshots and references outside Unity, user files and hardware details that must be supplied by the actual team.

## Privacy and limitations

Only reviewed text records, import metadata and serialized asset references are read from Git objects. The tool does not decode models, textures, audio, native code or submissions. Unapproved audio is counted without exporting paths or contents. Unrecognized package IDs, URLs or local versions, unmerged entries, unsafe CSV fields and unsupported asset names block generation. The approved names and source records are curated by hand. Keep personal locations, private archives, voice work in progress and permission letters out of this public index. Review the generated diff before sharing.

The tooling checks linkage, consistency and scope. Verify actual ownership, prices, event eligibility, clinical content, deployment, hardware and signed permissions independently.
