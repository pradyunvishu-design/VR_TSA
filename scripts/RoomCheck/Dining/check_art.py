"""Reimport both FBXs and probe the actual tray, food, queue and sightline geometry offline."""
import argparse
import re
from types import SimpleNamespace

import bpy
import numpy as np
from service_art import ASSETS, SCRATCH, design
from geometry import OUT, ASSETS as PRACTICE, vec, rotation, unit
from baker import tracer
from check_places import patient_marks, sample_clearance
from preview import Preview, texture


def read(obj):
    """Triangle corners in the same metric convention as the Places CPU renderer."""
    m = obj.data
    assert m.uv_layers.keys() == ["Finish", "Irradiance"] and m.color_attributes["Tint"].domain == "CORNER"
    # FBX uses right-handed coordinates, so undo the exporter winding swap as well.
    corners = np.array([p.loop_indices[:] for p in m.polygons])[:, [0, 2, 1]].reshape(-1)
    to_unity = lambda a: a[:, [0, 2, 1]] * vec((-1, 1, -1))
    positions = to_unity(vec([v.co for v in m.vertices]))[[loop.vertex_index for loop in m.loops]]
    normals = to_unity(vec([n.vector for n in m.corner_normals]))
    uv = [vec([p.uv for p in layer.data]) for layer in m.uv_layers]
    colors = vec([c.color_srgb for c in m.color_attributes["Tint"].data])
    return np.column_stack((positions, normals, *uv, colors))[corners].reshape(-1, 3, 14)


def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    art = design()
    bpy.ops.wm.fbx_import(filepath=str(ASSETS / (art.name + ".fbx")))
    pieces = {o.name: read(o) for o in bpy.data.objects if o.type == "MESH"}
    for name, mark in zip(("Origin", "East", "Sky", "North"), ((0,0,0), (-1,0,0), (0,0,1), (0,-1,0))):
        assert np.allclose(bpy.data.objects["Survey " + name].location, mark, atol=.0001)
    assert set(pieces) == {f.piece for f in art.faces}
    for label, data in pieces.items():
        faces = [f for f in art.faces if f.piece == label]
        original = np.concatenate([f.pts for f in faces])
        assert len(data) == sum(len(f.pts)-2 for f in faces)
        assert np.isfinite(data).all()
        assert set(np.rint(data[:,0,-1]*16).astype(int)) == {f.finish for f in faces}
        for extreme in (np.min, np.max):
            assert np.allclose(extreme(original, axis=0), extreme(data[:,:,:3], axis=(0,1)), atol=.0001)
    print(f"PASS {len(pieces)} FBX groups, {sum(map(len,pieces.values())):,} triangles, bounds, axes, UVs and finishes")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(OUT / "RelayHall.fbx"))
    room = {o.name: read(o) for o in bpy.data.objects if o.type == "MESH"}
    return pieces, room


def put(pieces, name, at, yaw=0, scale=1):
    data = pieces[name].copy()
    data[:,:,:3] = data[:,:,:3] @ rotation(yaw).T * scale + vec(at)
    data[:,:,3:6] = data[:,:,3:6] @ rotation(yaw).T
    return data


def dish(name, length, yaw, at):
    """The existing RoutineProps uses a centred, uniformly scaled Kenney OBJ."""
    base = PRACTICE / "Art/Interiors/Food"
    lines = (base / (name + ".obj")).read_text().splitlines()
    def values(prefix):
        return vec([list(map(float, s.split()[1:])) for s in lines if s.startswith(prefix+" ")])
    p = (values("v") * vec((-1,1,1))) @ rotation(yaw).T
    p = (p - (p.max(axis=0)+p.min(axis=0))*.5) * (length / np.ptp(p, axis=0).max())
    uv = values("vt")
    from PIL import Image
    palette = np.asarray(Image.open(base / "Palette.png").convert("RGB"))
    colors = palette[((1-uv[:,1])*palette.shape[0]).astype(int), (uv[:,0]*palette.shape[1]).astype(int)]
    data = []
    for line in lines:
        if not line.startswith("f "):
            continue
        indices = np.array([list(map(int, token.split("/"))) for token in line.split()[1:]])-1
        tri = p[indices[::-1,0]] + at
        normal = unit(np.cross(tri[1]-tri[0],tri[2]-tri[0]))
        face = np.zeros((3,14), np.float32)
        face[:,:3], face[:,3:6] = tri, normal
        face[:,10:13] = colors[indices[0,1]] * ((.67+.31*max(0,normal[1]))/255)
        data.append(face)
    return vec(data)


def check_meal(pieces):
    import trimesh
    at = vec((3.46,.02574,-20.68))
    plate = dish("plate-rectangle", .34, 0, at)
    sandwich = dish("sandwich", .16, 28, at + vec((0,.061,0)))
    fruit = put(pieces, "Clementine", at + vec((.092,.044,-.059)))
    low = fruit[:,:,1].min()
    for dish_mesh, expected in ((plate, .039), (sandwich, .041)):
        vertices = dish_mesh[:,:,:3].reshape(-1,3)
        model = trimesh.Trimesh(vertices, np.arange(len(vertices)).reshape(-1,3), process=False)
        center = at + vec((.092,.044,-.059))
        distance = trimesh.proximity.closest_point_naive(model, [center])[1][0]
        assert distance > expected - .001, (distance, expected)
    assert abs(low - (at[1]+.006)) < .001
    print("PASS fruit bed height within 1 mm and space beside the shared sandwich")
    sleeve = put(pieces, "Sandwich sleeve", at)
    assert abs(sleeve[:,:,1].max() - sandwich[:,:,1].min()) < .001
    return [plate, sandwich, fruit, sleeve]


def measure(pieces, room):
    code = (ASSETS.parent / "DiningActivity.cs").read_text()
    stations = []
    for pos, angle in re.findall(r"FoodPass\(new Vector3\((.*?)\), (.*?)f\);", code):
        at = vec([float(n.rstrip("f")) for n in pos.split(", ")])
        stations.append((at, float(angle)))
    assert len(stations) == 2
    shelf = re.search(r'Place\("Enamel tray", new Vector3\((.*?)\), -90f', code)[1]
    returned = vec([float(n.rstrip("f")) for n in shelf.split(", ")])
    placements = [put(pieces, name, (0,0,0)) for name in pieces if name.endswith("queue")]
    assert all(.005 < group[:,:,1].min() and group[:,:,1].max() < .012 for group in placements)
    targets = []
    for at, yaw in stations:
        right, front = rotation(yaw)[:,0], rotation(yaw)[:,2]
        placements.append(put(pieces, "Order rail", at, yaw))
        for side in (1, -1):
            center = at + right * .15 * side + vec((0,.016,0))
            meal = put(pieces, "Market roll" if side == 1 else "Garden roll", center, yaw + (4 if side == 1 else -5))
            if side == 1:
                targets.append((center + vec((0,.052,0)), -front, meal))
            placements.append(meal)
        placements.append(put(pieces, "Enamel tray", at + right*.531, yaw, .77))
    tray = put(pieces, "Enamel tray", returned, -90)
    placements.append(tray)
    targets.append((returned + vec((0,.015,0)), vec((1,0,0)), tray))

    env = tracer(np.concatenate([group[:,:,:3] for group in room.values()]))
    probes = 0
    for center, out, surface in targets:
        assert min(np.linalg.norm((mark-center)[[0,2]]) for mark in patient_marks(1)) > 3
        item = tracer(surface[:,:,:3])
        # Existing west return has a taller, solid boundary at x=-8.8. Rays need an exposed lip.
        if out[0] == 1:
            assert center[0] > -8.80 and center[0] < -8.756
        for level in (1.08, 1.32, 1.64, 1.83):
            for side in (-.24, 0, .24):
                eye = center + out * .95 + np.cross(out, vec((0,1,0))) * side
                eye[1] = level
                ray = unit(center-eye)
                def distance(mesh):
                    return mesh.run(vec([eye]), vec([ray]), query="INTERSECT", output=1)["tfar"][0]
                reach = distance(item)
                assert 0 < reach < 1.65 and reach < distance(env), (center, eye, reach, distance(env))
                probes += 1
    print(f"PASS {probes} nominal hand and head sightlines into 3 controls, 8 mark separations per control")
    placements.extend([
        put(pieces, "Enamel tray", (-3.704,.76,3.05), 90, .69),
        put(pieces, "Market roll", (-3.704,.78,3.05), 83),
        put(pieces, "Garden roll", (6.29,1.185,7.407)),
        put(pieces, "Market roll", (-6.33,.953,5.638)),
        put(pieces, "Garden roll", (-8.02,.943,-16.592)),
    ])
    # Feed the shared route verifier reimported triangles. Include every possible
    # pickup shelf simultaneously, even though only two are occupied per visit.
    class CombinedHall:
        def triangles(self):
            batches = [(k,v) for k,v in room.items() if not k.startswith("Glass ")]
            batches += [("Service", group) for group in placements]
            links = [(SimpleNamespace(piece=k), 0) for k,v in batches for _ in v]
            return np.concatenate([v[:,:,:3] for k,v in batches]), links

    sample_clearance(CombinedHall(), 1)
    return placements


def render(room, additions):
    from PIL import Image, ImageDraw, ImageFont
    from math import radians, tan
    camera = Preview.__new__(Preview)
    camera.design = design()
    camera.grain = texture(OUT / "Surface Grain.png")
    camera.print = texture(OUT / "RelayHall Print.png")
    camera.bounce = texture(OUT / "RelayHall Bounce.png")
    batches = [group for name,group in room.items() if not name.startswith("Glass ")]
    data = np.concatenate(batches + additions)
    camera.rays = tracer(data[:,:,:3])
    camera.geometry = data[:,:,3:-1]
    camera.kind = np.rint(data[:,0,-1]*16).astype(int)
    camera.glass = None
    SCRATCH.mkdir(exist_ok=True, parents=True)
    for label,eye,focus,fov in (
        ("Grill", (-5.62,1.59,-23.91), (-6.0,1.14,-24.68), 68),
        ("Return", (-7.69,1.51,-6.16), (-9.16,1.27,-6.49), 88),
        ("Queue", (.03,1.67,1.16), (0,1.15,6.61), 98),
        ("Hot", (-6.57,1.62,6.52), (-6.23,1.28,7.48), 71),
        ("Meal", (3.24,.39,-21.02), (3.46,.07,-20.68), 49),
    ):
        width,height = 960,540
        forward = unit(vec(focus)-vec(eye))
        right = unit(np.cross(vec((0,1,0)), forward))
        up = np.cross(forward,right)
        pixels = np.empty((height,width,3), np.uint8)
        for i in range(0,height,30):
            y,x = np.mgrid[i:i+30,:width]
            scale = tan(radians(fov*.5))/width
            dirs = forward + (2*x+1-width).reshape(-1,1)*scale*right + (height-2*y-1).reshape(-1,1)*scale*up
            pixels[i:i+30] = camera.pixels(vec(eye),unit(vec(dirs))).reshape(30,width,3)
        proof = Image.new("RGB",(width,height+34),"#172325")
        proof.paste(Image.fromarray(pixels))
        ImageDraw.Draw(proof).text((14,height+10), label.upper()+"   /   OFFLINE FBX PREVIEW   /   NO UNITY CAPTURE",
                                   font=ImageFont.load_default(size=13), fill="#ebebdc")
        proof.save(SCRATCH / f"{label}.jpg", quality=93, subsampling=0)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true")
    args = parser.parse_args()
    pieces, venue = load()
    additions = measure(pieces, venue)
    meal = check_meal(pieces)
    if args.preview:
        render(venue, additions + meal)
