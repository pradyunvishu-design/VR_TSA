# PULSE · North Ridge

**Trail activity handoff** · Isolated base `52c766c` · Unity 6000.5.10f1 · AI-assisted practice prototype under [EventReview](../../EventReview.md). Student and advisor review is pending.

Bring over `New Unity Project/Assets/Practice/Scenarios/Trail.meta`, the adjacent `Trail/` tree with all metadata, `scripts/RoomCheck/Trail/` and `Design/PracticeDevelopment/Immersive/Rooms/Trail/`. The hook in `PracticeRoom.Trail.cs` installs `TrailActivity` for scenario 4. The original scene supplies the post at `Location art/South concourse/Junction post`. Keep this transform and check the final art around it when integrating the separate lodge pass.

## What the hiker sees

- A small enamel itinerary traces Lodge → Lookout → Refuge. From the lookout side of the junction, click the orange **Reset peak** button, aim and press **E**, or squeeze either controller trigger within 1.85 m. The plunger travels 19 mm and springs back in 0.21 s. The orange marker returns to the moving needle and records the highest subsequent gust.
- `RidgeWind.cs` drives the cups, dial and three striped ribbons from active play time, the visit's weather and a local seed. A map reader in slot 11 glances up during a gust if idle. The register ribbon lifts less in the lee. The shared `AlpineShelterWind` handles the indoor wind bed.
- On shared onset, the button and nearby rotor sound switch off. The folded map falls first. At +0.68 s an insulated mitten slips from below the raised left hand toward the snow. It stays at the encounter mark through shelter transfer. Training and Certification use the same observable details. All actions remain optional.

[Offline model views](NorthRidge-offline.jpg) show sampled poses on simple supports. The close-ups use the Places CPU renderer. The complete scene and headset views still need capture.

## Checkpoints and reproduction

| Check from worktree root | Verified here |
| --- | --- |
| `python3 -B scripts/RoomCheck/Trail/check.py` | Real layer, shared prop and both input dispatchers in a .NET fixture with test doubles and injected ray hits. Click, E, each XR trigger, simultaneous selection, pause, loading, rear approach, incident, early shelter, quiet refuge and missing assets passed. 256 plans covered seven adult leads and eight patient marks. Compared 30 and 90 Hz wind samples. |
| `python3 -B scripts/PracticeQA/compile.py mac mac-new win quest` | All four runtime compilations passed with the installed managed references, 60 sources each. |
| `python3 -B scripts/PracticeQA/check_scenes.py` and `python3 -B scripts/PracticeQA/logic_tests.py` | Seven enabled scenes, 436 distinct asset GUIDs and 414,440 shared-rule assertions passed. |
| `python -B scripts/RoomCheck/Trail/verify_art.py --proof` | With the read-only Places Python environment and bpy 5.3.1, reimported seven FBX meshes and checked axes, bounds, UVs, finish IDs and textures. All 81 model rays reached the plunger within 1.49 m. The closest of 1,027 sampled paths, marks and equipment points was 2.78 m horizontally from its centre. Eight mitten centres intersected the original visible ground. |

Use the existing `tmp/places-py/bin/python` from the integration checkout for the art command. Proofs go to this checkout's ignored `tmp/places-out/`. To re-author the model and print atlas, run `scripts/RoomCheck/Trail/instrument.py` with that interpreter on macOS. The single material reuses the Places shader and surface grain. The FBX has 3,947 triangles. With the two extra ribbon instances and dropped mitten the layer has nine renderers and 4,231 triangles. One trigger covers the moving plunger.

Visual review caught a cup cap and protruding spoke, baked shade from the mast on the loose mitten and gaps between ribbon faces. Shortened the spokes, opened the bowls, baked the mitten separately and gave the ribbon a solid hem. Re-rendered and inspected all four details.

## Student Foley brief

The layer emits these IDs through `PracticeRoom.LocalCue`. Audio integration and listening checks are pending. Record original mono Foley, keep the shared double whistle and speech clear, and leave music out of emergencies.

| Requested file | ID | Physical trigger and sound |
| --- | --- | --- |
| `Trail_PeakReset.wav` | `trail.peak_reset` | At the plunger, a short mechanical detent followed by a softer spring return within 210 ms. |
| `Trail_CupRattle.wav` | `trail.cup_rattle` | At the axle on a rising gust, a brief dry bearing chatter. Pre-incident only, within 9 m. |
| `Trail_MittenSnow.wav` | `trail.mitten_snow` | Once at normal landing, a light padded cloth flop into powder. A rapid handoff before release leaves the mitten silently on the trail. |

## Unity and device checks still open

Capture these views manually as world-space eye → target coordinates in metres. Keep the player's view under their control.

1. From spawn `(4.90,1.685,-23.95) → (0,1.62,-18)`, check the open skyline, walking loops, junction and final lodge art. Turn back toward `(3.23,1.23,-26.04)` for the lookout ribbon.
2. From `(.19,1.60,-19.45) → (0,1.16,-18.20)`, capture the dial before and after a reset. Check the lettering, needle contrast and occlusion in both eyes. Try click, E and each tracked trigger, then pause mid-stroke and resume.
3. Across two visits with microphone access denied, try Training and muted Certification, including a run that skips the gauge. Capture the actual lead mark plus `(0,1.55,-1.65)` aimed at mark plus `(.20,1.10,-.25)` before onset and at +0.70 s. Tilt toward mark plus `(.40,.022,-.39)` at +1.4 s. Check the shared whistle, map, hand visibility, dressing access and contact with the new snow.
4. At `(-5,1.65,.25) → (-5,1.35,3)`, cross the threshold, confirm the change in wind, perform the shared shelter and protection steps, finish care and return via `(8,1.3,-5)`. Check the original mitten stays behind. Profile frame time and verify reloads clear the previous prop and peak.

## Sources

The local [activity contract](../../SceneActivity.md), scene, `ExpandedVenueBuilder.Alpine`, `AlpineArt`, `RoutineStations`, `ScenarioRoutine`, cast, visit plan and clinical scripts supplied the anchors, timing and ownership. Atlas orientation came from `Agent Context.md` and `projects/VR-TSA - ce8835.md`. The original meshes and route artwork use the project’s Places authoring helpers. Printed lettering uses the locally installed DIN Alternate Bold. No font file is bundled.

The three-cup spindle and gust readout draw on the [Met Office instrument guide](https://weather.metoffice.gov.uk/guides/observations/how-we-measure-wind). Dial values are illustrative. Trigger selection follows Unity’s [query interaction modes](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QueryTriggerInteraction.html). The hand context was cross-checked against [CDC frostbite guidance](https://www.cdc.gov/winter-weather/prevention/preventing-frostbite.html). The shared scenario owns clinical findings and treatment.
