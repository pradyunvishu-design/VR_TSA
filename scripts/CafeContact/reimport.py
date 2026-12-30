"""Check the exact managed trainer path against the customer, open pouch and both mesh levels."""

import argparse
import sys
from collections import Counter

sys.dont_write_bytecode = True
from check import ROOT, SCRIPTS, compile_tests, run

sys.path[0:0] = [str(ROOT / "scripts" / d) for d in ("ClinicalFit", "PersonalKit")]
from contact import CafeLead

# isort: split
import bpy
import numpy as np
from instruments import material, transform
from kit import TARGET, imported, mesh_data, split
from kit import transform as move
from mathutils import Matrix
from measure import tree
from pouch import pose as open_bag
from probe import ADULTS, scene
from rig import coords
from tailor import offset, waist

# In this FBX frame Blender -Y points toward the viewer and +Z is up.
MAP = np.eye(3)[[0, 2, 1]]
EYES = {
    "guide": (),  # actual RecordingView.Procedure
    "frontal": (0.0, 1.65, -0.85),
    "quarter": (0.58, 1.65, -0.81),
    "lateral": (1.10, 1.65, 0.0),
    "opposite": (-0.65, 1.65, -0.85),
    "low": (0.50, 1.20, -0.45),
    "near": (0.80, 1.65, -0.70),
}
HZ = (10, 12, 15, 24, 30, 48, 60, 72, 80, 90, 120, 144)


def open_pouch(name, rig):
    """Display the everyday pouch at full opening with the same trainer now in hand."""
    meshes, marks = split(imported(TARGET / "Pouch.fbx"))
    key = name + "_Everyday"
    origin = offset(waist(rig.pose.bones), marks[key], marks["Axis_" + key])
    vertices, faces = mesh_data(meshes)
    for obj in meshes.values():
        obj.hide_render = True
    surfaces = []
    for part, at in {**open_bag(1.0), "Belt_" + key: np.eye(4)}.items():
        position = origin @ at
        position[:3, 3] *= 0.001
        obj = meshes[part]
        obj.hide_render = False
        obj.matrix_world = Matrix(position) @ obj.matrix_world
        obj.data.materials.clear()
        obj.data.materials.append(material())
        surfaces.append(tree(move(vertices[part] * 0.001, position).tolist(), faces[part]))
    return surfaces


def trainer_tip():
    # The trainer is already present from ClinicalFit. Read the original
    # markers before importing the personal pouch's own coordinate frame.
    p = {
        o.name: np.asarray(o.matrix_world.translation)
        for o in bpy.context.scene.objects
        if o.type == "EMPTY"
    }
    axes = np.array([p[k] - p["Origin"] for k in ("Right", "Up", "Forward")]).T
    return np.linalg.solve(axes, p["Contact"] - p["Grip"])


def inspect(name, source, take, cmd, render):
    lead = CafeLead(name, source)
    base, outward = lead.sample(take, 35)
    target = np.asarray(base + outward * lead.radius)
    hip = lead.rig.pose.bones
    tip = trainer_tip()
    assert np.allclose(tip, (0, 0, 0.083), atol=1e-5)
    garment = open_pouch(name, lead.rig)
    graph = bpy.context.evaluated_depsgraph_get()
    bodies = [
        mask(coords(obj.evaluated_get(graph).data))
        for obj, mask in zip(lead.levels, lead.surfaces, strict=True)
    ]
    parts = {}
    for obj, rest in lead.trainer.parts:
        key = obj.name.split(".")[0]
        if key in ("Body", "Guard"):
            parts[key] = (move(coords(obj.data), rest), [f.vertices[:] for f in obj.data.loop_triangles])
    assert set(parts) == {"Body", "Guard"}
    points = np.array([target, hip["Thigh_R"].head, hip["Thigh_L"].head]) @ MAP
    packet = "".join(
        " ".join(map(str, (name, mode, hz, *points.flatten(), *eye, *tip))) + "\n"
        for mode, eye in EYES.items()
        for hz in HZ
    )
    results = run(cmd, packet)
    counts = Counter()
    gaps = {}
    for line in results.splitlines():
        actor, mode, hz, step, raw = line.split(" ", 4)
        assert actor == name
        hz = int(hz)
        position, right, up, forward, eye, look = np.fromstring(raw, sep=" ").reshape(-1, 3) @ MAP
        axes = np.array([right, up, forward])
        gap = float(np.linalg.norm(position - target) * 1000)
        counts[step] += 1
        if step == "before":
            gaps[mode, hz] = gap
        else:
            if step == "click":
                assert gap < 0.1
            for key, (verts, faces) in parts.items():
                device = tree((verts @ axes + position).tolist(), faces)
                assert not any(device.overlap(patch) for patch in garment), (
                    name,
                    mode,
                    hz,
                    step,
                    key,
                    "bag",
                )
                for level, body in enumerate(bodies):
                    hits = bool(device.overlap(body))
                    assert hits == (key == "Guard" and step == "click"), (
                        name,
                        mode,
                        hz,
                        step,
                        key,
                        level,
                        gap,
                        hits,
                    )
        if render and name == "Amara" and mode == "guide" and hz == 60 and step in ("before", "click"):
            from contact_panel import render_pose

            render_pose(lead, transform(axes.T, position), eye, look, step, target)
    assert counts["before"] == counts["click"] == len(EYES) * len(HZ)
    return counts, gaps


def main(render):
    assert (
        "return Position(cue.item,stance,focus,56)" in (SCRIPTS / "Showcase/RecordingView.cs").read_text()
    )
    source, takes = scene(0)
    assert takes["distress"][0] == "CafeDistress"
    cmd = compile_tests()
    total = Counter()
    gaps = []
    for name in ADULTS:
        counts, misses = inspect(name, source, takes["distress"][0], cmd, render)
        total.update(counts)
        gaps.append(misses)
        print(name, counts, flush=True)
    old = {hz: round(max(x["guide", hz] for x in gaps), 2) for hz in HZ}
    print("Former guided click miss in mm", old)
    print(
        "PASS",
        total["travel"],
        "approach poses with no intersection,",
        total["click"],
        "guard contacts on both meshes.",
    )
    if render:
        from contact_panel import label_panel

        label_panel(gaps[0]["guide", 60])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--render", action="store_true")
    main(parser.parse_args().render)
