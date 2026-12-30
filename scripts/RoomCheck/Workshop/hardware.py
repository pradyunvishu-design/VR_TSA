"""Original Workshop tooling. Use the offline Places Python environment with -B."""
from math import pi
from pathlib import Path
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/Places"))
from geometry import ASSETS, Design, X, Y, Z, ZERO, vec, STEEL, PAINT, ENAMEL, LENS, CLOTH
from baker import LightBaker
from export import export, meta

ART = ASSETS / "Scenarios/Workshop/Resources/PulseWorkshop"
TMP = ROOT / "tmp/workshop"
TMP.mkdir(exist_ok=True, parents=True)
IRON, INK, EDGE = "344956", "142331", "78939e"
BRASS, COPPER, STEEL_BLUE = "ffc05a", "cf7737", "bed1d7"
BLUE, IVORY, ENAMEL_BLUE = "2d668b", "fff1d3", "174564"
HINGE = vec((0, .043, .072))
CONTACT = vec((-.066, .030, -.084))


def eye(d):
    """Part of a 9 mm pressed plate, with a bored and chamfered locating hole."""
    a = np.arange(24)*pi/12
    radial = vec(np.column_stack((np.cos(a), a*0, np.sin(a))))
    square = radial * (.025/np.abs(radial).max(axis=1, keepdims=True))
    rings = [square - Y*.0045, radial*.015 - Y*.0045, radial*.0135 - Y*.003,
             radial*.0135 + Y*.003, radial*.015 + Y*.0045, square + Y*.0045]
    for inner, outer, tint in zip(rings, rings[1:], (BLUE, STEEL_BLUE, IRON, STEEL_BLUE, BLUE)):
        for i in range(len(a)):
            j = (i+1) % len(a)
            d.face((inner[i], inner[j], outer[j], outer[i]), tint, ENAMEL if tint == BLUE else STEEL)
    for side in (-1, 1):
        d.panel(X*.025*side, Z*.05*side, Y*.009, ENAMEL_BLUE, ENAMEL)


def pin_bed(d):
    d.curved((0, .004, 0), (.239, .008, .183), .017, INK, CLOTH, 3, .002)
    d.curved((0, .015, 0), (.249, .022, .195), .019, IRON, ENAMEL, 3, .004)
    d.curved((0, .026, 0), (.206, .004, .166), .012, INK, CLOTH, 2)
    d.rod((-.116, .043, .072), (.116, .043, .072), .008, STEEL_BLUE, STEEL, 12)
    for side in (-1, 1):
        x = side*.065
        # Round primary and relieved secondary locator. Both shoulders support the plate.
        d.turn((x, 0, -.040), ((.023, .028), (.023, .036), (.020, .0385)), EDGE, STEEL, 16)
        with d.at(pos=(x, 0, -.040)):
            if side == 1:
                d.r[:, 0] *= .67
            sides = 4 if side == 1 else 12
            d.turn(ZERO, ((.0108, .0385), (.0108, .053), (.0072, .059)),
                   STEEL_BLUE, STEEL, sides, smooth=side != 1)
            d.turn(ZERO, ((.0057, .059), (.0057, .0596)), BRASS, ENAMEL, sides)
        # Cast hinge ears and countersunk fasteners at the two unoccupied corners.
        d.curved((side*.102, .035, .072), (.019, .036, .032), .005, EDGE, STEEL, 2, .003)
        d.rod((side*.111, .043, .072), (side*.116, .043, .072), .011, IRON, STEEL, 8)
        d.rod((side*.116, .043, .072), (side*.117, .043, .072), .005, INK, STEEL, 6)
        d.rod((side*.110, .026, -.070), (side*.110, .028, -.070), .0065, EDGE, STEEL, 10)
        d.rod((side*.110, .028, -.070), (side*.110, .0285, -.070), .003, INK, STEEL, 6)
        d.panel((side*.109, .0265, -.040), X*.019, Z*.004, BRASS, PAINT)
        d.panel((side*.109, .0265, .010), X*.019, Z*.004, IVORY, PAINT)


def bracket(d):
    """Working faces are relative to the axle. A rolled lip provides a safe handhold."""
    for side in (-1, 1):
        x = .065*side
        d.rod((x-.025, 0, 0), (x+.025, 0, 0), .013, BLUE, ENAMEL, 14)
        d.box((x, 0, -.048), (.05, .009, .078), BLUE, ENAMEL, faces="weud")
        with d.at(pos=(x, 0, -.112)):
            eye(d)
        d.panel((x, .0047, -.062), X*.028, Z*.004, IVORY, PAINT)
        d.panel((x, -.0047, -.062), -X*.028, Z*.004, IVORY, PAINT)
    # Web and return across both ears leave a genuine rectangular strap slot.
    d.box((0, 0, -.030), (.080, .009, .034), BLUE, ENAMEL, faces="nsud")
    d.box((0, 0, -.147), (.18, .009, .020), BLUE, ENAMEL, faces="wensud")
    d.box((0, .0155, -.153), (.18, .022, .008), ENAMEL_BLUE, ENAMEL, faces="wensu")
    d.rod((-.091, .026, -.153), (.091, .026, -.153), .006, EDGE, STEEL, 10)
    with d.at(pos=(0, .026, -.153), roll=-90):
        d.turn(ZERO, ((.008, -.047), (.012, -.043), (.012, .043), (.008, .047)), BRASS, ENAMEL, 12)
        for x in (-.035, -.028, .028, .035):
            d.turn(ZERO, ((.0126, x-.001), (.0126, x+.001)), COPPER, PAINT, 12, caps=False)
    # Small stamped double ridge, visible when the operator tips the workpiece over.
    for side in (-1, 1):
        y = side*.0049
        for x0, z0, x1, z1 in ((-.026,-.039,-.007,-.021), (-.007,-.021,.012,-.039),
                               (.004,-.032,.012,-.025), (.012,-.025,.026,-.039)):
            line = vec((x1-x0, 0, (z1-z0)*side))
            center = ((x0+x1)/2, y, -.030 + (.030 + (z0+z1)/2)*side)
            d.panel(center, line, np.cross(line, Y)*(.004*side/np.linalg.norm(line)), IVORY)


def bezel(d):
    # Raised rim around the contact diagram. The moving pointer stays inside the lip.
    angles = np.concatenate([np.linspace(i*pi/2, (i+1)*pi/2, 4) for i in range(4)])
    radial = vec(np.column_stack((np.cos(angles), angles*0, np.sin(angles))))
    centers = np.repeat(vec(((.112, 0, .081), (-.112, 0, .081),
                             (-.112, 0, -.081), (.112, 0, -.081))), 4, axis=0)
    profile = ((.021, .073), (.021, .102), (.018, .105), (.014, .105), (.012, .102), (.012, .074))
    rings = [centers + radial*r + Y*depth + Z*.004 for r, depth in profile]
    for a, b, color in zip(rings, rings[1:], (IRON, EDGE, IRON, EDGE, INK)):
        for i in range(len(a)):
            j = (i+1) % len(a)
            d.face((a[i], b[i], b[j], a[j]), color, ENAMEL)


def disconnect(d):
    """Sealed contact-position mimic secured to the operator-side guard upright."""
    for y in (-.088, .088):
        d.box((0, y, -.007), (.114, .031, .016), EDGE, STEEL)
    with d.at(pitch=-90):
        d.curved((0, .037, 0), (.315, .051, .262), .031, IRON, ENAMEL, 4, .009)
        d.curved((0, .064, 0), (.304, .014, .251), .024, BRASS, ENAMEL, 3, .004)
        d.curved((0, .071, .004), (.270, .009, .205), .016, INK, CLOTH, 3, .003)
        d.curved((0, .076, -.080), (.115, .005, .014), .006, IRON, PAINT, 2)
        bezel(d)
    for s in (-1, 1):
        for t in (-1, 1):
            x, y = .138*s, .105*t
            d.rod((x, y, -.071), (x, y, -.074), .008, IRON, STEEL, 8)
            d.rod((x, y, -.074), (x, y, -.075), .004, INK, STEEL, 6)
        x = .066*s
        d.panel((s*.094, .030, -.076), X*.056, Y*.012, IVORY, PAINT)
        d.rod((x, .03, -.076), (x, .03, -.082), .021, IVORY, PAINT, 18)
        d.rod((x, .03, -.082), (x, .03, -.083), .012, INK, PAINT, 16)
    # Two printed witness ticks at the end of the mechanism's arc.
    for angle in (-19, -31):
        with d.at(pos=(-.066, .03, -.076), roll=angle):
            d.panel((.138, 0, 0), X*.014, Y*.004, EDGE, PAINT)


def contact_arm(d):
    with d.at(pitch=-90):
        d.curved((.066, .004, 0), (.158, .009, .024), .011, BRASS, ENAMEL, 3, .002)
    d.rod((0, 0, -.008), (0, 0, -.013), .013, EDGE, STEEL, 12)
    d.rod((0, 0, -.013), (0, 0, -.014), .006, INK, STEEL, 6)
    d.panel((.126, 0, -.009), X*.012, Y*.014, IVORY, PAINT)


def hardware():
    d = Design("WorkshopHardware", 182, sun=(-.42, .75, -.51))
    d.ambient = vec((.81, .81, .84))
    d.direct = vec((.17, .155, .127))
    for label, build in (("Pin bed", pin_bed), ("Ridge bracket", bracket),
                         ("Contact case", disconnect), ("Contact arm", contact_arm)):
        with d.at(name=label):
            build(d)
    with d.at(name="Pilot strip", pitch=-90):
        d.curved((0, .079, -.080), (.103, .003, .010), .004, "ffe4a6", LENS, 2)

    # Independent moving batches share model-space zero. Bake only self-occlusion.
    for name in dict.fromkeys(f.piece for f in d.faces):
        piece = Design(name, 0, sun=d.sun)
        piece.ambient, piece.direct = d.ambient, d.direct
        piece.faces = [face for face in d.faces if face.piece == name]
        baker = LightBaker(piece, True)
        faces = [face for face in piece.faces if face.finish != LENS]
        for face in piece.faces:
            face.light = np.zeros((len(face.pts), 2), np.float32)
            face.color = np.tile(face.base, (len(face.pts), 1))
        if faces:
            pts = np.vstack([f.pts*.94+f.pts.mean(axis=0)*.06 for f in faces])
            normals = np.vstack([f.normals for f in faces])
            light = baker.irradiance(pts, normals, 24)
            offset = 0
            for f in faces:
                f.color *= np.clip(light[offset:offset+len(f.pts)], .64, 1.07)
                offset += len(f.pts)
    return d


if __name__ == "__main__":
    design = hardware()
    export(design, ART)
    meta(ART / "WorkshopHardware.fbx")
