"""Inspect scene ownership and exercise the real, pure C# landing policy without Unity.

Use python3 -B scripts/InputReview/check.py at the repository root. Reuses the
installed .NET SDK and the existing PracticeQA scene reader. No project import.
"""
from __future__ import annotations

from collections import Counter
from functools import lru_cache
import json
import math
from pathlib import Path
import re
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
import compile as qa
from check_scenes import CASES, DEFAULT, REF, parse_scene, require
from scene_layout import add, matrix_product, mul, trs, vector

SCRIPTS = DEFAULT / "Assets/Practice/Scripts"
POLICY = SCRIPTS / "InputReview/LandingPolicy.cs"
SEAM = -10.
NORTH = "Floor"
SOUTH = "Concourse floor"
SNOW = "Packed snow walking surface"
DECK = "Shelter deck"
BACKING = "Invisible navigation floor"
INNER = "Inset Floor"
OUTER = "Gallery Floor"
RADIUS = .25


def read(path):
    return path.read_text(encoding="utf-8-sig")


class Scene:
    def __init__(self, path):
        self.name = path.stem
        self.docs = parse_scene(read(path))
        self.transforms = {d.ref("m_GameObject"): d for d in self.docs.values()
                           if d.kind == 4 and "m_GameObject:" in d.fields}

    @lru_cache(maxsize=None)
    def world(self, go):
        t = self.transforms[go]
        matrix, point = trs(t)
        obj = self.docs[go]
        active = obj.attr("m_IsActive") == "1"
        parent = REF.match(t.attr("m_Father"))[1]
        if parent == "0":
            return matrix, point, active
        m, p, visible = self.world(self.docs[parent].ref("m_GameObject"))
        return matrix_product(m, matrix), add(p, mul(m, point)), active and visible

    def components(self, kind, script=None):
        guid = re.search(r"^guid: (\w+)", read(SCRIPTS / (script + ".cs.meta")), re.M)[1] if script else None
        for d in self.docs.values():
            if d.kind != kind or "m_GameObject:" not in d.fields or d.attr("m_Enabled") != "1":
                continue
            if guid and guid not in d.attr("m_Script"):
                continue
            if self.world(d.ref("m_GameObject"))[2]:
                yield d

    def ownership(self, index):
        if index is None:
            require(not list(self.components(114, "VRInteractionManager")) and
                    not list(self.components(114, "PracticePlayer")), "Artwork contains another rig")
            require(len(list(self.components(20))) == 1, "Review the gallery preview camera")
            return
        room, = self.components(114, "PracticeRoom")
        head, = self.components(20)
        ear, = self.components(81)
        xr, = self.components(114, "VRInteractionManager")
        desktop, = self.components(114, "PracticePlayer")
        cc, = self.components(143)
        panel, = self.components(114, "SpatialPanel")
        go = cc.ref("m_GameObject")
        require(int(room.attr("scenarioId")) == index and room.ref("m_GameObject") == panel.ref("m_GameObject"),
                self.name + " room and 3D control panel")
        require(go == xr.ref("m_GameObject") == desktop.ref("m_GameObject") and
                head.ident == xr.ref("head") == desktop.ref("view") and
                head.ref("m_GameObject") == ear.ref("m_GameObject") and head.attr("m_TargetEye") == "3",
                self.name + " shared desktop/XR rig, stereo camera and listener")
        require(float(cc.attr("m_Radius")) == RADIUS, self.name + " player radius changed")
        for field, side in (("leftHand", "left"), ("rightHand", "right")):
            hand = self.docs[xr.ref(field)]
            require(hand.ref("m_Father") == self.transforms[go].ident and
                    side in self.docs[hand.ref("m_GameObject")].attr("m_Name").lower(),
                    self.name + " controller identity")
        spawn = self.world(go)[1]
        require(math.isclose(self.world(head.ref("m_GameObject"))[1][1] - spawn[1], 1.65),
                self.name + " desktop eye offset")
        if index == -1:
            require(len(list(self.components(114, "LobbyConnections"))) == 1, "Missing gallery loader")
        return spawn

    def low_tops(self):
        # Top of the transformed local bounds. LobbyConnections replaces the
        # four flattened primitive capsules with matching cylinder meshes.
        for kind in (65, 135, 136):
            for d in self.components(kind):
                if d.attr("m_IsTrigger") == "1":
                    continue
                go = d.ref("m_GameObject")
                matrix, p, _ = self.world(go)
                center = add(mul(matrix, vector(d.attr("m_Center"))), p)
                if kind == 65:
                    dims = vector(d.attr("m_Size"))
                else:
                    dims = [2 * float(d.attr("m_Radius"))] * 3
                    if kind == 136:
                        dims[int(d.attr("m_Direction"))] = float(d.attr("m_Height"))
                r = [sum(abs(row[j]) * dims[j] / 2 for j in range(3)) for row in matrix]
                if -.10 <= center[1] + r[1] < .5:
                    yield self.docs[go].attr("m_Name"), center, r

    def pause_repro(self):
        """Locate the repeatable wall conflict for the original +24°, 1.85 m panel.

        This is a sentinel for in-headset regression checks. It deliberately uses
        the pre-change panel geometry even after input/overlay implementation changes.
        """
        index = -25.2
        boundaries = []
        for d in self.components(65):
            if d.attr("m_IsTrigger") == "1":
                continue
            go = d.ref("m_GameObject")
            m, p, _ = self.world(go)
            x, y, z = add(p, mul(m, vector(d.attr("m_Center"))))
            dims = vector(d.attr("m_Size"))
            w, h, depth = [sum(abs(row[j]) * dims[j] / 2 for j in range(3)) for row in m]
            if y+h < .2 or y-h > 1.9:
                continue
            require(abs(x) >= w+.4 or abs(z-index) >= depth+.4, self.name + " repro position moved")
            if self.docs[go].attr("m_Name") in ("Entry", "Trail boundary") and w > 8 and z < -25:
                boundaries.append(z+depth)
        z_wall, = boundaries
        angle = math.radians(24)
        nearest = index - (1.85-.03)*math.cos(angle) + .68*math.sin(angle)
        require(nearest < z_wall < index, self.name + " legacy sightline changed, review the probe")
        return z_wall - nearest


def marks():
    text = read(SCRIPTS / "PracticeRoom.Patients.cs")
    north = [re.findall(r"new\(([-+.\d]+)f?,\s*([-+.\d]+)f?\)", row)
             for row in text.splitlines() if row.lstrip().startswith("{ new(")]
    south = re.findall(r"new Vector3\(([-+.\d]+)f?,\s*0f?,\s*([-+.\d]+)f?\)", text)
    require(len(north) == 5 and all(len(row) == 6 for row in north) and len(south) == 2,
            "Check authored station positions")
    return [[(float(x), float(z)) for x, z in row + south] for row in north]


def probes():
    build = read(DEFAULT / "ProjectSettings/EditorBuildSettings.asset")
    names = ["TrainingHub", *(c[0] for c in CASES), "FIRST180_Lobby"]
    paths = [DEFAULT / path for path in re.findall(r"enabled: 1\s+path: (.+?\.unity)", build)]
    require([path.stem for path in paths[:7]] == names, "Recheck scene launch order")
    scenes = [Scene(path) for path in paths[:7]]
    hub, *rooms, gallery = scenes
    cases, labels = [], Counter()

    def probe(i, name, x, y, z, expected, label):
        cases.append("\t".join(map(str, (i, name, x, y, z, int(expected), label))))
        labels[label] += 1

    def floors(scene, i, expected):
        found = {}
        for name, p, r in scene.low_tops():
            if name in expected:
                require(name not in found, scene.name + " ambiguous floor " + name)
                found[name] = (p[0], p[1] + r[1], p[2], r[0], r[2])
            else:
                probe(i, name, p[0], p[1]+r[1], p[2], False, "low non-floor candidate")
        require(set(found) == expected, scene.name + " has unrecognized floor geometry")
        return found

    spawn = hub.ownership(-1)
    gallery.ownership(None)
    lobby = {**floors(hub, -1, {BACKING}), **floors(gallery, -1, {INNER, OUTER})}
    for name, (_, y, _, _, _) in lobby.items():
        probe(-1, name, spawn[0], y, spawn[2], True, "spawn")
        for x, z in ((0., 3.75), (2.9, 3.75), (14.5, 4.), (0., -13.), (14., 14.)):
            probe(-1, name, x, y, z, False, "gallery exclusion")
    # Actual bay transforms in the additive artwork. Sample each approach
    # 1.8 m inward from the window and the centre of its entrance trigger.
    for j, (_, title, _) in enumerate(CASES):
        slot, = [key for key in gallery.transforms if gallery.docs[key].attr("m_Name") == f"{j+1:02} - {title}"]
        matrix, origin, active = gallery.world(slot)
        require(active, title + " hidden")
        for depth in (-1.8, -.8):
            x, _, z = add(origin, mul(matrix, (0., 0., depth)))
            probe(-1, INNER, x, lobby[INNER][1], z, True, "gallery entrance")
    for step in range(32):
        a = math.tau * step / 32
        for name, radius in ((OUTER, 13.1), (INNER, 12.4)):
            probe(-1, name, radius * math.sin(a), lobby[name][1], 4+radius * math.cos(a), True, "gallery ring")
    overhang = [scene.pause_repro() for scene in rooms]
    print(f"Original +24 degree pause-panel repro, nearest edge {min(overhang):.2f} to "
          f"{max(overhang):.2f} m behind south boundaries. Verify current UI on-device.")
    for i, (scene, sites) in enumerate(zip(rooms, marks())):
        spawn = scene.ownership(i)
        south = SNOW if i == 4 else SOUTH
        f = floors(scene, i, {NORTH, SNOW, DECK} if i == 4 else {NORTH, SOUTH})
        portal, = scene.components(114, "PracticePortal")
        require(portal.attr("returnToHub") == "1", scene.name + " return portal")
        destination = scene.world(portal.ref("m_GameObject"))[1]
        probe(i, south, spawn[0], f[south][1], spawn[2], True, "spawn")
        probe(i, NORTH, destination[0] - 1.2, f[NORTH][1], destination[2], True, "return approach")
        for name in (NORTH, south):
            x, y, z, w, d = f[name]
            edge = z - d if name == NORTH else z + d
            require(abs(edge-SEAM) < .001, scene.name + " unconnected floor edges")
            for along in range(-19, 20):
                for inset in (0, .01, .23):
                    probe(i, name, along/2, y, edge + (inset if name == NORTH else -inset), True, "floor seam")
            for sign in (-1, 1):
                for offset, allowed in ((.26, True), (.24, False)):
                    probe(i, name, x+sign*(w-offset), y, z, allowed, "outside edge")
                    probe(i, name, x, y, z+(1 if name == NORTH else -1)*(d-offset), allowed, "outside edge")
            probe(i, name, x, y+.15, z, False, "raised copy")
            probe(i, name, x, y, -18 if name == NORTH else 2, False, "wrong floor half")
        probe(i, SOUTH if i == 4 else SNOW, 0, 0, -15, False, "wrong room")
        if i != 4:
            probe(i, DECK, -5., .2, 4.02, False, "wrong room")
        else:
            x, y, z, w, d = f[DECK]
            probe(i, DECK, x, y, z, True, "deck centre")
            for sign in (-1, 1):
                for offset, allowed in ((.26, True), (.24, False)):
                    probe(i, DECK, x+sign*(w-offset), y, z, allowed, "deck edge")
                    probe(i, DECK, x, y, z+sign*(d-offset), allowed, "deck edge")
        for site in sites:
            for step in range(12):
                x = site[0] + .8 * math.cos(math.tau * step / 12)
                z = site[1] + .8 * math.sin(math.tau * step / 12)
                name = NORTH if z >= SEAM else south
                probe(i, name, x, f[name][1], z, True, "patient approach")
    print("PASS shared camera, listener, desktop, XR, hands and panel in six playable scenes plus additive artwork")
    print("Generated probes from the seven scenes:", dict(sorted(labels.items())))
    return "\n".join(cases) + "\n"

def controls():
    source = SCRIPTS / "PracticeInput.cs"
    players = {
        "Mac": ["UNITY_STANDALONE_OSX", "UNITY_STANDALONE", "ENABLE_LEGACY_INPUT_MANAGER"],
        "Windows": ["UNITY_STANDALONE_WIN", "UNITY_STANDALONE", "ENABLE_LEGACY_INPUT_MANAGER"],
        "Android": ["UNITY_ANDROID"],
    }
    for name, defines in players.items():
        qa.compile_cs(qa.WORK / f"Input{name}.dll", [source], qa.references(False), ["ENABLE_INPUT_SYSTEM", *defines])
    number = json.loads(read(DEFAULT / "Packages/packages-lock.json"))["dependencies"]["com.unity.xr.openxr"]["version"]
    profiles = qa.CACHE / ("com.unity.xr.openxr@" + number) / "Runtime/Features/Interactions"
    if not profiles.exists():
        print("SKIP pinned Touch action names, no offline package cache")
        return
    usages = {"PrimaryButton", "SecondaryButton", "MenuButton", "Primary2DAxis", "Primary2DAxisClick",
              "GripButton", "TriggerButton", "Pointer", "Device", "Haptic"}
    for device in ("OculusTouch", "MetaQuestTouchPlus", "MetaQuestTouchPro"):
        text = read(profiles / (device + "ControllerProfile.cs"))
        registered = set(re.findall(r'"(\w+)"', "\n".join(
            re.findall(r"usages\s*=\s*new List<string>\(\)\s*\{([^}]+)\}", text))))
        require(usages <= registered, f"{device} missing common OpenXR usages {usages - registered}")
    print(f"PASS {len(usages)} common usage names for Touch, Touch Plus and Touch Pro in OpenXR {number}")


def run():
    data = probes()
    with tempfile.TemporaryDirectory(prefix="pulse-input-") as work:
        qa.WORK = Path(work)
        controls()
        qa.compile_cs(qa.WORK / "LandingPolicy.dll", [POLICY], qa.references(False), [])
        references = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        exe = qa.WORK / "LandingChecks.dll"
        qa.compile_cs(exe, [POLICY, HERE / "LandingChecks.cs"], references, [], executable=True)
        exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
            "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
        subprocess.run([str(qa.DOTNET), str(exe)], input=data, text=True, check=True, cwd=work, env=qa.environment())


if __name__ == "__main__":
    run()
