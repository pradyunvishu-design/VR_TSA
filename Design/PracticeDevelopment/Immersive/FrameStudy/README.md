# PULSE frame study

**Status** · The player code, timing rules and static room views have offline checks. Desktop timing and physical headset testing remain open. The [earlier Windows measurements](../../Windows-frame-benchmark.md) used a different course and older room content.

## Build the regular Mac player

For normal play use **PULSE → Build Mac practice player** on a Mac. This option checks that TrainingHub is first and the existing gallery and five training rooms are enabled. It writes `output/Mac/PULSE.app` outside the Unity project and separates later builds into timestamped folders if that app exists. Look for `PULSE_MAC_RELEASE_BUILT=` in the Console. This is a local development copy. The benchmark and preview dialogue are excluded. A successful build and first launch still need testing on the Mac.

## Run a desktop check deliberately

Use the project’s pinned Unity 6000.5.10f1 installation and the corresponding desktop build support. Disconnect the headset. Keep the chosen monitor, power state, quality preset and resolution consistent. Avoid screen recording during the timing run.

1. In the Editor choose **PULSE → Diagnostics → Build Mac frame benchmark** or **Build Windows frame benchmark**. Each builds a separate player. Neither launches it. The Console prints its location after `FIRST180_FRAME_BENCHMARK_BUILT=`.
2. Run **one** example below in the foreground. This opt-in diagnostic cuts to fixed camera views in each room and turns in the gallery. The existing Reduce motion setting holds the gallery view still. Compare runs with the same setting. Add `-first180-lobby-only` for a short gallery check.
3. Leave the window focused and unchanged. Escape, H, a left click or losing focus after acquisition cancels the run. The complete study includes 165 seconds of warm-up and sampling, plus scene loading, normal walking routines and incident onset. Allow several minutes.
4. Find `FIRST180_FRAME_BENCHMARK=` in the local log. Copy the referenced `frame-results.json` out of the temporary cache before cleanup. Preserve unsuccessful reports too. Keep the log private as it can include local paths. A missing report means the run is unverified.

### Mac · Terminal

Replace the placeholder with the app path printed by the Editor. The final line locates the result. The Mac launcher’s own return value does not determine the study outcome.

```sh
app='/path/from/the/Editor/Pulse-Benchmark.app'
scratch="$(mktemp -d)" || exit 1
open -n -W "$app" --args -first180-frame-benchmark -no-xr -screen-fullscreen 0 -screen-width 1600 -screen-height 1000 -logFile "$scratch/player.log"
grep 'FIRST180_FRAME_BENCHMARK=' "$scratch/player.log"
```

### Windows · PowerShell

Use the path printed by the Editor if it differs. The temporary log uses a fresh name for each run.

```powershell
$player = Join-Path $env:TEMP 'FIRST180-PracticeBenchmark\FIRST180-Benchmark.exe'
$log = Join-Path $env:TEMP ("pulse-" + [guid]::NewGuid().ToString("N") + ".log")
$options = "-first180-frame-benchmark -no-xr -screen-fullscreen 0 -screen-width 1600 -screen-height 1000 -logFile `"$log`""
$process = Start-Process -FilePath $player -ArgumentList $options -Wait -PassThru
$process.ExitCode
Select-String -Path $log -Pattern 'FIRST180_FRAME_BENCHMARK='
```

## Interpret a report

Use the reported sample width and height. A window request alone cannot establish the actual dimensions. Save the Git revision, hardware configuration, quality preset, run order, power and thermal state alongside the JSON. Repeat three times under the same conditions and retain the range and worst room.

| JSON field or code | How to read it |
| --- | --- |
| `schema` | `pulse.desktop.frames.v2` measures elapsed intervals between player loop samples in LateUpdate. The diagnostic requests VSync 0 and an uncapped frame rate for this process. Platform limits can still apply. |
| `complete`, `valid` | All requested views finished, then all coverage and instrumentation checks passed. Both are required for a comparison. |
| `exitCode` 0 | P95 at or below 1000/60 ms in every requested sample. `fullPass` also requires the full course. A lobby-only check cannot earn it. |
| `exitCode` 2 | Aborted, incomplete or invalid. Inspect `exitReason`, per-sample `problem` and the local log. Missing output or process interruption cannot be counted as success. |
| `exitCode` 3 | The capture was valid and at least one sample missed the desktop frame budget. |
| `p50ms`, `p95ms`, `p99ms`, `peakMs` | Nearest-rank percentiles and longest observed frame interval after three seconds of warm-up. Review P99 and peaks for hitches even when P95 passes. |
| `loadSeconds`, `arrivalSeconds` | Transition request to scene readiness, then time to both actors arriving. The first gallery load starts at diagnostic initialization and includes foreground acquisition. Both intervals are outside the steady frame window. |
| `probes`, `leadSeen`, `peakNear`, `peakFar` | About four checks per second. A sighting needs the Training head/chest visibility gate and an active lead renderer reporting visibility. Near and far peaks are separate maxima of renderer visibility flags. These flags can include shadow rendering. They do not measure draw calls or guarantee an unoccluded pixel. |

Every 12-second sample needs at least 120 distinct intervals and 36 coverage probes. Each incident requires a clear lead on at least 75% of the probes. The route checks all five gallery entrances, visitor and case cast counts, scene identity, field marks and both wings. It refuses active XR displays and stereo cameras. These checks measure one Training workload. They leave certification, actual hand interactions, full journeys, power, thermal performance and extended play for separate tests.

The diagnostic runs only in specially compiled Mac or Windows players with the explicit request flag. Running it also requires `-no-xr`. The XR checks still run every frame. It uses a fresh in-memory score array, the existing test-mode write guards, a separate visit director and a create-once file under `Application.temporaryCachePath/PulseFrameStudy/<run>/`. It never submits results, changes saved mastery or replaces a clinical export. The regular startup still reads the local settings. No headset or player profile is accessed by the offline tools.

## Verify headset performance manually

Keep the diagnostic away from headsets. Use an ordinary interactive build and a separate test profile. Measure **standalone Quest** and **Quest connected to a Windows PC** in separate sessions. Record the headset, render resolution, actual refresh, runtime, connection and quality settings for each. Stop if the participant is uncomfortable. Leave movements and view direction to the participant.

* Capture the gallery, then the two wings of each venue in consecutive Training visits. Walk or teleport from the entrance, look at the changing patient and nearby crowd, work with the equipment and return. Include seated, snap-turn, pause and resume checks. Record transitions separately from steady views. Repeat the busiest area after sustained play.
* For each comparable steady view, collect at least 30 seconds of per-frame samples with the team’s approved device or runtime profiler. Track missed presentation, reprojection, visible judder and the participant’s comfort separately. In a fully earned Certification session, also check the busy incident, equipment handling and debrief.
* If the profiler supplies individual records, export a **copy** with exactly two columns. Use `frame,interval_ms`, `frame,cpu_ms` or `frame,gpu_ms`, one metric and fixed refresh per CSV. Keep original consecutive integer frame IDs. Preserve gaps for investigation. A periodic FPS average or dashboard screenshot cannot be converted into raw intervals. Do not create artificial frames or add CPU and GPU times together.
* At the repository root, invoke `python3 -B scripts/FrameStudy/timing.py capture.csv --hz 90` with the **observed** refresh in place of 90. The tool prints JSON and leaves the input alone. It rejects discontinuous records, invalid durations, unknown units and fewer than 120 records. It computes an average rate only for intervals. A 90 Hz reference gives 11.11 ms, while 72 Hz gives 13.89 ms. These are arithmetic comparison points. The reader cannot establish presentation success, comfort or physical device provenance.

## Offline checks and route selection

```sh
python3 -B scripts/FrameStudy/check.py
python3 -B scripts/FrameStudy/check.py --compile
python3 -B scripts/FrameStudy/check.py --geometry
```

The base check uses the installed SDK described in [PracticeQA](../../../../scripts/PracticeQA/README.md). The optional compile flag uses the existing pinned XR source cache. It checks the diagnostic Mac and Windows symbols, exclusion from Quest and Editor, both Editor tool variants and the two ordinary player code paths. The geometry option additionally needs the existing TeleportSurvey environment with NumPy, bpy and embreex. Neither option starts Unity. Scratch output stays under `tmp/frame-study`.

The fixed director seed 842 gave the following paired draws in the offline C# fixture. Marks are zero-based with the variation after the decimal. The two concourse variants correspond to Z −15 and −21 m. Use the actual logged seeds and angles when comparing players.

| Venue | Visit 1 | Visit 2 | Minimum clear candidates across eight marks |
| --- | --- | --- | ---: |
| Switchback Coffee | 2.0 | 3.1 | 9 / 12 |
| Relay Hall | 3.0 | 0.1 | 8 / 12 |
| Parcel Exchange | 1.1 | 3.1 | 6 / 12 |
| Fabrication Workshop | 2.1 | 3.1 | 8 / 12 |
| North Ridge | 3.0 | 1.0 | 4 / 12 |

The static study read the five saved scenes and shipped venue meshes. Each of 40 marks has twelve 2.75 m camera candidates at 1.67 m height. It reserved other possible patient footprints, seating and fixtures, checked the printed sign blockers, and traced to 1.20 and 1.54 m proxies. All 40 first static candidates cleared the venue meshes. The offline approach envelope is conservative and moving pedestrians, animated targets and overlay coverage require live checks. The runtime picks its first clear capsule and Training sight ray, waits for natural onset and records its actual eye coordinates and angle index. No measured frame rates, rendered screenshots or headset results are implied by these geometry and fixture checks.
