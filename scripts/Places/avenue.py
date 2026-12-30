"""A real parallax view through the east glazing. The original boundary remains solid."""
from math import sin, cos
from geometry import X, Y, Z, ZERO, OAK, STONE, CLOTH, PAINT, STEEL, LENS, GLAZE, TILE, PRINT, WEST, vec
from fixtures import INK, BRASS, OAK_TONE


def avenue(d, signs):
    with d.at("Avenue paving and kerbs"):
        d.box((19.7,-.19,-9), (21,.075,148), "696f72", STONE, faces="u")
        for x in (12.1, 23.34):
            d.box((x,-.113,-9),(4.6,.194,148),"d7ccbe",STONE,faces="weu")
        for x in (14.43,20.98):
            d.box((x,-.08,-9),(.18,.23,148),"d2d1ca",STONE,faces="weu")
        for z in range(-40,32,4):
            d.box((17.72,-.143,z),(.13,.012,2),"e5d9a3", PAINT, faces="u")
        for z in range(-30,16,3):
            d.box((12.2,-.012,z),(4.3,.008,.012),"908771",faces="u")
        for z in (-24,-6,12):
            d.rod((13.85,0,z),(13.85,3.9,z),.065,"4a5150", STEEL,8,.045)
            d.rod((13.85,3.9,z),(14.72,4.06,z),.045,"50514b", STEEL,6)
            d.curved((14.74,4.02,z),(.64,.116,.29),.125,"404a48",STEEL,count=2)
            d.box((14.77,3.962,z),(.49,.05,.18),"e9e8d7",LENS,faces="d")
    facades = ("dac9ac", "b97350", "e3d9c7", "789a94", "dfc2ac", "a55d48")
    fabric = ("426255", "da9950", "915536", "6c7665", "454b56")
    for j in range(-5,7):
        z = -8+j*8.25
        with d.at("Shopfronts beyond the windows", (25.5,0,z), yaw=90):
            tone, cloth = facades[(j+2)%len(facades)], fabric[(j+1)%len(fabric)]
            floors = (-j)%3
            height = 7.31 + floors*2.75
            d.box((0,height*.5,1.3),(8.23,height,2.6),tone,PAINT)
            d.box((0,height,-.04), (8.26,.37,.43),"d8cfba",STONE)
            d.box((0,3.76,-.04),(8.24,.24,.33),"eee2cd",STONE)
            for k in range(1+floors):
                for u in (-2.65, 0, 2.65):
                    y = 5.59+k*2.8
                    d.box((u,y,-.037),(1.69,2.16,.14),"294249",GLAZE,faces="s")
                    d.box((u,y-.46,-.114),(1.66,.99,.10),"51727a",GLAZE,faces="s")
                    d.box((u,y-1.08,-.10),(2.0,.167,.22),"d9c6ad",STONE)
                    d.box((u,y,-.18),(.10,2.22,.09),"f2e2c7",PAINT,faces="s")
            for u in (-2.75,-.92,.92,2.75):
                d.box((u,1.48,-.13),(1.78,2.52,.12),"355056",GLAZE,faces="s")
                d.box((u,1.87,-.20),(1.65,.74,.05),"48656b",GLAZE,faces="s")
            with d.at(pos=(0,2.96,-.64),pitch=-17):
                d.box(ZERO,(7.75,.119,1.12),cloth,CLOTH)
                for i in range(6):
                    d.box((-3.34+i*1.25,0,0),(.49,.13,1.128),"f7e5bc",CLOTH)
            if j in (-1, 0):
                d.sign((0,3.32,-.22), 2.78,.55,signs[j%2], finish=PRINT)
            d.box((.02,1.28,-.236),(1.266,2.56,.165),"424844",STEEL,faces="s")
            d.box((.02,1.51,-.331),(1.029,1.79,.041),"4a6469",GLAZE,faces="s")
            d.box((.41,1.02,-.388),(.063,.48,.062),BRASS,STEEL)
            for sign in (-1,1):
                d.box((sign*2.79,.254,-.85),(1.65,.506,.68),"997352",OAK)
                for k in range(3):
                    d.ovoid((sign*2.79-.487+k*.471,.603,-.84),(.453,.39,.319),
                            ("557147","738954","466642")[k], PAINT,6,3,False)
    if len(signs) > 2:
        with d.at("Parcel Exchange district van", (19.62, -.14, -14.6)):
            van(d, signs[2])
    for j,z in enumerate((-30,-20,-11,-1,8,17)):
        with d.at("Street trees and guards", (13.35,0,z)):
            d.box((0,.016,0), (1.22,.05,1.65), "54594f", STONE)
            for i in range(6):
                d.box((-.48+.19*i,.056,0), (.105,.033,1.58), "665742", OAK,faces="u")
            d.rod((0,0,0),(.09,2.48,-.2),.157,"755542",OAK,7,.09)
            for i in range(5):
                p = vec((1.02*cos(i*2.399), 3.12+.33*i, 1.13*sin(i*2.399)))
                d.rod((.06,1.59+.19*i,-.07), p,.075,"6f5239",OAK,5,.03)
                for _ in range(3):
                    color = d.rng.choice(("82a054","afb355","628247","9a9a4c","b6b967","7d9046"))
                    offset = vec((d.rng.uniform(-.85,.85),d.rng.uniform(-.27,.75),d.rng.uniform(-.85,.85)))
                    d.ovoid(p+offset,(1.16,.75,1.25),color,PAINT,7,4,False)


def east_windows(d, paint, signs, wood=OAK_TONE):
    with d.at("Steel storefront and window seats"):
        d.box((9.99,.396,-8.68),(.18,.798,35.28),paint,TILE,mapped="w",faces="wu")
        d.box((9.99,4.47,-8.68),(.18,.92,35.28),"e8dac2",PAINT,mapped="w",faces="wd")
        d.box((9.86,.83,-8.68),(.42,.088,35.28),wood,OAK,faces="wud")
        d.box((9.85,4.005,-8.68),(.36,.117,35.28),INK,STEEL,faces="wd")
        for z in (-25.38,8.02):
            d.box((9.99,2.4,z),(.2,4.75,1.76),"e8dbbd",PAINT,faces="wns")
        start, step = -24.54, 2.643
        for i in range(13):
            z = start+i*step
            d.box((9.93,2.41,z), (.179,3.22,.075), "304541", STEEL, faces="wns")
            d.box((9.829,2.41,z), (.031,3.22,.022), "78765c", STEEL, faces="w")
            if i%3==0:
                d.box((9.81,2.38,z),(.27,4.76,.23), "8b6143",OAK,faces="wns")
                d.box((9.661,2.38,z),(.03,4.76,.102), "b3875f",OAK,faces="w")
        for y,h in ((.91,.08),(3.26,.071),(3.95,.08)):
            d.box((9.916,y,-8.675),(.161,h,31.78), "273d37",STEEL,faces="wud")
    with d.at("Glass street frontage"):
        d.panel((9.98,2.42,-8.68),-Z*31.76,Y*3.12,"ffffff")
    avenue(d, signs)


def van(d, lettering):
    """A parked postal van. Shares the loading hall's fleet colours."""
    body, glass, tire = "e6b24d", "39585c", "242928"
    d.curved((0,.686,0),(1.91,.61,4.73),.188,"415157",STEEL,3,.05)
    d.curved((0,1.447,-.74),(1.967,1.91,3.18),.091,body,GLAZE,3,.05)
    d.curved((0,1.32,1.234),(1.93,1.57,1.169),.132,body,GLAZE,3,.064)
    d.curved((0,.98,1.936),(1.874,.574,.858),.114,body,GLAZE,3,.068)
    d.box((0,1.676,1.84),(1.677,.647,.044),glass,GLAZE)
    d.box((0,.836,2.379),(1.079,.24,.059),tire,STEEL)
    for side in (-1,1):
        x=.92*side
        d.box((side*.756,1.041,2.363),(.295,.18,.046),"f5edd5",GLAZE)
        d.box((side*.795,1.004,-2.356),(.185,.515,.041),"a83f24",GLAZE)
        d.box((side*.974,1.678,1.34),(.027,.655,.771),glass,GLAZE)
        d.box((side*.98,1.194,1.044),(.039,.049,.194),INK,STEEL)
        d.box((side*1.06,1.55,1.706),(.17,.21,.159),tire,GLAZE)
        d.box((side*.993,.875,-.75),(.026,.126,3.1),"385359",GLAZE)
        for z in (-1.52,1.622):
            d.rod((x-.137,.344,z),(x+.137,.344,z),.353,tire,CLOTH,14)
            d.rod((x-.142,.344,z),(x+.142,.344,z),.217,"a1a296",STEEL,12)
            d.rod((x-.155,.344,z),(x+.155,.344,z),.101,"485451",STEEL,10)
    d.sign((-.989,1.607,-.72),2.59,.598,lettering,WEST,finish=PRINT)
