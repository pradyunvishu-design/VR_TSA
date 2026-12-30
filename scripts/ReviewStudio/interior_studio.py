"""Continuous plaster shell, borrowed light, fitted oak and a shadow-line plinth."""
from studio import BACK, CEILING, CROWN, DOOR, FRONT, SHELL, SIDE, WEST
from geometry import CLOTH, CONCRETE, ENAMEL, LENS, OAK, PAINT, STEEL, X, Y, Z
from materials import (BIRCH, BLACKENED, BRASS, BRONZE, CERAMIC, CHAMPAGNE,
                       OAK_DARK, TEAK, WARM, trim)
from stations import plate

SILL, TRANSOM, LEFT = .486, 2.761, -1.489
RETURN = 1.179
WIDTH, LENGTH, MID = SIDE*2, FRONT-BACK, (FRONT+BACK)/2


def walls(d):
    with d.at(SHELL):
        # Only the floor and ceiling extend under the full footprint.
        d.panel((0, 0, MID), X*WIDTH, Z*LENGTH, "d1c7b3", CONCRETE, mapped=True, tex=.805)
        d.panel((0, CEILING, MID), -X*WIDTH, Z*LENGTH, "f1eee4", PAINT, mapped=True)
        d.panel((0, CEILING*.5, BACK), -X*WIDTH, Y*CEILING, "e6e0d2", PAINT, mapped=True)
        d.panel((SIDE, CEILING*.5, MID), -Z*LENGTH, Y*CEILING, "e7e3d7", PAINT, mapped=True)
        d.panel(((SIDE-RETURN)*.5, CEILING*.5, FRONT), X*(SIDE+RETURN), Y*CEILING,
                "dfd9c8", PAINT, mapped=True)
        d.panel((-SIDE, CEILING*.5, (LEFT+BACK)*.5), Z*(LEFT-BACK), Y*CEILING,
                "d8d5c7", PAINT, mapped=True)
        for low, high in ((0, SILL), (TRANSOM, CEILING)):
            h, y = high-low, (high+low)*.5
            d.panel((-(SIDE+RETURN)*.5, y, FRONT), X*(SIDE-RETURN), Y*h, CERAMIC, PAINT, mapped=True)
            d.panel((-SIDE, y, (LEFT+FRONT)*.5), Z*(FRONT-LEFT), Y*h, CERAMIC, PAINT, mapped=True)
        # Perimeter reveals are inside the walls, with a brass edge above a shadow kick.
        for pos, yaw, extent in (((SIDE, 0, MID), 90, LENGTH), ((-SIDE, 0, MID), -90, LENGTH),
                                 ((0, 0, BACK), 180, WIDTH-.062), ((0, 0, FRONT), 0, WIDTH-.062)):
            with d.at(pos=pos, yaw=yaw):
                # Butt each length of trim up to its corresponding side rail.
                across = yaw in (0, 180)
                d.box((0, .057, -.011), (WIDTH-.043 if across else extent, .114, .021), BLACKENED, STEEL, faces="su")
                d.box((0, .116, -.015), (WIDTH-.059 if across else extent, .011, .029), BRASS, STEEL, faces="sud")
                d.box((0, 2.95, -.056), (WIDTH-.228 if across else extent, .28, .116), TEAK, OAK, mapped="s", faces="sd")
                d.box((0, 2.828, -.114), (WIDTH-.271 if across else extent, .044, .043), BRONZE, STEEL, faces="sud")
                d.box((0, 2.822, -.137), (WIDTH-.282 if across else extent, .016, .008), WARM, LENS, faces="sd")


def ceiling(d):
    with d.at(CROWN):
        # The shallow diffuser and its concentric trims recall the larger gallery oculus.
        with d.at(pos=(-.172, 0, -.111)):
            d.rod((0, 3.019, 0), (0, 3.093, 0), 1.117, BRONZE, STEEL, 56)
            d.rod((0, 2.997, 0), (0, 3.025, 0), 1.054, "f8f2dc", LENS, 56)
            trim(d, 1.016, 1.071, 2.957, .063, CHAMPAGNE, STEEL, 56)
            trim(d, 1.075, 1.091, 2.982, .043, BLACKENED, STEEL, 56)
            trim(d, .651, .674, 2.98, .021, BRASS, STEEL, 48)
            for i in range(8):
                with d.at(yaw=45*i):
                    d.box((0, 2.989, .843), (.017, .024, .345), BRASS, STEEL, faces="wed")
            d.lamp((0, 2.92, 0), 4.71, .396, "fff2d7")
        for side in (-1, 1):
            # Short arrays of hanging acoustic fins keep the central plaster quiet.
            for j in range(9):
                d.box((side*(1.607+j*.129), 3.019, MID), (.057, .142, LENGTH-.372), BIRCH, OAK,
                      faces="wed", tex=1.327)
        for x in (-1.976, 1.944):
            for z in (1.374, -1.516):
                d.rod((x, 2.903, z), (x, 3.017, z), .117, BLACKENED, STEEL, 16)
                d.rod((x, 2.899, z), (x, 2.91, z), .089, WARM, LENS, 16)
                d.lamp((x, 2.861, z), 2.49, .224, "ffdfae")
        for z in (-1.779, 1.564):
            d.box((0, 3.063, z), (2.075, .052, .092), "53605c", ENAMEL, faces="dsnw")
            for i in range(3):
                d.box((0, 3.032, z+(i-1)*.029), (2.087, .017, .013), "c2c3b9", STEEL, faces="dsnw")


def sill(d, span, count):
    d.box((0, .342, -.021), (span, .27, .064), TEAK, OAK, mapped="s", faces="snu")
    d.box((0, .332, -.054), (span-.106, .134, .024), BLACKENED, PAINT, faces="su")
    for i in range(4):
        d.box((0, .281+.033*i, -.068), (span-.121, .019, .033), BIRCH, OAK, faces="sud")
    d.box((0, .49, -.049), (span, .069, .237), "d7cdb7", ENAMEL, mapped="u", faces="nsu")
    d.box((0, .463, -.166), (span, .014, .012), BRASS, STEEL, faces="sd")
    for y in (.546, 2.47, 2.753):
        d.box((0, y, 0), (span, .069 if y != 2.47 else .036, .122), BRONZE, STEEL, faces="sund")
        d.box((0, y, -.06), (span, .014, .021), CHAMPAGNE, STEEL, faces="su")
    for i in range(count-1):
        x = span * ((i+1)/count-.5)
        d.box((x, 1.523, .008), (.041, 1.879, .102), BRONZE, STEEL, faces="wesn")
        d.box((x, 1.523, -.045), (.021, 1.882, .013), "c6a77a", STEEL, faces="wes")
        d.box((x, 2.602, .008), (.041, .231, .101), BRONZE, STEEL, faces="wesn")
    d.lamp((0, 1.791, -.241), 3.829, .433, "e3f1ff")


def window(d):
    with d.at(WEST):
        x, z = -(SIDE+RETURN)*.5, (FRONT+LEFT)*.5
        with d.at(pos=(x+.026, 0, FRONT)):
            sill(d, SIDE-RETURN-.186, 1)
        with d.at(pos=(-SIDE, 0, z-.049), yaw=-90):
            sill(d, FRONT-LEFT-.269, 3)
        for x, z, w, length in ((-SIDE+.014, FRONT-.043, .244, .288),
                                (-RETURN-.029, FRONT-.021, .179, .211),
                                (-SIDE+.019, LEFT+.036, .196, .161)):
            d.box((x, 1.419, z), (w, 2.773, length), TEAK, OAK, mapped="es")
            d.box((x+.01, 1.63, z-.011), (w+.013, 2.036, length+.019), BRONZE, STEEL,
                  faces="ewns", mapped="es")
            for y in (.623, 2.636):
                d.box((x+.011, y, z-.013), (w+.027, .036, length+.035), CHAMPAGNE, STEEL)
            d.box((x+.5*w-.009, 1.632, z-.5*length-.022), (.016, 1.989, .011), BRASS, STEEL,
                  faces="ews")


def entrance(d, art):
    with d.at(DOOR, pos=(.886, 0, BACK), yaw=180):
        # Quiet sliding door and a single room identifier. It has no live navigation function.
        d.box((0, 1.156, -.049), (1.346, 2.316, .106), OAK_DARK, OAK)
        d.box((0, 1.145, -.109), (1.216, 2.255, .024), BLACKENED, STEEL, faces="s")
        d.box((.009, 1.131, -.132), (1.148, 2.197, .044), "bd9364", OAK, mapped="s", tex=1.681)
        d.box((.009, .174, -.158), (1.144, .247, .015), "908b76", STEEL, faces="sud")
        d.box((0, 2.3, -.174), (1.391, .117, .178), "9c7852", STEEL)
        for x in (-.632, .632):
            d.box((x, 1.13, -.124), (.098, 2.249, .06), BIRCH, OAK, faces="wes")
        d.box((.322, 1.611, -.161), (.248, .791, .019), BRONZE, STEEL)
        d.box((.322, 1.611, -.177), (.214, .758, .027), "c4dada", LENS)
        for y in (1.348, 1.796):
            d.box((.322, y, -.191), (.228, .021, .007), "9dafa5", STEEL, faces="su")
        for y in (.812, 1.213):
            d.rod((-.412, y, -.134), (-.412, y, -.246), .022, BRONZE, STEEL, 10)
        d.rod((-.412, .777, -.245), (-.412, 1.249, -.245), .018, CHAMPAGNE, STEEL, 12)
        plate(d, (.973, 1.516, -.035), .459, .137, .075, .022, BRASS, STEEL)
        plate(d, (.973, 1.516, -.078), .441, .12, .017, .013, "194542", ENAMEL)
        d.sign((.973, 1.516, -.089), .425, .097, art["room"], tint="ebe9d9")

    with d.at(DOOR, pos=(1.984, 0, SIDE*.008), yaw=90):
        # The east wall is a timber diffuser, with a low hand rail and a warm top reveal.
        d.box((0, 1.53, .865), (4.828, 2.597, .077), "946044", OAK, mapped="s")
        d.box((.142, 1.677, .81), (3.102, 1.835, .077), "68857d", CLOTH, mapped="s", tex=2.217)
        for x in (-1.507, 1.791):
            d.box((x, 1.676, .793), (.222, 1.917, .091), BIRCH, OAK, mapped="s")
            d.box((x, 1.676, .742), (.041, 1.714, .021), BRASS, STEEL)
            d.box((x, 1.676, .727), (.023, 1.643, .014), WARM, LENS)
            d.lamp((x, 1.677, .626), 1.316, .238, "ffe2b3")
        for i in range(15):
            x = -.996 + .162*i
            h = 1.403 - abs(i-7) * .121
            d.box((x, 1.674, .759), (.048, h, .041), BIRCH, OAK)
        for i in (-1, 1):
            d.box((.141, 1.674+.907*i, .782), (3.071, .035, .069), "bb9468", STEEL)
        d.box((.138, .715, .734), (3.62, .046, .246), BIRCH, OAK, mapped="u")
        d.box((.138, .682, .68), (3.598, .026, .114), BRONZE, STEEL, faces="sud")
