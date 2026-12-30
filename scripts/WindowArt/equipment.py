"""Use the existing local workshop OBJ and albedo assets in their surveyed poses."""

from interior import ASSETS, bpy, environment, np, world
from export import to_blender
from geometry import Design
from site_models import site_fixture


def equipment(name, center, height, yaw=0, pitch=0):
    survey = Design(name, 0)
    site_fixture(survey, name, center, height, yaw, pitch)
    points = np.concatenate([face.pts for face in survey.faces])
    normals = np.concatenate([face.normals for face in survey.faces])
    uv = np.concatenate([face.uv for face in survey.faces])
    mesh = bpy.data.meshes.new(name)
    triangles = np.arange(len(points)).reshape(-1, 3)
    mesh.from_pydata(to_blender(points).tolist(), [], triangles.tolist(), shade_flat=False)
    mesh.update()
    mesh.normals_split_custom_set_from_vertices(to_blender(normals).tolist())
    layer = mesh.uv_layers.new(name="UVMap")
    layer.uv.foreach_set("vector", np.asarray(uv, np.float32).ravel())

    mat = bpy.data.materials.new(name + " enamel")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    finish = nodes.get("Principled BSDF")
    albedo = nodes.new("ShaderNodeTexImage")
    image = ASSETS / "Art/Field" / (name + "-albedo.jpg")
    albedo.image = bpy.data.images.load(str(image), check_existing=True)
    for key in ("Base Color", "Emission Color"):
        mat.node_tree.links.new(albedo.outputs["Color"], finish.inputs[key])
    finish.inputs["Metallic"].default_value = .31
    finish.inputs["Roughness"].default_value = .374
    finish.inputs["Emission Strength"].default_value = .112
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def north_benches():
    # Same north-side placements as scripts/Places/site_models.py and Workshop_LostLimb.
    return [
        equipment("bench_vice_01", (-3.15, .97, 4.39), .25, 140),
        equipment("adjustable_wrench", (-4.17, .97, 4.42), .031, 27, 89),
        equipment("metal_stool_02", (-5.65, 0, 3.52), .56, -24),
        equipment("metal_tool_chest", (-6.91, 0, 5.02), .95),
        equipment("metal_tool_chest", (-2.72, .31, 4.71), .50),
        equipment("drill_press_01", (3.34, .97, 4.46), 1.14, 5),
    ]


def indicator():
    # The locked drill's original contact assembly, with its pre-incident pilot.
    source = ASSETS / "Scenarios/Workshop/Resources/PulseWorkshop/WorkshopHardware.fbx"
    assembly = environment("Fabrication", source)
    for label in ("Pin bed", "Ridge bracket"):
        assembly[label].hide_render = True  # The assembly island is behind the camera.
    case = world((4.58, 1.70, 4.065))
    assembly["Contact case"].location = case
    assembly["Pilot strip"].location = case
    assembly["Contact arm"].location = case + world((-.066, .030, -.084))
