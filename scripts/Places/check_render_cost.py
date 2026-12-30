"""Offline render budget from installed model batches, material bindings and authoring cameras.

Counts describe the additive art only. Draws after frustum testing are estimates at the
initial transforms, before occlusion, dynamic batching, stereo configuration and driver work.
"""
import ast
from itertools import product
from pathlib import Path
import re
import sys

import bpy
import numpy as np
from baker import tracer
from geometry import ASSETS, Y, unit, vec

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(SCRIPTS / package) for package in ("GalleryArt", "ExhibitArt", "PracticeQA")]
from stations import STATIONS
from survey import SOURCE, HUB
from check_scenes import CASES, REF, parse_scene

NO_BASE_GRAIN = [0, 7, 8, 9, 10, 15]
MATTE = [0, 3, 6, 9, 10]


def bindings():
    # Estimates below assume a single pass per renderer. Fail visibly if an
    # adapter starts creating more material slots, lights or shadow submissions.
    for name in ("Places/VenueDesign", "GalleryArt/GalleryDesign", "ExhibitArt/ExhibitDesign"):
        code = (ASSETS / "Scripts" / (name + ".cs")).read_text()
        assert ".sharedMaterial =" in code and ".sharedMaterials =" not in code
        assert ".shadowCastingMode = ShadowCastingMode.Off" in code
        assert "AddComponent<Light>" not in code and "AddComponent<MeshRenderer>" not in code
    for key in ("VenueSurface", "VenueGlass"):
        shader = (ASSETS / "Resources/Places" / (key + ".shader")).read_text()
        assert len(re.findall(r"^\s*Pass\s*\{", shader, re.M)) == 1
        assert "UsePass" not in shader and "Fallback" not in shader


def lighting(path):
    docs = parse_scene(path.read_text())
    transforms = {d.ref("m_GameObject"): d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields}

    def active(key):
        while True:
            if docs[key].attr("m_IsActive") != "1":
                return False
            parent = REF.match(transforms[key].attr("m_Father"))[1]
            if parent == "0":
                return True
            key = docs[parent].ref("m_GameObject")

    direct = [d for d in docs.values() if d.kind == 108 and "m_GameObject:" in d.fields
              and d.attr("m_Enabled") == "1" and active(d.ref("m_GameObject"))]
    shadows = sum(bool(re.search(r"m_Shadows:\s+m_Type: [12]", d.fields)) for d in direct)
    return len(direct), shadows


def batches(path, station=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fbx = ASSETS / "Resources" / (path + ".fbx")
    meta = Path(str(fbx) + ".meta").read_text()
    for setting in ("materialImportMode: 0", "importLights: 0", "addColliders: 0",
                    "isReadable: 0", "tangentImportMode: 2"):
        assert setting in meta, (fbx, setting)
    bpy.ops.wm.fbx_import(filepath=str(fbx))
    assert all(o.type in ("MESH", "EMPTY") for o in bpy.data.objects)
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        assert np.allclose(vec(obj.matrix_world), np.eye(4), atol=1e-5)
        mesh = obj.data
        assert not mesh.materials and len(mesh.uv_layers) == 2
        assert len(mesh.color_attributes) == 1 and mesh.color_attributes[0].domain == "CORNER"
        xyz = np.empty((len(mesh.vertices), 3), np.float32)
        tri = np.empty((len(mesh.loop_triangles), 3), np.int32)
        tint = np.empty((len(mesh.loops), 4), np.float32)
        mesh.vertices.foreach_get("co", xyz.ravel())
        mesh.loop_triangles.foreach_get("vertices", tri.ravel())
        mesh.color_attributes[0].data.foreach_get("color", tint.ravel())
        assert len(tri)*3 == len(tint)
        xyz = xyz[:, (0, 2, 1)] * vec((-1, 1, -1))
        if station:
            xyz = station.world(xyz)
        finish = np.rint(tint[:, 3]*16).astype(int).reshape(-1, 3)
        assert np.all(finish == finish[:, :1]) and 0 <= finish.min() <= finish.max() < 16
        bounds = vec(list(product(*zip(xyz.min(axis=0), xyz.max(axis=0)))))
        # Undo the winding change from the FBX export when testing Unity-space rays.
        yield obj.name, xyz[tri[:, (0, 2, 1)]], finish[:, 0], len(xyz), bounds


def observe(camera, bounds, scene, surfaces, grouped=False):
    origin, target, fov = camera
    eye = vec(origin)
    forward = unit(vec(target)-eye)
    right = unit(np.cross(Y, forward))
    up = np.cross(forward, right)
    width, height = 192, 108
    scale = np.tan(np.radians(fov/2))
    side = scale*forward
    top = side*height/width
    planes = vec([forward, side-right, side+right, top-up, top+up])
    in_view = ((bounds - eye) @ planes.T).max(axis=1).min(axis=1) > 0
    rows, cols = np.mgrid[:height, :width]
    if grouped:
        # Probe coherent 8x4 neighbourhoods at 1536x864, distributed over the
        # same view. Actual GPU wave shapes and raster order are device-specific.
        cols = 64*(cols//8) + 28 + cols%8
        rows = 32*(rows//4) + 14 + rows%4
        width, height = width*8, height*8
    dx = (2*(cols.ravel()+.5)-width)*scale/width
    dy = (height-2*(rows.ravel()+.5))*scale/width
    rays = unit(vec(forward + dx[:, None]*right + dy[:, None]*up))
    starts = np.broadcast_to(eye, rays.shape).copy()
    hits = scene.run(starts, rays, output=1)
    for _ in range(6):
        backs = (hits["primID"] >= 0) & (np.sum(hits["Ng"]*rays, axis=1) > 0)
        if not backs.any():
            break
        starts[backs] += (hits["tfar"][backs, None]+.0001)*rays[backs]
        retry = scene.run(starts[backs], rays[backs], output=1)
        for key in ("primID", "Ng", "tfar"):
            hits[key][backs] = retry[key]
    good = (hits["primID"] >= 0) & (np.sum(hits["Ng"]*rays, axis=1) <= 0)
    if grouped:
        ids = np.where(good, surfaces[hits["primID"]], -1).reshape(27, 4, 24, 8)
        def complete(codes):
            return np.isin(ids, codes).all(axis=(1, 3)).sum()
        return np.array([complete(range(16)), complete(NO_BASE_GRAIN), complete(MATTE)])
    return int(in_view.sum()), np.bincount(surfaces[hits["primID"][good]], minlength=16)


def survey(name, sheet, scenes):
    tree = ast.parse(sheet.read_text())
    views = next(ast.literal_eval(n.value) for n in tree.body if isinstance(n, ast.Assign)
                 and getattr(n.targets[0], "id", "") == "VIEWS")
    objects = list(batches(("GalleryArt/" if name == "Gallery" else "Places/") + name))
    if name == "Gallery":
        for station in STATIONS:
            objects.extend(batches("ExhibitArt/" + station.name, station))
    clear = [item for item in objects if item[0].startswith("Glass ")]
    opaque = [item for item in objects if not item[0].startswith("Glass ")]
    scene = tracer(np.concatenate([item[1] for item in opaque]))
    finishes = np.concatenate([item[2] for item in opaque])
    boxes = vec([item[4] for item in objects])
    draws = []
    frequencies = np.zeros(16, int)
    coherent = np.zeros(3, int)
    for camera in views.values():
        count, rates = observe(camera, boxes, scene, finishes)
        draws.append(count)
        frequencies += rates
        coherent += observe(camera, boxes, scene, finishes, grouped=True)
    lights, shadows = np.sum([lighting(path) for path in scenes], axis=0)
    triangles = sum(len(item[1]) for item in objects)
    vertices = sum(item[3] for item in objects)
    print(f"{name} · {len(opaque)} opaque + {len(clear)} glass, {vertices:,} vertices, "
          f"{triangles:,} triangles. Scene YAML active lights {lights} including {shadows} with shadows.")
    print(f"  {len(views)} views · candidate draws {min(draws)}–{max(draws)}, median {np.median(draws):g}, "
          f"no base grain {frequencies[NO_BASE_GRAIN].sum()/frequencies.sum():.1%}, "
          f"zero specular {frequencies[MATTE].sum()/frequencies.sum():.1%}")
    return frequencies, coherent


if __name__ == "__main__":
    bindings()
    counts, groups = survey("Gallery", SCRIPTS / "GalleryArt/pilot.py", [HUB, SOURCE])
    names = ("Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge")
    files = ("switchback", "relay", "parcel", "fabrication", "ridge")
    for model, source, case in zip(names, files, CASES):
        hits, waves = survey(model, SCRIPTS / ("Places/" + source + ".py"), [HUB.parent/(case[0]+".unity")])
        counts += hits
        groups += waves
    print(f"Total {counts.sum():,} opaque first hits. Base-grain independent "
          f"{counts[NO_BASE_GRAIN].sum()/counts.sum():.1%}, matte {counts[MATTE].sum()/counts.sum():.1%}.")
    print(f"Coherent groups among {groups[0]:,} opaque 8x4 samples. Base-grain independent "
          f"{groups[1]/groups[0]:.1%}, matte {groups[2]/groups[0]:.1%}.")
