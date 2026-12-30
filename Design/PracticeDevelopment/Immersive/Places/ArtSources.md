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

| [Sketchfab, Small Cafe by dylanheyes](https://sketchfab.com/3d-models/small-cafe-0c4d6d98c48c46e6b71f2914fd049c8e) | A counter close to the entrance gives arriving visitors a clear destination. |

### Relay Hall

The roundel, station signs, neighborhood line map, food stalls, meal menus, illustrated posters, timetable graphics, wall clock, pram and shuttle were made for this practice scene. The route map links to Switchback, the Exchange and North Ridge. The shuttle goes through a short arrival and departure cycle beyond a glass screen. No station maps, train assets or food models were imported for these additions.

| Reference | Design observation |
| --- | --- |
| [Mix Interiors, Market Hall West End by FaulknerBrowns](https://www.mixinteriors.com/project/faulknerbrowns-transform-former-department-store-into-uks-biggest-food-hall/) | Place communal tables between stall fronts while preserving a wide circulation aisle. |
| [Aftonbladet, Seven Dials Market](https://www.aftonbladet.se/resa/a/xPX9yp/har-ar-londons-nya-matmarknad) | Long roof openings bring daylight into a deep hall. |
| [Sketchfab, Food Court by rmeliana](https://sketchfab.com/3d-models/food-court-aa400a528a874560962f28e7e7bf81a9) | Group seats around shared surfaces and room edges. |
| [Unity Asset Store, Japanese Izakaya](https://assetstore.unity.com/packages/3d/environments/japanese-izakaya-424872) | Repeating small kitchen objects helps convey service activity. |

### Parcel Exchange

The depot at Riverside has an original carton mark, wayfinding, dispatch screens and a local delivery timetable. The carton labels match the routes and van numbers on the wall schedule. The printed bars carry no real customer data. Both conveyor loops, both vehicles, the delivery desk, office, safety rails, packing tools, scale, pallet jack and warehouse structure were modeled in the practice source files. The references informed proportions, palette and layout.

| Reference | Design observation |
| --- | --- |
| [ArchDaily, Automated Warehousing Facility by AKDA](https://www.archdaily.com/797222/automated-warehousing-facility-akda) | Distinct loading, dispatch and storage areas let a worker orient quickly. |
| [Körber, Hamburg Allermöhe sorting hub](https://www.koerber.com/en/insights-and-events/case-studies/dhl-co-location) | Elevated transfer belts can serve the same hall as a lower sorting line. |
| [Sketchfab, Industrial Pallet Jack by Cygnos](https://sketchfab.com/3d-models/industrial-pallet-jack-b551fbc0682142bf834391071930386e) | The low forks, small steering wheels and raised handle give the jack its recognizable silhouette. |
| [Unity Asset Store, MetroSort warehouse](https://assetstore.unity.com/packages/3d/environments/industrial/metrosort-modular-warehouse-interior-exterior-433038) | Numbered bays and racks support an easy route between departments. |
