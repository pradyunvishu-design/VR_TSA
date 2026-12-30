# PULSE · Desktop care camera rehearsal

**Offline Blender reimports, 16:9.** These are camera studies for the six seeded desktop cases. No Unity capture, headset evaluation or medical validation took place here.

## Relay Hall · Same pose, two sightlines

The original rear camera hid the responder's entire fist behind Evelyn. Cutting to the side at the same focus height reveals a strip of the teal glove in **all 15 sampled poses**. The torso still covers most of the glove. Both revised shots stay on the same side so the screen direction holds across the cut.

| Previous position | Revised position |
| --- | --- |
| ![Blender reimport, torso hides the fist](Blender-thrusts-before.jpg) | ![Blender reimport, glove becomes visible beside the torso](Blender-thrusts-after.jpg) |
| Fist · (4.62, 1.52, 1.55) · 0 of 6,733 projected pixels visible | Fist · (5.75, 1.22, 1.17) · 2,367 of 6,860 visible |
| ![Blender reimport, previous open palm angle](Blender-backblows-before.jpg) | ![Blender reimport, revised open palm angle](Blender-backblows-after.jpg) |
| Palm · (4.07, 1.52, 1.17) · 100% visible | Palm · (5.63, 1.52, 1.17) · 100% visible |

All four frames use the same supplied character, posed at distress frame 36 with no extra reaction. The palm uses the fitted bend and the fist uses the upright pose. [Gloves.csv](Gloves.csv) measures occlusion against the dressed body at 5%, 25%, 50%, 75% and 95% of the clip, each with three reaction angles. One ray per projected pixel centre on a 1920 × 1080 grid gives **31.3–39.3%** visibility for the revised fist. JPEGs are uncropped 1152 × 648 Cycles previews with reconstructed room materials, the field glove and seats 15–16. Lighting is approximate. Other moving actors, held lunch props, approach strokes, overlays and UI are omitted.

## Marks at rest

World XYZ metres. The neutral reimport assumes the actor faces −Z with a level floor. The runtime derives the direction from the actor. Use the actual sockets for close views. Positions in [Clearance.csv](Clearance.csv) are medians across poses.

| Venue | Run · seed | Lead | Feet | Assessment eye |
| --- | --- | --- | --- | --- |
| Switchback | Prepare · 180 | Evelyn | (3, 0, −21) | (2.80, 1.49, −22.45) |
| Parcel | Prepare · 1847 | Daniel | (−3, 0, −15) | (−3.20, 1.49, −16.45) |
| Workshop | Prepare · 180 | Evelyn | (3, 0, −21) | (2.80, 1.49, −22.45) |
| North Ridge | Prepare · 180 | Evelyn | (3, 0, −21) | (2.80, 1.49, −22.45) |
| Switchback | Coach · 41 | Amara | (3, 0, −21) | (2.80, 1.49, −22.45) |
| Relay Hall | Assessment · 655 | Evelyn | (4.85, 0, 0.70) | (4.65, 1.49, −0.75) |

- **Parcel.** The longer arrival at (−3, 1.52, −17.35) puts the operator inside the cart. Tracking horizontal head motion would cross the worktop in two of five poses on either side. Anchor the eye to the feet. The revised arrival shares the assessment position.
- **Café.** Keep the closed zipper eye through pickup. Deriving a fresh camera position from the opening flap would move the lens with the garment.
- **Workers.** The pressure view follows the pad normal. The default tourniquet pointer uses body facing while the physical band uses the fitted arm normal. The closer camera projects that normal onto the floor, moves 0.76 m along it and rises 0.42 m. [Hardware.csv](Hardware.csv) shows mean visible rod area rising from 1,198 to 1,810 pixels on Daniel and 1,221 to 1,838 on Evelyn over five poses and four rod angles. Both forward fallback views clear the fixtures.
- **Workshop.** The preferred worktop position puts the eye at (3.90, 1.54, −21). All 27 control samples, including the lid arc, clear the room geometry. An occupied berth can change placement. Confirm the actual berth, shelf pickup and moving handle visibility in Unity.
- **Relay Hall.** Evelyn stands. [Seating.csv](Seating.csv) identifies all four seated guests. Olivia reads the menu 4.76 m away and is the only seat inside the estimated sight test. This uses a fixed 1.30 m sight height and seat axis. Live head positions, physics and audio determine awareness.

## Reproduce

Use the [Places environment](../../../../scripts/Places/README.md), the [ShowcaseLens dependencies](../ShowcaseLens/README.md), the supplied FBXs and the local .NET 8 toolchain. From the repository root run

```sh
tmp/places-py/bin/python -B scripts/CareLens/check.py
tmp/places-py/bin/python -B scripts/CareLens/render.py
```

The first command recompiles the visit and floor probes and compares four CSVs. The second validates the JPEG sizes, source tags and tonal ranges. For intentional updates, run `check.py --write`, then `render.py --render`, review the four PNGs in `tmp/lens-care-study/` and run `render.py --write`.

The 27 selected groups cover 99 placements with nine floor probes, a 0.28 m footprint, 13 vertical probes and 15 near-plane rays per placement. All 887 sight rays to sampled anchors cleared static fixtures. Clearance includes comparative views and failed cart controls. The route gap measures distance to programmed lane centres, other patient marks and seats. The frame margin applies to sampled anchors only. The separate 290 centred pointer trials include comparison views and use the desktop selection model. Check body orientation, animated contact timing, moving visitors and safety of the final cuts during Editor playback.
