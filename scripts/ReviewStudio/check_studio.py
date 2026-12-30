"""Geometry, reimport, control alignment and Unity asset checks without an Editor run."""
import argparse
from collections import Counter, defaultdict
from hashlib import sha256
from itertools import product
from pathlib import Path
import re

import numpy as np
from PIL import Image
import yaml

from studio import (ASSETS, BACK, CODE, DEFAULT_Y, FRONT, GLASS, HEIGHT, LEAVES, MAX_Y, MIN_Y,
                    OUT, ROOM, SCREEN, SHARED, SIDE, SOLIDS, SURFACE_Z, UI_Z, WIDTH, WORK)
from check_gallery import TestRays, layers
from export import guid, to_blender
from geometry import LENS, Z, vec


def mesh_bounds(model, lo, hi):
    """Conservative whole-face bounds. No triangle may touch the reserved control volume."""
    for face in model.faces:
        if np.all(face.pts.min(axis=0) < hi) and np.all(face.pts.max(axis=0) > lo):
            raise AssertionError(f"{face.piece} in the protected volume at {face.pts.mean(axis=0)}")


def clear_region(room, screen):
    layers(room)
    layers(screen)
    # Exclude the floor at y = 0. Protect the entire head, hand and controller lane.
    mesh_bounds(room, vec((-1.22, .012, -1.42)), vec((1.22, 2.475, 1.65)))
    canopy = np.concatenate([f.pts for f in room.faces if f.piece == LEAVES])
    intrusion = (canopy[:, 0] > -SIDE+.083) & (canopy[:, 0] < SIDE) & (canopy[:, 1] < 3.05)
    assert not np.any(intrusion & (canopy[:, 2] > BACK) & (canopy[:, 2] < FRONT-.072))

    case = np.concatenate([f.pts for f in screen.faces])
    low, high = case.min(axis=0), case.max(axis=0)
    assert low[2] >= -.00001 and low[1]+MIN_Y > .48 and high[1]+MAX_Y < 2.35
    assert max(abs(low[0]), high[0]) < 1 and high[2] < .16
    # Inspect the full vertical travel. The only permitted intersections are the two
    # sliding saddles deliberately captured by the wall rails at x = ±0.542 m.
    lo = low + vec((0, MIN_Y, SURFACE_Z))
    hi = high + vec((0, MAX_Y, SURFACE_Z))
    contacts = 0
    for face in room.faces:
        if np.all(face.pts.min(axis=0) < hi) and np.all(face.pts.max(axis=0) > lo):
            assert np.all(abs(abs(face.pts[:, 0])-.542) < .04), face.piece
            assert face.pts[:, 2].min() >= 1.69
            contacts += 1
    assert contacts > 0
    print(f"Static player corridor and {MAX_Y-MIN_Y:.3f} m vertical travel clear, {contacts} rail faces")

    panel = TestRays(screen)
    room_rays = TestRays(room)
    pane = vec([(x, y, UI_Z-SURFACE_Z) for x, y in product(
        np.linspace(-WIDTH*.5+.0001, WIDTH*.5-.0001, 45),
        np.linspace(-HEIGHT*.5+.0001, HEIGHT*.5-.0001, 27))])
    hit = panel.scene.run(np.ascontiguousarray(pane), np.tile(Z, (len(pane), 1)),
                          query="INTERSECT", output=1)
    assert np.max(abs(hit["tfar"]-(SURFACE_Z-UI_Z))) < .0001
    assert (hit["Ng"][:, 2] < 0).all()
    assert all(panel.refs[index][0].piece == GLASS for index in hit["primID"])

    # Standing and seated, both eyes 74 mm apart, plus oblique controller origins.
    eyes = vec([(x+s, h, z) for x, s, h, z in product(
        (-.731, 0, .731), (-.037, .037), (1.03, 1.18, 1.65, 1.88), (-.811, 0, .681))])
    hands = vec(list(product((-.89, -.244, .316, .895), (.634, 1.152, 1.61), (-.492, .414, .962))))
    start = np.concatenate((eyes, hands))
    for h in (MIN_Y, 1.14, 1.395, DEFAULT_Y, MAX_Y):
        offset = vec((0, h, SURFACE_Z))
        panel.between("Display surround", start - offset, pane)
        room_rays.between("Stationary furniture", start, pane + offset)
    print(f"{len(pane):,} screen depths and {room_rays.rays:,} views and controller paths through both models")
    # The room's perimeter light must disappear behind the eastern acoustic slats.
    # Test the shelf from seated, standing and near-side eye positions.
    hidden = vec(list(product(np.linspace(1.84, 2.63, 131), (2.815, 2.822, 2.829), (FRONT-.141,))))
    for eye in ((0, 1.18, -.72), (0, 1.65, 0), (.582, 1.767, .393)):
        starts = np.tile(vec(eye), (len(hidden), 1))
        nearest = room_rays.scene.run(starts, hidden-starts, output=1)
        assert np.all(nearest["tfar"] < .9999)
        assert all(room_rays.refs[index][0].finish != LENS for index in nearest["primID"])
    print(f"{len(hidden)*3:,} sightlines to the concealed light strip fully blocked")
    view = (ASSETS/"Scenes/TrainingHub.unity").read_text()
    fov = float(re.search(r"field of view: ([0-9.]+)", view)[1])
    projected_height = np.tan(np.radians(fov/2))*UI_Z
    assert projected_height > HEIGHT/2+.04 and projected_height*4/3 > WIDTH/2+.037
    print(f"TrainingHub {fov:g} degree vertical view. Centered panel also fits a 4:3 desktop frame")


def import_part(mesh, faces, digest):
    points = np.concatenate([f.pts for f in faces])
    assert len(mesh.vertices) == len(points) < 65535
    loaded = np.empty((len(points), 3), np.float32)
    mesh.vertices.foreach_get("co", loaded.ravel())
    assert np.allclose(loaded, to_blender(points), atol=.00001)
    assert len(mesh.polygons) == sum(len(f.pts)-2 for f in faces)
    assert mesh.uv_layers.keys() == ["Finish", "Irradiance"]
    assert mesh.color_attributes.keys() == ["Tint"]
    refs = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", refs)
    assert len(set(refs)) == len(points)

    def per_corner(data, field, n):
        values = np.empty((len(refs), n), np.float32)
        data.foreach_get(field, values.ravel())
        result = np.empty((len(points), n), np.float32)
        result[refs] = values
        assert np.isfinite(result).all() and np.allclose(result[refs], values, atol=1e-6)
        return result

    tint = per_corner(mesh.color_attributes["Tint"].data, "color_srgb", 4)
    uv = per_corner(mesh.uv_layers["Finish"].uv, "vector", 2)
    light = per_corner(mesh.uv_layers["Irradiance"].uv, "vector", 2)
    assert np.allclose(uv, np.concatenate([f.uv for f in faces]), atol=1e-5)
    assert np.all((light >= 0) & (light <= 1))
    counts = [len(f.pts) for f in faces]
    assert np.array_equal(np.rint(tint[:, 3]*16), np.repeat([f.finish for f in faces], counts))
    mapped = light[:, 0] > 0
    assert np.array_equal(mapped, np.repeat([f.mapped for f in faces], counts))
    if any(mapped):
        assert (light[mapped] >= 6/1024).all() and (light[mapped] <= 1-6/1024).all()
    if faces[0].color is not None:
        assert np.allclose(tint[:, :3], np.concatenate([f.color for f in faces]), atol=.0021)
        assert np.allclose(light, np.concatenate([f.light for f in faces]), atol=1e-6)
    # FBX exporters may change timestamps. Fingerprint the imported data rather than
    # requiring byte-identical containers or a copy of the full authoring scene.
    for data in (loaded, refs, tint, uv, light):
        digest.update(data.astype("<f4").tobytes())
    # Downstream tests use the imported, quantized attributes, including the alpha IDs.
    index = 0
    for face in faces:
        j = index+len(face.pts)
        face.light = light[index:j]
        face.color = tint[index:j, :3]
        index = j


def reimport(room, screen, directory):
    import bpy
    digest = sha256()
    for model in (room, screen):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(directory/(model.name+".fbx")))
        groups = defaultdict(list)
        for face in model.faces:
            groups[face.piece].append(face)
        assert set(groups) == set(SOLIDS[model.name])
        imported = bpy.data.objects
        assert len(imported) == len(groups)+4
        for label, offset in zip(("Origin", "East", "Sky", "North"),
                                 ((0, 0, 0), (-1, 0, 0), (0, 0, 1), (0, -1, 0))):
            marker = imported["Survey "+label]
            assert marker.type == "EMPTY" and np.allclose(marker.location, offset, atol=1e-5)
        verts, tris = [], 0
        for label, faces in groups.items():
            obj = imported[label]
            assert obj.type == "MESH" and np.allclose(np.array(obj.matrix_world), np.eye(4), atol=1e-5)
            digest.update(label.encode())
            import_part(obj.data, faces, digest)
            verts.append(len(obj.data.vertices))
            tris += len(obj.data.polygons)
        print(f"{model.name} has {len(verts)} groups, {sum(verts):,} raw vertices and {tris:,} triangles "
              f"({max(verts):,} vertices in largest group)")
    for role in ("Print", "Bounce"):
        with Image.open(directory/f"{ROOM} {role}.png") as image:
            assert image.size == (1024, 1024) and image.mode == "RGB"
            digest.update(image.tobytes())
    print(f"Imported art signature {digest.hexdigest()}")
    return digest.hexdigest()


def metadata():
    def read(path):
        return yaml.safe_load(Path(str(path)+".meta").read_text())

    material = OUT/(ROOM+" Finish.mat")
    print_sheet, chart = (OUT/f"{ROOM} {layer}.png" for layer in ("Print", "Bounce"))
    linked = (SHARED/"VenueSurface.shader", SHARED/"Surface Grain.png", print_sheet, chart)
    assert re.findall(r"guid: (\w+)", material.read_text()) == [guid(path) for path in linked]
    source = CODE/"ReviewStudio.cs"
    runtime = source.read_text()
    for key in (*SOLIDS[ROOM], *SOLIDS[SCREEN], ROOM, SCREEN):
        assert '"'+key+'"' in runtime, key
    for key, value in (("Width", WIDTH), ("Height", HEIGHT), ("SurfaceZ", SURFACE_Z),
                       ("CanvasGap", SURFACE_Z-UI_Z), ("DefaultCenter", DEFAULT_Y),
                       ("MinCenter", MIN_Y), ("MaxCenter", MAX_Y)):
        parsed = re.search(rf"\b{key}\s*=\s*([0-9.]+)f", runtime)[1]
        assert abs(float(parsed)-value) < 1e-6
    assets = [material, print_sheet, chart, CODE, OUT, source] + [OUT/(name+".fbx") for name in SOLIDS]
    expected = {guid(file) for file in assets}
    assert len(expected) == len(assets)
    counts = Counter()
    for path in ASSETS.parent.rglob("*.meta"):
        with path.open("rb") as f:
            match = re.search(rb"(?m)^guid: ([a-f0-9]{32})", f.read(128))
            if match and match[1].decode() in expected:
                counts[match[1].decode()] += 1
    assert counts == Counter(expected)
    for asset in (print_sheet, chart):
        imp = read(asset)["TextureImporter"]
        assert imp["mipmaps"]["enableMipMap"] and not imp["mipmaps"]["sRGBTexture"]
        assert not imp["isReadable"]
        assert imp["textureSettings"]["aniso"] >= 4 and imp["textureSettings"]["filterMode"] == 2
        assert imp["textureSettings"]["wrapU"] == imp["textureSettings"]["wrapV"] == 1
        settings = {row["buildTarget"]: row for row in imp["platformSettings"]}
        for key, fmt in (("Standalone", 25), ("Android", 48)):
            assert settings[key]["textureFormat"] == fmt and settings[key]["overridden"]
        assert settings["DefaultTexturePlatform"]["textureCompression"] == 0
    for key in SOLIDS:
        importer = read(OUT/(key+".fbx"))["ModelImporter"]
        assert not importer["importAnimation"] and not importer["materials"]["materialImportMode"]
        mesh = importer["meshes"]
        assert mesh["preserveHierarchy"] and mesh["importVertexColors"]
        assert not any(mesh[k] for k in ("importLights", "importCameras", "addColliders", "generateSecondaryUV"))
    print(f"Verified {len(expected)} unique asset identities, runtime attachment dimensions and material references")


if __name__ == "__main__":
    from build_studio import models
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--scratch", action="store_true")
    parser.add_argument("--geometry-only", action="store_true")
    args = parser.parse_args()
    room, screen, _ = models()
    clear_region(room, screen)
    if not args.geometry_only:
        reimport(room, screen, WORK if args.scratch else OUT)
        if not args.scratch:
            metadata()
