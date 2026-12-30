# PULSE practice art sources

This is a development record for the AI-assisted practice build. The team should keep it separate from an entry that requires original student work. Reviewing an asset’s licence is a different question from checking the competition rules.

## What the venue pass adds

The source files in `scripts/Places` define the geometry, joinery, decorative surfaces, signs, illustrations and lighting. They export editable Blender FBX geometry, a per-room print sheet and a diffuse lighting atlas. The shared surface texture comes from periodic numerical noise, wood grain, stone chips and cloth weave. No photographs or downloaded mesh packs are embedded in the new venue models. Existing actors, food props, medical equipment, scenario scripts and lobby assets retain their earlier provenance.

For Switchback Coffee, the artwork includes the folded-ridge mark, an illustrated walk through North Ridge, a mountain contour print, the Outcrop journal, a Thursday book-club poster, a two-page walking story, shopfront names, menus and price boards. The new architectural elements include the reading booths, pram, curved timber chairs, baked-goods case, coffee equipment, storefront glazing and street scenery. They are constructed from geometric profiles in the authoring scripts. The van carries the same Parcel Exchange name found in another exercise.

## Typography

These fonts were obtained from the original Google Fonts repository at revision `d50d12f162efc7bde4ce60f64b03949c56c9f317`. The desktop authoring tool uses them to draw fixed lettering into the print sheets. The font files stay in local scratch storage and are absent from the Unity project. Their upstream licence files identify each as SIL Open Font License 1.1. The [OFL FAQ on logos, posters and signs](https://openfontlicense.org/ofl-faq/) covers artwork created with OFL fonts.

| Face | Designers credited by the upstream metadata | Upstream files |
| --- | --- | --- |
| Fraunces | Undercase Type, Phaedra Charles and Flavia Zimbardi | [Source](https://github.com/google/fonts/tree/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/fraunces) · [OFL](https://raw.githubusercontent.com/google/fonts/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/fraunces/OFL.txt) |
| DM Sans | Colophon Foundry | [Source](https://github.com/google/fonts/tree/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/dmsans) · [OFL](https://raw.githubusercontent.com/google/fonts/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/dmsans/OFL.txt) |
| Barlow Condensed | Jeremy Tribby | [Source](https://github.com/google/fonts/tree/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/barlowcondensed) · [OFL](https://raw.githubusercontent.com/google/fonts/d50d12f162efc7bde4ce60f64b03949c56c9f317/ofl/barlowcondensed/OFL.txt) |

The complete expected SHA-256 for each font is in `scripts/Places/printwork.py`. The tool checks those values before rasterizing.

## Architectural inspiration

The following references informed the café’s material palette and lighting. The images, plans, models and text remain with the publishers.

| Reference | Design observation |
| --- | --- |
| [Marazzi, literary café by Alessandro Pasinelli Studio](https://www.marazzigroup.com/blog/horeca-cafe-litteraire/) | Glazed ceramic, stone and lower bookshelves separate the reading area from service. |
| [Azulcer, Sweet Gourmet](https://azulcer.com/project/sweet-gourmet) | Green tile and warm leather can balance a pale counter under pendant lighting. |
| [Architectural Record, Cafebrería El Péndulo San Ángel by Eduardo Aizenman](https://www.architecturalrecord.com/articles/14150-cafebrer%C3%ADa-el-p%C3%A9ndulo-san-angel-by-eduardo-aizenman) | Slatted ceilings, planting and tall glazing let a large reading hall retain smaller places to sit. |
