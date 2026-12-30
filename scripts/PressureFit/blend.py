#!/usr/bin/env python3
"""Stress the transition into both worker animations at different update rates.

This reproduces the 160 ms two-clip fade with per-joint slerp in armature
space. Unity's import compression, Playables and script order still need an
Editor review.
"""
import json
import sys

sys.dont_write_bytecode = True
from worker import ADULTS, CASES, WORK, Worker
from measure import Patch, opposite_arm, sleeve, tree, visible_faces
from clearance import clear_torso
import bpy
import numpy as np
from mathutils import Matrix

STARTS = ((0.,30),(.27,60),(.61,90),(.87,72))


def source(driver,action,seconds,loop):
    driver.animation_data_create()
    driver.animation_data.action = action
    driver.animation_data.action_slot = action.slots[0]
    start,stop = action.frame_range
    at = start+seconds*30
    if loop:
        at = start+(at-start)%(stop-start)
    at = min(at,stop)
    bpy.context.scene.frame_set(int(at),subframe=at-int(at))
    return {b.name:(b.matrix_basis.to_quaternion(),b.matrix_basis.to_translation())
            for b in driver.pose.bones}


def transition(neutral,phase):
    def evaluate(rig,driver,onset,seconds):
        blend = min(1.,seconds/.16)
        cursor = phase*(neutral.frame_range[1]-neutral.frame_range[0])/30
        old = source(driver,neutral,cursor+seconds,True) if blend<1. else None
        next_pose = source(driver,onset,seconds,False)
        for bone in rig.pose.bones:
            bone.matrix_basis = Matrix.Identity(4)
            if bone.name not in next_pose:
                continue
            q,p = next_pose[bone.name]
            if old:
                q0,p0 = old[bone.name]
                q,p = q0.slerp(q,blend),p0.lerp(p,blend)
            bone.rotation_mode = 'QUATERNION'
            bone.rotation_quaternion = q
            if bone.name in ('Root','Hips'):
                bone.location = p
        bpy.context.view_layer.update()
    return evaluate


def examine(name,case):
    actor = Worker(name,case)
    skin = Patch(actor.left_faces)
    visible = actor.tris[visible_faces(actor)]
    forearm = Patch(visible[actor.left_sleeve[visible].min(1)>.48])
    opposite = opposite_arm(actor)
    gear = Patch(actor.gear_tris)
    torso = Patch(actor.torso['Work'])
    for phase,rate in STARTS:
        sampler = transition(actor.actions['Neutral'],phase)
        if hasattr(actor,'opening'):
            del actor.opening
        sampler(actor.rig,actor.driver,actor.actions['Onset'],0.)
        clear_torso(actor.rig,actor.h,'Work',False)
        p,g = actor.geometry()
        initial = len(forearm(p).overlap(gear(g)))
        speeds = [actor.point('ColdHandTarget')]
        hits, seams = [], []
        count = int(.75*rate)
        for tick in range(1,count+1):
            time = tick/rate
            site = actor.sample('Onset',time,min(1.,time*1.45),sampler=sampler)
            p,g = actor.geometry()
            hand,vest = skin(p),gear(g)
            for label,target in (('sleeve',tree(*sleeve(site))),('vest',vest),('shirt',torso(p)),
                                 ('other arm',opposite(p))):
                if hand.overlap(target):
                    hits.append([tick,label])
            if forearm(p).overlap(vest):
                hits.append([tick,'forearm'])
            if case==3:
                seams.append(actor.seam(p)*1000)
            speeds.append(actor.point('ColdHandTarget'))
        steps = np.linalg.norm(np.diff(speeds,axis=0),axis=1)
        print('Transition',name,case,rate,'neutral overlaps',initial,'onset events',len(hits),flush=True)
        yield dict(name=name,case=case,phase=phase,rate=rate,frames=count,hits=hits,neutral=initial,
                   step_mm=float(steps.max()*1000),seam=min(seams) if seams else None)


def main():
    rows = [r for name in ADULTS for case in CASES for r in examine(name,case)]
    WORK.mkdir(parents=True,exist_ok=True)
    (WORK/'transitions.json').write_text(json.dumps(rows,indent=2)+'\n')
    print(len(rows),'transitions',sum(row['frames'] for row in rows),'samples')
    for row in rows:
        assert not row['hits'],row
        assert row['seam'] is None or row['seam']>0,row


if __name__=='__main__':
    main()
