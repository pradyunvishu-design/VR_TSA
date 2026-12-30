"""Check the report and original evidence, then assemble a shareable offline ZIP."""

import argparse
import hashlib
import re
from pathlib import PurePosixPath
from urllib.parse import unquote, urlparse
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from layout import ARCHIVE, DOC, PDF, SITE, D
from PIL import Image
from pypdf import PdfReader

ORIGINAL = "PULSE-Windows-2026-11-26"
OLDER_ZIP = DOC / "ExpandedVenues/Archive" / (ORIGINAL + ".zip")
OLDER_PDF = DOC / "ScenarioRoutines/Archive" / (ORIGINAL + ".pdf")
EXPECTED_WINDOWS = {
    OLDER_PDF: "91e1392eef7684f2de4faeca202b2eec23f87e2293c4d29353e018606932918c",
    OLDER_ZIP: "ff679bf0d8b7879c5d465c6b79effbf8645467845f60dfa3d9b3aeb9bf9b86d7",
}
CLIPS = D / "BlenderScreens"
WINDOWS = "Windows 2026-11-26/"
MAC = "Mac Blender 2026-12-30/"
STUDIES = "Offline studies/"
CHECKSUMS = "SHA256SUMS.txt"
GUIDE = """PULSE  /  First aid in VR  /  30 December 2026
AI-assisted practice review

Read PULSE-development-report.pdf first. Select a picture or an underlined label
to open the source files on the practice branch or a reference on the web.
Windows images are also included at their original size below.

Pages 2-3     Opening the project and meeting the team
Pages 4-8     Changes at each location
Pages 9-13    Discovery, equipment, sound and scoring
Pages 14-16   Recording rehearsal, tests to run and student decisions

Windows 2026-11-26
    Earlier Unity Play Mode evidence, preserved byte for byte. Includes the
    previous report, 29 JPEGs and the original captions and test notes.
    This is the older Windows project. The dates on those tests still apply.

Mac Blender 2026-12-30
    Eleven original PNG screenshots taken with Blender on the Mac. Read
    Capture notes.txt for each image and the corresponding Unity checkpoint.
    These are inspection copies of the project assets and staged poses.

Offline studies
    Camera tests, model comparisons and one synthetic score layout.
    These illustrations are distinct from the full application screenshots.

No new Mac Unity Editor session, VR headset test, student work log, clinical
approval or event clearance is represented here. Use the capture instructions
to record your own tests. Do not submit these files as independent student work.

The ZIP contains no playable build, voice files, personal performance reports
or external assets for import. SHA256SUMS.txt lists all other entries.
"""


def check(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def audit_pdf(report):
    check(report.stat().st_size < 9_500_000, "Review report size")
    p = PdfReader(report, strict=True)
    check(len(p.pages) == len(p.outline) == 16, "Need all pages and bookmarks")
    images = set()
    links = 0
    external = {"texastsa.org", "www.pca-tsa.org", "tsaweb.org"}
    for number, (page, expected) in enumerate(
        zip(p.pages, (1, 1, 3, 2, 2, 2, 2, 2, 2, 1, 3, 1, 1, 2, 0, 0)), 1
    ):
        text = page.extract_text()
        check(
            len(text) > 400 and len(page.images) == expected,
            f"Missing content on page {number}",
        )
        check(
            "AI-ASSISTED PRACTICE BUILD" in text and "PULSE" in text,
            f"Missing provenance p{number}",
        )
        check(
            "\ufffd" not in text and "/Users/" not in text and "\\Users\\" not in text,
            f"Unexpected text p{number}",
        )
        for ref in page["/Annots"]:
            annot = ref.get_object()
            check(
                annot["/Subtype"] == "/Link" and annot["/A"]["/S"] == "/URI",
                "Bad annotation",
            )
            target = annot["/A"]["/URI"]
            x1, y1, x2, y2 = annot["/Rect"]
            check(
                0 <= x1 < x2 <= 612.01 and 0 <= y1 < y2 <= 792,
                f"Link off page p{number}",
            )
            check(target.startswith("https://"), "External protocol")
            if target.startswith(SITE):
                path = (D / unquote(target[len(SITE) :])).resolve()
                check(
                    path.is_relative_to(D) and path.is_file(),
                    f"Missing link target {target}",
                )
                if path.suffix.lower() in (".jpg", ".png"):
                    images.add(path)
            else:
                check(
                    urlparse(target).hostname in external, f"Unexpected link {target}"
                )
            links += 1
    check(len(images) == 20 and links == 54, "Check evidence links")
    print(
        f"PDF verified • {len(p.pages)} pages • {links} links • 25 placed images • {report.stat().st_size:,} bytes"
    )
    return images


def collect(report):
    images = audit_pdf(report)
    data = {"START HERE.txt": GUIDE.encode(), PDF.name: report.read_bytes()}
    for path, sha in EXPECTED_WINDOWS.items():
        check(digest(path.read_bytes()) == sha, f"Windows evidence changed {path.name}")
    with ZipFile(OLDER_ZIP) as z:
        check(len(z.namelist()) == 36 and z.testzip() is None, "Windows ZIP contents")
        check(z.read(PDF.name) == OLDER_PDF.read_bytes(), "Original report mismatch")
        check(
            sum(x.endswith(".jpg") for x in z.namelist()) == 29,
            "Windows gallery incomplete",
        )
        for key in z.namelist():
            data[WINDOWS + key] = z.read(key)
    for n in range(1, 6):
        file = f"{n:02d}-routine.jpg"
        check(
            (DOC / "ExpandedVenues" / file).read_bytes()
            in [b for k, b in data.items() if k.startswith(WINDOWS)],
            f"Changed photo {file}",
        )
    checks = (CLIPS / "SHA256SUMS").read_text().splitlines()
    check(len(checks) == 11 and len(set(checks)) == 11, "Mac screenshot count")
    for item in checks:
        sha, filename = item.split("  ")
        file = CLIPS / filename
        check(
            file in images and digest(file.read_bytes()) == sha,
            f"Mac screenshot mismatch {filename}",
        )
        with Image.open(file) as im:
            check(im.size == (2700, 1692) and im.format == "PNG", "Window geometry")
            im.verify()
        data[MAC + filename] = file.read_bytes()
        images.remove(file)
    notes = (CLIPS / "README.md").read_text().split("## Reproducing", 1)[0]
    notes = re.sub(r"\[([^]]*)\]\([^)]+\)", r"\1", notes)
    data[MAC + "Capture notes.txt"] = (
        notes.strip() + "\n\n" + SITE + "BlenderScreens/README.md\n"
    ).encode()
    check(len(images) == 9, "Offline image count")
    for path in sorted(images):
        data[STUDIES + path.relative_to(D).as_posix()] = path.read_bytes()
    data[STUDIES + "Read with the report.txt"] = (
        b"Pages 1 and 14   ShowcaseLens and FollowStudy, Blender camera views\n"
        b"Page 10          CafeContact, trainer activation\n"
        b"Page 11          DinerFit, WorkerFit and TrailGrip, equipment alignment\n"
        b"Page 12          SpeechFit, eyes and blink test\n"
        b"Page 13          ReviewStudio, offline layout with artificial values\n"
        b"These images are separate from Unity and Blender application screenshots.\n"
    )
    for key in data:
        check(
            not PurePosixPath(key).is_absolute()
            and ".." not in PurePosixPath(key).parts
            and "\\" not in key
            and ":" not in key
            and "\n" not in key,
            "Unsafe archive path",
        )
    data[CHECKSUMS] = "".join(
        f"{digest(value)}  {key}\n" for key, value in sorted(data.items())
    ).encode()
    return data


def pack(data):
    with ZipFile(ARCHIVE, "w") as archive:
        for name, b in data.items():
            info = ZipInfo(name, (2026, 12, 30, 12, 0, 0))
            info.external_attr = 0o100644 << 16
            info.create_system = 3
            archive.writestr(info, b, compress_type=ZIP_DEFLATED, compresslevel=6)


def audit_zip(path, data):
    with ZipFile(path) as archive:
        check(archive.namelist() == list(data), "Archive manifest differs")
        for key, value in data.items():
            check(archive.read(key) == value, f"Changed member {key}")
    check(path.stat().st_size < 50 * 1024**2, "Archive above 50 MiB review limit")
    print(
        f"ZIP verified • {len(data)} entries • 29 Windows captures • 11 Blender windows • 9 studies • {path.stat().st_size:,} bytes"
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    group = parser.add_mutually_exclusive_group()
    group.add_argument(
        "--publish",
        action="store_true",
        help="Copy validated artifacts to the existing documentation paths in this checkout only",
    )
    group.add_argument(
        "--check",
        action="store_true",
        help="Check existing published copies against the evidence files without writing outputs",
    )
    args = parser.parse_args()
    pdf_copy = DOC / "ScenarioRoutines" / PDF.name
    zip_copy = DOC / "ExpandedVenues" / ARCHIVE.name
    data = collect(pdf_copy if args.check else PDF)
    if args.check:
        audit_zip(zip_copy, data)
        return
    pack(data)
    audit_zip(ARCHIVE, data)
    if args.publish:
        pdf_copy.write_bytes(PDF.read_bytes())
        zip_copy.write_bytes(ARCHIVE.read_bytes())
        print("Saved review copies under Design/PracticeDevelopment")


if __name__ == "__main__":
    main()
