# Relay Hall • Before lunch

The visitor at the west table now glances down at the roll or follows the person in the queue. Both hands stay on the lap. The server pauses to listen at each end of the aisle. Guests check the hot menu and takeaway cartons when those items come into view. The guest carrying a tray at the south entrance occasionally checks the station clock, unless engaged with a companion or nearby visitor.

These changes use the existing cast, props and walks. Only Relay's slot 3 changes the shared choice of gesture. The incident, routes, pickups, food transfers, controls, care, clocks and scoring are unchanged.

## What the measurements found

| Question | Offline evidence |
| --- | --- |
| Did the previous arm motion cross anything? | For each of seven adults, on both mesh levels and with both armature axis conventions, the standing-work reach crossed the table or the roll. Of 2,408 sampled frames, 136 intersected the table and 497 intersected the roll. |
| Are the hands clear now? | Both hands and both forearms cleared the table, tray and roll in all 5,096 sampled frames of the two glances. Head direction changed toward each target. |
| Can the server reach a work surface? | The nearest hand-height geometry is 1.88 m and 2.78 m from the two stops. The server now glances toward the actual salad pan or replacement roll without sweeping an arm through empty air. |
| Can the characters see their targets? | 72 static rays reached the menu, cartons, salad pan, roll, queue and clock face. The two replacement roll models were checked at both ends of their yaw range after the original tray was removed. The previous diner could only see the back of the clock. Its renderer bounds also included long suspension rods. |
| Does attention interfere with activity? | 83,566 assertions passed across 4,096 Training and 4,096 assessment plans at 15, 72 or 90 Hz. The fixture checks each stop, the matching-performer guard, direct conversation, nearby visitors, emergency interruption and the unchanged default dwell in the other four rooms. Separately, 192 original room visits passed the desktop and trigger dispatch, controls, pauses, transfer, impact and fallback checks. |

## Reproduce

Run `python -B scripts/RelayRhythm/check.py` from the repository root in the project's Blender Python environment, with the managed SDK and engine reference libraries used by PracticeQA installed. The script creates a temporary directory under `tmp/relay-activity-audit` and makes no scene or asset edits. It runs the original Dining checks and a focused managed trial before reimporting the venue and the cast. The separate PerformanceStudy fixture now uses the shared transform setter once.

Each managed trial samples ten ordinary seconds. The production director and route calculation gave a shortest pre-incident bound of 10.88 s in this sample. The two menu lanes use the authored stops and speed with sampled dwell lengths. The grill arrival, nearby viewer and speaking roles are controlled inputs. These checks exclude real crowd detours, moving occluders, player tracking, timing under load and GPU skinning. Frame counts cover controlled 60 Hz motion samples, not the percentage of actual visits with a visible defect.

## Unity verification

In a normal Relay Hall visit, capture the Game view from the aisle near (−4.15, 0, 1.58) looking toward the seated visitor at (−4.41, 0, 3.05). Keep the hands and table edge visible. In another visit, follow the server at x 0.85 between z 4.08 and 6.78. Check one pause at each end. From the south entrance watch the tray holder near (6.67, 0, −22.62), then step closer during a conversation. Verify the clock glance yields to the visitor. Repeat once seated. These are suggested Editor captures. No Unity screenshots were produced by this study.
