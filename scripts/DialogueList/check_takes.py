"""Read-only dialogue delivery check. No network access, copying or credential lookup."""

import argparse
import csv
import wave
from hashlib import sha256
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TABLE = ROOT / "Design/PracticeDevelopment/Immersive/DialogueList/Takes.csv"


def inspect(path, preview):
    if path.stat().st_size > (1_200_000 if preview else 2_000_000):
        raise ValueError("above take size limit")
    with wave.open(str(path), "rb") as take:
        rate, frames = take.getframerate(), take.getnframes()
        if take.getnchannels() != 1 or take.getcomptype() != "NONE":
            raise ValueError("use mono PCM")
        if preview:
            if take.getsampwidth() != 2 or not 16000 <= rate <= 48000:
                raise ValueError("preview requires 16-bit PCM at 16 to 48 kHz")
        elif rate != 48000 or take.getsampwidth() not in (2, 3):
            raise ValueError("team takes require 16 or 24 bits at 48 kHz")
        if frames < rate // 8 or frames > rate * 12:
            raise ValueError("duration outside the supported 0.125 to 12 seconds")
        pcm = take.readframes(frames)
        if len(pcm) != frames * take.getsampwidth() or not any(pcm):
            raise ValueError("empty, truncated or silent")
        return frames / rate, sha256(pcm).digest()


def verify(folder, preview, full):
    with TABLE.open(encoding="utf-8-sig", newline="") as sheet:
        planned = {
            row["casting"] + "/" + row["filename"] for row in csv.DictReader(sheet)
        }
    if not folder.is_dir():
        raise ValueError("dialogue root unavailable")
    files = {
        p.relative_to(folder).as_posix(): p
        for p in folder.rglob("*")
        if p.suffix.lower() == ".wav" and p.is_file()
    }
    if not files:
        raise ValueError("no WAV takes found")
    errors = []
    present = set(files)
    for name in sorted(present - planned):
        errors.append(f"{name} is not an exact scheduled path")
    missing = planned - present
    if full and missing:
        errors.append(f"{len(missing)} missing, starting with {min(missing)}")
    seen, seconds = {}, 0.0
    for name in sorted(planned & present):
        try:
            length, digest = inspect(files[name], preview)
        except (ValueError, EOFError, OSError, wave.Error) as exc:
            errors.append(f"{name}  {exc}")
            continue
        if digest in seen:
            errors.append(f"{name} repeats the exact audio in {seen[digest]}")
        seen[digest] = name
        seconds += length
    if errors:
        raise ValueError("\n".join(errors[:10]) + f"\n{len(errors)} issue(s) to review")
    return len(seen), seconds, len(missing)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    root = parser.add_mutually_exclusive_group(required=True)
    root.add_argument(
        "--team", type=Path, help="Root containing the individual actor folders"
    )
    root.add_argument(
        "--preview",
        action="store_true",
        help="Check private Editor rehearsal takes only",
    )
    parser.add_argument(
        "--complete", action="store_true", help="Require every active actor and key"
    )
    args = parser.parse_args()
    try:
        n, seconds, left = verify(
            ROOT / "tmp/PulsePreviewSpeech" if args.preview else args.team,
            args.preview,
            args.complete,
        )
    except (ValueError, OSError) as error:
        raise SystemExit(str(error))
    print(f"PASS {n} distinct mono takes, {seconds:.1f} seconds, {left} unfilled paths")
