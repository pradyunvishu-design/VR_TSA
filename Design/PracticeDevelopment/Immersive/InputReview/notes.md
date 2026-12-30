# PULSE control and landing review

Practice prototype, 30 December 2026. Source and serialized-scene review only. The Editor, device microphones and headsets were not run. These findings refer to the input paths at the start of the review. The table gives reproduction cases to repeat after integration.

## Launch and device coverage

The enabled build list starts with `TrainingHub`. Its `LobbyConnections.Start` adds `FIRST180_Lobby`, disables preview cameras and listeners, fits the visible cylinders and creates five entrance triggers. In the hub and each of the five scenario scenes a single `CharacterController` carries both `PracticePlayer` and `VRInteractionManager`. Both reference the same stereo camera. Each room has one listener and one `SpatialPanel`. Open `TrainingHub` for the whole loop. Opening the additive artwork by itself omits the functional rig.

| Target | What the sources support | Still to demonstrate |
|---|---|---|
| Mac laptop | Keyboard and mouse with desktop **Both** input handling. `PracticeInput` reads the existing axes. | Cursor capture, trackpad alternatives, screen scaling, focus recovery, a complete case without speech. |
| Windows desktop and Quest Link | Same desktop controls. A running HMD switches ownership to the OpenXR path. | Launch with and without Link, connect and disconnect while paused, verify the view and input owners recover. |
| Quest 3 and 3S standalone | Android OpenXR, ARM64, IL2CPP and Vulkan. Prepare the isolated **Input System** profile following [the platform procedure](../Platform/Quest-and-desktop.md). | Inspect the active build profile and merged manifest, sideload a test build, check both headsets offline with permissions denied and each controller used alone. |

Unity's [OpenXR input guide](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/input.html) distinguishes grip from aim and local from stage origin. The [Touch Plus mapping](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/features/metaquesttouchpluscontrollerprofile.html) maps X/A to primary and Y/B to secondary, with different left menu and right system paths. Check the return value of [TrySetTrackingOriginMode](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/xr/xrinputsubsystem/trysettrackingoriginmode) and read the [actual origin](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/xr/trackingoriginmodeflags). Use an equal calibrated offset on the head and both hands in device space. Applying a standing offset to a real floor origin would double-count height.

## Prioritized reproductions

Paths below are relative to `Assets/Practice/Scripts`. Line references describe the reviewed revision. Method names are more stable during integration.

| Priority | Try this | Expected correction |
|---|---|---|
| P0 | Start with only the left controller, then repeat with only the right. In `VRInteractionManager.Update` the left supplied walking, teleport and pause while the right supplied turning and recall. `Communication/RoomTalk.Input.PollControls` queried the right primary. `PracticeSession.oneHand` defaulted off without an exposed switch. | Provide a selectable single-controller layout from first launch and pause. Ensure move, snap turn, teleport, talk, recall, settings and the tool's distinct secondary operation are reachable from either side. A dropped controller during a hold must interrupt safely without silently changing the technique or awarding an action. |
| P0 | In any room stand at x 0, z −25.20, face south and pause. The original `SpatialPanel.Recenter` puts the board 1.85 m out at +24°. Its nearest edge lies 0.37–0.39 m beyond the southern boundary. A first-hit world ray can stop at the wall while `PanelOnly` blocks turning. | Verify a readable, directly selectable pause, result and dashboard from the same point. Give modal controls priority over scene geometry, including the first frame after a phase change. Phase recenter was added during review. Check both eyes, short seated height and each hand. |
| P0 | Load with grip, trigger, stick or voice button already held. Lose tracking or focus while using a tool. Restore tracking without releasing. `ControllerHands.Hide` initially armed its release gate only after a visible hand was hidden. Movement and menu edges were sampled before tracking checks. | Start neutral, suppress input until tracking and focus return and controls return to neutral. Cancel speech and partial interactions. Keep the care clock paused during tracking failure. Restore desktop camera, cursor and body shape when XR exits. |
| P1 | In assisted mode hold trigger over a target and drift off. `Care/TreatmentManager.Contacts.Tracked` treated a miss as a secondary operation. `TreatmentManager.Airway` exempted assisted triggers from the stance check. | Require a deliberate secondary control and update prompts that suggested pointing away. Keep a meaningful body-side check or provide an explicit accessible change of viewpoint. Verify a front-facing ray through the torso cannot earn rear-placement credit. |
| P1 | Open Talk or the training phone while aiming at a tool or holding a contact. Press Tab, E, F, R, Q, move or click past the menu. Check both hands and the frame where the dialog closes. | `PracticePlayer.Update` should release the cursor for a dialog and withhold new world actions until release. Keep intentional ongoing contact distinct from new controls. Follow Unity's [cursor guidance](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/cursor/lockstate). |
| P1 | Disable voice, hold the talk button longer than the tap threshold, then release. Repeat with recognition unavailable, denied, interrupted by pause and already finished. | Leave the manual fallback usable. The revised `PollControls` separates tap from started speech and adds a neutral gate. Verify release cannot retoggle the menu or start a second recording. |
| P1 | Aim teleport at a low table, scale, planter or the invisible square near a gallery corner. Move the head sideways between preview and release. | Use the surface policy below. Check the same physical destination again on release, including actual capsule height, foot support, head offset, obstruction and current menu or treatment ownership. |

Meta's [accessibility checklist](https://developers.meta.com/vr/design/accessibility-checklist/) and [locomotion preferences](https://developers.meta.com/vr/design/locomotion-user-preferences/) are design guidance. Offer adjustable movement, snap turns with neutral rearming, teleport, captions, mute, haptics and reduced motion. Test the entire flow seated without requiring a second controller, spoken commands, physical kneeling, deliberate loss of aim or a forced head turn.

## Landing surface contract

Use `LandingPolicy.Allows(id, collider.name, worldPoint)` with a `System.Numerics.Vector3`. Use −1 for the hub and 0 through 4 for the venues. The method filters identities and static footprints. Runtime code owns support under the actual capsule, hit normal, slope, occlusion, transient actors, menu state and the final teleport.

- The hub accepts `Inset Floor`, `Gallery Floor` and `Invisible navigation floor` within the surveyed wall ring, excluding the off-centre tree well. The five window approaches remain inside the permitted region.
- The northern `Floor` and southern `Concourse floor` or `Packed snow walking surface` meet level at z −10. Only exterior edges receive the 0.25 m body inset. The `Shelter deck` is at y 0.20 m on the trail. Fixed tops allow 5 mm for floating-point differences.
- New variable-height surfaces require explicitly named colliders `Walkable ramp`, `Walkable deck` or `Walkable terrain`. Multiple child colliders can have that same name under distinct parents. Assign it only to walkable geometry. New layouts outside these surveyed footprints require revisiting the policy and tests.

## Repeatable checks

Run from the repository root using the pinned Unity installation's bundled .NET SDK. The commands do not start the Editor. Cached packages are required for the OpenXR descriptor check.

```sh
python3 -B scripts/InputReview/check.py
python3 -B tools/PulsePlatform/check.py --require-packages
```

The review run passed 2,093 landing assertions. These include 1,170 seam probes, 480 sample points near 40 patient marks, 10 gallery entrance samples and rejection of 60 low non-floor bounds. The script also compiled the input bridge for three player define sets, checked 10 usages in each of three cached OpenXR profiles and verified the shared rigs. The platform check confirmed 34 serialized package bindings.

The samples test permission to evaluate a floor hit. Some samples overlap other geometry by design. The survey reads serialized boxes, spheres and capsule bounds. It does not simulate rays, generated props, animation, moving people, imported mesh collisions or headset tracking. The wall probe preserves the original layout as a regression case even when the UI positioning changes. Existing `PracticeSpatialQa` dispatches directly, so a passed dispatch test still needs a real ray and rendering check.
