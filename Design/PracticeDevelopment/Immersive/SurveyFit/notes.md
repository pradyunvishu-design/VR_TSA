# PULSE visual assessment checks

30 December 2026 • Practice build • Offline geometry and C# checks

**Keep the fitted centres and the current cone.** The most reliable sampled approaches were in front of the patient or 15° either side, 0.8, 1.2 or 2.0 m from the patient's floor mark. At those positions all 8,064 upright eye probes and 8,064 upright sternum probes selected their intended area. Check the dressing after the supporting palm clears it. Let a seated player back up or recenter without needing to stand.

## Reproduce

From the repository root run the [survey](../../../../scripts/SurveyFit/probe.py) in a dedicated Python 3.13 process with [the existing Blender dependencies](../../../../scripts/CastPipeline/requirements.txt).

```sh
tmp/cast-env/bin/python -B scripts/SurveyFit/probe.py --verify-runtime
```

The process resets only its own in-memory Blender scene. The optional `--verify-runtime` flag uses the pinned Unity installation’s .NET SDK via PracticeQA to compile the actual `Care/VisualCheck.cs` alongside [a command-line harness](../../../../scripts/SurveyFit/AimCheck.cs). It checks the current anchor expressions and feeds the C# implementation the same geometry the numerical model evaluated. **115,836 rays produced zero selection differences.** This is a check of the picker. Unity, the build pipeline and headset hardware were not started.

## Geometry

The probe resolves the lead animation references in each scenario, checks 15 enabled, correctly parented pressure sites and reimports the seven adult LOD0 FBXs. It samples onset, distress, treatment, relief, monitoring and follow-up clips where supplied. The 476 poses comprise 448 upright samples and 28 fully supported diner bends. The script measures positions on weighted head, torso and clothing triangles and uses the existing PressureFit pose calculations. Eye, mouth and sternum heights are estimated landmarks. A separate ray reaches the surface of the actual applied dressing for the early road outcome.

- Face centre moves 78% of the way from `Head` to `AssessmentTarget`.
- Chest centre moves 78% of the way from `Chest` to `ClothingTarget + 0.15 × (Neck − Chest)`.
- The third centre uses the worker's current pressure site. The settled phases act as the stabilized proxy. An extra, unscored stress case samples a covered site during hand support.
- The smallest perpendicular miss wins within a radius of `0.125 + 0.022 × depth` metres. Forward depth must reach 0.16 m and both origin and eye must be within 3.2 m of the candidate. These are interaction settings.
- Front views use yaw −30°, 0° and +30° and horizontal distances 0.6, 0.8, 1.2, 2 and 2.8 m. Side views use ±60° and ±90°. Positive yaw is toward +X in the imported model frame. Eye heights are 1.20 and 1.65 m. Controller proxies start at 0.90 or 1.30 m, with the corresponding eye 0.35 m farther back. These study positions do not define calibration requirements.

| Aim and view | Original pivot correct | Fitted correct | Probes |
|---|---:|---:|---:|
| Seated eyes, front | 6,485 | 6,715 | 6,720 |
| Seated sternum, front | 6,475 | 6,718 | 6,720 |
| Standing eyes, front | 6,718 | 6,720 | 6,720 |
| Standing sternum, front | 6,504 | 6,720 | 6,720 |
| Eyes, side | 16,392 | 17,920 | 17,920 |
| Sternum, side | 8,590 | 17,920 | 17,920 |
| Eyes, controller 0.3 or 0.5 m away | 2,703 | 5,296 | 5,376 |
| Sternum, controller 0.3 or 0.5 m away | 2,103 | 5,158 | 5,376 |
| Eyes, fully bent diner | 775 | 837 | 840 |
| Sternum, fully bent diner | 454 | 774 | 840 |

At controller distances 0.8, 1.2 and 1.7 m, fitted eyes and sternum each scored 8,057/8,064. At 3.0, 3.1 and 3.2 m from the floor mark, 27/8,064 eye probes exceeded the true range. The fixed fallback heights of 1.56 and 1.17 m picked only 6,641 and 9,369 correct regions respectively out of 13,440 when deliberately imposed on moving adults. Keep the sockets wherever the fitted cast is available.

## Dressing and motion

| Visible centre after control | Front correct | Close controller correct | Centred correct |
|---|---:|---:|---:|
| Road, sleeve and band | 833/840 | 296/336 | 504/504 |
| Road, early dressing | 833/840 | 296/336 | 504/504 |
| Workshop, sleeve and band | 1,254/1,260 | 446/504 | 756/756 |

The extended arm can put the target within 16 cm of a controller. Increasing the cone width cannot repair inadequate forward depth. A separate mesh test casts from 1 m at 0° and ±15°, at heights 0.90, 1.20 and 1.65 m. During palm support, other geometry obscured 114/126 road and 120/126 workshop rays. After control, no other body or equipment mesh blocked the 882 sampled centre rays. The test ignores the last 17 mm at the surface. A side view can face the back of the dressing even when its projected aim centre is in range.

## Seven ambiguous front probes

All seven chose the dressing, with a 1.20 m eye and +30° offset. Recheck these exact source frames, then move to the centre.

- **Amara, eyes, 0.60 m** — RoadRelief 41, RoadMonitor 16 and 47, WorkshopPreserve 12 and 37.
- **Sofia and Evelyn, sternum, 0.80 m** — RoadRelief 14 for each.

**Avoid automatically skipping seen regions.** The seven miss-distance differences were 0.34–8.61 mm. Exact ties recovered none. If the nearest region had already been recorded, switching to an outstanding region within 5 mm could recover three cases but allow four correctly aimed stationary rays to count another area. At 10 mm the counts were seven and nine. Unrestricted filtering would expose 681 of 26,880 stationary eye and sternum rays to extra credit. In a synthetic exact tie the real C# observation state machine recorded only the face with a stable selection. Filtering out the face let the same unmoved ray complete both areas. Prefer deliberate re-aiming and a neutral indication of the current region.

## Physical checks still needed

The [static screen](../../../../scripts/SurveyFit/static_routes.py) projects serialized solids and the 0.25 m avatar radius at 0.8, 1.12 and 1.4 m and angles 0° and ±15°. It found 350/360 clear frontal approaches across 40 marks. The café had 72/72, diner, road and workshop 69/72 each, and trail 71/72. All exclusions involved the second west position by the cart. The workshop centre at (−3.75, −1.55) has only 40 mm beyond the avatar radius beside the cart edge.

Verify the full interaction with empty hands and equipment, standing and seated, from both controllers and the desktop camera. Check animated view framing, room-scale offsets, occlusion, dwell through motion, applied pad updates, recovery stand placement and bystander movement. The study omits live physics, continuous motion, camera frusta, transient speech and gaze offsets, player jitter, hand tracking quality and real controller aim calibration. Counts describe the sampled geometry only. They do not measure human accuracy or validate medical care.
