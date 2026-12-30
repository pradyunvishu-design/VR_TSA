# Dialogue checks for the Mac rehearsal

The [actor and cue sheet](Takes.csv) is the checklist for the student's own performances. A temporary local Editor rehearsal covers the same 665 paths with computer-generated speech. None of the synthetic voices, service credentials, API scripts or transaction records are required to play the game. Keep them out of the repository, player builds, portfolio and competition files. The team still needs to record, review and document its performances.

## What was checked on 30 December

- **Coverage.** Each of seven adult roles has a local 24 kHz mono take for all 95 active lines. All 665 audio payloads are distinct. Total speech length is 1,083.1 seconds. Adults alone have dialogue in this sheet. ROOK still uses visual cues.
- **How it was made.** Google [Gemini 3.8 Flash TTS](https://ai.google.dev/gemini-api/docs/pricing#gemini-3.8-flash-tts) read AI-assisted scripts for 667 requests, including two retakes. No real patient recordings or live player microphone samples were submitted. The older versions of Daniel's connected-call reply and Amara's generic medication reply were replaced locally.
- **Listening.** A local [faster-whisper](https://github.com/SYSTRAN/faster-whisper) check using the [small.en model](https://huggingface.co/Systran/faster-whisper-small.en) matched 605 scripts after normalizing case, punctuation, spacing and emergency number variants. The other 60 were reviewed by listening. Differences include written versus spoken numbers, interjections and contractions. This was an AI-assisted check. It does not establish human comprehension. Check the failed retrieval reply especially closely with Amara, Daniel and Marcus. The word “kit” can sound like “kid” with little separation before “over”.
- **Routing.** All files decoded with the production managed reader. The tests used simulated audio sources. The speaker, mouth movement, sound direction, music balance, perceived urgency and actual speech recognition still need user testing.

## What to check in the Editor

In a quiet room, turn to a speaking customer, then look away. Verify that the source follows the head. Turn on the busiest room ambience, repeat a short exchange and ask another person to tell you what they heard before showing captions. Include a failed pickup, consent, interrupted conversation and a successful call. Check that the drill continues with captions when dialogue is muted. Pending human checks include the actual mix on the Mac and the headset.

A team recording imported into Unity takes precedence. A malformed team clip leaves the text visible. Private comparisons load only in the Editor and only when a corresponding imported recording is absent. A standalone build with no team files still has captions and environmental effects. The optional player microphone has [separate validation](../Speech/Validation.md).

## Check a delivery without changing it

The [take checker](../../../../scripts/DialogueList/check_takes.py) reads local WAV files only. Point it at the parent folder of the actor directories. It accepts a partial recording session by default and reports the unfilled paths. Add `--complete` when all roles are ready. Run before importing. It checks exact names, mono format, duration, unexpected duplicates, silence and truncated data. Listen to each take and confirm consent and rights independently.

```sh
python3 -B scripts/DialogueList/check_takes.py --team "/path/to/Dialogue"
python3 -B scripts/DialogueList/test_takes.py
```

On the development Mac with the optional preview present, these checks exercise local playback data and packaging boundaries from the repository root. Run the [managed assembly checks](../../../../scripts/PracticeQA/compile.py) first. No command below generates speech or contacts a provider.

```sh
python3 -B scripts/DialogueList/check_takes.py --preview --complete
PULSE_TEST_TAKES="$PWD/tmp/PulsePreviewSpeech" python3 -B scripts/PracticeQA/fixture.py sound
python3 -B scripts/PracticeQA/check_preview.py
python3 -B scripts/PracticeQA/check_voice_archive.py
```
