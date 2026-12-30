# North Ridge · Boot prints in fresh snow

Two ordinary hikes ran through untouched snow. The refuge approach is 3.31 m long. Its centre line fell 0.699–1.877 m from the nearest existing tread. For the 3.71 m eastern trail the gap was 1.488–3.450 m. These distances use 704 samples of the two paths and the original footprint mask. The regenerated snow plate matched the project atlas pixel for pixel.

**The hikers now leave temporary impressions.** `Scenarios/Trail/Footing` reads planted boots after the cast pose update. Each tread follows the named rig’s measured sole length, side, toe direction and centre. The marks soften as wind sweeps across the trail. The original snow texture stays in place. The covering is purely visual and has no colliders, audio, controller tracking or route changes.

Every ordinary walking role uses this same logic. Seated actors, the player, the refuge deck and the timber lookout produce no prints. At onset, new marks stop for everyone and existing impressions finish fading. The effect reads no lead identity, patient status, scenario score or mode. Pausing stops the clock.

## Reproduce the offline checks

Run from the repository root with the local Blender Python environment and the installed managed compiler. The first command produces the measured 60 Hz cold-outfit contacts for the second.

```sh
tmp/places-py/bin/python -B scripts/GaitStudy/reimport.py --steps
tmp/places-py/bin/python -B scripts/NorthRhythm/check.py
```

| Check | Measured result |
|---|---|
| Boot fit | 260 forward contact samples from 11 rigs. The two path directions and a separate turn test gave 326 placements. The largest longitudinal offset between the dark tread midpoint and supplied sole centre was 1.93 mm. The smaller rigs are extra stress tests. |
| Ground and approaches | Replayed straight contacts on the two ordinary paths. All 5,704 vertices of those 124 impressions sat 3 mm above the reimported snow. All 248 rays from the two eye heights cleared static art and boxes at all eight possible incident marks. Moving people can still occlude the view. |
| Interruption | The same test contact yielded identical geometry for all 12 walking slots in both modes. Seated and inactive roles, duplicate signals, pause, distant viewing, onset, missing material support, displaced ground and both standard and optional cell layouts were exercised. |
| Wind | Sampled wind seed 41 under three weather settings at 15, 60, 90 and 120 Hz. The marks faded completely in 4.61–6.42 seconds. The existing 256-plan trail fixture also passed its controls, onset, shelter and weather checks. |
| Cost | One dynamic mesh with a 96-print ceiling, 4,416 vertices and 2,688 triangles. Approx. 119 KiB of vertex and 16-bit index data before driver overhead. Zero managed bytes in 12,000 warmed updates of the CPU track field. Native uploads and frame times need a device profile. |

The layer reuses the two snow emitters’ existing `Art/Alpine/Spindrift.mat` and `SnowGrain.png`. All verification above used managed doubles, Blender reimports and geometric tests. The local fixture may emit an unused-field warning for the existing `EquipmentDouble.sideFace` in `ControllerDouble.cs`. No Unity Editor or headset capture was made.

## Unity checkpoint to capture

Open `Trail_Frostbite` in Play mode. Before onset, watch from **(4.73, 1.18, −1.30)** toward the eastern walker at **x 7.18**. Try **(0.97, 1.65, 3.65)** looking toward **x −0.83** beside the refuge. Look down enough to see the trailing heel and toe. In the Hierarchy select `TrailActivity | local activity / Fresh boot marks` and capture Game view alongside its Mesh Renderer. A follow-up from the same position after the wind has brushed the tracks away documents the fade. Check both eyes on a headset for ground flicker and use Frame Debugger to confirm the actual draw count.
