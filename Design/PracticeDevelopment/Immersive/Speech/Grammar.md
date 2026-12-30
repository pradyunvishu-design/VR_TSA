# PULSE spoken commands

Use one short US English request per press. Address the intended person first. The same actions must remain available by controller or keyboard. All emergency calls are simulated.

| Purpose | Examples |
| --- | --- |
| Delegate | “Call 911.” “Could you bring the first aid kit?” “Meet the paramedics.” “Please step back.” |
| Ask a witness | “What happened?” “What did you see?” |
| Check response and ask permission | “Can you hear me?” “May I help you?” |
| Ask about symptoms and history | “Can you breathe?” “Are you choking?” “Where does it hurt?” “Any allergies?” “Do you take any medication?” |
| Offer support or cancel | “I’m here with you.” “Never mind.” |

[CommandGrammar](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Communication/CommandGrammar.cs) maps the full final transcript to one intent. `Phrases()` supplies a fresh keyword array. `Text(command)` gives one example for the equivalent manual control. `Parse(text)` accepts 911, 9-1-1 and spoken number variants within requests. An isolated number, a negative, two requests, reported speech or a request for a diagnosis returns `None`. Cancellation returns `VoiceCancel`. Neither should affect scoring.

Check the focused person, current incident and prior actions before acting. Asking permission does not imply consent. In assessment, witnesses can describe observations without providing a diagnosis or treatment sequence. The parser keeps the fixed vocabulary only. It never logs or saves player transcripts. Pass just the intent to gameplay and analytics.

[Windows keyword matching](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Windows.Speech.KeywordRecognizer.html) and on-device transcription can miss words. If a recognizer drops a negative or returns only part of a sentence, the parser cannot recover those words. Test each target with the microphone offline, including permission denial, interruptions and manual fallback. See [platform notes](Validation.md).

[Offline tests](../../../../scripts/PracticeQA/Tests/CommandTests.cs) cover 624 phrases, 14 intents, all intent pairs, spelling and punctuation variants, and rejection cases. Run `python3 scripts/PracticeQA/logic_tests.py` from the repository root. These tests exercise text input only.

### Speaking to someone in the simulator

Aim your view at a person. On desktop, hold V, speak once and release. C opens a nonverbal alternative. G switches between questions and requests. The same prompts work in every room. Number keys select an item. In a headset, hold the right primary button (A on a Touch controller) until the listening indicator appears or tap it for the controls. Select with a trigger. The Mac Editor uses controls. The Mac standalone speech plug-in still needs the on-device review in [Validation](Validation.md).

If an adult can't respond verbally, watch how they react. A spoken request, manual selection or missed recognition alone awards no procedural credit. Asking to help can record a specific person's affirmative response. No clinical decision or physical contact follows automatically. Directed requests cannot silently switch to a different witness. An open request can be answered by an available adult in the same space. The same person cannot carry out two jobs at once. A declined or interrupted call cannot count toward completion. Actual witness timing and the choice of available speakers need observation in Unity.

T or **Training phone** opens an isolated US practice keypad. Enter the exercise number, select Dial and confirm the venue. This sends only an in-memory game event, with no telephone, device location service or network request. You can keep working while the simulated line connects. A witness call, the portable keypad and the equipment phone share a single call record. An assessment remains incomplete without a connection. A stable recheck can be recorded while a call is pending.

The live response code uses observations and a finite dialogue library. The practice event log records a command category, its fixed prompt and game reply. It does not save audio or free-form transcripts. A speech recognizer can still mishear you. See the [clinical review](../ClinicalReview.md) and [Red Cross guidance for a person unable to speak](https://www.redcross.org/take-a-class/resources/learn-first-aid/adult-child-choking).
