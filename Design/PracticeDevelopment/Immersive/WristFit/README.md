# PULSE · Reversible wrist display

The wrist display follows the moving glove frame. Raising an empty wrist and looking at its face for about 0.18 seconds reveals a small reading area on the glass. A wrist turn alone never places a call or scores an action. The owner supplies the clock, the explicit shortcut and a larger accessible alternative.

**Blender FBX reimport study. Unity and headset review remain pending.** The first two views add registration marks to show the reading direction and one-millimetre margin. Those marks exist only in this study. Views 3–6 use the original glove, wrist housing and equipment with the screen blank.

![Left and right lens orientation, an opposing finger near the key, a closed fist, the safety grip and the capped trainer.](Mounting.jpg)

## Mounting and layout

Use one [WristMount](../../../../New%20Unity%20Project/Assets/Practice/Scripts/PersonalKit/WristMount.cs) per responder rig. It reuses the existing [WristUnit](../PersonalKit/README.md). The helper creates no collider, reads no controller input and never changes a hand or equipment pose.

1. After both glove poses, choose the user's non-dominant tracked hand. Pass the same side flag used to create that glove, with index 0 for left and 1 for right. Treat one-handed assistance and handedness as separate choices.
2. Call `watch.Bind(gloves[index], index == 0)`. Repeated calls on the current glove reuse its frame. Switching sides hides the previous case. If binding fails, keep the ordinary controls available. A failed asset lookup stays cached until a release or side switch.
3. Call `watch.Sample(head.transform, available, Time.deltaTime)` after binding. Pass false during a procedure, tool use, modal interaction, tracking loss or pause. When the method returns true, `watch.Reading` is true and `watch.Frame` is active. On a tracking reset or scene exit, call `watch.Release()`.
4. Use a cached `PulseSurface` at `watch.Frame`, local zero, with `WristMount.Scale`, `watch.Width` and `watch.Height`. The frame uses local XY with −Z outward. Check `watch.Portrait` on reveal. Cache each layout or use one centered 240 × 240 canvas. Reparent or reselect the cached canvas if the wrist changes. Leave pointer colliders off the readout.
5. The amber key sits 30.25 mm from the lens center on the thumb side of the physical housing. Use `watch.Unit.Control` as the actual marker. Animate `watch.Unit.SetControl(0…1)` only during an explicit action while reading. Its travel is 1.42 mm. Keep an ordinary controller shortcut available.

| Physical area | World dimensions | Canvas units at 0.0001 m per unit |
| --- | --- | --- |
| Lens safe rectangle | 42 × 26 mm | 420 × 260 |
| Landscape readout | 40 × 24 mm | 400 × 240 |
| Portrait readout | 24 × 40 mm | 240 × 400 |

Use a single large timer or a phone glyph. The longer side spans about 5.2° at 44 cm. A full menu belongs on the existing larger surface. The display turns in 90° steps only when revealed. Once oriented, the text stays put through small wrist rolls. Rolling more than about 61° from that orientation dismisses it before a fresh glance.

## Starting pose and glance limits

Start with the wrist about 36 cm forward, 23 cm below the eyes and 7.5 cm toward the chosen side. Aim the lens at the face with the elbow down. The fixture used seated and standing eye heights of 1.08, 1.36 and 1.74 m. Comfort and physical reach still need user testing.

| Test | Reveal | Stay open |
| --- | --- | --- |
| Eyes to lens | 24–65 cm | 20–72 cm |
| Height relative to eyes | −44 to +10 cm | −52 to +16 cm |
| Head direction to lens | Within 25.8° | Within 36.9° |
| Face-on viewing angle | Within 38.7° | Within 49.5° |

The settling interval restarts if the lens moves more than 55 mm relative to the eyes or the frame rotates more than about 18° from its initial direction. The wider hold limits reduce flicker. A pause, invalid frame interval, lost hand or blocked interaction closes the readout immediately.

## Offline evidence

- Both reimported wrists cleared all 11 glove shapes and all 10 seated tools. The nearest sampled cuff gap was 0.876 mm. The closest tool was the safety grip at 3.106 mm on the left and 3.230 mm on the right. These are vertex-to-surface samples. The tests also checked triangle overlap.
- Every corner of every changing glove triangle remained at least 13.804 mm beyond the case along the finger axis. A linear blend of those positions stays within the same bound. The button cleared the glove through its full stroke. Rigid wrist turns move the case and glove together.
- The attachment plane sits 0.41 mm above the glass. The housing, key and wearer’s glove cleared 52,920 sampled sight lines to the readout using a 70 mm eye separation. The case also cleared 338 controller rays across free, pointing, palm and tool poses.
- The opposite pointing glove cleared the housing and left the display visible face-on in all 720 approach samples. In 11,520 additional oblique views, it covered part of the readout 850 times and its center 398 times. **Approach the key from the thumb side at a shallow angle.** All 4,800 oblique views at the tested 25° and 40° approach inclines with at least 12 mm stand-off stayed clear. Steep approaches can hide the clock. Prefer a ray or controller shortcut over requiring contact.
- The production helper and physical unit passed 127,910 managed samples and 437,331 assertions at 24, 30, 60, 72, 90 and 120 Hz. The fixture uses stand-ins for rendering, transforms, asset loading and tracked poses. It checks side changes, missing resources, fast arm sweeps, palm turns, motion near a diagonal, re-entry and interruption. A warmed loop of 50,000 samples allocated zero managed bytes. A separate compile used the real glove and material adapters against the installed Unity assemblies.

## Reproduction and Unity capture

From the project root, use the [pinned Blender Python environment](../../../../scripts/CastPipeline/requirements.txt), the project Editor's .NET SDK and FFmpeg with drawtext. Set `PULSE_UNITY_HOME` to the version-specific Unity installation if necessary. The [motion notes](../NeutralFit/README.md) cover optional font and FFmpeg paths.

```sh
python -B scripts/WristFit/check.py
python -B scripts/WristFit/fit.py
python -B scripts/WristFit/sheet.py
```

The numerical report goes to `tmp/wrist-fit/geometry.json`. Capture the live **Game view** and **Hierarchy** with **Hand frame → Field wrist unit → Display plane → Glance frame** expanded. Show a left and right glance, a cross-chest turn and a held tool with the display hidden. Verify eye comfort, text contrast, real controller clearance, depth clipping, ray priority, tracking loss and the one-controller fallback in the headset.

This AI-assisted practice study uses the original PULSE [responder gloves](../Hands/README.md), [wrist case](../PersonalKit/README.md) and [FieldKit equipment](../FieldKit/Review.md). It adds no external art, purchased model, hand tracking data or recording.
