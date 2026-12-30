"""Visual-only lamination, castings and service panels. All original unit positions and colliders stay put."""
import numpy as np

from waypoints import DOOR, CART, LAYOUT
from geometry import X, Y, STEEL, ENAMEL, PAINT, LENS, GLAZE

BRONZE="ae8662"
PEWTER="939f9b"
SEAL="1b292b"
WHEEL="33403e"
BODY="245960"
HINGE="213a3f"
DEEP="143841"
TINT="7dd3c4"
BONE="c5cfbe"


def badge(d, center, w, h, depth, r, tint, finish=ENAMEL, bevel=None):
    # Flush-backed faceplates need a single lip. Omit the concealed reverse and its bevels.
    bevel=min(depth*.43,r*.45) if bevel is None else bevel
    inner,back=[],[]
    for i,(sx,sy) in enumerate(((1,1),(1,-1),(-1,-1),(-1,1))):
        offset = np.array(center) + np.array((sx*(.5*w-r),sy*(.5*h-r),0))
        for a in np.linspace(1-i,-i,3)*np.pi*.5:
            v=np.array((np.cos(a),np.sin(a),0))
            inner.append(offset+(r-bevel)*v-(0,0,.5*depth))
            back.append(offset+r*v+(0,0,.5*depth))
    d.face(inner,tint,finish)
    for j in range(len(inner)):
        d.face((inner[j-1],back[j-1],back[j],inner[j]),tint,finish)


def hub(d, atlas):
    # The project already owns the door, its collider, the south TextMesh and the café / hall jambs.
    with d.at("Proxy Return panel",LAYOUT[DOOR]):
        d.box((0,1.30,0),(1.8,2.6,.16),"175761",ENAMEL)
    with d.at(DOOR,LAYOUT[DOOR]):
        for yaw in (0,180):
            with d.at(yaw=yaw):
                # No box covers the inherited surface inscription, 120 mm from the centre plane.
                d.panel((0,1.296,-.084),1.616*X,2.54*Y,"10383e",LENS)
                for side in (-1,1):
                    x=.791*side
                    d.box((x,1.293,-.089),(.05,2.533,.023),"315355",STEEL,faces="wensu")
                    d.box((x,1.301,-.102),(.012,2.403,.005),"79d9ca",LENS,faces="s")
                    d.box((x, .091,-.095),(.056,.149,.024),BRONZE,STEEL,faces="wensu")
                    d.box((x,2.502,-.093),(.056,.125,.024),BRONZE,STEEL,faces="wensu")
                    d.box((side*.495,2.366,-.088),(.425,.013,.012),"518580",STEEL,faces="sud")
                    d.box((side*.242,2.366,-.088),(.056,.013,.012),TINT,LENS,faces="s")
                d.box((0,.124,-.091),(1.511,.195,.026),"172e30",STEEL,faces="wensu")
                d.box((0,.214,-.104),(1.50,.03,.009),"a08b65",STEEL,faces="sud")
                for x in (-.643,-.606,.606,.643):
                    d.rod((x,.12,-.103),(x,.12,-.108),.011,PEWTER,STEEL,8)
                d.sign((0,.646,-.090),1.470,.653,atlas["atrium"])
                d.sign((0,2.363,-.091),.309,.306,atlas["back"])
                if yaw:
                    d.sign((0,1.615,-.091),1.502,1.156,atlas["return"])


def bearing(d,x,z,side):
    # The unchanged cylinder is the rubber tire. Put a hub, washer and fork over its end faces.
    for s in (-1,1):
        d.rod((x+.047*s,.100,z),(x+.055*s,.100,z),.064,"687572",STEEL,10)
        d.rod((x+.054*s,.100,z),(x+.061*s,.100,z),.042,SEAL,ENAMEL,8)
        d.rod((x+.060*s,.100,z),(x+.080*s,.100,z),.019,PEWTER,STEEL,6)
        d.box((x+.068*s,.178,z),(.012,.152,.048),PEWTER,STEEL,faces="wens")
    d.box((x,.217,z),(.161,.018,.096),WHEEL,STEEL)
    d.box((x,.237,z),(.209,.031,.154),SEAL,ENAMEL)
    # The orange release is tucked inside the existing platform.
    if side:
        with d.at(pos=(x,.15,z+.114*side),pitch=17*side):
            d.box((0,0,0),(.136,.022,.066),"ad5734",ENAMEL)
            d.box((0,.011,0),(.110,.007,.026),"e7844b",PAINT,faces="u")


def grip(d,x,y,z,width):
    for side in (-1,1):
        d.box((x+side*(width*.5-.031),y,z-.004),(.041,.033,.016),"4f6b68",STEEL)
    d.rod((x-width*.5,y,z-.010),(x+width*.5,y,z-.010),.009,PEWTER,STEEL,8)


def cart(d,atlas):
    with d.at("Proxy Existing cart",LAYOUT[CART]):
        d.box((0,.85,0),(2.62,.09,2.05),"c5c6b5",STEEL)
        d.box((0,.55,0),(2.51,.49,1.99),"255751",ENAMEL)
        d.box((0,.26,0),(2.50,.065,1.96),SEAL,STEEL)
    with d.at(CART,LAYOUT[CART]):
        for x in (-1.09,1.09):
            for z in (-.82,.82):
                bearing(d,x,z,1 if z>0 else -1)
        for yaw in (0,180):
            with d.at(yaw=yaw):
                # Fixed worktop remains exposed at y=.895. Fasteners and tag stay below it.
                d.box((0,.849,-1.026),(2.608,.038,.009),HINGE,ENAMEL,faces="wensud")
                d.box((0,.859,-1.031),(2.553,.007,.007),TINT,GLAZE,faces="s")
                d.box((0,.305,-.997),(2.474,.032,.018),SEAL,ENAMEL)
                d.box((0,.537,-.995),(2.47,.442,.009),DEEP,ENAMEL,faces="s")
                # The front tag is reserved for the original RESPONSE KIT text 1.020 m from the origin.
                badge(d,(0,.631,-1.000),1.667,.257,.015,.033,"14424a",LENS)
                if yaw:
                    d.sign((0,.631,-1.011),1.343,.224,atlas["kit"])
                badge(d,(0,.443,-1.000),1.667,.112,.015,.023,BODY,ENAMEL)
                for side in (-1,1):
                    x=side*1.037
                    badge(d,(x,.573,-1),.367,.366,.014,.032,"14424a",LENS)
                    d.sign((x,.571,-1.011),.301,.304,atlas["case"])
                    grip(d,.474*side,.443,-1.006,.407)
                    d.rod((x,.341,-.993),(x,.341,-1.005),.017,PEWTER,STEEL,8)
                    d.box((x,.341,-1.005),(.016,.005,.004),SEAL,ENAMEL)
                    d.box((side*1.233,.535,-1),(.023,.451,.015),PEWTER,STEEL)
                # A protected line along the lower kick rail keeps the edge readable against snow.
                d.box((0,.26,-.982),(2.41,.031,.009),WHEEL,STEEL)
            with d.at(yaw=yaw+90):
                d.box((0,.849,-1.311),(2.040,.038,.009),HINGE,ENAMEL)
                d.box((0,.859,-1.318),(1.990,.007,.007),TINT,GLAZE,faces="s")
                d.box((0,.54,-1.255),(1.923,.441,.009),DEEP,ENAMEL,faces="s")
                badge(d,(0,.569,-1.260),1.197,.359,.018,.038,BODY)
                d.sign((0,.569,-1.273),1.032,.19,atlas["side"])
                for side in (-1,1):
                    x=.779*side
                    badge(d,(x,.568,-1.257),.325,.357,.020,.03,"285055")
                    for j in range(5):
                        y=.48+.045*j
                        d.box((x,y,-1.269),(.215,.016,.009),HINGE,ENAMEL,faces="s")
                        d.box((x,y+.011,-1.274),(.218,.009,.012),"728a84",STEEL,faces="sud")
                    d.box((side*.956,.548,-1.259),(.031,.442,.017),PEWTER,STEEL)
                d.box((0,.31,-1.256),(1.912,.028,.016),SEAL,ENAMEL)
                d.box((0,.26,-1.251),(1.888,.031,.009),WHEEL,STEEL)
