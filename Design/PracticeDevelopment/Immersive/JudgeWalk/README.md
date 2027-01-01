# PULSE · Gameplay review

**Practice build · Unity 6000.5.10f1 · macOS**
The question for this review was whether a new player could see the emergency, understand the interaction and tell how the case ended. The [TSA challenge](https://tsaweb.org/competitions/themes-and-problems?hspage=4&mspage=2) and [VR event guide](https://www.pca-tsa.org/HS/HS%20-%20VR.pdf) informed that review. This is AI-assisted development evidence. It carries no judge score, clinical validation or event clearance.

## What a player sees

| Moment | Finding and change | Evidence |
| --- | --- | --- |
| Finding the patient | A floating prompt crossed the subject. It now sits below the sightline and passes clicks through. During tool use the active step takes priority over a generic key prompt. | [Café](T0-incident.jpg) |
| Applying equipment | A solid blue-green hit volume hid the injury. An open, depth-tested guide tracks the relevant body part in Training. It has no collider, clears after treatment and stays out of Certification. | [Before](before-pressure.jpg) · [After](T2-pressure.jpg) |
| Watching the room | Witnesses raised and dropped their hands abruptly. The startle now has separate rise and release speeds. Workers ease out of a reach when moving away from a counter. | [Observation](T0-incident.jpg) · [Checks](Checks.txt) |
| Calling for help | Phone names changed during the same case. The control now reads “Practice phone” in both modes. Confirmation describes a simulated call. | [Care](T1-backblows.jpg) |
| Reading captions in a headset | In a stress test, moving 1.15 m forward plus a lateral and vertical offset put captions behind a parked card. The fallback now checks the edges from both eyes and searches a wider arc. It leaves the card in place. | [Stereo checks](Checks.txt) |
| Receiving feedback | Desktop used to show “Case complete” after running out of time. Both displays now distinguish timeouts, escalation, submission and successful handoff. The headset Training debrief keeps the correction alongside skill results. | [Handoff](C0-result.jpg) · [Timeout](12-timeout.jpg) |

## Walkthrough

1. Start at the [hub](00-hub.jpg) with a guest profile. Check [initial progress](00-menu.jpg) and the separate [CPR rhythm preview](00-cpr-score.jpg).
2. Visit [Switchback Coffee](T0-exam.jpg), [Relay Hall](T1-backblows.jpg), [Parcel Exchange](T2-pressure.jpg), [Fabrication Workshop](T3-preserve.jpg) and [North Ridge](T4-protect.jpg). The test waited for incidents, inspected the patient, chose the priority and condition, used the simulated handset and exercised equipment handlers through stabilization.
3. Check [Training feedback](T2-result.jpg) and the [unlocked assessment](05-earned.jpg). Complete all five shuffled cases without ROOK or placement guides, inspect [the debrief](10-report.jpg) and [return to the hub](11-exit.jpg).
4. Start a separate attempt and invoke the timeout outcome to inspect the receipt. The test exercised that outcome directly without waiting for a real deadline.

## How to interpret these results

- The JPEGs are Unity Editor Play Mode captures from an isolated project copy. The before image came from an earlier run with separate local ROOK work present. Compare the wound marker only. The current captures use the reviewed branch files.
- A temporary driver moved the camera, used the portal handlers, selected the known patient and diagnosis, stepped through interactions and submitted cases. It skipped the optional warm-up. The rhythm drill used its built-in preview. Simulated keypad confirmation used the QA focus exemption because the Editor stayed in the background. The player build excludes the driver.
- Scripted scores test the game rules. They do not measure how easy it is for a beginner to discover the patient. Accelerated observation time and scripted input also make the run unsuitable for timing or frame-rate claims.
- The routine checks also exercise seating, crowd roles, actor surfaces, navigation, emergency cues and treatment contacts. A separate actor-relative motion probe sampled wrist, head and root positions. The same café witness's peak sampled arm speed during the startle fell from 4.53 to 3.73 local units per simulated second. This is one matched example.
- Two isolated batch launches logged an exception in Unity Editor's SearchDatabase indexer before the routine checks. Keep this separate from gameplay results. The check runner completed. The Mac also reported no default OpenXR runtime, so the walkthrough used desktop rendering. No version upgrade or changes to the user's search index were made.

## Before demonstrating

Give someone unfamiliar with the controls a run with no coaching. Observe whether they pick the right patient, open the handset and read the outcome. Check headset fit, controller reach, haptics, stereo text, microphone input, spatial sound and frame pacing on the intended device. Unity stayed muted for the automated runs. Have the team and advisor review authorship, clinical content and submission materials separately.
