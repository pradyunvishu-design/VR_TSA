"""Compare the team's blank PULSE recording tracker to both reviewed CSVs.

Run against the template in Git, not a copy with live recording statuses.
No spreadsheet application, microphones or external requests are used.
"""

import csv
from decimal import Decimal
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

GUIDE = Path(__file__).resolve().parents[2] / "Design/PracticeDevelopment/Immersive"
TEMPLATE = GUIDE / "AudioList/PULSE-Audio.xlsx"

SOUNDS = ["filename", "priority", "category", "status", "owner", "scenario", "description", "duration_s", "direction", "recording", "trigger", "channels", "loop", "variations", "variant_files", "unity_folder", "visual", "review", "source", "key"]
LINES = ["casting", "filename", "priority", "status", "transcript", "direction", "duration_s", "scenario", "role", "trigger", "recording", "stage", "turn", "partner_key", "unity_folder", "loop", "channels", "variations", "format", "caption_s", "source", "key", "description"]


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def value(name, s):
    if name == "status":
        return "To record"
    if name == "partner_key" and s == "None":
        return ""
    if name == "unity_folder":
        return s.removeprefix("New Unity Project/")
    if name == "variant_files":
        return s.replace(" / ", "\n")
    if name in {"duration_s", "variations", "caption_s"}:
        return Decimal(s)
    return s


def compare(sheet, z, number, columns, path, pinned):
    with (GUIDE / path).open(encoding="utf-8", newline="") as stream:
        rows = list(csv.DictReader(stream))
    by_key = {(r.get("casting", ""), r["filename"]): r for r in rows}
    require(len(rows) == len(by_key), f"Duplicate file in {path}")
    table = ET.fromstring(z.read(f"xl/tables/table{number - 1}.xml"))
    end = len(rows) + 7
    expect = "B7:" + chr(65 + len(columns)) + str(end)
    require(table.find("{*}autoFilter").get("ref") == expect, "Check the filtered area")
    require(
        sheet.find(".//{*}pane").get("topLeftCell") == pinned, "Check frozen headings"
    )
    require(
        sheet.find(".//{*}dataValidation").get("sqref") == f"E8:E{end}",
        "Status list coverage",
    )
    require(len(sheet.findall(".//{*}cfRule")) == 3, "Status colors")
    rel = ET.fromstring(z.read(f"xl/worksheets/_rels/sheet{number}.xml.rels"))
    require(
        any(link.attrib["Target"].endswith("/" + path) for link in rel),
        "Missing source",
    )
    cells = {}
    for c in sheet.findall(".//{*}c"):
        v = c.findtext("{*}v", "")
        require(c.get("t") != "e", c.get("r"))
        cells[c.get("r")] = Decimal(v) if v and c.get("t") == "n" else v
    for i in range(8, end + 1):
        key = ("", cells[f"B{i}"]) if number == 2 else (cells[f"B{i}"], cells[f"C{i}"])
        row = by_key.pop(key)
        for j, column in enumerate(columns):
            pos = chr(66 + j) + str(i)
            require(
                cells.get(pos, "") == value(column, row[column]),
                f"{path} {pos} {column}",
            )
    require(not by_key, "Unlisted recordings")
    return sum(r["priority"] != "Optional" for r in rows)


def main():
    with ZipFile(TEMPLATE) as z:
        require(z.testzip() is None, "Bad XLSX archive")
        require(
            not any(
                n.startswith(("xl/media/", "xl/externalLinks/")) for n in z.namelist()
            ),
            "Unexpected embed",
        )

        def tab(n):
            return ET.fromstring(z.read(f"xl/worksheets/sheet{n}.xml"))

        a = compare(tab(2), z, 2, SOUNDS, "AudioList/Cues.csv", "C8")
        b = compare(tab(3), z, 3, LINES, "DialogueList/Takes.csv", "D8")
        summary = {c.get("r"): c for c in tab(1).findall(".//{*}c")}
        for pos, expected in {
            "C11": a,
            "D11": b,
            "F11": 0,
            "H11": a + b,
            "I32": 3456000,
            "I33": 4608000,
        }.items():
            c = summary[pos]
            require(c.findtext("{*}f") and Decimal(c.findtext("{*}v")) == expected, pos)
    print(
        f"PASS blank tracker, {a} core sound files, {b} dialogue files, filters and source links"
    )


if __name__ == "__main__":
    main()
