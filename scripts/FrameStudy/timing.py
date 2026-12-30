"""Summarize one user-supplied raw timing capture. No device access, uploads or automatic pass verdict."""
from __future__ import annotations

import argparse
import csv
import json
import math
from pathlib import Path
import re


def summarize(stream, hz: float) -> dict:
    if not math.isfinite(hz) or not 1 <= hz <= 1000:
        raise ValueError("Supply the measured refresh rate in Hz.")
    budget = 1000 / hz
    rows = csv.reader(stream, strict=True)
    header = next(rows, [])
    if len(header) != 2 or header[0] != "frame" or header[1] not in ("interval_ms", "cpu_ms", "gpu_ms"):
        raise ValueError("Use frame,interval_ms or frame,cpu_ms or frame,gpu_ms. One contiguous capture per file.")
    values = []
    expected = None
    for index, row in enumerate(rows, 2):
        if len(row) != 2 or not re.fullmatch(r"[0-9]{1,20}", row[0]):
            raise ValueError(f"Invalid frame row {index}.")
        frame = int(row[0])
        if expected is not None and frame != expected:
            raise ValueError(f"Missing, repeated or out-of-order record at row {index}.")
        expected = frame + 1
        try:
            value = float(row[1])
        except ValueError:
            raise ValueError(f"Missing or non-numeric timing at row {index}.") from None
        if not 0 < value <= 3_600_000:
            raise ValueError(f"Invalid milliseconds at row {index}.")
        values.append(value)
    if len(values) < 120:
        raise ValueError("Provide at least 120 individual frame records from one capture.")
    ordered = sorted(values)

    def rank(pct):
        return ordered[math.ceil(len(ordered) * pct / 100) - 1]

    report = {
        "metric": header[1], "frames": len(values), "refresh_hz": hz, "budget_ms": budget,
        "p50_ms": rank(50), "p95_ms": rank(95), "p99_ms": rank(99), "peak_ms": ordered[-1],
        "over_budget_count": sum(x > budget for x in values),
        "over_double_budget_count": sum(x > 2 * budget for x in values),
        "scope": "Input records only. No device, presentation, reprojection or comfort verification."
    }
    if header[1] == "interval_ms":
        seconds = math.fsum(values) / 1000
        report.update(seconds=seconds, mean_recorded_rate_hz=len(values)/seconds)
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="CSV of consecutive frame IDs and milliseconds")
    parser.add_argument("--hz", type=float, required=True, help="actual fixed refresh during this capture")
    args = parser.parse_args()
    try:
        with args.capture.open(encoding="utf-8-sig", newline="") as stream:
            print(json.dumps(summarize(stream, args.hz), indent=2, allow_nan=False))
    except (OSError, csv.Error, ValueError) as error:
        parser.error(str(error))
