"""Reopen the actual PULSE venue batches and their baked finish data in Blender."""

from math import radians, tan
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Vector
import numpy as np

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(SCRIPTS / d) for d in ("CastPipeline", "Places")]
from geometry import (ASSETS, CLOTH, CLADDING, CONCRETE, ENAMEL, GLAZE, LENS, OAK,
                      OUT as PLACES, PAINT, PLANK, PRINT, SIGN, SNOW_TRAIL, STEEL, STONE, TILE)

EXPORT = ASSETS / "Resources/WindowArt"
WORK = SCRIPTS.parent / "tmp/places-windows"
SCENES = ("Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge")
OVERSCAN = .92


def world(point):
    x, y, z = point
    return Vector((-x, -z, y))


def aim(obj, destination):
    obj.rotation_euler = (world(destination) - obj.location).to_track_quat("-Z", "Y").to_euler()


def daylight(key, start, target, watts, size, color=(1, .936, .818)):
    light = bpy.data.lights.new(key, "AREA")
    light.energy = watts
    light.color = color
    light.shape = "RECTANGLE"
    light.size, light.size_y = size
    obj = bpy.data.objects.new(key, light)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = world(start)
    aim(obj, target)


def sunshine(heading, strength, color=(1, .882, .68), spread=2.05):
    beam = bpy.data.lights.new("Late sun", "SUN")
    beam.energy = strength
    beam.color = color
    beam.angle = radians(spread)
    obj = bpy.data.objects.new(beam.name, beam)
    bpy.context.scene.collection.objects.link(obj)
    aim(obj, heading)


def camera(eye, target, vfov):
    data = bpy.data.cameras.new("Window camera")
    data.sensor_fit = "HORIZONTAL"
    data.sensor_width = 36
    data.lens = data.sensor_width * OVERSCAN / (4 * tan(radians(vfov) / 2))
    obj = bpy.data.objects.new(data.name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = world(eye)
    aim(obj, target)
    bpy.context.scene.camera = obj


def sky(horizon, zenith, intensity=1):
    """A broad horizon gradient for the clerestories and open-air trail."""
    tree = bpy.context.scene.world.node_tree
    source = tree.nodes.new("ShaderNodeTexCoord")
    sep = tree.nodes.new("ShaderNodeSeparateXYZ")
    ramp = tree.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (*horizon, 1)
    ramp.color_ramp.elements[1].color = (*zenith, 1)
    ramp.color_ramp.elements[1].position = .65
    tree.links.new(source.outputs["Generated"], sep.inputs[0])
    tree.links.new(sep.outputs[2], ramp.inputs[0])
    bg = tree.nodes.get("Background")
    tree.links.new(ramp.outputs[0], bg.inputs[0])
    bg.inputs[1].default_value = intensity


def studio(width, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 5
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 2
    scene.cycles.transparent_max_bounces = 24
    scene.cycles.use_denoising = True
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.adaptive_threshold = .014
    scene.cycles.sample_clamp_indirect = 4
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 4
    scene.render.resolution_x = width
    scene.render.resolution_y = width // 2
    scene.render.resolution_percentage = 100
    scene.render.use_file_extension = True
    scene.render.image_settings.file_format = "PNG"
    scene.world = bpy.data.worlds.new("Outside")
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.05, .05, .05, 1)
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -.4
    scene.render.image_settings.color_depth = "8"
    return scene


class Surface:
    """Cycles surface counterpart to VenueSurface. Retain mapped chart lighting and tint."""
    def __init__(self, name):
        self.name = name
        self.surfaces = {}

    def node(self, name):
        return self.tree.nodes.new("ShaderNode" + name)

    def put(self, target, source):
        if isinstance(source, (int, float)):
            target.default_value = source
        elif isinstance(source, tuple):
            target.default_value = source
        else:
            self.tree.links.new(source, target)

    def op(self, operation, a, b):
        node = self.node("Math")
        node.operation = operation
        self.put(node.inputs[0], a)
        self.put(node.inputs[1], b)
        return node.outputs[0]

    def multiply(self, a, b, factor=1.):
        product = self.node("MixRGB")
        product.blend_type = "MULTIPLY"
        self.put(product.inputs[0], factor)
        self.put(product.inputs[1], a)
        self.put(product.inputs[2], b)
        return product.outputs[0]

    def power(self, source, exponent):
        node = self.node("Gamma")
        self.put(node.inputs[0], source)
        node.inputs[1].default_value = exponent
        return node.outputs[0]

    def component(self, source, index):
        node = self.node("SeparateXYZ")
        self.put(node.inputs[0], source)
        return node.outputs[index]

    def image(self, slot, uv):
        tex = self.node("TexImage")
        path = "Surface Grain.png" if slot == "Grain" else self.name + " " + slot + ".png"
        tex.image = bpy.data.images.load(str(PLACES / path), check_existing=True)
        if slot != "Print":
            tex.image.colorspace_settings.name = "Non-Color"
        if slot == "Grain":
            tex.image.alpha_mode = "CHANNEL_PACKED"
        else:
            tex.extension = "EXTEND"
        self.put(tex.inputs[0], uv)
        return tex.outputs

    def joint(self, uv, finish):
        node = self.node("TexBrick")
        self.put(node.inputs[0], uv)
        size = {PLANK: (2.13, .21), TILE: (.32, .16), CONCRETE: (1, 1)}[finish]
        node.offset = {PLANK: .38197, TILE: .5, CONCRETE: 0}[finish]
        node.offset_frequency = 2
        node.inputs["Scale"].default_value = 1
        node.inputs["Brick Width"].default_value, node.inputs["Row Height"].default_value = size
        node.inputs["Mortar Size"].default_value = .003 if finish != CONCRETE else .0019
        node.inputs["Mortar Smooth"].default_value = .4
        node.inputs["Color1"].default_value = (1.105, 1.105, 1.105, 1)
        node.inputs["Color2"].default_value = (.91, .91, .91, 1)
        node.inputs["Mortar"].default_value = (.56, .56, .56, 1)
        return node.outputs[0]

    def glazing(self, output):
        sheer = self.node("BsdfTransparent")
        sheer.inputs[0].default_value = (.988, .996, 1, 1)
        pane = self.node("BsdfGlossy")
        pane.inputs["Color"].default_value = (.708, .82, .88, 1)
        pane.inputs["Roughness"].default_value = .095
        blend = self.node("MixShader")
        # Match the two-sided VenueGlass shader, including glass viewed from below.
        normal = self.node("NewGeometry").outputs
        dot = self.node("VectorMath")
        dot.operation = "DOT_PRODUCT"
        self.put(dot.inputs[0], normal["Normal"])
        self.put(dot.inputs[1], normal["Incoming"])
        edge = self.op("SUBTRACT", 1., self.op("ABSOLUTE", dot.outputs["Value"], 0.))
        grazing = self.op("MULTIPLY", .24, self.op("POWER", edge, 4.))
        self.put(blend.inputs[0], self.op("ADD", .075, grazing))
        self.put(blend.inputs[1], sheer.outputs[0])
        self.put(blend.inputs[2], pane.outputs[0])
        self.put(output, blend.outputs[0])

    def opaque(self, finish, output):
        color = self.node("VertexColor")
        color.layer_name = "Tint"
        tint = color.outputs[0]
        mapping = self.node("UVMap")
        mapping.uv_map = "Finish"
        uv = mapping.outputs[0]
        sheet = self.node("UVMap")
        sheet.uv_map = "Irradiance"
        light = sheet.outputs[0]
        if finish in (PRINT, SIGN, SNOW_TRAIL):
            tint = self.multiply(tint, self.image("Print", uv)[0])
        if finish in (TILE, PLANK, CONCRETE):
            tint = self.multiply(tint, self.joint(uv, finish))

        channels = {OAK: 0, STONE: 1, CLOTH: 3, GLAZE: 2, STEEL: 0, PAINT: 2,
                    PLANK: 0, TILE: 2, CONCRETE: 1, CLADDING: 2, SNOW_TRAIL: 2}
        if finish in channels:
            coord = uv
            if finish == SNOW_TRAIL:
                rescale = self.node("VectorMath")
                rescale.operation = "SCALE"
                self.put(rescale.inputs[0], uv)
                rescale.inputs["Scale"].default_value = 39.5
                coord = rescale.outputs[0]
            detail = self.image("Grain", coord)
            channel = channels[finish]
            noise = detail[1] if channel == 3 else self.component(detail[0], channel)
            grain = self.op("ADD", .5, noise)
            tint = self.multiply(tint, self.power(grain, 2), .35 if finish == STEEL else 1)

        if finish != SNOW_TRAIL:
            # Snow uses live Cycles grounding to avoid a baked shadow of the
            # response cart outside the footprint of the trail window shot.
            active = self.op("GREATER_THAN", self.component(light, 0), 0)
            chart = self.multiply(self.image("Bounce", light)[0], (1.5, 1.5, 1.5, 1))
            tint = self.multiply(tint, self.power(chart, 1.84), active)

        surface = self.node("BsdfPrincipled")
        self.put(surface.inputs["Base Color"], tint)
        surface.inputs["Roughness"].default_value = {
            STEEL: .31, GLAZE: .24, ENAMEL: .39, LENS: .36, TILE: .34, CLOTH: .86
        }.get(finish, .6)
        surface.inputs["Specular IOR Level"].default_value = .23 if finish not in (CLOTH, PAINT) else .105
        surface.inputs["Metallic"].default_value = .51 if finish == STEEL else 0
        self.put(surface.inputs["Emission Color"], tint)
        surface.inputs["Emission Strength"].default_value = {LENS: 2.76, SIGN: .73}.get(finish, .26)
        if self.name == "NorthRidge":
            # Camera haze grows with true subject distance along the open trail.
            fog = self.node("Emission")
            fog.inputs[0].default_value = (.749, .968, 1.207, 1)
            depth = self.node("CameraData").outputs["View Distance"]
            far = self.op("MAXIMUM", self.op("SUBTRACT", depth, 6.5), 0)
            density = self.op("POWER", .979, far)
            blend = self.node("MixShader")
            self.put(blend.inputs[0], density)
            self.put(blend.inputs[1], fog.outputs[0])
            self.put(blend.inputs[2], surface.outputs[0])
            self.put(output, blend.outputs[0])
        else:
            self.put(output, surface.outputs[0])

    def material(self, finish):
        if finish not in self.surfaces:
            mat = bpy.data.materials.new(f"{self.name} finish {finish}")
            mat.use_nodes = True
            self.tree = mat.node_tree
            self.tree.nodes.clear()
            output = self.node("OutputMaterial").inputs["Surface"]
            if finish < 0:
                self.glazing(output)
            else:
                self.opaque(finish, output)
            self.surfaces[finish] = mat
        return self.surfaces[finish]


def environment(name, model=None):
    before = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=str(model or PLACES / (name + ".fbx")))
    surfaces = Surface(name)
    loaded = {}
    for obj in bpy.data.objects:
        if obj.type != "MESH" or obj in before:
            continue
        mesh = obj.data
        loaded[obj.name] = obj
        assert np.allclose(np.array(obj.matrix_world), np.eye(4), atol=1e-5)
        if obj.name.startswith("Glass "):
            mesh.materials.append(surfaces.material(-1))
            continue
        rgba = np.empty((len(mesh.loops), 4), np.float32)
        mesh.color_attributes["Tint"].data.foreach_get("color_srgb", rgba.ravel())
        assert len(mesh.loops) == 3*len(mesh.polygons)
        ids = np.rint(rgba[:, 3]*16).astype(np.int32).reshape(-1, 3)
        assert np.all(ids == ids[:, :1])
        kinds, slots = np.unique(ids[:, 0], return_inverse=True)
        for kind in kinds:
            mesh.materials.append(surfaces.material(int(kind)))
        mesh.polygons.foreach_set("material_index", slots.astype(np.int32))
        mesh.update()
    return loaded


def render(scene, path, alpha=False):
    path.parent.mkdir(parents=True, exist_ok=True)
    scene.render.film_transparent = alpha
    scene.render.image_settings.color_mode = "RGBA" if alpha else "RGB"
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    assert path.is_file()
    print("Blender render", path.relative_to(WORK))


def region(obj, name, low, high, *, move=False):
    """Separate complete prop groups in a venue batch, keeping the original colors and UVs."""
    patch = obj.copy()
    patch.data = obj.data.copy()
    patch.name = name
    bpy.context.scene.collection.objects.link(patch)
    p, q = world(low), world(high)
    bounds = [(min(a, b), max(a, b)) for a, b in zip(p, q)]

    def select(o, inside):
        scratch = bmesh.new()
        scratch.from_mesh(o.data)
        def contained(v):
            return all(a <= n <= b for n, (a, b) in zip(v.co, bounds))
        mask = [v for v in scratch.verts if contained(v) == inside]
        if not mask or len(mask) >= len(scratch.verts):
            raise RuntimeError(f"Bad selection in {name}")
        # The volume may not cut through the edges of a prop.
        if any(contained(v) != contained(e.other_vert(v)) for v in mask for e in v.link_edges):
            raise RuntimeError(f"Partial geometry in {name}")
        bmesh.ops.delete(scratch, geom=mask, context="VERTS")
        scratch.to_mesh(o.data)
        scratch.free()
        o.data.update()

    select(patch, False)
    if move:
        select(obj, True)
    return patch


def repeat(obj, name, source, target, reach, yaw=0):
    """Reuse a furnished room's actual cup, plant or dish at another service point."""
    patch = region(obj, name, np.asarray(source) - reach[0], np.asarray(source) + reach[1])
    patch.rotation_euler.z = -radians(yaw)
    patch.location = world(target) - patch.rotation_euler.to_matrix() @ world(source)
    return patch
