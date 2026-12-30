# PULSE recording rehearsal

Offline planning estimates for the practice prototype. No Unity play session, recording, headset test, saved attempt or medical qualification was produced.

## Recording choices

Use an explicitly labeled automatic demonstration. Show the controlled café correction, then one separate assessment excerpt in Relay Hall. The 40-second segment can fit that case under the tested assumptions. Across 4,096 independent rehearsal seeds per room the five shortest estimated assessment openings alone add up to **51.91 seconds**, before any active care. This is a sampled estimate.

| Scene and rehearsal seed | Participant and XZ in metres | Opening estimate | Active exercise | Clear camera angles at 1.18 / 2.20 m |
| --- | --- | ---: | ---: | ---: |
| Switchback Coffee, Training 41 | Amara, 3 / −21 | 18.24 s | 20.00–20.50 s | 24 / 24 |
| Relay Hall, Assessment 655 | Evelyn, 4.85 / 0.70 | 12.49 s | 19.70–20.33 s | 24 / 24 |
| Relay Hall, alternate 1847 | Daniel, −4.40 / −0.95 | 12.92 s | 19.00–19.62 s | 21 / 18 |
| Parcel Exchange, alternate 1847 | Daniel, −3 / −15 | 12.92 s | 20.70–21.25 s | 24 / 19 |

The capped practice device produces one technique error at 10.68–11.00 seconds after onset in the fast sample. It remains inactive and the learner can correct the mistake. A separate wrong-site regression also prevents a perfect training score. In the recording, favor the capped example and allow time to read the correction. Relay Hall 655 exercises both input stages, the simulated phone call, a fresh assessment and a deliberate two-press handoff. Allow at least seven seconds of its 40-second segment for camera changes and contingencies.

Use the single case’s own metrics. A full result needs five distinct assessment records. If showing an actual earlier full practice run, label it separately with its original date. Keep demonstration activity out of learner progress and exported reports.

## Reproduce

Run in a fresh process from the repository root with the [Places environment](../../../../scripts/Places/README.md) and the installed Unity 6000.5.10f1 .NET SDK. On Windows use the environment’s Scripts directory and set PULSE_UNITY_HOME to the version folder. The tools read the existing assets, reset their private in-memory Blender scene and compile to a temporary directory.

~~~sh
tmp/places-py/bin/python -B scripts/ShowcaseStudy/check.py
tmp/places-py/bin/python -B scripts/TeleportSurvey/walk.py --compare
~~~

Use --angles to print the clear bearings measured from +Z, or --timing-only to skip FBX import. The separate gallery [walk check](../../../../scripts/TeleportSurvey/walk.py) parses PracticeSmokeTests.WalkToExhibit, verifies both GalleryStations footprints and samples each controller step at ≤1 cm. All five 6 m arcs reached the intended trigger first with at least 0.155 m beyond the 0.25 m body radius. The former 6.5 m arcs intersected a station on all five paths. Live collisions and sliding still need verification.

## Sources and limits

* [Rehearsal.cs](../../../../scripts/ShowcaseStudy/Rehearsal.cs) uses EmergencyDirector.Rehearse directly. The seed is a visit draw, distinct from seeding a sequence of Next calls. [The route extractor](../../../../scripts/DiscoveryStudy/visits.py) reads ScenarioRoutine, PracticeRoom.Patients and the five scenario configs. The estimate uses the slower errand including crossing delay, up to 180° of final turn at RoutineWalker’s 220°/s, ActivityCadence, the opening timer, 0.15 seconds of clear sight and a 0.10-second frame allowance. It assumes immediate visibility and a responder already within 9 m.
* [Procedures.cs](../../../../scripts/ShowcaseStudy/Procedures.cs) samples the portable states for Exchange, PracticeDial, CallConfirmation, VisualCheck, the equipment drills, PatientCourse, Encounter and Handoff at 24, 30, 60 and 90 Hz. The 2,688 trials use authored controller timings, valid contacts and available equipment. They exclude navigation, delays fetching tools, UI reading, simulated witness availability, load and rendering time. They do not measure learner response time or prescribe treatment durations.
* [The placement check](../../../../scripts/ShowcaseStudy/check.py) uses [scene geometry and venue FBXs](../../../../scripts/TeleportSurvey/world.py), all 40 marks and eight framing points per view. Each camera ring has 24 bearings at 1.52 m eye height and includes both other assigned patients as body boxes. The two diner stances assume a person facing −Z. Moving cast, the subject’s own body, clothing, hand tracking, actual camera framing and UI overlays require live inspection. In particular, [the rear view can hide the abdominal contact](../ReachStudy/notes.md). Check the side angle in a recording camera without driving a tracked view.
