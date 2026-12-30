# What you should hear in PULSE

[Recording list](../AudioList/README.md) · [Environmental anchors](SpatialAtlas.md) · [Mixer source](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Acoustics/RoomBus.cs)

On entry, listen for the difference between the stereo room air and the sounds that stay at a machine or window when you turn. Move to the café pickup ledge, then retreat toward the quiet tables. At the incident, the queue and infrequent details fall away. The first impact comes from the person's location. Turn in place and approach them. After the first sound you still have their posture, movement and nearby people's reactions. During a severe airway obstruction there is no effective breath loop.

## Signal path

The five sound controls affect these six software groups. Their gains work without a mixer asset. For a studio mix, add one AudioMixer at `Assets/Practice/Resources/PulseAudio/PulseMix.mixer` with one group per exact name. Matching uses [Unity's group lookup](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Audio.AudioMixer.FindMatchingGroups.html) and an exact name check. Leave group faders at unity for the first pass.

| Group | Listener setting | Content |
|---|---|---|
| World | Room sounds | Ambience, workstations, footsteps, incident, everyday activity |
| Patient | Patient sounds | Heartbeat, breathing, relief |
| Action | Interactions | Case hardware and equipment |
| Controls | Interactions | Buttons, practice telephone, feedback, optional stingers |
| Speech | Conversations | NPCs |
| Music | Room sounds | The team's single optional playback master in the hub and review studio |

Master volume and mute affect all six. The 0.8125 master trim is a starting level. A headset listening pass still needs to check headroom. Heartbeats follow a phase clock tied to the current simulation state. These sounds convey gameplay tension, and provide no measurements of a real person. Turning off room or patient sound also requires a visual opportunity before a scored incident.

Up to eight one-shot sources share a room. An urgent clinical cue has priority over tool sounds, everyday objects and footsteps. The onset, breathing, heart and voices have separate paths. Up to six placed sources fade over the last part of a walk into or out of range. They wait for the corresponding model or gallery. A pause holds active sounds. The Alpine shelter attenuates its outdoor bed separately.

For each audible point a short, nonallocating ray test checks for substantial intervening geometry roughly five times a second. A compact object under 52 cm tall and trigger volumes do not count. For a wall, the [low-pass cutoff](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/AudioLowPassFilter-cutoffFrequency.html) eases to 1,750 Hz on normal cues and 4,700 Hz on the initial signal. That signal keeps at least 74% of its pre-distance gain. These are mix choices, not an acoustic model of a building.

## Replace a rehearsal sound

Record the named WAV in the [cue sheet](../AudioList/Cues.csv) and save it to the indicated Unity folder with its permission and credit in the register. Use mono for spatial sources, stereo for room beds and music. Preload the onset, short tools and face recordings. Use Decompress On Load where [sample access](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/AudioClip.GetData.html) is required. Re-enter the room to refresh the scene-local cache. Valid takes rotate even if an alternate is absent. Scene cleanup releases only synthesized buffers. Existing location loops and short generated rehearsal sounds remain temporary.

## Checks

Run `python3 -B scripts/PracticeQA/fixture.py sound` from the repository root. It executes the production room code with substitute transforms, clips, mixer, clock and ray hits. `scripts/Acoustics/check_spots.py` checks Blender geometry. Neither measures physical audio output.

In the Editor, use **Hierarchy → room → Venue sound** for fixed sources and pooled touches. Select the affected character's **Incident sound** at onset. Check the AudioSource and filter. Record a short turn, a walk behind a partition and a pause. In the Audio Profiler, confirm source count, real and virtual voices, CPU and level. Repeat in both headphones and on a headset. Check muted discovery separately and do a no-captions test with the team's recordings.

## One score and two playback regions

Use the [composer brief](../AudioList/README.md#composer-brief). The score is optional at runtime. Keep the delivered WAV uncompressed, preloaded and at its original 48 kHz stereo sample rate. The gallery uses frames 0 through 3,455,999. The review uses 3,456,000 through 4,607,999. A missing or mistimed master plays silence. Neither region plays in a scenario, even while an assessment result is open. Music is never synthesized. The timing fixture uses clip metadata without audio.

Each region alternates two sources against the DSP clock with [PlayScheduled](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/AudioSource.PlayScheduled.html) and a matching [end time](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/AudioSource.SetScheduledEndTime.html). A pause mutes the music while the clock continues. When changing scenes, the gallery fades for up to 95 ms and the session plays one transition gesture that can finish over the load. The dashboard leaves one second for the optional results stinger.

Select a button with the desktop pointer or controller, confirm a room and pause before moving. Listen for a single touch per gesture. Repeat a long idle at each loop boundary. Check the first and last sample with the team's own master. Reconnect a headset to exercise audio-device changes. Only the scheduled times and call paths have been tested offline.

## People talking

Use the [per-character session list](../DialogueList/Takes.csv). Only a speaking adult with the corresponding cast name can start a line. The sound follows the character's head. Duck nearby activity while a reply is active and keep the patient's first incident sound independent. Speech cuts off when the speaker can no longer respond, a different reply takes priority or the microphone is listening. A paused line resumes without starting again.

Upload no keys or recordings from this practice workspace. The Unity code makes no network requests for dialogue. It looks for `PulseAudio/Dialogue/{character}/{key}` in Resources. A valid mono team clip uses its own amplitude measured at 60 intervals per second. The jaw follows intensity, with no phoneme recognition. An invalid team clip or a failed read stays captioned. Otherwise, the Editor alone may read a **private, AI-generated practice preview** outside the Unity project. Late or stale preview loads cannot initiate a reply. The cache holds at most twelve takes. No preview audio, credential or generation utility belongs in a team checkout, recording or competition delivery. ROOK uses cards and gestures only.

After the full managed compile run `python3 -B scripts/PracticeQA/check_preview.py` and `python3 -B scripts/PracticeQA/check_voice_archive.py`. They verify the compiled target markers and repository paths. Verify the actual player package separately. A local Editor recording can still contain the private rehearsal voices. Record the competition version only after eligibility and source review using the team's own cleared material.
