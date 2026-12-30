# PULSE • Quest and desktop setup

The project settings target Unity **6000.5.10f1**, OpenXR **1.16.1** and XR Plug-in Management **4.5.3**. The existing lobby, scene order, desktop graphics APIs, color space, project identifiers, microphone description and package versions stay in place. Validation so far is offline. No Editor, build, headset or live microphone was used for these checks.

| Path | What is configured | Remaining test |
| --- | --- | --- |
| Mac laptop | Existing keyboard and mouse path when no headset is active. The standalone XR loader still has its previous startup behavior. | Open the project, confirm the lobby starts and complete a case with manual controls. Mac Editor speech stays off. Use the signed Mac player for a microphone check. |
| Windows PC with Quest Link | Desktop OpenXR with Oculus Touch, Touch Plus and Touch Pro interaction profiles. The existing Valve Index profile is retained. | Use a compatible Windows gaming PC, set Meta Horizon Link as the active OpenXR runtime and verify both controller rays, triggers, grips, locomotion and audio routing. Recheck desktop input without the headset. [Meta Link setup](https://developers.meta.com/vr/documentation/unity/unity-link/) |
| Quest 3 or 3S independently | Separate Android manager, OpenXR loader, Meta Quest Support and the three Touch profiles. ARM64, IL2CPP, Vulkan, single-pass multiview, input polling priority and Android SDK levels 32 minimum and 34 target. | Generate the inactive Android profile below on a machine with Android support. Test a device build on each headset model being claimed. [Unity OpenXR Quest support](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/features/metaquest.html) and [Meta manifest requirements](https://developers.meta.com/vr/resources/publish-mobile-manifest/) |

Quest 1, Quest 2, Quest Pro headsets and other standalone devices are outside this build's target list. Touch Pro controller support does not imply Quest Pro headset support. Quest Link requires Windows. Neither a desktop playthrough nor a simulator verifies standalone performance.

## Prepare a standalone player

1. On the intended build computer, use Unity Hub to confirm **Android Build Support**, **SDK & NDK Tools** and **OpenJDK** for the pinned Editor. Confirm Android API 34 is available. The Mac installation checked during development had Mac support only. [Unity Quest build profiles](https://docs.unity.com/en-us/engine/6000.5/manual/xr/configuring-project-for/meta-quest-develop/build-profile)
2. Open `New Unity Project` and choose **PULSE → Platforms → Check OpenXR configuration**. Use **Repair OpenXR configuration** only for missing controller profiles, loader assignments or Quest targets. It leaves existing scene lists alone and skips Android repairs on an Editor without that platform module. Resolve any remaining Android player warning in **Project Settings → Player → Android**.
3. From a desktop profile, choose **PULSE → Platforms → Prepare Quest input profile**. This explicit command creates or updates the inactive **PULSE Quest 3 and 3S** Android build profile when the module is installed. The profile uses the existing global scene list. Select it in **File → Build Profiles**, check its Player Settings override, then switch profiles. Accept a restart if Unity requires it. The profile is generated locally on demand. This checkout has no generated profile or APK.
4. Confirm that **Active Input Handling** in the profile is **Input System Package (New)**. The shared desktop default stays **Both**, which [Unity does not support on Android](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/android/getting-started/class-player-settings). Unity 6.5 exposes [profile creation](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityeditor/build/profile/buildprofile/createbuildprofile) but [restricts built-in component creation](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityeditor/build/profile/buildprofile/createcomponent). The menu uses guarded [6.5 profile methods](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.5/Editor/Mono/BuildProfile/BuildProfilePlayerSettings.cs) to clone and save the inactive profile's own Player Settings. If the guard fails, add **Player Settings** in that profile via the Build Profiles window, then set input there. Leave global settings unchanged. Recheck the profile after global player setting changes because it stores a copy.
5. In **XR Plug-in Management → Android**, check **OpenXR**. In its Android feature settings, check **Meta Quest Support**, Quest 3 and 3S targets, and the three Touch profiles. Run **Project Validation** and review any remaining issues individually. Keep Android Vulkan only. The pinned OpenXR validation rejects OpenGL ES with this project's Gamma color space. [Meta setup steps](https://developers.meta.com/vr/documentation/unity/unity-tutorial-hello-world-manual-steps/)
6. Build a local test APK and inspect its merged manifest. Verify VR launch category, required VR head tracking, `com.oculus.supportedDevices=quest3|quest3s`, optional microphone hardware, the speech service query and runtime audio permission. OpenXR 1.16.1 internally uses `eureka` for Quest 3. After XR Management's callback, `PulsePlatformManifest` converts that alias in the generated XR library to [Meta’s current identifier](https://developers.meta.com/vr/resources/publish-mobile-manifest/). Confirm the final merge on a real build. Store publishing also requires reviewing package ID, signing and current release rules separately.
7. On device, launch from a cold start, inspect stereoscopic alignment and floor height, test both controllers and confirm that a denied microphone still allows manual play. Try a full case, return to the lobby and resume after removing the headset. Measure frame timing and thermal behavior in the busiest room. For speech, follow the [voice validation checklist](../Speech/Validation.md). Switch back to the desktop profile before testing keyboard and mouse.

## Reproduce the offline checks

Run these commands from the repository root with pinned package sources cached by `scripts/PracticeQA/fetch_xr.py`. The short form `python3 tools/PulsePlatform/check.py` can inspect serialized settings without a Unity installation.

```sh
python3 tools/PulsePlatform/check.py --require-packages --managed
python3 scripts/PracticeQA/compile.py editor editor-win
```

The platform checks cover target-to-loader relationships, 34 serialized script references against the pinned package metadata, Android settings, six synthetic manifest cases and installed BuildProfile API guards. The compiler checks C# against Unity's managed assemblies. Neither test opens the Editor, exercises a real profile change, merges Gradle dependencies, compiles shaders or runs headset tracking.

## Documentation checkpoints to capture later

- Capture **Project Settings → XR Plug-in Management → Android → OpenXR** with the enabled profiles and Quest device list expanded. This shows the device selection after import.
- Capture **Build Profiles → PULSE Quest 3 and 3S → Player Settings** with the Input System override visible. Keep a separate desktop screenshot of **Both**.
- Capture the Windows Game view during a real Link session and the standalone headset mirror during the same task. Record the build revision, headset, platform, controller result and timing result beside each capture. No screenshots were taken during offline setup.
