# PULSE practice · Spatial ambience

The [anchor table](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Acoustics/SoundSpots.cs) defines 30 local origins. It is a data layer. Sound files, playback, room ambience, dialogue, access settings, patient audio and event cues belong to the mixer and room systems.

## Integration

Call `First180.Practice.SoundSpots.For(room.scenarioId)` once per room. The returned array is shared. Keep timers, playback handles and any random state on the caller. Unknown IDs return an empty array. The five room IDs match the serialized scenes. `SoundSpots.Gallery` is −1 and uses the aligned additive gallery with the progress display at (−5.325, 0, −1.462), yaw −44°. If optional art fails to install, suppress its sounds.

Each `source` starts with the exact Blender mesh name. `position` is already in Unity world metres. `clip` is an extension-free mono ID. `radius` is the outer edge of the zone, and `volume` is a linear trim before distance and bus gain. The table deliberately uses a fixed motor housing, duct or cable where a related prop moves. A pane radiates a faint filtered exterior texture even while its door stays closed.

Twenty-four instances loop. On the six intermittent instances, draw a fresh delay in seconds between `minDelay` and `maxDelay`, including before the first sound. Keep the gaps natural and avoid firing missed cues on re-entry or resume. At the incident, fade out both queues and cancel all intermittent activity. `stopAtIncident` marks those eight entries. The remaining mechanical and environmental textures can continue quietly under clinical, witness and interaction audio. Their availability should never reveal the diagnosis.

## Mono recording brief

The filenames below identify intended material. They do not assert that a recording exists or has been cleared for distribution.

| Suggested source | Kind | Placement and character |
|---|---|---|
| `vent_soft.wav` | Loop | Gallery grilles, grill hood and shop dust duct. Low, even air movement with a soft cloth-like edge. |
| `unit_idle.wav` | Loop | Console vent, espresso heater, cooler, water pump, dispatch monitors and guarded robot base. Muted electrical vibration. No beeps or cycles. |
| `window_road.wav` | Loop | East café frontage, dock 01 glazing and workshop doors. Distant tires through glass. No discrete pass, horn or door movement. |
| `queue_hush.wav` | Loop | Café pickup and salad pass. Sparse coat and sleeve movement, entirely wordless. Leave the cup, tickets and trays to interactions. |
| `belt_motor.wav` | Loop | West bridge drive and lower east roller. Constant rubber and motor tone. Preserve space for the reader and carton-crossing cue. |
| `fan_blades.wav` | Loop | Two workshop ceiling hubs. A slow diffuse pulse of air, with no sharp blade strikes or spindle tail. |
| `ropeway_roll.wav` | Loop | Fixed wire above the ravine. Faint steady cable vibration heard from the overlook. No whistle, chime or vehicle pass. |
| `pine_sway.wav` | Loop | Fork and east spruce. Fine needle movement over the existing wind bed. |
| `stove_ember.wav` | Loop | Refuge stove. Gentle sustained embers without loud pops. The exterior wind mix already has its own shelter transition. |
| `book_leaf.wav` | Intermittent | Workbook bench and open book on the café reading table. One light page flex without a paper tear. |
| `boiler_tick.wav` | Intermittent | Bakery boiler and covered kitchen pot. Tiny thermal clicks, distinct from espresso extraction. |
| `timber_flex.wav` | Intermittent | Porch jamb. A short dry flex without a knock, latch or door squeal. |
| `snow_sift.wav` | Intermittent | Snow shedding from the trail map hood. A diffuse powder brush, separate from the dropped mitten impact. |

## Offline verification

Run `python -B scripts/Acoustics/check_spots.py --details` from the repository root with the [venue authoring environment](../../../../scripts/Places/README.md) and PyYAML. The [check](../../../../scripts/Acoustics/check_spots.py) reads the serialized scene IDs, collision footprints, player origins, gallery portals and patient marks. It reimports all five venue FBXs, the gallery and both exhibit models into a private Blender process, recovers their survey axes and finds the closest triangle on each named mesh.

The walking approximation samples connected cells every 25 cm from the serialized spawn. It checks a 24 cm foot disc against the models, handles the 20 cm refuge step and samples ear heights of 1.12, 1.60 and 1.85 m. Quiet share counts points outside every optional radius, even assuming all intermittent sounds fire. Ordinary room tone can remain audible there.

| Scene | Spots | Connected cells | Quiet share | Max overlap | Care marks outside continuing radii |
|---|---:|---:|---:|---:|---:|
| Training gallery | 4 | 7,147 | 84.2% | 1 | — |
| Switchback | 5 | 8,887 | 76.4% | 2 | 8/8 |
| Relay Hall | 5 | 8,613 | 80.7% | 1 | 8/8 |
| Parcel Exchange | 5 | 8,732 | 75.3% | 2 | 8/8 |
| Fabrication | 5 | 9,064 | 57.5% | 1 | 6/8 |
| North Ridge | 6 | 8,900 | 48.1% | 2 | 7/8 |

All 30 anchors were within 0.51 mm of their target mesh. Each had an accessible listener sample within 80% of its radius at every tested height. No repeated ID overlapped itself in the sampled cells. The 13 source IDs were distinct from 23 activity IDs. A separate Roslyn and .NET check using the installed Unity 6000.5.10f1 managed vector type verified the public lookup, delay ranges, stop flags and fallback.

The checks estimate spatial reach only. A Unity headphone or headset pass still needs to confirm loudness, occlusion, pause behavior, transitions and clinical speech clarity. Check especially the stove by the rear exterior wall and the fixed cable about 13 m beyond the rail. For a reproducible transition walk on North Ridge use the hearth (−5, 4.11), porch (−4, 0.75), open trail (0, −12) and overlook (0, −25), given as world X and Z. No Unity screenshots or audio were produced by this check.
