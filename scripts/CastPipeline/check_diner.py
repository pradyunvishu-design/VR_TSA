"""Rehearse the PULSE supported lean on reimported adult rigs. No Unity affordance claims."""
import argparse
import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector
from build import DEFAULT_OUTPUT
from rig import CAST, REFERENCE, coords
from review import load, pose, clinical_reach, clear_torso, material, studio, shot
from clearance import ease

UP = Vector((0.,0.,1.))
AHEAD = Vector((0.,-1.,0.))
SIDE = Vector((1.,0.,0.))
FOOT = ('Foot_L','Foot_R')


def position(rig, lean):
    joints = rig.pose.bones
    feet = [joints[k].head.copy() for k in FOOT]
    hips = joints['Hips']
    axis = (joints['Neck'].head - hips.head).normalized()
    current = math.atan2(axis.dot(AHEAD),axis.dot(UP))
    angle = (math.radians(78)-current)*ease(lean)
    legs = [(joints[k],joints[k].matrix.copy()) for k in ('Thigh_L','Thigh_R')]
    pivot = hips.head.copy()
    hips.matrix = Matrix.Translation(pivot) @ Matrix.Rotation(angle,4,SIDE) @ Matrix.Translation(-pivot) @ hips.matrix
    bpy.context.view_layer.update()
    for joint, original in legs:
        joint.matrix = original
    bpy.context.view_layer.update()
    axis = (joints['Neck'].head - hips.head).normalized()
    assert abs(math.atan2(axis.dot(AHEAD),axis.dot(UP)) - current - angle) < .001
    return max((foot-joints[name].head).length for foot,name in zip(feet,FOOT))


def check(name, output, renders):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    height = CAST[name][1]
    rig, bodies = load(DEFAULT_OUTPUT/(name+'.fbx'))
    body = bodies['Body_LOD0']
    driver, extras = load(REFERENCE.parent/'DiningMan.fbx', True)
    if renders:
        for obj in extras.values(): obj.hide_render = True
        bodies['Body_LOD1'].hide_render = True
        material(body, DEFAULT_OUTPUT/(name+'_Atlas.png'))
        scene = studio(12)
        scene.render.image_settings.file_format = 'JPEG'
        scene.render.image_settings.quality = 93
    action = next(a for a in bpy.data.actions if a.name.endswith('|DistressLoop'))
    low,high = (int(t) for t in action.frame_range)
    trials, drift, back_height = 0,0.,[]
    for frame in sorted(set(int(n) for n in np.linspace(low,high,5))):
        for i in range(13):
            pose(rig,driver,action,frame)
            drift = max(drift,position(rig,i/12))
            clinical_reach(rig,1)
            clear_torso(rig,height,None)
            joints = rig.pose.bones
            up = (joints['Neck'].head-joints['Hips'].head).normalized()
            front = up.cross(SIDE).normalized()
            if front.dot(AHEAD) < 0: front *= -1
            back = joints['Chest'].head + up*(.052*height) - front*(.085*height)
            if i==12:
                back_height.append(back.z)
                assert .81 <= back.z <= 1.47, (name,'shoulder blade height',back)
            dg = bpy.context.evaluated_depsgraph_get()
            for mesh in bodies.values():
                p = coords(mesh.evaluated_get(dg).data)
                assert np.all(np.isfinite(p))
                assert np.max(np.ptp(p,axis=0)) < 1.22*height
                trials += 1
            if renders and frame==low and i in (0,6,12):
                shot(scene,rig,body,(0,-.275,.86),83,2.25,output/f'{name}-{i:02}.jpg',(896,1000))
    assert drift < .0005,(name,drift)
    print(f'PASS {name}: {trials} poses across both levels, foot drift {drift*1000:.3f} mm, '
          f'supported back site height {min(back_height):.3f}–{max(back_height):.3f} m',flush=True)


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--render', choices=[n for n,(age,_) in CAST.items() if age>=18])
    parser.add_argument('--output', type=Path, default=Path('tmp/diner-lean'))
    args=parser.parse_args()
    args.output.mkdir(exist_ok=True,parents=True)
    for name,(age,_) in CAST.items():
        if age>=18: check(name,args.output,args.render==name)
