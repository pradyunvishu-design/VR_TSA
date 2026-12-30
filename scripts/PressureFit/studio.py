"""Render close views of the imported worker and devices under consistent studio light."""
import bpy
from mathutils import Vector

from worker import DEFAULT_OUTPUT, WARDROBE
from review import studio, material, outfit_visibility, dressing_check
from measure import sleeve


def appearance(worker, quality):
    mat = material(worker.body, DEFAULT_OUTPUT/(worker.name+'_Atlas.png'))
    outfit_visibility(mat,'Work')
    if worker.case == 3:
        # Use the same UV cutoff as CastPipeline's Workshop review. The exact
        # 18-sided profile in measure.sleeve supplies the positioned envelope.
        preview = dressing_check(worker.rig,mat,worker.h)
        bpy.data.objects.remove(preview,do_unlink=True)
    cloth = material(worker.uniform,WARDROBE/'Gear_Atlas.png')
    bsdf = next(n for n in cloth.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    for socket,val in [('Roughness',.71),('Specular IOR Level',.16)]:
        inlet = bsdf.inputs[socket]
        for link in list(inlet.links):
            cloth.node_tree.links.remove(link)
        inlet.default_value = val
    scene = studio(quality)
    scene.render.threads = 4
    if scene.world.node_tree:
        scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.019,.035,.044,1.)
    return scene


def cover(worker):
    points, tris = sleeve(worker.site)
    mesh = bpy.data.meshes.new('Fitted sleeve')
    mesh.from_pydata(points,[],tris)
    mesh.update()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new('Covered injury',mesh)
    bpy.context.scene.collection.objects.link(obj)
    dye = bpy.data.materials.new('Plain cloth')
    if not dye.node_tree:
        dye.use_nodes = True
    cloth = next(n for n in dye.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    cloth.inputs['Base Color'].default_value = (.81,.785,.698,1.)
    cloth.inputs['Roughness'].default_value = .89
    mesh.materials.append(dye)
    return obj


def render(worker,scene,filename,view=(.35,-1.,.25),scale=.73,w=624,h=528,mix=.45):
    site = worker.site
    if worker.case == 3:
        margin = worker.seam(worker.geometry()[0])
        assert margin > 0, f'Workshop sleeve clearance {margin} m'
    subject = site.middle.lerp(site.centre,mix)
    offset = Vector(view).normalized()*3
    scene.camera.location = subject + offset
    scene.camera.rotation_euler = (-offset).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.ortho_scale = scale
    scene.render.resolution_x = w
    scene.render.resolution_y = h
    scene.render.filepath = str(filename)
    bpy.ops.render.render(write_still=True)
