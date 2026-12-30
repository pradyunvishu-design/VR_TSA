# PULSE worker poses and equipment fit

![Six Blender reimports of Parcel Exchange and Workshop poses](WorkerFit.jpg)

**Offline geometry review.** Each caption identifies the actor, source clip and frame. The top row shows palm contact, the secured cover in the early-resolution branch and the raised windlass. The bottom row shows support beneath the closed end, a quarter turn and the locked trainer. These are separate animation states. Blender uses studio lighting and plain cloth so the contact areas remain visible. Unity Editor and headset review are pending.

## What changed

The three `PulseCastActor` partials in `Assets/Practice/Scripts/Cast` now bring the elbow forward, centre the supporting palm over the wrap and move the wrist around the cover. The Workshop idle support leaves the front clear. The Parcel hand passes above its opposite wrist. The alert patient helps after the pressure action and releases when the existing state calls for it. The band, treatment targets and fallback strap share one fitted centre.

The runtime reads five measurements from `SleeveFit.For` once at bind time. Only the primary worker runs the pose adjustment. It costs one two-bone reach for the resting hand and one further reach during assistance. All mesh inspection runs offline. The clips, cast FBXs, workwear, equipment assets, treatment state machine and other scenarios are unchanged by this adjustment.

## Measured fit

At frame 30 of the pressure clips, the earlier pose placed hand vertices **11.4–23.9 mm inside** the sleeve. A quarter-turn check also found band intersections in all 28 actor, room and mesh-level combinations. After the adjustment the palm surface was within **1.64 mm** of the nominal centre of the cloth in sustained holds. The Workshop mask edge stayed at least **3.52 mm** inside the cover.

| Adult | Maximum palm distance | Minimum strap clearance | Minimum Workshop mask margin |
| --- | ---: | ---: | ---: |
| Amara | 0.27 mm | 0.83 mm | 14.62 mm |
| Olivia | 0.31 mm | 0.89 mm | 23.34 mm |
| Sofia | 0.76 mm | 0.86 mm | 12.43 mm |
| Evelyn | 0.77 mm | 0.89 mm | 3.52 mm |
| Ethan | 0.60 mm | 0.84 mm | 21.94 mm |
| Marcus | 1.64 mm | 0.88 mm | 25.53 mm |
| Daniel | 0.60 mm | 0.86 mm | 16.57 mm |

- **Strap.** The existing `BandPosition` rule tries a centre 63.5 mm from the target toward the elbow. On these 14 adult layouts the strap would overlap the joint exclusion, so the existing 83 mm upper-arm placement applies. Only the centre *in that plane* changes. These numbers describe simulator geometry.
- **Profiles.** Clip the posed arm triangles to the full 38 mm strap width. Project the vertices and edge crossings into the strap plane and fit a circle around the combined sections of both body levels. The first three values in each row of `SleeveFit.For` are lateral shift toward the affected shoulder, depth inward and inner radius, all in millimetres. A negative shift moves inward across the chest. The radius includes about 1.1 mm reserve before accounting for the band's 40 facets.
- **Hand.** The final two values set palm thickness and lateral wrist clearance at onset. They use the reimported skin, wrist and hand marker. The fingers rotate as one hand. The distance column measures the closest point on a palm triangle to the front centre of the cloth. The interaction socket sits another 4 mm outward.
- **Coverage.** The Workshop test cuts the forearm at the same UV2 threshold of 0.24 as the runtime. It measures the edge against the capped 18-sided sleeve. This avoids counting hidden parts of coarse triangles as an exposed hand.

## Verification

The full pass exercises 8,176 native frame and mesh combinations across seven adults, two rooms and two mesh levels. It checks hand contact, the opposing arm, garment clearance and the Workshop mask. A separate device sweep uses 1,442 band placements and 126 applied-pad placements. It follows the imported survey points, pull gap, raised rod, half turn in 22.5° increments and locked pose. The rigid parts retain their size.

The transition check adds 2,632 near-mesh samples across 56 starts at 30, 60, 72 and 90 Hz. It approximates the 160 ms fade from the neutral clip using joint rotations. There were no tested hand, forearm or vest intersections during those starts. Before the emergency, the underlying neutral pose still brushes a sleeve against a vest at 14 of the 56 starting positions. The case-specific adjustment begins with the incident, preserving normal venue activity.

The circular band can leave space at the side of a tapered or oval sleeve. The tests cover sampled poses and named contact surfaces. They cannot validate Unity compression, controller tracking, interactive placement, lighting or all viewing angles. The [cast notes](../Cast/README.md) and [equipment review](../FieldKit/Review.md) record the source assets. These practice changes use AI-assisted code.

### Repeat the checks

Use the [cast pipeline environment](../../../../scripts/CastPipeline/README.md) from the repository root. The checks need the checked-in assets. Local intermediate reports and render frames go under `tmp/pressure-fit`. The panel command replaces `WorkerFit.jpg` and requires FFmpeg with drawtext plus Arial and Courier New. Set `PULSE_FFMPEG` and `PULSE_FONTS` for other installations.

```sh
PY=tmp/cast-env/bin/python
"$PY" -B scripts/PressureFit/check.py --all-frames
"$PY" -B scripts/PressureFit/blend.py
"$PY" -B scripts/PressureFit/panel.py
```

### Unity evidence to capture

Open Parcel Exchange and Fabrication Workshop in Play mode. Pause during pressure, the raised windlass and the locked state. In Scene view, select the patient's fitted band and frame both hands, the vest and the closed sleeve. Include the Hierarchy and Inspector. Capture the early-resolution Parcel pad separately. Check both mesh levels, replay the startle, inspect the elbow from both sides and verify the treatment targets follow the same surfaces in Game view.
