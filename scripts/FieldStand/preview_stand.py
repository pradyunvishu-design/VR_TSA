"""Blender Cycles review views of the reimported stand and the existing recovery assets."""
import argparse
import bpy
import sys

from stand import ROOT,TARGET,TEMP,RES,DOC
from kit import imported,split,turn,frame
sys.path.insert(0,str(ROOT/'scripts'))
from FieldCareArt.preview import print_material,stage,place_material,recovery


def render(view,full):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts,refs=split(imported((TARGET if full else TEMP)/'Stand.fbx'))
    mat=print_material()
    place_material(parts['Body'],mat)
    # RecoveryArt reimports into its own coordinate frame. Keep the real staged components.
    if view=='Setup':
        recovery(RES/'FieldCareArt',mat,0,offset=refs['Seat']*.001,angle=100)
        stage(1.71,(1.46,-2.15,1.59),(0,0,.57),ground=-.0001)
    elif view=='Reach':
        recovery(RES/'FieldCareArt',mat,1,offset=refs['Seat']*.001,angle=95)
        stage(.994,(-.225,-1.06,2.18),(0,.004,.953),ground=-.0001)
    elif view=='Approach':
        from survey import glove
        from render_kit import gauntlet
        hand,marks=glove(False)
        hand.hide_render=True
        recovery(RES/'FieldCareArt',mat,1,offset=refs['Seat']*.001,angle=100)
        # The tested right-hand hover is 10 mm above the zipper's hard face.
        rotation=turn('x',-60)
        aim=refs['Seat']+[-263,-126,28.2]
        wrist=frame(aim-rotation@marks['Pointer'],rotation)
        gauntlet(RES/'PersonalKit',False,'Point',wrist)
        stage(.446,(-.65,-.78,1.46),(-.113,-.105,.941),ground=-.0001)
    elif view=='Blank':
        stage(1.64,(-1.62,-2.29,1.67),(0,0,.47),ground=-.0001)
    elif view=='Packed':
        recovery(RES/'FieldCareArt',mat,4,offset=refs['Seat']*.001,angle=0)
        stage(1.63,(-2.15,-1.8,1.64),(0,0,.51),ground=-.0001)
    else: raise ValueError(view)
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.render.threads_mode='FIXED'
    scene.render.threads=2
    scene.cycles.samples=12 if full else 4
    scene.cycles.max_bounces=4
    scene.cycles.use_denoising=True
    scene.render.resolution_x=1320 if full else 720
    wide=view in ('Approach','Reach')
    scene.render.resolution_y=round(scene.render.resolution_x*(.708 if wide else 1.13))
    if not wide:scene.camera.data.ortho_scale*=.82
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.image_settings.file_format='JPEG' if full else 'PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.render.image_settings.quality=94
    scene.render.use_stamp=False
    scene.render.use_stamp_filename=False
    path=(DOC if full else TEMP)/(view+('.jpg' if full else '.png'))
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--full',action='store_true')
    parser.add_argument('views',nargs='+')
    args=parser.parse_args()
    (DOC if args.full else TEMP).mkdir(parents=True,exist_ok=True)
    for name in args.views:render(name,args.full)
