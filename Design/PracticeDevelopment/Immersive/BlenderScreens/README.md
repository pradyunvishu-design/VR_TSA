# PULSE | Mac screenshot register

30 December 2026 • Blender 5.3.1 • AI-assisted practice development

These **11 full-window screenshots** came from Blender's native screenshot command. Each PNG is 2700 x 1692. Each original was compared byte for byte to its archived copy. [Checksums](SHA256SUMS) protect this set from accidental edits. The images are unretouched. The screenshots show inspection copies assembled from this branch's actual meshes and character data. They do not show Unity, a headset or a running clinical simulation.

The [Windows Play Mode archive](../../ScenarioRoutines/README.md) is earlier evidence. Its labels and dates still apply. Do not place a new date or a Mac performance claim on those frames.

## Places

The camera border is visible on purpose. Blender's Cycles preview approximates materials and illumination. A small selection of the cast is staged at measured positions for the inspection. The runtime population, draw distance, live walking, treatment controls, audio and emergency timing require separate testing.

| Window | What is visible | Capture next in Unity |
| --- | --- | --- |
| [01 Switchback](01-Switchback.png) | Amara at the reading-room pickup ledge, the wall treatment and nearby family. | Game view during a pickup, with the café activity selected. |
| [02 Relay Hall](02-Relay-Hall.png) | Lunch counter, tables, clock and a diner carrying a tray. | Game view and the lead guest's Animator at the transition to distress. |
| [03 Parcel Exchange](03-Parcel-Exchange.png) | Dispatch bays, van, trolley, safety stripe and worker. | Scene view showing a stopped trolley and the route left open for care. |
| [04 Fabrication](04-Fabrication.png) | The guarded station, bench and staff under the task lights. | Inspector with the isolation state and safety officer's delivery point. |
| [05 North Ridge](05-North-Ridge.png) | Open trail, shelter, wayfinding and hikers near the junction. | Game view at the refuge with the affected hand and layers visible. |
| [06 Response gallery](06-Gallery.png) | The central tree, ceiling, entrance ring and PULSE lettering. | Scene view after the lobby's additive load, with the existing lobby and practice shell in the Hierarchy. |
| [07 Gallery threshold](07-Threshold.png) | Two module signs, framed windows and a gallery visitor. | Play Mode while looking at Module 01, then immediately after entering it. |
| [08 Café arrival](08-Arrival.png) | View from the bakery side toward the reading tables and response cart. | Game view as the learner sees the first symptoms, with a clear line of sight. |

## Cast and instructor

| Window | What is visible | Capture next in Unity |
| --- | --- | --- |
| [09 Amara's rig](09-Amara-Rig.png) | Neutral arm pose, selected 25-bone rig including contact markers, and side view at frame 35. The local inspection bake samples the existing café clip and reach adjustment. | Select the active cast instance and show the bone references, near renderer and original animation driver in Play Mode. |
| [10 Expression controls](10-Face-Controls.png) | Two copies of Amara's close mesh compare neutral shape values against Concern 0.82 and LipSwelling 0.93. The selected shape and value are in Object Data. | Show the live Skinned Mesh Renderer blend shapes changing during a visit. These still values are an art check. |
| [11 ROOK](11-ROOK.png) | Attend, Explain and Correct from the existing C# pose sampler applied to three copies of the team shell. The badge joint is selected on the middle rig. | Select the training companion's ROOK Motion component during a correction. Show that the voice remains off and the instructor is absent in assessment. |

## Reproducing an inspection

Use a private scratch directory with no previously saved inspection copy. The [venue setup](../../../../scripts/BlenderScreens/venue.py) reads the measured [showcase marks](../ShowcaseLens/Marks.csv). Use the key `cafe_pickup`, `relay_lunch`, `parcel_floor`, `workshop_guard`, `ridge_refuge`, `hub_approach`, `hub_preview` or `cafe_arrival`. See the [cast checks](../Cast/README.md) and [ROOK pose tests](../RookMotion/README.md) for the loaded models. The source archive is never opened for writing.

Run these from the repository root after preparing the isolated Python, Blender and .NET tools described in the [place setup](../../../../scripts/Places/README.md) and [cast setup](../../../../scripts/CastPipeline/README.md). Prepare one subject per process.

```sh
tmp/places-py/bin/python -B scripts/BlenderScreens/venue.py cafe_pickup
tmp/places-py/bin/python -B scripts/BlenderScreens/inspect_rigs.py amara
tmp/places-py/bin/python -B scripts/BlenderScreens/inspect_rigs.py face
tmp/places-py/bin/python -B scripts/BlenderScreens/inspect_rigs.py rook
```

Open only the new file from `tmp/blender-mac` with script auto-execution disabled. Choose the camera view and rendered shading, then use Blender's Window menu to take a full screenshot. For a rig, enter Pose Mode with the object data panel visible. [window.py](../../../../scripts/BlenderScreens/window.py) also supports a dedicated temporary application instance. It exits that inspection instance after capture and must never be run in an active editing session. Timings, OS scale and ray-tracing noise may differ on another machine.

The new screenshots are for practice review. Students should confirm model ownership, rebuild eligible work and check event and advisor requirements before submitting their own evidence. See [provenance](../Sources/README.md), [event review](../EventReview.md) and the [checkpoint log](../Checkpoints.md).
