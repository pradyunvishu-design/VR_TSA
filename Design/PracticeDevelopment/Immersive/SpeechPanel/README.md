# Headset caption visibility

Run `python3 -B scripts/SpeechPanel/check.py` from the project root with the managed compiler from Unity 6000.5.10f1 installed. Set `PULSE_UNITY_HOME` to the version directory if necessary. The script uses an isolated temporary directory. It opens no Unity session, headset, microphone or learner data.

## What changed

The headset still places each new line 1.51 m along the view axis. When the personal panel or the ROOK card occupies that sight line, the caption uses the nearest available lower slot before trying an upper slot. Placement uses the four real card corners, a 32 mm gutter and up to 40 mm of lateral eye offset on either side. The caption remains still through ordinary head movement. A newly visible, resized or recalled card can trigger a new placement, including when the decision panel reopens just after a conversation.

A held teleport preview parks the transcript above the horizon on the left. Replies can change without tracking the aiming hand. On release the transcript returns to its usual layout from the new player position. The panel controls, gaze, pointer routing, draw order and desktop interface are unchanged.

## Offline evidence

The probe compiles the production display and placement code against controlled canvas and transform doubles. It uses the real transcript selector, board pose, visibility accessors and device height settings. It clips the projected obstacle polygons independently against the rays through each caption corner. Percentages measure covered caption area, including the background. They do not estimate how many words a person can read.

| Look relative to the recalled care panel's forward reference | Previous centre-eye coverage | Revised coverage |
| --- | ---: | ---: |
| Straight ahead | 8.17% | 0% |
| 6° up | 22.91% | 0% |
| 6° up and 12° right | 55.77% | 0% |

The regular sweep sampled 287,820 poses at the five device heights from 1.20 to 1.80 m. It varied heading from −60° to 60°, pitch from 30° down to 45° up, roll by ±8° and player location at three stops including 35 cm forward. Six card configurations included the folded panel, arrival, full care and both ROOK heights. Neither eye at ±39 mm showed overlap at placement. The nearest vertical edge stayed at least 0.339 m from the sight centre on the caption plane. The largest centre angle in this sweep was 35.6°. The test also checks status precedence, silent incident cues in all five rooms, timed expiry, menu visibility, delayed reopening, an unchanged line through head rotation, and 20 simulated travel and return sequences.

A separate stress test turns through 360° after walking toward both parked cards. At forward offsets of 0.55 m and 0.80 m there was no overlap across 10,950 eye projections at each stop. At 1.15 m forward, 0.40 m right and 0.30 m above the original eye level the two cards can fill the available reading area. The bounded fallback still had overlap in 56 of 10,950 eye projections, reaching a 67.55% upper bound. Recentring the panel and ROOK from those 32 affected poses restored clear captions in every sampled case. These counts describe the chosen stress grid, not the likelihood in a session.

## Check in headset

1. In Training, open a patient panel and a ROOK lesson. Ask a question, close the menu, and check the reply with the head level and turned slightly up and right. Try folding and recalling the panel while the line is visible.
2. In an unassisted case with sound muted, confirm the incident cue stays readable. Turn away slowly and return. The caption should stay at its world position.
3. Hold a teleport preview through a reply, sweep the floor pointer, then cancel and repeat with a landing. Confirm the ring stays visible, the words can update, and the next caption appears at the new location.
4. Try sitting, standing, and stepping near the board. If the board fills the view, use B or Y on a free controller with the grip released to recall the panel. Check both eyes and confirm that card controls remain usable.

No headset images or human comfort measurements were collected. This geometry check does not simulate lens distortion, real controller timing, Unity canvas rebuild order, partial tracking loss, legibility or continuous walking after a line has been placed.
