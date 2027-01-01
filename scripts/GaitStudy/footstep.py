"""Compare step callbacks with both real shoe meshes on every rig and gait trace."""

import csv
from collections import defaultdict

import numpy as np
from check import OUT, S
from sole_metrics import sole, take


def verify(visits):
    routine = (S / "ScenarioRoutine.cs").read_text()
    live = routine.split("void SoundStep(Vector3 point)", 1)[1].split("}", 1)[0]
    assert 'room.EmitLocalCue("footstep", point);' in live
    assert not any(key in live for key in ("patient", "Member", "Slot", "room.Assessment", "room.Visit"))
    events = defaultdict(list)
    with (OUT / "contacts.tsv").open() as f:
        for key, *row in csv.reader(f, delimiter="\t"):
            events[key].append(list(map(float, row)))
    errors = []
    intervals = []
    planted = []
    old_gaps = []
    offsets = []
    for visit in visits:
        key = visit.file("after").name
        stamps = events.pop(key, [])
        if visit.source == "Gallery":
            assert not stamps, ("unexpected gallery sound", key)
            continue
        assert stamps, ("silent visit", key)
        e = np.asarray(stamps)
        rows = e[e[:, 2] == 1]
        t = rows[:, 0].astype(int)
        assert len(t) >= 3 and np.all(np.diff(t) > 0), key
        tape = take(visit, "after")
        points = rows[:, 3:5]
        k = rows[:, 5].astype(int)
        if visit.route == "flat":
            assert np.all(k[:-1] != k[1:]), ("repeated same foot", key)
            intervals.extend(np.diff(t) / visit.fps)
            # The old witness trigger used the same walker odometer on a
            # flat passage. Exclude ticks at the ends with no bracketing pair.
            old = e[e[:, 1] == 1, 0]
            old = old[(old > t[0]) & (old < t[-1])]
            old_gaps.extend(abs(old[:, None] - t).min(1) / visit.fps)
        for lod in (0, 1):
            feet = sole(tape, visit, lod)
            for i, side, at in zip(t, k, points, strict=True):
                foot = feet[side][i]
                ground = foot[np.argmin(foot[:, 1])]
                planted.append(ground[1])
                offsets.append(np.linalg.norm(ground[[0, 2]] - at))
                if abs(ground[1]) > 0.008 or offsets[-1] > 0.065:
                    errors.append((key, i, lod, ground[1], offsets[-1]))
    assert not events, ("unmatched cues", list(events)[:4])
    assert not errors, (len(errors), errors[:3])
    assert min(intervals) > 0.108
    print(
        f"PASS {visits[0].fps} Hz · {len(planted) // 2} step requests · "
        f"vertical range {1000 * min(planted):.2f} to {1000 * max(planted):.2f} mm, "
        f"max horizontal offset {1000 * max(offsets):.2f} mm. "
        f"Previous interval trigger {sum(x > 0.1 for x in old_gaps)}/{len(old_gaps)} "
        f"over 100 ms away, median {1000 * np.median(old_gaps):.1f} ms."
    )
    return len(planted) // 2
