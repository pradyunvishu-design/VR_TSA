#!/usr/bin/env python3
"""Measure every seated assignment and repeated walking model against the ordinary venue routes."""

from collections import defaultdict
from dataclasses import dataclass
import importlib.util
from pathlib import Path
import re
import subprocess
import sys

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
BASE = "30778d7eb7f46c45be44e481f48d28125ae16c4d"
spec = importlib.util.spec_from_file_location("seat_trace", HERE.parent / "trace.py")
trace = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trace)
sys.path.insert(0, str(HERE.parents[1] / "DiscoveryStudy"))
import visits

OUT = trace.OUT / "groups" / "seating"
ROSTER = trace.SCRIPTS / "Cast/CastRoster.cs"


def bind():
    """Read ordinary witness segments and seat anchors from the production sources."""
    main = (trace.SCRIPTS / "ScenarioRoutine.cs").read_text()
    first = visits.block(main, "switch (room.scenarioId)")
    first = re.sub(r"\s*(?:start|pickup|counterProp|aisle) = [^;]+;", "", first).replace(
        "room.scenarioId", "id"
    )
    assert first.count("Visitor(") == first.count("Service(") == 5
    crowd = (trace.SCRIPTS / "ScenarioRoutine.Crowd.cs").read_text()
    extended = trace.fragment(
        "ScenarioRoutine.Crowd", "            Add(0, Floor", "            void Add(int role"
    )
    assert extended.count("Add(") == 7
    assert "witnesses[2 + role] = walker;" in crowd
    assert "if (role == 1 || role == 6)" in crowd and "walker.carried = stations.CrowdProp" in crowd
    assert "walker.chatting = role == 2 || role == 3;" in crowd
    assert "clinicalAtFirstStation = room.Visit.firstCounter;" in main
    assert (
        "peerAtSecondCounter: room.Visit?.firstCounter ?? true"
        in (trace.SCRIPTS / "Cast/PulseCastStage.Visitors.cs").read_text()
    )
    assert "actor.position = from;" in main and 'Visitor("Guest | window walk"' in main
    bench = trace.fragment("Places/VenueSeats", "        static (Vector3 seat", "        // Only features")
    bench = bench.replace(
        "new Vector3(focusX - x, 0, focusZ - z).normalized",
        "Vector3.Normalize(new Vector3(focusX - x, 0, focusZ - z))",
    )
    old = (HERE.parents[1] / "DiscoveryStudy/VisitStudy.cs").read_text()
    math = old.split("class VisitStudy\n{")[1].split("    static void Main")[0]
    return f"""
using System;
using System.Numerics;
using System.Collections.Generic;
using First180.Practice;
internal static partial class VisitStudy
{{
    {math}
    {bench}
    static void WitnessRoutes(int id, List<Vector3>[] paths)
    {{
        Vector3[] Service(string name, Vector3 a, Vector3 b) => new[] {{ a, b }};
        Vector3[] Visitor(string name, Vector3 a, Vector3 b) => new[] {{ a, b }};
        Vector3[][] witnesses;
        {first}
        paths[3].AddRange(witnesses[0]);
        paths[4].AddRange(witnesses[1]);
        void Add(int role, Vector3 start, Vector3 end)
        {{
            paths[5+role].Add(start);
            paths[5+role].Add(end);
        }}
        {extended}
    }}
    static CastMember[] Choose(VisitPlan p, int n) =>
        CastRoster.Seated(p.scenario, p.castSeed, p.cast, n__COUNTER__);
}}
"""


def run():
    trace.OUT = OUT
    OUT.mkdir(exist_ok=True, parents=True)
    trace.SHARED.remove("Cast/CastRoster")
    route = OUT / "RouteLogic.cs"
    route.write_text(visits.code())
    source = bind()
    archived = OUT / "CastRoster.cs"
    archived.write_bytes(
        subprocess.check_output(
            ["git", "show", BASE + ":" + ROSTER.relative_to(trace.ROOT).as_posix()], cwd=trace.ROOT
        )
    )
    for tag, roster, argument in (
        ("original", archived, ""),
        ("current", ROSTER, ", peerAtSecondCounter: p.firstCounter"),
    ):
        generated = OUT / "Placements.cs"
        generated.write_text(source.replace("__COUNTER__", argument))
        trace.build("Seating", [route, generated, roster, HERE / "Routes.cs"], [tag])


@dataclass
class Draw:
    room: int
    seed: int
    role: str
    walking: list
    seats: list
    near: list
    path: float

    @classmethod
    def parse(cls, row):
        room, seed, role, walking, seats, near, path = row.split()
        return cls(
            int(room),
            int(seed),
            role,
            walking.split(","),
            seats.split(","),
            list(map(float, near.split(","))),
            float(path),
        )


def compare():
    groups = defaultdict(list)
    with (OUT / "original.tsv").open() as a, (OUT / "current.tsv").open() as b:
        for same, now in zip(a, b, strict=True):
            old = Draw.parse(same)
            new = Draw.parse(now)
            assert (old.room, old.seed, old.role) == (new.room, new.seed, new.role)
            if old.room in (2, 3):
                old.walking[5], old.walking[9] = old.walking[9], old.walking[5]
            assert old.walking == new.walking
            assert min(new.near) >= 3 and new.path >= 3, new
            groups[old.room].append((old, new))

    adult_models = {
        x.stem.removesuffix("_Gear")
        for x in (trace.SCRIPTS.parent / "Resources/PulseWardrobe").glob("*_Gear.fbx")
    } - {"Maya", "Noah", "Ava", "Lucas"}
    assert len(adult_models) == 7
    assert set(groups) == set(range(5))
    seated = walking = 0
    for room, pairs in groups.items():
        assert len(pairs) == 2001
        (original, current), *visits_for_room = pairs
        assert original.seed == current.seed == 180
        if room == 0:
            assert original.seats[3] == original.walking[4] == "Amara"
            assert current.seats[3] != current.walking[4]
            assert original.seats[0] == current.seats[0] == "Sofia"
            assert current.seats[3] == "Olivia"
            assert original.seats[1] == original.walking[9] == "Daniel"
            assert current.seats[1] == "Amara"
            for _, visit in pairs:
                assert visit.seats[1] not in (visit.walking[6], visit.walking[9])
        else:
            assert original.seats == current.seats
        # The prior roster is an unconstrained shuffle. A dimension of 24
        # covers both four assigned guests and three chosen from four.
        for counter in ("True", "False"):
            decks = {
                tuple(o.walking.index(guest) for guest in o.seats)
                for o, _ in visits_for_room
                if o.role.split(",")[2] == counter
            }
            assert len(decks) == 24
        for k in range(len(current.seats)):
            assert {n.seats[k] for _, n in visits_for_room} == adult_models
        old_seat = sum(min(o.near) < 3 for o, _ in visits_for_room)
        old_walk = sum(o.path < 3 for o, _ in visits_for_room)
        seated += old_seat
        walking += old_walk
        print(
            room,
            old_seat,
            old_walk,
            f"new minima {min(min(n.near) for _, n in visits_for_room):.3f} m seated, "
            f"{min(n.path for _, n in visits_for_room):.3f} m walking",
        )
    print(
        f"Across 10,000 visits the original had {seated} close seated routes and {walking} close walking pairs."
    )
    print("No matching model routes within 3 m in the revised seating sample.")


if __name__ == "__main__":
    run()
    compare()
