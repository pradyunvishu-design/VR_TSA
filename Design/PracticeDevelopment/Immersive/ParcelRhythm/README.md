# Parcel Exchange • Loading crossing

The dispatcher used to roll the trolley during the first reaction and sometimes started pushing it again while care was in progress. In `ScenarioRoutine.Reactions.cs` the emergency stop now parks the trolley on the first incident frame and reserves its actual position for helper routes. The operator can still orient, react and give an account. A stop signal alone gives no eyewitness knowledge.

In `ScenarioRoutine.Navigation.cs` the operator starts pivoting during the final 0.42 seconds of the existing pause. The west end turns toward the visitor side to avoid the cone at (0.70, 3.15). The east end turns toward the dock to avoid the patient mark at (4.65, 1.60). The walking endpoints, speed, dwell time, incident clock and scoring are unchanged.

## Offline checks

| Check | Measured result |
| --- | --- |
| 4,096 training and 4,096 scored visits at 15, 72 or 90 Hz | The former movement gate allowed travel during orientation in 6,029 cases, up to 1.07 m, and later restarts in 5,668. The revised gate allowed neither in 30 seconds after onset, including 722 mid-turn cases. Walking legs and pauses matched before onset. |
| Eight patient positions with 11,520 overlapping parking samples | All 163 of 168 previously reachable frontal approaches remained available. All 160 sampled helper starts reached the entry and its 1.16 m handoff ring. Both supply aprons and a route past the loading crossing remained available in all eight layouts. |
| Blender reimport and serialized geometry | Minimum sampled separating gaps were 95 mm to static art and 211 mm to fixed colliders using an enlarged deck footprint. All nine seated rays reached the intended desk or window surface. |
| Seven adult rigs at two mesh levels and seven stride phases | All 98 posed grips touched the handle. Its measured forward offset was 370–428 mm. This contact check does not quantify interpenetration. |
| Existing Parcel fixture | 1,791 checks passed across simulated desktop and XR inputs, interruptions, transfer loops and fallback cases. |

Run `python -B scripts/ParcelRhythm/check.py` from the repository root in the project's Blender Python environment with the PracticeQA managed SDK available. The checks compile the production gate, reservation and route methods with test doubles. They use the director's unobstructed lower timing bound, sampled pauses, controlled sight and no player detours. Counts describe this trial only.

The route check blocks both directions and both reversals simultaneously, in 1 cm straight and 1° angular steps, with three forward offsets, three lateral offsets and two endpoint tolerances. The approach is clear through the last green chevron. A parked trolley can occupy the final crossing, so the check also requires a route around it. The reservation is for helper planning. Player movement, teleport checks and the original platform physics are unchanged. Live crowd interference and headset tracking still need a Unity test.

## Suggested Unity capture

In Game view stand near (1.65, 0, 0.60) and look toward z 2.40. Keep the west cone, green strip and cart visible. Record a reversal near onset, wait beyond the operator's initial reaction, then request an account and send a different helper to meet responders. Check that the cart stays where it stopped while the helper can pass. Repeat seated. This study produced no Unity screenshot.
