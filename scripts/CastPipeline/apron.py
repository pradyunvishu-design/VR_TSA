"""Cross-back canvas aprons for service staff, cut to each wearer's own shirt."""
import numpy as np
from cloth import angles
from rig import smooth
from workwear import upper


def bib(f, u, t, lift=0.):
    u, t = np.broadcast_arrays(u, t)
    z = f.waist+.055 + .183*t
    spread = .71 + .59*(1-smooth(-.26, .64, t))
    return f.torso(u*spread, z, .0095+lift)


def panel(g):
    f = g.fit
    u, t = np.meshgrid(np.linspace(-1., 1., 11 if g.lod else 19), np.linspace(0, 1, 7 if g.lod else 14))
    g.grid(bib(f, u, t), 'canvas', 'cloth')
    if g.lod:
        return
    g.grid(bib(f, u[:2], np.broadcast_to([[.954], [1.]], u[:2].shape), .001), 'canvas_dark', 'cloth')
    g.grid(bib(f, u[:2], np.broadcast_to([[.966], [.971]], u[:2].shape), .0018), 'stitched', 'cloth')
    for side in (-1, 1):
        edge = np.broadcast_to([.968, 1.], t[:, :2].shape)
        g.grid(bib(f, edge*side, t[:, :2], .001), 'canvas_dark', 'cloth', reverse=side < 0)
    # Flat pencil pocket and a small folded canvas label.
    for a, b, lo, hi, lift, tag in [
        (.10, .66, .50, .80, .002, 'canvas_light'),
        (.10, .66, .765, .80, .003, 'canvas_dark'),
        (.135, .612, .515, .520, .003, 'stitched'),
        (.403, .585, .65, .724, .003, 'tan'),
        (.17, .218, .789, .895, .0035, 'steel'),
        (.17, .218, .895, .914, .0035, 'ink'),
    ]:
        col, row = np.meshgrid(np.linspace(a,b,6), np.linspace(lo,hi,5 if hi-lo > .20 else 2))
        g.grid(bib(f, col, row, lift), tag, 'cloth')


def straps(g, sign):
    f = g.fit
    for rear in (False, True):
        start = .758 if rear else .285
        levels = np.linspace(start, 1., (4 if rear else 7) if g.lod else (7 if rear else 14))
        rows = []
        for t in levels:
            span = .064 + .094*t**2
            centre = .418 + .011*t
            rows.append(upper(f, sign, rear, np.linspace(centre-span, centre+span, 3), t, -.002))
        first = rows[0]
        g.grid(rows, 'leather', 'vest', reverse=(sign < 0) != rear)
        if not rear:
            if not g.lod:
                # Brass adjuster and two rivets on the strap ends.
                knots = np.array([rows[i][j] for i, j in [(1,0), (1,2), (2,2), (2,0), (1,0)]])
                g.pipe(knots+(0.,-.0015,0.), .0013, 'brass', 'vest', 5)
                center = first[1] + (0., -.0013, .0028)
                g.pipe([center, center + (0.,-.0015,0.), center+(0.,-.0019,0.)],
                       [.0023, .0021, 0.], 'brass', 'vest', 8)
            continue
        # The two straps cross at the back and join opposite sides of the webbing.
        arc = sign*np.pi - np.arctan2(first[:,0], first[:,1]-np.interp(first[:,2], f.layers, f.centers))
        y = np.linspace(0., 1., 8 if g.lod else 16)[:, None]
        bottom = sign*np.pi + sign*np.linspace(.77, .52, 3)
        theta = arc * y + bottom * (1-y)
        z = first[:,2] * y + (f.waist + .061) * (1-y)
        tape = f.torso(theta, z, .0035 + smooth(.0, .19, y) * (.001 + .0022*(sign > 0)))
        tape[-1] = first
        g.grid(tape, 'leather', 'cloth', reverse=sign > 0)


def skirt(g, sign):
    f = g.fit

    def drape(u, t, lift=0.):
        vent = .033 * (1-smooth(.01, .53, t))
        theta = sign*(vent + u*(1.17-vent))
        z = f.waist - .129 + t*.190
        fold = .0021*np.sin(u*18) * (1.-smooth(.1, .93, t))
        p = f.torso(theta, z, .014 + fold + lift)
        p[..., 1] -= .006 * (1.-smooth(.13, .73, t))
        p[..., 2] += .002 * (1.-t) * np.sin(u*9.)
        return p

    u, t = np.meshgrid(np.linspace(0.,1.,6 if g.lod else 11), np.linspace(0.,1.,6 if g.lod else 14))
    section = 'skirt_L' if sign < 0 else 'skirt_R'
    g.grid(drape(u, t), 'canvas', section, reverse=sign < 0)
    if g.lod:
        return
    # Reinforced pocket lips, hem and a contrasting side tab.
    for a,b,lo,hi,lift,tag in [
        (.08,.84,.42,.91,.002,'canvas_light'), (.08,.84,.874,.91,.003,'canvas_dark'),
        (.104,.817,.444,.451,.003,'stitched'), (.08,.84,.879,.886,.004,'stitched'),
        (.0,1.,0.,.036,.0008,'canvas_dark'), (.0,1.,.025,.031,.0017,'stitched'),
    ]:
        x, y = np.meshgrid(np.linspace(a,b,8), np.linspace(lo,hi,7 if hi-lo > .40 else 2))
        g.grid(drape(x, y, lift), tag, section, reverse=sign < 0)
    if sign > 0:
        x, y = np.meshgrid(np.linspace(.763,.933,3), [.757,.832])
        g.grid(drape(x, y, .0045), 'tan', section)


def cafe(g):
    f = g.fit
    panel(g)
    a = angles(g.n)
    depth = .005 + .012*(1.-smooth(1.17, 1.60, abs(a)))
    belt = [f.torso(a, f.waist+k, depth) for k in (.050, .061, .072)]
    belt.insert(0, f.torso(a, f.waist+.050, -.001))
    belt.append(f.torso(a, f.waist+.072, -.001))
    g.grid(belt, 'canvas_dark', 'cloth', closed=True)
    for sign in (-1, 1):
        skirt(g, sign)
        straps(g, sign)
    if not g.lod:
        # A short folded towel hangs from a side webbing tab.
        steps = np.linspace(0., 1., 9)[:,None]
        t = np.linspace(.55, .885, 7)
        z = f.waist-.043 + steps*.114
        towel = f.torso(-t, z, .023+.002*np.cos(t*57))
        stripes = np.full((8, 6), 'stone', dtype='<U10')
        stripes[1] = 'ocean'
        g.grid(towel, stripes, 'skirt_L', reverse=True)
