"""Preflight HLSL with glslang plus the installed Unity headers. Does not launch or emulate Unity."""
import argparse
from pathlib import Path
import re
import subprocess

from geometry import OUT, TMP


def check(executable, includes):
    profiles = ("D3D11", "METAL", "GLES3", "VULKAN")
    permutations = ((), ("SHADOWS_SCREEN", "FOG_EXP2"),
                    ("STEREO_INSTANCING_ON", "SHADOWS_SCREEN", "FOG_EXP2", "UNITY_COLORSPACE_GAMMA"))
    if not (includes/"UnityCG.cginc").exists():
        raise FileNotFoundError("Specify the CGIncludes folder of the pinned Unity version")
    count = 0
    for shader in sorted(OUT.glob("*.shader")):
        source = re.search("CGPROGRAM(.*)ENDCG", shader.read_text(), re.S)[1]
        target = TMP/(shader.stem+".hlsl")
        target.write_text(re.sub(r"(?m)^\s*#pragma .*$", "", source))
        for profile in profiles:
            for keys in permutations:
                for entry, stage in (("vert", "VERTEX"), ("frag", "FRAGMENT")):
                    destination = target.with_suffix("."+entry+".spv")
                    defines = ("SHADER_API_"+profile+"=1", "UNITY_VERSION=600050", "SHADER_TARGET=45",
                               "DIRECTIONAL=1", "UNITY_PASS_FORWARDBASE=1", "SHADER_STAGE_"+stage+"=1", *keys)
                    args = [str(executable), "-D", "-V", "-S", entry, "-e", entry,
                            "--auto-map-bindings", "--auto-map-locations", "-I"+str(includes),
                            *("-D"+key for key in defines), str(target), "-o", str(destination)]
                    outcome = subprocess.run(args, capture_output=True, text=True)
                    if outcome.returncode:
                        raise ValueError(f"{shader.name} {profile} {keys} {stage}\n{outcome.stdout}\n{outcome.stderr}")
                    count += 1
    assert count > 0
    print(f"Passed {count} glslang shader stage checks. Device and Editor compilation are separate tests.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("glslang", type=Path)
    parser.add_argument("includes", type=Path)
    args = parser.parse_args()
    check(args.glslang.resolve(), args.includes.resolve())
