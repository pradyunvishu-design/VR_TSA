# PULSE · Talking and listening

The [cast](../Cast/README.md) can pause between words, glance while listening and stop a reply when interrupted. The same controls work under the [winter and work outfits](../Cast/Wardrobe.md). This AI-assisted practice change uses the existing meshes and adds no recording or downloaded art.

**Both panels are Blender FBX reimports. Unity Editor and headset review remain pending.** The camera isolates the face on a resting body. The head rotations and facial weights come from a managed run of the production sampler. The panels exclude room lighting, arm poses, injury overlays and the rest of the patient animation.

![Olivia opens and closes her mouth for a caption. Ethan follows a test signal. Daniel nods silently.](Phrasing.jpg)

Olivia's line is “Got it. I'm calling now.” Her jaw reaches 40.4 out of 100 on the second syllable and returns to 0.1 at the pause. Ethan follows a synthetic series of intensity values used to check peak and silence. Daniel gives the existing silent nod during obstruction. His speech weight stays at zero.

![Nine more reimported faces show attention, eyelid closure, safety glasses, collars and the infant's sleeping pose.](Attention.jpg)

## Motion and interruption

- A voiced reply starts a caption rhythm. Vowel groups drive the openings, close-lipped consonants add short rests, and punctuation sets longer pauses. A per-reply variation keeps successive readings distinct.
- The playback adapter can capture `actor.SpeechToken` immediately after `Respond` and call `actor.StartSpeechEnvelope(token, levels, seconds, elapsedSeconds)`. Supply a shared read-only array of uniformly spaced values from 0 to 1. The time offset defaults to zero. The sampler uses the local actor clock, interpolates adjacent values and leaves the caption rhythm available if no track starts. Use `actor.StopSpeech(token)` only to end a line. Late starts and stops with an older token are ignored.
- An obstructed diner cannot continue a voiced line. Observations and nonverbal acknowledgements clear the previous mouth pose. The live conversation gate excludes voiced replies from younger actors. Isla stays supine with her eyes closed. The café's existing breathing cue, concern and lip swelling remain independently controlled.
- Brief horizontal eye movements precede a small head movement, capped at 1.55° pitch and 0.72° tilt. Reduced motion removes these incidental cues. Active patient poses, acknowledgements, [phone duty](../PhoneFit/README.md) and other occupied-hand activities take priority over the extra head movement.
- Nonpatients beyond 12 m share the existing pose throttle, capped at 24 updates per second. Facial sampling stops at 14 m for nonpatients. The first sample after a long gap uses the current line position, clearing old speech and nod weights. Patients keep their normal update path.

## What the rigs support

All 12 close meshes have one jaw opening, a blink, paired horizontal gaze controls and a concern shape. The seven adults also have lip swelling. There are no phoneme-specific mouth shapes or vertical pupil controls. The distant meshes have no facial shapes. The existing head turn handles vertical attention.

The table measures full shape weights in the reimported assets. Lip and eyelid values are peak downward travel. Eye travel averages the horizontal movement of the forward tenth of each eye surface in both directions. The runtime caps speech weight at 83% and horizontal gaze at 68%.

| Character | Moving speech vertices | Lip mm | Lid mm | Eye mm |
| --- | ---: | ---: | ---: | ---: |
| Amara | 934 | 10.83 | 10.03 | 2.53 |
| Olivia | 812 | 10.83 | 10.03 | 2.55 |
| Sofia | 889 | 10.53 | 9.75 | 2.43 |
| Evelyn | 888 | 10.76 | 9.96 | 2.53 |
| Ethan | 758 | 11.11 | 10.29 | 2.75 |
| Marcus | 2,727 | 11.11 | 10.29 | 2.73 |
| Daniel | 871 | 11.19 | 10.37 | 2.67 |
| Maya | 946 | 10.89 | 10.09 | 2.58 |
| Noah | 899 | 11.15 | 10.32 | 2.75 |
| Ava | 898 | 9.77 | 9.04 | 2.51 |
| Lucas | 883 | 9.15 | 8.47 | 2.37 |
| Isla | 856 | 7.80 | 7.22 | 2.36 |

The clinical and clothing masks left the face and eye charts visible across 196,061 triangle corners at both detail levels. Marcus's winter collar conceals 949 moving beard corners outside these charts. His lips stay visible.

## Reproduce the checks

Run these commands from the repository root. Use the [pinned Python dependencies](../../../../scripts/CastPipeline/requirements.txt), the .NET SDK bundled with Unity 6000.5.10f1 and FFmpeg with drawtext. Set `PULSE_UNITY_HOME` to the version-specific installation directory when necessary. The [ordinary motion notes](../NeutralFit/README.md) cover optional FFmpeg and font paths.

```sh
python -B scripts/SpeechFit/check.py
python -B scripts/SpeechFit/channels.py
python -B scripts/SpeechFit/sheet.py
```

The managed harness uses production conversation, patient course and speech logic with stand-ins for Unity transforms, renderers and scene objects. It exercises 53 source captions at 24, 30, 60, 72 and 90 Hz, all five patient courses, stale token rejection and return from distance. The original 24 Hz return test left the jaw at 20.1 and a 0.94° nod during silence. Both now clear on the first sampled frame. The warmed sampler allocated zero managed bytes across 50,000 text updates and 50,000 envelope updates. These figures apply to the harness. Scratch traces and geometry measurements go to `tmp/speech-fit`.

## Capture in Unity

1. In Play Mode, frame a responding witness in **Game**. Select **Body_LOD0 → Skinned Mesh Renderer → BlendShapes** in the Inspector. Capture the mouth opening and the pause under the same lighting.
2. Interrupt a line with the obstructed diner's nonverbal reply. Capture the nod with **Speech** at zero. Confirm that the breathing and injury cues still appear when appropriate.
3. Check a working caller with the handset held at the ear. Toggle reduced motion, leave the actor's expression range and return during a pause. Capture the first close frame. Verify the gaze direction and eyelid closure in both eyes of the headset.
4. For an approved recorded line, compare quiet intervals and mouth motion in real time. Check pausing, resuming, and interruption. Actual audio alignment, import handedness and headset performance need live verification.
