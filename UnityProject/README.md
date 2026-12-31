# Quick VR Smoke Test

This is a deliberately small OpenXR project used to prove that Codex can create and maintain a Unity VR project in this repository.

## What it contains

- A generated 12-by-12-meter test room
- Headset and controller pose tracking
- Smooth movement with the left controller stick
- 30-degree snap turning with the right controller stick
- A menu command at `Tools > Quick VR > Rebuild Test Room`

The first time Unity imports the project, it automatically creates `Assets/Scenes/QuickVRRoom.unity` and adds it to the build scene list.

## First-time setup

1. Install Unity Hub.
2. Install the latest Unity 6.3 LTS editor with Microsoft Visual Studio Community.
3. For PC-connected headsets, install Windows Build Support if Hub offers it.
4. For a standalone Meta Quest build, also install Android Build Support, Android SDK & NDK Tools, and OpenJDK.
5. In Unity Hub, choose **Add > Add project from disk** and select this `UnityProject` folder.
6. Open it with Unity 6.3 LTS and let Package Manager finish importing.
7. Open **Edit > Project Settings > XR Plug-in Management**.
8. On the Windows tab, enable **OpenXR**. For a Quest APK, also enable OpenXR on the Android tab.
9. Under **OpenXR**, enable the interaction profile for your controllers, such as Oculus Touch Controller Profile.
10. Connect and start your headset runtime, open `Assets/Scenes/QuickVRRoom`, and press Play.

## Controls

- Left stick: walk
- Right stick: snap turn
- Physically move your head and controllers: tracked in the room

## Meta Quest testing choices

- Quick PC test: connect through Quest Link or Air Link, set Meta Quest Link as the active OpenXR runtime, and press Play in Unity.
- Standalone APK: switch the Unity build profile to Android, enable OpenXR for Android, connect a developer-mode Quest by USB, and use Build and Run.
