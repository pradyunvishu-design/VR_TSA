"""Publish an offline route diagram from the actual portable navigation checks."""
from pathlib import Path
import json
from compile import WORK

ROOT = Path(__file__).resolve().parents[2]
REPORT = ROOT / "Design/PracticeDevelopment/Immersive/Evidence/40-Approach/FloorSurvey.html"
NAMES = ["Switchback Coffee", "Relay Hall", "Parcel Exchange", "Fabrication Workshop", "North Ridge"]


def make():
    source = WORK / "logic/PulseLogic.floors.json"
    records = json.loads(source.with_suffix(".routes.json").read_text())
    floors = json.loads(source.read_text())
    assert len(records) == 40 and len(floors) == 5
    for i, floor in enumerate(floors):
        floor["title"] = NAMES[i]
        floor["tests"] = records[8*i:8*i+8]
        for test in floor["tests"]:
            assert test["name"] == floor["name"]
            assert len(test["routes"]) == 12
            assert sum(x["ok"] for x in test["routes"]) == test["access"]
        floor["items"] = [[item["label"].split("/")[-1], *item["rect"]] for item in floor["items"]]
    template = Path(__file__).with_name("routes.html").read_text()
    data = json.dumps(floors, ensure_ascii=False, separators=(",", ":")).replace("<", r"\u003c")
    assert template.count("__FLOOR_DATA__") == 1
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(template.replace("__FLOOR_DATA__", data), encoding="utf-8")
    print(f"PASS {len(records)} marks, {sum(x['access'] for x in records)} measured routes in {REPORT.name}")


if __name__ == "__main__":
    make()
