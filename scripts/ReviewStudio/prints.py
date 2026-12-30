"""Two original print plates for a mountain study and the daylight behind the courtyard."""
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

from printwork import Press


def mountains(p):
    """A three-colour alpine silhouette screen print with a short ink boat wake."""
    p.plate("mountain", 8, 8, 1008, 593, "f4e5c9")
    art = p.card.resize((2016, 1186))
    d = ImageDraw.Draw(art)
    rng = np.random.default_rng(475)

    def wash(points, pigment):
        d.polygon(points, "#" + pigment)

    def fir(x, y, h, w, ink):
        a = int(h * .429)
        d.line([(x, y), (x, y-h*.66)], "#" + ink, max(1, w // 13))
        for level, fraction in enumerate((.39, .67, .92, 1)):
            left = w * fraction * .5
            center = y - h + int(h * .182) * level
            wash([(x, center), (x+left, center+a), (x+.206*left, center+a*.881),
                  (x+.287*left, center+a*1.082), (x-.336*left, center+a*.873),
                  (x-left, center+a)], ink)

    d.ellipse((1192, 112, 1548, 468), "#d88e59")
    wash([(0, 619), (0, 436), (298, 358), (444, 401), (641, 332), (775, 360),
          (1045, 235), (1152, 362), (1350, 269), (1419, 287), (1497, 237), (1788, 448),
          (1847, 411), (2021, 465), (2021, 731)], "c9a57c")
    wash([(0, 776), (0, 337), (401, 513), (496, 478), (676, 299), (729, 313),
          (848, 164), (887, 179), (921, 159), (1227, 464), (1317, 443), (1498, 553),
          (2021, 531), (2021, 766)], "82a197")
    wash([(496, 478), (676, 299), (729, 313), (848, 164), (887, 179), (921, 159),
          (1087, 323), (1019, 287), (980, 282), (906, 210), (916, 249), (884, 235),
          (807, 334), (836, 269), (715, 393), (721, 356), (607, 422), (657, 367)], "f7eaca")
    wash([(921, 213), (1201, 485), (1268, 536), (1175, 512), (1138, 483), (1191, 555),
          (1009, 398), (989, 355), (1038, 398)], "567f78")
    wash([(0, 420), (212, 485), (402, 562), (699, 587), (993, 652), (1518, 718), (0, 728)], "608779")
    wash([(2021, 340), (1657, 489), (1572, 550), (1286, 591), (1033, 689), (692, 764),
          (2021, 805)], "486e67")
    d.rectangle((0, 692, 2015, 1186), "#a6c0ac")
    wash([(0, 692), (1139, 717), (958, 722), (514, 726), (856, 733),
          (408, 739), (503, 755), (0, 761)], "72968c")
    wash([(2018, 654), (1682, 699), (1012, 765), (1737, 743),
          (1396, 783), (2018, 827)], "60897e")
    for _ in range(128):
        x, y = rng.integers(200, 1910), rng.integers(699, 1114)
        tone = "#f0daaf" if abs(x - 1356) < rng.integers(42, 335) else "#749b8b"
        d.line([(x, y), (x + rng.integers(9, 119), y)], tone, rng.integers(1, 6))
    for j in range(47):
        x = int(1594 + 9.8*j)
        fir(x, 705 - int(j*1.14), int(rng.integers(36, 108)), 35, "486e67")
    wash([(2017, 802), (1801, 844), (1714, 892), (1536, 918), (2017, 914)], "375a54")
    for x, h in [(1751, 131), (1827, 233), (1984, 356), (1681, 103), (1911, 227)]:
        fir(x, 908 - (x-1650)//6, h, int(h * .459), "375a54")
    for side in (-1, 1):
        for j in range(4):
            d.line(((1000+side*12, 870+5*j), (1000+side*(136-15*j), 874+5*j)), "#efdfc3", 2)
    wash([(925, 849), (1079, 849), (1043, 872), (959, 872)], "b45f3e")
    wash([(0, 804), (178, 870), (563, 931), (633, 1003), (1015, 1082), (1267, 1186),
          (0, 1186)], "37594f")
    for x, h in [(86, 618), (423, 462), (536, 437), (726, 289), (322, 591), (211, 386)]:
        fir(x, 934 + (x-30)//6, h, int(h*.43), "37594f")
    wash([(0, 917), (286, 990), (391, 1071), (679, 1102), (830, 1186), (0, 1186)], "203f3e")
    for x, h in [(29, 814), (276, 522), (145, 546)]:
        fir(x, 1093, h, int(h*.416), "203f3e")
    for x, y, w in [(389, 162, 29), (472, 171, 31), (537, 120, 21)]:
        d.line([(x-w, y), (x-6, y+7), (x, y+12), (x+13, y), (x+w, y-6)], "#375a54", 4)

    paint = np.asarray(art.resize((1008, 593), Image.Resampling.LANCZOS)).astype(np.float32)
    paint += rng.normal(0, 3.28, (593, 1008, 1))
    p.card = Image.fromarray(np.uint8(np.clip(paint, 0, 255)))
    p.ink()


def skylight(p):
    p.plate("sky", 8, 619, 624, 398, "ffffff")
    h, w = 398, 624
    y, x = np.mgrid[0:1:h*1j, 0:1:w*1j]
    mist = gaussian_filter(np.random.default_rng(147).standard_normal((h, w)), (11, 52))
    mist /= mist.std()
    tone = np.array((153, 201, 221)) + y[..., None]**.724 * np.array((96, 46, 8))
    tone += mist[..., None]*4.8
    tone += np.exp(-((x-.28)**2 + (y-.55)**2) / .088)[..., None] * (22, 12, 8)
    p.card = Image.fromarray(np.uint8(np.clip(tone, 0, 255)))
    p.ink()


def press():
    p = Press(1024)
    mountains(p)
    skylight(p)
    p.label("room", (654, 619, 361, 82), "194542", "f4f1dd", "Review studio", 42, "sans", 650)
    p.label("notes", (654, 721, 361, 92), "264f4a", "e2c08b", "Field notes", 49, "serif", 540)
    return p
