# Player viewpoint review • pre-trim baseline

These are **offline Blender FBX reimports rendered by a CPU ray caster** for the AI-assisted PULSE practice build. They show project geometry and selected props in an early, quiet moment before an incident. They are unsuitable as Unity screenshots or evidence of a headset test. This folder preserves what prompted the subsequent changes, even if the current build has since moved on.

## Highest priority findings

1. A player walking back from the main hall sees a blank teal rectangle. Compare [arrival](Switchback-Reimport-Arrival.jpg), [seated arrival](Switchback-Reimport-Seated.jpg) and [approach from the north](Switchback-Reimport-Exit.jpg). The latter looks from (5.50, 1.65, −1) to (8, 1.50, −5). The portal centre is x = 8.04 in Switchback and x = 8 elsewhere. Its only label at z = −5.12 sits behind the slab. Put matching lettering on the north face and preserve the southern inscription.
2. The same problem affects the [response cart front](Switchback-Reimport-Kit.jpg) and [back](Switchback-Reimport-KitNorth.jpg). The centre of each 2.62 × 2.05 m cart has a clear front label, although the portable case faces the opposite approach. For all five rooms, all three fixtures and eye heights 1.18 and 1.65 m, the 30 north label-centre rays hit opaque geometry and all 30 south rays were clear. Add a rear identifier and equipment detailing below the work surface. Keep the case, trays and emergency tools accessible.
3. The shared [public counter](Switchback-Reimport-Reading.jpg) uses two featureless supports and a slab. It stands out most at the [trail map](NorthRidge-Reimport-Lookout.jpg). Give it the finishes of the adjoining architecture. Frame the existing [route board](NorthRidge-Reimport-Centre.jpg) and [register](NorthRidge-Reimport-Register.jpg) in the same timber as the hut. Preserve their map and paper positions.
4. Check props from a low side angle. In this baseline the two north [pickup cups](Switchback-Reimport-Orders.jpg) sit about 16–17 mm above their supports, as do the incoming [lunch trays](RelayHall-Reimport-Deli.jpg). Both [collection parcels](ParcelExchange-Reimport-Dispatch.jpg) sink 12.5 mm into their trolleys. These estimates use the rotated local mesh bounds and scaling in RoutineProps. A branch using the auxiliary counter already aligns from the measured bounds. Recheck cup prints, food and grips after grounding the pickup poses. Keep the [workshop inspection plate](Fabrication-Reimport-Island.jpg) separate from the vise.

## What to keep and what to check live

The Switchback [bakery](Switchback-Reimport-Bakery.jpg) leaves 20 mm of depth clearance between the inherited observer sill and the counter. No need to move the display or window. Pendants screen about 8% of the main nameplate area from [the service approach](Switchback-Reimport-Service.jpg), dropping to 2% at pickup. From the south response station the simulation sign and lamps obscure 41% of the board. This affects a distant, off-axis view. Keep the nearer overhead equipment identification.

The [Relay Hall aisle](RelayHall-Reimport-Aisle.jpg) warrants a live exposure check. Looking from (−0.70, 1.65, −7.16) toward (−5.35, 1.65, −3.35), 4.66% of 256 × 144 CPU samples reached white in all channels, against 0.39% at its entrance. Check the skylight reflection, fine floor joints, readable labels and contrast around hands in the actual Game view and headset before adjusting lighting.

## Reproduce

Run from the repository root in the offline Places Python environment with Blender bpy, NumPy, SciPy, Pillow, PyYAML and Embreex. The venue printwork font cache must already be present. Commands read the **current** project and can therefore reflect subsequent corrections. The second command writes scratch previews under `tmp/venue-review`. Add `--proof` only if intentionally replacing the archived JPEGs.

```sh
python -B scripts/VenueReview/audit.py
python -B scripts/VenueReview/views.py --rooms 0 1 2 3 4 --shots review --width 1248 --aa 2
```

The scripts apply VenueDesign's cladding exclusions to serialized renderers, reconstruct retained props from original meshes, calibrate the imported venue and activity geometry, and mount field tools and both cases. They model the branch where both errands use their north stations. The desktop arrival uses the serialized feet, 1.65 m camera offset, −14° yaw and 70° vertical field at 16:9. The seated variant lowers this camera by 0.47 m. Other inspection positions are given in `scripts/VenueReview/views.py`.

Limitations include approximate legacy font metrics, imported axes for OBJ props, fixed poses for activity fixtures, a simple sky, approximate retained-prop lighting and uncompressed textures. The proofs omit people, held props, hands, UI, moving carts, the optional recovery stand, weather particles, incident effects, live shadows on the architecture and headset optics. Contact probes sample lowest vertices, so a bowl rim, recessed dish or hanging tool requires visual judgment. No additional external art was obtained. See [venue and font credits](../Places/ArtSources.md), [room activity](../SceneActivity.md) and [field equipment](../FieldKit/).

## Follow-up • 30 December 2026

The six primary pickup poses in Switchback, Relay Hall and Parcel Exchange were corrected after the inspection above. The archived images show the earlier state. Running `python -B scripts/VenueReview/grounding.py` against the corrected pose values measured a 0.76–1.26 mm clearance above the supporting meshes. The café check ignores cup prints so it cannot accidentally accept a thin decorative ring as a worktop. Other decorative items and moving grips need separate checks. See the development log for the subsequent wayfinding work.
