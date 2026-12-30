"""Print plates for Switchback Coffee. Every drawing and line of menu copy is local."""
from math import cos, pi, sin

from printwork import Press

CREAM = "f6ebcd"
GREEN = "183f36"
OCHRE = "da9449"
RED = "ab4e35"


def hills(draw, w, h, y, seed, colors):
    for i, color in enumerate(colors):
        spine = [(x, int(y+i*h*.115 + h*(.08*sin(x/w*7+seed+i) + .035*cos(x/w*15-seed+i))))
                 for x in range(-2, w+5, 3)]
        draw.polygon(spine+[(w, h), (0, h)], fill="#"+color)


def stamp(draw, x, y, r, c):
    # Two folded ridgelines and a suspended sun, also cut into the counter fascia.
    for dy in (-.04, .25):
        draw.line([(x+r*a, y+r*(b+dy)) for a,b in
                   [(-.96,.32),(-.28,-.35),(.08,.00),(.41,-.33),(.99,.25)]], fill="#"+c,
                  width=max(2, int(r*.105)), joint="curve")
    draw.ellipse((x-.03*r,y-.77*r,x+.28*r,y-.46*r), fill="#"+c)


def plates():
    p = Press()
    d = p.plate("coffee", 8, 8, 1320, 312, GREEN)
    stamp(d, 160, 161, 126, CREAM)
    p.text((310, 108), "Switchback", 181, CREAM, "serif", 590, "lm", 972)
    p.text((317, 247), "C O F F E E       &       R E A D I N G     R O O M", 40, "e0aa62", "sans", 690, "lm")
    p.ink()
    p.label("pick", (1344, 8, 694, 140), "ecdaab", GREEN, "PICK UP HERE", 103)
    p.label("order", (1344, 164, 694, 156), "ecdaab", GREEN, "ORDER HERE", 103)
    p.label("read", (8, 336, 1080, 154), GREEN, CREAM, "Reading Room", 116, "serif", 620)
    p.label("bakery", (1104, 336, 934, 154), RED, CREAM, "Bakery", 117, "serif", 580)
    d = p.plate("menu", 8, 506, 696, 600, "173a32")
    d.rectangle((12,12,683,587), outline="#c1aa78", width=2)
    p.text((42, 67), "The coffee bar", 66, CREAM, "serif", 560, "lm")
    d.line((42, 126, 652, 126), fill="#e0ad66", width=3)
    for i, (name, price) in enumerate((("Espresso", "3.00"), ("Cortado", "3.75"), ("Flat white", "4.25"),
                                        ("Latte", "4.50"), ("House filter", "3.25"), ("Cold brew", "4.00"))):
        y=175+i*55
        p.text((48, y), name, 43, CREAM, "sans", 500, "lm")
        p.text((648, y), price, 40, CREAM, "sans", 500, "rm")
    d.line((42, 500, 652, 500), fill="#e0ad66", width=3)
    p.text((48, 537), "Freshly roasted each Tuesday", 30, "efb66b", "sans", 620, "lm")
    p.ink()
    d = p.plate("bakes", 720, 506, 488, 600, "f5e8ca")
    p.text((37, 63), "Fresh today", 63, RED, "serif", 580, "lm", 417)
    for i, (name, desc, price) in enumerate((("Baguette", "Slow rise, crisp crust", "4"),
                                            ("Cinnamon bun", "Brown sugar and spice", "5"),
                                            ("Muffin", "Orange zest, dark chocolate", "4"))):
        y = 165+i*130
        d.line((36, y-55, 451, y-55), fill="#bb8458", width=2)
        p.text((37, y), name, 46, GREEN, "sans", 640, "lm")
        p.text((449, y), price, 38, RED, "sans", 620, "rm")
        p.text((38, y+48), desc, 25, GREEN, "sans", 430, "lm")
    p.text((35, 556), "Baked here every morning", 29, RED, "serif", 570, "lm")
    p.ink()
    d = p.plate("journal", 1224, 506, 394, 600, "d5dfcb")
    d.ellipse((165, 179, 316, 330),fill="#de784a")
    hills(d, 394, 600, 303, 37, ["98ae87", "527756", "205446", "203932"])
    p.text((27, 65), "Outcrop", 81, GREEN, "serif", 590, "lm", 335)
    p.text((31, 132), "A WALKING JOURNAL", 22, GREEN, "sans", 720, "lm")
    p.text((28, 552), "04     North Ridge", 27, CREAM, "sans", 620, "lm")
    p.ink()
    d = p.plate("reading", 1634, 506, 404, 600, "be542f")
    for k in range(6):
        i = k*12
        d.arc((78+i, 72+i, 327-i, 318-i), 205, 501, fill="#ffcf7b", width=6)
    d.line([(48, 278),(202,320),(357,278)],fill="#fbe7bc",width=10)
    d.line([(48, 303),(202,345),(357,303)],fill="#fbe7bc",width=10)
    p.text((202, 399), "After hours", 57, CREAM, "serif", 600)
    p.text((202, 470), "THURSDAY BOOK CLUB", 33, CREAM, "head")
    p.text((202, 525), "6 PM    /    READING ROOM", 24, CREAM, "sans", 620)
    p.ink()
    d = p.plate("panorama", 8, 1122, 1286, 627, "efd6a5")
    d.ellipse((754, 73, 1060, 379),fill="#dd7741")
    hills(d, 1286, 627, 268, 11, ["dd9b56", "b55e34", "697754", "385942", "1e463b"])
    for a, b in [(252, 209), (319, 176), (221, 157)]:
        for j in (-1,1):
            d.arc((a-22+j*20,b-9,a+22+j*20,b+19),195,340,fill="#5d4737",width=4)
    d.line([(812,396), (949,432), (622,469), (795,512), (361,552), (501,622)], fill="#f1cc83", width=11, joint="curve")
    p.ink()
    d = p.plate("district", 1310, 1122, 728, 270, "24494a")
    p.text((364, 99), "Fieldwork", 124, "eee4cf", "serif", 650)
    p.text((364, 213), "P A P E R     G O O D S", 35, "beceb0", "sans", 700)
    p.ink()
    p.label("shops", (1310, 1408, 728, 157), "bf6e46", CREAM, "FLEUR  &  STEM", 84, "sans", 690)
    p.label("exchange", (1310, 1581, 728, 168), "efbd5e", "17373c", "PARCEL EXCHANGE", 90)
    d = p.plate("book", 8, 1765, 506, 274, "f1e5cb")
    p.text((20, 36), "Ridge walk", 30, GREEN, "serif", 600, "lm")
    p.text((20, 91), "Along the high trail, a", 16, GREEN, "sans", 500, "lm")
    lines = ("flock of sparrows turns", "in the late afternoon", "light. The last cedar", "casts a shadow across",
             "the path and the valley", "opens below us.")
    for i, line in enumerate(lines):
        p.text((20, 111+i*20), line, 16, GREEN, "sans", 500, "lm")
    d.line((252,0,252,274),fill="#bfa986",width=4)
    d.ellipse((350, 60, 426, 136),fill="#d99c51")
    d.polygon(((288,206),(335,97),(385,173),(434,130),(472,206)),fill="#4e775c")
    d.line(((288,206),(395,163),(444,187),(472,206)),fill="#1c4435",width=7)
    p.ink()
    p.label("roast", (530, 1765, 540, 274), "e6bf7f", GREEN, "HOUSE BLEND", 88)
    d = p.plate("symbol", 1086, 1765, 302, 274, GREEN)
    stamp(d, 151, 140, 122, CREAM)
    p.ink()
    d = p.plate("topography", 1404, 1765, 634, 274, "315951")
    for k in range(21):
        points = [(x, int(118+k*10 - 48*sin(k*.18+x*.009) - 58*sin(x*.013))) for x in range(0,636,3)]
        d.line(points,fill="#77937d",width=2)
    d.ellipse((429,39,562,172), fill="#e4a251")
    for j in range(7):
        x, y = 470+j*11, 122+j*4
        d.polygon([(x-52,y+35),(x, y-17),(x+52,y+35)], fill="#34574a")
    p.text((27,59), "North Ridge", 59, CREAM, "serif", 580, "lm", 377)
    p.text((31,115),"LOOKOUT TRAIL",24,CREAM,"sans",660,"lm")
    p.ink()
    return p
