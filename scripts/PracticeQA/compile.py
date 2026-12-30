"""Fast C# checks using Roslyn + installed Unity managed references, without starting the Editor.

Run fetch_xr.py once before the first Editor-script check. This is a compiler check.
It cannot run the Unity engine, merge an Android manifest, bake shaders or check a headset.
"""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

from fetch_xr import CACHE, ROOT

VERSION = "6000.5.10f1"
DEFAULT_EDITOR = f"/Applications/Unity/Hub/Editor/{VERSION}"
ENGINE = Path(os.environ.get("PULSE_UNITY_HOME", DEFAULT_EDITOR))
RESOURCES = ENGINE / "Unity.app/Contents/Resources"
if sys.platform == "win32":
    RESOURCES = ENGINE / "Editor/Data/Resources"
SCRIPTING = RESOURCES / "Scripting"
NETSDK = SCRIPTING / "DotNetSdk"
DOTNET = NETSDK / ("dotnet.exe" if os.name == "nt" else "dotnet")
MANAGED = SCRIPTING / "Managed/UnityEngine"
WORK = ROOT / "tmp/offline-validation"
LIBS = WORK / "xr-assemblies"
TEMPLATES = RESOURCES / "PackageManager/ProjectTemplates/libcache"
DEFAULT_PROJECT = ROOT / "New Unity Project"
BASE = ["NET_STANDARD_2_1", "NET_STANDARD", "ENABLE_INPUT_SYSTEM", "ENABLE_LEGACY_INPUT_MANAGER",
        "ENABLE_VR", "ENABLE_NATIVE_ARRAY", "ENABLE_UNITY_COLLECTIONS_CHECKS", "ENABLE_AUDIO",
        "ENABLE_MICROPHONE", "UNITY_64", "UNITY_6000_5", "UNITY_6000_5_10"]
BASE += [f"UNITY_{year}_{minor}_OR_NEWER" for year in range(2017, 2024) for minor in range(1, 5)]
BASE += [f"UNITY_6000_{i}_OR_NEWER" for i in range(6)]
EDITOR = ["UNITY_EDITOR", "UNITY_EDITOR_64", "UNITY_EDITOR_OSX", "UNITY_STANDALONE_OSX", "UNITY_STANDALONE"]
TARGETS = {
    "mac": ["UNITY_STANDALONE_OSX", "UNITY_STANDALONE"],
    "mac-new": ["UNITY_STANDALONE_OSX", "UNITY_STANDALONE"],
    "win": ["UNITY_STANDALONE_WIN", "UNITY_STANDALONE"],
    "quest": ["UNITY_ANDROID", "ENABLE_IL2CPP"],
    "editor": EDITOR,
    "editor-win": ["UNITY_EDITOR", "UNITY_EDITOR_64", "UNITY_EDITOR_WIN", "UNITY_STANDALONE_WIN", "UNITY_STANDALONE"],
}
# Only the assemblies and version flags used by PULSE's existing pinned dependencies.
XR_ASM = (
    ("UnityEngine.SpatialTracking", ""),
    ("Unity.XR.CoreUtils", "INCLUDE_PHYSICS_MODULE INCLUDE_UGUI INCLUDE_INPUT_SYSTEM INCLUDE_LEGACY_INPUT_HELPERS "
     "HAS_SET_LOCAL_POSITION_AND_ROTATION HAS_GET_POSITION_AND_ROTATION"),
    ("Unity.XR.CoreUtils.Editor", "INCLUDE_INPUT_SYSTEM INPUT_SYSTEM_1_1_OR_NEWER"),
    ("Unity.XR.Management", "UNITY_ANALYTICS"),
    ("Unity.XR.Management.Editor", "INPUT_SYSTEM_1_4_OR_NEWER UNITY_XR_VISIONOS_SUPPORTED"),
    ("Unity.XR.OpenXR", "UNITY_ANALYTICS INPUT_SYSTEM_POSE_VALID INPUT_SYSTEM_BINDING_VALIDATOR UNITY_VIDEO "
     "SPACEWARP_RIGHT_HAND_NDC_SUPPORTED"),
    ("Unity.XR.OpenXR.Features.MetaQuestSupport", ""),
    ("Unity.XR.OpenXR.Editor", "XR_MGMT_3_2_0_OR_NEWER XR_MGMT_4_4_0_OR_NEWER"),
)


def compiler() -> list[str]:
    if not DOTNET.is_file():
        raise SystemExit(f"Missing .NET SDK at {DOTNET}. Select the {VERSION} installation with PULSE_UNITY_HOME.")
    csc = next((NETSDK / "sdk").glob("*/Roslyn/bincore/csc.dll"))
    return [str(DOTNET), str(csc), "-nologo", "-nostdlib+", "-langversion:9.0"]


def environment() -> dict:
    return dict(os.environ, DOTNET_CLI_HOME=str(WORK / ".dotnet"), DOTNET_CLI_TELEMETRY_OPTOUT="1",
                DOTNET_NOLOGO="1", DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1")


def references(editor: bool) -> list[Path]:
    sdk = SCRIPTING / "NetStandard"
    files = [sdk / "ref/2.1.0/netstandard.dll", MANAGED / "Unity.Scripting.dll"]
    files += sorted(MANAGED.glob("UnityEngine.*.dll"))
    if editor:
        files.append(sdk / "EditorExtensions/Microsoft.Win32.Registry.dll")
        files += sorted(MANAGED.glob("UnityEditor.*.dll"))
        files += list((ENGINE / "PlaybackEngines/MacStandaloneSupport").glob("UnityEditor.OSXStandalone.Extensions.dll"))
        files += list((RESOURCES / "BuildPipeline").glob("UnityEditor.iOS.Extensions.Xcode.dll"))
    # Shipped 3D template provides the installed uGUI and Input System managed assemblies.
    template = next(TEMPLATES.glob("com.unity.template.3d-cross-platform-*/ScriptAssemblies"))
    files += [template / "UnityEngine.UI.dll", template / "Unity.InputSystem.dll"]
    if editor and (template / "UnityEditor.UI.dll").exists():
        files += [template / "UnityEditor.UI.dll"]
    return files


def compile_cs(target: Path, sources: list[Path], refs: list[Path], flags: list[str],
               dependency: bool = False, executable: bool = False) -> None:
    target.parent.mkdir(exist_ok=True, parents=True)
    options = ["-target:" + ("exe" if executable else "library"), '-out:"' + str(target) + '"']
    if not executable:
        # These include serialized fields populated by the Unity asset importer.
        options.append("-nowarn:0649")
    if dependency:
        options += ["-unsafe+", "-warn:0"]
    if flags:
        options += ["-define:" + ",".join(flags)]
    options += [f'-r:"{p}"' for p in dict.fromkeys(refs)]
    options += [f'"{p}"' for p in sorted(sources)]
    rsp = target.with_suffix(".rsp")
    rsp.write_text("\n".join(options) + "\n", encoding="utf-8")
    run = subprocess.run([*compiler(), f"@{rsp}"], cwd=ROOT, env=environment(), text=True,
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if run.stdout:
        print(run.stdout.replace(str(ROOT) + os.sep, "").replace(str(CACHE) + os.sep, ""), end="", flush=True)
    if run.returncode:
        raise SystemExit(f"Compiler failed for {target.stem}")
    print(f"PASS {target.stem} ({len(sources)} C# sources)", flush=True)


def build_xr(refresh: bool = False) -> list[Path]:
    lock = json.loads((DEFAULT_PROJECT / "Packages/packages-lock.json").read_text())["dependencies"]
    asmdefs = {}
    for package, meta in lock.items():
        if not package.startswith("com.unity.xr."):
            continue
        path = CACHE / f'{package}@{meta["version"]}'
        if not (path / ".verified").exists():
            raise SystemExit("Run python3 scripts/PracticeQA/fetch_xr.py to cache the pinned XR package sources first.")
        for f in path.rglob("*.asmdef"):
            asmdefs[f.stem] = f
    refs = references(True)
    created = []
    for name, defines in XR_ASM:
        dest = LIBS / f"{name}.dll"
        if not dest.is_file() or refresh or dest.stat().st_mtime < Path(__file__).stat().st_mtime:
            asm = asmdefs[name]
            skip = [file.parent for file in asm.parent.rglob("*.asmdef") if file != asm]
            sources = [f for f in asm.parent.rglob("*.cs") if not any(folder in f.parents for folder in skip)]
            compile_cs(dest, sources, refs + created, BASE + EDITOR + defines.split(), dependency=True)
        created.append(dest)
    return created


def check(project: Path, target: str, refresh: bool = False) -> None:
    version = (project / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    if version != VERSION:
        raise SystemExit(f"Check targets Unity {VERSION}, project lists {version}")
    editor = target.startswith("editor")
    flags = BASE + TARGETS[target]
    if target in ("mac-new", "quest"):
        flags.remove("ENABLE_LEGACY_INPUT_MANAGER")
    refs = references(editor)
    sources = [p for p in (project / "Assets").rglob("*.cs") if "Editor" not in p.relative_to(project).parts]
    out = WORK / "build" / target
    runtime = out / "Assembly-CSharp.dll"
    print(f"Checking {target} code paths ({project.name})", flush=True)
    compile_cs(runtime, sources, refs, flags)
    if editor:
        packages = build_xr(refresh)
        scripts = [p for p in (project / "Assets").rglob("*.cs") if "Editor" in p.relative_to(project).parts]
        compile_cs(out / "Assembly-CSharp-Editor.dll", scripts, refs + packages + [runtime], flags)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=DEFAULT_PROJECT)
    parser.add_argument("--refresh-deps", action="store_true")
    parser.add_argument("targets", choices=tuple(TARGETS) + ("all",), nargs="+")
    args = parser.parse_args()
    for name in (list(TARGETS) if "all" in args.targets else args.targets):
        check(args.project.absolute(), name, args.refresh_deps)
