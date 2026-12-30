# Pressure handoff

30 December 2026 · PULSE practice build · Offline review

[Compare the three handoff views](PressureHandoff.jpg). In Parcel Exchange and Workshop, the red handheld pack remained visible after a successful transfer. The worker’s fingers passed through it. When the injury resolved early, the pack also obscured the secured dressing.

[TreatmentManager.Pressure.cs](../../../../New%20Unity%20Project/Assets/Practice/Scripts/Care/TreatmentManager.Pressure.cs) now hides the held pack’s artwork once the transfer succeeds. The grip remains under player control. Returning the item restores its tray appearance. A subsequent pickup stays at the grip without applying pressure twice. Patient poses, care conditions, scoring and treatment targets are unchanged.

## Verification

- The [managed care fixture](../../../../scripts/WorkerFit/TransferChecks.cs) reproduced **480 duplicate packs in 480 transfers** before the change. The same transfer matrix returned **zero duplicates** after it. Tests covered both rooms, both modes, desktop, assisted and two-hand controls, five frame rates and eight seeds. They included 45 early resolutions, normal releases, interruptions and repeated pickups. Four additional checks verified that breaking contact before the handoff leaves the pack visible.
- The [Blender reimport](../../../../scripts/WorkerFit/reimport.py) fixes the camera after seating the pack at frame 30 of the distress clip. At frame 30 of the pressure clip the old pack intersected the assisting hand in all 28 combinations of seven adults, two rooms and two mesh levels. At frame 25 of RoadRelief the old pack intersected the secured dressing in all 14 early-resolution previews.
- Each pair keeps the same pose and camera. The comparison toggles only the handheld pack. Studio lighting and the [existing sleeve reconstruction](../PressureFit/README.md) make the contact area visible. The study omits live tracking, animation blends and Unity materials.

## Reproduce and capture

Use Python 3.13 with the [cast dependencies](../../../../scripts/CastPipeline/requirements.txt), the project’s .NET 8 test prerequisites and FFmpeg with drawtext. Run from the repository root.

```sh
python -B scripts/WorkerFit/check.py
python -B scripts/WorkerFit/reimport.py --render
```

**Unity capture still needed.** In Play Mode, frame a worker’s covered arm and complete the transfer. Keep the equipment selected. Show the inactive held pressure graphic in the Hierarchy and the assisting palm in Game view. Repeat with a Parcel Exchange early-resolution visit to show the secured dressing. Check release, a fresh pickup and both tracked controls.
