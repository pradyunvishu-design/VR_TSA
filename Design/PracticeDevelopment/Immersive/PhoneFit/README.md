# Witness handset

An eligible adult asked to call for help now looks down at a handset, raises it past the collar and holds it by the ear. The 11.9 s gesture reverses near release. A canceled task, suspended conversation, hidden actor or disabled model puts the prop away.

![Blender review of Evelyn lifting the handset, two other outfits and Olivia after release](Handset.jpg)

The six frames above are **Blender FBX reimports**. The times are positions in the gesture. They do not measure emergency response times or prove an in-game call succeeded. Unity Editor and headset checks remain open.

## How it works

- [PulseCastActor.Phone.cs](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Cast/PulseCastActor.Phone.cs) uses the right palm marker, raises the elbow away from pockets and delays wrist rotation slightly to clear bulky cuffs. Seven fitted offsets account for different hair, helmets and hand sizes. The phone stays rigid relative to the final wrist after torso clearance.
- The existing [call model and field equipment](../FieldKit/Review.md) supply both the body and connected display. The actor creates one visual on first visible use and reuses it after an interruption. The display follows the encounter's simulated connection state. The visual has no collider, inventory entry, dialing, audio or scoring path.
- The cast and layers come from the practice project's [Blender conversion](../Cast/README.md). The contact tests reuse the [ordinary motion reconstruction](../NeutralFit/README.md). This is AI-assisted practice work. It adds no external assets.

## Verification

| Check | Scope |
| --- | --- |
| Posed mesh fit | All 7,672 sampled poses passed across seven adults, four outfit categories and two mesh levels. Maximum sampled grip gap was 4.42 mm and peak rotation per 20 ms interval during a standing lift was 6.43°. The test samples the draw at 50 Hz and checks additional stride and gesture extremes. It measures both arms against the torso, the phone against non-gripping surfaces and the lifting arm against the head, hair and equipment. |
| Managed lifecycle | The production partial ran through 100,217 assertions at 30, 60, 72 and 90 Hz. Stand-ins model the room, wrist, equipment and renderers. The cases include interruption, hand occupancy, visibility changes, duty reassignment, missing art and repeated use. |
| Source and compile | The script checks the existing field model path and integration order. The partial was compiled against the project's installed Unity managed assemblies. |

To reproduce from the repository root, use the [pinned Python dependencies](../../../../scripts/CastPipeline/requirements.txt), the project's .NET SDK and FFmpeg with drawtext. The [ordinary motion notes](../NeutralFit/README.md) describe the optional font paths. The geometry report is written to `tmp/neutral-fit/phone-cast-full.json`.

```sh
python -B scripts/PhoneFit/lifecycle.py
python -B scripts/PhoneFit/check.py --full
python -B scripts/PhoneFit/sheet.py
```

## Capture in Unity

1. In Play Mode, ask an available standing adult to make the simulated call. Capture **Game** at the glance and at the ear, ideally in both a hard hat and a winter coat.
2. In **Hierarchy**, expand the animated actor's **Field instrument call** and select **Equipment pose**. Capture the mesh children and **Inspector** to document the visual-only handset. Check that it cannot be grabbed and that the learner's own equipment is unchanged.
3. Turn away and back, switch mesh levels, pause, resume and interrupt the assignment. Capture the inactive device after release. Verify a single handset is reused and the display changes only when a call is connected.

Only live playback can establish actual camera visibility, import handedness, distant skin weighting, timing against recorded speech and performance on a headset. Individual fingers on this cast move together.
