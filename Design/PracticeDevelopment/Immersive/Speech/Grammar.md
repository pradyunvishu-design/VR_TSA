# PULSE spoken commands

Use one short US English request per press. Address the intended person first. The same actions must remain available by controller or keyboard. All emergency calls are simulated.

| Purpose | Examples |
| --- | --- |
| Delegate | “Call 911.” “Could you bring the first aid kit?” “Meet the paramedics.” “Please step back.” |
| Ask a witness | “What happened?” “What did you see?” |
| Check response and ask permission | “Can you hear me?” “May I help you?” |
| Ask about symptoms and history | “Can you breathe?” “Where does it hurt?” “Any allergies?” “Do you take any medication?” |
| Offer support or cancel | “I’m here with you.” “Never mind.” |

[CommandGrammar](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Communication/CommandGrammar.cs) maps the full final transcript to one intent. `Phrases()` supplies a fresh keyword array. `Text(command)` gives one example for the equivalent manual control. `Parse(text)` accepts 911, 9-1-1 and spoken number variants within requests. An isolated number, a negative, two requests, reported speech or a request for a diagnosis returns `None`. Cancellation returns `VoiceCancel`. Neither should affect scoring.

Check the focused person, current incident and prior actions before acting. Asking permission does not imply consent. In assessment, witnesses can describe observations without providing a diagnosis or treatment sequence. The parser keeps the fixed vocabulary only. It never logs or saves player transcripts. Pass just the intent to gameplay and analytics.

[Windows keyword matching](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Windows.Speech.KeywordRecognizer.html) and on-device transcription can miss words. If a recognizer drops a negative or returns only part of a sentence, the parser cannot recover those words. Test each target with the microphone offline, including permission denial, interruptions and manual fallback. See [platform notes](Validation.md).

[Offline tests](../../../../scripts/PracticeQA/Tests/CommandTests.cs) cover 620 phrases, 13 intents, all intent pairs, spelling and punctuation variants, and rejection cases. Run `python3 scripts/PracticeQA/logic_tests.py` from the repository root. These tests exercise text input only.
