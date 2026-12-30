"""Layout and evidence handling for the PULSE practice report. Run report.py from this directory or the checkout root."""

from __future__ import annotations

import hashlib
import textwrap
from pathlib import Path
from urllib.parse import quote

from fontTools.ttLib import TTFont as SourceFont
from fontTools.varLib.instancer import instantiateVariableFont
from PIL import Image
from reportlab.lib.colors import HexColor
from reportlab.pdfbase import pdfmetrics as fonts
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT / "Design/PracticeDevelopment"
D = DOC / "Immersive"
WORK = ROOT / "tmp/pdfs/practice"
WORK.mkdir(exist_ok=True, parents=True)
OUT = ROOT / "output/pdf"
OUT.mkdir(exist_ok=True, parents=True)
SITE = "https://github.com/pradyunvishu-design/VR_TSA/blob/codex/pulse-immersive-practice/Design/PracticeDevelopment/Immersive/"
PDF = OUT / "PULSE-development-report.pdf"
ARCHIVE = OUT / "PULSE-documentation-and-screenshots.zip"
W, H = 612, 792
M = 39
FULL = W - 2 * M
INK, SLATE, HINT, WHITE = "#122B33", "#42585E", "#536A70", "#FFFFFF"
PAPER, SKY, SEA, SUN, RULE = "#FBFAF6", "#BCF4E2", "#096557", "#AB431A", "#CDD8D5"
NIGHT, SOFT = "#0D232B", "#D4E3E3"
HEAVY, BOLD, BODY = "Barlow", "DMSemi", "DMText"


def register_fonts(fetch=False):
    folder = ROOT / "tmp/places-out/font"
    regular = folder / "dmsans-DMSans[opsz,wght].ttf"
    heads = folder / "barlowcondensed-BarlowCondensed-SemiBold.ttf"
    for path, digest in (
        (regular, "8cd08d97e89c24d0aa92edd2f0f4c8ee6195eee9b7c9f154865a58b02f0c1c0d"),
        (heads, "7b619d14bc2327509a9ef32b0890f709626f7ecc9ff61191c2a4314c5499d2d9"),
    ):
        if fetch and not path.is_file():
            from urllib.request import urlopen

            family, name = path.name.split("-", 1)
            rev = "d50d12f162efc7bde4ce60f64b03949c56c9f317"
            url = f"https://raw.githubusercontent.com/google/fonts/{rev}/ofl/{family}/{quote(name)}"
            with urlopen(url, timeout=30) as response:
                blob = response.read(5_000_000)
            if hashlib.sha256(blob).hexdigest() != digest:
                raise ValueError(f"Unexpected Google Fonts file {name}")
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(blob)
        if (
            not path.is_file()
            or hashlib.sha256(path.read_bytes()).hexdigest() != digest
        ):
            raise ValueError(
                f"Missing or altered {path.name}. See scripts/PracticeReport/README.md"
            )
    fonts.registerFont(TTFont(HEAVY, str(heads)))
    for weight, alias in ((400, BODY), (600, BOLD)):
        fixed = WORK / f"{alias}.ttf"
        face = instantiateVariableFont(
            SourceFont(regular, recalcTimestamp=False),
            {"wght": weight, "opsz": 14},
            updateFontNames=True,
        )
        face.recalcTimestamp = False
        face.save(fixed)
        fonts.registerFont(TTFont(alias, str(fixed)))


def thumb(source, pixels=1570):
    """Preserve aspect and full frame. The ZIP always contains the original PNGs."""
    if not source.is_file():
        raise FileNotFoundError(source)
    if source.suffix.lower() == ".jpg":
        return source
    digest = hashlib.sha256(source.read_bytes()).hexdigest()[:18]
    result = WORK / f"{digest}-{pixels}.jpg"
    if not result.exists():
        with Image.open(source) as im:
            view = im.convert("RGB")
            view.thumbnail((pixels, pixels), Image.Resampling.LANCZOS)
            view.save(result, quality=90, subsampling=0, optimize=True)
    return result


class Report:
    def __init__(self):
        register_fonts()
        self.n = 0
        self.c = Canvas(
            str(PDF), pagesize=(W, H), pageCompression=1, invariant=1, lang="en-US"
        )
        self.c.setAuthor("PULSE practice development • AI assisted")
        self.c.setTitle("PULSE | First aid in VR | Development record")
        self.c.setSubject(
            "December 2026 practice review with historical Windows Unity results, Mac Blender screenshots and pending live tests"
        )
        self.c.setCreator("ReportLab • PULSE practice build")
        self.sources = set()
        self.files = set()
        self.links = 0

    def box(self, x, y, w, h, color):
        self.c.setFillColor(HexColor(color))
        self.c.rect(x, H - y - h, w, h, fill=1, stroke=0)

    def line(self, top, x=M, w=FULL, color=RULE, thickness=0.75):
        self.box(x, top, w, thickness, color)

    def txt(self, string, x, y, pt=11, font=BODY, color=INK, width=None, right=False):
        length = fonts.stringWidth(string, font, pt)
        end = x if right else x + length
        start = end - length
        if start < 0 or end > W + 0.2 or (width and length > width + 0.5):
            raise ValueError(
                f"p{self.n} line at {x} measured {length:.1f} > {width} : {string}"
            )
        self.c.setFillColor(HexColor(color))
        self.c.setFont(font, pt)
        self.c.drawString(start, H - y, string)
        return length

    def para(
        self,
        string,
        x,
        y,
        width,
        pt=11,
        leading=15.4,
        color=SLATE,
        font=BODY,
        limit=None,
    ):
        lines = []
        for paragraph in textwrap.dedent(string).strip().splitlines():
            current = ""
            for word in paragraph.split():
                proposal = (current + " " + word).strip()
                if current and fonts.stringWidth(proposal, font, pt) > width:
                    lines.append(current)
                    current = word
                else:
                    current = proposal
            lines.append(current)
        for i, s in enumerate(lines):
            self.txt(s, x, y + leading * i, pt, font, color, width)
        end = y + leading * (len(lines) - 1)
        if limit and end > limit + 0.1:
            raise ValueError(f"p{self.n} {string[:36]} at {end} beyond {limit}")
        return end

    def photo(self, src, x, y, w, height, anchor="centre", link=True):
        path = (D / src).resolve()
        self.files.add(path)
        if not path.is_relative_to(ROOT) or not path.is_file():
            raise ValueError(path)
        dest = thumb(path)
        with Image.open(path) as image:
            a, b = image.size
        h = min(height, w * b / a)
        actual = h * a / b
        left = x + (w - actual) * 0.5 if anchor == "centre" else x
        self.c.drawImage(str(dest), left, H - y - h, actual, h, mask="auto")
        if link and path.is_relative_to(D):
            self.href(path.relative_to(D).as_posix(), left, y, actual, h)
        return y + h

    def href(self, url, x, y, w, h):
        if not url.startswith("https://"):
            p = (D / url).resolve()
            if not p.is_file():
                raise ValueError(f"Missing link {url}")
            self.sources.add(p)
            url = SITE + quote(url)
        self.c.linkURL(url, (x, H - y - h, x + w, H - y), relative=0, thickness=0)
        self.links += 1

    def link(self, label, url, x, y, size=9.5, maxwidth=FULL, dark=False):
        color = SKY if dark else SEA
        tw = self.txt(label, x, y, size, BOLD, color, maxwidth)
        self.line(y + 2.5, x, tw, color, 0.5)
        self.href(url, x, y - size, tw, size + 4)

    def start(self, tab, name, title=None, dark=False):
        if self.n:
            self.c.showPage()
        self.n += 1
        self.dark = dark
        self.c.bookmarkPage(f"p{self.n}")
        self.c.addOutlineEntry(name, f"p{self.n}")
        self.box(0, 0, W, H, NIGHT if dark else PAPER)
        accent = SKY if dark else SEA
        secondary = SOFT if dark else SLATE
        self.txt("PULSE", M, 35, 17, HEAVY, accent)
        self.txt(" /   " + tab.upper(), M + 47, 34, 9.6, BOLD, secondary, 353)
        self.txt("30 DEC 2026", W - M, 34, 9.2, BOLD, secondary, 102, True)
        self.line(48, color="#34535A" if dark else RULE)
        if title:
            self.txt(title, M, 96, 41, HEAVY, WHITE if dark else INK, FULL)
        self.line(746, color="#34535A" if dark else RULE)
        self.txt(
            "AI-ASSISTED PRACTICE BUILD     /     DEVELOPMENT RECORD",
            M,
            766,
            8.6,
            BOLD,
            secondary,
        )
        self.txt(f"{self.n:02d}", W - M, 768, 15, HEAVY, accent, 24, True)

    def section(self, x, top, width, title, body, limit, pt=11):
        self.txt(title, x, top, 18.5, HEAVY, INK, width)
        self.para(body, x, top + 20, width, pt, pt * 1.37, limit=limit)

    def tag(self, text, x, baseline, width=FULL):
        self.txt(text.upper(), x, baseline, 9.1, BOLD, SUN, width)

    def caption(self, text, y, x=M, width=FULL, limit=None):
        return self.para(text, x, y, width, 9.2, 12.2, HINT, limit=limit)

    def bottom(self, message, ref=None):
        self.line(666)
        self.tag("Capture next in Unity", M, 686)
        if ref:
            label, path = ref
            w = fonts.stringWidth(label, BOLD, 9.2)
            self.link(label, path, W - M - w, 686, 9.2, 285)
        self.para(message, M, 707, FULL, 10.5, 14.2, limit=736)

    def done(self):
        self.c.save()
        print(
            f"{self.n} pages, {len(self.files)} images, {self.links} links. PDF {PDF.stat().st_size:,} bytes"
        )
