# Switchback Coffee · service during a normal visit

At the original entrance the espresso group is 31.79 m away. Even walking straight toward it at the fastest desktop speed would take 5.90 s to get within 7 m. The first house extraction previously finished around 4.7 s. A customer scheduled for the main counter had already picked up their cup by 2.95 s.

The [café activity](../../../../New%20Unity%20Project/Assets/Practice/Scenarios/Cafe/CafeActivity.cs) and its [companion](../../../../New%20Unity%20Project/Assets/Practice/Scenarios/Cafe/CafeActivity.Rhythm.cs) now save that first extraction for a visitor who can see the service area. The barista greets the visitor at an open end of the counter and can look back at pickup after the shot. A printed order keeps priority even if the visitor looks away. Only a ticket enables the second group.

Both existing cup carriers can sip again, glance at their drink or acknowledge a nearby adult after settling. The schedules follow their pickup assignments. They use a separate seeded random stream and take turns. The bakery guest keeps the shared witness schedule, removing a duplicate timer. The layer yields to conversations, observation and teleport preview. An emergency shuts down service even during a pour.

All work uses the existing staff, customer rigs, mugs, machine, ticket, animations and cue keys. This change adds no audio files or new dialogue. The two routes, original customer pickups, first tastes, discovery conditions, scoring and desktop recording marks are unchanged. The machine faces the staff aisle. From the customer side, the clearest view is of the worker at the open ends.

## Offline checks

Run from the checkout root with the [existing environment](../ShowcaseLens/README.md).

```sh
tmp/places-py/bin/python -B scripts/CafeRhythm/check.py
```

The fixture runs the original café dispatch checks, then compiles both production café files with simulated people, camera, rays and input. It uses the production visit director, cast and route calculations. Two sequences seeded with 180 and 181 each draw 4,096 visits. Customer arrival times include estimated settling turns. The service lane runs at its authored speed with varied pauses. Tests place an observer at the counter after 9.5, 14 or 21.5 seconds and deliberately hold the room calm for 60 seconds before interrupting it. Actual emergencies can happen earlier.

| Measure | Training | Certification |
| --- | ---: | ---: |
| Visits with a customer at the main counter | 2,559 | 2,554 |
| Initial lead sip already over by earliest possible incident | 1,744 | 3,134 |
| Extended visits with a staff acknowledgement and a house shot | 4,096 | 4,096 |
| Visitor tickets and second shots | 2,048 | 2,048 |
| Matching window guest and conversation partner | 0 | 0 |
| Longest wait for a staff look in these fixtures | 8.70 s | 8.70 s |
| Longest wait for pump start | 12.20 s | 12.10 s |

The original fixture passed 9,794 assertions. The combined fixture passed 61,468, including interruption, off-screen, occlusion and scripted-mode checks. A warmed managed test loop counted 0 B allocated over 12,000 ticks on this machine. Unity frame cost remains unmeasured. Separate Blender reimports checked 48 static rays to the counter markers and all seven adult head heights. The till marker moved west after the receipt unit obscured the shortest sightline.

## Editor follow-up

In the café Game view, approach **ORDER HERE** at (−7.68, 4.18) or **PICKUP** at (−4.12, 4.18) in world X/Z metres. Try both seated and standing eye heights. Watch for a glance or nod, print a ticket and tear it off. Confirm that speech can interrupt a gesture, that the existing spill starts at impact and that ordinary activity stops at onset. Test unhurried exploration as well as a quick response. Moving bodies, tracking, audio playback and actual gaze still need live verification. No Editor screenshot was captured here.
