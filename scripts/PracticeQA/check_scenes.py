"""Read Unity text assets without the Editor and check serialized PULSE scene connections.

This is deliberately a structural check of the versioned assets. It cannot prove how the
importer resolves a particular FBX sub-asset or how objects behave at runtime.
"""
from __future__ import annotations

import argparse
import collections
from dataclasses import dataclass
from pathlib import Path
import re
import sys

HERE = Path(__file__).resolve().parents[2]
DEFAULT = HERE / "New Unity Project"
CASES = (
    ("Cafe_Anaphylaxis", "ANAPHYLAXIS", "safety call epinephrine monitor"),
    ("Dining_ObstructedAirways", "OBSTRUCTED AIRWAYS", "safety call backblows thrusts monitor"),
    ("Road_Hemorrhaging", "TRAUMATIC HEMORRHAGING", "safety call pressure tourniquet monitor"),
    ("Workshop_LostLimb", "LOST LIMB", "safety call pressure tourniquet preserve monitor"),
    ("Trail_Frostbite", "FROSTBITE", "safety call shelter protect monitor"),
)
GUID = re.compile(r"\bguid: ([a-f0-9]{32})")
DOC = re.compile(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n", re.M)
REF = re.compile(r"\{fileID: (-?\d+)\}")
NON_OBJECTS = {"0", "9223372036854775807"}


@dataclass(frozen=True)
class Document:
    kind: int
    ident: str
    fields: str

    def attr(self, name: str) -> str:
        match = re.search(r"^  " + re.escape(name) + r": *(.*)$", self.fields, re.M)
        if match is None:
            raise ValueError(f"Component {self.ident} has no serialized field '{name}'")
        return match[1].strip()

    def ref(self, name: str) -> str:
        match = re.match(r"\{fileID: (-?\d+)", self.attr(name))
        if not match or match[1] == "0":
            raise ValueError(f"Missing '{name}' reference on {self.ident}")
        return match[1]

    def items(self, name: str) -> list[str]:
        match = re.search(r"^  " + re.escape(name) + r":\n((?:  - [^\n]*\n)+)", self.fields, re.M)
        return [] if match is None else [line[4:] for line in match[1].splitlines()]


def parse_scene(text: str) -> dict[str, Document]:
    matches = list(DOC.finditer(text))
    docs = {}
    for index, match in enumerate(matches):
        end = matches[index + 1].start() if index + 1 < len(matches) else len(text)
        block = Document(int(match[1]), match[2], text[match.end():end])
        require(block.ident not in docs, f"Repeated local fileID {block.ident}")
        docs[block.ident] = block
    require(bool(docs), "No text scene objects found")
    return docs


def require(ok, message: str) -> None:
    if not ok:
        raise ValueError(message)


def discover_guids(assets: Path) -> dict[str, Path]:
    by_guid = {}
    for meta in sorted(assets.rglob("*.meta")):
        if "PreLobby_Untitled_Backup" in meta.name:
            continue
        match = re.search(r"^guid: ([a-f0-9]{32})$", meta.read_text(encoding="utf-8-sig"), re.M)
        require(match, f"Malformed GUID in {meta.relative_to(assets)}")
        key = match[1]
        require(key not in by_guid, f"Duplicate GUID for {meta} and {by_guid.get(key)}")
        by_guid[key] = meta.with_suffix("")
        require(by_guid[key].exists(), f"Orphaned meta {meta.relative_to(assets)}")
    return by_guid


def check_scenery(docs: dict[str, Document], name: str, groups: list[str]) -> None:
    """Catch silent failures in VenueDesign.Apply, which intentionally falls back on old scenes."""
    nodes = {key: d for key, d in docs.items() if d.kind == 4 and "m_GameObject:" in d.fields}
    names = {key: docs[node.ref("m_GameObject")].attr("m_Name") for key, node in nodes.items()}
    parent = {key: REF.match(node.attr("m_Father"))[1] for key, node in nodes.items()}
    roots = [key for key in nodes if parent[key] == "0"]
    art = [key for key in roots if names[key] == "Location art"]
    require(len(art) == 1, f"{name} missing or duplicate Location art")
    require(any(names[key].startswith("Environment / ") for key in roots), f"{name} missing environment")
    for field, expected in [("m_LocalPosition", "{x: 0, y: 0, z: 0}"), ("m_LocalScale", "{x: 1, y: 1, z: 1}")]:
        require(nodes[art[0]].attr(field) == expected, f"{name} shifted venue reference {field}")
    children = [names[key] for key in nodes if parent[key] == art[0]]
    for group in groups:
        above = art[0]
        for segment in group.split("/"):
            found = [key for key in nodes if parent[key] == above and names[key] == segment]
            require(len(found) == 1, f"{name} missing or duplicate venue anchor {group}")
            above = found[0]
    require("Venue finishes" not in children, f"{name} venue installed twice")
    if name == "Trail_Frostbite":
        # These path markers repeat along the course. The ribbon hooks pick two by location.
        anchors = {names[k]: k for k in nodes if parent[k] == art[0]}
        for label, position in [("Lookout rail post", (3.15, .64, -26.12)),
                                ("Waypost", (-9.7, .59, -14.67)), ("Junction post", (0, .77, -18))]:
            points = [tuple(map(float, re.findall(r"[xyz]: ([0-9.eE+-]+)", node.attr("m_LocalPosition"))))
                      for key, node in nodes.items()
                      if names[key] == label and parent[key] == anchors["South concourse"]]
            require(sum(1 for point in points if len(point) == 3 and
                        all(abs(v - p) < .001 for v, p in zip(point, position))) == 1,
                    f"{name} moved or ambiguous wind mount {label}")
        emitters = {doc.ref("m_GameObject") for doc in docs.values() if doc.kind == 198}
        snow = [node for key, node in nodes.items() if names[key] == "Drifting snow outside shelter" and
                parent[key] == anchors["North Ridge winter refuge"] and node.ref("m_GameObject") in emitters]
        sides = [float(re.search(r"x: ([-0-9.]+)", node.attr("m_LocalPosition"))[1]) for node in snow]
        require(len(sides) == 2 and min(sides) < 0 < max(sides), f"{name} needs east and west snow emitters")


def check_scene(path: Path, guids: dict[str, Path]) -> None:
    text = path.read_text(encoding="utf-8-sig")
    docs = parse_scene(text)
    unresolved = {g for g in GUID.findall(text) if not g.startswith("0000000000000000") and g not in guids}
    require(not unresolved, f"{path.stem} external references unresolved {sorted(unresolved)[:5]}")
    missing = set(REF.findall(text)) - docs.keys() - NON_OBJECTS
    require(not missing, f"{path.stem} dangling local references {sorted(missing)[:5]}")
    if path.stem == "FIRST180_Lobby":
        for i, (_, label, _) in enumerate(CASES):
            exact = f"  m_Name: {i+1:02d} - {label}\n"
            require(text.count(exact) == 1, f"Expected one lobby portal for {label}")
        print(f"PASS {path.stem} • five uniquely named entrances")
        return
    components = collections.defaultdict(list)
    for doc in docs.values():
        if doc.kind != 114 or "  m_Script: " not in doc.fields:
            continue
        guid = GUID.search(doc.attr("m_Script"))
        if guid and guid[1] in guids:
            components[guids[guid[1]].stem].append(doc)
    for name in ["PracticeRoom", "PracticePlayer", "VRInteractionManager", "SpatialPanel", "PracticeAudio", "TreatmentManager"]:
        require(len(components[name]) == 1, f"{path.stem} expected one {name}")
    room = components["PracticeRoom"][0]
    rig = components["VRInteractionManager"][0]
    require(len({rig.ref(key) for key in ("head", "leftHand", "rightHand")}) == 3,
            f"{path.stem} needs three distinct head/hand transforms")
    require(components["PracticePlayer"][0].ref("view") == rig.ref("head"), f"Desktop and XR camera mismatch in {path.stem}")
    if path.stem == "TrainingHub":
        require(room.attr("scenarioId") == "-1" and len(components["LobbyConnections"]) == 1,
                "TrainingHub must connect the authored additive lobby")
        print("PASS TrainingHub • shared camera, controllers and additive lobby connector")
        return
    case_id = int(room.attr("scenarioId"))
    require(0 <= case_id < len(CASES), f"{path.stem} scenario ID outside catalog")
    scene, _, actions = CASES[case_id]
    require(scene == path.stem, f"{path.stem} scene index mismatch")
    if case_id in (0, 1):
        check_scenery(docs, scene, ["Dining architecture and furnishings", "PULSE simulation enclosure", "South concourse"])
    elif case_id == 2:
        check_scenery(docs, scene, ["PULSE simulation enclosure/Road rescue hall", "South concourse"])
    elif case_id == 3:
        check_scenery(docs, scene, ["Fitting benches | vice and hand tools", "Guarded drilling cell | machine isolation",
                                   "PULSE simulation enclosure", "South concourse"])
    elif case_id == 4:
        check_scenery(docs, scene, ["North Ridge winter refuge", "South concourse/Junction post"])
    cfg_guid = GUID.search(room.attr("config"))
    require(cfg_guid and guids[cfg_guid[1]].stem == scene, f"{path.stem} wrong ScriptableObject")
    config = guids[cfg_guid[1]].read_text()
    require(f"  scenarioId: {case_id}\n" in config, f"{scene} incorrect scenario config ID")
    require(len(components["TrainingManager"]) == 1, f"{scene} missing TrainingManager")
    require(any(c.attr("returnToHub") == "1" for c in components["PracticePortal"]), f"{scene} no return portal")
    room.ref("incidentRoot")
    patients = {int(p.attr("patientId")): p for p in components["PracticePatient"]}
    require(len(components["PracticePatient"]) == 3 and set(patients) == {0, 1, 2}, f"{scene} incomplete patient set")
    require(room.items("patients") == ["{fileID: " + patients[j].ident + "}" for j in range(3)],
            f"{scene} patient array must match clinical IDs")
    owners = {p.ref("m_GameObject") for p in patients.values()}
    for name in ("CasePatientAnimation", "PatientManager"):
        require(owners == {c.ref("m_GameObject") for c in components[name]}, f"{scene} {name} attached to wrong object")
    for animator in components["CasePatientAnimation"]:
        require(animator.ref("room") == room.ident, f"{scene} animation has wrong room")
        for field in ("animator", "idle", "onset", "distress"):
            animator.ref(field)
    needed = set(actions.split())
    tools = collections.Counter(t.attr("actionId") for t in components["TreatmentTool"])
    require(all(tools[a] >= 2 for a in needed), f"{scene} missing equipment in one or both station sets")
    # The legacy scenes rely on a runtime built-in font repair. Every label must
    # participate, so a newly moved or duplicated label cannot silently go blank.
    labels = {k: d.ref("m_GameObject") for k, d in docs.items() if d.kind == 102}
    atlases = [d for d in docs.values() if d.kind == 114 and "::First180.Practice.WorldSignAtlas\n" in d.fields]
    require(len(atlases) == 1 and labels, f"{scene} missing sign atlas")
    bound = [REF.match(line)[1] for line in atlases[0].items("signs") if REF.match(line)]
    require(len(bound) == len(labels) and set(bound) == set(labels), f"{scene} incomplete sign binding")
    meshes = {d.ref("m_GameObject") for d in docs.values() if d.kind == 23 and "m_GameObject:" in d.fields}
    require(set(labels.values()) <= meshes, f"{scene} sign has no renderer")
    for index in patients:
        targets = [t for t in components["TreatmentTarget"] if int(t.attr("patientId")) == index]
        accepted = {a for target in targets for a in target.items("actions")}
        require(needed <= accepted, f"{scene} missing targets for {index}: {needed - accepted}")
    print(f"PASS {scene} • 3 patients, {len(components['TreatmentTool'])} tools, "
          f"{len(components['TreatmentTarget'])} target groups, return portal")


def check(project: Path) -> None:
    assets = project / "Assets"
    settings = (project / "ProjectSettings/EditorBuildSettings.asset").read_text()
    scenes = re.findall(r"  - enabled: 1\n    path: (.+)\n    guid: ([a-f0-9]{32})", settings)
    expected = ["TrainingHub", *(case[0] for case in CASES), "FIRST180_Lobby"]
    names = [Path(p).stem for p, _ in scenes]
    require(names[:1] == ["TrainingHub"] and sorted(names) == sorted(expected), f"Unexpected enabled build scenes {names}")
    guids = discover_guids(assets)
    for source, guid in scenes:
        path = project / source
        require(guids.get(guid) == path, f"Build scene {source} GUID mismatch")
        check_scene(path, guids)
    print(f"PASS {len(scenes)} enabled scenes and {len(guids)} distinct asset GUIDs. Serialized checks only.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=DEFAULT)
    try:
        check(parser.parse_args().project.absolute())
    except (OSError, ValueError, KeyError) as error:
        sys.exit(f"FAIL {error}")
