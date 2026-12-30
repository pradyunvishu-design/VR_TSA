"""Read PULSE's retained serialized scenery at rest, after VenueDesign.Apply."""
from __future__ import annotations
from dataclasses import dataclass
from functools import cache
from pathlib import Path
import re
import sys
from collections import Counter

import numpy as np
import yaml
from scipy.spatial.transform import Rotation

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path[:0] = [str(HERE.parent/d) for d in ("WindowArt", "Places", "PracticeQA")]
from check_scenes import CASES, parse_scene

TMP = ROOT / "tmp/venue-review"
ASSETS = ROOT / "New Unity Project/Assets/Practice"
DESIGN = (ASSETS/"Scripts/Places/VenueDesign.cs").read_text()
MODELS = ("Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge")
CONST = dict(re.findall(r'const string (\w+) = "([^"]+)";', DESIGN))


@cache
def guids():
    out = {}
    for file in ASSETS.parent.rglob("*.meta"):
        found = re.search(rb"^guid: ([0-9a-f]{32})\s*$", file.read_bytes(), re.M)
        if found:
            out[found[1].decode()] = file.with_suffix("")
    return out


def xyz(v):
    return np.array([v[k] for k in "xyz"])


def model_matrix(transform):
    m = np.eye(4)
    rotation = transform["m_LocalRotation"]
    rot = Rotation.from_quat([rotation[k] for k in "xyzw"])
    m[:3, :3] = rot.as_matrix() * xyz(transform["m_LocalScale"])
    m[:3, 3] = xyz(transform["m_LocalPosition"])
    return m


def clad(index):
    aliases = {k: CONST[v] for k, v in (("bay", "Bay"), ("hall", "Dining"), ("refuge", "Refuge"),
        ("south", "Concourse"), ("art.Find(Fitting)", "Fitting"), ("art.Find(Drilling)", "Drilling"))}
    table = {}
    calls = re.compile(r"Clad\(([^,]*),([^;]+?)\);")
    body = DESIGN.split("static void " + MODELS[index]+"(")[1].split("\n        }")[0]
    for source, common in ((DESIGN.split("var profile = Profiles[id]")[1].split("var finishes =")[0], True),
                           (body, False)):
        for label, fields in calls.findall(source):
            names = re.findall(r'"([^"]+)"', fields)
            if common and names == ["Observation station"] and index not in (2, 3):
                continue
            parents = ["West long table", "East cross table"] if label == "cluster" else [aliases.get(label, label)]
            for p in parents:
                table.setdefault(p, set()).update(names)
    assert "Floor" in table["shell"] and "Concourse floor" in table[CONST["Concourse"]]
    return table


@dataclass
class Object:
    id: str
    path: tuple
    mat: np.ndarray
    data: dict
    active: bool
    clad: bool

    @property
    def name(self):
        return self.path[-1]

    @property
    def geo(self):
        return self.data.get(33, {}).get("m_Mesh", {})

    @property
    def material(self):
        found = self.data.get(23, {}).get("m_Materials", [])
        return [guids().get(m.get("guid")) for m in found]

    @property
    def center(self):
        return self.mat[:3, 3]

    @property
    def drawable(self):
        return self.active and not self.clad and self.data.get(23, {}).get("m_Enabled")


class Scene:
    def __init__(self, index):
        self.index = index
        self.name = MODELS[index]
        self.file = ASSETS/"Scenes"/(CASES[index][0]+".unity")
        raw = parse_scene(self.file.read_text())
        self.docs = {}
        self.objects = {}
        drops = clad(index)
        transform = {}
        for key, doc in raw.items():
            if doc.kind not in (1, 4, 23, 33, 65, 102, 1001):
                continue
            entry = next(iter(yaml.load(doc.fields, Loader=yaml.CSafeLoader).values()))
            self.docs[int(key)] = (doc.kind, entry)
            if doc.kind == 4 and "m_GameObject" in entry:
                transform[entry["m_GameObject"]["fileID"]] = int(key)
        def make(ident):
            if ident in self.objects:
                return self.objects[ident]
            _, tr = self.docs[ident]
            go = self.docs[tr["m_GameObject"]["fileID"]][1]
            name = go["m_Name"]
            matrix = model_matrix(tr)
            path = (name,)
            active = bool(go["m_IsActive"])
            hidden = False
            ancestor = tr["m_Father"]["fileID"]
            if ancestor:
                parent = make(ancestor)
                path = parent.path + path
                active &= parent.active
                parent_name = "shell" if parent.name.startswith("Environment /") else (
                              "art" if parent.name == "Location art" else parent.name)
                hidden = parent.clad or name in drops.get(parent_name, set())
                if index == 3 and name == "metal_tool_chest" and parent.name == CONST["Concourse"] and matrix[2,3] < -25:
                    matrix[:3,:3] = np.diag([-1.,1.,-1.]) * xyz(tr["m_LocalScale"])
                if index in (2, 3) and name == "Suspension":
                    x = (parent.mat @ matrix)[0, 3]
                    length = (6.82 if index == 2 else 6.607-.157*abs(x)) - 3.24
                    matrix[1,3] = .28 + length*.5
                    matrix[:3,:3] = matrix[:3,:3] / xyz(tr["m_LocalScale"]) * [.028, length, .028]
                matrix = parent.mat @ matrix
            data = {kind: values for comp in go["m_Component"]
                    for kind, values in [self.docs.get(comp["component"]["fileID"], (None, None))] if kind}
            obj = Object(ident, path, matrix, data, active, hidden)
            self.objects[ident] = obj
            return obj
        for docid in transform.values():
            make(docid)
        self.instances = [x for code, x in self.docs.values() if code == 1001]
        self.live = [o for o in self.objects.values() if o.drawable and
                     o.path[0].startswith(("Environment /", "Location art", "Interactive response equipment"))]

    def find(self, suffix):
        path = tuple(suffix.split("/"))
        (obj,) = [x for x in self.objects.values() if x.path[-len(path):] == path]
        return obj


if __name__ == "__main__":
    for index in range(len(CASES)):
        s = Scene(index)
        print(s.name, "drawing", len(s.live), "hidden", sum(bool(o.clad and 23 in o.data) for o in s.objects.values()))
        print("prefab", Counter(guids()[o["m_SourcePrefab"]["guid"]].name for o in s.instances))
        print("live", Counter(o.name for o in s.live))
        print("mesh", Counter((o.geo.get("fileID"),guids().get(o.geo.get("guid")).name if guids().get(o.geo.get("guid")) else "") for o in s.live))
        print("materials",Counter(p.name if p else "<default>" for o in s.live for p in o.material))
