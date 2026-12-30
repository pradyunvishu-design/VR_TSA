"""Compile the live profile and check every authored café care frame on both skinned levels."""

import json
import math
import subprocess
import sys

sys.dont_write_bytecode = True
from contact import CAST, OUT, ROOT, CafeLead
from offsets import METHOD, PROFILES, SCRIPTS, trainer_offset
from probe import ADULTS, scene

sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa


def managed():
    """Run the actual offset method against CastRoster and every other scenario/slot."""
    folder = qa.WORK = OUT / "profile"
    folder.mkdir(parents=True, exist_ok=True)
    code = folder / "Profile.cs"
    code.write_text(
        """using System;
using System.Globalization;
using First180.Practice;
static class Profile
{
"""
        + METHOD
        + """
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        foreach (var c in CastRoster.Members)
        {
            var p = TrainerOffset(c.name,c.height,0,0);
            Console.WriteLine($"{c.name} {c.height:R} {p.radius:R} {p.front:R}");
            for (int scene = 0; scene < 5; ++scene)
            for (int id = 0; id < 3; ++id)
                if ((scene != 0 || id != 0 || !c.Adult) &&
                    TrainerOffset(c.name,c.height,scene,id) != (.062f*c.height, .019f))
                    throw new InvalidOperationException("Changed a non-lead or other scenario");
        }
        if (TrainerOffset("Unknown", 1f, 0, 0) != (.062f, .019f))
            throw new InvalidOperationException("Lost fallback");
    }
}
"""
    )
    refs = sorted((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    dll = folder / "Profile.dll"
    qa.compile_cs(
        dll,
        [code, SCRIPTS / "Cast/CastRoster.cs", SCRIPTS / "ScenarioCatalog.cs"],
        refs,
        [],
        executable=True,
    )
    runtime = {
        "runtimeOptions": {
            "tfm": "net8.0",
            "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"},
        }
    }
    dll.with_suffix(".runtimeconfig.json").write_text(json.dumps(runtime))
    rows = subprocess.check_output([str(qa.DOTNET), str(dll)], cwd=folder, env=qa.environment(), text=True)
    seen = set()
    for row in rows.splitlines():
        name, height, radius, front = row.split()
        assert math.isclose(CAST[name][1], float(height), abs_tol=1e-6)
        r, f = trainer_offset(name, float(height), cafe_lead=True)
        assert math.isclose(float(radius), r, abs_tol=1e-6) and math.isclose(float(front), f, abs_tol=1e-6)
        seen.add(name)
    assert seen == set(CAST) and set(PROFILES) == set(ADULTS)


def contract():
    for filename, signatures in {
        "Care/TreatmentManager.Contacts.cs": (
            'site.Accepts("epinephrine")',
            "Vector3.ProjectOnPlane(side, Vector3.up)",
            "return side.normalized;",
        ),
        "Care/TreatmentManager.Injector.cs": (
            "approach ? -Outward(site)",
            "SetGuardExtended(injector.State == Phase.Guard || injector.State == Phase.Spent)",
        ),
        "Care/TreatmentTool.Presentation.cs": (
            "transform.InverseTransformPoint(Contact.position)",
            "target.transform.position - rotation * tip",
        ),
        "FieldKit/FieldInstrument.cs": (
            'Node("Contact", guard ? guard : band ? band : pose',
            "guard.localPosition = extended ? Vector3.forward * GuardTravel : Vector3.zero;",
        ),
    }.items():
        text = (SCRIPTS / filename).read_text()
        for snippet in signatures:
            assert snippet in text, (filename, snippet)


def scan():
    source, takes = scene(0)
    assert set(takes) == {"onset", "distress", "relief", "monitor"}
    total = 0
    for name in ADULTS:
        actor = CafeLead(name, source)
        before = []
        after = []
        for take, end in takes.values():
            for tick in range(end + 1):
                base, axis = actor.sample(take, tick)
                for old, distance in actor.measure(base, axis):
                    assert old > 20 and -1.6 < distance < 0.05, (name, take, tick, old, distance)
                    before.append(old)
                    after.append(distance)
                    total += 1
        print(
            f"{name:8s}  radius {actor.radius * 1000:.1f} mm  front {actor.front * 1000:.1f} mm   {min(before):.2f} to {max(before):.2f} mm before   "
            f"{min(after):.2f} to {max(after):.2f} mm after",
            flush=True,
        )
    print(f"PASS {total} guard placements on two mesh levels")


if __name__ == "__main__":
    managed()
    contract()
    if "--managed-only" not in sys.argv:
        scan()
