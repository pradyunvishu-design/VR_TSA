"""Authentic Blender reimport previews for the practice case and fitted travel layers."""
import argparse
import math

import bpy
from mathutils import Matrix,Vector
from common import RES,OUT,TEMP,DOC,load_case


def print_material():
    mat=bpy.data.materials.new('Field textiles')
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    shader=nodes['Principled BSDF']
    ink=nodes.new('ShaderNodeTexImage')
    ink.image=bpy.data.images.load(str(RES/'FieldKit/FieldPrint.png'),check_existing=True)
    mat.node_tree.links.new(ink.outputs[0],shader.inputs['Base Color'])
    layer=nodes.new('ShaderNodeUVMap')
    layer.uv_map='Finish'
    split=nodes.new('ShaderNodeSeparateXYZ')
    mat.node_tree.links.new(layer.outputs[0],split.inputs[0])
    mat.node_tree.links.new(split.outputs['X'],shader.inputs['Roughness'])
    return mat


def place_material(ob,mat):
    ob.data.materials.clear()
    ob.data.materials.append(mat)


def stage(width,direction,focus=(0,0,.03),ground=-.00015):
    scene=bpy.context.scene
    lens=bpy.data.cameras.new('Overview')
    lens.type='ORTHO'
    lens.ortho_scale=width
    lens.clip_start=.001
    camera=bpy.data.objects.new('Camera',lens)
    scene.collection.objects.link(camera)
    camera.location=direction
    camera.rotation_euler=(Vector(focus)-Vector(direction)).to_track_quat('-Z','Y').to_euler()
    scene.camera=camera
    scene.world=bpy.data.worlds.new('Cool ambient')
    scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.31,.39,.47,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.47
    if ground is not None:
        bpy.ops.mesh.primitive_plane_add(size=15,location=(0,0,ground))
        mat=bpy.data.materials.new('Backdrop')
        mat.use_nodes=True
        shade=mat.node_tree.nodes['Principled BSDF']
        shade.inputs['Base Color'].default_value=(.042,.066,.078,1)
        shade.inputs['Roughness'].default_value=.72
        bpy.context.object.data.materials.append(mat)
    size=max(width,.4)
    for label,offset,shape,watts,tint in (
            ('Left softbox',(-.86,-1.1,1.47),(.95,.84),42,(1,.94,.84)),
            ('Window rim',(.65,.87,1.0),(.88,.45),27,(.68,.86,1)),
            ('Camera bounce',(.75,-.93,.47),(.7,.86),10,(.87,.95,1))):
        data=bpy.data.lights.new(label,type='AREA')
        data.energy=watts*size*size
        data.shape='RECTANGLE'
        data.size=shape[0]*size
        data.size_y=shape[1]*size
        data.color=tint
        light=bpy.data.objects.new(label,data)
        scene.collection.objects.link(light)
        light.location=Vector(focus)+Vector(offset)*size
        light.rotation_euler=(Vector(focus)-light.location).to_track_quat('-Z','Y').to_euler()


def recovery(folder,mat,stage_id=0,offset=(0,0,0),angle=100):
    data=load_case(folder)
    origin=lambda k: data[k].matrix_world.translation.copy()
    home,bay=origin('Home'),origin('Bay')
    hinge=origin('Hinge')
    lid=Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(-angle),4,'X') @ Matrix.Translation(-hinge)
    state=('Covered','Wrapped','Sealed')[min(stage_id,2)]
    meshes=[]
    for name,ob in data.items():
        if ob.type!='MESH':continue
        if name in ('Covered','Wrapped','Sealed'):
            ob.hide_render=name!=state
            if stage_id>=3: ob.matrix_world=Matrix.Translation(bay-home) @ ob.matrix_world
        if name=='Folded': ob.hide_render=stage_id>=1
        if name=='EmptyBag': ob.hide_render=stage_id>=2
        if name=='Coolant' and stage_id<4:
            ob.matrix_world=Matrix.Translation(origin('CoolantHome')-origin('CoolantGrip')) @ ob.matrix_world
        if name=='Lid': ob.matrix_world=lid @ ob.matrix_world
        place_material(ob,mat)
        ob.matrix_world=Matrix.Translation(offset) @ ob.matrix_world
        meshes.append(ob)
    for ob in data.values():
        if ob.type=='EMPTY': bpy.data.objects.remove(ob,do_unlink=True)
    return meshes


def setup(name,folder):
    mat=print_material()
    if name=='Station':
        recovery(folder,mat,0,angle=93)
        stage(.89,(.018,-1,1.47),(-.18,0,.066))
    elif name=='Packed':
        meshes=recovery(folder,mat,4,angle=97)
        for o in meshes:
            if o.name=='Board': o.hide_render=True
        stage(.646,(.19,-.76,.85),(0,.028,.144))
    elif name=='Wrapped':
        recovery(folder,mat,1,angle=93)
        stage(.403,(-.529,-.49,.66),(-.381,-.055,.038))
    else:
        from preview_trail import trail
        trail(name,folder,mat,stage)


def render(scene,full):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup(scene,OUT if full else TEMP)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.device='CPU'
    sc.render.threads_mode='FIXED'
    sc.render.threads=2
    sc.cycles.samples=11 if full else 4
    sc.cycles.max_bounces=4
    sc.cycles.transparent_max_bounces=16
    sc.cycles.use_denoising=True
    sc.render.resolution_x=1450 if full else 912
    sc.render.resolution_y=round(sc.render.resolution_x*.708)
    sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.image_settings.file_format='JPEG' if full else 'PNG'
    sc.render.image_settings.color_mode='RGB'
    sc.render.image_settings.quality=95
    sc.render.use_stamp=False
    sc.render.use_stamp_filename=False
    sc.render.filepath=str((DOC if full else TEMP)/(scene+('.jpg' if full else '.png')))
    bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('scenes',nargs='+')
    parser.add_argument('--full',action='store_true')
    args=parser.parse_args()
    (DOC if args.full else TEMP).mkdir(exist_ok=True,parents=True)
    for name in args.scenes: render(name,args.full)
