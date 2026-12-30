# PULSE equipment in Blender

**30 December 2026, Mac, Blender 5.3.1**. This second set of 11 full application screenshots follows the [venue and character windows](../BlenderScreens/README.md). Originals are 2700 × 1692 pixels. The inspection uses the practice branch’s exported FBX meshes, pivots and print atlas. It does not show live Unity input, a trained first-aid technique or a headset run. The props and this evidence are AI-assisted practice work.

## The response case in motion

Use the **wide** takes for comparing the three poses. The lid is selected in the Outliner and the Timeline shows the current frame. The Transform panel displays the Blender X rotation. Blender’s coordinates give the angle a negative sign. The table reports the swing magnitude.

| Capture | Frame | Evidence | Pair with this Unity view |
| --- | --- | --- | --- |
| [12. Closed](12-Case-Closed-Wide.png) | 1 | Handle and teal latches seated at 0°. | Select the response kit in the Hierarchy. Show the lid grip and pickup area before opening. |
| [13. Opening](13-Case-Opening-Wide.png) | 17 | Handle and lid follow the same pivot through 53.33°. | Pause partway through an assisted open. Try a pickup with the second controller. Verify it stays blocked. |
| [14. Ready](14-Case-Open-Wide.png) | 33 | The tray and pockets are clear at 104°. | In Game view demonstrate the first successful pickup. Return the prop, then repeat with a physical grip and an interrupted opening. |

The [track sampler](../../../../scripts/BlenderScreens/LidTrack.cs) steps the production [KitMechanism](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FieldKit/KitMechanism.cs) at 60 Hz. The first frame samples the latched pose. The case permits pickup at the last frame. All 33 poses kept the Blender pivot within 0.01 mm of its reference. Real frame intervals, controller contact, sound and the final Unity mesh attachment can differ.

The original [closed](12-Case-Closed.png), [opening](13-Case-Opening.png) and [open](14-Case-Open.png) views are included for the camera comparison. The last one clips the upper lid. The corrected camera moved up 50 mm in view space and widened its orthographic scale from 1.32 to 1.55 m. The minimum image margin measured across the moving gear rose from approximately -6% to 6.97%. None of the PNGs were cropped, repainted or retouched.

## Individual objects

| Capture | Evidence | Pair with this Unity view |
| --- | --- | --- |
| [15. Trainer](15-Trainer.png) | Two staged versions show the seated cap, separate cap and extended guard beside a simulated phone. | Use Switchback Coffee. Inspect both ends in the Game view. Capture the activation frame at the thigh target and confirm that the timer starts at contact. |
| [16. Band and dressing](16-Band.png) | Loose and fitted versions show the fastener, rod and retained dressing. | In Parcel Exchange inspect the target and hand state before and after tool transfer. Capture the locked handle and subsequent check. |
| [17. Transport container](17-Transport.png) | Two staged versions show the closed shell and the sealed parcel without anatomical detail. | In the workshop capture the container, the wrapped prop and the final simulated handoff. Show the unavailable retrieval case separately. |
| [18. Winter supplies](18-Winter.png) | The dry layers, gauze and hand props are distinguishable by shape, label and color. | On North Ridge show the dry layers and then the protected hand at the shelter. Check the pack clears the cuff from two angles. |
| [19. Hand poses](19-Hands.png) | The stored pair and four practice poses have distinct fingers or cuffs. | In Relay Hall capture one action and the transition back to a free hand. Show ROOK’s release instruction, then repeat without guidance. |

## Reproduce the inspection

Use the same isolated Blender Python environment as [the original equipment review](../FieldKit/Review.md) with the pinned Unity installation’s .NET SDK. Use an empty local inspection directory. The script refuses to overwrite prior copies.

```sh
tmp/places-py/bin/python -B scripts/BlenderScreens/inspect_gear.py case trainer trauma recovery winter hands
python3 -B scripts/BlenderScreens/packet.py
```

The first command saves private Blender inspection files. Use the optional `initial` subject only to reproduce the original narrow lens. The [native window procedure](../BlenderScreens/README.md#reproducing-an-inspection) captures the application window. The second command reads the **archived** original hashes and writes a local ZIP of both verified sets. It requires no running application. [Checksums](SHA256SUMS) identify the source captures.
