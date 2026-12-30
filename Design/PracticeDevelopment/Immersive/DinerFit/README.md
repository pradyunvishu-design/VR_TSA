# Diner glove contact

30 December 2026 · PULSE practice build · Offline review

[Compare the upper back and abdomen at frame 35 of DistressLoop](DinerContact.jpg). The images show Blender reimports of the actual cast and FieldKit desktop glove meshes. Each pair uses the same camera, patient pose and selected target.

The old display placed the glove’s contact marker at the centre of the scoring target. Different clothing, hairstyles and body shapes left gaps of up to **78.93 mm** or buried the glove up to **14.89 mm**. The new display seats the glove slightly into the visible surface, **0.06–3.83 mm** across the measured placements. Sofia’s long hair crosses the upper back and is the first visible surface in that pose.

The [cast profile](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Cast/PulseCastActor.Airway.cs) supplies a signed depth and palm tilt for each adult. The [gesture manager](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Airway.cs) uses the fit only on a supported, settled lead when a desktop press selects the matching site. The [presentation code](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentTool.Presentation.cs) follows the patient’s up axis through the reaction and returns the hand after the final gesture. Tracked controllers keep their physical grips. The scoring targets, patient animation, stance, timing and action counts are unchanged.

## Offline checks

- [2,674 geometry samples](../../../../scripts/DinerFit/measure.py) covered seven adults on both mesh levels, every source frame of DistressLoop for both gestures, CareReaction for the fist, and peak patient reaction every eighth frame. The probe measures first contact along the approach direction from the glove vertices. It fixes the up axis for the depth comparison and checks camera roll separately.
- [196 managed gesture sets](../../../../scripts/DinerFit/HandChecks.cs) covered both modes, both actions and seven rates from 15 to 144 Hz. The largest distance from the animated tip to its fitted position at first contact was 0.47 mm on stationary targets. Each release returned the glove home. The fixture verified that tracked hands stayed put.
- **42 camera and rate combinations** crossed the former near-vertical orientation threshold. Peak glove roll error during the simulated reaction fell from 95.6° to less than 0.1°. The full care fixture also passed.
- The [five-room reach probe](../ReachStudy/notes.md) produced exactly the same output before and after this display change, including 875 poses, 66,640 centred rays and 60 gesture sequences.
- These tests check settled geometry and managed transforms separately. They omit live motion blends, head tracking, optical effects and controller comfort. The fit leaves the selected target in its existing location, which can differ from the visible glove tip.

## Reproduce and capture

Use Python 3.13 with the [cast dependencies](../../../../scripts/CastPipeline/requirements.txt), the project’s .NET 8 test prerequisites and FFmpeg with drawtext. Run from the repository root.

```sh
python -B scripts/DinerFit/check.py
python -B scripts/DinerFit/measure.py
python -B scripts/ReachStudy/probe.py
python -B scripts/DinerFit/proof.py
```

**Unity capture still needed.** In Play Mode, select Olivia as the diner lead. Frame the upper back in Scene view with the glove and target selected, then check the reaction from both sides in Game view. With Evelyn, use a visit requiring the second gesture. Capture the thumb at the abdomen and check that the glove retracts after the last release. Repeat on the far mesh and confirm both tracked hands stay aligned to their controllers.
