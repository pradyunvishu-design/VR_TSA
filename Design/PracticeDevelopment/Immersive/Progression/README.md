# PULSE | Training and replay

**Practice build · Unity 6000.5.10f1 · macOS**

[Open the offline gallery](index.html) after extracting the archive.

Branch `codex/pulse-immersive-practice` · [starting revision](https://github.com/pradyunvishu-design/VR_TSA/commit/d4a456b) · [parent of this change](https://github.com/pradyunvishu-design/VR_TSA/commit/25de810)

Open **TrainingHub**. Press **H → Players & ROOK** or use **Player / ROOK** on the spatial training record. Pick a local player or Guest, then try Switchback Coffee. Take a ticket or skip the warm-up. After an imperfect attempt, use **Practice this action** to repeat the movement. Use **New full case** to improve the score.

![Café practice result with the immediate practice option](captures/05-debrief.jpg)

## What a player can earn

- A first successful Training rescue earns 100 XP and opens that room's replay in **Stories & records**. A clean 100% adds another 100 XP and a ROOK finish. A perfect first visit earns both awards. Repeating the same achievement earns no extra XP.
- Recruit starts at 0 XP. Responder starts at 100, Specialist at 400 and Lead at 800. The five-room maximum is 1,000 XP. Master three rooms to unlock the optional signal challenge on available replays. Look at the changing board briefly before the emergency and finish the rescue to record it.
- Certification needs **five separate 100% Training scores on the active profile**. The result screen covers all five randomized cases. The desk, coach and observation prompts stay out of the assessment. A successful assessment opens ROOK's victory preview on return. This is an in-game practice result only.
- Up to 12 players can save locally. Rename the active profile on desktop or cycle aliases in VR. Guest starts fresh and leaves no player record or report. The field record keeps the last five comparable scores per room, input and mode. The display uses the most recent input in that category.
- Have scores from before profiles? On a fresh saved profile choose **Review previous device progress** or **Review old scores**. Confirm the intended player before importing. This copies the old local values once, retains their source and resumes an interrupted transfer into the original destination. It does not sync two computers. Completed and unfinished assessments have separate JSON files under the player's local `First180Practice/Player-N` directory.

## Development log and screenshot index

The 36 linked JPGs are original Unity Editor **Game view** captures from isolated Play Mode runs on the Mac. They show the rendered game area only. Scripted inputs, test player names, programmatic camera placement and simulated case outcomes made the screens repeatable. No headset, human scores or manually operated controls are implied. Each link opens its full image. The source files below are under `New Unity Project/Assets/Practice`. The saved lobby and scenario scenes, model files and project settings were left in place.

### 01 · Establish the baseline

Before changes, [TrainingHub](captures/01-hub.jpg) shows the existing gallery and [the café](captures/01-cafe.jpg) shows its arrival view. The isolated baseline traversed all five room and hub pairs. The final code also includes the intervening panel update from `25de810`. Separate working edits to ROOK and handoff prompts were excluded from the release snapshot. The initial test ran alongside ongoing local work, so the code snapshot and the observations are recorded separately.

### 02 · Make the first interaction optional

[Entrance](captures/02-warmup.jpg) shows the arrival instruction and skip option. [Till](captures/02-ticket.jpg) shows the target and control hint. [Incident](captures/02-incident.jpg) shows the same counter when patient assessment replaces the warm-up. The patient is outside this frame. The run accepted both printing and collecting the ticket. The script triggered the emergency after collection.

`Scripts/PracticeRoom.Tutorial.cs`, `TutorialPace.cs`, orientation and the five activity scripts use accepted prop actions, measured approach and idle time. The optional window ends by 24 seconds of active tutorial time. ROOK reacts without taking over the player's view.

### 03 · Keep players separate

[Profile controls](captures/03-profiles.jpg) show the selector and rename field. [Guest](captures/03-guest.jpg) shows the temporary record. [Second player](captures/03-other.jpg) shows Kai at 0/5. Compare with [Riley at 5/5](captures/09-training.jpg). A restart restored Riley, the equipped finish and 1,000 XP.

`Scripts/PracticeSession.Profiles.cs`, `ResponderProgress.cs`, `Interface`, gallery, rhythm drill and session code separate attempts, settings, skill bests and reports by player.

### 04 · Show a correction at the target

[Placement error](captures/04-placement.jpg) shows the translucent glove at the training target. [After retry](captures/04-retry.jpg) shows the target and demonstration cleared as the step count advances. The scripted retry bypasses the normal feedback call, so the previous text is still visible in this frame. The first accelerated run captured only the text. These two frames come from a separate run with time for the tool and target to initialize.

`Scripts/Care/PracticeRoom.Rehearsal.cs` reads accepted action records. The visual glove has no treatment authority. Reduced motion uses a stationary pose. A new scored action clears the previous demonstration.

### 05 · Repeat a skill without rewriting the result

[Before](captures/05-debrief.jpg) shows 86%, one error and the story reward. [Exercise](captures/05-practice.jpg) shows the unscored injector rehearsal. [After](captures/05-return.jpg) shows the same 86% after opening and closing practice twice. These panels wait for release before accepting a new press. Use **Space**, the **right mouse button**, or **either VR grip**, then release when prompted.

`Scripts/Care/SkillRehearsal.cs` and `PracticeRoom.RehearsalMotion.cs` reuse isolated versions of eight skill mechanisms. The list covers the injector, back blow, abdominal thrust, pressure, tourniquet, recovery carrier, insulation and hand protection. The separate CPR rhythm drill stays independent.

### 06 · Unlock the second café shift

[Field record](captures/06-field-record.jpg) shows 100 XP and Morning Rush after the corrected rescue. [Replay entrance](captures/06-morning.jpg) adds order displays to the same café approach. [Copper](captures/06-rook.jpg) shows the equipped finish after a clean retry. [Ready board](captures/07-signal-0.jpg) shows the café signal registered on a later challenge.

`Scripts/Places/PracticeRoom.Stories.cs` and `ScenarioRoutine.Stories.cs` vary walking starts, waiting times, social actions, signs and sound cues on the existing routes. The replay leaves the clinical decision rules in place.

### 07 · Give each location its own activity

Each row links the base entrance, observed replay signal and a separate unscored exercise. These are independent visits. Snow stays outdoors. Whiteout changes the weather where the existing snow emitter is available and respects reduced motion.

| Location and opening activity | Replay and signal | Example rehearsal | Finish |
| --- | --- | --- | --- |
| [Relay Hall · load the lunch tray](captures/07-intro-1.jpg) | [Lunch Rush · Pick up](captures/07-signal-1.jpg) | [Abdominal thrust](captures/07-skill-1.jpg) | Cobalt |
| [Parcel Exchange · file a slip](captures/07-intro-2.jpg) | [Shift Change · Loading](captures/07-signal-2.jpg) | [Tourniquet](captures/07-skill-2.jpg) | Citrus |
| [Fabrication Workshop · seat a bracket](captures/07-intro-3.jpg) | [Handover · Handover](captures/07-signal-3.jpg) | [Recovery carrier](captures/07-skill-3.jpg) | Orchid |
| [North Ridge · reset the wind gauge](captures/07-intro-4.jpg) | [Whiteout · Gusts](captures/07-signal-4.jpg) | [Hand protection](captures/07-skill-4.jpg) | Glacier |

### 08 · Preserve the five-case assessment

[Locked](captures/08-locked.jpg) shows Lead rank and four mastered rooms. [Unlocked](captures/08-unlocked.jpg) shows the fifth mastery enabling Start certification. [Unassisted arrival](captures/08-assessment.jpg) shows the location brief without ROOK or a task hint. [Failed assessment](captures/08-fail.jpg) shows a timed-out case and 4/5 stabilized. [Passing assessment](captures/08-pass.jpg) shows 5/5 stabilized and the component scores. The times and percentages are fixture values.

The session, desktop and spatial panel code isolate assessment, disable practice during the run and retain the existing scoring rules.

### 09 · Return and verify

[Return to the studio](captures/09-return.jpg) shows the victory preview unlock. [Training record](captures/09-training.jpg) shows 1,000 XP, all five rooms and the CPR shortcut. [Selected verification output](Checks.txt) contains the checks behind these images. The release app was built from the selected project files without the scenario-driving test harness.

## Verification and open checks

| Check | Result and scope |
| --- | --- |
| Unity project | 3,353 baseline assertions and 3,358 after the added ledger checks. All five route suites passed. Seven enabled scenes and 798 distinct asset GUIDs were checked. |
| Rules and UI | 3,040,796 C# assertions including all 120 possible case orders and eight skills at eight frame rates. 696 desktop panel clicks and 515 portable frame-study checks. The projected navigation check found 474 of 480 sampled approaches clear, with at least nine at every mark. |
| Editor | 2,043 live routine checks over 11 visits, two scripted assessment runs, all five signals, a profile restart and spatial-button callbacks. Editor Search raised an indexing exception in the isolated project. The gameplay checks continued. |
| Mac | The release build passed deep signature verification. A separate instrumented player passed five entries and returns, CPR open and close, simulated interrupted import, retention of the source, duplicate prevention and Guest isolation. An initial test attempted the switch during gallery loading. The repeat waited for readiness and used a graphics device. |
| Other targets | Managed code compiled for both Mac input configurations, Windows, Quest, Mac Editor and Windows Editor. Windows player support and a working headset runtime were unavailable on this Mac. |
| Performance and audio | Baseline and first-pass room samples in the background Editor clustered near 100 ms per frame due to background throttling. Later samples varied with focus. No device performance conclusion follows. Unity playback was muted. Sound balance remains unverified. |

**Remaining captures and playtests.** In Unity, dock Hierarchy beside Game with TrainingHub and then each loaded room expanded. Capture the café from the patient's side as a ticket is interrupted. In Scene view frame the approach lane and patient together for each replay. Select the live TreatmentManager in Inspector while the glove is visible. Capture the spatial pointer over Practice this action from a real headset. Record the Console and compare matched foreground Profiler CPU and GPU captures in the busiest room on each target. Check both hands, seated and standing reach, text, teleport, reduced motion and comfort. Repeat on a Windows player. Arrange a listening pass before judging sound. Have three first-time players try the café without verbal hints and repeat any step that stops two of them. These observations and captures are pending.

## Reference notes

The role of the rehearsal prompts is limited to the existing practice interactions. The injector wording follows the [specific auto-injector label on DailyMed](https://www.dailymed.nlm.nih.gov/dailymed/fda/fdaDrugXsl.cfm?setid=28649bcc-648c-c977-e063-6394a90a0b2b&type=display). Adult choking, bleeding and tourniquet wording draws on the American Red Cross pages for [choking](https://www.redcross.org/take-a-class/resources/learn-first-aid/adult-child-choking), [bleeding](https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external) and [tourniquets](https://www.redcross.org/take-a-class/resources/articles/how-to-apply-a-tourniquet). The carrier and cold-exposure exercises refer to MedlinePlus on [traumatic amputation](https://medlineplus.gov/ency/article/000006.htm) and [frostbite](https://medlineplus.gov/ency/article/000057.htm). Have a qualified instructor review the simulation before educational use. This AI-assisted practice work is separate from any competition submission.
