# PULSE role and weather clothing

These 35 Cycles frames show actual reimported FBXs after each garment mesh was rebound to the matching body’s bones. Each outfit adds one skinned renderer at the selected distance. Lighting, camera and review poses come from the Blender test fixture. The Unity Editor remains unverified.

[Reimport checks](WardrobeChecks.md) · [Asset hashes](WardrobeSHA256SUMS) · [Cast overview](README.md) · [Joint and UV map](BoneMap.md)

## Adult uniforms and outerwear

The everyday trousers, shirts, proportions and hair distinguish the seven adult wearers. The café team wears dark canvas with a split hem, crossed straps, pockets and a towel. The working floors use high-visibility panels, contrast bands, an ID tab, open safety spectacle frames and a hard hat. The winter shell has a fitted collar, articulated sleeves, zipper, knit cap and separate cuffs.

| Wearer | Service staff | Working floors | North Ridge |
| --- | --- | --- | --- |
| Amara | ![Amara in service apron](Outfits/Amara-Cafe-front.jpg) | ![Amara in industrial gear](Outfits/Amara-Work-front.jpg) | ![Amara in winter layers](Outfits/Amara-Cold-front.jpg) |
| Olivia | ![Olivia in service apron](Outfits/Olivia-Cafe-front.jpg) | ![Olivia in industrial gear](Outfits/Olivia-Work-front.jpg) | ![Olivia in winter layers](Outfits/Olivia-Cold-front.jpg) |
| Sofia | ![Sofia in service apron](Outfits/Sofia-Cafe-front.jpg) | ![Sofia in industrial gear](Outfits/Sofia-Work-front.jpg) | ![Sofia in winter layers](Outfits/Sofia-Cold-front.jpg) |
| Evelyn | ![Evelyn in service apron](Outfits/Evelyn-Cafe-front.jpg) | ![Evelyn in industrial gear](Outfits/Evelyn-Work-front.jpg) | ![Evelyn in winter layers](Outfits/Evelyn-Cold-front.jpg) |
| Ethan | ![Ethan in service apron](Outfits/Ethan-Cafe-front.jpg) | ![Ethan in industrial gear](Outfits/Ethan-Work-front.jpg) | ![Ethan in winter layers](Outfits/Ethan-Cold-front.jpg) |
| Marcus | ![Marcus in service apron](Outfits/Marcus-Cafe-front.jpg) | ![Marcus in industrial gear](Outfits/Marcus-Work-front.jpg) | ![Marcus in winter layers](Outfits/Marcus-Cold-front.jpg) |
| Daniel | ![Daniel in service apron](Outfits/Daniel-Cafe-front.jpg) | ![Daniel in industrial gear](Outfits/Daniel-Work-front.jpg) | ![Daniel in winter layers](Outfits/Daniel-Cold-front.jpg) |

## Family outerwear

Only the cold-weather meshes are present for Maya, Noah, Ava and Lucas. Their original low-top shoes are covered by boots fitted to the sole and ankle of each model. Isla stays indoors in her supplied sleepwear.

| Maya | Noah | Ava | Lucas |
| --- | --- | --- | --- |
| ![Maya in winter layers](Outfits/Maya-Cold-front.jpg) | ![Noah in winter layers](Outfits/Noah-Cold-front.jpg) | ![Ava in winter layers](Outfits/Ava-Cold-front.jpg) | ![Lucas in winter layers](Outfits/Lucas-Cold-front.jpg) |

## Close checks

| Safety frames and helmet | Secured hair at the rear | Crossed straps | Apron stride |
| --- | --- | --- | --- |
| ![Amara behind safety frames](Outfits/Amara-Work-face.jpg) | ![Sofia under her hard hat](Outfits/Sofia-Work-back.jpg) | ![Amara’s straps](Outfits/Amara-Cafe-back.jpg) | ![Marcus walking](Outfits/Marcus-Cafe-walk.jpg) |

| Maya’s braid and collar | Olivia’s adjusted footwear | Ava seated |
| --- | --- | --- |
| ![Braid clearance](Outfits/Maya-Cold-back.jpg) | ![Winter boots](Outfits/Olivia-Cold-side.jpg) | ![Seated jacket and trousers](Outfits/Ava-Cold-sit.jpg) |

| Loading floor · RoadPressure 24 | Workshop · WorkshopDistress 48 | Trail · TrailDistress 31 |
| --- | --- | --- |
| ![Ethan with workwear](Outfits/Ethan-Work-RoadPressure-24.jpg) | ![Evelyn with the dressing test](Outfits/Evelyn-Work-WorkshopDistress-48.jpg) | ![Amara’s exposed fingertips](Outfits/Amara-Cold-TrailDistress-31.jpg) |

## What changed

- The source files remain intact. The export tucks the shoulder and short-sleeve underlayers into the original shirts, extends the hidden infant bootie join and gives long hair clearance over the back and collar.
- The separate wardrobe assets use measured sections from the exported bodies. The panel shapes, textiles, geometric mountain mark, workwear hardware and eyewear were built with the project’s AI-assisted Blender pipeline. No purchased material or external outfit pack was added. The [base character sources](README.md#source-and-reuse-record) still apply.
- The work and winter meshes cover parts of the original model with a third UV channel. A different second UV channel retains the hand and forearm data. All visible adult fingers stay available for the simulation. Open spectacle frames keep the eyes readable on a cutout shader. The field clothing is a visual simulation and carries no equipment certification.
- The profile and movement checks cover both mesh levels. Full-weight reach samples do not guarantee clearance while blending, rotating the head, handling tools, sitting on the actual furniture or changing distance.

## Unity documentation to capture

1. In **Project → Assets → Practice → Resources → PulseWardrobe**, expand one adult and one child FBX. Capture the paired mesh levels, the one shared atlas and the absence of adult roles on the younger model.
2. In a room’s **Hierarchy**, select the wardrobe renderer and its matching body. Capture both **Skinned Mesh Renderer** inspectors, the shared skeleton and the active level. Confirm the overlay follows the wearer during a turn.
3. Show an apron wearer walking in the café, a helmeted worker during the covered forearm case and a hiker showing the affected fingers. Capture each from the player’s view and then from behind. Inspect the brim, hair, collar, cuffs and footwear during motion.
4. Disable the optional renderer in the test fixture and reset its matching body mask. Confirm the complete everyday body remains visible. Record the draw count and frame time with several actors in view.
