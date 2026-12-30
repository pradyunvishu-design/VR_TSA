# Reimport and deformation checks

The Python verifier reopened each exported FBX in Blender and checked the hierarchy, skin weights, shape defaults, three UV sets, two mesh levels, atlas and neutral pose. Each pose count includes the rest pose and, for standing characters, a walk and a seated pose. Age-eligible source clips were sampled on both skinned mesh levels. Workshop clearances use the sleeve mask crossing at 24% of the distance from elbow to wrist. The clearance column gives the smallest gap between the clipped edge and the inscribed circle of the 18-sided dressing, using its actual radius profile.

| Character | Years | Barefoot m | Near tris | Far tris | Source clips | Tested poses | Max cuff edge mm | Min clearance mm | FBX + PNG MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Amara | 34 | 1.727 | 35381 | 8031 | 36 | 2276 | 67.9 | 14.7 | 4.73 |
| Ava | 8 | 1.27 | 31156 | 7015 | 3 | 202 | — | — | 4.64 |
| Daniel | 52 | 1.778 | 30123 | 6834 | 36 | 2276 | 68.2 | 16.6 | 4.50 |
| Ethan | 28 | 1.829 | 29438 | 6786 | 36 | 2276 | 65.2 | 22.0 | 4.32 |
| Evelyn | 58 | 1.651 | 35454 | 8161 | 36 | 2276 | 79.0 | 3.5 | 4.58 |
| Isla | 0.75 | 0.711 | 26771 | 5927 | 0 | 1 | — | — | 3.64 |
| Lucas | 6 | 1.168 | 31191 | 7043 | 3 | 202 | — | — | 4.43 |
| Marcus | 39 | 1.88 | 31925 | 7008 | 36 | 2276 | 64.3 | 25.3 | 4.42 |
| Maya | 16 | 1.626 | 31423 | 6957 | 3 | 202 | — | — | 4.41 |
| Noah | 15 | 1.702 | 35440 | 8242 | 3 | 202 | — | — | 4.75 |
| Olivia | 26 | 1.6764 | 38512 | 8736 | 36 | 2276 | 59.1 | 23.4 | 5.10 |
| Sofia | 42 | 1.626 | 31434 | 7175 | 36 | 2276 | 70.1 | 12.4 | 4.80 |

The clip count includes separately authored tracks with the same take name in different source rigs. These geometry checks cover deformation and mask clearance in Blender. They cannot establish Unity import correctness, render-pipeline compatibility, headset performance, interaction reachability, clinical accuracy or competition eligibility.
