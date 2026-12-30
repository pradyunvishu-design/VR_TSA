# Editor safeguards for PULSE

From the repository root on a machine with Unity 6000.5.10f1 installed, run the following. The commands use the managed compiler and runtime. They do not launch Unity.

```sh
python3 -B scripts/EditorChecks/scene_safety.py
python3 -B scripts/EditorChecks/check.py
```

The scene check compiles the production guard and scenario catalogue against controlled Editor state. It exercises all 254 clean and dirty combinations for one through seven scenes, a prefab stage, transitions, callback edits, failed verification, a batch startup, pending local commands and a relaunch. The smoke checks exercise the independent temporary learner session, score protection and the Play Mode fixtures. A passing result is not evidence of a live Unity session.

## When the Editor is available

1. Save your work. Open TrainingHub. Add a second saved scene in a disposable review copy and record the active scene, load states and view layout. Choose **PULSE → Verify logic and scene contracts**. Confirm the scene set comes back and check the Console. A passing run writes `output/practice-verification/logic-verification.txt` outside the project's Assets. It leaves the previous Windows report untouched.
2. In that review copy make a reversible edit in the second scene, leave the first one active and repeat the command. It should ask for the second scene's changes to be resolved and leave both scenes in place. Use Undo or save your own edits before switching scenes.
3. Check that focusing the Game view for a capture keeps any undocked Scene window open. Record the entire Editor window. Keep raw captures with their device, date, branch revision, mode and action.
4. Use the closing integration driver only in a distinct batch Editor on a separate checkout. It refuses to start from an interactive Editor. The interactive checkpoint reader stays inactive in batch sessions.

The existing local checkpoint file is `tmp/practice-editor-command.json` outside the Unity project. Use a new request ID for every intentional command, including a retry. A sibling `.last` receipt remembers the latest ID after an Editor restart. The command file and receipt are private working files. Never place a shared command or a credential there.

The scene guard uses Unity’s [scene setup](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.GetSceneManagerSetup.html), [restore](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.RestoreSceneManagerSetup.html) and [stage handle](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.StageUtility.GetCurrentStageHandle.html) APIs. If a callback makes another scene dirty during verification, the guard leaves it open for review.
