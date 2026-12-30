"""Matched studio reimports of the old and new arm pose. No Unity capture."""

import math
import os
import shutil
import subprocess

import bpy
from check import DOC, OUT
from instruments import material as kit_material
from mathutils import Matrix
from motion import place
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from review import DEFAULT_OUTPUT, material, studio

SUBJECTS = {"Amara": 35, "Marcus": 16, "Evelyn": 55}


def reaction(body):
    """Recreate the cheek patch of PulseCastSurface.shader at full reaction in Cycles."""
    nodes = body.data.materials[0].node_tree.nodes
    links = body.data.materials[0].node_tree.links
    tex = next(n for n in nodes if n.type == "TEX_IMAGE")
    uv = next(n for n in nodes if n.type == "UVMAP")
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")

    def split(node):
        channels = nodes.new("ShaderNodeSeparateXYZ")
        links.new(node.outputs[0], channels.inputs[0])
        return channels.outputs

    def op(operation, *values):
        node = nodes.new("ShaderNodeMath")
        node.operation = operation
        for i, value in enumerate(values):
            if isinstance(value, (int, float)):
                node.inputs[i].default_value = value
            else:
                links.new(value, node.inputs[i])
        return node.outputs[0]

    def add(a, b):
        return op("ADD", a, b)

    def mul(a, b):
        return op("MULTIPLY", a, b)

    def length(a, b):
        return op("SQRT", add(mul(a, a), mul(b, b)))

    def sstep(hi, lo, x):
        t = op("MINIMUM", 1, op("MAXIMUM", 0, mul(add(x, -hi), 1 / (lo - hi))))
        return mul(mul(t, t), add(3, mul(-2, t)))

    def cell(x, y, k):
        return add(op("FRACT", add(mul(x, k), mul(0.4, op("SINE", mul(y, 80))))), -0.5)

    xy = split(uv)
    x = add(xy[0], -0.592)
    y = add(op("ABSOLUTE", add(xy[1], -0.316)), -0.083)
    patch = sstep(0.052, 0.016, length(mul(x, 0.92), mul(y, 1.3)))
    welts = sstep(0.36, 0.14, length(cell(x, y, 57), cell(y, x, 60)))
    red = mul(patch, add(0.3, mul(0.67, welts)))
    original = split(tex)
    out = nodes.new("ShaderNodeCombineXYZ")
    for i, k in enumerate((0.20, 0.012, 0.026)):
        value = add(original[i], mul(k, red))
        if i:
            value = mul(value, add(1, mul(-0.27, red)))
        links.new(value, out.inputs[i])
    links.new(out.outputs[0], bsdf.inputs["Base Color"])


def render_pair(a, pack, poses, before, after, eye, marks):
    material(a.body, DEFAULT_OUTPUT / (a.name + "_Atlas.png"))
    reaction(a.body)
    expressions = a.body.data.shape_keys.key_blocks
    for channel, w in (("LipSwelling", 1.0), ("Concern", 0.94), ("Speech", 0.18)):
        expressions[channel].value = w

    view = studio(9)
    view.render.threads = 3
    view.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.019, 0.035, 0.044, 1.0)
    place(a, poses[0][1], before[0])
    face, chest = marks(a)
    focus = chest.lerp(face, 0.36)
    cam = view.camera
    cam.data.type = "PERSP"
    cam.data.sensor_fit = "VERTICAL"
    cam.data.lens = cam.data.sensor_height / (2 * math.tan(math.radians(53 / 2)))
    cam.location = eye
    cam.rotation_euler = (focus - eye).to_track_quat("-Z", "Y").to_euler()
    view.render.resolution_x = 1600
    view.render.resolution_y = 900
    view.render.use_border = True
    view.render.use_crop_to_border = True
    view.render.border_min_x = 0.3
    view.render.border_max_x = 0.7
    view.render.border_min_y = 0.1
    view.render.border_max_y = 0.9

    i = next(i for i, (s, _) in enumerate(poses) if s.name == "loop" and s.frame == SUBJECTS[a.name])
    for stage, path in [("before", before), ("after", after)]:
        place(a, poses[i][1], path[i])
        origin = pack.points(a)[0]
        origin[:3, 3] *= 0.001
        for key in pack.active:
            part = pack.parts[key]
            part.hide_render = False
            part.matrix_world = Matrix(origin) @ pack.closed[key]
            part.data.materials.clear()
            part.data.materials.append(kit_material())
        view.render.filepath = str(OUT / f"{stage}-{a.name}.png")
        bpy.ops.render.render(write_still=True)


def panel():
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-nostdin", "-loglevel", "error", "-filter_complex_threads", "2"]
    for row in ("before", "after"):
        for name in SUBJECTS:
            args += ["-i", str(OUT / f"{row}-{name}.png")]
    filters = [
        "".join(f"[{i}:v]" for i in range(6))
        + "xstack=inputs=6:layout="
        + "|".join(f"{i % 3 * 656}_{i // 3 * 784}" for i in range(6))
        + f":fill=0x{DARK}",
        f"pad=2056:1760:52:164:color=0x{DARK}",
        label("PULSE", 52, 68, 40, "Arial Black", MINT),
        label("Switchback Coffee    /    The sustained reaction", 245, 67, 36, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "2004-text_w", 46, 20, "Arial Bold", MINT),
        label("Managed pose study    /    Unity review pending", "2004-text_w", 76, 20, color=CAPTION),
    ]
    for i, (name, frame) in enumerate(SUBJECTS.items()):
        x = 52 + i * 656
        filters += [
            label("BEFORE", x, 142, 20, "Arial Bold", GOLD),
            label(name, x + 115, 143, 26, "Arial Bold"),
            label(f"CafeDistress    /    {frame:02d}", f"{x + 620}-text_w", 142, 20, color=CAPTION),
            label("AFTER", x, 927, 20, "Arial Bold", MINT),
            label(name, x + 115, 928, 26, "Arial Bold"),
            label(f"CafeDistress    /    {frame:02d}", f"{x + 620}-text_w", 927, 20, color=CAPTION),
        ]
    filters += [
        label(
            "Guided assessment lens    /    Centre crop    /    Same expressions and lighting within each pair",
            52,
            1720,
            22,
            color=CAPTION,
        ),
        label("One hand follows the upper ribs", "2004-text_w", 1720, 23, "Arial Bold", MINT),
    ]
    DOC.mkdir(exist_ok=True, parents=True)
    subprocess.run(
        args
        + [
            "-filter_complex",
            ",".join(filters),
            "-frames:v",
            "1",
            "-update",
            "1",
            "-q:v",
            "2",
            "-pix_fmt",
            "yuvj444p",
            "-y",
            str(DOC / "Reaction.jpg"),
        ],
        check=True,
    )
