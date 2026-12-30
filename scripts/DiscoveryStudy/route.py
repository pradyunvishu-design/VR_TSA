"""Hypothetical neutral landmark route. Evaluates sight lines and usable space only."""
from __future__ import annotations

import numpy as np
from world import norm
from motion import assess_path

BRIDGE = np.array([1.4, 0, -22.6])
AISLE = np.array([1.4, 0, -15.5])
NEAR = np.array([.45, 0, -13.7])
FAR = np.array([0., 0, -4.55])
HEIGHTS = (1.20,1.65,1.95)


def disk(point, radius=.6):
    rings = [point[None]]
    for r in (radius*.5, radius):
        t = np.arange(24) * np.pi/12
        rings.append(point + r*np.stack((np.cos(t),t*0,np.sin(t)),axis=1))
    return np.concatenate(rings)


def segment(a,b):
    return np.linspace(a,b,num=1+int(np.ceil(norm(a-b)/.05)))


def walk(room, models, physics, profiles, speeds):
    # Route is identical for every possible visit. The stops are never assignments.
    way = [room.spawn*np.array([1.,0.,1.]),BRIDGE,AISLE,NEAR,FAR]
    line = np.concatenate([segment(a,b) for a,b in zip(way,way[1:])])
    distances = np.cumsum(norm(np.diff(way,axis=0)))
    boxes = [b for b in room.boxes if not b.trigger]
    blocked = [b.name for b in boxes if b.blocked(line).any()]
    print("  route cumulative m", distances.round(2), "blocked", blocked)
    assert not blocked, "recheck common approach"
    points = np.array([(x,0.,z) for x,z in room.marks])
    cadence(way,points,profiles,speeds)
    for mode, speed in speeds:
        print("  ",mode,end="")
        assess_path(way,speed,(physics,room.art),points,models,profiles)
    for here, label, marks in ((NEAR, "southern", points[6:]), (FAR, "northern", points[:6])):
        for radius in (.60, .80, 1., 1.85):
            review_radius(physics, room.art, boxes, models, here, label, marks, radius)


def review_radius(physics, art, boxes, models, here, label, marks, radius):
    # The outermost circle represents the original advance distance. Keep
    # measuring it for comparison without treating its missed views as current.
    samples = disk(here, radius)
    blocked = [b.name for b in boxes if b.blocked(samples).any()]
    # Check each sight after turning to face the person. Three points match
    # the current checks for the head/chest and standing 1.28 m fallback.
    eyes = np.concatenate([samples + (0.,height,0.) for height in HEIGHTS])
    targets = marks[:,None,None,:] + np.stack(list(models.values()))[None]
    rays = np.broadcast_to(targets,(len(eyes), *targets.shape))
    origins = np.broadcast_to(eyes[:,None,None,None],rays.shape)
    sight = np.array([bvh.clear(origins.reshape(-1,3),rays.reshape(-1,3))
                     for bvh in (physics,art)]).all(axis=0).reshape(rays.shape[:-1])
    lengths = norm(rays-origins)
    head_max = lengths[...,0].max()
    blocked_eye = ~np.any(sight & (lengths<=9),axis=-1)
    misses = blocked_eye.sum(axis=(0,2))
    if radius <= 1:
        assert not blocked and not blocked_eye.any() and sight[...,0].all() and head_max<=9
    print(f"  {label} r={radius:.2f} blocked {blocked} head range {lengths[...,0].min():.2f}..{head_max:.2f}"
          f" missing {misses} of {blocked_eye.size} head obscured {np.count_nonzero(~sight[...,0])}")


def cadence(way, marks, profiles, speeds):
    """Sensitivity study. Players manually look around at both stops, starting after 2 s.
    Consider only settled outlook scans, never free walking or looking around on the way.
    Use a conservative 30° horizontal view inside both of our test projections.
    """
    dist = np.cumsum(norm(np.diff(way,axis=0)))
    bridge, loop = dist[-2], dist[-1]-dist[-2]
    # Use one complete rotation allowance and no timer or speed changes.
    for mode, speed in speeds:
        score = profiles[profiles["scored"]==1]
        eligible = score["begin"] + 180/220
        which = score["mark"].astype(int)
        near = which>=6
        approach = np.where(near[:,None], NEAR, FAR)
        delta = marks[which]-approach
        yaw = np.degrees(np.arctan2(delta[:,0],delta[:,2]))
        yaw[(yaw>0)&near]-=360
        # Near looks west then over the entry, far looks left to right.
        # 128° in four seconds. Follow-up viewing is a second manual pass.
        offset = np.where(near, -yaw-88., yaw+64.)/32
        assert offset.min()>=0 and offset.max()<=4
        start = 2 + bridge/speed
        pause = 4.
        half = pause + loop/speed
        first = start + np.where(near,0.,half)
        opens = first+np.maximum(0.,offset-15./32)
        shuts = first+np.minimum(4.,offset+15./32)
        # Strict gaze, and an audio-only lower-bound at the stops.
        def arrival(lo, hi, hold):
            trips = np.maximum(0, np.ceil((eligible+hold-hi)/(2*half)))
            start = np.maximum(eligible,lo+trips*2*half)+hold
            assert np.all(start<=hi+trips*2*half+1e-5)
            return (int(sum(trips==0)), int(trips.max()),
                    np.round(np.percentile(start,[50,95,100]),1))
        print("  cadence", mode, "sight", arrival(opens,shuts,.15), "sound",arrival(first,first+pause,0))
