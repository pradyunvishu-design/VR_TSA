# Café trainer contact

30 December 2026 · PULSE practice build · Offline fit check

[Compare Olivia and Ethan at frame 35 of CafeDistress](TrainerContact.jpg). The orange end of the uncapped trainer hovered **21.18–32.23 mm** off the patient’s trousers during a simulated hold. The new attachment places the leading edge **0.08–1.37 mm into the rendered fabric** across the sampled poses. The comparison uses Blender reimports of the actual cast, prop and animation FBXs with the same camera for each pair.

[PulseCastActor.Clinical.cs](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Cast/PulseCastActor.Clinical.cs) now selects a measured offset once when binding a café lead. Each frame still follows the right hip–knee midpoint and the horizontal axis between the thighs. Daniel’s contact sits 36 mm forward of the midpoint to preserve reach on his wider trouser leg. The other six keep 19 mm. Other roles, rooms and unknown characters keep the height estimate. The fallback socket, prop normal, hold rules and patient movement are unchanged.

## Checks

- The [profile check](../../../../scripts/ClinicalFit/check.py) compiles the live C# method and checks all 12 cast members, five rooms, three patient slots and an unknown character. It also verifies the source paths used for the active guard and held tool.
- The [geometry check](../../../../scripts/ClinicalFit/contact.py) measures first contact along the trainer axis using guard vertices in its last 5 mm. It samples every integer source frame of onset, distress, relief and monitoring on both body levels for seven adults, totalling 3,318 placements.
- The [reach study](../ReachStudy/notes.md) kept all 66,640 centred rays and 28,560 offset hands on target across the five rooms. With 20 mm of aim drift, café eye-ray misses fell from 27 to 22 on first press and from four to three during a hold. No other room’s counts changed. All 1,505 close café rays were within the current 82° downward travel. At the former 70° limit, 150 rays clipped instead of 130, with no targeting losses after applying the cone.
- The kit fixture checked 350 poses across 28 adult and outfit combinations. The nearest everyday pouch clearance to the trainer site measured 206.1 mm.

**Reach remains limited for tall players.** Within the simulated arm length and allowed trainer angle, 245, 245, 195 and 20 of 245 attempts fit at eye heights of 1.20, 1.45, 1.65 and 1.82 m respectively. These counts match the earlier profile. The study does not evaluate live tracking, animation blending, seat height or physical comfort.

## Reproduce

Use Python 3.13 with the [cast environment](../../../../scripts/CastPipeline/requirements.txt), the project’s .NET 8 test prerequisites and FFmpeg with drawtext. Run from the repository root.

```sh
python -B scripts/ClinicalFit/check.py
python -B scripts/ReachStudy/probe.py
python -B scripts/PersonalKit/cast_check.py
python -B scripts/ClinicalFit/proof.py
```

**Unity capture still needed.** In Play Mode, enter the café with Olivia or Ethan as the lead. Frame the right trouser seam in Scene view and select the outer thigh target in the Hierarchy. Capture the orange guard meeting the seam during a desktop hold, with the Inspector visible. Repeat on the other mesh level, then check a tracked hand and assisted pointing in the headset.
