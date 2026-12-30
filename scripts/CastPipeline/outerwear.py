"""Measured insulated shells, quilted sleeves and cold-weather collars."""
import numpy as np
from cloth import angles
from headwear import beanie
from rig import smooth

# Independent colourways derived from the supplied everyday wardrobe.
COLD = {
    'Amara': ('clay', 'storm', 'knit_ink', 'cedar'),
    'Olivia': ('pearl', 'ocean', 'knit_pool', 'clay'),
    'Sofia': ('brick', 'wine', 'knit_snow', 'wine'),
    'Evelyn': ('ocean', 'storm', 'knit_berry', 'stone'),
    'Ethan': ('spruce', 'ink', 'knit_saffron', 'leather'),
    'Marcus': ('aurora', 'storm', 'knit_storm', 'cedar'),
    'Daniel': ('cobalt', 'storm', 'knit_ink', 'saffron'),
    'Maya': ('orchid', 'wine', 'knit_snow', 'orchid'),
    'Noah': ('ocean', 'ink', 'knit_saffron', 'night'),
    'Ava': ('saffron', 'cedar', 'knit_orchid', 'cedar'),
    'Lucas': ('red', 'storm', 'knit_ink', 'red'),
}


def shell_ring(fit, theta, z, depth):
    """Clear the original lower waistband. Slightly narrow the underarm region."""
    side = np.sin(theta)**2
    arm = 1 - smooth(fit.shoulder-.083, fit.shoulder-.008, z)
    p = fit.torso(theta, z, depth - side*arm*.008)
    p[..., 2] += .0033*np.cos(theta*2) - .002*np.cos(theta)
    return p


def quilt(start, end, channels, far):
    result = [(start, 0.)]
    for i in range(channels):
        offsets = [(.48, 1.), (1., 0.)] if not far else [(1., .7)]
        for t, fill in offsets:
            result.append((start + (end-start) * (i+t)/channels, fill))
    return result


def collar(fit, a, height, width):
    x = np.sin(a)*width
    y = fit.j['Neck'][1] - .004 - np.cos(a)*width*.91
    rear = (1. - np.cos(a))*.5
    z = fit.shoulder + height + rear*(.007 + .016*smooth(.036, .070, height))
    return np.stack((x, y, z), axis=-1)


def jacket(g, main, secondary, accent):
    f = g.fit
    a = angles(g.n)
    hem, upper = f.waist-.022, f.shoulder-.047
    layers = [(hem, .004), (hem+.007, .011)]
    layers.extend((z, .011 + .0041*t) for z, t in quilt(hem+.012, upper, 5, g.lod))
    rows = [shell_ring(f, a, z, pad) for z, pad in layers]
    # A turned hem closes the underside over the original trousers.
    end = rows[0].copy()
    end[:, :2] *= .72
    end[:, 2] += .002
    g.grid([end, rows[0], rows[1]], 'binding', 'shell', closed=True)
    if g.lod:
        g.grid(rows[1:], main, 'shell', closed=True)
    else:
        g.grid(rows[1:3], main, 'shell', closed=True)
        for i in range(2, len(rows)-1, 2):
            g.grid(rows[i:i+3], main, 'shell', closed=True)
    neck = collar(f, a, .044, .060)
    yoke = [rows[-1], shell_ring(f, a, f.shoulder-.014, .013),
            shell_ring(f, a, f.shoulder+.010, .010), shell_ring(f, a, f.shoulder+.029, .005)]
    yoke[-1][:, 0] *= .88
    yoke[-1][:, 2] -= .007*np.sin(a)**2
    yoke.extend([yoke[-1]*.50 + neck*.50 + (0., 0., .003), neck])
    g.grid(yoke, secondary, 'shell', closed=True)
    height = min(.072, f.eye[2] - f.shoulder - .064)
    trim = [(height-.012, .057), (height-.003, .055), (height, .052),
            (height-.001, .047), (height-.012, .044), (.037, .043)]
    if g.lod:
        trim = [trim[i] for i in (0, 2, 4, 5)]
    ribs = [neck, *(collar(f, a, z, width) for z, width in trim)]
    g.grid(ribs, secondary, 'collar', closed=True)
    if not g.lod:
        g.grid([collar(f, a, height-.010, .0574), collar(f, a, height-.0083, .0570)],
               main, 'collar', closed=True)
    # Align the zipper to the actual padded rows to avoid floating tape.
    zipline = np.array([r[len(a)//2] for r in [*rows, *yoke[1:], *ribs[1:3]]])
    zipline[:, 1] -= .0015
    for width, zoff, fabric in [(.0052, 0., 'seam'), (.0018, -.0006, 'zip')]:
        tape = np.stack([zipline+(-width, zoff, 0.), zipline+(width, zoff, 0.)], axis=1)
        g.grid(tape, fabric, 'shell')
    if g.lod:
        return
    pull = zipline[-1]
    g.pipe(pull + np.array([[0, -.001, -.003], [.003, -.004, -.012], [0, -.005, -.017],
                            [-.002, -.004, -.015], [0, -.002, -.004]]), .001, 'steel', 'collar', 5)
    # Angled hand-warmer openings and contrast pull tabs.
    steps = np.linspace(0., 1., 10)
    for side in (-1, 1):
        theta = side * (.60 + .30*steps)
        z = hem + .057 + steps*.066
        for width, fabric, pad in [(.040, secondary, .0154), (.012, 'zip', .0164)]:
            welt = np.stack([shell_ring(f, theta-width, z, pad), shell_ring(f, theta+width, z, pad)], axis=1)
            g.grid(welt, fabric, 'shell')
        tab = shell_ring(f, theta[-1], z[-1], .017)
        g.pipe([tab, tab + (side*.002, -.003, -.013)], .00165, accent, 'shell', 4)
    # Small stitched mountain emblem on the opposite side from the zipper pull.
    theta = np.array([.455, .533, .593, .645, .705])
    heights = f.shoulder + np.array([-.018, -.006, -.016, -.009, -.018])
    g.pipe(shell_ring(f, theta, heights, .016), .00115, 'peak', 'shell', 5)


def sleeve(g, sign, main, secondary):
    f = g.fit
    side = '_L' if sign < 0 else '_R'
    wrist = f.j['Hand'+side][2]
    shoulder = f.shoulder
    a = angles(9 if g.lod else 16)
    levels = [(wrist-.007, .81), (wrist+.007, .89), (wrist+.012, .96)]
    levels.extend((z, 1. + .105*t) for z, t in quilt(wrist+.015, shoulder-.052, 5, g.lod))
    levels.extend([(shoulder-.026, 1.05), (shoulder-.006, 1.02), (shoulder+.012, .94),
                   (shoulder+.023, .73), (shoulder+.030, .40), (shoulder+.033, 0.)])
    sizes = f.sleeve(sign, [z for z, _ in levels])
    rows = []
    for (z, puff), (x, y, rx, ry) in zip(levels, sizes):
        cap = smooth(shoulder-.058, shoulder+.026, z)
        # Round the cap into the shoulder rather than pinching at the armpit.
        rx += (.040-rx)*cap
        ry += (.043-ry)*cap
        x -= sign*.015*smooth(shoulder+.006, shoulder+.033, z)
        x += sign*.003*(1-cap)
        px = x + np.sin(a)*rx*puff
        py = y - np.cos(a)*ry*puff
        pz = z + np.sin(a)*(.004 * sign - .013 * sign * cap)*puff
        rows.append(np.stack((px, py, pz), axis=1))
    binding = 'arm' + side
    inner = rows[0].copy()
    inner[:, :2] = inner[:, :2]*.6 + inner[:, :2].mean(0)*.4
    g.grid([inner, *rows[:3]], 'knit_ink', binding, closed=True)
    if g.lod:
        g.grid(rows[2:-6], main, binding, closed=True)
    else:
        g.grid(rows[2:4], main, binding, closed=True)
        for index in range(3, len(rows)-7, 2):
            g.grid(rows[index:index+3], main, binding, closed=True)
    g.grid(rows[-7:], secondary, binding, closed=True)


def cold(g):
    main, secondary, knit, accent = COLD[g.fit.name]
    jacket(g, main, secondary, accent)
    for sign in (-1, 1):
        sleeve(g, sign, main, secondary)
    beanie(g, knit, accent)
