"""Small CPU-only Blender studio. Render the actual exported FBX payload after re-import."""
import argparse
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector, Euler

from build import DEST, DOC, WORK


def translation(mm):
    return Matrix.Translation(Vector(mm)*.001)


def rotate(deg):
    return Euler(tuple(map(math.radians,deg)),'XYZ').to_matrix().to_4x4()


def material(folder):
    mat=bpy.data.materials.new('Field prints + roughness')
    mat.use_nodes=True
    links=mat.node_tree.links
    nodes=mat.node_tree.nodes
    atlas=nodes.new('ShaderNodeTexImage')
    atlas.image=bpy.data.images.load(str(folder/'FieldPrint.png'),check_existing=True)
    atlas.location=(-520,330)
    varnish=nodes.new('ShaderNodeUVMap')
    varnish.uv_map='Finish'
    varnish.location=(-790,-100)
    values=nodes.new('ShaderNodeSeparateXYZ')
    values.location=(-510,-100)
    main=nodes.get('Principled BSDF')
    links.new(atlas.outputs['Color'],main.inputs['Base Color'])
    links.new(atlas.outputs['Color'],main.inputs['Emission Color'])
    links.new(varnish.outputs['UV'],values.inputs['Vector'])
    links.new(values.outputs['X'],main.inputs['Roughness'])
    links.new(values.outputs['Y'],main.inputs['Emission Strength'])
    nodes.active=atlas
    return mat


def collect(name):
    collection=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    return collection


def place(folder,mat,name,mm=(0,0,0),angles=(0,0,0),*,lift=0,extend=False,lid=0,turn=0,lock=False,live=False):
    """Mount a model using the same exported interaction points as the Unity runtime."""
    prev=set(bpy.context.scene.objects)
    bpy.ops.wm.fbx_import(filepath=str(folder/(name+'.fbx')))
    incoming={o.name.split('.')[0]:o for o in set(bpy.context.scene.objects)-prev}
    objects=collect(name)
    root=bpy.data.objects.new(name,None)
    objects.objects.link(root)
    root.empty_display_size=.015
    root.matrix_world=translation(mm) @ rotate(angles)
    for key,ob in incoming.items():
        for col in list(ob.users_collection):
            col.objects.unlink(ob)
        objects.objects.link(ob)
        ob.parent=root
        if ob.type!='MESH':
            ob.empty_display_size=.004
            ob.hide_render=True
            ob.hide_set(True)
            continue
        ob.data.materials.clear()
        ob.data.materials.append(mat)
        pose=Matrix.Identity(4)
        if key=='Lid':
            hinge=Matrix.Translation(incoming['Hinge'].location)
            pose=hinge @ rotate((-lid*104,0,0)) @ hinge.inverted()
        if key=='Cap':
            pose=translation((0,-lift,0))
        if key=='Guard' and extend:
            pose=translation((0,16,0))
        raised=not lock and (name.endswith('applied') or abs(turn)>.36)
        if key=='Rod':
            centre=Matrix.Translation(incoming['Spindle'].location)
            pose=centre @ rotate((0,turn,0) if name.endswith('applied') else (0,0,-turn)) @ centre.inverted()
            if raised: pose=translation((0,-12,0) if name.endswith('applied') else (0,0,12)) @ pose
        if (key=='Riser' and not raised) or (key=='Lock' and not lock) or (key=='Connected' and not live):
            ob.hide_render=True
            ob.hide_set(True)
        ob.matrix_basis=pose @ ob.matrix_basis
    bpy.context.view_layer.update()
    return incoming


def lamp(name,pos,target,watts,scale,tint):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=watts
    data.shape='RECTANGLE'
    data.size,data.size_y=scale
    data.color=tint
    block=bpy.data.objects.new(name,data)
    bpy.context.scene.collection.objects.link(block)
    block.location=pos
    block.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()


def studio(width, eye, focus=(0,0,.02),dark=False):
    scene=bpy.context.scene
    camera=bpy.data.cameras.new('Product lens')
    camera.type='ORTHO'
    camera.ortho_scale=width
    camera.clip_start=.002
    obj=bpy.data.objects.new('Review camera',camera)
    scene.collection.objects.link(obj)
    scene.camera=obj
    obj.location=eye
    obj.rotation_euler=(Vector(focus)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    scene.world=bpy.data.worlds.new('Cool cyclorama')
    scene.world.color=(.39,.45,.54)
    scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.32,.39,.48,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.39
    bpy.ops.mesh.primitive_plane_add(size=15,location=(0,0,-.00025))
    base=bpy.data.materials.new('Slate')
    base.use_nodes=True
    shader=base.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value=(.038,.067,.086,1) if dark else (.45,.53,.52,1)
    shader.inputs['Roughness'].default_value=.87
    bpy.context.object.data.materials.append(base)
    lamp('Window',(-.68,-.31,.89),focus,24.0,(.68,.44),(1.,.92,.81))
    lamp('Rim',(.40,.67,.58),focus,18.5,(.82,.13),(.72,.87,1.))
    lamp('Bounce',(.55,-.64,.41),focus,5.8,(.82,.64),(.91,.95,1.))


def arrange(scene,folder):
    coat=material(folder)
    def gear(*args,**kw): return place(folder,coat,*args,**kw)
    if scene=='catalog':
        centre=(244,97,0)
        gear('kit',centre,lid=1)
        for i,name in enumerate(('safety','pressure','call','tourniquet','epinephrine','protect')):
            gear(name,(centre[0]+(i%3-1)*202,centre[1]+(i//3*2-1)*94,31))
        gear('preserve',(-349,229,0),lid=1)
        gear('shelter',(-430,-14,0))
        gear('monitor',(-213,-10,0))
        for i,name in enumerate(('water','backblows','thrusts','rub','loosen')):
            gear(name,(-507+i*149,-247,0))
        gear('pressure_applied',(280,-247,56),(-85,0,-13))
        gear('tourniquet_applied',(455,-247,53),(-85,0,-13),lock=True)
        studio(1.76,(.38,-1.9,1.79),(.015,.052,.183),True)
    elif scene=='windlass':
        gear('tourniquet_applied',(-86,7,54),(-87,0,-6),turn=58)
        gear('tourniquet_applied',(85,-9,54),(-87,0,-6),lock=True)
        studio(.365,(.096,-.64,.83),(0,0,.076))
    elif scene=='trainer':
        gear('epinephrine',(29,37,0),(0,0,-90))
        gear('epinephrine',(35,-37,0),(0,0,-90),lift=29,extend=True)
        gear('call',(-125,6,0),(0,0,-6))
        studio(.36,(.056,-.32,.87),(-.012,0,.025),True)
    elif scene in ('case','closed'):
        gear('kit',lid=1 if scene=='case' else 0)
        for i,name in enumerate(('safety','pressure','call','tourniquet','epinephrine','protect')):
            gear(name,((i%3-1)*202,(i//3*2-1)*94,31))
        if scene=='case': studio(1.55,(.43,-1.31,1.48),(.0,.10,.213),True)
        else: studio(.945,(.38,-1.31,1.3),(.0,.0,.078),True)
    elif scene=='recovery':
        gear('preserve',(77,69,0),lid=1)
        gear('preserve',(-162,-162,0),(0,0,6))
        studio(.975,(.28,-1.05,1.1),(-.046,.012,.109),True)
    elif scene=='hands':
        gear('safety',(-157,61,0),(0,0,4))
        gear('backblows',(0,64,0))
        gear('thrusts',(139,53,0))
        gear('rub',(-76,-129,0))
        gear('loosen',(84,-129,0))
        studio(.69,(.13,-.59,.97),(0,-.022,.01),True)
    elif scene=='winter':
        gear('shelter',(-99,41,0),(0,0,5))
        gear('protect',(107,49,0),(0,0,-7))
        gear('safety',(48,-126,0),(0,0,-70))
        studio(.57,(.27,-.68,.83),(0,-.02,.04),True)
    elif scene=='trauma':
        gear('tourniquet',(-106,-39,0),(0,0,-7))
        gear('pressure',(-81,70,0),(0,0,4))
        gear('tourniquet_applied',(106,64,53),(-85,0,-14),lock=True)
        gear('pressure_applied',(87,-40,55),(-85,0,-14))
        studio(.48,(.17,-.58,.77),(0,.01,.05))
    elif scene=='tools':
        for name,x in zip(('monitor','call','water'),(-110,6,103)):
            gear(name,(x,0,0),live=True)
        studio(.4,(.17,-.56,.88))


def setup_source():
    # Make the editable file useful to a human animator. Move each pivot to the same authored
    # point used by the Unity adapter. Keep references parented so artists can move the kit.
    anchors={'Cap':'CapGrip','Guard':'Contact','Lid':'Hinge','Rod':'Spindle'}
    for collection in bpy.data.collections:
        objects={o.name.split('.')[0]:o for o in collection.objects}
        for component,marker in anchors.items():
            if component not in objects: continue
            piece=objects[component]
            pivot=objects[marker].location.copy()
            piece.data.transform(Matrix.Translation(-pivot))
            piece.matrix_basis=piece.matrix_basis @ Matrix.Translation(pivot)
            if component=='Lid':
                handle=objects['Handle']
                relative=handle.location.copy()-pivot
                handle.parent=piece
                handle.location=relative
        for key,member in objects.items():
            if member.type=='MESH':
                member.name=collection.name+' - '+key
                member.data.name=member.name
    bpy.context.view_layer.update()
    rack=bpy.data.collections['kit']
    for i,name in enumerate(('safety','pressure','call','tourniquet','epinephrine','protect')):
        slot=next(o for o in rack.objects if o.name=='Slot'+str(i))
        parent=bpy.data.objects[name]
        pose=parent.matrix_world.copy()
        parent.parent=slot
        parent.matrix_world=pose
    # Opening this file should frame the actual kit in the saved viewport.
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.region_3d.view_perspective='CAMERA'
                area.spaces.active.overlay.show_overlays=False
                area.spaces.active.shading.color_type='TEXTURE'
    bpy.context.view_layer.update()


def render(scene,folder,quality=12,width=1120,destination=WORK,save=False,pack_only=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arrange(scene,folder)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.render.threads_mode='FIXED'
    sc.render.threads=2
    sc.cycles.device='CPU'
    sc.cycles.samples=quality
    sc.cycles.max_bounces=4
    sc.cycles.use_denoising=True
    sc.render.resolution_x=width
    sc.render.resolution_y=round(width*.625)
    sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.image_settings.file_format='JPEG' if destination==DOC else 'PNG'
    sc.render.image_settings.quality=95
    sc.render.image_settings.color_mode='RGB'
    sc.render.use_stamp_filename=False
    destination.mkdir(parents=True,exist_ok=True)
    suffix='.jpg' if destination==DOC else '.png'
    sc.render.filepath=str(destination/(scene+suffix))
    if save:
        if scene!='catalog':
            raise ValueError('Save the complete catalog as a Blender source rather than an isolated partial view')
        setup_source()
        bpy.ops.file.pack_all()
        for im in bpy.data.images:
            if im.packed_file:
                im.filepath='//FieldPrint.png'
                for item in im.packed_files:
                    item.filepath=im.filepath
        for screen in bpy.data.screens:
            for area in screen.areas:
                for space in area.spaces:
                    if space.type=='FILE_BROWSER' and space.params:
                        space.params.directory=b'//'
        sc.render.filepath='//catalog'+suffix
        source=Path(__file__).with_name('FieldKit.blend')
        temporary=WORK/'FieldKit.blend'
        bpy.ops.wm.save_as_mainfile(filepath=str(temporary),compress=True,relative_remap=False)
        temporary.replace(source)
        sc.render.filepath=str(destination/(scene+suffix))
    if not pack_only:
        bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('scenes',nargs='+')
    cli.add_argument('--full',action='store_true')
    cli.add_argument('--source',action='store_true')
    cli.add_argument('--pack-only', action='store_true', help='Update the editable Blender catalog without rendering')
    cli.add_argument('--from-assets',action='store_true',help='Read the candidate Unity FBX files instead of scratch output')
    cli.add_argument('--publish',action='store_true',help='Use the actual Unity asset folders and documentation output')
    flags=cli.parse_args()
    for item in flags.scenes:
        render(item, DEST if flags.publish or flags.from_assets or flags.pack_only else WORK, quality=14 if flags.full else 6,
               width=1680 if flags.full else 960,destination=DOC if flags.publish else WORK, save=flags.source or flags.pack_only, pack_only=flags.pack_only)
