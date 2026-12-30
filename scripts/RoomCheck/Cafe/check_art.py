"""Offline FBX reimport, fit and route checks. Optional approximate CPU proofs in tmp/cafe."""
import argparse
from collections import Counter

import bpy
import numpy as np
from PIL import ImageFont

from author import build, DEST, ROOT
from geometry import Design, Face, OUT, X, Y, Z, ZERO, vec, rotation
from check_places import sample_clearance
from baker import tracer
import preview


def values(items, field, width):
    data = np.empty((len(items), width), dtype=np.float32)
    items.foreach_get(field, data.ravel())
    return data


def world(vectors):
    return vectors[:, (0, 2, 1)] * vec((-1, 1, -1))


def reimport(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(path))
    objects = bpy.data.objects
    for axis, point in zip(("Origin", "East", "Sky", "North"), (ZERO, X, Y, Z)):
        raw = vec([objects["Survey " + axis].location])
        assert np.allclose(world(raw)[0], point, atol=.0001), axis
    meshes = {}
    for obj in objects:
        if obj.type == "EMPTY":
            continue
        assert obj.type == "MESH" and np.allclose(obj.matrix_world, np.eye(4), atol=.0001)
        mesh = obj.data
        assert mesh.uv_layers.keys() == ["Finish", "Irradiance"]
        assert mesh.color_attributes.keys() == ["Tint"]
        assert mesh.color_attributes["Tint"].domain == "CORNER"
        index = np.empty(len(mesh.loops), np.int32)
        mesh.loops.foreach_get("vertex_index", index)
        points = world(values(mesh.vertices, "co", 3))[index]
        normals = world(values(mesh.corner_normals, "vector", 3))
        tint = values(mesh.color_attributes["Tint"].data, "color_srgb", 4)
        uv, bounce = [values(layer.uv, "vector", 2) for layer in mesh.uv_layers]
        data = np.column_stack((points, normals, uv, bounce, tint))
        assert np.isfinite(data).all()
        assert len(data) == len(mesh.polygons)*3
        meshes[obj.name] = data.reshape(-1,3,14)[:,[0,2,1]]
    return meshes


def stage():
    model = reimport(DEST / "SwitchbackService.fbx")
    source = build()
    counts = Counter()
    for face in source.faces:
        counts[face.piece] += len(face.pts)-2
    assert counts == {name:len(data) for name,data in model.items()}
    assert sum(counts.values()) < 5500 and len(counts) <= 12
    for name, triangles in model.items():
        authored = [face for face in source.faces if face.piece == name]
        points = np.concatenate([face.pts for face in authored])
        actual = triangles[:,:,:3].reshape(-1,3)
        assert np.allclose(actual.min(0), points.min(0), atol=.0001), name
        assert np.allclose(actual.max(0), points.max(0), atol=.0001), name
        assert set(np.rint(triangles[:,:,13].ravel()*16)) == {f.finish for f in authored}
    print(f"PASS service FBX • {len(counts)} mesh batches, {sum(counts.values())} triangles, surveyed axes, bounds, UVs and finishes")

    # Runtime creates the ledge and its spare mug. Check the served food against that top.
    ledge = model["Ledge lunch"][:,:,:3].reshape(-1,3)
    assert np.all(np.abs(ledge[:,0] + 8) < .34) and np.all(np.abs(ledge[:,2] + 16.1) < .66)
    assert abs(ledge[:,1].min() - .9425) < .002
    assert np.linalg.norm(ledge[:,[0,2]] - vec((-7.8,-16.21)),axis=1).min() > .095
    assert np.linalg.norm(ledge[:,[0,2]] - vec((-8.09,-15.66)),axis=1).min() > .095

    room = reimport(OUT / "Switchback.fbx")
    assert not room.keys() & model.keys()
    # Staged coordinates for a printed ticket, mid-pour and landed spill.
    angle = rotation(pitch=57)
    key = vec((-7.67,1.218,5.264)) + angle @ vec((0,-.057,-.038))
    def pose(name, origin, rotate=np.eye(3), scale=(1,1,1)):
        data = model[name]
        data[:,:,:3] = (data[:,:,:3] * vec(scale)) @ rotate.T + vec(origin)
        data[:,:,3:6] = data[:,:,3:6] @ rotate.T
    pose("Order key", key, angle)
    pose("Order ticket", (-7.42,1.302,5.27))
    pose("Cup print", (-4.12,1.151,5.125))
    model["Second cup"] = model["Crema"].copy()
    pose("Second cup", (-5.909,1.273,5.809),scale=(.98,1,.98))
    pose("Crema", (-6.291,1.305,5.809),scale=(1.15,1,1.15))
    pose("Extraction", (-6.291,1.411,5.809),scale=(1,.106,1))
    for name in ("Coffee splash","Scattered drops"):
        pose(name,(-4.24,.003,.52))
    room.update(model)
    # Test sight lines to the actual key and paper from the counter's customer side.
    labels = list(room)
    triangles = np.concatenate(list(room.values()))
    names = np.repeat(labels,[len(piece) for piece in room.values()])
    scene = tracer(triangles[:,:,:3])
    for target, center in [("Order key",key),("Order ticket",vec((-7.42,1.36,5.27)))]:
        probes = vec([(x,y,z) for x in (-7.96,-7.64,-7.35)
                      for y in (1.26,1.41,1.64,1.80) for z in (4.2,4.6)])
        rays = center - probes
        length = np.linalg.norm(rays,axis=1)
        hits = scene.run(probes,np.ascontiguousarray(rays/length[:,None]),output=1)
        seen = names[hits["primID"]]
        assert (seen == target).all(), (target, probes[seen != target], seen[seen != target])
        assert length.max() <= 1.65
        print(f"PASS {target} • {len(probes)} unobstructed geometric rays from {length.min():.2f}–{length.max():.2f} m")
    # Confirm the ticket lands wholly supported, without clipping the printer.
    ticket = model["Order ticket"][:,:,:3].reshape(-1,3) - vec((-7.42,1.302,5.27))
    landed = vec((-7.195,1.152,5.171)) + ticket @ rotation(yaw=-14,pitch=90).T
    assert landed[:,0].min() > -7.32 and landed[:,2].min() > 5.061
    assert 1.15 < landed[:,1].min() < 1.153
    print("PASS paper landing, ledge support and clearance for both ledge mugs")
    design = Design("Switchback",47)
    for name, data in room.items():
        for tri in data:
            design.faces.append(Face(name,tri[:,:3],tri[:,3:6],tri[:,6:8],None,
                                     round(tri[0,13]*16),False,tri[:,10:13],tri[:,8:10]))
    return design


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true")
    args = parser.parse_args()
    design = stage()
    sample_clearance(design,0)
    if args.preview:
        folder = ROOT / "tmp/cafe"
        folder.mkdir(parents=True,exist_ok=True)
        # No font fetch or change to the original print sheets.
        try:
            preview.typeface("sans", 13, 600)
        except OSError:
            preview.typeface = lambda kind,px,weight: ImageFont.load_default(size=px)
        proof = preview.Preview(design, OUT)
        for name, eye, focus, angle in (
            ("Ticket",(-7.651,1.603,4.679),(-7.525,1.247,5.252),55),
            ("Shot",(-5.923,1.637,6.595),(-6.245,1.418,5.838),50),
            ("Window",(7.33,1.357,3.917),(7.58,.766,4.48),51),
            ("Spill",(-4.43,1.109,-.14),(-4.23,.003,.52),43),
        ):
            proof.render(name,eye,focus,angle,960,2,folder)
