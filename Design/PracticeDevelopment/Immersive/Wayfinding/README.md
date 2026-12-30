# PULSE • room wayfinding

These comparisons use the same room, eye point and lighting on both sides. The left image is the previous configuration. The right image includes the installed Wayfinding model. They are **offline Blender reimports rendered with the project’s CPU preview**, with the [same limitations as the venue review](../VenueReview/README.md). Neither view is a Unity capture.

## What changed

- The [reverse of each return panel](Switchback-Exit.jpg) now faces the returning player with clear lettering, an entrance symbol and an illustration of the gallery tree. The [southern approach](Switchback-Front.jpg) retains its original live label. Check the [whole café](Switchback-Arrival.jpg) for sightlines.
- Both [backs of the response carts](Switchback-Cart.jpg) identify the kit. The [original equipment labels](Switchback-Kit.jpg), tools, case, worktop and casters stay in place. New enamel panels, side vents, brackets and release hardware sit below the work surface.
- Each public counter gets a different fitted base and sign. Compare the [coffee ledge](Switchback-Ledge.jpg), [family lunch counter](RelayHall-Ledge.jpg), [collection counter](ParcelExchange-Ledge.jpg), [parts drawers](Fabrication-Ledge.jpg) and [map supply counter](NorthRidge-Ledge.jpg).
- The [trail diagram](NorthRidge-Map.jpg) uses the existing raised line and heading over a newly illustrated contour background. The [register](NorthRidge-Forms.jpg) keeps its original shelf, heading and paper. Both have timber surrounds.

## Runtime and verification

`VenueWayfinding.Apply(PracticeRoom room)` mounts the visible modules once after room activity setup. It skips changed or missing fixtures. `ValidatePack(out string problem)` checks the asset, survey and material. The implementation reuses the imported meshes, one shared material and the Places surface shader. It creates no new colliders, triggers, lights, narration, per-frame callbacks or interaction rules.

| Location | Visible groups | Added triangles with both carts in the view |
| --- | ---: | ---: |
| Switchback | 4 | 5,934 |
| Relay Hall | 4 | 5,922 |
| Parcel Exchange | 4 | 5,896 |
| Fabrication | 4 | 5,882 |
| North Ridge | 6 | 7,156 |

The model contains 9,612 unique triangles across nine modules. The two carts instance the same mesh. The 1,024 px square print sheet has a six-pixel bleed band on every plate. Baked corner shading requires no new lightmap. No frame rate is inferred from these counts.

The maximum visual extension per side beyond the earlier fixture bodies is 4 mm on the ledges, 11.5 mm on a cart, 13.5 mm on the route board, 11 mm at the register and 28.5 mm in depth on the return panel’s lower trim. Travel and selection continue to use the existing bodies. Eye-height checks at 1.18 and 1.65 m covered 1,350 unobstructed rear probes, 1,350 clear front probes and 476 surrounding label probes with unchanged visibility. The geometry check found no same-facing overlapping planes within its 0.17 mm and 0.1 mm tolerances. All 216 synthetic FBX transform fits passed. These are offline geometry checks. Confirm actual text, occlusion, controls, frame time and props in Unity.

For a genuine checkpoint, enter each room, open **Hierarchy → Location art → Wayfinding** and select the relevant renderer. Capture Game view from the reverse of the return slab and the case side of the cart. Check the original portal selection from each side, pick up the case and inspect the map and register from seated height.

## Production and credits

The models, joinery, destination artwork, equipment symbols, trade symbols, contour print and print layout were authored for this AI-assisted practice build. They use the project's existing procedural mesh and baking tools. The illustration depicts the project gallery. No third-party media or new font files were downloaded. Rasterized type uses the existing Fraunces, Barlow Condensed and DM Sans caches. The sources, authors and SIL Open Font Licenses are listed in [Places art sources](../Places/ArtSources.md). The visible project assets retain their documented provenance. This record grants no competition eligibility.

From the repository root, use the same offline Python environment as the venue review.

```sh
python -B scripts/Wayfinding/check_package.py
python -B scripts/Wayfinding/check_mounts.py --installed
python -B scripts/Wayfinding/comparison.py --installed --rooms 0 1 2 3 4 --shots Ledge --pairs --width 984 --aa 2
```

For fresh scratch geometry, run `python -B scripts/Wayfinding/build_wayfinding.py`. Add `--install` only to update this family’s imported FBX, atlas and material. Paired previews go to `tmp/venue-review/wayfinding` by default. Use `--proof` to intentionally replace archived comparisons. The other archived runs use `--rooms 0 --shots Exit Front Cart Kit Arrival` and `--rooms 4 --shots Map Forms`.
