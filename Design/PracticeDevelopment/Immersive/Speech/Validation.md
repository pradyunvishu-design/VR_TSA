# PULSE voice input • practice build

The optional speech path accepts one short command per press. The player's keyboard or controller must remain sufficient for every interaction. Speech recognition runs locally and requires no paid service. This component contains no NPC voice clips, usage of text-to-speech services, or emergency dialing.

## Integration

Attach `First180.Practice.PulseSpeechInput` to the active interaction owner. Configure `SetPhrases(string[])` with all accepted Windows command variants. On press, call `Begin()`. On release, call `End()`. The owner should call `Cancel()` when the player changes person, uses a manual alternative, pauses the simulation, or leaves the scene. Focus loss, suspension and disabling the component already cancel capture.

- `IsBusy` includes startup and waiting for a result. `IsListening` means the recognizer is ready. `StatusChanged` reports neutral status messages. A permission prompt requires another deliberate press after approval.
- Only `FinalTranscript` goes through the command parser. The parser must validate the focused witness, intent and current incident. Unrecognized input earns no score and incurs no mistake. A prior request cannot send text into the next request's mailbox.
- Capture is limited to eight seconds and finalization to 2.5 seconds. The component writes no recordings or transcripts to disk. Do not put raw player speech in telemetry.

## Platform checks

| Target | Implementation | Player check still required |
| --- | --- | --- |
| macOS app | Supplied universal plug-in, [Apple on-device support check](https://developer.apple.com/documentation/speech/sfspeechrecognizer/supportsondevicerecognition) and [on-device requirement](https://developer.apple.com/documentation/speech/sfspeechrecognitionrequest/requiresondevicerecognition). The build callback fills missing microphone and speech usage descriptions, then [re-signs the local app](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityeditor/osxstandalone/macoscodesigning/codesignappbundle) on Mac. | Test a native macOS app with offline English available. Test denying and granting Speech Recognition and Microphone permission separately. Check app signing and audio input entitlements if distributed with hardened runtime or sandboxing. Mac Editor uses manual controls because its own signed application lacks the speech privacy message. |
| Windows player or Windows Editor, including Quest Link | [Unity Windows keyword recognizer](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/windows/speech/keywordrecognizer), restricted to supplied phrases. Windows processes [local grammar constraints](https://learn.microsoft.com/en-us/windows/apps/develop/input/specify-the-speech-recognizer-language) using the installed speech language. | Test Windows support, English speech pack, OS microphone access and selected headset microphone with the internet disconnected. Check the installed OS version because Unity documents limited platform support. |
| Standalone Quest 3 or 3S | [Meta Horizon OS v210+ on-device recognition](https://developers.meta.com/vr/documentation/android-apps/speech-recognition/) in English. Uses only the on-device factory after an availability check. The manifest library requests microphone permission and makes the speech service discoverable. | Install Unity Android support, configure Android OpenXR and verify the merged manifest. Test offline, permission denied and unsupported OS. [Unity's startup permission dialog is disabled](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/android/developing/device-features-and-permissions/permissions-in-unity) for this build so any future runtime permissions also need explicit requests. |

During every player test, confirm there is no microphone prompt on startup and no recording before a deliberate press. Test early release, interruption, switching people, holding longer than eight seconds and choosing a fallback while a response is pending. Check the OS microphone indicator stops after release or cancellation. Verify that a repeated command cannot double-score an emergency call.

## Verification performed outside Unity

From the repository root on this Mac, run `tools/PulseSpeech/verify-mac.sh`. The Unity 6000.5.10f1 assembly checks passed for six runtime and Editor symbol combinations plus the macOS postprocessor. Eighteen simulated session and property-list assertions passed. The macOS plug-in rebuilt byte-for-byte with this toolchain, passed signature verification, and rejected a test process missing both privacy descriptions. The Android manifest parsed as XML. These checks did not open Unity, access a live microphone, perform a Gradle merge or validate a headset.

Source lives in `tools/PulseSpeech/PulseSpeech.m`. Rebuilding via `tools/PulseSpeech/build-mac.sh` updates the bundled plug-in. Different SDK or linker versions may change the binary checksum. The checked-in plug-in is a runtime dependency. Its ad hoc signature is for local development.
