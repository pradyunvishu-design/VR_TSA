"""Offline Blender Cycles proof of the installed FBXs with the two baked textures."""
import argparse
from math import radians, tan
import sys

import bpy
import numpy as np

from studio import DEFAULT_Y, OUT, ROOM, ROOT, SCREEN, SHARED, SURFACE_Z, VIEWS, WORK
from geometry import CLOTH, CONCRETE, GLAZE, OAK, PAINT, PRINT, SIGN, STEEL, STONE

sys.path.insert(0, str(ROOT / "scripts/WindowArt"))
from interior import Surface, aim, world


class StudioShader(Surface):
    """Reconstruct the unlit part of the project's surface shader in Cycles."""
    def __init__(self, directory):
        super().__init__(ROOM)
        self.directory = directory

    def image(self, slot, uv):
        tex = self.node("TexImage")
        source = SHARED/"Surface Grain.png" if slot == "Grain" else self.directory/f"{ROOM} {slot}.png"
        tex.image = bpy.data.images.load(str(source), check_existing=True)
        tex.image.colorspace_settings.name = "Non-Color"
        if slot == "Grain":
            tex.image.alpha_mode = "CHANNEL_PACKED"
        else:
            tex.extension = "EXTEND"
        self.put(tex.inputs[0], uv)
        return tex.outputs

    def opaque(self, finish, output):
        color = self.node("VertexColor")
        color.layer_name = "Display RGB"
        rgb = color.outputs[0]
        mapping = self.node("UVMap")
        mapping.uv_map = "Finish"
        uv = mapping.outputs[0]
        sheet = self.node("UVMap")
        sheet.uv_map = "Irradiance"
        light = sheet.outputs[0]
        if finish in (PRINT, SIGN):
            rgb = self.multiply(rgb, self.image("Print", uv)[0])

        channels = {OAK: 0, STONE: 1, CLOTH: 3, GLAZE: 2, STEEL: 0, PAINT: 2, CONCRETE: 1}
        if finish in channels:
            noise = self.image("Grain", uv)
            channel = noise[1] if finish == CLOTH else self.component(noise[0], channels[finish])
            rgb = self.multiply(rgb, self.op("ADD", .5, channel), .35 if finish == STEEL else 1)
        if finish == CONCRETE:
            grid = self.node("TexBrick")
            self.put(grid.inputs[0], uv)
            grid.offset = 0
            for label in ("Scale", "Brick Width", "Row Height"):
                grid.inputs[label].default_value = 1
            grid.inputs["Mortar Size"].default_value = .0019
            grid.inputs["Mortar Smooth"].default_value = .4
            for label in ("Color1", "Color2"):
                grid.inputs[label].default_value = (1, 1, 1, 1)
            grid.inputs["Mortar"].default_value = (.79, .79, .79, 1)
            rgb = self.multiply(rgb, grid.outputs[0])
        mask = self.op("GREATER_THAN", self.component(light, 0), 0)
        chart = self.multiply(self.image("Bounce", light)[0], (1.5, 1.5, 1.5, 1))
        rgb = self.multiply(rgb, chart, mask)
        # The Blender output transform is Standard. Supply linear scene radiance.
        light = self.node("Emission")
        self.put(light.inputs[0], self.power(rgb, 2.2))
        self.put(output, light.outputs[0])


def load(directory, surfaces, model):
    existing = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=str(directory/(model+".fbx")))
    loaded = []
    for obj in bpy.data.objects:
        if obj.type != "MESH" or obj in existing:
            continue
        loaded.append(obj)
        mesh = obj.data
        rgba = np.empty((len(mesh.loops), 4), np.float32)
        mesh.color_attributes["Tint"].data.foreach_get("color_srgb", rgba.ravel())
        kinds = np.rint(rgba[:, 3]*16).astype(np.int32).reshape(-1, 3)
        assert np.all(kinds == kinds[:, :1])
        ids, inverse = np.unique(kinds[:, 0], return_inverse=True)
        rgba[:, 3] = 1
        # Preserve the imported display-space tint in the render branch.
        attr = mesh.color_attributes.new(name="Display RGB", type="FLOAT_COLOR", domain="CORNER")
        attr.data.foreach_set("color", rgba.ravel())
        for finish in ids:
            mesh.materials.append(surfaces.material(int(finish)))
        mesh.polygons.foreach_set("material_index", inverse.astype(np.int32))
        mesh.update()
    return loaded


def render(directory, shots, width, samples, document=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 0
    scene.cycles.use_denoising = False
    scene.cycles.use_adaptive_sampling = False
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 4
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = width
    scene.render.resolution_y = round(width*9/16)
    scene.render.image_settings.file_format = "JPEG" if document else "PNG"
    scene.render.image_settings.quality = 95
    scene.render.image_settings.color_mode = "RGB"
    scene.view_settings.view_transform = "Standard"
    scene.render.use_stamp = True
    for option in scene.render.bl_rna.properties:
        if option.identifier.startswith("use_stamp_") and option.type == "BOOLEAN":
            setattr(scene.render, option.identifier, option.identifier == "use_stamp_note")
    scene.render.stamp_font_size = 18
    scene.render.stamp_foreground = (.89, .89, .8, 1)
    scene.render.stamp_background = (.035, .063, .065, 1)
    surfaces = StudioShader(directory)
    load(directory, surfaces, ROOM)
    housing = load(directory, surfaces, SCREEN)
    lens = bpy.data.cameras.new("Offline review")
    lens.sensor_fit = "HORIZONTAL"
    lens.sensor_width = 36
    camera = bpy.data.objects.new(lens.name, lens)
    scene.collection.objects.link(camera)
    scene.camera = camera
    for key in shots:
        eye, focus, horizontal = VIEWS[key]
        for item in housing:
            item.location = world((0, 1.14 if key == "Seated" else DEFAULT_Y, SURFACE_Z))
        camera.location = world(eye)
        aim(camera, focus)
        lens.lens = 18 / tan(radians(horizontal)*.5)
        scene.render.stamp_note_text = f"BLENDER CYCLES    /    REIMPORTED FBX    /    {key.upper()}    /    OFFLINE ART PREVIEW"
        if document:
            docs = ROOT/"Design/PracticeDevelopment/Immersive/ReviewStudio"
            docs.mkdir(parents=True, exist_ok=True)
            scene.render.filepath = str(docs/f"Blender-{key}.jpg")
        else:
            scene.render.filepath = str(WORK/f"Blender-{key}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--scratch", action="store_true", help="Preview the most recent local bake")
    parser.add_argument("--document", action="store_true", help="Refresh the developer note's stamped FBX proof")
    parser.add_argument("--width", type=int, default=1440)
    parser.add_argument("--samples", type=int, default=16)
    parser.add_argument("shots", nargs="+", choices=VIEWS)
    args = parser.parse_args()
    if args.document and (args.scratch or args.shots != ["Approach"]):
        parser.error("The developer note shows the installed Approach angle only.")
    WORK.mkdir(parents=True, exist_ok=True)
    render(WORK if args.scratch else OUT, args.shots, args.width, args.samples, args.document)
