# Returning to observation after care

A hand pose still occupies the treatment grip. In Relay Hall, the original prompt invited a free-trigger check while the other controller was reserved for support. On a single pointer, using the selected pose on the face after relief could register a critical repeat. The same input lock applies to supplies that disappear visually after use.

Training now asks for **Q** on desktop or **release the grip button** in VR before a check when an incompatible tool or pose is active. The live step and ROOK then return to the current check. The observation card and gloves support checks directly. ROOK keeps the confirmation or correction that precedes the check, including the stop cue in Relay Hall. Independent warnings and the trainer guard inspection retain priority. Assessment receives no new prompt. Scoring and input routing are unchanged.

## Offline verification

Run `python3 scripts/HandoffPrompts/check.py` from the repository root with the project’s Unity 6000.5.10f1 .NET SDK available. Set `PULSE_UNITY_HOME` for a custom install. The test uses a disposable directory under `tmp/usability-sweep`. It never starts Unity or writes a learner profile.

The last run passed 4,709 assertions over 225 scripted visits at 30, 72 and 90 Hz. Each rate covered desktop, either controller as the active hand, and either side alone with assisted controls.

| Visits | What was checked |
| ---: | --- |
| 75 | Five clean Training cases per control and rate combination. All earned 100% after a fresh check and correct diagnosis. |
| 75 | The same rooms in assessment. No instructor or contact cue. |
| 45 | Shorter assessment branches for the diner, dispatch lane and workshop. |
| 30 | One deliberate extra airway action after relief, across both modes. Every repeat still counted as critical. |

The harness reuses the managed care doubles, real procedure states, room decision code, observation and scoring logic, and ROOK’s actual caption and replay methods. It uses assisted input samples to set up interventions, then exercises the handoff and repeat paths. Stand-ins supply poses, line of sight, consent, call connection, delivery, labels and timing. The results establish logic and text changes only.

## Editor and device follow-up

1. In Relay Hall Training, keep the last pose selected after relief. Confirm ROOK says to stop and prompts Q or grip release. Repeat the instruction once. Return the pose and check that the next cue changes without a second button press.
2. In the café, verify that the guard check appears before the return prompt. At dispatch and the workshop, confirm the dressing is still required after returning the tool. On the ridge, confirm the cue remains visible when the cover disappears from the hand.
3. Try the card and gloves without returning them. Repeat a case with a single controller on each side. In assessment, confirm no ROOK message or return hint appears. Use a separate practice profile for any deliberate mistake tests.

Headset tracking, control mapping, actual screen placement and legibility still need hands-on verification. No screenshot or headset run is claimed.
