# PULSE training gallery

Practice-build development record. The gallery layer was created with AI assistance. Keep it separate from a competition submission that requires original student work.

## Scope

The [additive gallery layer](../../../../New%20Unity%20Project/Assets/Practice/Scripts/GalleryArt/GalleryDesign.cs) attaches to the original `PULSE - TRAINING LOBBY` root. The integration call is `GalleryDesign.Apply(lobby)` after `BindGalleryLettering(signs)` in the TrainingHub loader. The expected runtime path is `PULSE - TRAINING LOBBY/Gallery finishes/Gallery`.

The original circular gallery, sealed roof, light diffuser, response tree, planter, benches, doors, displays, clinical signs and player paths remain in the serialized scenes. The optional child adds finishes and decorative hardware. It creates no colliders and changes no original renderers. The guard checks the additive scene, source anchors, entrance positions and exhibit glass. It checks the art, its four metre markers and its material before showing it. Missing or mismatched art leaves the original lobby available.

- A 32-sided clerestory, bronze mitres, rift oak ceiling and soft daylight frame the skylight. The existing roof stays sealed. The clerestory and oculus simulate daylight with original gradient artwork and offline contact lighting.
- The tree keeps its original trunk, branches and amber crowns. A fitted bark surface, fan leaves, ferns and stones add a second level of detail. A narrow mint diffuser sits under the original planter wordmark. The three existing radial benches receive thin teal cushions.
- The five entrances keep their original windows and content. The fitted surrounds use one number, one original location symbol and the existing accent per destination. The central track is split to reduce obstruction of the high PULSE sign. From the exact centre of the arrival lane the original trunk still partially hides the middle exhibit. A few steps to either side reveal it.
- The two supply stations retain the original directory content and white crosses. The new layer adds brushed fittings and cabinet fronts. Two framed equipment studies face the west and east visitor walks.
- The separate hub systems own progress, certification, usable equipment, character activity and destination imagery. The gallery artwork includes no interactive controls or replacements for those systems.

## Mounting and activity coordinates

All values are in Unity metres with +Y up and +Z towards the middle exhibit. Station origins are centred on the floor. Each box below reserves 2.72 m of width and .96 m of depth. Present controls on local −Z and keep the player side accessible.

| Station | World origin (x, y, z) | Yaw | Suggested local target (x, y, z) |
| --- | --- | --- | --- |
| Progress | (−5.325, 0, −1.462) | −44° | (0, 1.47, −.32) |
| Kit | (5.325, 0, −1.462) | +44° | (0, .935, −.23) |

A player at station-local z −1.219 m has .739 m between the centre of their capsule and the reserved front. Three approaches per station were sampled. These are placement guides. Confirm real hand and controller reach in the integrated project.

| Visitor | World x, z waypoints | Suggested activity |
| --- | --- | --- |
| West | (−8.070, −1.692) → (−8.510, 1.841) → (−8.123, 4.801) → (−8.640, 6.400) | Walk towards the café, pause, return by the same path |
| East | (8.753, −2.157) → (8.551, 1.012) → (7.791, 4.827) | Pause facing the radio poster |
| Pair A | (4.461, 6.660) | Face Pair B |
| Pair B | (4.784, 5.612) | Face Pair A |
| Seated | (0, 7.400) | Face +Z on the middle bench at seat-top y .594 m |

The floor level used for the standing and walking anchors is y 0. A seated rig should align its seat contact point with the cushion. Its pelvis or root may be offset. The proposed walks keep the main approach to each portal free.

## Verification

The [authoring instructions](../../../../scripts/GalleryArt/README.md) reproduce the checks. Results below are from the installed package using an offline scene reader, ray intersections and Blender's native FBX reader.

| Check | Result |
| --- | --- |
| Source survey | 418 active lobby transforms and 9 active TrainingHub transforms. All five scenario titles, entrance positions and glass centres matched. |
| Clearance | 147 serialized floor obstacles, 5 runtime entrance volumes, 2 display reservations. The approach paths reached .646 m from the trigger faces before deliberate entry. The minimum visitor clearance to a static obstacle or reservation was 1.480 m. |
| Mesh probes | 137,849 rays in 39 tests across 20 approach or visitor lanes, five windows, label areas, both station footprints, seat and supply cabinets. The walk probes use a .30 m radius around the path, compared with the source .25 m controller radius. |
| Layer spacing | 14,282 applicable flat faces checked. No new overlapping, co-oriented pairs closer than 1.48 mm were detected. This test excludes organic foliage, twigs, small fasteners, non-planar faces and source-to-source overlaps. |
| Reimport | 26 mesh groups, 104,512 triangles, 220,256 vertices before Unity welding, largest group 56,672 vertices. Both UV sets, finish IDs, bounds and four metre markers passed. |
| Materials | Two 2048 × 2048 atlases, 229 light charts, one shared surface shader and existing grain map. Seven unique new metadata IDs. No imported cameras, lights, clips or colliders. |

The offline previews in `tmp/places-gallery` carry an explicit preview banner. Original scenery, existing wordmarks and location imagery provide visual context. The live UI, actors and headset are absent. These images cannot document a Unity Editor session.

## Unity capture list

Once Editor access is available, play **TrainingHub** and wait for the additive scene. Opening the lobby scene by itself skips the loader.

| Capture | Editor view | What to verify |
| --- | --- | --- |
| Arrival | Game view and Hierarchy with both scenes expanded | Existing tree, skylight and five framed entrances appear with the optional child. |
| Window | Game view from the right side of the tree | All five views are clear. Select a portal, return, then walk into the same entrance. |
| Planter | Scene view and Inspector on `Garden ledge` and the original plaque | The subtle underlight leaves the lettering exposed. Check the cushions at a seated headset height. |
| Directory | Scene view near the west cabinet | Labels, original white cross and brass fittings remain distinct. |
| Integrated hub | Game view, both station sides and the centre walk | Verify seated and standing reach, actors clear of thresholds, stable lighting, and both eyes in a headset. |
| Fallback | Hierarchy and Game view after temporarily deactivating only `Gallery finishes` during Play | The source architecture and interaction surfaces remain in place. Re-enable before leaving Play. |

Actual Play Mode, stereo rendering, target-device frame time and locomotion still require Unity verification.

## Sources and permissions

The geometry, hand-specified profiles, graphic marks, field kit, radio, daylight treatment and surface placement are defined in [the gallery authoring files](../../../../scripts/GalleryArt). The existing project supplies its PULSE mark, original lobby, scenario names, wordmark, location views and venue shader. Proxy faces, source photographs and source text textures are excluded from the new FBX and print atlas. This layer adds no purchased or downloaded mesh, photograph, sound or third-party logo.

DM Sans by Colophon Foundry, Barlow Condensed by Jeremy Tribby, and Fraunces by Undercase Type, Phaedra Charles and Flavia Zimbardi are rasterized into the artwork. The [shared typography record](../Places/ArtSources.md#typography) links the pinned upstream sources and SIL Open Font License 1.1 texts. Font binaries stay in the local authoring cache.

The following references informed the design. No model data or images were imported from them.

| Reference | Applied observation |
| --- | --- |
| [Center for Health by Dorte Mandrup](https://www.archdaily.com/1038913/center-for-health-dorte-mandrup?ad_medium=gallery) | Timber overhead and diffuse light help a tall medical space feel welcoming. |
| [HKU Medical School Lobby by Atelier Nuno](https://www.archdaily.com/927036/hku-medical-school-lobby-atelier-nuno-architects) | Give visitors places to pause along the edge of the circulation route. |
| [KAAN Architecten’s Education Center at Erasmus MC](https://www.archdaily.com/629814/learn-d-a-film-about-the-poetry-of-light-and-space-at-kaan-architecten-s-education-center) | A daylight-filled central court lets visitors find their bearings. |
| [Medical Center Reception by RaynaudL on Sketchfab](https://sketchfab.com/3d-models/medical-center-reception-baking-09f863957c494e45871a629a1f258cff) | Keep signs readable against a recessed panel and bake soft lighting into the surrounding structure. |
| [Hospital Reception & Corridor on Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/hospital-reception-corridor-400792) | Carry consistent lower-wall trims through the room to establish eye level and scale. |
