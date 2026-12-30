# Debrief interaction check

[Summary](QA-Summary.png) · [Corrections](QA-Corrections.png) · [Room reimport](Blender-Approach.jpg)

The two labelled panels are **offline automated UI tests**. They use the production C# layout, the project wordmark, an Arial reference font and actions from a test fixture. The displayed cases represent no person's results. The separate room proof uses Blender to reimport the installed geometry. Record the actual Unity view separately after opening the Editor.

## Reproduce

Run `python -B scripts/ReviewStudio/board_fit.py` in the project’s Places authoring environment. The script compiles the portable debrief code and exercises the existing Encounter logic with complete, corrected, expired and incomplete runs. It reads neither student records nor microphone input. Set `PULSE_TEST_FONT` and `PULSE_TEST_BOLD` to licensed local regular and bold font files if the Mac supplemental fonts are unavailable. Add `--document` to replace the two labelled QA panels.

126 layouts with 5,228 board elements passed the reference sizing check. The smallest requested face that fit was 28 pixels. The portable tests also check panel bounds, visible labels, pagination and command routes. Unity text rasterization and actual headset readability still need to be tested.

## Check in Unity

1. Run the practice smoke check in an isolated copy. After handover, verify that the review room is loaded in the training shell. The additive gallery should be absent until returning. Capture a full Game view and the Hierarchy with **Review studio**, **Adjustable display** and **Spatial decision panel** visible.
2. On desktop, select any case with the pointer or 1–5. Tab, Shift + Tab and the arrows move the focus. Enter or Space selects. Backspace returns to the case or overview. In XR, point either controller and use its trigger. Recall with B or Y if turned away. Check seated and standing positions, with no head movement imposed by opening the room.
3. Compare **Highlights**, **Corrections** and **Full log** to the local JSON. Missing actions should have a dash. Record an incorrect selection followed by correction. Compare critical errors, the patient course and the first appropriate intervention. Recheck both results and the guide at narrow and wide aspect ratios.
4. Click **Save report** in a real practice run. The local folder is `Application.persistentDataPath/First180Practice`. Check `latest-certification.json` and the `totals` fields. The smoke check writes a temporary test file elsewhere and cleans it up. Avoid sharing personal file paths in documentation.

**Clinical scope.** The panel directs users back to specific responsive-adult exercises. The shared [clinical review and source list](../ClinicalReview.md) applies. The [American Heart Association adult obstruction algorithm](https://cpr.heart.org/-/media/CPR-Files/CPR-Guidelines-Files/2025-Algorithms/Algorithm-BLS-Adult-FBAO-250630.pdf?sc_lang=en), [MedlinePlus traumatic amputation](https://medlineplus.gov/ency/article/000006.htm), and the Red Cross guidance on [anaphylaxis](https://www.redcross.org/take-a-class/resources/learn-first-aid/allergic-reaction-anaphylaxis), [frostbite](https://www.redcross.org/take-a-class/resources/learn-first-aid/frostbite) and [bleeding](https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external) were consulted for practice cues. Medical review by a qualified person is pending.
