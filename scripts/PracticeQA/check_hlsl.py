"""Check PULSE's hand-written shader passes against the pinned Unity headers with glslang.

This script is a syntax preflight. The actual Unity shader importer, GPU driver
and each eye of the headset still need a player test.
"""
from __future__ import annotations

import argparse
import itertools
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
ENGINE = Path(os.environ.get("PULSE_UNITY_HOME", "/Applications/Unity/Hub/Editor/6000.5.10f1"))
INCLUDES = ENGINE / "Unity.app/Contents/Resources/CGIncludes"
RESOURCES = ROOT / "New Unity Project/Assets/Practice/Resources"
COMPILER = os.environ.get("GLSLANG") or shutil.which("glslang") or shutil.which("glslangValidator")
VARIANTS = ((), ("FOG_EXP2", "UNITY_COLORSPACE_GAMMA"),
            ("STEREO_INSTANCING_ON", "FOG_LINEAR", "UNITY_COLORSPACE_GAMMA"))


def preflight(compiler: Path, shader: Path, profiles: list[str]) -> int:
    text = shader.read_text()
    header = "\n".join(re.findall(r"\bCGINCLUDE\b(.*?)\bENDCG\b", text, re.S))
    passes = re.findall(r"\bCGPROGRAM\b(.*?)\bENDCG\b", text, re.S)
    if not passes:
        raise ValueError(f"No CG passes found in {shader}")
    count = 0
    with tempfile.TemporaryDirectory(prefix="pulse-hlsl-") as work:
        hlsl = Path(work) / "pass.hlsl"
        for index, body in enumerate(passes):
            shadow = "#pragma multi_compile_shadowcaster" in body
            entries = {k: v for k, v in re.findall(r"#pragma\s+(vertex|fragment)\s+(\w+)", body)}
            if len(entries) != 2:
                raise ValueError(f"Missing vertex or fragment pragma in {shader}, pass {index}")
            hlsl.write_text(header + "\n" + re.sub(r"(?m)^\s*#pragma .*$", "", body))
            for api, keys, (kind, name) in itertools.product(profiles, VARIANTS, entries.items()):
                defines = ["SHADER_API_" + api, "UNITY_VERSION=600050", "SHADER_TARGET=45",
                           "DIRECTIONAL", "SHADER_STAGE_" + kind.upper(), *keys]
                if shadow:
                    defines += ["UNITY_PASS_SHADOWCASTER", "SHADOWS_DEPTH"]
                else:
                    defines += ["UNITY_PASS_FORWARDBASE"]
                    if keys: defines.append("SHADOWS_SCREEN")
                args = [str(compiler), "-D", "-V", "-S", kind[:4], "-e", name,
                        "--auto-map-bindings", "--auto-map-locations", "-I" + str(INCLUDES),
                        *("-D" + d if "=" in d else "-D" + d + "=1" for d in defines),
                        str(hlsl), "-o", str(hlsl.with_suffix(".spv"))]
                run = subprocess.run(args, capture_output=True, text=True)
                if run.returncode:
                    raise RuntimeError(f"{shader.name} pass {index} {name} {api} {keys}\n{run.stdout}\n{run.stderr}")
                count += 1
    return count


if __name__ == "__main__":
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--compiler", type=Path, default=COMPILER)
    args.add_argument("--quick", action="store_true")
    args.add_argument("files", nargs="*", type=Path)
    options = args.parse_args()
    if not options.compiler or not (INCLUDES / "UnityCG.cginc").exists():
        sys.exit("Set --compiler to glslang and PULSE_UNITY_HOME to the installed 6000.5.10f1 folder.")
    for file in options.files or sorted(RESOURCES.rglob("*.shader")):
        try:
            count = preflight(options.compiler.absolute(), file,
                              ["METAL"] if options.quick else ["METAL", "D3D11", "VULKAN", "GLES3"])
            print(f"PASS {file.name} • {count} offline shader stage checks")
        except (OSError, RuntimeError, ValueError) as problem:
            sys.exit(str(problem))
