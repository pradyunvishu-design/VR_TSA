"""Replay companion schedules on measured FBX landmarks, with and without the arm layer."""

import sys
from collections import Counter, defaultdict
from itertools import takewhile
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "Companions"))
import trace_pair as pair

OUT = pair.T / "companion-motion"


def contract():
    """Fail when the isolated scheduler no longer follows the scene's initial random draws."""
    src = pair.S
    crowd = (src / "ScenarioRoutine.Crowd.cs").read_text()
    reactions = (src / "ScenarioRoutine.Reactions.cs").read_text()
    routine = (src / "ScenarioRoutine.cs").read_text()
    assert "routine.crowd = new System.Random(room.Visit.crowdSeed);" in routine
    assert routine.index("SetUpPublicArea(") < routine.index("DressCast(")
    props = (src.parent / "Resources/RoutineProps.asset").read_text()
    shirts = props.split("  shirts:\n")[1].splitlines()
    assert len(list(takewhile(lambda line: line.startswith("  - "), shirts))) == 5
    assert "new Witness[9]" in crowd and crowd.count("            Add(") == 7
    assert crowd.count("Between(") == 4 and "walker.turn = crowd.Next(2)" in crowd
    assert "int j = crowd.Next(i + 1)" in crowd
    for line in (
        "person.decisionDelay = Between(.12f, .47f);",
        "person.nextAction = Between(.25f, 2.7f);",
        "bool talk = (w.slot == CastRoster.FamilyHost) == (Mathf.Sin(sceneTime * .92f) > 0f);",
        "w.face.Act(talk ? VenueActivity.Talking : VenueActivity.Listening, Between(1.3f, 2.5f),",
        "w.nextAction = sceneTime + Between(2.85f, 4.25f);",
    ):
        assert line in reactions, line


def unchanged():
    """All timeline data, face, anchor, spine, gaze and legs must be identical."""
    files = list(OUT.glob("legacy-*.tsv"))
    assert len(files) == 115
    names = defaultdict(list)
    for line in (OUT / "bones.tsv").read_text().splitlines():
        who, joint = line.split()[:2]
        names[who].append(joint)
    count = 0
    for before in files:
        after = OUT / before.name.replace("legacy-", "fitted-")
        with before.open() as a, after.open() as b:
            for old, new in zip(a, b, strict=True):
                u, v = old.split(), new.split()
                assert u[:26] == v[:26]
                for i, joint in enumerate(names[u[3]]):
                    if joint in {"Root", "Spine", "Hips", "Chest", "Head", "Neck", "AssessmentTarget"} or (
                        joint.startswith(("Thigh_", "Shin_", "Foot_"))
                    ):
                        first = 26 + 7 * i
                        assert u[first : first + 7] == v[first : first + 7], (before, joint)
                count += 1
    assert count == 4154
    print(f"{count} poses preserved face, gaze, activity, torso, legs and anchor.")


def metrics(mode):
    counts = defaultdict(Counter)
    minimum, maximum = 180.0, 0.0
    runs, longest = Counter(), 0
    with (OUT / f"{mode}.txt").open() as file:
        for line in file:
            scene, seed, exam, _frame, slot, name, activity, _weight, *arms = line.split()
            lflex, lreach, left, rflex, rreach, right = map(float, arms)
            minimum = min(minimum, lflex, rflex)
            maximum = max(maximum, lreach, rreach)
            a, b = left >= 0.5, right >= 0.5
            adult = name not in ("Ava", "Lucas")
            states = ["all", "adult" if adult else "child"]
            if adult:
                states.extend([activity, "exam" if exam == "1" else "training"])
            for state in states:
                counts[state].update(total=1, both=a and b, left=a, right=b, any=a or b)
            key = scene, seed, exam, slot
            runs[key] = runs[key] + 1 if a and b else 0
            longest = max(longest, runs[key])
    print(
        f"{mode}: minimum flexion {minimum:.2f} degrees, maximum reach {maximum:.4f}, "
        f"longest two-handed extension {longest / 60:.2f} s."
    )
    for key in ("all", "adult", "child", "Idle", "Listening", "Talking", "training", "exam"):
        group = counts[key]
        print(
            f"  {key:10} {group['total']:6}  "
            + "  ".join(
                f"{k} {100 * group[k] / group['total']:.2f}%" for k in ("left", "right", "both", "any")
            )
        )
    assert counts["all"]["total"] == 102912 and minimum > 15 and maximum < 0.99
    t = counts["Talking"]
    if mode == "legacy":
        assert (
            t["both"] > 0.30 * t["total"]
            and counts["Listening"]["left"] > 0.3 * counts["Listening"]["total"]
        )
    else:
        assert minimum > 25 and counts["all"]["both"] == 0
        assert counts["Listening"]["any"] == counts["Idle"]["any"] == 0
        assert 0.15 < t["any"] / t["total"] < 0.45 and t["left"] > 0 and t["right"] > 0


if __name__ == "__main__":
    contract()
    for tag in ("legacy", "fitted", "mirror"):
        if "--verify-only" not in sys.argv:
            pair.build(tag, output=OUT, probes=[HERE / "Cycles.cs"], companion_arms=tag != "legacy")
        metrics(tag)
    unchanged()
