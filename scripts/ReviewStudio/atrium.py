"""The real, shallow garden beyond the corner window. One opaque material throughout."""
from math import cos, sin

import numpy as np

from studio import LEAVES, OUTSIDE
from geometry import CONCRETE, LENS, OAK, PAINT, SIGN, STEEL, STONE, X, Y, Z, unit, vec
from materials import BRASS, BRONZE, radial, ribbon, trim, wrap
from garden import FOLIAGE, golden_fan

GOLD = ("c57f2b", "d5a346", "cd772c", "d88735", "a97128", "d7b250", "e9b04e")
BARK = ("71553b", "866844", "6e5235")


def sky(d, art):
    # The courtyard and roof are fully enclosed from the available player views.
    with d.at(OUTSIDE):
        for angle in range(0, 360, 90):
            with d.at(yaw=angle):
                d.sign((0, 4.92, 10), 20, 13.84, art["sky"])
        d.panel((0, 11.82, 0), -20*X, 20*Z, "bee1ed", LENS)
        d.panel((0, -.137, 0), X*20, Z*20, "b0ae9d", CONCRETE, tex=1.163)
        d.panel((-4.11, -.113, 1.075), X*6.31, Z*10.194, "c0b99e", CONCRETE, tex=1.175, mapped=True)
        # The opposite gallery has a continuous veranda on a raised limestone plinth.
        start, end, steps = -200, 24, 28
        def drum(radius, y, h, tone, finish=STONE):
            wrap(d, radius, y, h, tone, finish, steps, start, end, inside=True)

        def rim(inner, outer, y, tone, underside=False):
            ribbon(d, inner, outer, y, tone, STONE, start, end, steps, down=underside)

        drum(7.355, -.152, .294, "c0b79e")
        rim(7.355, 9.417, .142, "d9d1bd")
        drum(7.308, .146, .485, "cfc6ae")
        rim(7.308, 7.613, .631, "ece0c3")
        drum(7.283, .574, .076, "d8bf8d")
        drum(6.461, -.149, .324, "b1aa97")
        rim(6.461, 6.565, .175, "e2ccb0")
        drum(6.454, .092, .036, "987755", STEEL)
        rim(6.554, 7.376, .127, "624b38")
        for z, y, h, tone in ((9.201, .142, .737, "c6bfae"), (9.14, .86, .068, "b7a17e"),
                             (9.164, 2.96, .631, "dbd5be"), (7.443, 3.236, .431, "ede1c4"),
                             (7.391, 3.176, .081, "967451")):
            drum(z, y, h, tone)
        rim(7.397, 9.313, 3.218, "f8e5c7", True)
        rim(7.443, 9.261, 3.665, "d8c8aa")
        for i in range(steps):
            a = radial(start + i*8)
            b = radial(start + (i+1)*8)
            low = Y*.911
            high = Y*3.076
            d.face((a*9.217+low, a*9.217+high, b*9.217+high, b*9.217+low),
                   "a3b7b6" if i % 3 else "cabfa8", SIGN, uv=art["sky"])
            with d.at(yaw=start+8*i):
                d.box((0, 1.987, 9.191), (.046, 2.211, .101), BRONZE, STEEL)
                if not i % 2:
                    d.rod((0, .133, 7.739), (0, 3.264, 7.739), .136, "e4dbc9", STONE, 12, top=.114)
                    d.rod((0, 2.962, 7.739), (0, 3.049, 7.739), .134, BRASS, STEEL, 12)
        drum(9.134, 2.478, .057, "857966", STEEL)


def trunk_shaft(d, points, height):
    shape = np.array([radial(i*30) for i in range(12)])
    rings = [pt + shape * r * height for pt, r in zip(points, (.14, .101, .086, .063, .037, .014))]
    for row, (low, high) in enumerate(zip(rings, rings[1:])):
        for i in range(12):
            j = (i+1) % 12
            d.face((low[i], low[j], high[j], high[i]), BARK[1], OAK,
                   ((row, i*.067), (row, (i+1)*.067), (row+1, (i+1)*.067), (row+1, i*.067)),
                   normals=(shape[i], shape[j], shape[j], shape[i]))
    d.face(rings[-1], BARK[2], OAK)


def leaf(d, start, outward, cross, length, ink):
    """A lighter fan for the farther branch sprays. Both faces use opaque triangles."""
    front = outward*length
    span = cross*length
    back = np.cross(front, cross)*.138
    p = start + span*.49 + front*.681
    q = start - span*.49 + front*.681
    a = start + span*.251 + front + back
    b = start - span*.251 + front + back
    cleft = start + front*.832
    for tri in ((start, p, a), (start, a, cleft), (start, cleft, b), (start, b, q)):
        d.face(tri, ink, PAINT)
        d.face(tri[::-1], ink, PAINT)


def fan(d, start, vector, green):
    norm = unit(vector)
    across = np.cross(norm, Y)
    if np.linalg.norm(across) < .01:
        across = Z
    across = unit(across)
    third = np.cross(across, norm)
    tone = FOLIAGE if green else GOLD
    # A full-size split blade at the tip, smaller leaves further down each twig.
    for i in range(9):
        angle = i*2.41
        radial = unit(across*cos(angle) + third*sin(angle))
        out = unit(.63*norm + radial + .151*Y)
        hinge = unit(np.cross(out, third + Y*.418))
        length = d.rng.uniform(.118, .225)
        at = start + vector * (.176+i*.103)
        shape = golden_fan if i == 8 else leaf
        shape(d, at, out, hinge, length, d.rng.choice(tone))


def canopy(d, origin, height, green=False):
    rng = d.rng
    with d.at(LEAVES, pos=origin):
        trunk = [(0, 0, 0), (-.046, .799, -.04), (.055, 1.486, -.082),
                 (.021, 2.397, .097), (.124, 3.131, .061), (.215, 3.774, -.214)]
        trunk = [vec(k)*height for k in trunk]
        trunk_shaft(d, trunk, height)
        for k in range(12):
            axis = radial(k*137.54 + 31)
            n = min(4, k//3 + 1)
            root = trunk[n] + (trunk[n+1]-trunk[n])*(.211 + (k % 3)*.262)
            branch = root + (.386*axis + Y*rng.uniform(.113, .346))*height
            d.rod(root, branch, .046, rng.choice(BARK), OAK, 7, top=.031, caps=False)
            for j in (-1, 1):
                heading = unit(axis + j*.713*np.cross(axis, Y) + Y*rng.uniform(.233, .776))
                tip = branch + heading*rng.uniform(.415, .759)*height
                d.rod(branch-.017*heading, tip, .03, BARK[0], OAK, 6, top=.017)
                for i in range(4):
                    spray = unit(radial(i*97.16 + k*73.12) + heading + Y*rng.uniform(-.2, .925))
                    start, vector = branch + (tip-branch)*(.378+i*.206), spray*.393
                    d.rod(start, start+vector, .014, BARK[2], OAK, 4, top=.006, caps=False)
                    fan(d, start, vector, green)


def plant(d, pos, radius):
    # Narrow leaf blades in six planted masses. Opaque, double-sided, no cutout shader.
    for _ in range(17):
        heading = radial(d.rng.random()*360)
        wide = np.cross(heading, Y)*d.rng.uniform(.031, .078)
        size = d.rng.uniform(.48, 1.01)*radius
        knee = pos + heading*.47*size + Y*size*.627
        tip = pos + heading*size + Y*size*d.rng.uniform(.491, 1.05)
        ink = d.rng.choice(FOLIAGE)
        for tri in ((pos, knee+wide, knee-wide), (knee+wide, tip, knee-wide)):
            d.face(tri, ink, PAINT)
            d.face(tri[::-1], ink, PAINT)


def landscape(d):
    for i, (x, z, r) in enumerate(((-3.531, 4.291, 1.043), (-4.933, -.321, .893))):
        with d.at(OUTSIDE, pos=(x, 0, z)):
            d.rod((0, -.124, 0), (0, .303, 0), r, "b7b39f", STONE, 28)
            trim(d, r-.047, r+.026, .254, .1, "d9c9a5", STONE, 28)
            trim(d, r-.036, r+.008, .086, .036, BRONZE, STEEL, 28)
            d.rod((0, .294, 0), (0, .317, 0), r-.057, "604130", PAINT, 24)
        canopy(d, (x, .312, z), 1.032-i*.104, i == 1)
        with d.at(LEAVES, pos=(x, .311, z)):
            for k in range(12):
                plant(d, radial(k*30+2)*r*.703, d.rng.uniform(.398, .708))
    with d.at(OUTSIDE):
        d.curved((-4.563, .194, 2.097), (1.598, .251, .463), .112, "c2bead", STONE, 4)
        for i in range(6):
            d.box((-4.563, .348, 1.924+i*.069), (1.73, .061, .054), "a37149", OAK)
        for x in (-5.169, -3.926):
            d.box((x, .014, 2.097), (.172, .276, .395), BRONZE, STEEL)
    with d.at(LEAVES):
        for i in range(34):
            shaft = radial(-166+i*5.122+d.rng.uniform(-1, 1))
            plant(d, shaft*d.rng.uniform(6.778, 7.119) + Y*.118, d.rng.uniform(.471, 1.031))
