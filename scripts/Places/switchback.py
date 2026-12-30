"""Switchback Coffee. All coordinates correspond to Cafe_Anaphylaxis.unity in the recovered project."""
from math import sin, cos, pi
from geometry import (Design, ZERO, X, Y, Z, OAK, STONE, CLOTH, STEEL, GLAZE, ENAMEL, PAINT,
                      PRINT, LENS, PLANK, TILE, FRONT, EAST, SOUTH, WEST, vec, rgb)
from fixtures import (BRASS, INK, WALNUT, OAK_TONE, planter, pendant, bistro, chair, framed, stack, existing_carts)
from fixtures import booth, mug, pram, saucers, tea_towels
from switchback_print import GREEN, RED, CREAM, plates
from avenue import east_windows

PARCHMENT = "eedbbb"
JADE = "477064"
HONEY = "c3925c"
MOSS = "537d64"
RUST = "ad593b"


def enclosure(d, plates):
    """One unbroken accessible floor. Shallow brass dividers identify the reading and bar zones."""
    with d.at("Terrazzo apron and oak floorboards"):
        d.box((0,-.117,-.54),(20.10,.234,18.98),"d5c8b1",STONE,faces="u",mapped=True,tex=1.7)
        d.box((0,-.117,-18.145),(15.32,.234,16.23),"bd926c",PLANK,faces="u",mapped=True)
        for side in (-1,1):
            d.box((side*8.855,-.117,-18.145),(2.39,.234,16.23),"a4a992",TILE,faces="u",mapped=True,tex=1.6)
            d.box((side*7.659,.0003,-18.145),(.037,.004,16.23),BRASS,STEEL,faces="u")
        for z in (-9.85,-9.74):
            d.box((0,.001,z),(19.95,.004,.035),BRASS,STEEL,faces="u")
        d.box((0,.002,-10.03),(20.0,.004,.13),WALNUT,OAK,faces="u")
        for x in (-6.7,6.7):
            d.box((x,.002,-.39),(.034,.004,18.62),"ada281",STEEL,faces="u")
    with d.at("Limewashed plaster and dado"):
        d.box((-9.984,2.442,-8.67),(.173,4.9,35.24),PARCHMENT,PAINT,faces="e",mapped=True,tex=1.65)
        d.box((-9.83,.59,-8.67),(.111,1.18,35.22),JADE,TILE,faces="e",mapped=True)
        d.box((-9.779,1.187,-8.67),(.181,.078,35.22),OAK_TONE,OAK,faces="eud")
        d.box((-9.75,.107,-8.67),(.098,.214,35.18),GREEN,ENAMEL,faces="eu")
        d.box((0,2.445,8.933),(20.2,4.91,.144),PARCHMENT,PAINT,faces="s",mapped=True)
        d.box((0,2.445,-26.31),(20.2,4.91,.15),PARCHMENT,PAINT,faces="n",mapped=True)
        for z in (-23.15,-10.19,-3.08,4.04):
            d.box((-9.757,2.41,z),(.21,4.82,.18),WALNUT,OAK,faces="ens")
            d.box((-9.643,2.41,z),(.022,4.73,.072),HONEY,OAK,faces="e")
        # Leave the original observation glass, equipment sign and return portal in place.
        for a in (-1,1):
            d.box((a*4.34,1.92,-26.12),(.075,2.22,.182),BRASS,STEEL,faces="nesw")
        d.box((0,2.99,-26.10),(8.78,.057,.19),WALNUT,OAK,faces="nd")
    east_windows(d, JADE, (plates["district"],plates["shops"],plates["exchange"]))
    with d.at("Reading room wayfinding", (-1.58,3.32,-10.65)):
        d.curved(ZERO,(3.71,.601,.146),.052,BRASS,STEEL,count=2,bevel=.024)
        d.sign((0,0,-.078),3.59,.51,plates["read"])
        d.sign((0,0,.078),3.59,.51,plates["read"],SOUTH)
        for x in (-1.33,1.33):
            d.rod((x,.302,0),(x,1.53,0),.013,INK,STEEL,6)
    with d.at("Portal edge lighting"):
        for x in (7.177,8.903):
            d.box((x,1.31,-5),( .068,2.62,.232),"214841",STEEL)
            d.box((x,1.31,-5.121),(.033,2.53,.01),"91f3dc",LENS,faces="s")
        d.box((8.04,2.627,-5),(1.81,.082,.24),"214841",STEEL)
        d.box((8.04,2.626,-5.121),(1.765,.033,.01),"91f3dc",LENS,faces="s")
    existing_carts(d)


def ceiling(d):
    with d.at("Acoustic ceiling"):
        d.box((0,4.912,-8.68),(20.11,.175,35.37),"ebdac0",PAINT,faces="d",mapped=True,tex=2.9)
        for i, z in enumerate((-23.35,-17.12,-10.22,-3.18,3.46,8.44)):
            d.box((0,4.626,z),(19.89,.325,.214),WALNUT,OAK,faces="dns")
            d.box((0,4.452,z),(19.89,.028,.126),HONEY,OAK,faces="d")
        # Wood baffles are hung at staggered heights, tracing a switchback through the two rooms.
        for j in range(16):
            x = (j-7.5)*.356
            h = 4.21+.16*cos(j*.7)
            timber = ("8b5736","b57a48","c98c59","9a623c")[j%4]
            d.box((x,h,-17.47+1.47*sin(j*.38)),(.127,.215,12.13),timber,OAK,faces="wends")
            d.box((x-1.73,h+.03,-.96+.94*sin(j*.38)),(.127,.205,15.17),timber,OAK,faces="wends")
        for z in (-21.75,-17.48,-13.26,-6.21,-1.25,4.36):
            shift = 0 if z < -9 else -1.73
            d.box((shift,4.396,z),(5.71,.123,.097),INK,STEEL,faces="dswn")
            for side in (-1,1):
                x = shift+side*2.18
                d.rod((x,4.44,z),(x,4.82,z),.012,INK,STEEL,5)
        for x in (-8.03, 8.08):
            d.box((x,4.74,-8.57),(.085,.152,34.93),INK,STEEL,faces="ewd")
            for i in range(12):
                z = -24.55+i*2.83
                d.rod((x,4.67,z),(x,4.448,z),.071,INK,STEEL,8)
                d.rod((x,4.458,z),(x,4.441,z),.061,"ffedae",LENS,8)
        for z in (-22.1,-15.8,-9,-2.2,4.6):
            for x in (-5.9,5.7):
                d.lamp((x,4.25,z),5.8,.54,"ffe2b7")
        for z in (-15.1,-20.6,-3.5,3.6):
            x = 0 if z < -9 else -1.73
            d.box((x,4.046,z),(4.64,.091,.091),INK,STEEL,faces="dswn")
            d.box((x,3.995,z),(4.58,.02,.06),"ffeac4",LENS,faces="d")
            d.lamp((x,3.91,z),5.4,.69,"ffe3ba")
    with d.at("Spun brass pendants"):
        for x,z,height,radius in ((-7.86,-21.13,2.39,.34),(3.18,-16.68,2.52,.4),(.02,-18,2.82,.33),
                                  (8.81,-19.65,2.25,.245),(8.81,-13.4,2.25,.245),
                                  (7.7,4.45,2.38,.33),(7.7,-1.35,2.42,.33),(-1,2.95,2.55,.39)):
            pendant(d,x,z,height,radius, enamel=GREEN if x<5 else "985536")
        for i in range(4):
            pendant(d,-8.36+i*1.95,5.22,2.40,.225, enamel="c0985f")


def library(d, art):
    palette=("d69855","ae5337","cbbe99","4a6155","779186","284743","966f4d")
    with d.at("Lending library"):
        for z0 in (-12.65,-20.65):
            d.box((-9.765,1.053,z0),(.128,2.106,2.46),"405749",PAINT,faces="e")
            for sign in (-1,1):
                d.box((-9.52,1.046,z0+sign*1.17),(.481,2.092,.076),WALNUT,OAK)
            for level in range(6):
                y=.164+level*.377
                d.box((-9.52,y,z0),(.475,.058,2.41),OAK_TONE,OAK)
                if level==5:
                    break
                current = z0-1.105
                gap = d.rng.randrange(3,9)
                for k in range(22):
                    if k==gap:
                        current += .185
                    t = d.rng.uniform(.061,.112)
                    if current+t > z0+1.108:
                        break
                    height = d.rng.uniform(.193,.321)
                    book_x = d.rng.uniform(-9.48,-9.413)
                    color = d.rng.choice(palette)
                    d.box((book_x,y+.03+height/2,current+t/2),(.24,height,t-.005),color,CLOTH,faces="euns")
                    if k%2==0:
                        d.box((book_x+.123,y+.051+height*.58,current+t/2),(.005,.012,t*.77),CREAM,faces="e")
                    current += t
            d.box((-9.522,.09,z0),(.433,.18,2.34),GREEN,PAINT,faces="ens")
            planter(d,-9.49,2.078,z0+.73,.55,"c38055")
            d.box((-9.374,2.305,z0-.65),(.064,.451,.301),CREAM,PAINT)
            d.sign((-9.341,2.305,z0-.65),.298,.446,art["journal"],EAST,finish=PRINT)
        framed(d,(-9.797,2.609,-16.94),1.59,2.33,art["reading"],yaw=-90)
        framed(d,(-9.804,2.61,-6.57),4.65,2.03,art["topography"],yaw=-90)
        framed(d,(-9.807,2.53,.50),1.54,2.31,art["journal"],yaw=-90)
        for z in (-24.47,-17.07,-6.61, .52):
            d.lamp((-8.78,3.32,z),2.95,.60,"ffdc99")
        for z in (-22.69,-19.03,-15.31,-10.83,-3.52,3.02):
            d.box((-9.705,2.36,z),(.158,.377,.157),BRASS,STEEL)
            d.ovoid((-9.576,2.408,z),(.122,.14,.122),"ffedae",LENS,10,5)
            d.lamp((-9.366,2.40,z),1.78,.74,"ffc785")


def reading_island(d, art):
    with d.at("Reading island and journals",(0,0,-18)):
        d.curved((0,.053,0),(.86,.107,2.16),.121,INK,STEEL)
        d.curved((0,.372,0),(.925,.565,2.235),.123,GREEN,GLAZE)
        for j in (-1,1):
            for i in range(16):
                d.box((.464*j,.37,-.958+i*.128),(.016,.46,.024),JADE,ENAMEL)
            d.box((.467*j,.368,0),(.015,.32,.32),BRASS,STEEL)
            d.sign((.481*j,.368,0),.3,.3,art["symbol"],EAST if j>0 else WEST)
        d.curved((0,.679,0),(1.03,.106,2.32),.144,OAK_TONE,OAK,bevel=.021)
        planter(d,0,.735,-.17,.97,"e9cba0")
        for i,k in enumerate(("journal","reading")):
            with d.at(pos=(0,.745+i*.037,.708-.09*i),yaw=12-19*i):
                d.box(ZERO,(.261,.034,.378),"dbbc85",PAINT)
                d.panel((0,.018,0), X*.26,Z*.376,"ffffff",PRINT,art[k])
        d.turn((0,.735,-.814),[(.065,0),(.106,.142),(.061,.238),(.052,.251)],"bd6143",GLAZE)


def seating(d,art):
    with d.at("Banquettes and reading tables"):
        # A woven runner marks the quiet table, flush with the surrounding oak walkway.
        with d.at(pos=(3.18,0,-16.78)):
            d.panel((0,.005,0),X*3.27,Z*2.88,"8c6650",CLOTH,mapped=True)
            for side in (-1,1):
                for j, width in ((0,.038),(1,.014)):
                    d.panel((side*(1.492+j*.064),.008,0),X*width,Z*(2.69+j*.06),"c69660",CLOTH)
                    d.panel((0,.008,side*(1.301+j*.066)),X*(3.107+j*.057),Z*width,"c69660",CLOTH)
                for k in range(17):
                    x=(k-8)*.167
                    d.panel((x,.009,side*1.19),X*.088,Z*.023,"d19a6f",CLOTH)
        for z in (-13.4,-19.65):
            d.curved((9.409,.245,z),(.544,.429,1.02),.094,WALNUT,OAK,bevel=.021)
            d.curved((9.405,.462,z),(.566,.133,1.029),.089,RUST,CLOTH,bevel=.037)
            for k in range(4):
                d.curved((9.639,.768,z-.38+.254*k),(.137,.61,.251),.055,"a85538",CLOTH,bevel=.036)
            bistro(d,8.77,z,.72,.423)
        for x,z,side in ((-7.86,-21.13,1),(3.18,-16.68,-1)):
            bistro(d,x,z,.74,.542)
            chair(d,x-.84*side,z+.30,(x,z),MOSS)
            chair(d,x+.56*side,z-.85,(x,z),RUST)
            with d.at(pos=(x+.155,.741,z),yaw=side*11):
                d.box((0,.011,0),(.371,.022,.212),"764735",OAK)
                d.box((0,.024,0),(.358,.016,.201),"eee1bc",PAINT)
                d.panel((0,.033,0),X*.357,Z*.20,"ffffff",PRINT,art["book"])
                d.box((0,.026,-.106),(.013,.006,.054),"b74f32",CLOTH)
    with d.at("Espresso seating"):
        bistro(d,-1,2.95,.76,.659)
        chair(d,-1.98,3.08,(-1,2.95),RUST)
        chair(d,-.05,3.13,(-1,2.95),RUST)
        for z in (4.45,-1.35):
            bistro(d,7.7,z,.76,.578)
            for sign in (-1,1):
                chair(d,6.92,z+sign*.48,(7.7,z),JADE)
            planter(d,7.92,.76,z+.16,.248,"b46139")
        planter(d,8.45,0,7.1,1.63)
        planter(d,-9,0,1.3,1.20,"c5844d")
    with d.at("Upholstered west lounge"):
        booth(d,-9.29,-6.02,3.73,"ac5a3a",back=-1)
        for z in (-6.95,-5.09):
            bistro(d,-8.49,z,.736,.405)
            mug(d,-8.52,.736,z+.137)
            d.box((-8.411,.752,z-.124),(.204,.032,.232),CREAM,PAINT)
            d.panel((-8.411,.769,z-.124),X*.203,Z*.232,"ffffff",PRINT,art["journal" if z<-6 else "reading"])
            pendant(d,-8.49,z,2.44,.224,enamel=HONEY)
        planter(d,-9.10,0,-23.49,1.93,"bb764d")
    with d.at("Window booths"):
        for z in (-16.53,-22.62):
            booth(d,9.38,z,2.03,"8a543a")
            bistro(d,8.56,z,.736,.397)
            saucers(d,8.53,.736,z+.112,1)
            mug(d,8.53,.749,z+.112)
            planter(d,8.692,.736,z-.158,.213,"465746")
        planter(d,9.085,0,-10.32,2.19,"e4c293")
        planter(d,9.244,0,-9.71,.917,JADE)
    pram(d)


def espresso_machine(d, pos, art, yaw=0, compact=False):
    """Dual-group espresso machine with steam wands, gauges, lever handles and a heated cup rail."""
    with d.at(pos=pos, yaw=yaw):
        if compact:
            d.r *= .85
        d.curved((0,.041,0),(.96,.082,.63),.057,INK,STEEL,bevel=.011)
        d.curved((0,.09,.15),(.931,.032,.32),.045,"a8aeaa",STEEL)
        for i in range(12):
            d.box((0,.108,.044+i*.021),(.84,.006,.01),"4a4e4d",STEEL,faces="u")
        d.curved((0,.281,-.153),(.922,.421,.30),.049,"d7d0b8",STEEL,bevel=.023)
        d.curved((0,.435,-.003),(.955,.199,.55),.061,"d6d0bd",STEEL,bevel=.018)
        d.curved((0,.523,-.008),(.959,.037,.557),.059,BRASS,STEEL)
        for side in (-1,1):
            x = side*.191
            d.turn((x,.261,.149),[(.059,0),(.063,.025),(.072,.039),(.074,.083)],"b8b8ae",STEEL,12)
            d.rod((x,.29,.194),(x+side*.102,.292,.338),.024,INK,STEEL,7,.028)
            d.rod((side*.356,.346,.155),(side*.39,.13,.213),.011,"d5cfbd",STEEL,6)
            d.rod((side*.371,.422,.268),(side*.371,.422,.321),.043,INK,STEEL,10)
            d.box((side*.392,.229,-.307),(.018,.258,.015),BRASS,STEEL)
            for k in range(3):
                xbutton = x-.062+k*.062
                d.box((xbutton,.42,.275),(.046,.047,.019),INK,ENAMEL)
                d.box((xbutton,.42,.286),(.020,.017,.007),"d3ffe1",LENS)
        d.box((0,.262,-.306),(.241,.225,.022),GREEN,GLAZE)
        d.sign((0,.262,-.319),.225,.206,art["symbol"])
        d.rod((0,.42,.266),(0,.42,.288),.061,INK,STEEL,14)
        d.rod((0,.42,.287),(0,.42,.295),.051,CREAM,ENAMEL,14)
        d.rod((0,.42,.298),(.022,.447,.298),.003,RED,ENAMEL,5)
        for z in (-.23,.22):
            d.rod((-.418,.608,z),(.418,.608,z),.011,BRASS,STEEL,6)
            for x in (-.394,.394):
                d.rod((x,.535,z),(x,.608,z),.012,BRASS,STEEL,6)
        for i in range(5):
            stack(d,-.304+i*.146,.542,-.063,2)
        # Burr grinder at the staff end.
        with d.at(pos=(.69,0,0)):
            d.curved((0,.034,0),(.272,.063,.331),.046,INK,STEEL,2)
            d.curved((0,.225,-.051),(.245,.357,.199),.057,JADE,ENAMEL,3)
            d.turn(ZERO,[(.113,.393),(.113,.436),(.092,.461)],BRASS,STEEL,10)
            d.turn(ZERO,[(.068,.456),(.111,.528),(.111,.668)],"593b2b",GLAZE,12)
            d.turn(ZERO,[(.114,.668),(.114,.684),(.092,.701)],INK,ENAMEL,12)
            d.rod((0,.338,.055),(0,.275,.135),.035,"c5c1b6",STEEL,8)


def pastries(d, x, y, z):
    with d.at(pos=(x,y,z)):
        d.curved((0,.151,0),(1.91,.038,.445),.029,BRASS,STEEL,3)
        d.curved((0,.178,0),(1.84,.020,.399),.024,"eee0bb",ENAMEL,2)
        for i in range(3):
            xx = i*.201-.782
            d.turn((xx,.187,.03),[(.054,0),(.071,.077)],"a36839",CLOTH,11)
            d.ovoid((xx,.273,.03),(.081,.059,.078),"e3a14f",PAINT,9,4)
            for n in range(4):
                d.ovoid((xx+.043*sin(n*1.57),.321,.03+.032*cos(n*1.57)),(.011,.009,.013),"633823",GLAZE,5,2)
        for xx in (-.154,.084):
            d.ovoid((xx,.247,-.008),(.109,.071,.097),"ca7e39",PAINT,10,4)
            def swirl(t):
                return (xx+.0064*t*sin(t),.318-.00024*t*t,-.008+.0064*t*cos(t))
            for s in range(26):
                d.rod(swirl(s*.45),swirl((s+1)*.45),.0095,"f7d698",GLAZE,5,caps=False)
        for xx in (.39,.681):
            for t in range(-3,4):
                d.ovoid((xx+t*.032,.228+.008*(3-abs(t)),t*t*.009-.038),(.041,.07-.01*abs(t),.073-.009*abs(t)),
                        "d89238" if t%2 else "ebac52",PAINT,7,3)


def counter(d, art):
    with d.at("Switchback espresso bar"):
        d.box((-5.35,.06,5.65),(6.92,.12,.902),INK,STEEL)
        d.curved((-5.35,.565,5.65),(7.068,.947,1.022),.126,"30594d",GLAZE,bevel=.014)
        d.box((-5.35,.591,5.129),(6.80,.866,.054),"55816a",TILE,faces="s",mapped=True,tex=.61)
        for k in range(44):
            x = -8.641+k*.153
            d.box((x,.577,5.087),(.019,.84,.038),"c1945b",STEEL,faces="sew")
        d.box((-5.35,.147,5.1),(6.91,.031,.081),BRASS,STEEL)
        d.curved((-5.35,1.087,5.63),(7.23,.126,1.14),.139,"e2d0b6",STONE,bevel=.015)
        d.box((-5.35,1.021,5.097),(6.88,.021,.019),"ffe5a9",LENS,faces="sd")
        for x, label in ((-7.98,"order"),(-4.12,"pick")):
            d.box((x,.841,5.034),(1.21,.272,.044),BRASS,STEEL)
            d.sign((x,.841,5.006),1.168,.232,art[label])
            d.lamp((x,.965,4.83),1.62,.33)
        espresso_machine(d,(-6.1,1.15,5.66),art)
        planter(d,-2.35,1.15,5.66,.40,"bd744e")
        for k in range(4):
            stack(d,-3.61+.159*k,1.15,5.59,k%2+3)
        tea_towels(d,-5.049,1.15,5.84)
        saucers(d,-7.313,1.15,5.75,5)
        # Customer-facing card reader and the staff till, both clear of the pickup mark at x = -4.12.
        d.curved((-8.01,1.19,5.578),(.47,.076,.31),.043,INK,STEEL)
        d.box((-8.01,1.32,5.593),(.046,.235,.048),BRASS,STEEL)
        with d.at(pos=(-8.01,1.454,5.622),pitch=-13):
            d.box(ZERO,(.43,.283,.046),INK,ENAMEL)
            d.box((0,0,.021),(.397,.245,.01),"4d695c",GLAZE)
            d.sign((0,0,-.024),.253,.231,art["symbol"])
        with d.at(pos=(-7.67,1.218,5.264),pitch=57):
            d.box(ZERO,(.151,.227,.055),"26302d",ENAMEL)
            d.box((0,.041,-.031),(.114,.104,.013),"95bbad",GLAZE)
        for i in range(4):
            x = -3.309+i*.23
            d.curved((x,1.302,5.93),(.181,.304,.091),.013,GREEN,PAINT,2,.007)
            d.sign((x,1.298,5.883),.144,.08,art["roast"],finish=PRINT)
            d.box((x,1.436,5.887),(.18,.025,.022),BRASS,ENAMEL)


def roasting_wall(d, art):
    with d.at("Bar back and illustrated ridge"):
        d.box((-4.72,2.395,8.759),(10.11,4.79,.147),"385f4f",TILE,faces="se",mapped="s",tex=.83)
        d.box((-5.032,3.426,8.61),(6.69,1.624,.16),BRASS,STEEL)
        d.sign((-5.032,3.426,8.522),6.596,1.558,art["coffee"])
        d.box((-.807,1.78,8.609),(1.707,1.498,.101),WALNUT,OAK)
        d.sign((-.807,1.78,8.549),1.648,1.42,art["menu"])
        for x in (-8.42,-5.19,-1.71):
            d.lamp((x,3.23,7.857),3.29,.91,"ffce8e")
        # Two recessed stock shelves on the existing back-prep wall. The staff aisle stays clear.
        for n in range(2):
            y = 1.65+n*.516
            d.box((-5.83,y,8.481),(5.394,.081,.394),WALNUT,OAK)
            d.box((-5.83,y+.014,8.283),(5.42,.021,.013),BRASS,STEEL)
            d.box((-5.83,y-.043,8.327),(5.31,.013,.021),"ffe2aa",LENS,faces="sd")
            for group in range(4):
                x0 = -8.07+group*1.339
                for j in range(3):
                    x=x0+j*.249
                    if (group+n)%2==0:
                        d.turn((x,y+.043,8.476),[(.071,0),(.097,.037),(.093,.201),(.075,.218)],"af714c",GLAZE,10)
                        d.turn((x,y+.26,8.476),[(.085,0),(.085,.026),(.068,.044)],BRASS,STEEL,10)
                        d.sign((x,y+.152,8.376),.106,.054,art["roast"],finish=PRINT)
                    else:
                        stack(d,x,y+.042,8.472,4)
        for i in range(10):
            d.box((.526+i*.174,2.392,8.704),(.081,4.784,.214),HONEY,OAK,faces="ews")
        framed(d,(5.662,2.49,8.744),5.82,2.83,art["panorama"],edge="855b34")
        for x in (3.11,5.516,7.911):
            d.lamp((x,3.57,7.92),3.36,.89,"ffdfa6")


def bakery(d,art):
    with d.at("Bakery counter and pastry shelves"):
        d.curved((5.95,.471,-25.29),(5.079,.932,1.136),.096,WALNUT,OAK)
        d.box((5.95,.512,-24.709),(4.93,.78,.032),JADE,TILE,faces="n",mapped=True)
        d.curved((5.95,1.00,-25.26),(5.18,.12,1.23),.124,"e8d6bc",STONE,bevel=.017)
        d.box((6.374,3.171,-26.102),(3.975,.737,.122),BRASS,STEEL)
        d.sign((6.374,3.171,-26.036),3.897,.648,art["bakery"],SOUTH)
        framed(d,(8.946,2.343,-26.053),1.039,1.30,art["bakes"],yaw=180)
        for x in (4.79,7.16):
            d.lamp((x,2.68,-25.415),3.29,.63,"ffe8ba")
            pendant(d,x,-25.0,2.143,.218,enamel="af7543")
        espresso_machine(d,(7.41,1.06,-25.27),art,180,True)
        tea_towels(d,6.124,1.06,-25.081)
        saucers(d,6.446,1.06,-25.16,6)
        stack(d,6.263,1.06,-25.52,5,GREEN)
        stack(d,6.421,1.06,-25.52,5,GREEN)
        for x in (3.812,5.791):
            d.box((x,1.231,-25.278),(.043,.331,.308),BRASS,STEEL)
        planter(d,8.213,1.06,-25.117,.45,"bf865a")
        pastries(d,4.802,1.24,-25.278)
        for x in (3.76,5.844):
            for z in (-25.566,-24.848):
                d.box((x,1.379,z),(.039,.651,.038),BRASS,STEEL)
        for z in (-25.566,-24.848):
            d.box((4.802,1.707,z),(2.12,.041,.046),BRASS,STEEL)
            d.box((4.802,1.662,z),(1.958,.018,.014),"ffefc6",LENS,faces="dn")
        for x in (5.854,3.747):
            d.box((x,1.707,-25.208),(.036,.041,.715),BRASS,STEEL)
    with d.at("Glass pastry case"):
        d.panel((4.802,1.386,-24.846),-X*2.052,Y*.659,"ffffff")
        d.panel((4.802,1.70,-25.2),X*2.081,Z*.708,"ffffff")
        for x in (3.763,5.843):
            d.panel((x,1.382,-25.206),Z*.708,Y*.632,"ffffff")


def create():
    d=Design("Switchback",180)
    press = plates()
    art = press.plates
    enclosure(d,art)
    ceiling(d)
    library(d,art)
    reading_island(d,art)
    seating(d,art)
    counter(d,art)
    roasting_wall(d,art)
    bakery(d,art)
    return d,press


VIEWS = {
    "Arrival": ((4.9,1.64,-23.95),(-.09,1.64,-3.95),92),
    "Library": ((-4.63,1.55,-23.3),(-9.03,1.61,-17.44),84),
    "Coffee": ((-.20,1.654,.38),(-4.01,1.857,6.68),88),
    "Espresso": ((-4.18,1.64,3.59),(-6.21,1.51,5.91),73),
    "Bakery": ((6.29,1.631,-22.93),(6.026,1.96,-25.68),94),
    "Windows": ((4.60,1.644,1.185),(9.29,1.77,3.735),90),
    "Island": ((2.26,1.45,-20.31),(-.32,1.01,-17.36),81),
    "Pram": ((-7.22,1.56,-19.98),(-8.66,.762,-19.04),67),
    "Booth": ((-6.773,1.50,-8.692),(-9.064,1.34,-6.11),83),
}
