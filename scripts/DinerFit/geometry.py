"""Reimport the diner cast, room-specific motion and desktop responder glove meshes."""

import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tmp/cast-interaction-review/diner"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/DinerFit"
sys.path.insert(0, str(ROOT / "scripts/SurveyFit"))
from probe import CAST, DEFAULT_OUTPUT, Patch, bend_pose, load, pose, scene

# isort: split
from FirstContact.check import diner_settings
from instruments import material, transform
from rig import coords
from worker import KIT, UP, basis

X = Vector((1.0, 0.0, 0.0))
FRONT = Vector((0.0, -1.0, 0.0))


def tilt(pitch, yaw):
    """Unity Quaternion.Euler(pitch,yaw,0) in the local equipment frame."""
    return np.asarray(Matrix.Rotation(np.radians(yaw), 3, "Y")) @ np.asarray(
        Matrix.Rotation(np.radians(pitch), 3, "X")
    )


class Glove:
    def __init__(self, key):
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(KIT / (key + ".fbx")), use_anim=False)
        items = {o.name.split(".")[0]: o for o in set(bpy.context.scene.objects) - before}
        assert [k for k, o in items.items() if o.type == "MESH"] == ["Body"]
        points = {k: np.asarray(o.matrix_world.translation) for k, o in items.items()}
        origin = points["Origin"]
        axes = np.column_stack([points[k] - origin for k in ("Right", "Up", "Forward")])
        space = np.linalg.inv(transform(axes, origin))
        contact = (space @ np.r_[points["Contact"], 1.0])[:3]
        grip = (space @ np.r_[points["Grip"], 1.0])[:3]
        obj = self.body = items["Body"]
        # FieldInstrument.SetHeld tilts the proxy +90 around X. PresentAt
        # seats Contact at the selected site, cancelling the Grip offset.
        held = tilt(90, 0)
        self.tip = held @ (contact - grip)
        self.local = transform(held, -held @ contact) @ space @ np.asarray(obj.matrix_world)
        self.points = coords(obj.data) @ self.local[:3, :3].T + self.local[:3, 3]
        obj.parent = None
        obj.hide_render = True
        obj.data.materials.clear()
        obj.data.materials.append(material())

    def place(self, centre, axis):
        world = transform(axis, centre) @ self.local
        assert np.linalg.det(world[:3, :3]) > 0
        self.body.matrix_world = Matrix(world)
        self.body.hide_render = False
        bpy.context.view_layer.update()

    def gap(self, body, centre, axis, outward):
        """First intersection along the approach direction, with signed distances in mm."""
        points = self.points @ axis.T + np.asarray(centre)
        start = np.asarray(outward) * 0.24
        inward = -outward
        distances = (body.ray_cast(Vector(p), inward, 0.48)[3] for p in points + start)
        return 1000 * (min(d for d in distances if d is not None) - 0.24)


class Diner:
    def __init__(self, name):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        source, self.takes = scene(1)
        self.name = name
        self.height = CAST[name][1]
        self.rig, parts = load(DEFAULT_OUTPUT / (name + ".fbx"))
        self.near = parts["Body_LOD0"]
        self.far = parts["Body_LOD1"]
        self.far.hide_render = True
        self.masks = [
            Patch(np.asarray([t.vertices[:] for t in obj.data.loop_triangles]))
            for obj in (self.near, self.far)
        ]
        self.driver, hidden = load(source, True)
        for obj in hidden.values():
            obj.hide_render = True
        self.clips = {a.name.split("|")[-1]: a for a in bpy.data.actions}
        self.gloves = {key: Glove(key) for key in ("backblows", "thrusts")}
        _, self.bend, self.reaction = diner_settings()

    def sample(self, key, take, tick, pulse=0.0, support=1.0):
        back = key == "backblows"
        pose(self.rig, self.driver, self.clips[self.takes[take][0]], tick)
        bend_pose(self.rig, self.height, self.bend if back else 0.0, support, pulse)
        bones = self.rig.pose.bones
        chest = bones["Chest"].head
        up = (bones["Neck"].head - bones["Hips"].head).normalized()
        front = X.cross(up).normalized()
        if back:
            target = chest + up * (0.052 * self.height) - front * (0.085 * self.height)
            outward = -front
        else:
            target = bones["Spine"].head.lerp(chest, 0.15) + front * (0.089 * self.height)
            outward = FRONT
        steady = (UP - outward * UP.dot(outward)).normalized()
        assert steady.length > 0.99
        return target, outward, basis(steady, outward)

    def layers(self):
        graph = bpy.context.evaluated_depsgraph_get()
        for obj, indices in zip((self.near, self.far), self.masks, strict=True):
            yield indices(coords(obj.evaluated_get(graph).data))
