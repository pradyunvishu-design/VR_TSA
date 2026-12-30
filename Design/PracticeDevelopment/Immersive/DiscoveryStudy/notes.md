# Where can a player notice an emergency?

Practice baseline, 30 December 2026. The original sight check could start the clock while the person was still too distant to read. A common walking route with two viewpoints and a 9 m discovery limit looks promising in these offline tests. The study below describes the original captures and the proposed route. The follow-up records the changes now in the practice branch. No Unity session, headset, microphone, audio playback or clinical evaluation took place.

## What the player could see

The five entry cameras start at (4.90, 1.685, −23.95) m, yaw −14°, with a vertical field of view of 70°. Across 1,024 Training visits per room, at 16∶9 all 5,120 principal actors met the original static projection and collider tests without moving the camera. Half were in the northern wing, 22.34–26.90 m away. At the far end 20 cm of vertical detail would span only about six pixels on a 1080-line screen. The other two possible distances are 3.51 and 11.94 m. A square projection at the same vertical angle admits only half the sample. Actual headset frusta need separate testing.

| Room | Training median ready | Certification median ready | Certification over 18 s | Entry sight gaps at 1.65 / 1.20 m | Slow walk risk |
|---|---:|---:|---:|---:|---:|
| Switchback | 16.9 s | 17.7 s | 451 | 30 / 76 | 4 |
| Relay Hall | 17.2 s | 18.6 s | 602 | 253 / 253 | 225 |
| Parcel Exchange | 16.2 s | 17.3 s | 333 | 0 / 0 | 0 |
| Workshop | 16.3 s | 17.4 s | 349 | 0 / 0 | 83 |
| North Ridge | 15.4 s | 17.2 s | 312 | 272 / 272 | 0 |

Each count is out of 1,024 per room and mode. Ready time is the later of the opening window and both errands plus the reaction delay, before final facing and gating. All Training starts were limited by the errands. In Certification 2,047 of 5,120 exceeded 18 s before settling. Budget additional time for rotation at 220°/s and for looking. The timer in the baseline starts on the incident.

* **Entry sight gaps** count Training visits whose passing head, chest or fallback rays all encounter visible venue triangles. One standing-height ray toward (−3, 1.5, −15) meets the Relay Hall dispenser at (.350, 1.578, −18.795) and the North Ridge junction sign at (−.150, 1.567, −18.229). Test the reading island from a lower eye height too. A blocked joint does not prove the whole actor is hidden. The mesh test treats every face as opaque.
* **Slow walk risk** counts Certification visits where an unassisted character walking directly from the entrance at 0.99 m/s after onset would reach the best-case 3.2 m inspection range after the game's first untreated deterioration flag. No walls, finding time or treatment time were added. The default 1.44 m/s pace had zero such cases, but adding three seconds for orientation raised Relay Hall to 42. These are simulated costs, without teleport or early movement.
* **Cue reliability** matters at either end. The baseline used a fixed 1.35 s sound per room, despite three values of the unused visit sound draw. The cup, chair, cart, spindle and whistle play from the actor with linear rolloff from 3 to 48 m. At entry, northern cases are already outside the 14 m heartbeat and 10 m breathing ranges. Nonzero in-app sound levels do not establish audible hardware output. Keep an explicit visual option, cover muted channels, and avoid charging time behind a modal panel or on a single delayed frame.
* **Identity** varies across all seven eligible adults, three labels and eight marks. No immediate name repeats occurred. The southern adult errand carrier is the lead on 512 of 747–786 Certification visits per room where either adult has that errand. This is a guessable tendency. Keep the tour independent of the selected person. The café now assigns matching pouches to both adults. Verify their closed appearances in the player.

## A neutral loop to try

From the entrance, pass (1.40, −22.60) and (1.40, −15.50), then pause near **(.45, −13.70)** and look back toward the entrance. Continue to **(0, −4.55)** and look around the far side. Each point is world X/Z in metres. The route is identical in both modes and for every patient. Frame it as a voluntary walk past the reading island, water point, sorting pallet, assembly cart or trail junction. Do not rotate the camera for the player. Permit discovery from anywhere within range.

The 22.05 m centreline sampled every 5 cm passed the conservative body checks for every room. At each viewpoint the centre plus rings of radius 0.30 and 0.60 m were sampled at eye heights 1.20, 1.65 and 1.95 m. All 41,160 matching mark/rig/eye combinations had a clear static head ray after turning, at 2.56–8.49 m. Around the southern view, scan roughly west through south toward the entry side. Around the northern view, scan roughly 60° either side of north. No viewpoint needs a click, completion credit or a forced pause.

A fast player can finish the walk before the actors settle. Keep a neutral return leg available and let the incident interrupt exploration. With natural walking approximated at 20 Hz, a two-second entry pause, a 90°/s turn and four-second voluntary scans, all 10,240 samples could encounter the event within three circuits. Median certification sight onset ranged from 25.4 s on desktop to 29.4–29.6 s at default XR speed. The slowest simulated sight onset was 48.6 s. The corresponding audio model uses only presence within 9 m. This is an opportunity to hear the event, with no loudness or comprehension guarantee.

## Reproduce

From the project root use the existing [Places Python environment](../../../../scripts/Places/README.md) with Blender, NumPy and Embreex and the Unity 6000.5.10f1 bundled .NET SDK.

```sh
tmp/places-py/bin/python -B scripts/DiscoveryStudy/check.py
```

[VisitStudy.cs](../../../../scripts/DiscoveryStudy/VisitStudy.cs) and [visits.py](../../../../scripts/DiscoveryStudy/visits.py) compile the actual director, cast, default options, patient course, scenario configuration and extracted route calculations into a temporary directory. Each room and mode has a separate reproducible director seeded with 180 + 37 × room index + mode. Timing uses ideal paths, with a 0.25 s unattended simulation step. [check.py](../../../../scripts/DiscoveryStudy/check.py) reuses the [scene reader](../../../../scripts/TeleportSurvey/world.py), reimports all seven adult rigs in process, and compares the original projection against static geometry. [route.py](../../../../scripts/DiscoveryStudy/route.py) checks body clearance, post-turn rays and stop-only timing. [motion.py](../../../../scripts/DiscoveryStudy/motion.py) uses a conservative 15° half-angle, 0.15 s visible interval, up to 180° extra settle time and each actual movement speed. Discovery rays use standing bind-pose joints. Ignore moving people for optical rays and reserve all authored walking lanes and patient marks together for body clearance.

In Unity, repeat a north and south visit per room with speech controls open and closed, room/patient sound muted separately, slow motion settings, standing and seated eye heights, and deliberately looking away. Check that clocks stay idle while a cue is unavailable, that the wayfinding message never identifies a person, and that a returning player can rediscover an incident after passing a viewpoint early. Test live crowd crossings, sight through signage, teleport hops and audio localization on headset. These offline results cannot establish those behaviors.

## Implementation follow-up

`OrientationWalk` now proposes a two-way visitor loop without looking at the patient, location of the incident or type of run. It starts after the initial location brief. Anyone can explore freely. Neither stopping nor finishing the circuit triggers the event. The event still depends on the incident schedule, completed everyday activity and a nearby opportunity to see or hear it. Foreground conversations, dictation, travel previews, pause and out-of-range positions defer onset. A single frame cannot start the clock. Printed fixtures on the Ridge and in the commons and the displayed personal panels have additional sight checks. Location observations expire separately from the loop.

The 9 m limit, 0.15 s opportunity, signage dimensions and suggested scan route are game design parameters. They are not measurements of a person's hearing or medical response. The original geometrical model remains in the test for comparison. Current portable checks additionally exercise the exact production time gate and route controls at 10–144 Hz, including hitches and a turn past each sign. A natural-onset Editor assertion now waits from the other wing, then tries the nearby perspective with and without sound. Test this in Unity before making user-facing claims about detection.

## What changed at the stops

Previously, looking straight ahead at the far stop for 3.8 seconds could advance the directions while the outer aisles remained outside the central view. The voluntary route now suggests a slow sweep. It accepts brief looks across three broad sectors, in either order. They are relative to the building, independent of the patient or incident. Direction changes move only the text. A visitor can leave at any time. After 12 seconds the card suggests the next stop regardless of the sweep. A separate opportunity to see or hear the person still controls onset.

The original 1.85 m stop radius could place an observer beyond the 9 m discovery range. With the same geometry and subjects, the [route study](../../../../scripts/DiscoveryStudy/route.py) repeated the centre and two rings at each radius. These are combinations of standing positions, affected adults, possible sites, three eye heights and five rooms. Each ray assumes the visitor turns to face the actor. A miss means none of the three sampled targets had a clear in-range ray.

| Radius | Use | Misses out of 41,160 | Farthest sampled head |
| --- | --- | ---: | ---: |
| 1.85 m | Original first stop | 1,177 | 9.73 m |
| 1.00 m | Leaving a stop after arriving | 0 | 8.89 m |
| 0.80 m | Entering a stop | 0 | 8.69 m |
| 0.60 m | Earlier reference sample | 0 | 8.49 m |

The [portable checks](../../../../scripts/PracticeQA/Tests/OrientationLoopTests.cs) replay both stops at eight frame rates, three snap angles, two directions and five starting offsets. They also check the fallback, invalid looks and remaining in one direction. In the Editor, compare a seated and standing pass with real actors, buttons, lenses and line-of-sight blockers. Do not use these estimates as evidence of actual human discovery or headset tracking.
