# PULSE · Seated interactions

The original seats and accessories stay in place. The new motion layer fits each hand to the object, clears the real tabletop and lowers the object when a guest responds. It runs after the normal seated posture and face animation in Switchback Coffee and Relay Hall.

[Before the fit](Baseline.jpg) · [Fitted grips](Seated.jpg)

Both panels show the same six cameras, visit 180 and frame numbers. Each image uses the team’s FBX cast, venue, furniture and actual accessory meshes. Blender evaluated the skinned poses. The project’s offline CPU renderer approximated lighting, alpha cutouts and backfaces. The images show the source clothing colours without per-visit tint variations. The panels are **offline reimports**. A Unity Editor capture and an in-headset check are still required.

| View | What to inspect |
|---|---|
| Sofia at the reading table | The paperback clears the edge. Both palms support the lower cover. |
| Daniel at the window | His knees tuck under the apron. He holds the cup with both hands and tips it as he reaches his lips. |
| Amara at the communal table | The menu tilts toward her as it rises above the tabletop. |
| Olivia at lunch | Her palm supports the bread. The corner approaches her mouth without her fingers passing through it. |
| Olivia and Daniel | Daniel keeps one hand near the table while gesturing with the other. |

## Implementation

- `Assets/Practice/Scripts/Cast/SeatedVisitor.cs` retains the existing schedules, interruptions, accessories and fallback. The gallery keeps its original path. The separate [resting fit](Resting/README.md) covers the other 13 seats in all five rooms.
- `PulseCastActor.Seated.cs` drives the two hand targets from one prop pose and shares forearm rotation with the wrist. The fitted heights are 740 and 720 mm in the café and 790 and 760 mm in the dining room. Changes to either mesh or table height require another fit check.
- `PulseCastActor.Motion.cs` lets the guest at the café window tuck both feet in one leg pass. The profile accounts for 13–32 mm of cushion compression without moving the anchor or furniture.
- The solver uses the existing arm markers and reach math. It follows the actor’s distance throttle and keeps the last grip when a pose is skipped. Reduced motion softens the chat gesture. A spoken reply or nod cancels the current lift. It can start again on the next scheduled activity.

## Offline checks

The managed probe runs the production visitor schedule, motion, face and contact code against measured rig marks at 60 Hz. It records six seconds per assignment using actual seeded rosters. The test compares the original visitor in commit `dc8b914` with the new visitor and tests both horizontal import orientations. The fixture uses a managed transform substitute and omits live camera tracking, Unity physics and rendering.

- All seven adult models were tested at all 18 seats. The first fit preserved all 6,643 recorded poses across the 13 resting seats. The subsequent lap fit preserved all 2,555 recorded poses from the five active seats.
- The five active seats produced 12,600 consecutive managed frames per orientation. The largest one-frame step was 18.4 mm for a prop and 4.42° for a hand or elbow. Sixteen tests per orientation covered replies, nods, reaction interrupts, reduced motion, pause, throttling, missing marks and recovery.
- Each near and far mesh pass measures the first and every fifth frame of the active seats, plus five frames per unaffected assignment. The geometry probe compares triangles against artwork near the actual seat. It permits normal contact with cushions and the floor. A contact count represents sampled poses, so one sustained overlap can count more than once.
- The interruption check reimports an additional 416 near-mesh frames. No hand, face, accessory or tabletop intersections were detected in these frames.

### Measured contacts

These figures count sampled poses in the five active seats. The fitted column uses the same 2,555 near-mesh samples as the original. The other three mesh and orientation passes also returned zero overlaps for these checks.

| Intersecting surfaces | Original | Fitted |
|---|---:|---:|
| Held item and furniture | 916 | 0 |
| Hand and furniture | 1,475 | 0 |
| Held item and head | 256 | 0 |
| One hand and the other hand | 737 | 0 |
| Hand and face | 228 | 0 |

Across the four fitted passes, the largest nearest-vertex gap from a supporting hand to its prop was 5.29 mm on the far mesh and 3.47 mm on the near mesh. On the near mesh, the closest sampled approach to the lip region was 3.6–6.3 mm across adults and orientations. Unsampled views and real-time transitions still need a visual check.

## Reproduce

From the repository root, use the existing cast and venue review Python environment with Blender 5.3.1, NumPy, SciPy, Pillow, PyYAML and Embreex. The managed tests reuse the installed .NET SDK configuration from `scripts/PracticeQA/compile.py`. The baseline requires the referenced commit locally. Outputs go under ignored `tmp/performance-study`.

```sh
P=scripts/PerformanceStudy
python -B "$P/cast.py"
python -B "$P/trace.py" --baseline
python -B "$P/trace.py"
python -B "$P/trace.py" --mirror
python -B "$P/venues.py"
python -B "$P/poses.py" --variant baseline
for variant in current mirror
do
    python -B "$P/poses.py" --variant "$variant"
    python -B "$P/poses.py" --variant "$variant" --level 1
    python -B "$P/poses.py" --variant "$variant" --interrupt
done
python -B "$P/check.py"
```

To remake the comparison panels use FFmpeg with drawtext support and the font settings from `scripts/NeutralFit/panel.py`.

```sh
python -B "$P/portraits.py" Book Coffee Sip Menu Bite Lunch --width 640 --aa 2 --label baseline --baseline
python -B "$P/portraits.py" Book Coffee Sip Menu Bite Lunch --width 640 --aa 2 --label fitted
python -B "$P/sheet.py" --baseline
python -B "$P/sheet.py"
```

## Editor checkpoint

In Play Mode select **Seated guests → Coffee by the window** and its animated child in the Hierarchy. Show Scene view at the side of the table and the Inspector for **Seated Visitor**. Capture the hold and sip. Repeat at **Eating lunch** and **Looking over the menu** in Relay Hall. Ask a guest a question during a lift, verify the object comes down, then move across the detail transition and verify the wrist stays aligned. The models have open hands without individually articulated finger bones, so check close views of the grip in particular.
