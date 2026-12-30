"""Run the live diner profile through isolated, managed care fixtures."""

import json
import math
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True

from profiles import METHOD, PROFILES, ROOT, SCRIPTS, contract

sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa

qa.WORK = ROOT / "tmp/cast-interaction-review/diner/managed"
import fixture


def check():
    contract()
    # Additional tests use a tiny fitted subclass and the real actor's method.
    # The regular care stand-in is deliberately kept as the unfitted fallback.
    out = qa.WORK / "fits"
    out.mkdir(parents=True, exist_ok=True)
    model = out / "FittedActor.cs"
    model.write_text(
        """using UnityEngine;
namespace First180.Practice
{
    internal sealed class FittedActor : Actor, IDinerDisplay
    {
        readonly string character;
        internal FittedActor(string name) => character = name;
"""
        + METHOD
        + """
    }
}
"""
    )
    sources = [SCRIPTS / (part + ".cs") for part in fixture.FIXTURES["care"]]
    sources.extend(sorted((fixture.HERE / "Fixtures/care").glob("*.cs")))
    sources.extend([model, Path(__file__).with_name("HandChecks.cs").resolve()])
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = out / "HandChecks.dll"
    qa.compile_cs(dll, sources, refs, ["PULSE_TESTS", "UNITY_EDITOR"], executable=True)
    dll.with_suffix(".runtimeconfig.json").write_text(
        json.dumps(
            {
                "runtimeOptions": {
                    "tfm": "net8.0",
                    "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"},
                }
            }
        )
    )
    result = subprocess.run(
        [str(qa.DOTNET), str(dll)],
        check=False,
        cwd=out,
        env=qa.environment(),
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
    )
    checked = set()
    for line in result.stdout.splitlines():
        if not line.startswith("FIT "):
            print(line)
            continue
        _, name, *values = line.split()
        back, pitch, yaw, fist = PROFILES[name]
        pitch = math.radians(pitch)
        yaw = math.radians(yaw)
        expected = [
            back,
            math.sin(yaw) * math.cos(pitch),
            -math.sin(pitch),
            math.cos(yaw) * math.cos(pitch),
            fist,
        ]
        assert all(
            math.isclose(float(got), want, abs_tol=1.0e-6)
            for got, want in zip(values, expected, strict=True)
        )
        checked.add(name)
    result.check_returncode()
    assert checked == set(PROFILES)


if __name__ == "__main__":
    check()
