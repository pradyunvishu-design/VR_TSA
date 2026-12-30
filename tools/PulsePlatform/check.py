"""Check PULSE's serialized XR configuration offline, without launching Unity."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import re
import struct
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "New Unity Project"
ASSETS = PROJECT / "Assets"
PROJECT_SETTINGS = PROJECT / "ProjectSettings"
CACHE = ROOT / "tmp/offline-validation/registry"
TOUCH = {"OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile",
         "MetaQuestTouchProControllerProfile"}


def require(ok, message):
    if not ok:
        raise SystemExit("FAIL " + message)


def scalar(body: str, key: str) -> str:
    match = re.search(r"^  " + re.escape(key) + r":[ \t]*([^\n]*)$", body, re.M)
    require(match, f"missing {key}")
    return match[1].strip()


def references(body, key):
    lines = body.split(f"  {key}:\n", 1)
    require(len(lines) == 2, f"missing {key} array")
    sequence = re.match(r"(?:  - \{fileID: -?\d+\}\n)+", lines[1] + "\n")
    require(sequence, f"empty {key} array")
    ids = re.findall(r"fileID: (-?\d+)", sequence[0])
    require(len(ids) == len(set(ids)), f"duplicate {key} reference")
    return ids


def asset(path):
    text = path.read_text()
    docs = re.split(r"^--- !u!114 &(-?\d+)\n", text, flags=re.M)
    nodes = dict(zip(docs[1::2], docs[2::2]))
    require(len(nodes) == len(docs[1::2]) and "11400000" in nodes, f"ambiguous root in {path}")
    names = {scalar(value, "m_Name") for value in nodes.values()}
    require(len(names) == len(nodes), f"duplicate objects in {path}")
    return nodes


def bindings(nodes):
    root = nodes["11400000"]
    keys = [value for value, in struct.iter_unpack("<i", bytes.fromhex(scalar(root, "Keys")))]
    values = references(root, "Values")
    require(len(keys) == len(set(keys)) == len(values), "target key/reference mismatch")
    require(set(values) <= set(nodes), "dangling target reference")
    return dict(zip(keys, values))


def guid(meta):
    match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M)
    require(match, f"missing guid for {meta}")
    return match[1]


def validate_xr(packages):
    xr_path = ASSETS / "Practice/Configs/XRSettings.asset"
    package_path = ASSETS / "XR/Settings/OpenXR Package Settings.asset"
    loader_path = ASSETS / "XR/Loaders/OpenXRLoader.asset"
    build = (PROJECT_SETTINGS / "EditorBuildSettings.asset").read_text()
    for key, path in (("com.unity.xr.management.loader_settings", xr_path),
                      ("com.unity.xr.openxr.settings4", package_path)):
        ref = guid(Path(str(path) + ".meta"))
        require(f"{key}: {{fileID: 11400000, guid: {ref}, type: 2}}" in build, f"{key} registration")
    loader = asset(loader_path)
    loader_guid = guid(Path(str(loader_path) + ".meta"))
    xr, settings = asset(xr_path), asset(package_path)
    managers, targets = bindings(xr), bindings(settings)
    require(13 in targets and scalar(settings[targets[13]], "m_Name") == "WebGL", "existing WebGL setup lost")
    for group, name in ((1, "Standalone"), (7, "Android")):
        require(group in managers and group in targets, f"missing {name} group")
        general = xr[managers[group]]
        require(scalar(general, "m_Name") == name + " Settings" and
                scalar(general, "m_InitManagerOnStart") == "1", f"{name} startup")
        ref = re.fullmatch(r"\{fileID: (-?\d+)\}", scalar(general, "m_LoaderManagerInstance"))
        require(ref and ref[1] in xr, f"{name} manager")
        manager = xr[ref[1]]
        require(scalar(manager, "m_Name") == name + " Providers" and
                manager.count("guid: " + loader_guid + ", type: 2}") == 1, f"{name} OpenXR loader")
        target = settings[targets[group]]
        require(scalar(target, "m_Name") == name, f"{name} settings")
        active = {}
        for ref in references(target, "features"):
            require(ref in settings, f"dangling {name} feature {ref}")
            feature = settings[ref]
            label = scalar(feature, "m_Name")
            require(label.endswith(" " + name), f"{name} foreign feature {label}")
            if scalar(feature, "m_enabled") == "1":
                active[label.split()[0]] = feature
        require(TOUCH <= set(active), f"{name} Touch profiles")
        if group == 1:
            require("MetaQuestFeature" not in active and "ValveIndexControllerProfile" in active,
                    "desktop profile regression")
        else:
            require(scalar(target, "m_renderMode") == "1" and scalar(target, "m_latencyOptimization") == "1",
                    "Android multiview or input latency mode")
            require("MetaQuestFeature" in active, "Meta Quest Support disabled")
            devices = re.findall(r"    manifestName: (\S+)\n    enabled: ([01])", active["MetaQuestFeature"])
            require(len(devices) == len(dict(devices)) and
                    {d for d, on in devices if on == "1"} == {"eureka", "quest3s"}, "wrong Quest device targets")
    print("PASS registered XR managers, loader, target references, desktop and Android controller profiles")

    manifest = json.loads((PROJECT / "Packages/manifest.json").read_text())["dependencies"]
    paths = []
    for package, version in (("com.unity.xr.openxr", "1.16.1"), ("com.unity.xr.management", "4.5.3")):
        require(manifest.get(package) == version, f"recheck settings for a new {package} version")
        paths.append(CACHE / f"{package}@{version}")
    if not all((p / ".verified").is_file() for p in paths):
        require(not packages, "run scripts/PracticeQA/fetch_xr.py to cache the pinned packages")
        print("SKIP GUID comparison, pinned package cache unavailable")
        return
    scripts = {guid(m): m.name[:-8] for p in paths for m in p.rglob("*.cs.meta")}
    checked = 0
    for body in (*xr.values(), *loader.values(), *settings.values()):
        key = re.search(r"guid: ([a-f0-9]{32})", scalar(body, "m_Script"))[1]
        klass = scalar(body, "m_EditorClassIdentifier").split(".")[-1]
        require(scripts.get(key) == klass, f"{klass} is not bound to its pinned script")
        checked += 1
    print(f"PASS {checked} serialized script bindings against pinned UPM metadata")


def validate_player():
    body = (PROJECT_SETTINGS / "ProjectSettings.asset").read_text()
    for key, value in {"AndroidMinSdkVersion": 32, "AndroidTargetSdkVersion": 34, "AndroidTargetArchitectures": 2,
                       "androidApplicationEntry": 2, "activeInputHandler": 2}.items():
        require(scalar(body, key) == str(value), f"unexpected {key}")
    require(scalar(body, "microphoneUsageDescription"), "missing microphone reason")
    require(scalar(body, "defaultScreenOrientation") == "3" or
            (scalar(body, "defaultScreenOrientation") == "4" and scalar(body, "allowedAutorotateToLandscapeLeft") == "1"),
            "Quest requires landscape left")
    require(re.search(r"^  scriptingBackend:\n(?:    .*\n)*?    Android: 1$", body, re.M), "Android IL2CPP")
    graphics = re.findall(r"^  - m_BuildTarget: AndroidPlayer\n    m_APIs: (\w+)\n    m_Automatic: (\d+)", body, re.M)
    require(graphics == [("15000000", "0")], "Android Vulkan-only override")
    print("PASS Android IL2CPP, ARM64, Vulkan, GameActivity, landscape, SDK 32/34 and desktop Both input")


def managed_checks():
    version = (PROJECT_SETTINGS / "ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = Path(os.environ.get("PULSE_UNITY_HOME", f"/Applications/Unity/Hub/Editor/{version}"))
    scripts = editor / ("Editor/Data/Resources/Scripting" if sys.platform == "win32"
                        else "Unity.app/Contents/Resources/Scripting")
    sdk = scripts / "DotNetSdk"
    engine = scripts / "Managed/UnityEngine/UnityEditor.CoreModule.dll"
    dotnet = sdk / ("dotnet.exe" if sys.platform == "win32" else "dotnet")
    require(engine.is_file() and dotnet.is_file(), f"set PULSE_UNITY_HOME for {version}")
    compiler = next((sdk / "sdk").glob("*/Roslyn/bincore/csc.dll"))
    refs = next((sdk / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0"))
    parent = ROOT / "tmp/platform-project"
    parent.mkdir(exist_ok=True, parents=True)
    with tempfile.TemporaryDirectory(dir=parent) as d:
        work = Path(d)
        env = dict(os.environ, DOTNET_CLI_HOME=d, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
        out = work / "manifest.dll"
        subprocess.run([str(dotnet), str(compiler), "-nologo", "-nostdlib+", "-target:exe",
                        "-out:" + str(out), *("-r:" + str(f) for f in refs.glob("*.dll")),
                        str(ASSETS / "Practice/Editor/PulsePlatformManifest.cs"),
                        str(Path(__file__).with_name("ManifestChecks.cs"))], env=env, check=True)
        out.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":
            {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
        subprocess.run([str(dotnet), str(out), str(work / "AndroidManifest.xml"), str(engine)], env=env, check=True)


if __name__ == "__main__":
    flags = argparse.ArgumentParser(description=__doc__)
    flags.add_argument("--require-packages", action="store_true")
    flags.add_argument("--managed", action="store_true", help="Exercise manifest code and read installed Editor metadata")
    args = flags.parse_args()
    validate_xr(args.require_packages)
    validate_player()
    if args.managed:
        managed_checks()
