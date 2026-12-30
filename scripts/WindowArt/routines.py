"""The visible parts of RoutineStations.cs and RoutineProps.asset, placed as in ScenarioRoutine."""

from hashlib import sha256
from math import pi, radians
import re

from interior import ASSETS, Vector, bpy, world
from mathutils import Matrix
from printwork import FONTS, TMP


def finish(obj, surface, gloss=.53):
    mat = bpy.data.materials.new(obj.name + " finish")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = gloss
    shader.inputs["Emission Strength"].default_value = .096
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    if isinstance(surface, str):
        if surface == "White":
            rgb = (1, 1, 1)
        else:
            source = (ASSETS / "Art/Shared" / (surface + ".mat")).read_text()
            match = re.search(r"_Color: \{r: ([.\d]+), g: ([.\d]+), b: ([.\d]+)", source)
            rgb = tuple(float(x)**2.2 for x in match.groups())
        for key in ("Base Color", "Emission Color"):
            shader.inputs[key].default_value = (*rgb, 1)
    else:
        image = nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(str(surface), check_existing=True)
        if surface.name == "Palette.png":
            image.interpolation = "Closest"
        for key in ("Base Color", "Emission Color"):
            mat.node_tree.links.new(image.outputs["Color"], shader.inputs[key])
    return obj


def member(at, size, surface, label, wheel=False):
    if wheel:
        bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=.08, depth=.064,
                                          location=world(at), rotation=(0, pi/2, 0))
    else:
        bpy.ops.mesh.primitive_cube_add(size=1, location=world(at))
    obj = bpy.context.object
    if not wheel:
        obj.dimensions = tuple(abs(i) for i in world(size))
    obj.name = label
    return finish(obj, surface)


def lettering(at, name, height, ink="White"):
    # The same OFL face used by the venue's print sheet, never included in the build.
    family, file, digest = FONTS["head"]
    font = TMP / "font" / f"{family}-{file}"
    if sha256(font.read_bytes()).hexdigest() != digest:
        raise ValueError("Restore the venue's verified Barlow Condensed source")
    bpy.ops.object.text_add(location=world(at), rotation=(pi/2, 0, pi))
    obj = bpy.context.object
    obj.name = name
    face = obj.data
    face.font = bpy.data.fonts.load(str(font), check_existing=True)
    face.align_x = face.align_y = "CENTER"
    face.body = name
    bpy.context.view_layer.update()
    face.size *= height / obj.dimensions.y
    return finish(obj, ink)


# Mesh, palette or albedo, longest side in metres, local pitch and yaw.
FOOD = ASSETS / "Art/Interiors/Food"
FIELD = ASSETS / "Art/Field"
PROPS = {
    "mug": (FOOD, "Palette.png", .17, 0, 30),
    "plate-rectangle": (FOOD, "Palette.png", .34, 0, 0),
    "sandwich": (FOOD, "Palette.png", .16, 0, 28),
    "box": (FIELD / "car-kit", "Palette.png", .33, 0, 0),
    "adjustable_wrench": (FIELD, "adjustable_wrench-albedo.jpg", .25, 89, 27),
}


def prop(name, at, roll=0):
    folder, texture, length, pitch, yaw = PROPS[name]
    bpy.ops.wm.obj_import(filepath=str(folder / (name + ".obj")), forward_axis="NEGATIVE_Z", up_axis="Y")
    obj = bpy.context.object
    # Apply the authored per-item pose before calculating the fitted world bounds.
    pose = Matrix.Rotation(radians(-yaw), 4, "Z") @ Matrix.Rotation(radians(pitch), 4, "X")
    obj.matrix_world = pose @ obj.matrix_world
    bounds = [obj.matrix_world @ Vector(v) for v in obj.bound_box]
    size = max(max(axis)-min(axis) for axis in zip(*bounds))
    scale = length / size
    obj.scale *= scale
    obj.location = -scale * sum(bounds, Vector()) / 8
    obj.matrix_world = Matrix.Translation(world(at)) @ Matrix.Rotation(radians(roll), 4, "Y") @ obj.matrix_basis
    return finish(obj, folder / texture, .38)


def cart(x, z, name):
    for a in (-.77, .77):
        for b in (-.31, .31):
            member((x+a, .51, z+b), (.045, .84, .045), "Brushed rails", "Tubular upright")
            member((x+a, .09, z+b), None, "Caster rubber", "Trolley wheel", wheel=True)
    member((x, .24, z), (1.68, .055, .76), "Brushed rails", "Utility deck")
    member((x, .92, z), (1.72, .065, .81), "Linen enamel", "Service top")
    member((x, .78, z-.37), (1.56, .20, .04), "Deep enamel", "Enamel strip")
    lettering((x, .78, z-.399), name, .093)


def pickup():
    prop("mug", (-4.12, 1.22, 5.10))


def trays():
    cart(-6.87, 5.42, "TRAY RETURN")
    for i in range(4):
        prop("plate-rectangle", (-7.28, .965 + i * .026, 5.43))
    for x, y, z in ((-6.33, .994, 5.06), (6.72, 1.228, 7.34)):
        prop("plate-rectangle", (x, y, z))
        prop("sandwich", (x, y + .061, z))


def dispatch():
    cart(-6.52, 1.36, "DISPATCH")
    prop("box", (-6.89, 1.13, 1.4))
    prop("box", (-6.12, 1.105, 1.02))


def toolrail():
    rail = [member((-4.24, 1.26, 5.10), (1.75, .5, .045), "Deep enamel", "Tool rail")]
    for x in (-4.79, -4.27, -3.75):
        rail.append(member((x, 1.25, 5.053), (.055, .07, .08), "Brushed rails", "Marked hook"))
        rail.append(prop("adjustable_wrench", (x, 1.21, 5.01), 87))
    rail.append(prop("adjustable_wrench", (-3.39, .996, 4.15)))
    prop("adjustable_wrench", (3.32, .993, 3.86))
    return rail


def register():
    member((-6.89, .50, -.17), (.12, 1, .12), "Deep enamel", "Register post")
    member((-6.89, .94, -.24), (.79, .055, .46), "Linen enamel", "Reading shelf")
    member((-6.89, 1.10, -.04), (.82, .35, .065), "Deep enamel", "Register back")
    lettering((-6.89, 1.12, -.087), "TRAIL REGISTER", .07)
    for i in (-1, 0, 1):
        x = -6.85 + i*.07
        fold = member((x, .976, -.42), (.071, .005, .17), "Linen enamel", "Map fold")
        fold.rotation_euler.y = radians(i*5)
        stripe = member((x, .981, -.42+.009*i), (.070, .004, .010), "Deep enamel", "Trail print")
        stripe.rotation_euler.z = radians(16)
