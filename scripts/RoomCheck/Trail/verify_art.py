"""Reimport the shipped FBX, test model-space sightlines and render optional CPU proof views."""
import argparse
import shutil

import numpy as np
from PIL import Image

import instrument as kit
from baker import tracer
from check_places import asset_check, paths, patient_marks
from export import guid
from geometry import ASSETS, OUT, TMP, vec, unit, rotation, OAK
import preview


def reimport(design):
    # Reuse the Places validator with a scratch-only neutral bounce texture. The small
    # stationary pieces use vertex irradiance and the scene material needs no bounce atlas.
    for file in ("RidgeInstruments.fbx", "RidgeInstruments Print.png"):
        shutil.copyfile(kit.FOLDER / file, TMP / file)
    shutil.copyfile(OUT/"Surface Grain.png", TMP/"Surface Grain.png")
    asset_check(design, TMP)
    material = (kit.FOLDER/"RidgeInstruments Finish.mat").read_text()
    for asset in (OUT/"Surface Grain.png", OUT/"VenueSurface.shader", kit.FOLDER/"RidgeInstruments Print.png"):
        assert guid(asset) in material, f"Material lost {asset}"
    assert np.array_equal(np.asarray(kit.print_sheet()), np.asarray(Image.open(TMP/"RidgeInstruments Print.png")))


def clearance(design):
    triangles, links = design.triangles()
    names = np.array([face.piece for face, _ in links])
    gauge = ~np.isin(names, ["Dropped mitten", "Loop Ribbon"])
    world = tracer(triangles[gauge])
    # Aim through the actual instrument casing at resting plunger, from standing, seated
    # and hand-height origins. Include left and right oblique approaches and test the rim.
    origins, targets = [], []
    for height, z in [(1.65, -1.52), (1.18, -1.15), (1.04, -.68)]:
        for x in [-.20, .18, .54]:
            for dx in [-.065, 0, .065]:
                for dy in [-.028, 0, .028]:
                    origins.append((x, height, z))
                    targets.append(vec(kit.BUTTON) + (dx, dy, -.021))
    origins, targets = vec(origins), vec(targets)
    hit = world.run(origins, unit(targets - origins), output=1)
    assert np.all(hit["primID"] >= 0)
    assert set(names[gauge][hit["primID"]]) == {"Loop Plunger"}
    assert np.max(hit["tfar"]) < 1.85
    points = triangles[names == "Loop Plunger"].reshape(-1,3)
    assert np.all(abs(points - kit.BUTTON) <= vec((.0951, .0476, .0216)))
    # The stationary arrow boards face opposite directions around the same post.
    body = triangles[names == "Enamel case"].reshape(-1,3)
    assert body[body[:,2] < -.09,1].max() < 1.39
    assert triangles[names == "Loop Cups"][:,:,1].min() > 1.71
    center = vec(kit.BUTTON) + (0,0,-18)
    probes = list(patient_marks(4)) + [(-5,.2,3), (8,0,-5), (-5.35,0,-3.35), (-2.95,0,-18)]
    for path in paths(4):
        for a, b in zip(path, path[1:]):
            probes.extend(np.linspace(a, b, int(np.linalg.norm(vec(b)-vec(a))/.05)+2))
    distance = np.linalg.norm((vec(probes)-center)[:,[0,2]], axis=1)
    assert min(distance) > 2.35
    print(f"PASS {len(origins)} model rays • max {np.max(hit['tfar']):.2f} m • "
          f"{len(probes)} route/mark samples ≥ {min(distance):.2f} m from button")


def landings(design):
    # The visible trail is a thin surface above the snowfield. Its source OBJ mirrors X.
    vertices, ground = [], []
    for line in (ASSETS/"Art/Alpine/TrailClearing.obj").read_text().splitlines():
        if line.startswith("v "):
            x, y, z = map(float, line.split()[1:])
            vertices.append((-x, y, z))
        if line.startswith("f "):
            ground.append([vertices[int(item.split("/")[0])-1] for item in line.split()[1:]])
    scene = tracer(vec(ground))
    land = vec(patient_marks(4)) + vec((.4, .022, -.39))
    rays = np.tile(vec((0,-1,0)), (len(land),1))
    height = 1 - scene.run(land + vec((0,.978,0)), rays, query="DISTANCE")
    mitten = np.vstack([f.pts for f in design.faces if f.piece == "Dropped mitten"])
    assert np.all(land[:,1] + mitten[:,1].min() < height), "Mitten floats above the surface"
    assert np.all(land[:,1] + mitten[:,1].max() > height + .03), "Mitten buried in the trail"
    assert np.linalg.norm(mitten[:,[0,2]], axis=1).max() < .16
    print(f"PASS {len(land)} mitten landing centres on shipped snow and forked trail")


def proof(design):
    # Sampled poses for silhouette and texture checks. All elements use the authored meshes.
    for face in design.faces:
        offset = vec((0,0,0))
        pivot = vec(kit.DIAL)
        angles = {}
        if face.piece == "Loop Live":
            angles = {"roll": 43}
        if face.piece == "Loop Peak":
            angles = {"roll": -72}
        if face.piece == "Loop Cups":
            pivot, angles = vec(kit.ROTOR), {"yaw": 28}
        if face.piece == "Dropped mitten":
            offset = vec((1.1, .022, -.2))
        if face.piece == "Loop Ribbon":
            pivot = vec((0,0,0))
            offset, angles = vec((.08, .794, -.01)), {"yaw": -18, "roll": -30}
        matrix = rotation(**angles)
        face.pts = (face.pts - pivot) @ matrix.T + pivot + offset
        face.normals = face.normals @ matrix.T
    # Simple supports in these close-ups stand in for the scene's timber and snow.
    start = len(design.faces)
    with design.at("Offline mount"):
        design.box((0,.77,0),(.16,1.54,.16),"91643d",OAK)
        design.box((0,-.13,0),(10,.26,10),"d2e3e7")
    for face in design.faces[start:]:
        face.color = np.tile(face.base,(len(face.pts),1))
        face.light = face.uv * 0
    preview.typeface = lambda kind, px, weight: kit.lettering(px)
    view = preview.Preview(design)
    design.name = "North Ridge"
    views = [
        ("Dial", (.19,1.41,-1.1), (0,1.16,-.22), 46),
        ("Cups", (.31,2.25,-.89), (0,2.04,0), 53),
        ("Mitten", (1.1,.46,-.44), (1.1,0,-.2), 56),
        ("Ribbon", (.36,.72,-.73), (.29,.67,.04), 47),
    ]
    sheet = None
    for i, (label, eye, aim, fov) in enumerate(views):
        view.render(label, eye, aim, fov, 900, 2, TMP)
        with Image.open(TMP/f"North Ridge-{label}.png") as frame:
            if sheet is None:
                sheet = Image.new("RGB", (frame.width*2, frame.height*2))
            sheet.paste(frame, (i%2*frame.width, i//2*frame.height))
    sheet.save(TMP/"NorthRidge-offline.jpg", quality=92, subsampling=0)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--proof", action="store_true")
    options = parser.parse_args()
    model = kit.model()
    reimport(model)
    clearance(model)
    landings(model)
    if options.proof:
        proof(model)
