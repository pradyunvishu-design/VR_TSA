"""Author the North Ridge props, or refresh only their lettering with --print-only."""
import argparse
from functools import lru_cache
from hashlib import sha256
from io import BytesIO
from math import cos, sin, radians
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/Places"))
from geometry import ASSETS, TMP, Design, CLOTH, ENAMEL, SIGN, STEEL, X, Z, ZERO, vec
from baker import LightBaker
from export import export, meta
from printwork import FONTS

FOLDER = ASSETS / "Scenarios/Trail/Resources/NorthRidge"
PRINT = FOLDER / "RidgeInstruments Print.png"
INK, JADE, PINE = "193338", "32665d", "224846"
BRASS, ORANGE, SNOW = "dba954", "f66829", "f6efd6"
DIAL = (-.119, 1.154, -.20)
ROTOR = (0, 2.052, 0)
BUTTON = (.181, 1.046, -.222)


@lru_cache(maxsize=16)
def lettering(size):
    # Use only the pinned Barlow Condensed SemiBold bytes, even on hosts with similar fonts.
    family, filename, digest = FONTS["head"]
    path = TMP / "font" / f"{family}-{filename}"
    data = path.read_bytes() if path.is_file() else b""
    if sha256(data).hexdigest() != digest:
        raise ValueError(f"Restore the verified Places font {filename} before rebuilding the print.")
    return ImageFont.truetype(BytesIO(data), size)


def print_sheet():
    # The route strip is an illustrated itinerary, independent of the random incident location.
    sheet = Image.new("RGB", (1024, 1024), "#" + SNOW)
    pen = ImageDraw.Draw(sheet)
    ink, pine, orange = "#" + INK, "#" + JADE, "#cf461e"

    def polar(kmh, radius):
        a = radians(-120 + kmh * 4)
        return 316 + radius * sin(a), 316 - radius * cos(a)

    pen.ellipse((12, 12, 620, 620), outline=ink, width=8)
    for k in range(61):
        pen.line((polar(k, 278), polar(k, 238 if k % 5 == 0 else 259)),
                 fill=ink, width=6 if k % 5 == 0 else 3)
        if k % 10 == 0:
            x, y = polar(k, 200)
            pen.text((x, y-2), str(k), font=lettering(53), fill=ink, anchor="mm")
    pen.arc((25, 25, 607, 607), 150, 309, fill=pine, width=11)
    pen.arc((25, 25, 607, 607), 312, 390, fill=orange, width=11)
    pen.text((316, 213), "WIND", font=lettering(48), fill=ink, anchor="mm")
    pen.text((316, 394), "km/h", font=lettering(42), fill=ink, anchor="mm")
    pen.polygon(((270, 490), (252, 461), (288, 461)), fill=orange)
    pen.text((341, 474), "PEAK", font=lettering(37), fill=ink, anchor="mm")

    # Enamel route badge. Mountains above, a winding traverse between the hut and the ridge.
    card = Image.new("RGB", (360, 348), "#f3e9c8")
    p = ImageDraw.Draw(card)
    p.rectangle((0, 0, 360, 80), fill="#" + PINE)
    p.text((180, 37), "NORTH RIDGE", font=lettering(56), fill="#fff6dd", anchor="mm")
    p.ellipse((249, 97, 306, 154), fill="#e59644")
    p.polygon([(0, 182), (92, 104), (136, 136), (204, 91), (315, 173),
               (360, 142), (360, 245), (0, 245)], fill="#89aba3")
    p.polygon([(120, 158), (204, 91), (271, 141), (230, 127), (211, 141),
               (195, 117), (181, 142), (173, 136)], fill="#fff7dc")
    p.polygon([(0, 157), (99, 192), (221, 164), (360, 225), (360, 265),
               (0, 265)], fill=pine)
    p.polygon([(0, 232), (124, 214), (212, 241), (360, 171), (360, 271),
               (0, 271)], fill=ink)
    for x, y in [(48, 210), (302, 218)]:
        p.rectangle((x-20, y-16, x+20, y+9), fill="#fff6dd")
        p.polygon([(x-29, y-15), (x, y-36), (x+29, y-15)], fill="#ec7844")
        p.rectangle((x-6, y-8, x+5, y+9), fill=ink)
    p.line([(48, 220), (99, 236), (143, 228), (128, 211),
            (180, 181), (218, 200), (206, 220), (252, 241), (302, 228)],
           fill="#ffc76b", width=6, joint="curve")
    p.ellipse((170, 171, 190, 191), outline=ink, width=4, fill="#fff9d6")
    for x, label in [(51, "Lodge"), (174, "Lookout"), (300, "Refuge")]:
        p.text((x, 304), label, font=lettering(36), fill=ink, anchor="mm")
    sheet.paste(card, (650, 16))
    pen.rectangle((639, 386, 1023, 550), fill="#f78133")
    pen.text((830, 463), "RESET PEAK", font=lettering(69), fill="#261f1d", anchor="mm")
    return sheet


def rect(x, y, w, h):
    return vec([(x, 1024-y-h), (x, 1024-y), (x+w, 1024-y), (x+w, 1024-y-h)]) / 1024


def instrument(d):
    # Back clamp and weatherproof face, fitted between the two existing sign boards.
    with d.at("Enamel case"):
        with d.at(pos=(0, 1.154, -.131), pitch=-90):
            d.curved(ZERO, (.662, .108, .397), .043, PINE, ENAMEL, bevel=.012)
            d.curved((0, .053, 0), (.639, .016, .374), .037, JADE, ENAMEL, bevel=.006)
        for x in (-.297, .297):
            for y in (.992, 1.317):
                d.rod((x, y, -.19), (x, y, -.202), .009, BRASS, STEEL, count=6)
        with d.at(pos=DIAL, pitch=-90):
            d.turn(ZERO, [(.174, -.012), (.174, .006), (.169, .018), (.155, .018),
                          (.151, .011), (.151, .002)], INK, ENAMEL, 48, caps=False)
            d.turn(ZERO, [(.17, .016), (.168, .02), (.156, .02), (.154, .016)],
                   BRASS, STEEL, 48, caps=False)
        theta = np.arange(48) * (2*np.pi/48)
        ring = np.column_stack((np.cos(theta), -np.sin(theta), np.zeros(48)))
        uv = (ring[:, :2]*304 + (316, 708))/1024
        d.face(vec(DIAL) + ring*.153 + (0, 0, -.004), "ffffff", SIGN, uv)
        d.sign((.181, 1.218, -.1935), .202, .195, rect(650, 16, 360, 348))
        with d.at(pos=(.181, 1.046, -.196), pitch=-90):
            d.curved(ZERO, (.214, .025, .115), .024, INK, ENAMEL, bevel=.006)
        # The metal shoe fits the existing 160 mm square timber post.
        d.curved((0, 1.55, 0), (.177, .045, .16), .015, INK, STEEL, bevel=.005)
        d.rod((0, -.04, 0), (0, 1.545, 0), .059, INK, STEEL, count=10)
        d.box((0, 1.156, -.060), (.124, .31, .096), INK, STEEL)
        d.turn((0, 1.57, 0), [(.068, 0), (.068, .027), (.035, .048), (.022, .07),
                               (.022, .372), (.044, .396), (.044, .438)], INK, STEEL, 12)
        for y in (1.68, 1.89):
            d.turn((0, y, 0), [(.023, 0), (.023, .038)], BRASS, ENAMEL, 12, caps=False)
        d.rod((0, 1.994, 0), (0, 2.047, 0), .014, BRASS, STEEL)

    with d.at("Loop Plunger", BUTTON, pitch=-90):
        d.curved(ZERO, (.19, .041, .095), .019, "d94913", ENAMEL, bevel=.008)
    with d.at("Loop Plunger", BUTTON):
        d.sign((0, 0, -.0215), .168, .067, rect(650, 394, 360, 144))

    with d.at("Loop Live", DIAL):
        d.face([(-.008, -.027, -.014), (-.002, .126, -.014), (.002, .126, -.014), (.008, -.027, -.014)], INK)
        d.rod((0, 0, -.005), (0, 0, -.019), .021, INK, ENAMEL, 18)
        d.rod((0, 0, -.019), (0, 0, -.023), .011, BRASS, STEEL, 14)
    with d.at("Loop Peak", DIAL):
        d.face([(-.019, .148, -.01), (.019, .148, -.01), (0, .117, -.01)], "e34412")
    with d.at("Loop Cups", ROTOR):
        d.turn(ZERO, [(.029, -.032), (.042, -.016), (.042, .025),
                      (.026, .041), (.01, .044)], INK, STEEL, 14)
        for i in range(3):
            with d.at(yaw=120*i):
                d.rod((.032, 0, 0), (.18, 0, 0), .011, INK, STEEL)
                with d.at(pos=(.257, 0, 0), pitch=90):
                    d.turn(ZERO, [(.012, -.076), (.043, -.064), (.069, -.039),
                                  (.082, -.008), (.082, .022)], ORANGE if i == 0 else JADE, ENAMEL, 14, caps=False)
                    d.turn(ZERO, [(.083, .012), (.083, .029), (.075, .029)], BRASS, ENAMEL, 14, caps=False)
                    d.turn(ZERO, [(.076, .029), (.074, -.01), (.048, -.043), (.012, -.061)],
                           "324044", ENAMEL, 14, caps=False)
                    d.rod((0, -.076, 0), (0, -.061, 0), .012, INK, ENAMEL, 14)


def mitten(d):
    # Lofts across the palm rather than a rigid glove. Topstitching follows the insulated panels.
    with d.at("Dropped mitten"):
        angles = np.arange(12) * (2*np.pi/12)
        def loop(z, width, depth, offset):
            return vec([(width*cos(a)+offset, depth*sin(a)*(1.6 if a > np.pi else 1), z) for a in angles])

        profile = [(-.126, .049, .022, 0), (-.112, .053, .024, 0), (-.071, .045, .022, 0),
                   (-.061, .051, .025, 0), (-.049, .052, .026, 0), (-.044, .048, .023, 0),
                   (-.036, .054, .028, .001), (.018, .056, .031, .002), (.026, .054, .029, .002),
                   (.033, .056, .031, .002), (.081, .053, .028, .005), (.105, .049, .024, .006),
                   (.12, .034, .018, .01), (.128, .013, .008, .013)]
        bands = [INK, JADE, SNOW, INK, INK, "ca4d26", "e86631", "ca4d26", "ce5224",
                 "e86631", "d8572d", "c94926", "b13c1c"]
        rings = [loop(*row) for row in profile]
        d.face(rings[0][::-1], INK, CLOTH)
        d.face(rings[-1], "af381c", CLOTH)
        for a, b, color in zip(rings, rings[1:], bands):
            for i in range(len(a)):
                j = (i+1) % len(a)
                d.face([a[i], a[j], b[j], b[i]], color, CLOTH)
        with d.at(pos=(-.05, .002, 0), yaw=-33):
            d.ovoid((0, 0, .007), (.022, .019, .065), "d54f24", CLOTH, 10, 6)
        # Woven keeper, cuff patch and contrast piping.
        d.curved((0, .024, -.092), (.044, .004, .021), .004, BRASS, CLOTH, 2)
        for x in (-.016, .016):
            d.rod((x, .026, -.098), (x, .026, -.086), .0014, PINE, CLOTH, 5)
        d.rod((.045, .001, -.068), (.068, .003, -.101), .004, INK, CLOTH, 6)
        d.rod((.068, .003, -.101), (.047, .003, -.118), .004, INK, CLOTH, 6)


def ribbon(d):
    # Give both sides a real selvedge so folded panels never share a depth plane.
    with d.at("Loop Ribbon", pos=(1.5, 0, 0)):
        d.ovoid(ZERO, (.023, .027, .02), "b84624", CLOTH, 8, 4)
        folds = [(0, 0, 0, .012), (.05, .009, -.019, .034), (.12, .004, -.025, .035),
                 (.206, -.013, .016, .033), (.284, -.012, .021, .034),
                 (.324, -.006, .012, .031), (.393, .003, -.021, .03),
                 (.45, -.009, -.026, .029), (.496, -.025, -.013, .025)]
        edges = [(vec((x, y-w, z)), vec((x, y+w, z + .009*sin(x*29)))) for x,y,z,w in folds]
        hem = Z*.0025
        for i, ((a, b), (c, e)) in enumerate(zip(edges, edges[1:])):
            color = SNOW if i == 4 else "ed692b"
            d.face((a, b, e, c), color, CLOTH)
            d.face((a+hem, c+hem, e+hem, b+hem), color, CLOTH)
            d.face((b, b+hem, e+hem, e), color, CLOTH)
            d.face((a, c, c+hem, a+hem), color, CLOTH)
        bottom, top = edges[-1]
        d.face((bottom, top, top+hem, bottom+hem), "a64423", CLOTH)


def model():
    d = Design("RidgeInstruments", 1804, sun=(.39, .78, -.48))
    d.ambient = vec((.78, .81, .88))
    d.direct = vec((.45, .38, .29))
    instrument(d)
    # Bake the loose item clear of the post, then restore its pivot for runtime placement.
    with d.at(pos=X):
        mitten(d)
    ribbon(d)
    LightBaker(d, True).bake(TMP/"RidgeInstruments Bounce.png")
    # Avoid stretching corner shadows across the two broad, enamelled front faces.
    for face in d.faces:
        if face.piece == "Loop Ribbon":
            face.pts -= X*1.5
        if face.piece == "Dropped mitten":
            face.pts -= X
        if face.piece == "Enamel case" and len(face.pts) > 12 and face.normals[0, 2] < -.99:
            face.color[:] = face.base
    return d


def build():
    FOLDER.mkdir(parents=True, exist_ok=True)
    d = model()
    print_sheet().save(PRINT)
    export(d, FOLDER)
    meta(FOLDER / "RidgeInstruments.fbx")
    meta(PRINT)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--print-only", action="store_true", help="Keep the existing FBX and import settings.")
    if parser.parse_args().print_only:
        print_sheet().save(PRINT)
    else:
        build()
