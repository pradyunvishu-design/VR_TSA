"""Measure the floor, earlier print coverage and two real standing and seated approaches."""
from pathlib import Path
import re
import sys

import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "ShowcaseLens"))
import paths_cast
from paths_cast import ASSETS, SCRIPTS

# From ScenarioRoutine's two ordinary North Ridge witnesses, in metres.
ROUTES = ((-.83, 2.50, 5.81), (7.18, .66, -3.05))


def validate_source():
    from check_scenes import parse_scene
    performer = (SCRIPTS / "Cast/PulseCastActor.cs").read_text()
    gait = (SCRIPTS / "Cast/PulseCastActor.Gait.cs").read_text()
    trail = (ASSETS / "Scenarios/Trail/Footing/TrailActivity.Footing.cs").read_text()
    order = lambda src: int(re.search(r"DefaultExecutionOrder\((\d+)\)", src)[1])
    assert order(performer) < order(trail) and "FitFeet(dt);" in performer
    assert "TryFootfall(" in gait and "stampFrame == Time.frameCount" in gait
    assert "actor.TryFootfall(" in trail and not re.search(r"Visit\.|\.Member\b|\.patient\b|Lead\b|Training\b", trail)
    routine = (SCRIPTS / "ScenarioRoutine.cs").read_text()
    for token in ("Floor(-.83f,2.50f), Floor(-.83f,5.81f)", "Floor(7.18f,.66f), Floor(7.18f,-3.05f)"):
        assert token in routine
    catalog = (ASSETS / "Editor/VenuePerformance/VenueCellCatalog.cs").read_text()
    assert '"Snow and boot tracks", 2, 3232, (x, z) => 14' in catalog
    assert '"Snowline and glacier cirque", 6912, 9075, (x, z) => 14' in catalog
    docs = parse_scene((ASSETS / "Scenes/Trail_Frostbite.unity").read_text())
    game = {d.ident: d.attr("m_Name") for d in docs.values() if d.kind == 1}
    transforms = {d.ref("m_GameObject"): d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields}
    flake = ASSETS / "Art/Alpine/Spindrift.mat"
    assert "m_Shader: {fileID: 10753," in flake.read_text()
    tex = ASSETS / "Art/Alpine/SnowGrain.png"

    def guid(path):
        return re.search(r"guid: (\w+)", Path(str(path) + ".meta").read_text())[1]

    pixels = np.asarray(Image.open(tex))
    assert guid(tex) in flake.read_text() and pixels[16, 16, 3] > 230 and pixels[0, 0, 3] == 0
    owners = [d for d in docs.values() if d.kind == 199 and game[d.ref("m_GameObject")] == "Drifting snow outside shelter"]
    assert len(owners) == 2
    for d in owners:
        node = transforms[d.ref("m_GameObject")]
        parent = docs[node.ref("m_Father")].ref("m_GameObject")
        assert game[parent] == "North Ridge winter refuge"
        assert game[docs[transforms[parent].ref("m_Father")].ref("m_GameObject")] == "Location art"
        assert guid(flake) in d.items("m_Materials")[0]
    print("PASS original Spindrift material matched both refuge emitters and the SnowGrain sprite")


def baseline():
    sys.path.insert(0, str(HERE.parent / "Places"))
    import ridge_print as r
    fields = []
    smooth = r.gaussian_filter

    def capture(a, width):
        if width == .51:
            fields.append(a)
        return smooth(a, width)

    try:
        press = r.Press()
        r.gaussian_filter = capture
        r.trail(press)
    finally:
        r.gaussian_filter = smooth
    x, y = press.xy
    w, h = press.card.size
    image = Image.open(ASSETS / "Resources/Places/NorthRidge Print.png").convert("RGB")
    assert image.crop((x, y, x+w, y+h)).tobytes() == press.card.tobytes(), "Inherited surface has changed"
    d = distance_transform_edt(fields[0] < .2, ((r.TOP-r.BOTTOM)/(h-1), (r.RIGHT-r.LEFT)/(w-1)))
    for x, z, end in ROUTES:
        span = np.linspace(z, end, int(np.ceil(abs(z - end)*100)) + 1)
        u = round((x - r.LEFT) / (r.RIGHT - r.LEFT) * (w-1))
        v = np.round((r.TOP - span) / (r.TOP - r.BOTTOM) * (h-1)).astype(int)
        distance = d[v, u]
        assert distance.min() > .60
        print(f"PASS existing atlas at x {x:.2f} m. {len(distance)} points, "
              f"{distance.min():.3f}–{distance.max():.3f} m to nearest old tread pixel")


def survey(work):
    paths_cast.WORK = work
    from sets import location
    from world import Room, scenes, FACES
    from mathutils.bvhtree import BVHTree

    def surface(t):
        return BVHTree.FromPolygons(t.reshape(-1, 3), np.arange(len(t)*3).reshape(-1, 3), all_triangles=True)

    parts = [p for p in location(4) if p.mode in ("lit", "kit", "venue", "glass")]
    limits = np.cumsum([len(p.data) for p in parts])
    world = surface(np.concatenate([p.data[:, :, :3] for p in parts]))
    room = Room(4, scenes())
    patients = surface(np.concatenate([box.vertices[FACES] for box in room.boxes if box.name.startswith("patient ")]))
    assert len(room.marks) == 8
    peak = next(p.data[:, :, :3] for p in parts if p.label == "Snowline and glacier cirque")
    assert np.allclose(peak.min((0, 1)), [-97.6166, -13.3962, -105.3022], atol=.0002, rtol=0)
    assert np.allclose(peak.max((0, 1)), [97.3011, 22.6984, 89.1504], atol=.0002, rtol=0)
    rows = np.loadtxt(work / "vertices.tsv")
    for _, _, _, x, y, z in rows:
        hit, _, idx, _ = world.ray_cast((x, y + .015, z), (0., -1., 0.))
        piece = parts[np.searchsorted(limits, idx, side="right")]
        assert piece.label == "Snow and boot tracks", (piece.label, x, z)
        assert abs(y - hit.y - .003) < .00003
    print(f"PASS all {len(rows)} mesh vertices register 3 mm above reimported snow")

    for side, x, z in ((-1, .97, 3.65), (1, 4.73, -1.3)):
        feet = np.array([[x, 0., z]])
        for box in room.boxes:
            if not box.trigger:
                assert not box.blocked(feet).any(), (box.name, feet)
        contacts = rows[rows[:, 0] == side, 1:3][::46]
        for h in (1.18, 1.65):
            eye = np.array([x, h, z])
            for a, b in contacts:
                ray = np.array([a, .004, b]) - eye
                for tree in (world, patients):
                    depth = tree.ray_cast(eye, ray)[3]
                    assert depth is None or depth > np.linalg.norm(ray), (eye, ray, depth)
        print(f"PASS {2 * len(contacts)} sight lines from x {x:.2f}, z {z:.2f}, both eye heights, "
              "including all eight candidate patient boxes")


if __name__ == "__main__":
    validate_source()
    survey(Path(sys.argv[1]))
    baseline()
