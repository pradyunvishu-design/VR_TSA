"""Inspect the actual exported FBX in background bpy. No Unity scene import or save."""
import re
import sys

import bpy
from mathutils.bvhtree import BVHTree
import numpy as np

from hardware import ROOT, ASSETS, ART, HINGE, CONTACT
from geometry import vec, rotation, Y
from check_places import patient_marks, paths

sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
from check_scenes import parse_scene

PARTS = {"Pin bed", "Ridge bracket", "Contact case", "Contact arm", "Pilot strip"}


def read_model():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(ART / "WorkshopHardware.fbx"), colors_type="SRGB")
    objects = bpy.context.scene.objects
    assert {o.name for o in objects if o.type == "MESH"} == PARTS
    assert all(o.parent is None for o in objects), "Runtime binds direct FBX children"
    finish = (ART / "WorkshopFinish.mat").read_text()
    for filename in ("VenueSurface.shader.meta", "Surface Grain.png.meta"):
        metadata = (ASSETS / "Resources/Places" / filename).read_text()
        assert re.search(r"^guid: (\w+)", metadata, re.M)[1] in finish
    zero = vec(objects["Survey Origin"].location)
    axes = vec([objects["Survey "+n].location for n in ("East", "Sky", "North")]) - zero
    assert np.allclose(axes @ axes.T, np.eye(3), atol=1e-5)
    triangles = {}
    for name in sorted(PARTS):
        obj = objects[name]
        mesh = obj.data
        assert list(mesh.uv_layers.keys()) == ["Finish", "Irradiance"]
        assert mesh.color_attributes["Tint"].domain == "CORNER"
        assert not obj.animation_data and not obj.modifiers
        assert min(p.area for p in mesh.polygons) > 1e-10
        points = vec([obj.matrix_world @ v.co for v in mesh.vertices])
        index = np.asarray([p.vertices[:] for p in mesh.polygons])
        triangles[name] = ((points-zero) @ axes.T)[index]
        assert np.isfinite(triangles[name]).all()
    count = sum(len(t) for t in triangles.values())
    assert count <= 3500
    print(f"PASS round trip: {len(triangles)} batches, {count} triangles, survey axes, tint and both UV sets")
    return triangles


def tree(triangles):
    corners = triangles.reshape(-1, 3)
    indices = np.arange(len(corners)).reshape(-1, 3)
    return BVHTree.FromPolygons(corners.tolist(), indices.tolist(), all_triangles=True)


def serialized_nodes():
    docs = parse_scene((ASSETS / "Scenes/Workshop_LostLimb.unity").read_text())
    result = {}
    for node in docs.values():
        if node.kind != 4 or "m_GameObject:" not in node.fields:
            continue
        name = docs[node.ref("m_GameObject")].attr("m_Name")
        def xyz(field):
            return vec([float(v) for v in re.findall(r"[xyz]: ([^,}]+)", node.attr(field))])
        result.setdefault(name, []).append((xyz("m_LocalPosition"), xyz("m_LocalScale")))
    return result


def validate(tri):
    code = (ART.parents[1] / "WorkshopHardware.cs").read_text()
    activity = (ART.parents[1] / "WorkshopActivity.cs").read_text()
    def vector(key, source=code):
        values = source.split(key+" = new Vector3(")[1].split(")")[0]
        return vec([float(value.strip().rstrip("f")) for value in values.split(",")])

    bench = vector("bench.localPosition")
    guard = vector("guard.localPosition")
    assert np.allclose(vector("hinge.localPosition"), HINGE)
    assert np.allclose(vector("contact.localPosition"), CONTACT)
    assert "bench.localRotation = Quaternion.Euler(0f, -90f, 0f)" in code
    assert "const float Raised = 76f;" in activity
    assert np.allclose(bench, (.31, .981, -17.83))
    south = rotation(yaw=-90)
    nodes = serialized_nodes()
    surface, size = nodes["Assembly surface"][0]
    cell = nodes["Guarded drilling cell | machine isolation"][0][0]
    post, dims = max(nodes["Front guard post"], key=lambda pair: pair[0][0])
    assert abs((cell+post-guard)[2] - dims[2]*.5) < 1e-5
    assert abs((cell+post-guard)[0]) < 1e-5
    assert abs(guard[1]-cell[1]-post[1])+.14 < dims[1]*.5

    bed = tree(tri["Pin bed"])
    leaf = tri["Ridge bracket"]
    # Ignore the captive axle inside its sleeve. Test the web, holes and handle.
    moving = leaf[leaf[:, :, 2].min(axis=1) < -.02]
    south_points = [tri["Pin bed"].reshape(-1, 3)]
    for degrees in np.linspace(0, 76, 153):
        turn = rotation(pitch=degrees)
        # At rest the undersides touch the locator shoulders. Allow 0.01 mm for contact.
        pose = moving @ turn.T + HINGE
        assert not bed.overlap(tree(pose + Y*.00001)), f"Binding at {degrees} degrees"
        if degrees in (0, 76):
            # Desktop eye and two hand rays aimed at the visible roll. Confirm the first
            # surface hit on the exported geometry lies inside the runtime trigger.
            assembly = tree(np.vstack((tri["Pin bed"], leaf @ turn.T + HINGE)))
            pick = turn @ vec((0, .026, -.153)) + HINGE
            for eye in ((1.21, 1.62, -17.83), (1.03, 1.21, -17.74), (1.03, 1.21, -17.92)):
                origin = south.T @ (vec(eye) - bench)
                hit, _, _, distance = assembly.ray_cast(origin, pick - origin, 1.55)
                assert hit is not None and distance <= 1.55
                relative = turn.T @ (vec(hit) - HINGE)
                assert np.all(np.abs(relative - vector("grip.center", activity)) <
                              vector("grip.size", activity)*.5), f"Handle occluded at {degrees}: {relative}"
        south_points.append((leaf.reshape(-1, 3) @ turn.T) + HINGE)
    south_points = np.vstack(south_points) @ south.T + bench
    assert np.ptp(south_points[:, [0, 2]], axis=0).max() <= .27
    assert np.all(np.abs((south_points-surface)[:, [0, 2]]) < size[[0, 2]]*.5)
    assert abs(south_points[:, 1].min() - surface[1] - size[1]*.5) < .0011
    paper, paper_size = nodes["Inspection drawing"][0]
    vice = min(p[0][2] for p in nodes["bench_vice_01"])
    assert south_points[:, 2].max() < paper[2] - paper_size[2]*.5
    assert south_points[:, 2].min() > vice+.53*.5
    print("PASS 153 bracket poses, table footprint, drawing, vice and six endpoint reach samples")

    housing = tree(tri["Contact case"])
    north = [tri["Contact case"], tri["Pilot strip"]]
    for angle in range(0, -43, -1):
        arm = tri["Contact arm"] @ rotation(roll=angle).T + CONTACT
        assert not housing.overlap(tree(arm)), f"Contact arm clash at {angle}"
        north.append(arm)
    points = np.vstack(north).reshape(-1, 3) + guard
    assert tri["Contact case"][:, :, 2].min() < (tri["Contact arm"][:, :, 2].min() + CONTACT[2])
    assert points[:, 1].min() > cell[1]+nodes["Electrical isolator"][0][0][1]+.165
    assert np.all(np.abs((points-cell)[:, 0]) < 1.65-.035)
    routine = (ASSETS / "Scripts/ScenarioRoutine.cs").read_text()
    for station, key in ((1, "counterProp"), (2, "otherItem")):
        pickup = vector(key, routine.split("case 3:")[station])
        # Existing 25 cm spanners at the fitting bench and cell, with room for a hand.
        assert np.linalg.norm(points - pickup, axis=1).min() > .4
    print("PASS 43 contact poses, guard mount, boundary, isolator and spanner clearance")

    samples = list(patient_marks(3))
    for chain in paths(3):
        for a, b in zip(chain, chain[1:]):
            samples.extend(np.linspace(a, b, 128))
    # Conservative plan-view distance to the outer rectangle swept by each fixture.
    feet = vec(samples)[:, (0, 2)]
    for group in (south_points, points):
        bounds = group[:, (0, 2)]
        distance = np.linalg.norm(feet - np.clip(feet, bounds.min(axis=0), bounds.max(axis=0)), axis=1)
        assert min(distance) > .48
        print(f"PASS {len(feet)} mark/route samples, nearest plan-view clearance {min(distance):.3f} m")


if __name__ == "__main__":
    validate(read_model())
