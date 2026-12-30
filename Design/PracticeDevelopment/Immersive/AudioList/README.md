# PULSE · Recording plan for the practice build

[Download the recording workbook](PULSE-Audio.xlsx). Make a personal copy before entering live statuses. **Sessions** shows the first pass, the remaining work and both score regions. **Sounds** filters by setting, team, priority and recording status. **Dialogue** groups the individual performances by voice. A line marked Recorded or Retake stays open until the team accepts it. No practice speech counts as a completed recording.

The [template check](../../../../scripts/AudioList/check_workbook.py) compares every row in the blank workbook to the current CSVs, including the intended captions, timing and filenames. It checks the filters, source links and saved totals. It does not validate audio quality or change a team copy.

Start with [Cues.csv](Cues.csv). Filter by `priority` and then `owner` to split the work. Each row names one sound and gives a recording idea, timing, trigger, variations, Unity destination and a visual cue to check with sound muted. Roles are suggestions. Use the [human dialogue sheet](../DialogueList/README.md) for spoken lines.

## What to record first

| Pass | Base files | Recording session |
| --- | ---: | --- |
| P0 | 16 | Six room beds, five incident sounds and five patient effects. Test whether someone facing away can locate the incident. |
| P1 | 64 | 23 scene props, 33 equipment and care sounds, seven interface sounds and the music master. |
| P2 | 14 | 13 local ambience clips shared by 30 positions, plus a witness footstep. |
| Optional | 2 | A notebook swish at case end and a short shimmer at the final report. Use the same sound for either outcome. |

The first three passes need **94 base files**. Capture extra takes while the microphone is set up. The sheet suggests 77 alternates. Including both optional stingers gives 173 possible files. No recordings are supplied here.

## Composer brief

Write **one original piece** in 4/4 at 80 BPM. Deliver one stereo file, `Music/pulse.wav`, exactly 96 seconds at 48 kHz. Keep the pulse soft and distinct from the patient's heartbeat. Use an original performance and sounds you created.

| Where | Bars | Time | Start frame | End frame, exclusive | Direction |
| --- | --- | --- | ---: | ---: | --- |
| Training Hub | 1–24 | 0:00–1:12 | 0 | 3,456,000 | Felt keys, airy chords and a brushed low pulse. Quiet curiosity. |
| Final results dashboard | 25–32 | 1:12–1:36 | 3,456,000 | 4,608,000 | Thin out the same motif. Let the chords breathe while the player reads. |

Loop each section independently. Wrap its reverb tail into its own beginning. Audition three repeats of each loop and check the cut between sections. A frame here contains one sample per channel.

Fade the music out before entering a room. Keep the entire visit music-free, including the lead-in, emergency, retry and individual case summary. Use a single brief air sweep from `Interface/transition.wav` on an accepted scene change. Both stingers are optional sound effects. Skip them if they mask speech or overlap the transition.

## Record by location

Use a quiet, continuous stereo bed for each space. Keep individual props and incidents in mono so their direction can change as the player turns. At onset, play the incident once at the affected person. Leave later prop movement to its own trigger.

| Location | Local emitters | Incident in `World/` | Keep separate |
| --- | ---: | --- | --- |
| Training Hub | 4 | None | Vent, progress display and turning pages |
| Switchback Coffee | 5 | `incident_cafe.wav` · cup rocks on tile | Ticket, espresso pull, splash, pouch and trainer |
| Relay Hall | 5 | `incident_dining.wav` · chair scrapes | Tray, plate rim, padded contacts and relief |
| Parcel Exchange | 5 | `incident_parcel.wav` · cart latch rattles | Manifest, reader, rollers, pressure pad and band |
| Fabrication Workshop | 5 | `incident_workshop.wav` · motor winds down | Fixture, falling spanner, band and transport case |
| North Ridge | 6 | `incident_trail.wav` · two airy whistles | Wind gauge cups, mitten in snow, insulating wrap and gauze |

The `queue_hush` loop and intermittent detail sounds fade out at onset. A witness footstep belongs to the moving witness. Reuse `care_fabric.wav` for a pad transfer or the final hand covering. Record a single two-part heartbeat so the game can control spacing. Keep breathing separate from speech. Check the mix against the character's ability to move air and listen for unintended diagnostic clues. Restrict success and retry sounds to Training.

## Delivery and review

* Export uncompressed integer PCM WAV at 48 kHz, 16 or 24 bits. Use mono except for the six room beds and music. Durations are targets, with exact timing required for the master.
* Combine `unity_folder` and `filename` exactly as listed. The base has no suffix. The `variations` count includes that base. For example, export `footstep.wav`, `footstep_02.wav`, `footstep_03.wav` and `footstep_04.wav` in the same folder. Keep raw takes outside Unity.
* Record original effects with safe props, padding and room tone free of background music or identifiable conversation. Simulate air with fabric and a bellows. Avoid forced breathing, contact with a person, running machinery or real emergency calls. Log the creator, date, source, edits and consent with each take.
* The `source` column is relative to `New Unity Project/Assets/Practice/`. Each `LocalCue` key keeps its spelling in the sheet. Replace periods with underscores for filenames. The [sound positions](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Acoustics/SoundSpots.cs) reuse their clip keys. Existing `LocationSound` loops and procedural sounds are placeholders.

Run the [read-only checker](../../../../scripts/AudioList/check.py) with Python 3.10 or newer from the repository root.

```sh
python3 -B scripts/AudioList/check.py
python3 -B scripts/AudioList/check.py --spots
python3 -B scripts/AudioList/check.py --delivery
```

The first command checks the inventory against source and inspects any delivered WAV headers. The second prints emitter coordinates, radius, gain and timing. The last fails until all 94 core files arrive. Use `--sheet path/to/copy.csv` to check an edited copy.

Source coverage identifies potential playback sites. Audibility, timing, captions, muted alternatives, desktop and headset playback still need direct testing. Clinical and competition review remain open. No patient recordings, photos or outside media were used for this inventory.

The generated directory is a lookup table of allowed clip names. To check the C# copy without opening Unity, run `python3 -B scripts/AudioList/directory.py`. Use `--write` after reviewing a change to the sheet. This writes C# only. A missing musical recording or optional stinger remains silent. Rehearsal foley contains original temporary effects only.
