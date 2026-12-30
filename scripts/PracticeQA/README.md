# PULSE development checks

From the repository root, use Python 3.10 or later. The scene test reads only the versioned Unity project structure. Tests use disposable copies for fault injection.

```sh
python3 scripts/PracticeQA/check_scenes.py
python3 scripts/PracticeQA/test_scenes.py
```

On the development Mac with the project's exact 6000.5.10f1 ARM64 Editor installation, check C# types without starting the Editor.

```sh
python3 scripts/PracticeQA/fetch_xr.py
python3 scripts/PracticeQA/compile.py all
```

The fetch step uses `curl` to cache four [Unity registry](https://packages.unity.com/) source packages at the project's locked versions. It verifies the registry checksum and keeps everything under ignored `tmp/offline-validation`. These are existing dependencies. No additional package is installed into the project. A Mac with a nonstandard location can set `PULSE_UNITY_HOME` to the directory containing `Unity.app`.

The `quest` and `mac-new` checks explicitly turn off the legacy Input Manager, exercising keyboard/mouse fallbacks with only the Input System package enabled.

The compiler uses the installed Editor's .NET SDK, Unity modules and the shipped 3D template's uGUI/Input System references. XR source assemblies are checked locally with the package symbols needed for this project. `mac`, `win`, `quest`, `editor`, and `editor-win` select conditional C# code paths. Actual platform SDK, native packaging, serialization, shader and performance tests remain separate. For application code the compiler suppresses CS0649 for Unity-serialized fields. Warnings in upstream XR dependencies are suppressed.

Do not treat a passing compiler check as proof of graphics, picking accuracy, mic behavior, desktop playability, Android deployment or headset comfort. Use the Editor verification and device checklist for those.

## Gameplay and materials

```sh
python3 scripts/PracticeQA/logic_tests.py
python3 scripts/PracticeQA/check_hlsl.py --compiler /path/to/glslang
```

The first command compiles the actual portable C# rules and tests them using the Editor installation's .NET SDK. It does not start Unity. The second command requires a local [Khronos glslang executable](https://github.com/KhronosGroup/glslang). It compiles the project shaders' HLSL entries using the exact installed Unity include files with multiple platform defines, shadow casters where applicable, fog and instanced stereo. This catches syntax and macro issues. SPIR-V validation alone cannot confirm that Unity imports every variant, that both eyes match or that it fits a headset's frame budget.
