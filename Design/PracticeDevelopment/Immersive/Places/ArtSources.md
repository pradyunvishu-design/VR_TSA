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

### Fabrication Workshop

The North Ridge sign support links the island drawing, the inspection cell and the trail. It is a fictional prop, unsuitable for construction. A new articulated gauge moves behind the sealed observation window. Two five-blade fans turn above the occupied aisles. The isolated drills on the public floor stay still. The pegboards, cabinets, small tools, hearing protection, hard hats, drawings, safety signs, shelves and office are custom practice assets.

This room reuses the project’s CC0 Poly Haven [Drill Press 01 by Viktor](https://polyhaven.com/a/drill_press_01), [Bench Vice 01 by Antanas Kep and Yann Kervran](https://polyhaven.com/a/bench_vice_01), [Metal Tool Chest by John Hutcheson and Yann Kervran](https://polyhaven.com/a/metal_tool_chest), [Metal Stool 02 by Ulan Cabanilla](https://polyhaven.com/a/metal_stool_02) and [Adjustable Wrench by Mateusz Sadek](https://polyhaven.com/a/adjustable_wrench). The full names and licence record are in [the existing asset register](../../Room-asset-register.md) and [the field asset credits](../../../../New%20Unity%20Project/Assets/Practice/Art/Field/Credits.txt). The original files remain in place. The two tool chests nearest the south wall face into the room. The new vise mounting pads compensate for the low handle. For clearance checks and approximate previews the authoring tool reads the local copies. No extra copies of these models are included in the new FBX.

| Reference | Design observation |
| --- | --- |
| [ArchDaily, Tool Workshop Building by Marsino Arquitectura](https://www.archdaily.com/223309/tool-workshop-building-marsino-arquitectos-asociados) | Place an inspection area beside the work floor and leave clearance above machinery. |
| [Sketchfab, Workbench and cabinets by The Third Dimension](https://sketchfab.com/3d-models/pro-garage-workbench-cabinets-tool-wall-3d-d65d5ab46eff4effa98cda534ea1389c) | A tool wall and a task light make a workstation identifiable across a large room. |
| [Unity Asset Store, Industrial Robotic Arm](https://assetstore.unity.com/packages/3d/props/industrial/industrial-robotic-arm-99094) | A visible base and two articulated links make the motion easier to follow. |


### North Ridge

The walking surface carries nine hand-routed trails with paired shoe prints and compacted snow. The fir branches, talus, two glacial ridgelines, lookout deck, suspended cable car, skis, sleds and gabled refuge use custom geometry. The new winter map, stamped route number and painted wayfinding are original artwork for this practice build. The tea flasks carry the Switchback mark. The sign bracket is the same fictional part drawn in the workshop.

The older [Alpine asset credits](../../../../New%20Unity%20Project/Assets/Practice/Art/Alpine/Credits.txt) record the original refuge, procedural snow and Kenney vegetation. The new venue retains the original snow sprite, scene lights, shelter wind and collision boundaries. The earlier forest remains available as a fallback. The wind instrument, mitten and ribbons belong to the separate Trail interaction layer.

| Reference | Design observation |
| --- | --- |
| [ArchDaily, A Frame Ski Lodge by Måns Tham Arkitektkontor](https://www.archdaily.com/1005446/a-frame-ski-lodge-mans-tham-arkitektkontor) | A deep pitched roof gives a shelter a strong silhouette in snow. |
| [ArchDaily, Hammerfest Hiking Cabins by SPINN Arkitekter](https://www.archdaily.com/909952/hammerfest-hiking-cabins-spinn-arkitekter) | Timber, sheltered openings and framed views make a small room feel warm. |
| [Sketchfab, Snow Pine Tree by Stuffin3D.com](https://sketchfab.com/3d-models/snow-pine-tree-stylized-low-poly-free-cc0-c109ffb4f11244baaabc87289407ae88) | Keep patches of dark foliage visible below each snow-laden branch. |
| [Sketchfab, Snowy North American Chalet by ARTEL_3D_STUDIO](https://sketchfab.com/3d-models/snowy-north-american-chalet-cabin-low-poly-44ed4093f2904361898b9cbc3dcc1aa9) | Contrasting fascias and snow caps help distinguish a cabin from the tree line. |
| [Unity Asset Store, POLYGON Alpine Mountain by Synty](https://assetstore.unity.com/packages/3d/environments/landscapes/polygon-alpine-mountain-nature-biomes-3d-environment-art-by-synt-271620) | Vary the density of trees and break up white ground with rock and worn paths. |
