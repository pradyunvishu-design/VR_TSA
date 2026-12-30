# PULSE · Overheard conversations

**Practice implementation, with AI-assisted writing and code.** The [43 lines](../../../../New%20Unity%20Project/Assets/Practice/Scripts/SmallTalk/SmallTalkLines.cs) are draft English dialogue. This change includes no recordings, speech synthesis, music or new voices. The [competition review](../EventReview.md) still applies.

## What to look for

Each location has four possible exchanges. Two distinct adults talk about something local. The existing runner and guest can greet one another near a turn. A seated guest can answer without standing up. The scheduler reads the walking job’s remaining travel and minimum dwell before starting an exchange. It cannot change a destination or make anyone wait.

| Location | Example moment | Test observer X, Z in metres |
| --- | --- | --- |
| Switchback | By the sunny window, a customer asks the coffee runner about the house blend. | 5.25, −14.36 |
| Relay Hall | One diner asks another about the salad dressing. | 1.10, −19.10 |
| Parcel Exchange | The driver and coordinator talk about the trip in. | −4.74, −19.20 |
| Fabrication | Two colleagues compare the corner of a drawing. | 0, −21.65 |
| North Ridge | A returning walker asks someone resting near the lookout about the view. | −3.73, −22.65 |

These are observation points for testing. The cast, timing and opportunities vary. Both heads must be visible to the player, within 5.7 m, on the same scene and mutually unobstructed. Existing work gestures, duplicate faces and unready listeners can leave a meeting silent. A second exchange needs a different pair and a 26–37 second interval. North Ridge allows one exchange and keeps the refuge quiet.

## Dialogue handoff

[RoomTalk.Input](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Communication/RoomTalk.Input.cs) advances `TickSmallTalk` after polling the controls. Each turn rechecks its speaker and partner before calling `Say(listener, reply, false)`. An accepted line uses the same caption, actor speech and playback token as a normal reply. The gaze target becomes the partner before the face pose updates. The setting, movement, player camera, consent, clock and score remain under their existing owners.

Use the literal `ambient_*` keys and text in the catalogue. The 20 pairs have 40 unique lines. The last three lines are short witness reactions. Keep delivery conversational, with room to breathe between turns. Record isolated mono takes for each approved adult voice. The shared audio system decides playback, routing and fallback captions. A change to `RoomTalk.Utterance` invalidates earlier playback, including when the microphone takes priority. No line belongs to ROOK or a child.

The existing onset path cancels ordinary dialogue. Training leaves the instructor and incident cues clear. During Certification, an unassisted observer can hear at most one spontaneous concern between 1.68 and 5.4 seconds after onset. The designated call variation gets a chance on every visit of that kind. Other variations are infrequent. A speaker must have witnessed the event, still be attending, have no duty, and be visible and within 4.75 m of the person. A call of “over here” requires the witness to be within 1.9 m of that person and facing toward a player at least 2.7 m away. Recognition, a request or a busy channel ends the opportunity. Dialogue never names a condition or gives a treatment instruction.

## Offline evidence

Run from the checkout root with the existing managed QA dependencies and Places art environment.

```sh
python3 -B scripts/SmallTalk/check.py
tmp/places-py/bin/python -B scripts/SmallTalk/probes.py
```

- The [managed fixture](../../../../scripts/SmallTalk/check.py) exercises the production dialogue path with simulated inputs, motion, visibility and listeners. All 43 keys were reached. Across 2,432 fixed pairing samples at 30 or 90 Hz, the first pass kept 80 matching-face combinations silent. [Changing the café seating](../PerformanceStudy/Seating/README.md) brought this to zero assigned duplicates. Deliberately forcing a duplicate at the start of an exchange or before a reply still suppresses the line. The direct-input suite passed 131,972 assertions, plus 71,893 on rehearsal conversations.
- In 1,344 paired movement trials, current pose checks alone produced 819 answers to 1,144 openings. Looking ahead to the next walking turn produced 826 answers to 828 openings. These trials isolate the specified two jobs for 20 seconds, with up to four additional seconds to answer. They use the authored lanes, entry draws and pace ranges. They omit obstacles, other actors, activity gestures, audio and rig motion.
- The witness tests staged 1,280 encounters with eligible witnesses. There were 430 planned calls and 87 occasional reactions. Separate tests withheld the response for a blocked, busy, unseen or distant event. These counts measure the fixtures, not the expected number of lines in play.
- The [geometry probes](../../../../scripts/SmallTalk/probes.py) found 399 clear partner and observer rays in the offline reimports of venue meshes and retained scenery. The probes sample three head heights and both 1.18 m and 1.65 m eye heights at measured positions. They do not model dynamic crowd occlusion or Unity’s final rendering.
- Managed compilation passed the Mac, Mac Input System, Windows, Quest and both Editor configurations. The Editor and headset still need live testing.

**Capture in Unity when available.** With captions enabled, capture Game view and Hierarchy showing both adults and their name-labelled caption. Capture a second frame after the reply switches speakers. Hold the talk control mid-exchange, pause, then step away and verify no delayed answer. At onset check that the ordinary line clears, the initial incident sound stays distinct, and no diagnosis appears. No Unity screenshot is included here.
