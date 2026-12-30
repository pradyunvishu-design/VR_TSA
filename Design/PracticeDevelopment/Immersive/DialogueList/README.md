# PULSE · Human dialogue recording sheet

Use the **Dialogue** tab of the [recording workbook](../AudioList/PULSE-Audio.xlsx) to track human performances. For the source list, **start with [Takes.csv](Takes.csv).** Filter `casting` to your character and start at P0. Read only the `transcript` aloud. The shorter [Cues.csv](Cues.csv) lists each script line once, with its trigger, speaker, delivery notes and recording suggestion. [Music, stingers, ambience, Foley, patient effects and interface sounds](../AudioList/README.md) have their own checklist.

This is a plan for the AI-assisted practice build. No performances, approvals or recording rights are supplied. See the [event review](../EventReview.md) before using any part for a competition. Keep consent, authorship, dates and editing notes with your private session records. Use a working copy for progress, since regenerating the sheets replaces them.

See the [listening review and delivery checker](Listening.md) for the separate local rehearsal, the takes that need a hearing check and the difference between preview and player audio. The human recording sheet remains unfilled.

## Certification witness reveal

In Certification, witnesses reveal **firsthand observations only**: what they personally saw or heard, and what they are doing now. They never name the condition, prescribe a treatment, confirm a diagnosis, choose the patient, or announce scoring. `Exchange.Account` keeps its two variants per venue at observable signs — facial swelling and struggling for breath, reaching for the throat and going quiet, blood on a sleeve, pulling away as equipment stops, or pale fingers after losing a glove — and a witness who missed the onset says so rather than guessing. Spontaneous concern (`SmallTalkLines.Concern`) only draws attention (“Hey, over here!”, “Hey, are you all right?”, “Oh, what happened?”) from someone who actually saw it. Questions about allergies or medication receive “I wouldn't know.” Discovery stays with the player, while spatial audio and natural witness behavior make the emergency fair to find.

## Session order

| Pass | Lines per voice | Files across seven voices | Approx. speech per voice | What to focus on |
| --- | ---: | ---: | ---: | --- |
| P0 | 28 | 196 | 58 s | Patient answers, firsthand accounts, call and kit handoffs |
| P1 | 26 | 182 | 42 s | Follow-ups, other patients, declined requests and three brief witness reactions |
| P2 | 41 | 287 | 60 s | Twenty everyday exchanges and one fallback medication reply |
| **Full coverage** | **95** | **665** | **2 min 40 s** | One finished take per character and active key |

These are planning estimates for clean dialogue. Allow extra time for rehearsal, retakes and editing. The seven folders are character names, in exact case — **Amara, Daniel, Ethan, Evelyn, Marcus, Olivia, Sofia**. Every adult character can be cast into different jobs and patient roles across visits. Neither young characters nor ROOK have recording assignments. Player input, captions for gestures, call status messages and interface text stay off mic.

## At the microphone

1. Record in a quiet space at a steady distance. Match each character's usual voice across roles. A helper can sound efficient, a witness can be uncertain, and a patient can pause. Use timing to suggest strain and keep breathing comfortably. A prop phone stays disconnected.
2. For an ordinary exchange, rehearse the adjacent **Opening** and **Answer** together. Follow `partner_key` to find the other side. For instance, one café regular asks “On your second one?” and the other answers “Still on my first.” Record each side separately, with the partner off mic. In play they are two different adults.
3. Keep the words verbatim. Leave clean edges, trim the slate and remove any off-mic prompt. Keep music, background voices, breathing effects, movement sounds and spatial processing out of the take. `duration_s` is a pacing target. `caption_s` is the initial text timing, which playback can extend.
4. Deliver **one uncompressed mono 48 kHz integer PCM WAV, 16 or 24 bits**, per `asset_path`, relative to `New Unity Project`. For “Yes. Please.” as Amara, export `Assets/Practice/Resources/PulseAudio/Dialogue/Amara/yes_help.wav`. Keep the exact spelling of each key. A/B versions have their own rows. Keep unused takes outside Unity.
5. In Unity, use **Decompress On Load** and preload the audio data. Check the [loader](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Acoustics/DialogueShelf.cs) can read the samples. Audition in a player build with captions on, then muted. Check speaker identity, position, words, lip movement, pauses and interruptions. Verify captions still carry a reply with a missing take. In Relay Hall, check the obstructed patient stays silent until speech returns.

## What counts as a take

* [Exchange](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Communication/Exchange.cs) and [SmallTalk](../../../../New%20Unity%20Project/Assets/Practice/Scripts/SmallTalk/SmallTalkLines.cs) contain 106 literal voiced declarations covering 97 distinct keys. The seven reused keys `hear`, `clear`, `no_route`, `thanks`, `breathing_fine`, `no_history` and `okay` have identical wording at each use. Give each one adaptable reading per character. The `source` column lists every occurrence relative to `New Unity Project/Assets/Practice/`.
* **Hold** applies to `call_failed` and `space_failed`. [RoomTalk](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Communication/RoomTalk.cs) gives a status message on a failed call. The current timed space request has no failure dispatch. Both definitions stay in Cues with zero variations and no take rows.
* **Fallback** applies to `injector`. A question can reach that generic answer when personal device state is unavailable. It has one recording per adult.

## Verify after a script or casting change

From the repository root, run the first two commands with Python 3.10 or newer. The third check uses the installed project toolchain through [PracticeQA](../../../../scripts/PracticeQA/compile.py) and the local [conversation fixtures](../../../../scripts/SmallTalk/check.py).

```sh
python3 -B scripts/DialogueList/build.py --check
python3 -B scripts/DialogueList/test_list.py
python3 -B scripts/DialogueList/build.py --check --paths
```

The first checks compare both tables to current English text, directions, pairings, roster and expected paths. The extra check validates the loader convention and exercises C# dispatch through `RoomTalk.Line`. The current sweep observed all **1,463** expected room, character, key and text combinations using simulated actors, sight, devices and job outcomes. This check runs offline without opening Unity. It cannot verify recording quality, live geometry, playback or a headset.

Review any new wording, branches or roles in [directions.py](../../../../scripts/DialogueList/directions.py) and the [builder](../../../../scripts/DialogueList/build.py). Refresh only the two generated sheets with `python3 -B scripts/DialogueList/build.py --write --paths`, then repeat the checks.
