# PULSE · Resting hands

[Matched views of Olivia, Amara and Daniel](Resting.jpg) · [Active seats and props](../README.md)

Guests in the 13 resting seats now place both hands on their thighs. The palms follow the thigh angle and leave room for thick cuffs. When a visitor notices an incident, one hand rises toward the chest while the other stays on the lap. In Switchback Coffee the raised hand draws back first to clear the table edge.

The panel replays visit 180 at frame 60 using Blender to evaluate the actual FBX meshes and a CPU renderer for approximate lighting. The top row locates the three guests. Each remaining pair uses a fixed camera before and after the fit. The images omit per-visit tint changes, other work outside the view and Unity effects. Editor and headset checks are pending.

## Scope

- `SeatedVisitor.cs` opts in only adult guests with the resting role in a scenario room. The gallery, patients, children and five existing active seats keep their own pose logic.
- `PulseCastActor.Resting.cs` uses the existing two-arm solver and measured profiles for both palms. The two calls in `PulseCastActor.Motion.cs` fit the arms after the legs and retain the existing chest recoil and event envelope during Startle.
- No new meshes, joints, clips, wardrobe resources, physics objects or gameplay inputs are required.

## Offline verification

The production scheduler and arm code run in the existing managed fixture. The tests keep seat positions, visit seeds, timing and accessories fixed. The earlier visitor from `30778d7` supplies the comparison.

| Check | Result |
|---|---|
| 13 resting seats × seven adult rigs, first frame | Hand and trouser intersections fell from 182 of 182 hands to zero. |
| Four resting frames and nine reaction frames per assignment | Zero measured intersections across 4,732 sampled poses on two detail levels and both horizontal import orientations. |
| Closest sampled hand vertex to trousers at rest | The largest gap was 3.92 mm on the near mesh and 7.44 mm on the far mesh. |
| 91 controlled reactions × 96 frames at 60 Hz per orientation | All raised the wrist by more than 130 mm and returned to within 14 mm of resting height. |
| Five previously fitted seats | 2,555 sampled pose records remained byte-identical. |

The geometry test checks each hand against the other hand, head, lower clothing, torso and nearby furniture. It also checks the forearm region against the lower clothing, torso and furniture. The fixture cues Startle for 1.25 seconds toward a point 1.9 m ahead and 1.13 m above the seat anchor. The cue isolates the arm path from visibility checks and emergency timing. Unsampled frames, live retargeting and detailed finger contact still require inspection. The supplied hands do not have separate finger joints.

## Reproduce

Use the [parent environment and prerequisites](../README.md#reproduce). The first five preparation steps can be skipped if current traces and venue data already exist. The archived visitor comparison needs the local Git history.

```sh
P=scripts/PerformanceStudy
python -B "$P/cast.py"
python -B "$P/trace.py" --baseline
python -B "$P/trace.py"
python -B "$P/trace.py" --mirror
python -B "$P/venues.py"
python -B "$P/Resting/measure.py" --preset original
for pose in current mirror
do
    for level in 0 1
    do
        python -B "$P/Resting/measure.py" --preset "$pose" --level "$level"
    done
done
python -B "$P/Resting/validate.py"
python -B "$P/Resting/proof.py"
```

## Editor checkpoint

In Play Mode, select a seated visitor at the Parcel Exchange check-in, Workshop drawing desk or North Ridge bench. Show the guest and both hands in the Scene view beside the Hierarchy and the Seated Visitor Inspector. Capture the same seated guest at rest and during a reaction. At the café, check the right hand against the round tabletop during its rise and return.
