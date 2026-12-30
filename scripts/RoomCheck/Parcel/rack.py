"""Author the Parcel slip rack and dock-plan index using the venue's existing print sheet."""
import argparse
from pathlib import Path
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/Places"))
from geometry import ASSETS, TMP, Design, X, Y, Z, ZERO, vec, rotation, PRINT, STEEL, ENAMEL, PAINT, CLOTH
from export import export, meta
from baker import LightBaker
from parcel_print import PAPER, YELLOW, INK, BLUE, TEAL

TARGET = ASSETS / "Scenarios/Parcel/Resources/ParcelDispatch"
MODEL = "RiversideFile"
BASE = vec((0, .780, -18.50))
TILT = 36
YAW = -52
HINGE = vec((0, .024, -.128))
AXES = rotation(yaw=YAW, pitch=TILT)
FACE = BASE + rotation(yaw=YAW) @ HINGE
STEEL_GREY = "a2b3b8"
DARK = "10272e"


def plate(x, y, w, h):
    # Rectangles in the existing ParcelExchange Print sheet. No font or image dependency to rebuild.
    return vec(((x, 2048-y-h), (x, 2048-y), (x+w, 2048-y), (x+w, 2048-y-h))) / 2048


def rounded(d, at, width, height, thickness, radius, color, finish=ENAMEL, bevel=0):
    with d.at(pos=at, pitch=-90):
        d.curved(ZERO, (width, thickness, height), radius, color, finish, 2, bevel)


def sleeve(d, side):
    """A folded front with a thumb cutaway, returned sides and a channel for a slip."""
    with d.at(pos=(side*.121, 0, 0)):
        tone = TEAL if side < 0 else BLUE
        # The folded lip drops at the finger recess. Extrude its profile in strips.
        edge = [(-.111,.133),(-.106,.138),(-.039,.138),(-.027,.126),
                (.027,.126),(.039,.138),(.106,.138),(.111,.133)]
        for (x, h), (xx, hh) in zip(edge, edge[1:]):
            d.face(((x,.026,-.033),(x,h,-.033),(xx,hh,-.033),(xx,.026,-.033)),tone,CLOTH)
            d.face(((x,.026,-.029),(xx,.026,-.029),(xx,hh,-.029),(x,h,-.029)),DARK,PAINT)
            d.face(((x,h,-.033),(x,h,-.029),(xx,hh,-.029),(xx,hh,-.033)),PAPER,PAINT)
        for x in (-.109,.109):
            d.box((x,.079,-.016),(.004,.107,.031),tone,CLOTH)
        d.box((0,.027,-.016),(.222,.006,.031),DARK,PAINT)
        # Inset enamel labels match the real receiving doors. Use numbers as well as colour.
        rounded(d, (0,.082,-.035), .196, .071, .004, .006, DARK)
        d.sign((0,.082,-.0373), .186,.062, plate(8 if side<0 else 520,260,494,164),finish=PRINT)
        for x in (-.096,.096):
            d.rod((x,.124,-.033),(x,.124,-.035),.0037,STEEL_GREY,STEEL,8)


def folder(d):
    with d.at("Dispatch folio",BASE,yaw=YAW):
        # The feet bridge the carton seam and leave the face tilted towards the pedestrian lane.
        for side in (-1,1):
            x = side*.192
            d.curved((x,.005,0),(.044,.014,.290),.011,DARK,CLOTH,2,.002)
            d.beam((x,.010,-.125),(x,.035,-.105),.017,.023,STEEL_GREY,STEEL)
            d.beam((x,.010,.132),(x,.239,.046),.016,.021,STEEL_GREY,STEEL)
        with d.at(pos=HINGE,pitch=TILT):
            rounded(d,(0,.203,.012),.518,.406,.024,.028,INK,ENAMEL,.004)
            rounded(d,(0,.203,-.001),.496,.387,.003,.018,"315761",CLOTH)
            rounded(d,(0,.369,-.004),.309,.056,.004,.010,INK)
            d.sign((0,.369,-.0063),.282,.0516,plate(8,8,1288,236),finish=PRINT)
            # A worn outline and a subdued stencil become visible when the last slip leaves.
            rounded(d,(0,.257,-.003),.209,.140,.003,.009,STEEL_GREY,STEEL)
            rounded(d,(0,.257,-.0048),.204,.135,.002,.007,INK)
            d.sign((0,.257,-.0062),.074,.074,plate(20,17,215,215),tint="b9c5c5",finish=PRINT)
            for side in (-1,1):
                sleeve(d,side)
                # Stamped chevrons indicate which direction paper slides into the sleeves.
                with d.at(pos=(side*.174,.246,-.003)):
                    for y in (-.012,.012):
                        for s in (-1,1):
                            with d.at(pos=(s*.013,y,0),roll=s*31):
                                d.panel(ZERO,X*.034,Y*.009,YELLOW,PAINT)
                d.rod((side*.23,.373,0),(side*.23,.373,-.005),.006,STEEL_GREY,STEEL,8)

    for i, name in enumerate(("North Ridge slip", "Relay Hall slip")):
        with d.at(name,FACE,yaw=YAW,pitch=TILT):
            # Both cards share an origin. The layer sets the stack order on installation.
            rounded(d,(0,.257,-.009),.198,.129,.002,.005,"e8dcbf",PAINT)
            d.sign((0,.257,-.0102),.194,.126,plate(1562,1090 if i==0 else 764,476,310),finish=PRINT)


def index(d):
    # Receiver on the left edge of the actual wall timetable, centred on its first row.
    top = 2.408 + (275.5-203)*1.606/551
    with d.at("Route rail",(-9.772,2.408,-17.833),yaw=-90):
        d.box((0,-.148,0),(.038,.957,.035),INK,ENAMEL)
        d.box((0,-.148,-.019),(.016,.930,.007),STEEL_GREY,STEEL)
        for y in (-.604,.308):
            d.rod((0,y,-.022),(0,y,-.026),.009,DARK,STEEL)
    with d.at("Route index",(-9.742,top,-17.833),yaw=-90):
        rounded(d,(0,0,0),.076,.115,.025,.013,INK,ENAMEL,.004)
        # A mechanical pointer stops short of the bay digits, even on the lowest row.
        shape=vec(((-.028,-.034,0),(-.028,.034,0),(.024,.034,0),(.079,0,0),(.024,-.034,0)))
        d.face(shape-Z*.021,YELLOW,PAINT)
        d.face(shape[::-1]-Z*.012,INK,PAINT)
        for a,b in zip(shape,np.roll(shape,-1,axis=0)):
            d.face((a-Z*.021,a-Z*.012,b-Z*.012,b-Z*.021),"b17b2f",ENAMEL)


def docket(d):
    # Pivot through a short spindle carried between the existing handcart uprights.
    # Local +Z is the direction of travel. The sheet hangs clear of the load.
    with d.at("Trolley docket", yaw=180):
        d.rod((-.218,0,0),(.218,0,0),.009,STEEL_GREY,STEEL,10)
        for x in (-.21,.21):
            d.rod((x-.013,0,0),(x+.013,0,0),.017,DARK,CLOTH,10)
        rounded(d,(0,-.095,0),.271,.175,.008,.013,INK,ENAMEL,.002)
        d.sign((0,-.093,-.0044),.250,.151,plate(8,438,761,551),finish=PRINT)
        d.sign((0,-.091,.0044),.245,.081,plate(1312,8,726,236),facing=(0,1),finish=PRINT)
        for x in (-.085,.085):
            d.rod((x-.011,0,0),(x+.011,0,0),.013,YELLOW,ENAMEL,10)
            d.box((x,-.012,0),(.022,.021,.015),YELLOW,ENAMEL)


def design():
    d = Design(MODEL,471,sun=(.324,.658,.768))
    d.ambient = vec((.82,.84,.86))
    d.direct = vec((.24,.21,.17))
    folder(d)
    index(d)
    docket(d)
    # Bake the hardware without moving paper or the slider leaving a permanent silhouette.
    moving = [f for f in d.faces if f.piece.endswith("slip") or f.piece=="Route index"]
    fixed = [f for f in d.faces if not f.piece.endswith("slip") and f.piece!="Route index"]
    d.faces = fixed
    LightBaker(d,True).bake(TMP/"RiversideFile-scratch.png")
    for face in moving:
        face.color = np.tile(face.base,(len(face.pts),1))
        face.light = np.zeros((len(face.pts),2),np.float32)
    d.faces.extend(moving)
    return d


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--install",action="store_true",help="write the owned FBX instead of scratch")
    args = parser.parse_args()
    output = TARGET if args.install else TMP
    export(design(),output)
    if args.install:
        meta(output/(MODEL+".fbx"))
