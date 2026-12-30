# PULSE desktop rehearsal layout check

**Record at 1920 × 1080 if the machine can sustain it.** The smallest menu and review type then projects to 20.4 px. At 1280 × 720 it falls to 13.6 px, with a capital H about 10 px high. Treat 720p as a stress test. Keep the full 16:9 frame in the recording.

## What passed offline

Each resolution covered 179 display states and 1,420 label or button calls. Across the three resolutions that is 537 samples and 4,260 calls, with 211 different strings. Repeated controls count each time they appear. One state per resolution checks that the rehearsal draws nothing over the separate results board.

| Desktop size | Smallest type | Smallest capital H | Label calls below 16 px |
| --- | ---: | ---: | ---: |
| 1280 × 720 | 13.6 px | 9.6 px | 751 |
| 1600 × 900 | 17 px | 12 px | 0 |
| 1920 × 1080 | 20.4 px | 14.4 px | 0 |

The check found no estimated clipping or overlap between content rectangles using Arial and Arial Bold or the wider Verdana pair. At the 1600 × 900 reference size the nearest text boxes left 43 px on the left, 35 on top, 38 on the right and 35 below.

- The pause menu covers all three settings pages, the rehearsal button, first-run guidance, a failed launch, muted sound and reset confirmation.
- The countdown title ends at y 352. The number begins at y 354. The 23 px clock uses 138 of 188 px in Arial Bold and 178 px in Verdana Bold, staying on one line in both.
- The café and diner tests exercise room dialogue, the spoken and silent permission responses, keypad entry, location confirmation, connection status, changing patient findings, decisions and handoff. The expanded instructor card occupies x 28–788 and y 608–800 in top-left coordinates. Rehearsal graphics remain at least 95 px away. The safety-cap correction fits at 22 px in two Arial lines or three Verdana lines in the expanded card.
- Review covers all four event selections, each with a reserved image area and a fallback log, plus an early stop without captured events. Keep the correction text alongside the picture. A 16:9 image in the 962 × 544 preview shows its original labels at about 60% of their full-frame dimensions.
- The run also checks preparation, gallery, three venue previews, scene changes, cancellation, failure notices, return retry and a late finish.

Arial needed no automatic size reductions. In Verdana the production sizing loop reduced 20 labels per resolution, including two longer findings and the review score and count. All still fit. In a separate fault test, temporary copies reproduced overlapping countdown boxes, a clipped message, an offscreen bar, a collision with ROOK and undersized text. The checks detected all five.

## Reproduce

From the repository root, use a Python environment with Pillow and the existing .NET SDK used by [PracticeQA](../../../../scripts/PracticeQA/compile.py). The SDK ships with the project's pinned Unity version. The check does not start the Editor.

```sh
python3 -B scripts/TakeLayout/check.py
```

Use `--trace` to save draw calls and coordinates under `tmp/take-layout/calls.json`. The default font pair is the macOS supplemental Arial family. For another installed pair, supply both paths through `PULSE_TEST_FONT` and `PULSE_TEST_BOLD`. The wider stress pass used Verdana and Verdana Bold. The probe does not distribute fonts.

[Study.cs](../../../../scripts/TakeLayout/Study.cs) supplies synthetic display states. [The adapter](../../../../scripts/TakeLayout/probe.py) compiles the actual rehearsal display, review, decisions, case metrics, dialogue and menu options. It extracts the pause menu drawing methods, cue declarations, transcript logic and selected strings directly from the project. [GuiProbe.cs](../../../../scripts/TakeLayout/GuiProbe.cs) records each repaint call and sends height requests to Pillow so the original sizing loop runs. [The checker](../../../../scripts/TakeLayout/check.py) measures line advances with 3% width reserved, full ascent plus descent per line and conservative menu label padding. It independently derives the ROOK card bounds from its Canvas layout.

The outer 2% text margin, 17 px reference minimum and 16 px reporting threshold are local design checks. They do not establish accessibility compliance. Decorative backgrounds and rules can sit behind content. The audit separately checks label, button, logo and preview rectangles against one another and checks that the GUI state is restored.

## Confirm in Unity

This is a measurement study with synthetic states. It produced no screenshot, player build or device result. Unity font fallback, text rasterization, occlusion by the moving patient, contrast, recorded detail, line duration and actual frame capture still need a focused desktop run.

1. Set Game view to 16:9 at the intended capture size. In the gallery pause menu, check the rehearsal notice against the settings controls. Start the recorder before focus must remain on the game.
2. Verify countdown separation, the single-line timer, both permission responses and simulated phone notices. Check that the expanded ROOK card and the trainer cap are visible together.
3. During guided review, compare the selected event with the side note and inspect the image if available. Confirm the assessment hands off cleanly to the results board. The board itself has [separate checks](../ReviewStudio/).
