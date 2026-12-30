"""Build regular static Blender FBX assets and material links without changing Unity scenes."""
from collections import defaultdict
from pathlib import Path
import re
import uuid

import numpy as np

from geometry import ASSETS, OUT


def guid(path):
    return re.search(r"^guid: (\w+)", Path(str(path)+".meta").read_text(), flags=re.MULTILINE)[1]


def daylight_platforms(settings):
    """Use high-quality eight-bit-per-pixel blocks without shrinking contact charts."""
    # TextureImporterFormat IDs in Unity 6000.5. Keep the uncompressed default and WebGL
    # fallback. Never apply these overrides to the print sheets or packed grain channels.
    types = {"Standalone": 25, "Android": 48}  # BC7, ASTC_4x4
    rows = {m[1]: m[0] for m in re.finditer(
        r"(?m)^  - serializedVersion: \d+\n    buildTarget: (\w+)\n(?:    .*\n)+", settings)}
    for target, code in types.items():
        source = rows.get(target, rows["Standalone"])
        row = source.replace("buildTarget: Standalone", "buildTarget: " + target)
        for key, value in (("textureFormat", code), ("textureCompression", 2),
                           ("compressionQuality", 100), ("overridden", 1)):
            row, n = re.subn(rf"(?m)^    {key}: -?\d+$", f"    {key}: {value}", row)
            assert n == 1, (target, key)
        if target in rows:
            settings = settings.replace(source, row)
        else:
            settings = settings.replace("  spriteSheet:\n", row + "  spriteSheet:\n")
    return settings


def meta(path):
    """Only generate metadata on first import. Preserve existing Unity GUIDs and user overrides."""
    path = Path(path)
    metadata = Path(str(path)+".meta")
    if metadata.exists():
        return
    identity = uuid.uuid5(uuid.NAMESPACE_URL, "https://github.com/pradyunvishu-design/VR_TSA/Places/"+path.name).hex
    if path.suffix == ".fbx":
        settings = (ASSETS/"Resources/CastPresentation/WomanWorkshopInjury.fbx.meta").read_text()
        for prop, value in {"materialImportMode": 0, "importAnimation": 0, "animationType": 0,
                            "preserveHierarchy": 1, "tangentImportMode": 2,
                            "importLights": 0, "importCameras": 0, "importBlendShapes": 0}.items():
            settings = re.sub(rf"(?m)^(\s+){prop}: \d+", rf"\g<1>{prop}: {value}", settings)
    elif path.suffix == ".png":
        settings = (ASSETS/"Art/Interiors/Furniture/Palette.png.meta").read_text()
        settings = settings.replace("sRGBTexture: 1", "sRGBTexture: 0")
        settings = settings.replace("aniso: 1", "aniso: 4").replace("filterMode: 1", "filterMode: 2")
        settings = settings.replace("compressionQuality: 50", "compressionQuality: 75")
        settings = settings.replace("textureCompression: 1", "textureCompression: 2")
        if path.stem != "Surface Grain":
            settings = settings.replace("wrapU: 0", "wrapU: 1").replace("wrapV: 0", "wrapV: 1")
        if path.stem.endswith("Bounce"):
            settings = daylight_platforms(settings.replace("textureCompression: 2", "textureCompression: 0"))
    elif path.suffix == ".mat":
        settings = """fileFormatVersion: 2
guid: 0
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 2100000
  userData:
  assetBundleName:
  assetBundleVariant:
"""
    else:
        raise ValueError(path)
    settings = re.sub(r"(?m)^guid: .*", f"guid: {identity}", settings)
    metadata.write_text("\n".join(line.rstrip() for line in settings.splitlines())+"\n")


def finish(name, shader, textures):
    path = OUT/f"{name}.mat"
    meta(path)
    header = (ASSETS/"Art/Shared/World type.mat").read_text().split("    m_TexEnvs:")[0]
    header = header.replace("m_Name: World type", "m_Name: "+name)
    mat = re.sub(r"(?m)^  m_Shader: .*", "  m_Shader: {fileID: 4800000, guid: "+
                 guid(OUT/(shader+".shader"))+", type: 3}", header)
    mat += "    m_TexEnvs:\n" if textures else "    m_TexEnvs: []\n"
    for prop, label in textures.items():
        texture = OUT/(label+".png")
        meta(texture)
        mat += (f"    - _{prop}:\n"
                "        m_Texture: {fileID: 2800000, guid: "+guid(texture)+", type: 3}\n"
                "        m_Scale: {x: 1, y: 1}\n"
                "        m_Offset: {x: 0, y: 0}\n")
    mat += "    m_Ints: []\n    m_Floats: []\n    m_Colors: []\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n"
    path.write_text("\n".join(line.rstrip() for line in mat.splitlines())+"\n")


def to_blender(xyz):
    # FBX exports a Y-up right-handed model. Unity mirrors X on import.
    return xyz[:, (0, 2, 1)] * np.array([-1, -1, 1], np.float32)


def export(design, folder=OUT):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    batches = defaultdict(list)
    for face in design.faces:
        if not face.piece.startswith("Proxy "):
            batches[face.piece].append(face)
    count, triangles = 0, 0
    for label, faces in batches.items():
        if len(label) >= 63:
            raise ValueError(label)
        points = np.concatenate([face.pts for face in faces])
        normals = np.concatenate([face.normals for face in faces])
        colors = np.concatenate([np.column_stack((face.color, np.full(len(face.pts), face.finish/16)))
                                 for face in faces])
        polygons = []
        index = 0
        for face in faces:
            n = len(face.pts)
            # Explicit fan triangulation preserves the same splits as the preview and shadow bake.
            polygons.extend((index, index+k+1, index+k) for k in range(1, n-1))
            index += n
        mesh = bpy.data.meshes.new(label)
        mesh.from_pydata(to_blender(points).tolist(), [], polygons, shade_flat=False)
        if mesh.validate(verbose=False):
            raise ValueError(f"Invalid topology in {label}")
        mesh.update()
        mesh.normals_split_custom_set_from_vertices(to_blender(normals).tolist())
        corners = np.asarray(polygons).reshape(-1)
        for attr, key in (("uv", "Finish"), ("light", "Irradiance")):
            uv = mesh.uv_layers.new(name=key)
            values = np.concatenate([getattr(face, attr) for face in faces])[corners]
            uv.uv.foreach_set("vector", np.asarray(values, np.float32).ravel())
        mesh.uv_layers.active_index = 0
        mesh.uv_layers[0].active_render = True
        attr = mesh.color_attributes.new(name="Tint", type="BYTE_COLOR", domain="POINT")
        attr.data.foreach_set("color_srgb", np.asarray(colors, np.float32).ravel())
        obj = bpy.data.objects.new(label, mesh)
        bpy.context.scene.collection.objects.link(obj)
        triangles += len(polygons)
        count += len(points)

    # Model axes are explicit so the runtime can validate metres, unit conversion and handedness.
    for label, pos in zip(("Origin", "East", "Sky", "North"), ((0,0,0), (1,0,0), (0,1,0), (0,0,1))):
        axis = bpy.data.objects.new("Survey "+label, None)
        axis.location = to_blender(np.asarray([pos], np.float32))[0]
        bpy.context.scene.collection.objects.link(axis)

    path = folder/(design.name+".fbx")
    bpy.context.view_layer.update()
    result = bpy.ops.export_scene.fbx(filepath=str(path), check_existing=False,
        object_types={"MESH", "EMPTY"}, use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_triangles=True,
        colors_type="SRGB", prioritize_active_color=True, use_metadata=False)
    if "FINISHED" not in result:
        raise RuntimeError(f"Unable to export {path}")
    print(f"{design.name}: {len(batches)} static groups, {count:,} raw corners, {triangles:,} triangles")
    if folder == OUT:
        meta(path)
        finish(design.name+" Finish", "VenueSurface",
               {"Grain": "Surface Grain", "Print": design.name+" Print", "Bounce": design.name+" Bounce"})
        finish("Window Glass", "VenueGlass", {})
