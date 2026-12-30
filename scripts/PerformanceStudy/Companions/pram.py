"""Evaluate the real infant on the production pram mattress without a standing animation."""

import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
P = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(P))
from cast import BRIDGE, OUT
from portraits import tex, sample, Piece, ASSETS
from venue_pose import load
import bpy
from scipy.spatial.transform import Rotation

F = OUT / "companions"
D = ASSETS / "Scripts"


def sleeper():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    src = (D / "Places/VenueSeats.cs").read_text()
    m = [
        float(v.strip().rstrip("f"))
        for v in src.split("PramMattress = new Vector3(")[1].split(")")[0].split(",")
    ]
    yaw = float(src.split("PramYaw = ")[1].split("f")[0])
    rot = Rotation.from_euler("y", yaw, degrees=True).as_matrix()
    placement = (D / "Cast/PulseCastStage.Visitors.cs").read_text()
    assert "mattress - Vector3.up * .0185f - north * .013f" in placement
    origin = np.array(m) - [0, 0.0185, 0] - rot[:, 2] * 0.013
    source = ASSETS / "Resources/PulseCast"
    rig, parts = load(source / "Isla.fbx")
    body = parts["Body_LOD0"]
    body.data.shape_keys.key_blocks["Blink"].value = 1.0
    bpy.context.view_layer.update()
    mesh = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    basis = rot @ np.diag([-1.0, 1.0, -1.0]) @ BRIDGE
    xyz = np.array([v.co[:] for v in mesh.vertices]) @ basis.T + origin
    normals = np.array([v.normal[:] for v in mesh.vertices]) @ basis.T
    loops = np.array([t.loops[:] for t in mesh.loop_triangles])
    indices = np.array([t.vertices[:] for t in mesh.loop_triangles])
    uv = np.empty((len(mesh.loops), 2), dtype="f")
    mesh.uv_layers[0].uv.foreach_get("vector", uv.ravel())
    uv = uv[loops]
    texpath = source / "Isla_Atlas.png"
    visible = sample(tex(texpath), uv.mean(1))[:, 3] > 0.34
    data = np.zeros((len(indices), 3, 14), "f")
    data[:, :, :3] = xyz[indices]
    data[:, :, 3:6] = normals[indices]
    data[:, :, 6:8] = uv
    data[:, :, 10:14] = 1.0
    return Piece("Isla", data[visible], "lit", texpath)
