# Editor safeguards for PULSE

From the repository root on a machine with Unity 6000.5.10f1 installed, run the following. The commands use the managed compiler and runtime. They do not launch Unity.

```sh
python3 -B scripts/EditorChecks/scene_safety.py
python3 -B scripts/EditorChecks/check.py
```

The scene check compiles the production guard and scenario catalogue against controlled Editor state. It exercises all 254 clean and dirty combinations for one through seven scenes, a prefab stage, transitions, callback edits, failed verification, a batch startup, pending local commands and a relaunch.

The smoke fixture runs the production launch guard, coroutine lifetime, verification scope and learner record, export and reset methods. It substitutes the Unity scene, exercise routine and storage. It checks 24 invalid states at two points for both commands, including an active Training case, a paused hub, a pending load, certification, results and rehearsal. It also checks duplicate and accidental launches, valid idle launches, cancellation, nested exceptions, report errors and prior results. A control outside test mode confirms the storage spy detects ordinary writes. Unix hosts also exercise linked output directories. A passing result establishes no live Editor or headset behavior.

## When the Editor is available

1. Save your work. Open TrainingHub. Add a second saved scene in a disposable review copy and record the active scene, load states and view layout. Choose **PULSE → Verify logic and scene contracts**. Confirm the scene set comes back and check the Console. A passing run writes `output/practice-verification/logic-verification.txt` outside the project's Assets. It leaves the previous Windows report untouched.
2. In that review copy make a reversible edit in the second scene, leave the first one active and repeat the command. It should ask for the second scene's changes to be resolved and leave both scenes in place. Use Undo or save your own edits before switching scenes.
3. Check that focusing the Game view for a capture keeps any undocked Scene window open. Record the entire Editor window. Keep raw captures with their device, date, branch revision, mode and action.
4. Use the closing integration driver only in a distinct batch Editor on a separate checkout. It refuses to start from an interactive Editor. The interactive checkpoint reader stays inactive in batch sessions.

The existing local checkpoint file is `tmp/practice-editor-command.json` outside the Unity project. Use a new request ID for every intentional command, including a retry. A sibling `.last` receipt remembers the latest ID after an Editor restart. The command file and receipt are private working files. Never place a shared command or a credential there.

## Optional interactive smoke run

1. Use a disposable review copy with a saved TrainingHub as the only open scene. Enter desktop Play Mode at normal speed, resume if paused, and wait for the five gallery windows. The hub loads FIRST180_Lobby additively. Leave the controls idle. The test drives the camera and ends its own Play Mode session.
2. Intentionally request `smoke` or `smokecaptures` through the local checkpoint file. The second option adds pauses for manual documentation. It does not save screenshots. Avoid adding the test component to a scene object.
3. A rejected request prints `PRACTICE_RUNTIME_SMOKE=FAIL` with the reason and leaves the current Play Mode session alone. The runner checks again before taking ownership in case a learner started a visit while the command was queued. `CHECKPOINT_COMMAND_DONE` only confirms queuing.
4. For a completed test, match the final `PRACTICE_RUNTIME_SMOKE=PASS` or `FAIL` to the same run's `PRACTICE_RUNTIME_REPORT` path. Each report has its own UTC stamp and unique ID under `output/practice-verification/`. A partial `.pending` file is incomplete. Rejected or interrupted requests and failed writes may have no report. Never reuse the archived Windows file under `Design/PracticeDevelopment` to conclude that a new attempt passed.
5. In a review copy, compare the learner’s five mastery scores and any prior reports before and after a run. Log actual Console failures and hardware separately. The automation exercises simulated inputs and never establishes a human certification result.

The scene guard uses Unity’s [scene setup](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.GetSceneManagerSetup.html), [restore](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.RestoreSceneManagerSetup.html) and [stage handle](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.StageUtility.GetCurrentStageHandle.html) APIs. If a callback makes another scene dirty during verification, the guard leaves it open for review.
