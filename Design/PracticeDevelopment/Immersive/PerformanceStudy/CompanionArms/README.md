# PULSE · How companions use their hands

[Compare Ethan and Lucas at five matching instants](CompanionCycle.jpg)

The [earlier gaze study](../Companions/README.md) showed Ethan holding both arms toward Lucas. At frame 75, his elbows still had about 60° and 55° of bend. The left hand kept rising on a 3.74-second loop through idle and listening poses. During a talking turn the right arm moved forward independently, so the palms could remain out together for up to 1.83 seconds.

The two stationary companions now rest with softer elbows. A speaker looking at their partner raises one hand briefly, with the side, height and timing varying by actor and turn. A new focus, incident or reduced motion brings that hand back down. Assigned answers, startles, phone calls and requests to make space retain their own arm poses. The standing pair appears in all five venues.

## What the replay showed

| Measure | Earlier pose | Updated pose |
| --- | ---: | ---: |
| Frames with an elbow bent 15° or less | 0 | 0 |
| Smallest elbow bend | 18.05° | 26.02° |
| Adult talking frames with both palms forward | 39.67% | 0% |
| Adult talking frames with either palm forward | 94.03% | 29.95% |
| Adult listening frames with either palm forward | 42.62% | 0% |
| Maximum palm movement per frame at 60 Hz | 63.59 mm | 34.50 mm |

A palm counts as forward when its projection along the actor’s facing direction exceeds half the shoulder-to-palm chain length. The talking label refers to the animation state. It does not establish audible speech.

The panel shows **offline Blender FBX reimports** of North Ridge visit 190 with approximate lighting. The replay uses the project’s measured bones, clothing, anchor points, case seeds, opening durations and arm code. It isolates the pair after the initial schedule. Other visitors, navigation and spoken exchanges can change later timing in Unity.

- 112 opening intervals covered 56 Training and 56 Certification visits across five rooms. Each comparison used 102,912 actor frames, including 21,147 adult talking frames. The three deliberately timed turns from the gaze study were checked separately.
- 2,016 interruptions per rig orientation exercised both speaking roles, responder replies, nods, onset, cancellation, reduced motion, directed answers, calls, making space and startles. The check also declined arm control during movement, pickup, carry and support. It checks who owns the phone gesture. The [handset study](../../PhoneFit/README.md) covers its geometry separately.
- 4,154 sampled poses preserved face weights, gaze, torso, legs, anchor and timing. Reimporting both detail levels with both horizontal conventions gave 16,616 skinned poses. The checked forearm and hand regions cleared the torso. Neither actor intersected the surrounding scene. Minimum projected gaps were 485 mm between companions and 448 mm to the pram and Isla. The test omits the continuous shoulder seam. Fingers retain their modeled shape.
- The optional pose replaces the ordinary pair’s arm pass. It uses one float and one flag per actor, keeps the existing distance throttle and creates no scene objects or per-frame collections. Other actors keep the ordinary solver.

## Reproduce

Use the [study environment](../README.md#reproduce) with Blender Python, the managed test fixture and FFmpeg with drawtext. Run from the repository root. Intermediate poses and frames stay under ignored `tmp/performance-study/companion-motion`.

```sh
P=scripts/PerformanceStudy
python -B "$P/cast.py"
python -B "$P/CompanionArms/check.py"
python -B "$P/CompanionArms/fit.py"
python -B "$P/CompanionArms/proof.py"
```

## Unity checkpoint

In Play Mode, stand beside the pair near the North Ridge overlook. In the Hierarchy, expand **Chest → UpperArm_L → Forearm_L → Hand_L** and the right arm. Capture the Game view with one hand raised, then a listening pose. Address the speaker, enable reduced motion and watch the next incident. Check that the gesture releases while eye contact and the requested duty still work. Repeat near the pram in Relay Hall. Live frame pacing, headset views and controller access remain to be checked.
