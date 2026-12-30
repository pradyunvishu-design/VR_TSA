"""Survey vest panels fitted over the original sleeves and collared shirts."""
import math

import numpy as np
from headwear import glasses, helmet, secured_hair
from rig import smooth


def upper(f, side, rear, u, t, extra=0.):
    """Panel coordinates from centre to armhole and underarm to shoulder."""
    u, t = np.broadcast_arrays(u, t)
    low = f.shoulder-.107
    height = low + np.minimum(t, .80)*.147
    cut = .51 * (smooth(.60, .93, t) if rear else t**1.10)
    outside = math.pi*.5 - .49*np.sin(np.pi*t*.78)**.65
    arc = cut + u*(outside-cut)
    angle = side*(np.pi - arc if rear else arc)
    panel = f.torso(angle, height, .0105 + extra)
    # The rolled edge passes over the actual shoulder profile, leaving a V
    # opening at the front. Back and front share the same shoulder line.
    ratio = smooth(.68, 1., t)
    shoulder_x = f.j['UpperArm_R'][0]
    target = np.stack([side*(.051 + u*(shoulder_x-.057)),
                       np.full(u.shape, f.j['UpperArm_R'][1]-.002),
                       f.shoulder+.063 - .026*u + extra], axis=-1)
    ridge = .007*np.sin(ratio*math.pi)
    panel = panel * (1.-ratio[..., None]) + target * ratio[..., None]
    panel[..., 2] += ridge
    return f.shoulder_contact(panel, side, rear, t, .0065 + extra)


def columns(t, far):
    """Keep the reflective tape continuous as the shoulder panel narrows."""
    half = .079 + .107*t**1.25
    centre = .414 + .059*t
    a, b = centre - half, centre + half
    if far:
        return [0., a*.56, a, b, b*.5+.5, 1.], [1,1,2,1,1]
    return [0., .022, a*.55, a, centre, b, b+(1-b)*.44, b+(1-b)*.75, .979, 1.], [0,1,1,2,2,1,1,1,0]


def quarter(g, side, rear, main):
    f = g.fit
    palette = np.array(['binding', main, 'reflective'])
    z = f.waist + np.array([.008, .012, .031, .055, .071, .095, .118, .141])
    z = np.r_[z, f.shoulder-.107]
    angles, tags = columns(0., g.lod)
    a = np.array(angles) * math.pi*.5
    theta = side*(math.pi-a if rear else a)
    lower = f.torso(theta[None, :], z[:, None], .0105)
    low_tags = np.broadcast_to(np.array(tags), (len(z)-1, len(tags))).copy()
    low_tags[2] = low_tags[4] = 2
    low_tags[0] = 0
    if not g.lod:
        low_tags[:, -1] = 0
        if rear:
            low_tags[1:, 0] = low_tags[1:, 1]
        else:
            low_tags[:, 0] = 0
    reverse = (side < 0) != rear
    g.grid(lower, palette[low_tags], 'vest', reverse=reverse)
    top = []
    heights = [0., .13, .32, .50, .63, .72, .79, .86, .93, 1.]
    if g.lod:
        heights = [0., .23, .6, .77, .90, 1.]
    for t in heights:
        col, tags = columns(t, g.lod)
        top.append(upper(f, side, rear, col, t))
    g.grid(top, palette[tags], 'vest', reverse=reverse)
    if rear or g.lod:
        return
    if side < 0:
        badge(f, g, side)
    else:
        # A small webbing loop mounted over the shoulder tape.
        for left, right, lo, hi, pad, color in [
            (.315,.590,.235,.310,.0018,'rubber'), (.345,.555,.251,.296,.0026,'leather'),
            (.357,.545,.268,.281,.0034,'stitched')]:
            u, t = np.meshgrid(np.linspace(left, right, 4), np.linspace(lo, hi, 3))
            g.grid(upper(f, side, False, u, t, pad), color, 'vest')


def badge(fit, g, side):
    # A laminated, unbranded ID tab with a punched slot and colour bars.
    for a, b, start, end, pad, tag in [
        (.242,.661,.040,.313,.0030,'binding'), (.267,.636,.057,.296,.0038,'shell'),
        (.268,.635,.238,.296,.0045,'ocean'), (.390,.520,.295,.337,.0045,'rubber'),
        (.295,.445,.104,.213,.0045,'mist'), (.472,.602,.174,.203,.0045,'storm'),
        (.472,.588,.118,.138,.0045,'steel'),
    ]:
        u, t = np.meshgrid(np.linspace(a, b, 5), np.linspace(start, end, 4 if pad < .004 else 2))
        g.grid(upper(fit, side, False, u, t, pad), tag, 'vest', reverse=True)


def work(g):
    main = 'lemon' if g.fit.name in ('Ethan', 'Amara', 'Marcus', 'Evelyn') else 'orange'
    color = 'shell' if g.fit.name in ('Olivia', 'Daniel', 'Evelyn') else 'safety'
    for side in [-1, 1]:
        for rear in [False, True]:
            quarter(g, side, rear, main)
    helmet(g, color)
    glasses(g)
    if g.fit.name == "Sofia":
        secured_hair(g)
