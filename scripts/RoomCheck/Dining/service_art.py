"""Original Relay Hall service pieces. Use the Places pipeline and the existing Relay finish."""
import argparse
from math import pi, cos, sin
from pathlib import Path
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/Places"))
from geometry import Design, X, Z, Y, vec, STEEL, GLAZE, CLOTH, PAINT, ENAMEL, PRINT
from export import export, meta

ASSETS = ROOT / "New Unity Project/Assets/Practice/Scenarios/Dining/Resources"
SCRATCH = ROOT / "tmp/dining"
BLUE, CREAM, GOLD, RUST, JADE = "203f5c", "fcf1d4", "ecaf44", "ba5034", "39776a"
# Cropped from the existing RelayHall Print atlas, see scripts/Places/relay_print.py.
LOGO = vec(((1601, 11), (1601, 222), (2038, 222), (2038, 11))) / 2048


def lunch_roll(d, wholegrain=False):
    """Toasted bread, folded cheese, a crinkled leaf edge and printed wax paper."""
    with d.at("Garden roll" if wholegrain else "Market roll"):
        crust = "ac5c2f" if wholegrain else "e79948"
        d.curved((0, .015, 0), (.215, .03, .107), .049, "bd7034", PAINT, 2, .012)
        d.curved((0, .028, 0), (.211, .012, .103), .048, "f5c880", PAINT, 2)
        for x in (-.049, .049):
            d.turn((x, .033, 0), ((.043, 0), (.048, .005), (.047, .013)), "c84327", GLAZE, 10)
        with d.at(yaw=7):
            d.curved((0, .046, 0), (.166, .006, .106), .009, "f4bd48", PAINT, 1)
        for i in range(7):
            x = -.082 + .027 * i
            with d.at(pos=(x, .05, (-1)**i * .026), yaw=i*39, roll=i*7-26):
                d.ovoid((0, 0, 0), (.028, .009, .037), "80a044" if i%3 else "577b34", PAINT, 5, 2)
        d.curved((0, .074, 0), (.217, .049, .108), .052, crust, PAINT, 3, .023)
        for i in range(3):
            with d.at(pos=(.007 + .035*i, .098, 0), yaw=23):
                d.ovoid((0, 0, 0), (.005, .002, .032), "ffd78e", PAINT, 6, 2)
        # Open ends leave the toasted crust visible. The stripes follow the folds.
        profile = [(0,-.044), (.009,-.057), (.05,-.065), (.081,-.057),
                   (.097,-.044), (.103,-.026), (.103,.026), (.097,.044),
                   (.081,.057), (.05,.065), (.009,.057), (0,.044), (0,-.044)]
        band = JADE if wholegrain else RUST
        with d.at(pos=(-.044,0,0)):
            for (a,b) in zip(profile, profile[1:]):
                for x,w,color in ((-.039,.005,band), (-.034,.068,CREAM), (.034,.005,band)):
                    d.face(((x,*a),(x,*b),(x+w,*b),(x+w,*a)), color, CLOTH)
            d.panel((0, .1036, 0), X*.061, Z*.030, "ffffff", PRINT, LOGO)


def clementine(d):
    with d.at("Clementine"):
        d.turn((0, 0, 0), ((.011,-.038), (.026,-.032), (.038,-.017), (.041,0),
                            (.038,.017), (.029,.029), (.014,.036), (.006,.033)), "f38c1f", GLAZE, 12)
        d.rod((0,.032,0), (.003,.043,0), .003, "6b6631", count=6)
        with d.at(pos=(.014,.039,.004), roll=-10, yaw=-19):
            d.ovoid((0,0,0), (.018,.003,.008), "53702b", PAINT, 7, 3)


def sandwich_paper(d):
    # A folded kraft sleeve supports the existing sandwich in the recess of its plate.
    with d.at("Sandwich sleeve", pos=(-.009,.006,0)):
        d.curved((0,.014,0), (.111,.028,.158), .012, "c18a54", CLOTH, 1, .004)
        d.curved((0,.029,0), (.116,.005,.163), .011, "f7dea2", CLOTH, 2)
        for side in (-1,1):
            d.box((0,.015,.079*side), (.076,.013,.002), BLUE, PAINT, faces="ns")
            d.box((0,.015,.081*side), (.043,.003,.002), GOLD, PAINT, faces="ns")
        for x,z in ((-.088,.004),(-.073,-.053),(-.077,-.042),(-.092,-.031)):
            d.ovoid((x,.002,z), (.005,.003,.004), "c57c40", PAINT, 4, 2)


def return_tray(d):
    with d.at("Enamel tray"):
        d.curved((0,.012,0), (.497,.024,.34), .031, JADE, ENAMEL, 3, .006)
        d.curved((0,.024,0), (.466,.005,.31), .026, "204d4e", ENAMEL, 3)
        d.curved((0,.027,0), (.443,.003,.283), .021, "e9dbb8", CLOTH, 3)
        d.panel((.141,.029,.093), X*.116, Z*.056, "ffffff", PRINT, LOGO)
        for side in (-1,1):
            d.rod((-.13,.024,.16*side), (.13,.024,.16*side), .006, GOLD, STEEL, 6)
            d.box((0,.015,.169*side), (.252,.012,.003), GOLD, ENAMEL, faces="ns")


def pickup_mat(d):
    with d.at("Order rail"):
        d.curved((0,.006,0), (.60,.012,.203), .028, BLUE, ENAMEL, 2, .004)
        for x in (-.15,.15):
            d.curved((x,.013,0), (.264,.005,.167), .017, "e8c891", CLOTH, 2)
        for side in (-1,1):
            d.rod((-.266,.017,.094*side), (.266,.017,.094*side), .006, GOLD, STEEL, 7)


def queue(d, name, path, tone):
    """Enamel inlay along the edge of a waiting lane, with a roundel at each stop."""
    with d.at(name):
        for a,b in zip(path,path[1:]):
            start, end = vec(a), vec(b)
            axis = end - start
            length = np.linalg.norm(axis)
            tangent = axis / length
            left = np.cross(Y, tangent)
            d.panel((start+end)*.5, left*.033, tangent*(length-.29), tone, ENAMEL)
        for x,y,z in path:
            for radius, inner, color in ((.136,.107,tone), (.104,.088,CREAM)):
                for i in range(16):
                    a, b = i*pi/8, (i+1)*pi/8
                    p, q = vec((cos(a),0,sin(a))), vec((cos(b),0,sin(b)))
                    d.face(vec((x,y,z)) + vec((radius*q, radius*p, inner*p, inner*q)), color, PAINT)
            d.face([(x+.035*cos(a), y, z+.035*sin(a)) for a in np.linspace(0,-2*pi,12,endpoint=False)],
                   GOLD, ENAMEL)


def design():
    d = Design("RelayLunchService", 107)
    lunch_roll(d)
    lunch_roll(d, True)
    clementine(d)
    sandwich_paper(d)
    return_tray(d)
    pickup_mat(d)
    # The service and commons walkers already stop along opposite sides of the menu queue.
    for side, tone, label in ((-1, RUST, "Hot queue"), (1, JADE, "Cold queue")):
        path = [(1.36*side, .009, z) for z in (3.35,4.52,5.69,6.86)]
        path.extend((x*side, .009, 6.86) for x in (2.55,3.74,4.93))
        queue(d, label, path, tone)
    queue(d, "Grill queue", [(x,.009,-23.48) for x in (-2.48,-3.78,-5.08,-6.38)], BLUE)
    for face in d.faces:
        # Small props use the same baked vertex convention as the hall's untiled surfaces.
        light = .68 + .23*np.maximum(face.normals[:,1], 0) + .12*np.maximum(face.normals @ d.sun, 0)
        face.color = np.clip(face.base * light[:,None], 0, 1)
        face.light = np.zeros((len(face.pts), 2), np.float32)
    return d


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--install", action="store_true", help="export only the Dining layer model")
    folder = ASSETS if parser.parse_args().install else SCRATCH
    folder.mkdir(parents=True, exist_ok=True)
    model = design()
    export(model, folder)
    if folder == ASSETS:
        meta(ASSETS / (model.name + ".fbx"))
