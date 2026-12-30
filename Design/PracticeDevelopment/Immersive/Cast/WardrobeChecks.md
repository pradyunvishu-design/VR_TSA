# Wardrobe reimport checks

Blender rebound 25 fitted outfits to their matching bodies and evaluated 17,349 outfit poses at both mesh levels. The eleven garment FBXs and one shared 512 × 512 texture total 5.67 MiB on disk.

The checks cover the shared skeleton and bind matrices, neutral pose, maximum weights, two UV channels on each garment, clinical and wardrobe mask separation on each body, central eye sightlines and finite animated positions. A pose in this table represents one wearer and outfit pair. Shared source poses also occur in the body tests.

| Wearer | Outfit | Near tris | Far tris | Source tracks | Poses |
| --- | --- | ---: | ---: | ---: | ---: |
| Amara | Cold | 3972 | 1278 | 12 | 759 |
| Amara | Work | 3084 | 890 | 19 | 1204 |
| Amara | Cafe | 2266 | 460 | 6 | 400 |
| Ava | Cold | 5098 | 1558 | 3 | 202 |
| Daniel | Cold | 3972 | 1278 | 12 | 759 |
| Daniel | Work | 3084 | 890 | 19 | 1204 |
| Daniel | Cafe | 2266 | 460 | 6 | 400 |
| Ethan | Cold | 3972 | 1278 | 12 | 759 |
| Ethan | Work | 3084 | 890 | 19 | 1204 |
| Ethan | Cafe | 2266 | 460 | 6 | 400 |
| Evelyn | Cold | 3972 | 1278 | 12 | 759 |
| Evelyn | Work | 3084 | 890 | 19 | 1204 |
| Evelyn | Cafe | 2266 | 460 | 6 | 400 |
| Lucas | Cold | 5098 | 1558 | 3 | 202 |
| Marcus | Cold | 3972 | 1278 | 12 | 759 |
| Marcus | Work | 3084 | 890 | 19 | 1204 |
| Marcus | Cafe | 2266 | 460 | 6 | 400 |
| Maya | Cold | 5098 | 1558 | 3 | 202 |
| Noah | Cold | 5098 | 1558 | 3 | 202 |
| Olivia | Cold | 5098 | 1558 | 12 | 759 |
| Olivia | Work | 4210 | 1170 | 19 | 1204 |
| Olivia | Cafe | 2266 | 460 | 6 | 400 |
| Sofia | Cold | 3972 | 1278 | 12 | 759 |
| Sofia | Work | 3588 | 998 | 19 | 1204 |
| Sofia | Cafe | 2266 | 460 | 6 | 400 |

These are offline geometry checks and targeted visual samples. They cannot guarantee clearance for every motion blend, accessory, body contact or camera angle. Inspect the [wardrobe frames and Unity checklist](Wardrobe.md) before deployment.
