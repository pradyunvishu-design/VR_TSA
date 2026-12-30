"""Build a self-contained set of actual PULSE Blender windows from their locked hashes."""

import hashlib
import re
from pathlib import Path
from struct import unpack
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Design/PracticeDevelopment/Immersive"
OUT = ROOT / "output/pdf/PULSE-Mac-Blender-screenshots.zip"
SITE = "https://github.com/pradyunvishu-design/VR_TSA/blob/codex/pulse-immersive-practice/Design/PracticeDevelopment/Immersive/"
INTRO = """PULSE | Mac Blender screenshots | 30 December 2026

These 22 images are original, full application windows from the AI-assisted
practice project. No desktop composites, concept images, Unity Editor or
headset captures are included. The lighting and poses are Blender inspections.

01-05    Five locations
06-08    Gallery, threshold and arrival
09-11    Adult rig, face controls and ROOK
12-14    At rest, mid-swing and open. Use the three Wide takes together.
         The three earlier takes document the camera correction.
15-19    Trainer, band, transport case, winter supplies and hand poses

Each folder includes a capture guide and a checksum list. Keep the program,
date and limitations visible when using this material in a practice review.
The guide explains what to test and capture in Unity separately.
"""


def load(folder):
    root = ART / folder
    manifest = root / "SHA256SUMS"
    expected = {}
    for row in manifest.read_text(encoding="utf8").splitlines():
        sha, name = row.split("  ")
        if name in expected or not re.fullmatch(r"[a-zA-Z0-9_-]+\.png", name):
            raise ValueError(name)
        expected[name] = sha
    if len(expected) != 11 or set(expected) != {p.name for p in root.glob("*.png")}:
        raise ValueError(folder)
    guide = (root / "README.md").read_text(encoding="utf8")
    result = {}
    for name, sha in expected.items():
        image = (root / name).read_bytes()
        if (
            hashlib.sha256(image).hexdigest() != sha
            or not image.startswith(b"\x89PNG\r\n\x1a\n")
            or unpack(">II", image[16:24]) != (2700, 1692)
            or name not in guide
        ):
            raise ValueError(name)
        result[folder + "/" + name] = image
    clean = re.sub(r"\[([^]]+)\]\([^)]+\)", r"\1", guide)
    result[folder + "/Capture notes.txt"] = (
        clean + "\nOnline guide\n" + SITE + folder + "/README.md\n"
    ).encode()
    result[folder + "/SHA256SUMS"] = manifest.read_bytes()
    return result


def main():
    items = {
        "START HERE.txt": INTRO.encode(),
        **load("BlenderScreens"),
        **load("InteractionScreens"),
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(OUT, "w") as z:
        for name, data in items.items():
            info = ZipInfo(name, (2026, 12, 30, 13, 45, 0))
            info.external_attr = 0o100644 << 16
            info.create_system = 3
            z.writestr(
                info,
                data,
                compress_type=ZIP_STORED if name.endswith(".png") else ZIP_DEFLATED,
            )
    with ZipFile(OUT) as z:
        if z.namelist() != list(items) or not all(
            z.read(k) == v for k, v in items.items()
        ):
            raise OSError("Archive comparison failed")
    print(
        f"PASS 22 full windows, {len(items)} files. {OUT.name} is {OUT.stat().st_size:,} bytes."
    )


if __name__ == "__main__":
    main()
