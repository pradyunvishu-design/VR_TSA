"""Furniture and botanical details for the practice venues, in metres."""
from math import cos, sin, pi, degrees, atan2
import numpy as np

from geometry import X, Y, Z, ZERO, OAK, CLOTH, GLAZE, STEEL, PAINT, ENAMEL, LENS, STONE, PRINT, vec, rgb

BRASS, INK, WALNUT, OAK_TONE = "d8a560", "272f2c", "835336", "c3895e"


def pendant(d, x, z, low=2.63, radius=.32, roof=4.84, enamel="2b584e"):
    """Spun enamel shade, knurled collar and recessed opal lens."""
    with d.at(pos=(x,low,z)):
        stem = radius*1.07
        d.rod((0,stem,0), (0,roof-low,0), .009, INK, count=5)
        d.turn(ZERO, [(.08,roof-low-.06),(.095,roof-low-.055),(.095,roof-low)], INK, STEEL, 10)
        d.turn(ZERO, [(.056,stem-.05),(.052,stem+.057),(.034,stem+.063)], BRASS, STEEL, 12)
        shade = [(r*radius,h*radius) for r,h in ((1,.07),(1,.14),(.92,.23),(.75,.60),(.48,.87),(.19,1))]
        d.turn(ZERO, shade, enamel, ENAMEL, 20)
        d.turn(ZERO, [(radius*.96,.043*radius),(radius,.075*radius)], BRASS, STEEL, 20)
        d.turn(ZERO, [(radius*.64,-.02),(radius*.91,.05*radius)], "ffedbf", LENS, 20)
        d.lamp((0,-.08,0), 3.4, .93, "ffce92")


def bistro(d, x, z, h=.74, radius=.54):
    with d.at(pos=(x,0,z)):
        d.turn(ZERO, [(.27,.01),(.27,.033),(.235,.048),(.082,.068),(.061,.099),
                      (.05,h-.15),(.067,h-.10),(.20,h-.067)], INK, STEEL, 16)
        d.turn(ZERO, [(.067,.087),(.064,.116)], BRASS, STEEL, 12)
        d.turn(ZERO, [(radius*.88,h-.072),(radius*.991,h-.055),(radius*.993,h-.036)], WALNUT, OAK, 22)
        d.turn(ZERO, [(radius-.006,h-.039),(radius,h-.032),(radius,h-.009),(radius-.007,h)],
               "e8d5b5", STONE, 28)


def chair(d, x, z, focus, accent="935036"):
    """Curved timber back with splayed oak legs, brass ferrules and a fabric pad."""
    with d.at(pos=(x,0,z), yaw=degrees(atan2(focus[0]-x, focus[1]-z))):
        for a in (-1,1):
            for b in (-1,1):
                foot = vec((a*.209,.02,b*.19))
                shoulder = vec((a*.166,.427,b*.147))
                d.rod(foot, shoulder, .019, WALNUT, OAK, 6, .03)
                d.rod((foot[0],.004,foot[2]), foot+Y*.022, .020, BRASS, STEEL, 6)
            d.rod((a*.161,.37,-.156), (a*.182,.835,-.184), .020, WALNUT, OAK, 7)
        d.curved((0,.414,0), (.453,.054,.416), .102, WALNUT, OAK, 3, .009)
        d.curved((0,.465,.008), (.438,.071,.401), .098, accent, CLOTH, 3, .017)
        pts = [(i*.060,.771,-.244+i*i*.0055) for i in range(-4,5)]
        for a,b in zip(pts, pts[1:]):
            a, b = vec(a), vec(b)
            with d.at(pos=(a+b)/2, yaw=-degrees(atan2(b[2]-a[2], b[0]-a[0])), pitch=-5):
                d.box(ZERO, (np.linalg.norm(a-b)+.002,.172,.030), OAK_TONE, OAK)
                d.box((0,0,.021), (np.linalg.norm(a-b)+.001,.125,.024), accent, CLOTH)


def planter(d, x, y, z, h, glaze="b76240"):
    """Pressed ceramic and a cluster of curved leaves. Blade folds catch the window light."""
    with d.at(pos=(x,y,z)):
        d.turn(ZERO, [(r*h,t*h) for r,t in ((.111,0),(.125,.012),(.145,.251),(.155,.261),(.155,.286),
                                           (.145,.294),(.137,.283),(.134,.260))], glaze, GLAZE, 14)
        d.turn(ZERO, [(.13*h,.258*h),(.13*h,.27*h)], "3b2d1d", STONE, 12)
        stem_count = 18 if h > .5 else 10
        for k in range(stem_count):
            yaw = k*137.508+d.rng.uniform(-8,8)
            extent = h*d.rng.uniform(.28,.42)*(1-.52*k/stem_count)
            height = h*(.37+.62*k/stem_count)
            length = d.rng.uniform(.58,.83)
            palette = ("417d58","65934c","93ad55","8c9d4c","689d5f","35734c","a2bb5a")
            color = rgb(d.rng.choice(palette))
            with d.at(yaw=yaw):
                root = vec((.03*h,.26*h,0))
                base = vec((extent*(1-length),max(.29*h,height-h*.39),0))
                d.rod(root, base, h*.006, "799044", count=4, caps=False)
                sections=[]
                for i in range(5):
                    t = i/4
                    width = h*.086*max(.02,sin(t*pi)**.67)
                    spine = base + (vec((extent,height,0))-base)*t + Y*h*.114*sin(pi*t)
                    sections.append((spine+width*Z, spine+Y*width*.36, spine-width*Z))
                for i in range(4):
                    a, b = sections[i],sections[i+1]
                    for j in (0,1):
                        corners = (a[j],a[j+1],b[j+1],b[j])
                        tint = color*(1.08 if j==0 else .87)
                        d.face(corners, tint, PAINT)
                        a1, a2, _, a4 = corners
                        normal = np.cross(a2-a1,a4-a1)
                        offset = normal * (.00045/max(np.linalg.norm(normal), 1e-9))
                        d.face(vec(corners[::-1])-offset, tint*.88, PAINT)


def stack(d, x, y, z, n=4, color="f8ebcf"):
    """Nested cups visible at the pass."""
    for i in range(n):
        h = y+i*.042
        d.turn((x,h,z), ((.036,0),(.048,.057),(.047,.067),(.041,.069),(.04,.053)), color, GLAZE, 8)


def framed(d, pos, w, h, plate, yaw=0, edge=WALNUT):
    with d.at(pos=pos, yaw=yaw):
        d.box((0,0,.015), (w+.12,h+.12,.084), edge, OAK)
        d.box((0,0,-.03), (w+.04,h+.04,.012), "f5ebd2", PAINT)
        d.sign((0,0,-.038), w,h,plate, finish=PRINT, mapped=True)


def existing_carts(d,overhead=True):
    # Only for checking sightlines and baking the contacts of the original fixed stations.
    # These groups are excluded from the FBX. All live carts, tools and scripts stay in Unity.
    for x,z in ((-5.35,-3.35),(-2.95,-18)):
        with d.at("Proxy Existing response carts", (x,0,z)):
            d.box((0,.85,0), (2.62,.09,2.05), "e0eff0", ENAMEL)
            d.box((0,.55,0), (2.51,.49,1.99), "2e6669", PAINT)
            d.box((0,.26,0), (2.50,.065,1.96), "b1bbba", STEEL)
            for i in (-1,1):
                for j in (-1,1):
                    d.rod((1.09*i,.098,.82*j),(1.09*i,.815,.82*j),.035,"aab9bb", STEEL)
                    d.rod((1.09*i-.03,.11,.82*j),(1.09*i+.03,.11,.82*j),.10,INK)
    if overhead:
        with d.at("Proxy Equipment sign", (-5.35,2.96,-3.27)):
            d.box(ZERO, (3.22,.64,.10), "21343e", ENAMEL)
            for x in (-1.21,1.21):
                d.rod((x,.29,0),(x,1.92,0),.015,INK)
    with d.at("Proxy Existing return portal"):
        d.box((8.04,1.3,-5), (1.8,2.6,.16), "347579", ENAMEL)


def pram(d, fabric="44695e"):
    """The supplied supine character rests on the flat linen pad, head toward pram-local +Z.
    Top centre and yaw match the two constants in VenueSeats.cs. Clear opening is .45 x .89 m.
    """
    steel, tire, leather = "b2a289", "282924", "a2603e"
    with d.at("Parked bassinet and brake", (-8.66,0,-19.04), yaw=8):
        for side in (-1,1):
            x = side*.273
            for end in (-1,1):
                z, r = (.366,.157) if end==1 else (-.367,.128)
                d.rod((x-.036,r,z),(x+.036,r,z),r,tire,ENAMEL,16)
                d.rod((x-.039,r,z),(x+.039,r,z),r*.73,steel,STEEL,16)
                d.rod((x-.042,r,z),(x+.042,r,z),r*.49,INK,ENAMEL,12)
                d.rod((x-.047,r,z),(x+.047,r,z),r*.255,BRASS,STEEL,12)
                d.rod((x*.8,r,z),(x*.8,.667,-.29*end),.018,steel,STEEL,7)
                d.rod((x*.77,.627,z),(x*.77,.654,-z),.017,INK,STEEL,7)
            d.rod((x*.88,.459,-.079),(x*.88,1.039,-.536),.018,steel,STEEL,7)
            d.rod((x*.88,.969,-.481),(x*.88,1.079,-.562),.022,leather,CLOTH,7)
            d.rod((x*.72,.422,-.039),(x*.969,.422,-.039),.061,INK,ENAMEL,14)
            d.rod((x*.968,.422,-.039),(x*1.01,.422,-.039),.035,BRASS,STEEL,12)
        d.rod((-.257,1.072,-.56),(.257,1.072,-.56),.026,leather,CLOTH,10)
        for z,r in ((.366,.157),(-.367,.128)):
            d.rod((-.29,r,z),(.29,r,z),.015,steel,STEEL,7)
        d.box((0,.137,-.402),(.112,.038,.075),"ae482f",ENAMEL)
        d.curved((0,.252,.004),(.398,.102,.52),.066,INK,CLOTH,3,.009)
        d.curved((0,.629,0),(.497,.122,.932),.099,INK,ENAMEL,5,.03)
        d.curved((0,.681,0),(.546,.036,.992),.073,leather,CLOTH,5,.008)
        d.curved((0,.715,0),(.461,.058,.899),.037,"ead6ad",CLOTH,4,.009)
        for side in (-1,1):
            d.curved((.25*side,.758,0),(.051,.162,.973),.021,fabric,CLOTH,3,.013)
            d.curved((0,.758,.468*side),(.486,.162,.047),.018,fabric,CLOTH,3,.012)
            d.rod((.248*side,.842,-.463),(.248*side,.842,.465),.008,leather,OAK,6)
            d.rod((-.248,.842,.466*side),(.248,.842,.466*side),.008,leather,OAK,6)
        # A short half-open hood, leaving the face visible from both aisles.
        def hoop(a, x):
            return vec((x,.828+.334*sin(a),.177+.31*cos(a)))
        for i in range(9):
            a, b = i*pi/18, (i+1)*pi/18
            pts = (hoop(a,-.25),hoop(a,.25),hoop(b,.25),hoop(b,-.25))
            d.face(pts, fabric, CLOTH)
            d.face(vec(pts[::-1])-vec((0,.002,.002)), "ead7ba", CLOTH)
            for side in (-1,1):
                x=.25*side
                d.rod(hoop(a,x),hoop(b,x),.009,leather,ENAMEL,6)
                flap = ((x,.828,.226),hoop(a,x),hoop(b,x))
                exterior = vec(flap if side < 0 else flap[::-1])
                d.face(exterior,fabric,CLOTH)
                d.face(exterior[::-1]-side*X*.002,"e0c499",CLOTH)
        for side in (-1,1):
            x=.25*side
            d.rod((x,.828,.226),hoop(pi/2,x),.011,leather,OAK,7)
            d.rod((x,.828,.226),(x+side*.033,.828,.226),.032,BRASS,STEEL,10)
        for a in (pi/6,pi/3,pi/2):
            d.rod(hoop(a,-.25),hoop(a,.25),.008,leather,ENAMEL,7)


def booth(d,x,z,length,tone,back=1):
    """Upholstered seat facing away from the outer wall. Top surface at .49 m."""
    with d.at(pos=(x,0,z),yaw=180 if back<0 else 0):
        d.curved((0,.076,0),(.576,.152,length-.064),.086,INK,STEEL,3,.013)
        d.curved((0,.273,0),(.654,.28,length),.072,WALNUT,OAK,3,.016)
        d.curved((.012,.417,0),(.655,.146,length),.07,tone,CLOTH,4,.031)
        d.curved((.254,.764,0),(.168,.706,length),.058,WALNUT,OAK,4,.025)
        n = round(length/.227)
        for index in range(n):
            dz = ((index+.5)/n-.5)*length
            d.curved((.174,.795,dz),(.127,.604,length/n-.006),.045,tone,CLOTH,2,.026)
        d.rod((.191,1.098,-length*.468),(.191,1.098,length*.468),.012,BRASS,STEEL,6)


def mug(d, x, y, z, tone="ede0c9"):
    with d.at(pos=(x,y,z)):
        d.turn(ZERO, [(.044,0),(.050,.014),(.053,.093),(.047,.096),(.046,.077)],tone,GLAZE,12)
        d.turn(ZERO, [(.045,.076),(.045,.080)],"6e422c",GLAZE,12)
        for i in range(6):
            a = pi*i/6
            b = pi*(i+1)/6
            d.rod((.049+.029*sin(a),.052+.030*cos(a),0),(.049+.029*sin(b),.052+.030*cos(b),0),
                  .006,tone,GLAZE,5,caps=False)


def saucers(d,x,y,z,count=4):
    for i in range(count):
        d.turn((x,y+.016*i,z),((.073,0),(.10,.019),(.098,.024),(.069,.012)),"f2e5cc",GLAZE,12)


def tea_towels(d,x,y,z):
    for i in range(3):
        with d.at(pos=(x,y+.027*i+.013,z),yaw=-6+i*6):
            d.curved(ZERO,(.264,.026,.178),.013,"ebdabe",CLOTH,count=2,bevel=.006)
            for xx in (-.103,-.089):
                d.box((xx,.014,0),(.008,.003,.18),"97513a",CLOTH,faces="u")
                d.box((xx,0,.089),(.008,.026,.002),"97513a",CLOTH,faces="n")
