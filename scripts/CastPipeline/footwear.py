"""Lightweight weather overshoes fitted to the supplied low-top silhouettes."""
import numpy as np
from cloth import angles
from scipy.spatial import ConvexHull
from tailoring import GAITERS, tile


def boot(g, sign, main):
    f = g.fit
    side = '_L' if sign < 0 else '_R'
    w = f.p[tile(f.uv, 'Shoes') & (f.p[:, 0]*sign > 0)]
    loa, hia = w[:, 1].min(), w[:, 1].max()
    heel = w[w[:, 1] > hia-.009, :2].mean(0)
    toe = w[w[:, 1] < loa+.009, :2].mean(0)
    forward = toe - heel
    forward /= np.linalg.norm(forward)
    across = np.array([-forward[1], forward[0]])
    foot = f.j['Foot'+side][:2]
    t = (w[:, :2]-foot) @ forward
    width = np.clip(np.ptp((w[:, :2]-foot) @ across)*.56, .029, .036)
    reach, back = t.max()+.002, -t.min()+.002

    def ring(a, level, front, rear, scale):
        # Square heel, curved toe and a little extra room across the forefoot.
        sine, cosine = np.sin(a), np.cos(a)
        x = np.sign(sine)*abs(sine)**.79 * width * scale * (1.+.08*cosine)
        y = (front-rear)*.5 + (front+rear)*.5 * np.sign(cosine)*abs(cosine)**.68
        p = foot + x[:, None]*across + y[:, None]*forward
        z = level + np.maximum(cosine, .0)**3 * .0025
        return np.column_stack([p, z])

    profile = [
        (.0005, .017, .0, .0, 'rubber'), (.0005, reach-.004, back-.002, .88, 'rubber'),
        (.006, reach, back, 1., 'rubber'), (.011, reach, back, 1., 'welt'),
        (.014, reach-.001, back-.001, .995, 'rubber'),
        (.023, reach-.003, back-.002, .964, main), (.031, reach-.011, back-.005, .922, main),
        (.037, reach-.027, back-.006, .898, main), (.047, .059, back-.005, .91, main),
        (.060, .043, back-.004, .926, main), (.073, .037, back-.003, .96, 'binding'),
        (.081, .038, back-.002, 1., 'binding'), (.087, .036, back-.004, .97, 'knit_ink'),
        (.084, .020, back-.017, .62, 'knit_ink'),
    ]
    if g.lod:
        profile = [profile[i] for i in (0, 2, 4, 6, 8, 10, 12, 13)]
    a = angles(10 if g.lod else 18)
    rows = [ring(a, *p[:4]) for p in profile]
    if f.name in GAITERS:
        pants = f.p[tile(f.uv, 'Lower') & (f.p[:, 0]*sign > 0) & (abs(f.p[:, 2]-.085) < .021)]
        silhouette = ConvexHull(pants[:, :2] - foot).equations
        radial = forward*np.cos(a)[:, None] + across*np.sin(a)[:, None]
        planes = radial @ silhouette[:, :2].T
        span = np.min(-silhouette[:, 2] / np.maximum(.001, planes), axis=1)
        # A folded gaiter covers the original low-top cuffs when the
        # source trousers are wider than the laced upper.
        cuff = [(.070, .005), (.084, .006), (.097, .005), (.098, -.009)]
        if g.lod:
            cuff.pop(1)
        rows[-len(cuff):] = [np.column_stack([foot + radial*(span+extra)[:, None],
                                              np.full(len(a), level)]) for level, extra in cuff]
    color = np.array([p[4] for p in profile[:-1]])[:, None]
    binding = 'boot'+side
    g.grid(rows, color, binding, closed=True)
    if g.lod:
        return
    # The elastic laces follow the sloping tongue through four eyelet rows.
    pairs = [ring(np.array([-.46, .46]), *p[:4]) for p in profile[7:11]]
    for flip in (0, 1):
        path = []
        for i in range(len(pairs)-1):
            lo, hi = pairs[i][flip ^ (i%2)], pairs[i+1][1 ^ flip ^ (i%2)]
            front = (lo+hi)*.5
            front[:2] += forward*.007
            front[2] += .005
            path.extend([lo, front])
        path.append(hi)
        g.pipe(path, .0011, 'cord', binding, 4)


def boots(g):
    main = 'night' if g.role == 'Work' else ('rust' if g.fit.name in ('Maya','Olivia') else 'cocoa')
    for sign in (-1, 1):
        boot(g, sign, main)
