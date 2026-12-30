"""Read-only spatial checks against the shipped FBX meshes and Unity YAML. No audio is loaded."""
import argparse
from dataclasses import dataclass
from pathlib import Path
import re
import sys

import bpy
from mathutils.bvhtree import BVHTree
import numpy as np
from scipy.ndimage import label

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(SCRIPTS / package) for package in ("GalleryArt", "ExhibitArt", "Places", "PracticeQA")]
from survey import ASSETS, HUB, Survey, barrier, vec
from stations import STATIONS
from baker import tracer
from check_places import patient_marks
from check_scenes import CASES, check_scenery, parse_scene
from scene_layout import survey as room_layout

ATLAS = ASSETS / "Scripts/Acoustics/SoundSpots.cs"
BANKS = ("Hub", "Cafe", "Dining", "Parcel", "Workshop", "Trail")
LOOPS = {"vent_soft", "unit_idle", "window_road", "queue_hush", "belt_motor", "fan_blades",
         "ropeway_roll", "pine_sway", "stove_ember"}
DETAILS = {"book_leaf", "boiler_tick", "timber_flex", "snow_sift"}
STEP = .25
EAR_HEIGHTS = (1.12, 1.6, 1.85)


@dataclass(frozen=True)
class Spot:
    source: str
    clip: str
    position: np.ndarray
    radius: float
    volume: float
    stop: bool


def read_atlas():
    text = ATLAS.read_text()
    assert "const int Gallery = -1;" in text and "Array.Empty<SoundSpot>()" in text
    spots = {}
    for i, bank in enumerate(BANKS, start=-1):
        key = "Gallery" if i < 0 else str(i)
        assert f"case {key}: return {bank};" in text
        data = text.split(f"SoundSpot[] {bank} =", 1)[1].split("};", 1)[0]
        found = re.findall(r'(Bed|Detail)\("([^"]+)", "([a-z_]+)", ([^)]+)\)', data)
        assert len(found) == data.count("Bed(") + data.count("Detail(")
        assert 3 <= len(found) <= 6 and (i != 4 or len(found) == 6)
        group = []
        for kind, source, clip, values in found:
            fields = [v.strip() for v in values.split(",")]
            x, y, z, radius, volume = (float(v.removesuffix("f")) for v in fields[:5])
            assert .5 < radius <= 24 and 0 < volume <= .10
            if kind == "Bed":
                assert clip in LOOPS and fields[5:] in ([], ["true"])
                stop = fields[5:] == ["true"]
                assert stop == (clip == "queue_hush")
            else:
                assert clip in DETAILS
                low, high = (float(v.removesuffix("f")) for v in fields[5:])
                assert 8 <= low < high <= 35
                stop = True
            group.append(Spot(source, clip, vec((x, y, z)), radius, volume, stop))
        assert len(set(s.source for s in group)) == len(group)
        spots[i] = group
    clips = {s.clip for group in spots.values() for s in group}
    assert clips == LOOPS | DETAILS
    # Reserve room-specific cues even if the case or separator changes.
    cues = set()
    for script in (ASSETS / "Scenarios").rglob("*.cs"):
        cues.update(re.findall(r'"((?:cafe|dining|parcel|workshop|trail)[._][a-z_.]+)"', script.read_text().lower()))
    assert cues and not {c.replace(".", "_").split("_", 1)[1] for c in cues} & clips
    print(f"{sum(map(len, spots.values()))} anchors, {len(clips)} IDs, {len(cues)} independent activity cues")
    return spots


def site(i):
    path = HUB if i < 0 else HUB.parent / (CASES[i][0] + ".unity")
    text = path.read_text()
    assigned = re.findall(r"::First180\.Practice\.PracticeRoom\n  scenarioId: (-?\d+)", text)
    assert assigned == [str(i)]
    if i < 0:
        survey = Survey()
        assert any(p.name == "Invisible navigation floor" for p in survey.hub)
        bodies = survey.solids + survey.triggers
        for station in STATIONS:
            for center, size in station.solids:
                bodies.append(barrier(station.name, station.world(center), size[0], size[2], station.yaw))
        return bodies, survey.player.center[[0, 2]]
    check_scenery(parse_scene(text), path.stem, ["South concourse"])
    layout = room_layout(path)
    bodies = []
    for item in layout["items"]:
        x, z, w, d, cos, sin = item["rect"]
        yaw = -np.degrees(np.arctan2(sin, cos))
        bodies.append(barrier(item["label"], (x, 0, z), 2*w, 2*d, yaw))
    # Include literal supplementary furniture blockers such as the stove rail, map
    # and drinks kiosk. The mesh sweep below also covers furniture placed in loops.
    additions = (ASSETS / "Scripts/Places/VenueSeats.cs").read_text().split("void Solid(", 1)[1]
    section = re.split(r"\n            if \(id == \d\)\n", additions)[i + 1]
    for name, fields in re.findall(r'Solid\("([^"]+)", ([\d., f-]+)\);', section):
        x, z, w, _, d, *yaw = [float(n.strip().removesuffix("f")) for n in fields.split(",")]
        bodies.append(barrier(name, (x, 0, z), w, d, *yaw))
    return bodies, layout["spawn"]


def models(i):
    if i < 0:
        yield "GalleryArt/Gallery", None
        for station in STATIONS:
            yield "ExhibitArt/" + station.name, station
    else:
        art = (ASSETS / "Scripts/Places/VenueDesign.cs").read_text()
        names = re.findall(r'\("(\w+)", [-.\d]+f, [-.\d]+f, [-.\d]+f, new Color\(', art)
        assert len(names) == 5
        yield "Places/" + names[i], None


def geometry(i):
    groups = {}
    for path, station in models(i):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(ASSETS / "Resources" / (path + ".fbx")))
        objects = bpy.data.objects
        # Recover the same metre basis used by the Unity model alignment code.
        origin = vec(objects["Survey Origin"].matrix_world.translation)
        basis = vec([vec(objects["Survey " + k].matrix_world.translation) - origin for k in ("East", "Sky", "North")])
        assert np.allclose(basis @ basis.T, np.eye(3), atol=1e-5)
        for obj in objects:
            if obj.type != "MESH":
                continue
            mesh = obj.data
            vertices = np.empty((len(mesh.vertices), 3), np.float32)
            tri = np.empty((len(mesh.loop_triangles), 3), np.int32)
            mesh.vertices.foreach_get("co", vertices.ravel())
            mesh.loop_triangles.foreach_get("vertices", tri.ravel())
            transform = vec(obj.matrix_world)
            vertices = (vertices @ transform[:3, :3].T + transform[:3, 3] - origin) @ basis.T
            if station:
                vertices = station.world(vertices)
            assert obj.name not in groups
            groups[obj.name] = (vertices, tri)
    return groups


def survey_error(groups, spots):
    errors = []
    for spot in spots:
        mesh = spot.source.split(" / ")[0]
        vertices, triangles = groups[mesh]
        tree = BVHTree.FromPolygons(vertices.tolist(), triangles.tolist(), all_triangles=True)
        error = tree.find_nearest(spot.position)[3]
        assert error < .01, (spot.source, error)
        errors.append(error)
    return max(errors)


def walkable(i, groups, bodies, spawn):
    # Conservative connected walk samples for estimating audibility at a range of ear heights.
    xs = np.arange(-14, 14.01, STEP) if i < 0 else np.arange(-9.5, 9.51, STEP)
    zs = np.arange(-9, 17.01, STEP) if i < 0 else np.arange(-25.75, 8.51, STEP)
    feet = vec([(x, 0, z) for z in zs for x in xs])
    x, _, z = feet.T
    if i == 4:
        deck = (abs(x+5) < 2.57) & (abs(z-4.021) < 2.95)
        feet[deck, 1] = .20
    free = (x*x + (z-4)**2 < 13.3**2) if i < 0 else np.ones(len(feet), bool)
    for obstacle in bodies:
        free &= obstacle.gap(feet) > .25
    world = tracer(np.concatenate([verts[tri] for verts, tri in groups.values()]))
    offsets = [(0, .079, 0)] + [(.24*np.cos(a), .079, .24*np.sin(a))
                                for a in np.linspace(0, 2*np.pi, 12, endpoint=False)]
    origins = (feet[:, None] + vec(offsets)).reshape(-1, 3)
    if i == 4:
        # The 20 cm lip is a step. Rays at the front of a foot disc can be above
        # the deck one grid cell before its centre, which must not seal the doorway.
        over_deck = (abs(origins[:, 0]+5) < 2.60) & (abs(origins[:, 2]-4.021) < 3.01)
        origins[over_deck, 1] = .279
    ray = np.zeros_like(origins)
    ray[:, 1] = 1
    nearest = world.run(origins, ray, query="DISTANCE").reshape(len(feet), -1)
    free &= (nearest > 1.70).all(axis=1)
    zones = label(free.reshape(len(zs), len(xs)))[0].ravel()
    entrance = zones[((x - spawn[0])**2 + (z - spawn[1])**2).argmin()]
    assert entrance, "No clear route at the serialized player spawn"
    reachable = feet[zones == entrance]
    if i == 4:
        assert ((reachable[:, 0] == -5) & (reachable[:, 2] == 4)).any()
    return reachable


def coverage(points, spots):
    distance = np.linalg.norm(points[:, None] - vec([s.position for s in spots]), axis=2)
    return distance / vec([s.radius for s in spots])


def check(i, group, verbose):
    bodies, spawn = site(i)
    groups = geometry(i)
    gap = survey_error(groups, group)
    feet = walkable(i, groups, bodies, spawn)
    rows = [coverage(feet + vec((0, h, 0)), group) for h in EAR_HEIGHTS]
    ratios = np.vstack(rows)
    active = ratios < 1
    counts = active.sum(axis=1)
    quiet = 100 * (counts == 0).mean()
    nearest = np.max([row.min(axis=0) for row in rows], axis=0)
    print(f"{BANKS[i+1]:10} {len(feet):5} connected cells   max gap {1000*gap:.2f} mm"
          f"   quiet {quiet:.1f}%   peak overlap {counts.max()}")
    for k, spot in enumerate(group):
        if verbose:
            best = rows[1][:, k].argmin()
            point = feet[best]
            print(f"  {spot.source:52} at {point[0]:6.2f}, {point[2]:6.2f}   "
                  f"nearest {rows[1][best, k]*spot.radius:5.2f} / {spot.radius:.2f} m")
        assert nearest[k] < .8, (spot.source, nearest[k])
        for m in range(k):
            if group[m].clip == spot.clip:
                assert not (active[:, k] & active[:, m]).any(), "Overlapping reuse of one source clip"
    assert quiet > 40 and counts.max() <= 2
    if i == 4:
        # A walk from the hearth to the cable overlook crosses the porch, then
        # returns to ordinary room tone on the open path before the last bend.
        points = vec([(-5, 1.8, 4.11), (-4, 1.6, .75), (0, 1.6, -12), (0, 1.6, -25)])
        heard = [{s.clip for s, d in zip(group, row) if d < 1} for row in coverage(points, group)]
        assert heard == [{"stove_ember"}, {"timber_flex"}, set(), {"ropeway_roll"}], heard
    if i >= 0:
        persistent = [spot for spot in group if not spot.stop]
        marks = vec(patient_marks(i))
        care = np.minimum.reduce([coverage(marks + vec((0, h, 0)), persistent) for h in EAR_HEIGHTS])
        assert ((care < 1).sum(axis=1) <= 1).all()
        quiet_marks = (care >= 1).all(axis=1).sum()
        assert quiet_marks >= 6
        if verbose:
            print(f"  {quiet_marks} of {len(marks)} care marks outside all continuing sources")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--details", action="store_true")
    args = cli.parse_args()
    for index, entries in read_atlas().items():
        check(index, entries, args.details)
