"""Independent geometry for route sampling. Read Unity scenes, authored boundaries and shipped FBXs."""
from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
import json
import re
import subprocess
import sys

import bpy
import numpy as np
from embreex import rtcore_scene
from embreex.mesh_construction import TriangleMesh

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
from InputReview.check import (Scene, read, marks, DEFAULT, CASES, SCRIPTS, REF, POLICY, qa, vector,
                               NORTH, SOUTH, SNOW, DECK, OUTER, INNER, BACKING)

ASSETS = SCRIPTS.parent
UP = np.array((0., 1., 0.))
# Positions use Unity metres. The origin of each display is at the centre of its footprint.
STATIONS = [
    ("ProgressConsole", (-5.325, 0., -1.462), -44,
     [((0, .395, 0), (2.37, .79, .88)), ((0, 1.48, -.086), (2.30, 1.38, .44))]),
    ("EquipmentCounter", (5.325, 0., -1.462), 44,
     [((0, .44, 0), (2.44, .88, .90)), ((.780, 1.171, .316), (.80, .582, .12))])
]


def compile_policy(work):
    qa.WORK = Path(work)
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    exe = qa.WORK / "RouteProbes.dll"
    qa.compile_cs(exe, [POLICY, HERE / "FloorProbes.cs"], refs, [], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
        "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
    return exe


def support(dll, room, points, detail=False):
    """Check expected contact + all eight foot samples. Skip steep deck edges."""
    angles = np.arange(8) * np.pi / 4
    offsets = np.zeros((9, 3))
    offsets[1:, 0] = np.cos(angles)*.21
    offsets[1:, 2] = np.sin(angles)*.21
    probes = points[:, None] + offsets
    lines = []
    for i, (x, _, z) in enumerate(probes.reshape(-1, 3)):
        kind = "centre" if i%9 == 0 else "support"
        name, y = room.floor(x, z)
        lines.append(f"{room.index}\t{name}\t{x:.6f}\t{y:.6f}\t{z:.6f}\t{kind}\n")
    run = subprocess.run([str(qa.DOTNET), str(dll)], input="".join(lines), text=True, capture_output=True,
                         check=True, cwd=dll.parent, env=qa.environment())
    assert len(run.stdout) == len(lines)
    result = np.frombuffer(run.stdout.encode(), dtype=np.uint8).reshape(-1, 9)
    return result if detail else (result == ord("1")).all(axis=1)


def scenes():
    build = read(DEFAULT / "ProjectSettings/EditorBuildSettings.asset")
    paths = re.findall(r"enabled: 1\s+path: (.+?\.unity)", build)[:7]
    assert [Path(path).stem for path in paths] == ["TrainingHub", *[c[0] for c in CASES], "FIRST180_Lobby"]
    return [Scene(DEFAULT / path) for path in paths]


def ancestors(scene, go):
    while go in scene.transforms:
        yield go
        parent = REF.match(scene.transforms[go].attr("m_Father"))[1]
        if parent == '0':
            break
        go = scene.docs[parent].ref("m_GameObject")


def rotation(yaw):
    c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def art(index):
    if index == -1:
        yield "GalleryArt/Gallery", np.eye(3), np.zeros(3)
        for name, anchor, yaw, _ in STATIONS:
            yield "ExhibitArt/" + name, rotation(yaw), np.array(anchor)
        return
    text = read(SCRIPTS / "Places/VenueDesign.cs")
    names = re.findall(r'\("(\w+)", [-.\d]+f, [-.\d]+f, [-.\d]+f, new Color\(', text)
    assert len(names) == 5
    yield "Places/" + names[index], np.eye(3), np.zeros(3)


def visuals(index):
    for path, transform, anchor in art(index):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(ASSETS / "Resources" / (path + ".fbx")))
        objects = bpy.data.objects
        origin = np.array(objects["Survey Origin"].matrix_world.translation)
        basis = np.array([np.array(objects["Survey " + k].matrix_world.translation)-origin
                          for k in ("East", "Sky", "North")])
        assert np.allclose(basis @ basis.T, np.eye(3), atol=1e-5)
        for obj in objects:
            if obj.type != "MESH":
                continue
            mesh = obj.data
            vertices = np.empty((len(mesh.vertices), 3), np.float32)
            tri = np.empty((len(mesh.loop_triangles), 3), np.int32)
            mesh.vertices.foreach_get("co", vertices.ravel())
            mesh.loop_triangles.foreach_get("vertices", tri.ravel())
            m = np.array(obj.matrix_world)
            world = (vertices @ m[:3, :3].T + m[:3, 3] - origin) @ basis.T @ transform.T + anchor
            yield world[tri]


def norm(delta):
    return np.linalg.norm(delta, axis=-1)


def unit(delta):
    return delta / np.maximum(norm(delta)[..., None], 1e-8)


# Six faces of a local [-1,1] box, with each side split into two triangles.
CORNERS = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)])
FACES = np.array([tri for a, b, c, d in
                  ((0,1,3,2), (4,5,7,6), (0,4,5,1), (2,6,7,3), (0,2,6,4), (1,3,7,5))
                  for tri in ((a,b,c), (a,c,d))])


@dataclass
class Box:
    name: str
    center: np.ndarray
    half: np.ndarray
    axes: np.ndarray
    trigger: bool = False

    @property
    def vertices(self):
        return self.center + (CORNERS * self.half) @ self.axes.T

    def blocked(self, feet):
        # Use a square-ended 1.95 m approach volume and 3 cm radial slack.
        low, high = self.vertices[:, 1].min(), self.vertices[:, 1].max()
        relevant = (feet[:, 1] + .024 < high) & (feet[:, 1] + 1.95 > low)
        if abs(self.axes[1,1]) > .99999:
            delta = np.abs((feet-self.center) @ self.axes)-self.half
        else:
            # Conservative for any tilted body.
            delta = np.abs(feet-self.center) - np.abs(self.axes) @ self.half
        return relevant & (norm(np.maximum(0, delta[:, [0, 2]])) <= .28)

    def near_surface(self, rays):
        # Stop just before the box's near face at a centre-directed approach.
        offset = rays - self.center
        proportion = np.max(np.abs(offset @ self.axes) / self.half, axis=1)
        return self.center + offset / proportion[:, None] + unit(offset)*.003


def boundary(name, center, size, yaw=0., trigger=False):
    return Box(name, np.asarray(center, float), np.asarray(size, float)/2, rotation(yaw), trigger)


def furniture(index):
    source = read(SCRIPTS / "Places/VenueSeats.cs")
    seat_section = source.split(f"case {index}:")[1].split("};")[0]
    for args in re.findall(r'Seat\(([-.f\d, ]+), "', seat_section):
        x, _, z, look_x, look_z = [float(n.strip().removesuffix("f")) for n in args.split(",")]
        yield boundary("Seated visitor", (x, .78, z), (.72, 1.56, .72))
        if index in (2, 3):
            yield boundary("Staff chair", (x, .475, z), (.526, .95, .555))
        if index == 4:
            cx, _, cz = np.array([x, 0, z])-.066 * unit(np.array([look_x-x, 0., look_z-z]))
            yield boundary("Rest bench", (cx, .466, cz), (2.48, .932, .651), 0 if look_x == x else 90)

    routine = read(SCRIPTS / "RoutineStations.cs")
    assert "new Vector3(-8f, 0f, -16.1f)" in routine
    yield boundary("Public counter", (-8., .46, -16.1), (.67, .92, 1.31))
    for stage, label, x, z in ((1,"Tray return",-6.87,5.42), (2,"Parcel dispatch",-6.52,1.36),
                                (2,"Parcel sorting trolley",6.9,3.48)):
        if index == stage:
            assert 'Cart("' + label + '"' in routine
            yield boundary(label,(x,.47,z),(1.70,.94,.79))
    if index == 4:
        # Display-only geometry. Reserve its footprint and sight lines separately from the physics query.
        yield boundary("Register",(-6.89,.6375,-.24),(.82,1.275,.46))
        yield boundary("Trail map",(4.,.915,3.32),(1.56,1.83,.5))

    # Read the existing Unity boundary literals and expand its simple foreach loops.
    if index in (0, 1):
        assert 'new Vector3(-8.66f, .744f, -19.04f)' in source and 'PramYaw = 8f' in source
        yield boundary("Pram", (-8.66, .52, -19.04), (.638, 1.04, 1.17), 8)
    section = re.split(r"\n            if \(id == \d\)\n", source.split("void Solid(", 1)[1])[index+1]
    loops = {"x": [], "z": [], "side": []}
    for line in section.splitlines():
        loop = re.search(r"foreach \(\w+ (\w+) in new\[\] \{ (.+) \}", line)
        if loop:
            loops[loop[1]] = [float(v.strip().removesuffix('f')) for v in loop[2].split(',')]
        match = re.search(r'Solid\("([^"]+)", (.+)\);$', line)
        if match and match[1] not in ("Staff chair", "Rest bench"):
            def values(arg):
                arg = arg.strip()
                if arg in loops:
                    return loops[arg]
                if '*' in arg:
                    left, right = arg.split('*')
                    return [a*b for a in values(left) for b in values(right)]
                return [float(arg.removesuffix('f'))]
            coords = [values(arg) for arg in match[2].split(',')]
            for x in coords[0]:
                for z in coords[1]:
                    w, h, d, *yaw = [v[0] for v in coords[2:]]
                    yield boundary(match[1], (x, h/2, z), (w, h, d), *yaw)
        spruce = re.search(r'^\s*Spruce\(([-.\d]+)f, ([-.\d]+)f\);', line)
        if spruce:
            yield boundary("Spruce", (float(spruce[1]), .765, float(spruce[2])), (1.53, 1.53, 1.64))


def lanes(index):
    """Cover every programmed walking lane at once as a stress case. Do not animate the actors."""
    import itertools
    def coords(text):
        return [(float(x), float(z)) for x,z in re.findall(
            r'(?:Floor|GalleryPoint)\(([-.\d]+)f?,\s*([-.\d]+)f?\)', text)]
    if index == -1:
        plan = read(SCRIPTS / "Gallery/GalleryVisits.cs").split("Lanes =",1)[1].split("};",1)[0]
        for i, path in enumerate(plan.split("new[]")[1:]):
            points = coords(path)
            assert points
            if len(points) == 1:
                points += points
            yield from itertools.pairwise(points)
    else:
        routine = read(SCRIPTS / "ScenarioRoutine.cs")
        wings = [coords(line) for line in routine.splitlines() if 'Service("' in line or 'Visitor("' in line]
        assert len(wings)==10 and all(len(pair)==2 for pair in wings)
        yield from wings[2*index:2*index+2]
        south = read(SCRIPTS / "ScenarioRoutine.Crowd.cs")
        public = [coords(line) for line in south.splitlines() if line.lstrip().startswith("Add(")]
        assert len(public)==7 and all(len(pair)==2 for pair in public)
        yield from public


def lane_reserve(index):
    for start,end in lanes(index):
        left,right = np.r_[start[0],0.,start[1]],np.r_[end[0],0.,end[1]]
        dx,_,dz = right-left
        yield boundary("Visitor lane", (left+right)/2+.95*UP, (.60,1.90,norm(right-left)+.60),
                       np.degrees(np.arctan2(dx,dz)))


class Rays:
    def __init__(self, geometry):
        self.bvh = rtcore_scene.EmbreeScene()
        data = np.ascontiguousarray(np.concatenate(geometry), np.float32)
        self.count = len(data)
        TriangleMesh(self.bvh, data)

    def clear(self, eyes, targets):
        if not len(eyes):
            return np.empty(0, bool)
        delta = targets - eyes
        distances = self.bvh.run(np.ascontiguousarray(eyes, np.float32),
                                 np.ascontiguousarray(unit(delta), np.float32), query="DISTANCE")
        return distances > norm(delta)-.0005


class Room:
    def __init__(self, index, all_scenes):
        self.index = index
        main = all_scenes[index+1]
        self.spawn = np.array(main.ownership(index))
        self.name = main.name
        self.floors, self.targets, self.carts = {}, {}, []
        self.boxes = list(self.serialized(main))
        if index < 0:
            gallery = all_scenes[-1]
            gallery.ownership(None)
            self.boxes.extend(self.serialized(gallery))
            self.boxes.extend(self.hub(gallery))
            self.marks = []
        else:
            self.marks = marks()[index]
            self.boxes.extend(furniture(index))
            # Stress the three simultaneous patients by reserving every possible mark at once.
            for j, (x, z) in enumerate(self.marks):
                self.boxes.append(boundary(f"patient {j+1}", (x, .93, z), (.79, 1.86, .60)))
            assert len(self.carts) == 2 and "return" in self.targets
        self.boxes.extend(lane_reserve(index))
        self.physics = Rays([box.vertices[FACES] for box in self.boxes if not box.trigger])
        self.art = Rays(list(visuals(index)))

    def floor(self, x, z):
        if self.index == -1:
            label = INNER if np.hypot(x,z-4.) <= 12.9 else OUTER
        elif self.index == 4 and abs(x+5.) <= 2.55 and abs(z-4.02) <= 2.93:
            label = DECK
        else:
            label = NORTH if z >= -10. else SNOW if self.index == 4 else SOUTH
        return label, self.floors[label]

    def serialized(self, scene):
        tools = {d.ref("m_GameObject"): d.attr("actionId") for d in scene.components(114, "TreatmentTool")}
        for name, center, half in scene.low_tops():
            if name in (NORTH, SOUTH, SNOW, DECK, INNER, OUTER, BACKING):
                self.floors[name] = center[1] + half[1]
        for collider in scene.components(64):
            assert scene.world(collider.ref("m_GameObject"))[1][1] > 5
        for kind in (65,135,136):
            for d in scene.components(kind):
                go = d.ref("m_GameObject")
                name = scene.docs[go].attr("m_Name")
                parents = list(ancestors(scene, go))
                if name in self.floors or scene.docs[parents[-1]].attr("m_Name").startswith("Patient "):
                    continue
                m, position, _ = scene.world(go)
                m = np.array(m)
                center = position + m @ vector(d.attr("m_Center"))
                if kind == 65:
                    size = vector(d.attr("m_Size"))
                else:
                    size = [float(d.attr("m_Radius"))*2]*3
                    if kind == 136:
                        size[int(d.attr("m_Direction"))] = float(d.attr("m_Height"))
                scale = norm(m.T)
                box = Box(name, center, scale*size*.5, m/scale, d.attr("m_IsTrigger") == "1")
                if name == "Instrument worktop":
                    self.carts.append(center+UP*(box.half[1]+.002))
                if name == "Return portal":
                    self.targets["return"] = box
                for parent in parents:
                    if parent in tools:
                        action = tools[parent]
                        if action == "epinephrine":  # Placed on the patient at runtime.
                            break
                        prefix = "north " if center[2] > -10 else "south "
                        self.targets[prefix + action] = box
                yield box

    def hub(self, scene):
        for j, (_, title, _) in enumerate(CASES):
            go, = [go for go in scene.transforms if scene.docs[go].attr("m_Name") == f"{j+1:02} - {title}"]
            m, origin, _ = scene.world(go)
            m = np.array(m)
            assert np.allclose(m, rotation((j-2)*29), atol=1e-5)
            entrance = Box(title, origin + m @ (0.,1.2,-.8), np.array((1.5,1.2,1.)), m, True)
            self.targets[title] = entrance
            yield entrance
        for name, anchor, yaw, shapes in STATIONS:
            for pos, size in shapes:
                box = boundary(name, rotation(yaw) @ pos + anchor, size, yaw)
                self.targets[name] = box
                yield box
