"""Head-fitted knit caps, industrial helmets and protective eyewear."""
import math

import numpy as np
from cloth import angles
from tailoring import hat_edge


def cap_ring(fit, theta, rise, scale, helmet=False):
    """An inclined rim follows each wearer's actual skull and rests above the eyebrows."""
    theta, rise, scale = np.broadcast_arrays(theta, rise, scale)
    curls = fit.name in ('Amara', 'Noah')
    rear = .004 if helmet else .002
    arc = .010 if helmet else .005
    rx = fit.skull_x + arc + (.008 if curls else .002)
    ry = fit.skull_y + arc + (.007 if curls else .003)
    x = np.sin(theta)*rx*scale
    y = fit.hat_y + rear - np.cos(theta)*ry*scale
    z = hat_edge(fit.j, fit.height, y, helmet) + rise
    return np.stack((x, y, z), axis=-1)


def beanie(g, knit, accent):
    f = g.fit
    a = angles(g.n)
    crown = max(.067, float(f.head[:, 2].max() - f.eye[2]) + .021)
    profile = [(.012, .95), (.020, 1.), (crown*.45, .989), (crown*.67, .902),
               (crown*.84, .733), (crown*.94, .472), (crown*.991, .159), (crown, .002)]
    if g.lod:
        profile = [profile[i] for i in (0, 2, 3, 4, 5, 7)]
    rows = []
    for h, scale in profile:
        # Eight crown decreases give the knit a slight gather at the top.
        pinch = 1. + .011 * math.sin(h/crown*math.pi) * np.cos(a*8)
        p = cap_ring(f, a, h, scale*pinch)
        p[:, 1] += .007 * (h/crown)**2
        rows.append(p)
    g.grid(rows, knit, 'head', closed=True)
    brim = [(-.0003, .884), (0, .998), (.0025, 1.038), (.011, 1.053), (.019, 1.043),
            (.021, 1.026), (.021, .982)]
    if g.lod:
        brim = [brim[i] for i in (0, 2, 4, 6)]
    g.grid([cap_ring(f, a, dz, size) for dz, size in brim], knit, 'head', closed=True)
    if not g.lod:
        # Embroidered contrasting tab set slightly off-centre.
        theta = np.linspace(.28, .56, 5)
        g.grid([cap_ring(f, theta, dz, rad) for dz, rad in
                ((.003, 1.059), (.010, 1.074), (.018, 1.062))], accent, 'head')
        path = cap_ring(f, [.31, .398, .443, .475, .527], [.009, .013, .009, .011, .009], 1.082)
        g.pipe(path, .00057, 'peak', 'head', 4)


def helmet(g, color):
    f = g.fit
    a = angles(g.n)
    crown = max(.061, float(f.head[:, 2].max() - f.eye[2]) + .007)
    edge = 'brim' if color == 'safety' else 'steel'
    profile = [(.001, .992), (.007, 1.016), (.010, .989), (.015, .982),
               (.023, .950), (crown*.61, .887), (crown*.81, .71),
               (crown*.93, .50), (crown*.982, .272), (crown, .0)]
    if g.lod:
        profile = [profile[i] for i in (0, 1, 3, 5, 6, 7, 9)]
    rims = [cap_ring(f, a, rise, scale, True) for rise, scale in profile]
    g.grid(rims, color, 'head', closed=True)
    # A raised plastic peak extends beyond the eye protection at the front.
    lip = cap_ring(f, a, .0, 1.075, True)
    visor = np.maximum(0., np.cos(a))**3
    lip[:, 1] -= .024*visor
    lip[:, 2] -= .007*visor
    underside = lip - (0., 0., .0024)
    inner = cap_ring(f, a, -.002, .84, True)
    g.grid([inner, underside, lip], edge, 'head', closed=True)
    g.grid([lip, rims[1]], color, 'head', closed=True)
    if g.lod:
        return
    # Moulded crown ribs run from the front peak to the rear rim.
    for offset in (-.24, .0, .24):
        front = cap_ring(f, np.full(len(profile), offset), *np.array(profile).T, True)
        rear = cap_ring(f, np.full(len(profile), math.pi-offset), *np.array(profile).T, True)
        path = np.r_[front[3:-1], front[-1:], rear[-2:2:-1]]
        x = np.sin(offset) * (f.skull_x + .010)
        path[:, 0] = x * .90
        path[:, 2] -= abs(offset)*.005
        g.pipe(path, .0038 if offset == 0 else .0024, color, 'head', 7)
    # Small drainage rails and ventilator slots on each side.
    for sign in (-1., 1.):
        bands = np.linspace(1.06, 2.24, 9)*sign
        g.grid([cap_ring(f, bands, h, w, True) for h, w in
                ((.006, 1.022), (.010, 1.031), (.013, 1.007), (.014, .978))],
               color, 'head', reverse=sign < 0)
        for center in (1.30, 1.55, 1.80):
            span = np.linspace(center-.082, center+.082, 3)*sign
            g.grid([cap_ring(f, span, .017, .978, True), cap_ring(f, span, .0198, .970, True)],
                   'visor', 'head', reverse=sign < 0)


def glasses(g):
    """Open, wraparound eye guards keep the actual animated eyes visible."""
    f = g.fit
    eye_y, z = f.eye[1:]
    unit = f.skull_x/.043
    nose = f.head[(abs(f.head[:, 0]) < .008) & (abs(f.head[:, 2]-z) < .008)]
    bridge = min(float(nose[:, 1].min())-.002 if len(nose) else 0., eye_y-.020*unit)
    for sign in (-1, 1):
        def lens(dx, dz, outset=0., side=sign):
            return [side*dx*unit, eye_y - (.021 - .013*(dx/.041)**2)*unit - outset, z + dz*unit]
        rim = [lens(x, y) for x, y in [
            (.003, .006), (.008, .010), (.021, .012), (.034, .011), (.043, .008),
            (.042, .000), (.038, -.009), (.030, -.013), (.015, -.013),
            (.009, -.010), (.005, -.004), (.003, .006),
        ]]
        shaft = np.array([rim[4], [sign*.049*unit, eye_y+.004, z+.008],
                          [sign*.052*unit, f.hat_y-.007, z+.005],
                          [sign*.053*unit, f.hat_y+.010, z-.004]])
        if g.lod:
            g.pipe([*rim[:5], *shaft[1:]], .0019, 'visor', 'head', 4)
            continue
        g.pipe(rim[:5], .00185, 'visor', 'head', 6)
        g.pipe(rim[4:], .00094, 'steel', 'head', 5)
        g.pipe(shaft, [.0022, .0024, .0023, .0019], 'visor', 'head', 6)
        g.pipe(shaft[:2] + (sign*.001, -.0007, .00025), .00165, 'lemon', 'head', 4)
        # Narrow reflected strokes only along the outer corner of the lens.
        for distance, length in ((.034, .006), (.037, .003)):
            g.pipe([lens(distance, .007), lens(distance-.003, .007-length)], .00032, 'glint', 'head', 4)
    g.pipe([(-.0042*unit, eye_y-.020*unit, z+.006), (0., bridge, z+.008),
            (.0042*unit, eye_y-.020*unit, z+.006)], .00186, 'visor', 'head', 5)


def secured_hair(g):
    """A low gathered knot tucks Sofia's long lengths below the rear hard-hat band."""
    f = g.fit
    a = angles(12 if g.lod else 24)
    rear = f.skull_back + .013
    z = f.eye[2] - .035
    rows = []
    for t in np.linspace(.04, math.pi, 6 if g.lod else 12):
        r = math.sin(t) * (1 + .087*np.cos(7*a + t*2.7))
        x = np.sin(a)*r*.030
        y = rear - math.cos(t)*.024 + np.zeros_like(a)
        height = z + np.cos(a)*r*.023 - math.cos(t)*.003
        rows.append(np.stack([x, y, height], axis=1))
    g.grid(rows, 'auburn', 'head', closed=True)
