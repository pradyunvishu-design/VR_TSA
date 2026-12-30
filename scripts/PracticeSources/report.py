"""The short review page is generated from the same snapshot as the CSV tables."""
from catalog import CC0, OFLLINK, sources
from software import COMPANION, DISTRIBUTION, EDITOR


def url(code):
    return sources[code].original_source


def render(entries,packages,legacy,withheld,line,digest):
    n_display=sum(r["type"] not in {"wav","xml","gradle","dylib"} for r in entries)
    public_audio=sum(r["type"]=="wav" for r in entries)
    included=sum(r["in_resources"]=="yes" for r in entries)
    locked=sum(bool(p["locked"]) for p in packages)
    notices=sum(bool(p["licence_sha256"]) for p in packages)
    unresolved=[p for p in packages if p["status"] not in ("transitive","direct")]
    issues=" ".join(
        f"`{p['package']}` requests {p['requested'] or 'no direct version'} and "+
        (f"records {p['locked']} ({p['locked_source']})." if p['locked'] else "has no lock entry.")
        for p in unresolved)
    if not issues:
        issues="No unmatched or differing direct requests were detected."
    media=(f" {withheld} additional media files were withheld for local review." if withheld else "")
    makehuman=url("mh")
    marks=', '.join(f"[{name}]({sources[key].publisher_terms})" for name,key in
                   (("DM Sans","dm"),("Fraunces","fraunces"),("Barlow Condensed","barlow")))
    kits=', '.join(f"[{name}]({url(key)})" for name,key in
                  (("Food","food"),("Furniture","furniture"),("Car","vehicles"),("Industrial","industrial"),("Nature","forest")))
    return f"""# PULSE practice source and permissions review

**Hold for team and advisor review.** This branch includes extensive AI-assisted implementation, artwork, animation preparation and documentation. No record below establishes student authorship, consent or eligibility. For this event, verify original student work, citations, written permissions, the purchased-content restriction and required AI disclosure against the [2027–28 VR guide, pp. 382–383](https://www.pca-tsa.org/HS/HS%20-%20VR.pdf#page=2), [Texas TSA policy](https://texastsa.org/wp-content/uploads/2026/10/Copyright-AI-and-Uniqueness-of-Student-Work.pdf) and [event review](../EventReview.md).

**Scope** · {n_display} visual, scene and configuration files, {public_audio} named ambient loops and {len(entries)-n_display-public_audio} native integration files. {included} of these are in Resources folders. Separate voice counts appear below. Review the actual build before deciding what it contains.

| Priority | Evidence in this snapshot | Decision still needed |
| --- | --- | --- |
| Audio | {legacy} tracked legacy voice clips in Resources. The [narration archive](../../Legacy/README.md) is outside the Unity project. Original recording terms are unverified.{media} Four original ambience loops are described in the [development log](../../DEVELOPMENT_LOG.md). | Hold unclear audio. Muting a clip does not exclude it from a Player. [Unity documents Resources inclusion](https://docs.unity3d.com/6000.5/Documentation/Manual/LoadingResourcesatRuntime.html). Verify each recording and any paid or synthetic voice separately. |
| People and ROOK | [Four earlier people and the robot](../../DEVELOPMENT_LOG.md) came from supplied Blender files. The [12 later characters](../Cast/README.md) cite [MakeHuman system assets]({makehuman}) and MPFB2. | Keep the original handoff, contributor records and written permissions. Match each used component. The [core-asset grant]({sources["mh"].publisher_terms}) does not establish rights over every completed character, motion or edit. |
| Prior room imports | Kenney {kits}. [Poly Haven models and scans](../../Room-asset-register.md). The publisher notices record [CC0]({CC0}) on these inputs. | Retain creator and acquisition evidence for each free input. The [Poly Haven licence]({sources["drill_press_01"].publisher_terms}) distinguishes assets from website media. Confirm what the event accepts even where a publisher permits reuse. |
| Print and fonts | {marks} use [OFL 1.1](https://openfontlicense.org/open-font-license-official-text/). The [Trail instrument source](../../../../scripts/RoomCheck/Trail/instrument.py#L{line}) rasterizes DIN Alternate Bold in `RidgeInstruments Print.png`. | Check the exact [font terms](https://www.apple.com/legal/sla/) for DIN or replace the lettering. No font files are listed in the reviewed Unity assets. Keep the pinned [font records](../Places/ArtSources.md#typography) and [OFL graphics guidance]({OFLLINK}). |
| Project-made collections | Five settings, galleries, window composites, equipment, treatments, hands, wardrobe, ROOK demonstrations, signs and debrief environment have traceable local sources. | Record human decisions, tests and AI assistance honestly. A new layout, attribution or minor edit does not establish original student work. Review the underlying model and font credits for every composite. |
| Software | Unity {EDITOR}. {len(packages)} distinct manifest or lock entries, {locked} locked. | {issues} Reconcile on the intended Editor before relying on these as installed versions. |

## Trace an item

1. Find the Unity path in [files.csv](files.csv). Follow its `source_id` to [sources.csv](sources.csv) for creator, source, licence evidence, adaptation, use and outstanding action. Follow `inputs` for upstream contributions. For example, the ROOK rig points back to the supplied heart-badge model, and each exported cast member names its source master.
2. `serialized_asset_guids` links to other reviewed rows by Unity GUID. `direct_source_inputs` groups those links by source. These are direct serialized references between mapped assets. They cannot resolve code-generated objects, prove visibility or recover every ingredient of an image. Check [window layers](../WindowArt/README.md), [earlier imports and outside ideas](../../Room-asset-register.md), [architectural references](../Places/ArtSources.md), [gallery references](../GalleryArt/README.md) and [clinical references](../ClinicalReview.md) separately.
3. Review [packages.csv](packages.csv) with Unity’s [manifest](https://docs.unity3d.com/6000.5/Documentation/Manual/upm-manifestPrj.html) and [lock-file](https://docs.unity3d.com/6000.5/Documentation/Manual/upm-conflicts-auto.html) guidance. {notices} exact package versions have recorded publisher licence fingerprints. Keep the appropriate [Companion]({COMPANION}), [Distribution]({DISTRIBUTION}) and third-party notices, including both OpenXR notices. [software.csv](software.csv) separates authoring and QA tools from runtime dependencies. Confirm actual versions and hardware for the final work.

## Reproduce locally

From the repository root, use Python 3.10 or newer. The [generator](../../../../scripts/PracticeSources/README.md) reads the Git index by default. Review new assets before updating its allowlist. No Unity launch, network or repository write is needed to check the records.

```sh
python3 -B scripts/PracticeSources/inventory.py --check
python3 -B scripts/PracticeSources/inventory.py --write
python3 -B scripts/PracticeSources/inventory.py --check --staged-report
```

The local write refreshes these five files only. The third command compares staged report and generator bytes after staging. Add `--head` to check a committed snapshot with the same generator. CSV fingerprint for this review is `{digest}`. It identifies the tables only, excluding code revisions, personal records and withheld media.
"""
