"""Check the actual menu, food and dial against the reimported overheads and props."""
from pathlib import Path
import re
import sys
import numpy as np

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "ShowcaseLens"))
import paths_cast
from sets import location, read_fbx
from geometry import rotation
from mathutils.bvhtree import BVHTree


def surface(tri):
    vertices = tri.reshape(-1, 3)
    return BVHTree.FromPolygons(vertices, np.arange(len(vertices)).reshape(-1, 3), all_triangles=True)


def measure(work):
    paths_cast.WORK = work
    folder = paths_cast.ASSETS / "Scenarios/Dining"
    source = (folder / "DiningActivity.cs").read_text()
    fixed = {name: np.array([float(v.strip().rstrip("f")) for v in xyz.split(",")])
             for name, xyz in re.findall(r'Focus\("(.+?)", new Vector3\((.+?)\)\)', source)}
    art = read_fbx(folder / "Resources/RelayLunchService.fbx")
    pieces = [p for p in location(1) if p.mode in ("lit", "kit", "venue", "glass")]
    # The integrated location model contains the two queues and both passes.
    # Add the west-table props when the usual seat-15 diner is present.
    seat = [-3.704, .76, 3.05]
    assert "new Vector3(-3.704f, .76f, 3.05f)" in source
    for name, height, yaw, scale in (("Enamel tray", 0, 90, .69), ("Market roll", .02, 83, 1)):
        frame = np.eye(4)
        frame[:3, :3] = rotation(yaw) * scale
        frame[:3, 3] = np.array(seat) + [0, height, 0]
        pieces.append(art[name].place(frame))
    tri = np.concatenate([p.data[:, :, :3] for p in pieces])
    edges = np.cumsum([len(p.data) for p in pieces])
    scene = surface(tri)
    west = ((tri.max(1) >= [-4.99, .20, 2.33]) & (tri.min(1) <= [-3.25, 1.42, 3.88])).all(1)
    names = np.array([p.label for p in pieces])
    labels = names[np.searchsorted(edges, np.flatnonzero(west), side="right")]
    np.savez(work / "table.npz", tri=tri[west], labels=labels)
    clock, = [p.bounds for p in pieces if p.label == "Southbound station clock"]
    pivot = np.array([clock[:, 0].mean(), clock[0, 1] + np.ptp(clock[:, 0]) / 2, clock[0, 2]])
    assert np.allclose(pivot, (3.8, 3.219, -2.429), atol=.002)
    assert "box.min.y + box.extents.x" in source
    heights = np.linspace(1.30, 1.77, 6)
    n = 0
    for x, z, target, expected, levels in (
        (-.85, 5.60, fixed["Hot menu"], "Relay north stalls", np.linspace(1.05, 1.60, 6)),
        (-6.38, -23.05, fixed["Grill cartons"], "Garden grill south entrance", heights),
        (.85, 4.08, fixed["Salad pan"], "Relay north stalls", heights),
        (.85, 6.78, fixed["Salad pan"], "Relay north stalls", heights),
        (6.67, -22.62, pivot, "Southbound station clock", heights),
        (-4.41, 3.05, [-3.704, .78, 3.05], "Market roll", np.linspace(1.02, 1.30, 6)),
        (-4.41, 3.05, [-.85, 1.15, 2.75], None, np.linspace(1.02, 1.30, 6)),
        (-4.41, 3.05, [-.85, 1.15, 5.60], None, np.linspace(1.02, 1.30, 6)),
    ):
        for h in levels:
            eye = np.array([x, h, z])
            length = np.linalg.norm(target - eye)
            _, _, index, distance = scene.ray_cast(eye, target - eye)
            label = pieces[np.searchsorted(edges, index, side="right")].label
            if expected is None:
                assert distance >= length, (eye, target, distance, length, label)
            else:
                assert label == expected and abs(distance - length) < .22, (eye, target, distance, length, label)
            n += 1
    # The generic server gesture had no corresponding worktop at either stop.
    hands = tri[(tri.min(1)[:, 1] <= 1.55) & (tri.max(1)[:, 1] >= .66)]
    levels = surface(hands)
    clearance = [levels.find_nearest((.85, 1.15, z))[-1] for z in (6.78, 4.08)]
    assert min(clearance) > 1.75, clearance
    # At the north endpoint the server sees the replacement roll after
    # the pickup. Remove just the original tray, its food and the spare.
    dock = np.array([6.72, 1.185, 7.407])
    assert "new Vector3(6.72f, 1.185f, 7.407f)" in source
    pickup = [p for p in pieces if np.linalg.norm(p.bounds.mean(0) - dock) < .52]
    assert {p.label for p in pickup} == {"RoutineProps/plate-rectangle", "RoutineProps/sandwich",
                                         "Sandwich sleeve", "Clementine", "Market roll"}
    fixed_set = [p.data[:, :, :3] for p in pieces if all(p is not item for item in pickup)]
    for name in ("Garden roll", "Market roll"):
        for yaw in (-9, 10):
            roll = art[name].data[:, :, :3] @ rotation(yaw).T + dock
            after = surface(np.concatenate([roll, *fixed_set]))
            for h in heights:
                eye = np.array([.85, h, 6.78])
                _, _, index, _ = after.ray_cast(eye, dock - eye)
                assert index < len(roll), (name, yaw, h, index)
                n += 1
    print(f"PASS {n} menu, food, queue and clock rays. Server hand-height clearances {np.round(clearance, 2)} m.")
    read_fbx.cache_clear()


if __name__ == "__main__":
    measure(Path(sys.argv[1]))
