# PULSE venue measurements

Offline estimates from Blender FBX reimports and the compiled cell planner. The arrows compare original and proposed import layouts. Fabrication stays unchanged. These figures describe only the five venue art files.

## Installed files

| Venue | Opaque + glass | Vertices | Triangles | Mesh MiB | PNG MiB | Lights / shadowed |
|---|---|---|---|---|---|---|
| Switchback | 21 + 2 | 156,626 | 84,082 | 7.05 | 3.81 | 3 / 1 |
| RelayHall | 25 + 4 | 111,042 | 60,250 | 5.00 | 3.77 | 3 / 1 |
| ParcelExchange | 32 + 3 | 63,464 | 34,164 | 2.86 | 3.91 | 2 / 1 |
| Fabrication | 21 + 4 | 101,330 | 53,684 | 4.56 | 3.87 | 6 / 1 |
| NorthRidge | 26 + 1 | 272,688 | 108,978 | 12.07 | 6.45 | 2 / 1 |

Mesh estimates use 44 bytes per split vertex and six per triangle. PNG files include the shared 1024² grain sheet in each row. Lights count enabled scene components whose parents are active.

Per venue the 2048² daylight chain uses 5.33 MiB at BC7 or ASTC 4×4. With 8 bpp grain and an automatic print format modeled at 4 or 8 bpp, the three texture chains total 9.33 or 12.00 MiB. A four-byte fallback for all three totals 48.00 MiB. The import plan keeps these payloads unchanged.

## First desktop view

| Venue | Candidate draws | Triangles |
|---|---|---|
| Switchback | 19 → 18 | 71,154 → 64,842 |
| RelayHall | 25 → 24 | 50,768 → 47,532 |
| ParcelExchange | 29 → 27 | 30,702 → 27,260 |
| Fabrication | 22 → 22 | 41,054 → 41,054 |
| NorthRidge | 25 → 22 | 104,694 → 98,063 |

## All route probes

| Venue | Probe | Draws | Mean triangles | Reduction | p95 triangles | Poses with more triangles | Largest increase |
|---|---|---|---|---|---|---|---|
| Four proposed | 29,376 poses | 14.9 → 11.4 | 45,136 → 33,360 | 26.1% | 87,258 → 71,871 | 0.43% | 8,616 |
| All five | 36,720 poses | 14.3 → 11.5 | 41,038 → 31,617 | 23.0% | 80,964 → 68,808 | 0.35% | 8,616 |

## Routes and incident positions

| Venue | Probe | Draws | Mean triangles | Reduction | p95 triangles | Poses with more triangles | Largest increase |
|---|---|---|---|---|---|---|---|
| Switchback | Desktop 1.18 | 13.1 → 9.6 | 47,837 → 35,167 | 26.5% | 72,474 → 63,276 | 1.09% | 7,838 |
| Switchback | Desktop 1.65 | 13.2 → 9.7 | 48,112 → 35,264 | 26.7% | 72,474 → 62,830 | 1.14% | 5,832 |
| Switchback | Stereo 1.18 | 13.3 → 9.5 | 47,995 → 34,738 | 27.6% | 72,474 → 62,560 | 0.93% | 5,832 |
| Switchback | Stereo 1.65 | 13.3 → 9.5 | 48,062 → 34,789 | 27.6% | 72,474 → 61,132 | 1.09% | 5,832 |
| RelayHall | Desktop 1.18 | 15.5 → 11.0 | 38,892 → 26,021 | 33.1% | 54,102 → 44,844 | 0.27% | 698 |
| RelayHall | Desktop 1.65 | 15.7 → 11.2 | 39,137 → 26,102 | 33.3% | 54,102 → 44,844 | 0.33% | 5,042 |
| RelayHall | Stereo 1.18 | 15.9 → 11.3 | 39,167 → 25,911 | 33.8% | 54,102 → 44,844 | 0.05% | 698 |
| RelayHall | Stereo 1.65 | 15.9 → 11.4 | 39,192 → 25,935 | 33.8% | 54,102 → 44,844 | 0.00% | 0 |
| ParcelExchange | Desktop 1.18 | 15.3 → 12.4 | 21,251 → 16,120 | 24.1% | 29,910 → 25,414 | 0.16% | 508 |
| ParcelExchange | Desktop 1.65 | 15.5 → 12.5 | 21,291 → 16,160 | 24.1% | 29,914 → 25,414 | 0.22% | 508 |
| ParcelExchange | Stereo 1.18 | 15.9 → 12.9 | 21,211 → 16,024 | 24.5% | 29,907 → 25,414 | 0.16% | 508 |
| ParcelExchange | Stereo 1.65 | 15.9 → 13.0 | 21,225 → 16,050 | 24.4% | 29,910 → 25,414 | 0.16% | 508 |
| Fabrication | Desktop 1.18 | 11.6 → 11.6 | 24,394 → 24,394 | 0.0% | 40,474 → 40,474 | 0.00% | 0 |
| Fabrication | Desktop 1.65 | 11.7 → 11.7 | 24,601 → 24,601 | 0.0% | 40,474 → 40,474 | 0.00% | 0 |
| Fabrication | Stereo 1.18 | 11.9 → 11.9 | 24,769 → 24,769 | 0.0% | 40,474 → 40,474 | 0.00% | 0 |
| Fabrication | Stereo 1.65 | 11.9 → 11.9 | 24,819 → 24,819 | 0.0% | 40,474 → 40,474 | 0.00% | 0 |
| NorthRidge | Desktop 1.18 | 14.9 → 12.1 | 72,402 → 56,611 | 21.8% | 96,886 → 87,038 | 0.16% | 4,361 |
| NorthRidge | Desktop 1.65 | 14.9 → 12.1 | 72,474 → 56,678 | 21.8% | 96,886 → 87,038 | 0.38% | 8,616 |
| NorthRidge | Stereo 1.18 | 14.8 → 12.0 | 71,952 → 56,065 | 22.1% | 96,886 → 87,022 | 0.38% | 5,562 |
| NorthRidge | Stereo 1.65 | 14.8 → 12.0 | 71,973 → 56,123 | 22.0% | 96,664 → 86,877 | 0.38% | 5,562 |

## Independent floor probes

| Venue | Probe | Draws | Mean triangles | Reduction | p95 triangles | Poses with more triangles | Largest increase |
|---|---|---|---|---|---|---|---|
| Switchback | Desktop | 12.1 → 8.3 | 43,498 → 30,372 | 30.2% | 71,154 → 58,046 | 2.78% | 9,308 |
| Switchback | Wide stereo | 13.3 → 9.9 | 48,161 → 36,025 | 25.2% | 72,432 → 63,065 | 1.81% | 5,832 |
| RelayHall | Desktop | 14.1 → 9.3 | 36,430 → 22,510 | 38.2% | 52,476 → 41,186 | 1.07% | 5,042 |
| RelayHall | Wide stereo | 16.1 → 11.6 | 39,478 → 26,706 | 32.4% | 54,032 → 44,552 | 0.20% | 4,862 |
| ParcelExchange | Desktop | 13.4 → 10.4 | 20,055 → 14,547 | 27.5% | 28,764 → 24,656 | 0.05% | 932 |
| ParcelExchange | Wide stereo | 15.8 → 13.0 | 21,584 → 16,596 | 23.1% | 29,963 → 26,109 | 0.05% | 508 |
| Fabrication | Desktop | 9.9 → 9.9 | 21,052 → 21,052 | 0.0% | 38,465 → 38,465 | 0.00% | 0 |
| Fabrication | Wide stereo | 11.7 → 11.7 | 24,674 → 24,674 | 0.0% | 40,474 → 40,474 | 0.00% | 0 |
| NorthRidge | Desktop | 13.8 → 11.1 | 69,833 → 53,091 | 24.0% | 96,664 → 85,637 | 1.12% | 9,454 |
| NorthRidge | Wide stereo | 15.2 → 12.7 | 73,778 → 58,421 | 20.8% | 99,480 → 91,239 | 0.68% | 6,242 |

## Rejected workshop candidate

| Venue | Probe | Draws | Mean triangles | Reduction | p95 triangles | Poses with more triangles | Largest increase |
|---|---|---|---|---|---|---|---|
| Fabrication | Desktop 1.18 | 11.6 → 10.2 | 24,394 → 23,988 | 1.7% | 40,474 → 39,046 | 53.54% | 5,570 |
| Fabrication | Desktop 1.65 | 11.7 → 10.3 | 24,601 → 24,056 | 2.2% | 40,474 → 39,046 | 51.74% | 5,570 |
| Fabrication | Stereo 1.18 | 11.9 → 10.3 | 24,769 → 23,806 | 3.9% | 40,474 → 39,046 | 47.93% | 4,664 |
| Fabrication | Stereo 1.65 | 11.9 → 10.4 | 24,819 → 23,810 | 4.1% | 40,474 → 39,046 | 47.28% | 4,664 |

## Opaque first-hit shader paths

| Venue | Hits | Grain | Print | Daylight | Gloss |
|---|---|---|---|---|---|
| Switchback | 1,054,298 | 94.2% | 4.4% | 69.1% | 65.1% |
| RelayHall | 1,021,017 | 85.2% | 7.4% | 63.7% | 74.2% |
| ParcelExchange | 1,048,997 | 88.8% | 4.9% | 71.9% | 80.5% |
| Fabrication | 1,013,512 | 91.1% | 3.9% | 69.5% | 74.5% |
| NorthRidge | 830,567 | 98.6% | 42.8% | 49.6% | 59.3% |

The last four percentages overlap. Snow samples both print and fine grain. The first-hit probe excludes glass and ignores later occlusion by gameplay elements.
