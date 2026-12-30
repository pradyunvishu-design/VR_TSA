"""North Ridge winter trail, refuge and cableway."""
from math import sin,cos,pi,atan2,degrees,sqrt
from geometry import (Design, X,Y,Z,ZERO,OAK,STONE,CLOTH,STEEL,GLAZE,PAINT,ENAMEL,PRINT,SIGN,LENS,
                      PLANK,SNOW_TRAIL,FRONT,SOUTH,EAST,WEST,vec)
from fixtures import existing_carts, framed, mug
from ridge_print import plates,LEFT,RIGHT,BOTTOM,TOP,SPRUCE,ROSE,IVORY,GOLD,DEEP
from snowline import landscape, forests, SNOW,ICE,BARK,facet,talus,spruce
from refuge import refuge,thermos,lantern,LOG,TIMBER,PINE,IRON,TAR,OIL,GREY,WARM,CLOAK
from fabrication import bracket


def section_post(d,x,z,h=.918):
    with d.at(pos=(x,0,z)):
        d.turn(ZERO,((.094,-.132),(.098,.213),(.077,h),(.059,h+.041)),TIMBER,OAK,9,smooth=False)
        d.turn(ZERO,((.084,h-.217),(.083,h-.095)),ROSE,PAINT,9,smooth=False)
        d.turn(ZERO,((.083,h-.076),(.083,h-.042)),IVORY,PAINT,9,smooth=False)
        d.ovoid((0,h+.047,0),(.099,.047,.097),SNOW,PAINT,7,3)
        d.turn(ZERO,((.089,.699),(.091,.753)),IRON,STEEL,7)


def ropes(d):
    with d.at("Boundary cord and blazes"):
        for side in (-1,1):
            x=side*9.7
            stations=[8.35,4.336,.574,-3.435,-7.116]+[-10.9-i*3.77 for i in range(5)]
            for z in stations:
                section_post(d,x,z,1.18)
            for a,b in zip(stations,stations[1:]):
                before=vec((x,.732,a))
                for k in range(1,9):
                    t=k/8
                    pt=vec((x,.732-.7*t*(1-t),a+(b-a)*t))
                    d.rod(before,pt,.018,"a66637",CLOTH,5,caps=False)
                    before=pt
                for t in (.25,.75):
                    with d.at(pos=(x,.61,a+(b-a)*t),yaw=90):
                        d.box((0,-.058,0),(.103,.141,.007),ROSE,CLOTH)
                        d.box((0,-.079,0),(.107,.029,.008),IVORY,CLOTH)


def rail(d,art):
    with d.at("Cantilevered lookout"):
        # Original lookout positions sit just above a thin deck laid flush with the trail.
        d.box((0,-.052,-24.849),(19.032,.121,2.777),TIMBER,PLANK,mapped="u",tex=.879)
        for x in (-9.452,9.452):
            d.box((x,.082,-24.83),(.125,.164,2.792),LOG,OAK)
        d.box((0,.021,-23.471),(19,.049,.086),IRON,STEEL)
        for i in range(-3,4):
            x=i*3.15
            d.box((x,.641,-26.12),(.177,1.29,.183),TIMBER,OAK)
            d.box((x,.188,-26.12),(.193,.352,.195),IRON,STEEL)
            d.box((x,1.297,-26.12),(.207,.069,.208),IRON,STEEL)
            d.ovoid((x,1.329,-26.12),(.134,.057,.132),SNOW,PAINT,7,3)
            for y in (.193,.289,1.136):
                d.rod((x,y,-26.034),(x,y,-26.004),.022,GREY,STEEL,6)
            if i<3:
                d.box((x+1.575,1.1,-26.12),(2.981,.151,.149),LOG,OAK)
                d.box((x+1.575,1.191,-26.12),(2.987,.056,.163),PINE,OAK,mapped="u")
                d.box((x+1.575,.305,-26.12),(2.984,.092,.089),TIMBER,OAK)
                for h in (.485,.669,.862):
                    d.rod((x+.077,h,-26.12),(x+3.073,h,-26.12),.012,IRON,STEEL,6,caps=False)
                for j in range(3):
                    d.ovoid((x+.544+j*1.022,1.222,-26.12),(.56,.053,.086),SNOW,PAINT,7,3)
        for x in (-1.36,1.36):
            d.box((x,.968,-26.176),(.126,1.887,.141),LOG,OAK)
            d.box((x,.216,-26.176),(.139,.426,.156),IRON,STEEL)
            bracket(d,(x,1.177,-26.104),180)
        framed(d,(0,1.653,-26.011),3.531,.569,art["lookout"],180,LOG)
        d.box((0,2.013,-26.03),(3.687,.058,.197),PINE,OAK)
        d.box((0,2.073,-26.03),(3.661,.068,.185),SNOW,PAINT)


def junction(d,art):
    with d.at("Ridge fork",pos=(0,0,-18)):
        d.box((0,.77,0),(.16,1.54,.16),TIMBER,OAK)
        d.box((0,.201,0),(.179,.417,.181),IRON,STEEL)
        d.box((0,.693,0),(.17,.218,.174),ROSE,PAINT)
        for h in (.554,.842):
            d.box((0,h,0),(.169,.041,.169),IVORY,PAINT)
        for direction,height,label in ((0,1.613,"north"),(180,1.126,"south")):
            with d.at(yaw=direction):
                # Leave the 0.956–1.353 m range free for the optional wind instrument.
                # The rear board rests on P-110, from the fabrication cell.
                if direction:
                    bracket(d,(0,height-.365,-.086))
                    d.box((0,height,-.114),(.103,.289,.112),TIMBER,OAK)
                else:
                    d.box((0,1.461,-.128),(.128,.124,.105),TIMBER,OAK)
                framed(d,(0,height,-.191),1.385,.323,art[label],edge=LOG)
                d.box((0,height+.244,-.179),(1.509,.058,.147),SNOW,PAINT)
                for x in (-.699,.699):
                    d.rod((x,height,-.215),(x,height,-.236),.013,GREY,STEEL,6)


def bench(d,x,z,yaw,art,side):
    # Local positive Z is the direction a seated hiker faces.
    with d.at(pos=(x,0,z),yaw=yaw):
        for s in (-1,1):
            u=.938*s
            d.box((u,.126,0),(.151,.258,.509),LOG,OAK)
            d.box((u,.34,0),(.131,.222,.488),TIMBER,OAK)
            d.beam((u,.136,-.187),(u,.974,-.346),.114,.117,LOG,OAK)
            d.beam((u,.259,.125),(u-s*.28,.431,.125),.063,.07,LOG,OAK)
        for i in (-1,0,1):
            d.box((0,.461,.179*i),(2.48,.07,.168),PINE,OAK,mapped="u")
            for s in (-1,1):
                d.rod((s*.937,.493,.179*i),(s*.937,.498,.179*i),.013,GREY,STEEL,6)
        for i in (0,1):
            with d.at(pos=(0,.691+.163*i,-.245-.029*i),pitch=-10):
                d.box(ZERO,(2.481,.141,.061),TIMBER,OAK)
                for s in (-1,1):
                    d.rod((s*.938,0,.027),(s*.938,0,.041),.019,GREY,STEEL,6)
        for s in (-1,1):
            d.ovoid((s*1.106,.499,-.061),(.134,.038,.209),SNOW,PAINT,8,4)
        if side:
            with d.at(pos=(side*.839,.498,-.037),yaw=180):
                thermos(d,0,0,0,art,CLOAK)
                mug(d,.156*side,0,0,IVORY)


def rest_points(d,art):
    with d.at("Lookout benches"):
        for s in (-1,1):
            bench(d,s*6.6,-25.27,0,art,s)
    with d.at("Timber rests"):
        bench(d,9.04,-15.78,-90,art,-1)
        bench(d,6.617,8.612,180,art,0)
    with d.at("Route map and rain hood",(-8.795,0,-16.064),yaw=-90):
        for x in (-.673,.673):
            d.box((x,1.159,0),(.134,2.376,.147),TIMBER,OAK)
            d.box((x,.146,0),(.148,.323,.163),IRON,STEEL)
            d.beam((x,2.019,.008),(x,2.331,-.342),.082,.065,LOG,OAK)
        framed(d,(0,1.682,-.114),1.332,1.058,art["guide"],edge=LOG)
        with d.at(pos=(0,2.357,-.116),pitch=13):
            d.box(ZERO,(1.979,.121,.646),LOG,OAK)
            d.box((0,.089,0),(2.05,.068,.665),IRON,STEEL)
            d.box((0,.151,0),(2.051,.086,.664),SNOW,PAINT)
    with d.at("Proxy South route table",pos=(-8,0,-16.1)):
        d.box((0,.91,0),(.68,.065,1.32),"dfdbbc",PAINT)
        for z in (-.52,.52):
            d.box((0,.445,z),(.53,.87,.095),GREY,STEEL)


def ski(d,x,base,tone,accent,lean):
    with d.at(pos=(x,.047,0),pitch=lean,roll=-2*x):
        # The recurved nose lifts away from the timber rail.
        d.box((0,base*.5,0),(.097,base,.034),tone,ENAMEL)
        for side in (-1,1):
            d.box((.046*side,base*.503,-.018),(.006,base*.965,.004),IVORY,PAINT)
        for y in (.088,base-.186,base-.131):
            d.box((0,y,-.019),(.096,.029,.006),accent,PAINT)
        point=Y*base
        for k in range(5):
            a=(k+1)*.28
            nxt=Y*(base+.138*sin(a))+Z*(.138*(cos(a)-1))
            with d.at(pos=(point+nxt)*.5,pitch=degrees(.14-a)):
                d.box(ZERO,(.096,.042,.031),tone,ENAMEL)
            point=nxt
        d.ovoid(point,(.048,.018,.047),tone,ENAMEL,8,3)
        d.box((0,.696,-.029),(.064,.376,.026),TAR,STEEL)
        for h in (.545,.84):
            d.box((0,h,-.061),(.083,.119,.043),IRON,STEEL)
            d.box((0,h+.012,-.087),(.063,.075,.025),GREY,STEEL)
            d.box((0,h+.017,-.109),(.034,.063,.027),TAR,PAINT)


def pole(d,x,z,angle,h,tone=LOG):
    with d.at(pos=(x,.038,z),pitch=6,roll=angle):
        d.rod((0,0,0),(0,h,0),.011,GREY,STEEL,7)
        d.turn(ZERO,((.011,.114),(.054,.122),(.058,.131)),TAR,PAINT,8)
        d.turn((0,h-.172,0),((.019,0),(.022,.118),(.026,.157),(.026,.177)),tone,ENAMEL,7)
        d.turn((0,h-.524,0),((.013,0),(.013,.287)),tone,ENAMEL,7)
        d.rod((0,h,0),(.061,h-.096,0),.007,TAR,CLOTH,4)
        d.rod((.061,h-.096,0),(0,h-.121,0),.007,TAR,CLOTH,4)


def equipment(d,art):
    with d.at("Ski return",pos=(8.796,0,4.173),yaw=90):
        for s in (-1,1):
            x=s*1.477
            d.box((x,.104,0),(.153,.208,.83),LOG,OAK)
            d.box((x,1.273,.118),(.148,2.441,.127),TIMBER,OAK)
            d.beam((x,.196,-.34),(x,.841,.136),.093,.084,TIMBER,OAK)
            d.beam((x,2.097,.12),(x,2.397,-.271),.061,.072,TIMBER,OAK)
            d.sign((x,1.385,.051),.131,.149,art["blaze"],finish=PRINT)
        d.box((0,1.122,.035),(3.022,.134,.147),LOG,OAK)
        d.box((0,.624,.123),(2.932,.116,.098),TIMBER,OAK)
        d.box((0,.074,-.202),(3.067,.103,.065),LOG,OAK)
        d.box((0,2.19,.112),(3.229,.478,.092),OIL,OAK)
        d.sign((0,2.189,.062),2.47,.419,art["gear"],finish=PRINT,mapped=True)
        with d.at(pos=(0,2.503,-.017),pitch=-10):
            d.box(ZERO,(3.281,.114,.926),LOG,OAK)
            d.box((0,.073,0),(3.339,.046,.934),IRON,STEEL)
            d.box((0,.151,0),(3.331,.113,.937),SNOW,PAINT)
        pairs=((-1.134,1.537,ROSE,IVORY),(-.717,1.678,GOLD,TAR),(-.294,1.486,SPRUCE,IVORY),
               (.563,1.601,"416983",IVORY),(.981,1.649,IVORY,ROSE))
        for x,size,tone,accent in pairs:
            for side in (-1,1):
                d.box((x+.197*side,1.112,-.075),(.037,.065,.147),IRON,STEEL)
                with d.at(pos=(0,0,-.14)):
                    ski(d,x+.077*side,size,tone,accent,4.2)
        for i in range(4):
            pole(d,.061+i*.053,-.175,-4+i*2.1,1.255+.055*(i%2),LOG if i%2 else TAR)
    with d.at("Trailhead station",pos=(-8.933,0,-8.726),yaw=-90):
        for s in (-1,1):
            d.box((s*1.134,.978,.111),(.123,2.073,.137),TIMBER,OAK)
            d.box((s*1.134,.181,.111),(.153,.379,.165),IRON,STEEL)
        for y in (.521,.886,1.641):
            d.box((0,y,.128),(2.415,.122,.117),LOG,OAK)
        d.box((0,1.798,.076),(2.461,.106,.183),LOG,OAK)
        d.box((0,1.881,.076),(2.446,.074,.161),SNOW,PAINT)
        lantern(d,(1.134,1.318,0))
        for x in (-.835,-.252):
            d.rod((x,1.647,.106),(x,1.647,-.121),.027,IRON,STEEL,7)
            d.rod((x,1.647,-.121),(x,1.235,-.095),.021,IRON,STEEL,7)
            with d.at(pos=(x,.142,-.093),roll=x*7,pitch=3):
                # Wooden rescue sleds are stored vertically on hooks.
                d.rod((-.207,1.127,-.054),(.207,1.127,-.054),.022,IRON,STEEL,7)
                d.curved((0,.594,0),(.46,1.176,.071),.034,ROSE,ENAMEL,3)
                for a in (-.144,-.046,.046,.144):
                    d.box((a,.601,-.042),(.088,1.162,.024),PINE,OAK)
                for y in (.107,.748):
                    d.box((0,y,-.061),(.419,.043,.016),ROSE,ENAMEL)
                for s in (-1,1):
                    base=vec((s*.215,-.05,-.084))
                    top=vec((s*.215,1.146,-.084))
                    d.rod(base,top,.022,IRON,STEEL,7)
                    for i in range(5):
                        a=(i+1)*pi/8
                        nxt=vec((s*.215,1.146+.106*sin(a),.022-.106*cos(a)))
                        d.rod(top,nxt,.022,IRON,STEEL,7)
                        top=nxt
                    d.rod(top,top-Y*.237,.022,IRON,STEEL,7)
                    d.rod((s*.215,1.136,-.085),(0,.949,-.134),.011,IVORY,CLOTH,6)
        for i in range(4):
            pole(d,.544+i*.128,-.125,5.7-i*1.39,1.449-i*.039,ROSE if i%2 else LOG)
        for h in (.521,.886):
            d.box((.716,h,-.039),(.712,.048,.023),TIMBER,OAK)
            for x in (.384,1.044):
                d.box((x,h,-.019),(.032,.057,.211),IRON,STEEL)
            d.box((.717,h,-.119),(.719,.045,.021),IRON,STEEL)


def headland(d):
    with d.at("Trees along the snowbanks"):
        for x,z,height in ((-8.67,-5.92,4.138),(8.719,-9.231,4.087),(8.747,-20.622,3.846),
                           (-8.584,-23.69,3.156),(-9.197,-12.91,3.331),(.387,8.444,5.912),
                           (2.131,8.89,3.786),(-8.213,8.137,3.767)):
            spruce(d,x,z,height)
            talus(d,x-.247,z,.688,.589,.756)
            d.ovoid((x,.047,z),(.938,.318,1.088),SNOW,PAINT,11,4)
            d.ovoid((x+.317,.033,z+.631),(.722,.237,.779),SNOW,PAINT,9,4)


def cableway(d,art):
    # A single reversible tram over the glacial ravine. The curved track is shared with
    # VenueMotion, including the metre and a half of sag above the middle of the valley.
    def cable_height(x):
        return 6.318+.00381*x*x
    line=-37.35
    with d.at("Ravine cableway",pos=(0,0,line)):
        normals=[Y*cos(k*pi/3)+Z*sin(k*pi/3) for k in range(6)]
        for z in (-.11,.11):
            for i in range(-23,23):
                p=vec((i,cable_height(i),z))
                q=vec((i+1,cable_height(i+1),z))
                for k,a in enumerate(normals):
                    b=normals[(k+1)%6]
                    d.face((p+.028*a,p+.028*b,q+.028*b,q+.028*a),IRON,STEEL,normals=(a,b,b,a))
        for s in (-1,1):
            with d.at(pos=(s*23,0,0)):
                h=cable_height(23)
                d.box((0,h-.814,0),(1.626,1.373,2.688),DEEP,STEEL)
                d.box((0,h-.766,0),(1.66,.311,2.736),ROSE,ENAMEL)
                for z in (-.638,.638):
                    d.rod((0,h-.371,z-.125),(0,h-.371,z+.125),.467,TAR,STEEL,12)
                    d.rod((0,h-.371,z-.137),(0,h-.371,z+.137),.301,GREY,STEEL,12)
                    d.beam((z,-11.108,z*1.586),(z,h-.502,z),.325,.329,IRON,STEEL)
                    d.beam((-z,-11.108,z*1.586),(-z,h-.502,z),.325,.329,IRON,STEEL)
                for v in range(-9,6,2):
                    for k in (-1,1):
                        d.beam((-.59,v,.893*k),(.59,v+2,.893*k),.097,.103,IRON,STEEL)
                        d.beam((.59,v,.893*k),(-.59,v+2,.893*k),.097,.103,IRON,STEEL)
                d.box((0,h+.131,0),(2.023,.129,2.868),TIMBER,OAK)
                d.box((0,h+.259,0),(2.017,.143,2.874),SNOW,PAINT)
                # A U-shaped dock leaves the tram's approach clear as the track rises.
                for z in (-1.468,1.468):
                    d.box((-s*1.991,3.393,z),(5.986,.349,.861),IRON,STEEL)
                    d.box((-s*1.991,3.573,z),(5.993,.098,.864),TIMBER,OAK)
                d.box((-s*.615,3.393,0),(3.223,.349,2.076),IRON,STEEL)
                d.box((-s*.615,3.573,0),(3.223,.098,2.076),TIMBER,OAK)
                for x in (-4.815,-1.93,.771):
                    d.beam((s*x,3.266,-1.666),(0,-.823,-.941),.191,.186,IRON,STEEL)
                    d.beam((s*x,3.266,1.666),(0,-.823,.941),.191,.186,IRON,STEEL)
                for z in (-1.807,1.807):
                    d.box((-s*1.987,4.565,z),(5.993,.08,.085),ROSE,ENAMEL)
                    for k in range(8):
                        d.box((s*(-4.931+k*.837),4.117,z),(.073,1.071,.076),IRON,STEEL)
    with d.at("Gondola 04",pos=(0,2.268,line)):
        d.curved((0,.046,0),(2.178,.136,1.613),.279,IRON,STEEL,3,.039)
        d.curved((0,.446,0),(2.361,.791,1.786),.303,ROSE,ENAMEL,4,.111)
        d.curved((0,.761,0),(2.386,.102,1.808),.305,IVORY,ENAMEL,4)
        d.curved((0,1.371,0),(2.316,1.113,1.721),.279,"294b59",GLAZE,4)
        for s in (-1,1):
            d.box((0,1.758,s*.863),(1.811,.124,.011),"5f8793",GLAZE)
            for x in (-.827,0,.827):
                d.box((x,1.367,s*.883),(.071,1.124,.059),TAR,STEEL)
            for z in (-.575,0,.575):
                d.box((s*1.172,1.37,z),(.041,1.139,.068),TAR,STEEL)
            d.sign((0,.424,.897*s),.918,.448,art["lift"],SOUTH if s>0 else FRONT,finish=PRINT)
            d.sign((1.182*s,.424,0),.692,.337,art["lift"],EAST if s>0 else WEST,finish=PRINT)
        d.curved((0,1.969,0),(2.376,.177,1.796),.32,ROSE,ENAMEL,4,.044)
        d.curved((0,2.073,0),(2.403,.121,1.828),.32,IVORY,PAINT,4,.038)
        d.curved((0,2.167,0),(1.412,.159,1.163),.126,IRON,STEEL,3)
        for s in (-1,1):
            d.beam((s*.524,2.211,0),(s*.088,2.983,0),.101,.16,TAR,STEEL)
        d.box((0,3.412,0),(.161,1.088,.156),IRON,STEEL)
        d.box((0,3.914,0),(.638,.122,.306),IRON,STEEL)
        for x in (-.194,.194):
            d.rod((x,4.117,-.164),(x,4.117,.164),.103,TAR,STEEL,10)
            for s in (-1,1):
                d.box((x,4.019,.185*s),(.147,.281,.057),GREY,STEEL)


def create():
    d=Design("NorthRidge",982,sun=(.572,.532,-.611))
    d.sky=vec((.593,.717,.866))
    d.ambient=vec((.553,.584,.641))
    d.direct=vec((.583,.451,.194))
    d.fog_density=.015
    d.fog_color=vec((.73,.81,.85))
    press=plates()
    art=press.plates
    with d.at("Snow and boot tracks"):
        d.panel((.0,.001,(BOTTOM+TOP)*.5),X*(RIGHT-LEFT),Z*(TOP-BOTTOM),"ffffff",SNOW_TRAIL,
                art["trail"],mapped=True)
    landscape(d)
    forests(d)
    refuge(d,art)
    rail(d,art)
    ropes(d)
    junction(d,art)
    rest_points(d,art)
    equipment(d,art)
    headland(d)
    cableway(d,art)
    existing_carts(d,overhead=False)
    return d,press


VIEWS = {
    "Arrival": ((4.9,1.64,-23.95),(-2.153,1.971,3.425),87),
    "North": ((.963,1.592,-6.408),(-3.446,2.067,2.415),94),
    "Lookout": ((-3.223,1.735,-21.66),(-2.522,2.312,-29.864),89),
    "Forest": ((4.24,1.627,-17.798),(10.661,2.124,-14.113),81),
    "West": ((-4.952,1.661,-7.543),(-9.881,2.604,-3.946),83),
    "Hut": ((-3.246,1.604,-3.161),(-5.091,2.172,2.167),83),
    "Inside": ((-4.442,1.792,1.872),(-5.426,1.531,5.363),92),
    "Hearth": ((-4.677,1.593,4.328),(-6.891,1.181,4.524),82),
    "Gear": ((5.517,1.617,2.465),(8.377,1.512,4.172),86),
    "Map": ((-4.731,1.664,-18.674),(-8.388,1.534,-16.128),77),
    "Sign": ((2.593,1.551,-21.027),(-.185,1.356,-17.296),80),
    "Bench": ((6.887,1.608,-13.577),(8.532,1.112,-15.692),91),
    "Lift": ((-4.573,1.693,-25.036),(1.142,3.351,-37.057),72),
    "Sled": ((-5.843,1.658,-8.571),(-8.949,1.355,-8.624),83)
}
