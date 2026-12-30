"""Offline FBX round trip, area checks and optional CPU preview. No Unity runtime required."""
import argparse
import sys

import bpy
import numpy as np
from PIL import ImageFont

from rack import TARGET, MODEL, AXES, FACE, BASE, TMP, design, rotation
from geometry import OUT, ZERO, Design, Face, vec, unit, STEEL, PAINT
from baker import tracer
from check_places import sample_clearance, belt_clearance, patient_marks
from fixtures import existing_carts
import preview


def read_fbx(d, path):
    """Use the shipped FBX geometry and both UV channels. Invert the exporter axis mapping."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(path))
    for key, xyz in zip(("Origin","East","Sky","North"), ((0,0,0),(-1,0,0),(0,0,1),(0,-1,0))):
        assert np.allclose(bpy.data.objects["Survey "+key].location,xyz,atol=1e-5)
    counts = {}
    for obj in bpy.data.objects:
        if obj.type == "EMPTY":
            continue
        assert obj.type == "MESH" and obj.parent is None and np.allclose(obj.location,ZERO)
        mesh = obj.data
        assert mesh.uv_layers.keys() == ["Finish","Irradiance"]
        mesh.calc_loop_triangles()
        corners = np.array([t.loops for t in mesh.loop_triangles])[:,[0,2,1]]
        v = np.array([loop.vertex_index for loop in mesh.loops])[corners]
        coordinates = vec([p.co for p in mesh.vertices])[:,[0,2,1]] * vec((-1,1,-1))
        normals = vec([p.vector for p in mesh.corner_normals])[:,[0,2,1]] * vec((-1,1,-1))
        uv = vec([p.uv for p in mesh.uv_layers["Finish"].data])
        light = vec([p.uv for p in mesh.uv_layers["Irradiance"].data])
        attr = mesh.color_attributes["Tint"]
        colors = vec([p.color_srgb for p in attr.data])[v if attr.domain == "POINT" else corners]
        kinds = np.rint(colors[:,:,3]*16).astype(int)
        assert np.all(kinds == kinds[:,0:1])
        for ids, points, color, kind in zip(corners, coordinates[v], colors, kinds[:,0]):
            d.faces.append(Face(obj.name,points,normals[ids],uv[ids],color[0,:3],kind,False,
                                color[:,:3],light[ids]))
        counts[obj.name] = len(corners)
    return counts


def check_rack(d):
    expected = design()
    counts = read_fbx(d, TARGET/(MODEL+".fbx"))
    assert set(counts)=={face.piece for face in expected.faces}
    for name, count in counts.items():
        source = [f for f in expected.faces if f.piece == name]
        actual = [f for f in d.faces if f.piece == name]
        assert count == sum(len(f.pts)-2 for f in source)
        for op in [np.min,np.max]:
            assert np.allclose(op(np.vstack([f.pts for f in source]),axis=0),
                               op(np.vstack([f.pts for f in actual]),axis=0),atol=.0001)
        assert {f.finish for f in actual} == {f.finish for f in source}
    assert len(counts)==6 and sum(counts.values()) < 1600
    print(f"PASS FBX survey, labels, finishes, UVs, extents and {sum(counts.values())} triangles")
    # The rack stands on the taped carton above the pallet, entirely outside the green lane.
    pts = np.vstack([f.pts for f in d.faces if f.piece == "Dispatch folio"])
    feet = pts[pts[:,1] < .781]
    assert len(feet) and abs(pts[:,1].min() - .778) < .0001
    footprint = np.abs(((feet-BASE) @ rotation(yaw=-12))[:,[0,2]])
    assert np.all(footprint < vec((.3305,.338)))
    assert np.max(pts[:,0]) < .93 and np.max(pts[:,1]) < 1.2
    marks = vec(patient_marks(2))
    clearance = np.linalg.norm((pts[:,None,:]-marks[None,:,:])[:,:,[0,2]],axis=2).min()
    assert clearance > 3.3
    print(f"PASS carton feet, walkway and {clearance:.2f} m minimum plan distance to eight patient marks")


def cart_pose(d):
    # Sample the shared handcart's full height range and a conservative swing envelope.
    hardware = [face for face in d.faces if face.piece == "Trolley docket"]
    pts = np.vstack([face.pts for face in hardware])
    for scale in (.8,1,1.3):
        for angle in range(-8,9):
            relative = pts @ rotation(pitch=angle).T + vec((0,.697*scale,.022))
            assert relative[:,1].min() > .1825 * scale  # platform
            assert relative[:,1].max() < (.86-.022) * scale  # handgrip
            assert relative[:,2].max() < .26 - .33/2  # front edge of parcel
    print("PASS docket clears grip, parcel and deck in 51 height and tilt combinations")
    # Pose for a static visual check only. No new trolley goes into the runtime FBX.
    position = vec((3.42,0,2.4))
    turn = rotation(yaw=90)
    for face in hardware:
        face.pts = position + (face.pts + vec((0,.697,.022))) @ turn.T
        face.normals = face.normals @ turn.T
    first = len(d.faces)
    with d.at("Proxy Trolley",position,yaw=90):
        for x in (-.21,.21):
            d.box((x,.5,0),(.033,.74,.033),"b0bfc2",STEEL)
            for z in (.08,.43):
                d.rod((x-.0135,.063,z),(x+.0135,.063,z),.06,"253236",PAINT,12)
        d.box((0,.15,.25),(.50,.065,.60),"244e58",PAINT)
        d.box((0,.86,0),(.46,.044,.044),"253236",PAINT)
        d.box((0,.334,.26),(.33,.303,.33),"bb8654",PAINT)
    for face in d.faces[first:]:
        face.color = np.tile(face.base,(len(face.pts),1))
        face.light = np.zeros((len(face.pts),2))


def pose(d, filed):
    for f in d.faces:
        if f.piece not in ("North Ridge slip", "Relay Hall slip"):
            continue
        is_left = f.piece == "North Ridge slip"
        if filed:
            f.pts += AXES @ vec((-.121 if is_left else .121, -.153,-.009))
        elif is_left:
            f.pts += AXES @ vec((0,0,-.006))


def check_rays(d):
    tri, links = d.triangles()
    scene = tracer(tri)
    # Simulated desktop eyes and two lower, offset tracked controllers along the marked walkway.
    origins = [(1.28,1.66,-19.46),(1.21,1.18,-19.13),(1.04,1.06,-19.57),(1.37,1.23,-19.36)]
    total = 0
    for side in (-1,1):
        for x in (-.069,0,.069):
            for y in (-.029,0,.029):
                target = FACE + AXES @ vec((side*.121+x,.082+y,-.035))
                rays = target-vec(origins)
                distance = np.linalg.norm(rays,axis=1)
                assert np.max(distance) < 2.1 and np.all(-rays[:,1]/distance < np.sin(np.radians(70)))
                hit = scene.run(vec(origins),unit(rays),output=1)
                for idx, actual, wanted in zip(hit["primID"],hit["tfar"],distance):
                    assert idx >= 0 and links[idx][0].piece == "Dispatch folio"
                    assert abs(actual-wanted) < .007, (actual,wanted)
                total += len(origins)
    print(f"PASS {total} sampled lines of sight to both fabric pockets within 2.1 m")


def run(render):
    d = Design("ParcelExchange",471,sun=(.324,.658,.768))
    check_rack(d)
    cart_pose(d)
    names = read_fbx(d,OUT/"ParcelExchange.fbx")
    assert "Sorting pallet and floor scale" in names
    assert all(f"Loop East {i}" in names for i in range(8))
    assert all(f"Loop Bridge {i}" in names for i in range(5))
    # The layer reuses the venue import correction, so require the same importer settings.
    local = (TARGET/(MODEL+".fbx.meta")).read_text().splitlines()
    venue = (OUT/"ParcelExchange.fbx.meta").read_text().splitlines()
    assert local[1] != venue[1] and local[2:] == venue[2:]
    first = len(d.faces)
    existing_carts(d)
    for f in d.faces[first:]:
        f.color = np.tile(f.base,(len(f.pts),1))
        f.light = np.zeros((len(f.pts),2))
    # A temporary trolley pose occupies its own route. Check fixed additions separately.
    movable = [f for f in d.faces if f.piece in ("Proxy Trolley","Trolley docket")]
    d.faces = [f for f in d.faces if f.piece not in ("Proxy Trolley","Trolley docket")]
    sample_clearance(d,2)
    belt_clearance(d)
    d.faces.extend(movable)
    pose(d,False)
    check_rays(d)
    if not render:
        return
    def proof_font(kind, px, weight):
        if sys.platform == "darwin":
            return ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", px)
        return ImageFont.load_default(size=px)
    preview.typeface = proof_font
    camera = preview.Preview(d, OUT)
    camera.render("Walkway",(1.28,1.66,-19.46),(.03,.93,-18.5),64,width=1080,aa=2)
    camera.render("Dispatch",(.74,1.46,-19.16),(0,.954,-18.5),43,width=1000,aa=2)
    camera.render("Trolley",(4.58,1.22,1.69),(3.51,.56,2.4),58,width=1000,aa=2)
    camera.render("DockPlan",(-7.14,1.63,-17.67),(-9.79,2.405,-16.74),74,width=1000,aa=2)
    for f in d.faces:
        if f.piece == "North Ridge slip":
            f.pts -= AXES @ vec((0,0,-.006))
    pose(d,True)
    preview.Preview(d,OUT).render("Filed",(.74,1.46,-19.16),(0,.954,-18.5),43,width=1000,aa=2)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview",action="store_true",help=f"render to {TMP}")
    run(parser.parse_args().preview)
