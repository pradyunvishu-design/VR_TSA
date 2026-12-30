"""Original Switchback small props. Rebuild only with --export, using the Places exporter."""
import argparse
from math import cos, pi, sin
from pathlib import Path
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/Places"))
from geometry import ASSETS, Design, X, Y, Z, ZERO, CLOTH, ENAMEL, GLAZE, STEEL, PRINT, vec
from export import export

DEST = ASSETS / "Scenarios/Cafe/Resources"
INK, GREEN, GOLD, PAPER = "26372f", "225347", "e2ad60", "f6edd4"
# Switchback's original folded-ridge plate in the existing 2048 px print atlas.
MARK = vec([(1086, 9), (1086, 283), (1388, 283), (1388, 9)]) / 2048


def pos(d):
    with d.at("Counter service"):
        # Low receipt printer on the free patch between the existing terminal and mug.
        with d.at(pos=(-7.42, 1.15, 5.27)):
            d.curved((0,.014,0), (.173,.028,.20), .023, INK, ENAMEL, 3, .005)
            d.curved((0,.076,0), (.182,.125,.205), .023, GREEN, ENAMEL, 3, .009)
            d.curved((0,.14,0), (.18,.02,.204), .024, "305f53", ENAMEL, 3, .005)
            d.curved((0,.151,0), (.136,.004,.027), .009, "172321", count=2)
            d.box((0,.154,-.012), (.119,.005,.004), "b5aa93", STEEL)
            d.sign((0,.081,-.1035), .067,.060, MARK, finish=PRINT)
            for i in range(6):
                d.box((.0913,.055,.016+i*.01), (.001,.048,.004), INK, faces="e")

        # The reader already has a sloping glass display. Add only the ink and key bezel.
        with d.at(pos=(-7.67,1.218,5.264), pitch=57):
            d.box((0,-.057,-.028), (.128,.085,.006), "111e1b", ENAMEL)
            with d.at(pos=(0,.041,-.039)):
                d.sign((0,.018,0), .055,.05, MARK, finish=PRINT)
                d.box((0,-.019,0), (.083,.004,.001), GREEN)
                d.box((-.013,-.030,0), (.057,.004,.001), GREEN)
    with d.at("Order key"):
        with d.at(pitch=-90):
            d.curved(ZERO, (.115,.018,.073), .014, GOLD, ENAMEL, 3, .004)
        # Inset cup pictogram. The terminal never requests payment or a name.
        d.face(((-.026,.009,-.0095),(.017,.009,-.0095),(.011,-.012,-.0095),
                (-.02,-.012,-.0095)), INK)
        d.box((-.003,-.018,-.010), (.052,.003,.001), INK)
        for x in (-.012,0):
            d.beam((x,.015,-.01),(x-.004,.025,-.01),.003,.001,INK)
        d.box((.020,.006,-.01),(.014,.004,.001),INK)
        d.box((.026,.001,-.01),(.004,.012,.001),INK)
        d.box((.019,-.005,-.01),(.016,.004,.001),INK)

    with d.at("Order ticket"):
        d.box((0,.059,0),(.096,.118,.0015),PAPER)
        d.sign((0,.099,-.0011),.032,.029,MARK,finish=PRINT)
        for x in (-.032,.032):
            d.box((x,.098,-.0012),(.018,.003,.0005),GOLD,faces="s")
        def stroke(a,b):
            d.beam((*a,-.0013),(*b,-.0013),.005,.0005,GREEN)
        stroke((-.028,.049),(-.015,.075))
        stroke((-.03,.049),(-.005,.049))
        stroke((-.012,.039),(-.012,.070))
        stroke((.003,.074),(.029,.074))
        stroke((.027,.074),(.011,.039))
        for x in range(-3,4):
            d.box((x*.011,.029,-.0012),(.007,.0016,.0005),INK,faces="s")
        for y, width in ((.019,.069),(.012,.041)):
            d.box((width/2-.035,y,-.0012),(width,.0025,.0005),INK,faces="s")


def extraction(d):
    # The original portafilter faces the staff aisle. The cup sits on its grate.
    for x in (-6.291,-5.909):
        demitasse(d, x)
    pour(d)
    pitcher(d)


def demitasse(d, x):
    with d.at("Counter service", (x,1.261,5.809), yaw=180 if x > -6 else 0):
        d.turn(ZERO, [(.029,0),(.032,.006),(.044,.060),(.044,.066),(.04,.068),
                      (.039,.064),(.029,.01)], "f9ebcb", GLAZE, 16)
        d.turn(ZERO, [(.042,.048),(.043,.052)], GREEN, ENAMEL, 16, caps=False)
        def handle(j):
            return (.036+.024*sin(pi*j/8),.033+.019*cos(pi*j/8),0)
        for i in range(8):
            d.rod(handle(i),handle(i+1),.0045,PAPER,GLAZE,6,caps=False)


def pour(d):
    with d.at("Extraction"):
        d.rod((0,-1,0), ZERO, .002, "a96026", ENAMEL, 7, .0045)
    with d.at("Crema"):
        d.turn(ZERO, [(.030,-.003),(.030,0)], "a85a25", ENAMEL, 16)
        d.turn(ZERO, [(.030,.0001),(.024,.0004)], "e0a455", ENAMEL, 16, caps=False)
        for i in range(7):
            a = i*.51
            spot = vec((.021*cos(a),.0006,.021*sin(a)))
            r = .001+i*.00016
            d.face([spot + r*vec((cos(j*pi/3),0,-sin(j*pi/3))) for j in range(6)],"f1c27b")


def pitcher(d):
    # A brushed milk pitcher on the staff side. Open lip, folded spout, banded handle.
    with d.at("Counter service", (-4.36,1.15,6.058), yaw=-22):
        d.turn(ZERO, [(.07,0),(.074,.011),(.052,.142),(.055,.148),(.05,.148),
                      (.049,.139),(.067,.014)],"bec2b9",STEEL,16)
        d.face(((-.021,.147,.046),(0,.165,.082),(.021,.147,.046)), "ece2cc", STEEL)
        for a,b in [((0,.126,-.052),(0,.143,-.094)),((0,.143,-.094),(0,.045,-.103)),
                    ((0,.045,-.103),(0,.037,-.063))]:
            d.rod(a,b,.006,"c2c4b8",STEEL,6)


def pastry(d):
    # Crumpled paper, two turned-up gussets and a broken, unlabelled piece from a bake.
    d.box(ZERO,(.193,.002,.174),"dbb484",CLOTH)
    d.panel((0,.0015,0),X*.17,Z*.168,"f5e2bc",CLOTH)
    for sign in (-1,1):
        a,b = sign*.087, sign*.103
        d.face(((a,.002,-.08),(a,.002,.08),(b,.031,.074),(b,.018,-.056)),"cb9564",CLOTH)
        d.face(((b,.018,-.056),(b,.031,.074),(a,.002,.08),(a,.002,-.08)),"e4bc8b",CLOTH)
    d.panel((0,.002,-.072),X*.164,Z*.009,GREEN)
    d.panel((.057,.0026,.05),X*.042,Z*.038, "ffffff",PRINT,MARK)
    # A torn edge made from a succession of irregular cross sections.
    for i, s in enumerate((.72,.93,1,.9,.71)):
        d.ovoid((-.045+.019*i,.021,-.002+.004*i),(.018,.020*s,.046*s),
                "ce7835" if i%2 else "e8a34c",count=9,bands=4)
    for x,z in ((.025,.003),(.034,.014),(.032,.028)):
        d.ovoid((x,.032,z),(.008,.008,.009),"f5c77e",count=6,bands=3)
    d.ovoid((.036,.019,.013),(.007,.017,.027),"f1cb85",count=8,bands=3)
    for i in range(10):
        x,z = d.rng.uniform(.046,.079),d.rng.uniform(-.055,.023)
        color = d.rng.choice(["b67235","dc9848"])
        base = [(x-.004,.002,z-.002),(x+.003,.002,z-.003),(x+.002,.002,z+.004)]
        for j in range(3):
            d.face((base[j], (x,.007,z), base[(j+1)%3]), color)


def settings(d):
    with d.at("Reading room"):
        # A pencilled reading list, a parked pencil and glasses beside the existing books.
        with d.at(pos=(3.147,.741,-16.975),yaw=-17):
            d.box(ZERO,(.146,.002,.192),PAPER)
            for i in range(7):
                d.panel((0,.0013,.045-i*.018),X*.125,Z*.001,"94a8a5")
                w = d.rng.uniform(.028,.093)
                d.panel((w*.5-.055,.0017,.05-i*.018),X*w,Z*.002,INK)
            d.panel((-.023,.002,.071),X*.068,Z*.008,GREEN)
            d.rod((.057,.005,-.073),(.038,.005,.073),.004,GOLD,count=7)
            d.rod((.038,.005,.073),(.037,.005,.085),.004,INK,count=7,top=.0005)
        with d.at(pos=(-8.41,.771,-7.075),yaw=-24):
            for x in (-.033,.033):
                d.turn((x,0,0),[(.031,.002),(.031,.006),(.028,.006),(.028,.002),(.031,.002)],
                       "6a3624",ENAMEL,14,caps=False)
                d.rod((x*1.9,.004,0),(-x*1.45,.009,.022),.0024,GOLD,STEEL,6)
            d.rod((-.006,.005,0),(.006,.005,0),.002,INK,count=6)
        with d.at(pos=(8.60,.721,-13.32),yaw=-11):
            d.box(ZERO,(.12,.002,.194),"e4c39b",CLOTH)
            d.box((.023,.002,0),(.074,.002,.194),PAPER,CLOTH)
            d.rod((-.013,.005,-.075),(.005,.006,.037),.003,"b5b7ab",STEEL,6)
            d.ovoid((.009,.007,.054),(.015,.003,.024),"cecdbc",STEEL,9,3)
    with d.at("Window lunch", (7.49,.762,4.56), yaw=33):
        pastry(d)
    with d.at("Ledge lunch",(-8.075,.9445,-16.30),yaw=75):
        pastry(d)
    # Each real mug reveals a wet, interrupted ring as it leaves its own surface.
    with d.at("Cup print"):
        for i in range(21):
            a,b = i*.266, (i+1)*.266
            radius = .043+d.rng.random()*.002
            d.face([(.041*cos(a),.0003,.041*sin(a)),(.041*cos(b),.0003,.041*sin(b)),
                    (radius*cos(b),.0003,radius*sin(b)),(radius*cos(a),.0003,radius*sin(a))],"a27148")
        for x,z in ((-.04,.038),(-.05,.041),(-.048,.03)):
            d.turn((x,0,z),[(.003,0),(.004,.0005)],"945f39",GLAZE,6)


def spill(d):
    with d.at("Coffee splash"):
        # A thin, lobed fan radiates from the existing prop's actual point of impact.
        def edge(a):
            r = .143+.019*cos(a*5)+.012*sin(a*9)+.046*cos(a)
            return vec((r*cos(a),0,.78*r*sin(a)))
        for i in range(48):
            a,b = edge(i*pi/24), edge((i+1)*pi/24)
            d.face((ZERO,b*.93,a*.93),"744122",GLAZE)
            d.face((a*.93,b*.93,b,a),"ac713b",ENAMEL)
            if i in (3,4,5,16,17,31,32,33,34):
                d.face((a*.90+.00045*Y,b*.90+.00045*Y,b*.94+.00045*Y,a*.94+.00045*Y),
                       "d4a264",GLAZE)
    with d.at("Scattered drops"):
        for _ in range(19):
            angle = d.rng.uniform(-pi,pi)
            length = d.rng.uniform(.198,.30)
            r = d.rng.uniform(.004,.013)
            with d.at(pos=(length*cos(angle)+.058,0,.75*length*sin(angle)),
                      yaw=-angle*180/pi):
                edge_points = [(r*cos(a*pi/4),0,.63*r*sin(a*pi/4)) for a in range(8)]
                for i in range(8):
                    d.face((edge_points[i], (0,.0015,0), edge_points[(i+1)%8]), "92572b", GLAZE)


def build():
    design = Design("SwitchbackService", 47)
    pos(design)
    extraction(design)
    settings(design)
    spill(design)
    # Warm top light, dark undersides, mild lateral fill. No extra texture or light.
    for face in design.faces:
        face.light = np.zeros((len(face.pts), 2), np.float32)
        factor = .87 + .13*face.normals[:,1] + .04*face.normals[:,0]
        face.color = np.clip(face.base * factor[:,None],0,1)
    return design


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--export", action="store_true")
    if parser.parse_args().export:
        export(build(), DEST)
