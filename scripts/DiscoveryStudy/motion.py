"""Synthetic unassisted gaze along one neutral route, independent of visit assignment."""
import numpy as np
from world import norm

FPS = 20


def patrol(way, speed):
    samples = []
    p = way[0]
    yaw = -14.
    def leg(dest, direction, seconds):
        nonlocal p, yaw
        frames = max(1, int(np.ceil(seconds*FPS)))
        t = np.arange(1, frames+1) / frames
        dy = (direction-yaw+180)%360-180
        samples.append(np.column_stack((p+(dest-p)*t[:,None], yaw+t*dy)))
        p, yaw = dest, direction

    def face(bearing):
        angle = abs((bearing-yaw+180)%360-180)
        leg(p,bearing,angle/90.)

    def walk(dest):
        delta = dest-p
        face(np.degrees(np.arctan2(delta[0],delta[2])))
        leg(dest,yaw,norm(delta)/speed)

    leg(p,yaw,2.)
    for dest in way[1:-1]:
        walk(dest)
    for _ in range(3):
        face(-88.)
        leg(p,-216.,4.)
        walk(way[-1])
        face(-64.)
        leg(p,64.,4.)
        walk(way[-2])
    path = np.concatenate(samples)
    return path[:,:3]+(0.,1.65,0.), np.radians(path[:,3])


def assess_path(way, speed, geometry, marks, models, profiles):
    eyes, bearing = patrol(way,speed)
    poses = np.stack(list(models.values()))[:,0,:]
    target = (marks[:,None]+poses).reshape(-1,3)
    delta = target[None]-eyes[:,None]
    near = norm(delta)<=9.
    forward = np.column_stack((np.sin(bearing),np.zeros_like(bearing),np.cos(bearing)))
    # Conservative ±15° circular cone inside both lens tests.
    within = near & (np.sum(forward[:,None]*delta,axis=2)>=np.cos(np.radians(15))*norm(delta))
    origins = np.broadcast_to(eyes[:,None],delta.shape)[within]
    targets = np.broadcast_to(target[None],delta.shape)[within]
    hit, art = (rays.clear(origins,targets) for rays in geometry)
    false_positive = np.count_nonzero(hit & ~art)
    sight = within.copy()
    sight[within] = hit & art
    names = {name:i for i,name in enumerate(models)}
    use = profiles["mark"].astype(int)*len(names)+np.array([names[n] for n in profiles["lead"]])
    # Simulate observations only after both errands and the full extra settle allowance.
    t = (np.arange(len(eyes))+1) / FPS
    ready = (profiles["begin"]+180/220)[:,None]
    def first(gate, hold):
        active = gate.T[use] & (t >= ready)
        evidence = active.copy()
        for k in range(1,int(np.ceil(FPS*hold))):
            evidence[:,k:] &= active[:,:-k]
            evidence[:,:k] = False
        assert np.all(evidence.any(axis=1)), "route ended before sight"
        return t[np.argmax(evidence,axis=1)]

    visual = first(sight,.15)
    audible = first(near,0.)
    graded = profiles["scored"]==1
    def result(sec):
        return "/".join(f"{v:.1f}" for v in np.percentile(sec,[50,95,100]))
    print(f"    moving 9m T {result(visual[~graded])}, C sight {result(visual[graded])},"
          f" C sound {result(audible[graded])}, art mismatches {false_positive}/{sum(hit)}")
