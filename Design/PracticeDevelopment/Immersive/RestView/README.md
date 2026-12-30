# Desktop equipment visibility

Run `python -B scripts/RestView/measure.py` at the repository root. Add `--verbose` for the frame, pose and screen behind each worst case. Use the Python 3.13 environment described in `scripts/CastPipeline/requirements.txt`, plus the installed Editor's managed compiler identified by `scripts/PracticeQA/compile.py`. Set `PULSE_UNITY_HOME` to the version folder if needed. The check starts neither Unity nor a player. It writes temporary compiler output under ignored `tmp/interactive-ui-review` and saves no images.

## Method

The managed care fixture runs the real pickup, guard inspection pose, settled trail tuck and rehearsal presenter. The projection uses the five scene camera settings, measured FieldKit FBX triangles, authored grip and contact markers, held tilt and trainer cap and guard travel. The 13 portable items include the four hand proxies. The workshop recovery station stays on its support. A nonzero synthetic trail fit enables the real tuck. Player range runs from 1.50 to 0.70 m in 2 cm steps with 40 frames to settle at each step. Sleeve clearance and active application need separate testing.

The test checks the desktop viewport, the expanded ROOK card at its lower-left canvas anchor, an open patient panel, the conversation subtitle rectangle, the footer and the largest allowed aiming label. It treats those rectangles as opaque, even when they may be absent in play. An alternate 250-unit label illustrates a shorter prompt. No font width is assumed for a specific phrase. Percentages refer to the union of covered silhouette pixels or clipped pixels on a one-unit grid. The grid uses HUD coordinates at 1600 × 900 reference size. The reticle figure is a conservative distance to its centre rounded down by one unit. The test fails on an interactive gap under 40 units, on any pickup or guard overlap from 4:3 through 32:9, and on increases beyond the close-item and rehearsal limits specified in `measure.py`.

## Offline observations

4,645 projections passed across 14 windows and six scripted traces. At 1600 × 900 the earlier common pickup position (0.245, −0.165, 0.460 m) put the entire blue cap behind the right panel and obscured 59.8% of the trainer silhouette. The revised pose cleared every tested overlay for all 130 pickups and 10 extended guard inspections on windows from 4:3 through 32:9. The smallest measured pickup clearance was at least 96.4 HUD units.

| Window | Full tuck with 250-unit label | Full tuck with 560-unit label | Worst wrap over approach with 560-unit label | Worst gauze |
| --- | ---: | ---: | ---: | ---: |
| 16:9 | 4.48% | 9.07% | 9.23% | 0% |
| 16:10 | 5.17% | 8.89% | 9.02% | 0% |
| 4:3 | 10.61% | 13.19% | 15.05% | 0.05% |

The 16:9 close wrap at (0.083, −0.110, 0.280 m) spans x 783–1129 and y 370–870, leaving at least 48.9 units around aim. At 4:3 the worst overlap occurs at 98 cm during the transition. Across the four narrower stress windows the 9:16 portrait case crops up to 27.90% of the approaching wrap, 0.16% at pickup and 0.74% in guard inspection. Prefer landscape for desktop practice.

The café (seed 41) and hall (seed 655) use the separate 16:9 recording layout at 30, 60 and 90 simulated updates per second. All 784 held rest frames clear the interface. No sampled decision bar covered equipment. Across 2,517 action frames the open ROOK rectangle may cover up to 0.51% of the trainer and an active subtitle may cover up to 1.31% of the hall hand. These are geometric upper bounds for the sampled poses. Real subtitle timing, occlusion by the cast, dynamic scene collisions and visible text require a player check.

## Editor follow-up

Use the actual Game view at 16:9, 16:10 and 4:3 with Training open. Inspect the blue cap, exposed orange guard and observation card. Walk the trail wrap slowly through 1.32–0.92 m and the gauze through 1.08–0.80 m with the patient panel and ROOK expanded. Watch the reticle, hand label, jacket and wrist through application and release. Check the optional recording separately with captions enabled. Capture the Game view only after confirming the actual result. This study does not exercise headsets.
