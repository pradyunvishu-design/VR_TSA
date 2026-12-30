#!/usr/bin/env python3
"""Deterministic workwear, palm, sleeve and hardware checks on reimported FBXs."""
import argparse
import json
import math
import sys

sys.dont_write_bytecode = True
import numpy as np

from worker import ADULTS, CASES, RUNTIME, WORK, Worker
from instruments import Instrument
from measure import Patch, contacts, fit, opposite_arm, sleeve, tree, trees, visible_faces

PHASES = ('Onset', 'Distress', 'Pressure', 'Relief', 'Monitor', 'Preserve')
RESOLVED = ('Relief', 'Monitor', 'Preserve')
FPS = 30


def require_runtime():
    """Flag a stale numerical mirror when a key pose or hardware constant changes."""
    for path, markers in {
        'Care/PressurePractice.cs': ('FromWound = .0635f', 'JointRadius = .043f',
                                     'HalfWidth = .019f', 'aboveElbow ? .083f'),
        'Cast/PulseCastActor.Pressure.cs': (
            '.63f * Tangent(forearm', '.60f * Tangent(toward', 'handSpan * (.673f * lateral + .385f * heel)',
            '(.375f * heel - .605f * direction)', 'Time.deltaTime*2.6f', 'upperFit.Palm + .0072f',
            '.071f * forearm, -forearm - .052f * heel', 'front * .95f - across * .50f - up * .38f',
            'supportWeight * 1.025f', 'forward * .18f + forearm * .15f', '(upperFit.Opening - .013f) * 1.5f',
            '.85f * Vector3.Cross(lateral, forearm)', 'forward - Vector3.up * .50f - across * .36f',
            'PadNormal * .060f + forearm * .041f : PadNormal * .090f - forearm * .065f',
            '.084f * Mathf.Max(1f, Member.height / 1.73f)'),
        'Cast/PulseCastActor.Clinical.cs': ('armCover.Place(true, root, end, PadNormal, mark)',
                                            'workshop ? -.01f : .15f', 'workshop ? .51f : .62f',
                                            'FitArm(SleeveRadius + .002f)'),
        'Cast/PulseCastActor.Motion.cs': ('2 or 3 => .98f', 'dt * 1.45f', 'forward * .93f - up * .27f + side * .34f',
                                         'forward * .67f - up * .63f - side * .40f'),
        'FieldKit/FieldInstrument.cs': ('? .0497f : .0528f', 'raised ? .012f : 0f'),
    }.items():
        code = (RUNTIME/path).read_text()
        for marker in markers:
            assert marker in code, f'Recheck {path} for {marker}'


def clip_points(worker, points):
    """Extrema of all weighted arm triangles in the 38 mm strap slab."""
    f = worker.site.strap_coords(points)[worker.arm_tris]
    lo, hi = f[:,:,1].min(1), f[:,:,1].max(1)
    f = f[(lo <= .019) & (hi >= -.019)]
    a,b = f.reshape(-1,3), np.roll(f,-1,axis=1).reshape(-1,3)
    edges = [a[np.abs(a[:,1]) <= .019]]
    for t in (-.019,.019):
        mask = (a[:,1] < t) != (b[:,1] < t)
        p,q = a[mask], b[mask]
        edges.append(p + (q-p)*((t-p[:,1])/(q[:,1]-p[:,1]))[:,None])
    return np.concatenate(edges)[:,[0,2]]


def placements(clip, phase, case):
    if clip == 'Pressure' and phase == 1:
        # Pull stroke, a half turn sampled every 22.5 degrees, then lock.
        for slack in (.012,.006):
            yield 'band', 0., slack, False
        for angle in range(9):
            yield 'band', angle/16, 0., False
        yield 'band', 0., 0., True
    elif clip == 'Distress' and phase == 1:
        yield 'band', .25, 0., False
    elif clip in RESOLVED:
        yield 'band', 0., 0., True
        if case == 2 and phase == 0:
            yield 'pad', 0., 0., False


def frames(action, every):
    start, end = map(round, action.frame_range)
    sample = set(map(round, np.linspace(start,end,5)))
    return range(start,end+1) if every else sorted(sample), sample


def run(name, case, level, every):
    a = Worker(name,case,level)
    gear = {'band':Instrument('tourniquet_applied')}
    if case == 2:
        gear['pad'] = Instrument('pressure_applied')
    stats = dict(name=name,case=case,lod=level,frames=0,band=0,pad=0,hits=[],wear=[],palm_hits=[],coat=[],hands=[])
    patches = (Patch(a.left_faces),Patch(a.gear_tris),Patch(a.torso['Work']))
    left, vest, shirt = patches
    active = a.tris[visible_faces(a)]
    opposite = opposite_arm(a)
    forearm = Patch(active[a.left_sleeve[active].min(1)>.48])
    # Compare the original pressure helper at the same point in the same source clip.
    for previous in (True,False):
        s = a.sample('Pressure',30,assist=1.,baseline=previous)
        p,g = a.geometry()
        stats['old_gap' if previous else 'new_gap'] = float(s.cover_gap(p[a.left]).min())*1000
        gear['band'].place(s,turns=.25,**({} if previous else fit(a)))
        hits = contacts(gear['band'], trees(a,p,g))
        stats['old_parts' if previous else 'new_parts'] = sorted(hits)
    centre, seam, gap, margin = [], [], [], []
    onset, arc, rest, support_gap = [], [], [], []
    for clip in PHASES:
        if clip not in a.actions:
            assert clip == 'Preserve' and case == 2
            continue
        times, samples = frames(a.actions[clip], every or clip=='Onset')
        for frame in times:
            # Native 30 Hz timing. The second half of Distress is a sustained
            # hold, as when the care reaction has returned to the looping clip.
            support = min(1.,frame*1.45/FPS) if clip=='Onset' else .98 if clip in RESOLVED else 1.
            phase = min(1.,frame*2.6/FPS) if clip=='Pressure' else max(0.,1.-frame*2.6/FPS) if clip=='Relief' \
                else float(clip=='Distress' and frame > max(samples)/2)
            s = a.sample(clip,frame,support,phase)
            assert s.upper and s.placement==.083
            p,g = a.geometry()
            assert np.isfinite(p).all() and np.isfinite(g).all()
            stats['frames'] += 1
            d = float(s.cover_gap(p[a.left]).min())*1000
            gap.append(d)
            hand = left(p)
            if case==3:
                seam.append(a.seam(p)*1000)
            if phase==1.:
                centre.append(float(hand.find_nearest(s.middle+s.n*s.radius)[3])*1000)
            elif phase==0. and clip not in ('Onset',):
                rest.append(d)
                if case==3:
                    end = s.middle + s.axis*(s.length*.5)
                    support_gap.append(float(hand.find_nearest(end)[3])*1000)
            elif phase:
                arc.append(d)
            if clip=='Onset':
                onset.append(a.point('ColdHandTarget')*1000)
            else:
                fitted = fit(a)
                reach = np.linalg.norm(clip_points(a,p)-fitted['offset'],axis=1).max()
                margin.append(1000*(fitted['radius']*math.cos(math.pi/40)-reach))
            outer = vest(g)
            for k,target in (('vest',outer),('shirt',shirt(p))):
                n = len(hand.overlap(target))
                if n:
                    stats['wear'].append([clip,frame,k,n])
            n = len(hand.overlap(opposite(p)))
            if n:
                stats['hands'].append([clip,frame,n])
            n = len(forearm(p).overlap(outer))
            if n:
                stats['coat'].append([clip,frame,n])
            n = len(hand.overlap(tree(*sleeve(s))))
            if n:
                stats['palm_hits'].append([clip,frame,n])
            if frame in samples:
                targets = trees(a,p,g)
                for part,angle,slack,lock in placements(clip,phase,case):
                    inst = gear[part]
                    inst.place(s,turns=angle,gap=slack,locked=lock,**(fit(a) if part=='band' else {}))
                    hits = contacts(inst, targets)
                    stats[part] += 1
                    if hits:
                        stats['hits'].append([clip,frame,part,angle,slack,lock,hits])
    stats.update(centre=(min(centre),max(centre)), gap=min(gap), margin=float(min(margin)),
                 seam=min(seam) if seam else None,rest=min(rest),arc=min(arc),
                 end=max(support_gap) if support_gap else None,
                 onset=float(np.linalg.norm(np.diff(onset,axis=0),axis=1).max()))
    print('Fit',name,case,level,'frames',stats['frames'],'palm %.2f–%.2f'%stats['centre'],
          'gap %.2f'%stats['gap'],'strap %.2f'%stats['margin'],'seam',round(min(seam),2) if seam else '-',
          'onset %.1f'%stats['onset'],'hardware',len(stats['hits']),'wear',len(stats['wear']),
          'cover',len(stats['palm_hits']),'forearm',len(stats['coat']),'hands',len(stats['hands']),flush=True)
    return stats


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--all-frames',action='store_true',help='Exercise every source key in all care clips')
    parser.add_argument('--name',choices=ADULTS)
    args = parser.parse_args()
    require_runtime()
    WORK.mkdir(parents=True, exist_ok=True)
    report = WORK/((args.name or 'all')+('-full' if args.all_frames else '-sample')+'.json')
    rows = []
    for name in ((args.name,) if args.name else ADULTS):
        for case in CASES:
            for level in (0,1):
                rows.append(run(name,case,level,args.all_frames))
                report.write_text(json.dumps(rows,indent=2)+'\n')
    print('Totals', {k:sum(r[k] for r in rows) for k in ('frames','band','pad')})
    for row in rows:
        label = row['name'],row['case'],row['lod']
        assert not row['hits'] and not row['new_parts'], (label,row['hits'])
        assert not row['palm_hits'] and not row['wear'], (label,row['palm_hits'][:2],row['wear'][:2])
        assert not row['coat'] and not row['hands'], (label,row['coat'][:2],row['hands'][:2])
        assert row['centre'][1] < 2. and row['gap'] > -.1 and row['margin']>0, label
        assert row['end'] is None or row['end']<6., label
        assert row['seam'] is None or row['seam']>0, label
        assert row['band']>0 and (row['case']==3 or row['pad']>0), label


if __name__=='__main__':
    main()
