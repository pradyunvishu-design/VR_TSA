"""Read the café lead, scene-bound clips and actual trainer guard from the project FBXs."""

import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector
from offsets import ROOT, trainer_offset

sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / "scripts/SurveyFit"))
from probe import CAST, DEFAULT_OUTPUT, Patch, load, pose

# isort: split
from clearance import clear_torso
from instruments import material, transform
from rig import coords
from worker import KIT, UP, basis

OUT = ROOT / "tmp/cast-interaction-review"
FRONT = Vector((0.0, -1.0, 0.0))


class Trainer:
    """Cap off, with the guard seated as it is during the simulated hold."""

    def __init__(self):
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(KIT / "epinephrine.fbx"), use_anim=False)
        items = {o.name.split(".")[0]: o for o in set(bpy.context.scene.objects) - before}
        points = {k: np.asarray(o.matrix_world.translation) for k, o in items.items()}
        origin = points["Origin"]
        axes = np.column_stack([points[k] - origin for k in ("Right", "Up", "Forward")])
        space = np.linalg.inv(transform(axes, origin))
        target = (space @ np.r_[points["Contact"], 1.0])[:3]
        self.parts = []
        for key in ("Body", "Guard", "Cap"):
            obj = items[key]
            # PresentAt subtracts the tip position in tool space. This cancels
            # the held offset at Grip and preserves the authored guard axis.
            rest = transform(np.eye(3), -target) @ space @ np.asarray(obj.matrix_world)
            if key == "Guard":
                points = coords(obj.data) @ rest[:3, :3].T + rest[:3, 3]
                self.rim = points[points[:, 2] >= -0.005]
                assert abs(self.rim[:, 2].max()) < 0.00001 and len(self.rim) > 100
            self.parts.append((obj, rest))
            obj.parent = None
            obj.hide_render = key == "Cap"
            obj.data.materials.clear()
            obj.data.materials.append(material())

    def place(self, target, outward):
        # FBX-to-world handedness and the spread of equipment alignment
        # markers match scripts/PressureFit/instruments.py.
        frame = transform(basis(UP, outward), target)
        for obj, rest in self.parts:
            pose = frame @ rest
            assert np.linalg.det(pose[:3, :3]) > 0
            obj.matrix_world = Matrix(pose)
        bpy.context.view_layer.update()

    def measure(self, cloth, target, outward):
        """Smallest signed separation along the device axis, in millimetres."""
        rim = self.rim @ basis(UP, outward).T + np.asarray(target)
        shortest = float("inf")
        for vertex in rim:
            start = Vector(vertex) + outward * 0.18
            hit, _, _, distance = cloth.ray_cast(start, -outward, 0.4)
            assert hit is not None, "Missed the outside of the trouser leg"
            shortest = min(shortest, distance)
        return 1000 * (shortest - 0.18)


class CafeLead:
    def __init__(self, name, source):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.name = name
        self.height = CAST[name][1]
        self.rig, body = load(DEFAULT_OUTPUT / (name + ".fbx"))
        self.levels = body["Body_LOD0"], body["Body_LOD1"]
        self.levels[1].hide_render = True
        self.driver, extra = load(source, True)
        for obj in extra.values():
            obj.hide_render = True
        self.actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}
        self.trainer = Trainer()
        self.surfaces = [
            Patch(np.asarray([t.vertices[:] for t in o.data.loop_triangles])) for o in self.levels
        ]
        self.radius, self.front = trainer_offset(name, self.height, cafe_lead=True)
        self.original, self.original_front = trainer_offset(name, self.height, cafe_lead=False)

    def sample(self, take, frame):
        pose(self.rig, self.driver, self.actions[take], frame)
        clear_torso(self.rig, self.height, None)
        bpy.context.view_layer.update()
        joints = self.rig.pose.bones
        right = joints["Thigh_R"].head
        outward = right - joints["Thigh_L"].head
        outward.z = 0
        outward.normalize()
        assert outward.length > 0.99
        base = (right + joints["Shin_R"].head) * 0.5 + FRONT * self.front
        return base, outward

    def measure(self, base, outward):
        graph = bpy.context.evaluated_depsgraph_get()
        for obj, triangles in zip(self.levels, self.surfaces, strict=True):
            cloth = triangles(coords(obj.evaluated_get(graph).data))
            original = base + FRONT * (self.original_front - self.front)
            old = self.trainer.measure(cloth, original + outward * self.original, outward)
            new = self.trainer.measure(cloth, base + outward * self.radius, outward)
            yield old, new
