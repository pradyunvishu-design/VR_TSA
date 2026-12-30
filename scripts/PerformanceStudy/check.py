#!/usr/bin/env python3
"""Audit actual geometry reports and compare unaffected seats with the archived scheduler."""

import json
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "tmp/performance-study"
ACTIVE = {(0, 0), (0, 1), (1, 0), (1, 1), (1, 3)}


def checked_report(name, size):
    rows = json.loads((OUT / (name + ".json")).read_text())
    assert len(rows) == size, (name, len(rows))
    return rows


def untouched():
    # Ignore the body pose of the five intentionally changed tasks.
    # All other guests, all schedules and all anchors must be preserved.
    with (OUT / "baseline-seated.tsv").open() as baseline, (OUT / "seated.tsv").open() as fitted:
        unaffected = 0
        for a, b in zip(baseline, fitted, strict=True):
            old = a.split()
            new = b.split()
            assert old[:19] == new[:19], (old[:7], new[:7])
            if (int(old[0]), int(old[2])) not in ACTIVE:
                assert a == b, old[:7]
                unaffected += 1
    assert unaffected == 13 * 7 * 73
    print(f"{unaffected} untouched seat samples were identical across the two traces.")


def total(rows, key):
    return sum(bool(r.get(key)) for r in rows)


def active(rows):
    return [r for r in rows if (r["room"], r["seat"]) in ACTIVE]


def audit(label, rows):
    engaged = active(rows)
    for key in (
        "propHits",
        "handAtDesk",
        "windowTable",
        "clipHead",
        "touchFaces",
        "handOverlap",
        "handFace",
    ):
        first = next((x for x in engaged if x.get(key)), None)
        assert first is None, (label, key, first)
    hands = []
    for row in engaged:
        if row["prop"]:
            hands.append(row["right"])
            if row["prop"] != "food":
                hands.append(row["left"])
    assert max(hands) < 6.5, (label, max(hands))
    print(f"{label}: {len(engaged)} poses, clear. Largest nearest hand-to-item gap {max(hands):.2f} mm.")
    if "-interrupt" not in label and label.endswith("-0"):
        gaps = {}
        for row in engaged:
            if row["prop"] in ("food", "mug"):
                key = (row["prop"], row["name"])
                gaps[key] = min(gaps.get(key, 1000), row["lip"])
        assert len(gaps) == 14 and max(gaps.values()) < 8, (label, gaps)
        print(
            f"  At the closest approach lip samples stayed {min(gaps.values()):.1f}–{max(gaps.values()):.1f} mm from the mesh."
        )


def main():
    untouched()
    baseline = active(checked_report("baseline-0", 3010))
    assert len(baseline) == 2555
    print(
        "Recorded baseline",
        {
            k: total(baseline, k)
            for k in (
                "propHits",
                "handAtDesk",
                "windowTable",
                "clipHead",
                "touchFaces",
                "handOverlap",
                "handFace",
            )
        },
    )
    for seat in sorted(ACTIVE):
        rows = [r for r in baseline if (r["room"], r["seat"]) == seat]
        assert len(rows) == 511
        print("  Seat", seat, {k: total(rows, k) for k in ("propHits", "handAtDesk", "clipHead")})
    for mode in ("current", "mirror"):
        for suffix, n in (("-0", 3010), ("-1", 3010), ("-interrupt-0", 208)):
            audit(mode + suffix, checked_report(mode + suffix, n))


if __name__ == "__main__":
    main()
