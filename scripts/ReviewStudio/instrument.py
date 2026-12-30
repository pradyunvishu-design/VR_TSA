"""A moving metal instrument case in front of a fixed acoustic service pier."""
from math import cos, pi, sin

import numpy as np

from studio import FASCIA, FRONT, GLASS, HEIGHT, PIER, SCREEN, WIDTH, blank
from geometry import ENAMEL, LENS, MATTE, OAK, PAINT, STEEL, X, Y, Z, vec
from materials import BLACKENED, BRASS, BRONZE, CHAMPAGNE, INK, OAK_GOLD, TEAK, WARM
from printwork import FONTS, TMP
from stations import plate

# The screen and mount are independent of room placement and player height.
def display():
    d = blank(SCREEN)
    with d.at(FASCIA):
        # The rear casting, a slim isolation gasket, the metal lens ring and flat face.
        plate(d, (0, 0, .079), 1.862, 1.11, .044, .052, BLACKENED, ENAMEL, 6, .01)
        plate(d, (0, 0, .041), 1.944, 1.181, .057, .065, "bda886", STEEL, 8, .008)
        plate(d, (0, 0, .021), 1.935, 1.172, .023, .059, "777466", STEEL, 7, .003)
        plate(d, (0, 0, .012), 1.923, 1.158, .015, .052, INK, ENAMEL, 7, .004)
        plate(d, (0, 0, .007), 1.831, 1.071, .009, .004, "0b1617", MATTE, 3, .001)
        # Passive speaker strips and a fixed maker's light. The control area stays clear.
        for side in (-1, 1):
            for k in range(9):
                plate(d, (side * (.622 + .022 * k), -.554, .003), .013, .006, .003,
                      .002, "061214", PAINT, 2)
            for h in (-.409, .409):
                d.rod((side * .941, h, .006), (side * .941, h, .001), .005, BRONZE, STEEL, 8)
            # Sliding saddles are attached to long fixed rails on the acoustic backing.
            d.curved((side * .542, 0, .121), (.103, .524, .058), .018, "32423e", STEEL, 4, .006)
            d.curved((side * .542, 0, .144), (.142, .32, .025), .008, BRONZE, STEEL, 3)
        plate(d, (0, -.554, .003), .039, .005, .003, .002, "99d9ca", LENS, 2)
    with d.at(GLASS):
        d.panel((0, 0, 0), WIDTH * X, HEIGHT * Y, "14282b", LENS)
    return d


def raised_name(d):
    """Extrude the existing DM Sans lettering into separate bronze-backed wall letters."""
    import bpy
    family, file, _ = FONTS["sans"]
    source = bpy.data.curves.new("Foundry", type="FONT")
    source.font = bpy.data.fonts.load(str(TMP / "font" / f"{family}-{file}"), check_existing=True)
    source.align_x = source.align_y = "CENTER"
    source.body = "PULSE"
    source.space_character = 1.325
    source.extrude = .044
    source.offset = .0045
    source.resolution_u = 4
    text = bpy.data.objects.new("Metal letters", source)
    bpy.context.scene.collection.objects.link(text)
    bpy.context.view_layer.update()
    mesh = text.to_mesh()
    try:
        positions = vec([v.co for v in mesh.vertices])
        positions -= (positions.max(axis=0) + positions.min(axis=0)) * .5
        positions *= vec((.517, .113, -.015)) / np.ptp(positions, axis=0)
        positions += (.086, 2.495, 1.733)
        for polygon in mesh.polygons:
            if polygon.normal.z < -.75:
                continue
            face = positions[list(polygon.vertices)[::-1]]
            if np.linalg.norm(np.cross(face[1] - face[0], face[-1] - face[0])) > 1e-8:
                d.face(face, "092626" if polygon.normal.z > .75 else BRONZE,
                       MATTE if polygon.normal.z > .75 else STEEL)
    finally:
        text.to_mesh_clear()
        bpy.data.objects.remove(text, do_unlink=True)
        bpy.data.curves.remove(source)

    path = ((-.356, 0), (-.331, 0), (-.31, .029), (-.287, -.029), (-.258, .063),
            (-.232, -.047), (-.219, 0), (-.195, 0))
    points = [vec((x, 2.493 + y, 1.7335)) for x, y in path]
    for first, second in zip(points, points[1:]):
        d.rod(first, second, .0068, "b48745", STEEL, 8, caps=False)
    for point in points:
        d.ovoid(point, (.0068, .0068, .0068), "b48745", STEEL, 7, 3)


def pier(d):
    with d.at(PIER):
        # The two quarter-round returns lead into the planted side and reading bay.
        # A fine matte facing avoids a visible weave or a reflective hotspot beside the text.
        d.panel((0, 1.576, 1.74), X * 2.02, Y * 2.932, "dbd8cd", PAINT, mapped=True, tex=1.37)
        for side in (-1, 1):
            with d.at(pos=(side * 1.01, 0, 1.93)):
                for i in range(13):
                    a, b = i*pi/26, (i+1)*pi/26
                    left = vec((side * sin(a), 0, -cos(a)))
                    right = vec((side * sin(b), 0, -cos(b)))
                    p, q = left * .19, right * .19
                    points = vec((p, p + Y*2.932, q + Y*2.932, q)) + Y*.11
                    normals = vec((left, left, right, right))
                    d.face(points[::side], "c19565", OAK, normals=normals[::side])
                    if i in (1, 4, 7, 10):
                        d.rod(p*1.012 + Y*.113, p*1.012 + Y*3.03, .006, TEAK, OAK, 6)
                d.panel((side*.19, 1.576, (FRONT - 1.93)*.5), Z * (FRONT - 1.93)*side,
                        Y * 2.932, OAK_GOLD, OAK, mapped=True)
            d.box((side*1.013, 1.577, 1.739), (.028, 2.93, .015), BRONZE, STEEL)
            d.box((side*1.013, 1.581, 1.722), (.009, 2.884, .013), WARM, LENS)
            # Inset rail endplates. The rails stay behind the case at normal eye heights.
            d.box((side*.542, 1.431, 1.724), (.076, 1.182, .038), "967a57", STEEL)
            d.box((side*.542, 1.431, 1.705), (.038, 1.147, .018), "4d5550", STEEL)
            for row in (.874, 1.983):
                d.rod((side*.542, row, 1.702), (side*.542, row, 1.692), .009, BRASS, STEEL, 8)
        d.curved((0, .062, 2.25), (2.41, .124, 1.034), .191, BLACKENED, STEEL, 7, .006)
        d.curved((0, .137, 2.236), (2.417, .047, 1.056), .196, BRASS, STEEL, 7, .003)
        d.curved((0, .164, 2.26), (2.421, .021, 1.076), .192, TEAK, OAK, 7)
        d.curved((0, 3.02, 2.254), (2.496, .14, 1.156), .211, TEAK, OAK, 7, .006)
        d.curved((0, 2.947, 2.255), (2.44, .02, 1.099), .211, WARM, LENS, 7)
        d.curved((0, 2.921, 2.25), (2.427, .033, 1.102), .214, CHAMPAGNE, STEEL, 7)
        raised_name(d)
        for x in (-.743, 0, .743):
            d.lamp((x, 2.817, 1.58), 1.174, .206, "ffe3ac")
        d.lamp((-.839, 1.33, 1.099), 2.68, .14, "c4dce4")
