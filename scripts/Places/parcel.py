"""Parcel Exchange. The Riverside depot spans a scale floor, a cross-dock and dispatch."""
from math import sin, cos, pi
from geometry import (Design, X,Y,Z,ZERO, OAK, STONE, CLOTH, STEEL, GLAZE, ENAMEL, PAINT, PRINT, SIGN, LENS,
                      CONCRETE, CLADDING, FRONT, EAST, SOUTH, WEST, vec)
from parcel_print import plates, INK, PAPER, YELLOW, TEAL, CORAL, BLUE
from fixtures import existing_carts, framed, mug
from industrial import (staff_screen, staff_chair, clipboard, guard, curb_post, cylinder, work_light, locker,
                        GRAPH, STEEL_BLUE, LIGHT, HAZARD, RUBBER, RED)
from avenue import van

PLASTER = "d6d5c5"
PEARL = "d8dfdc"
BEAM = "324e5d"
PEWTER = "777f81"
SAFETY = "e0a542"
OCHRE = "ba8647"
RED_OXIDE = "ba5834"
LINE = "e5d9c9"


def slab(d):
    with d.at("Trowelled concrete and traffic markings"):
        d.panel((0,.003,-8.205),X*19.92,Z*36.07,"92928a",CONCRETE,mapped=True,tex=3.95)
        d.panel((0,.023,5.80),X*19.901,Z*6.390,"636866",CONCRETE,mapped=True,tex=4.022)
        for x in (-7.4,5.8):
            d.box((x,.012,2.213),(1.117,.013,.342),GRAPH,STEEL)
            for i in range(-5,6):
                d.box((x+.10*i,.021,2.213),(.055,.009,.338),PEWTER,STEEL)
        # The existing shoulders and pickup routes meet at the zebra crossing.
        def paint(x,z,w,h,color=SAFETY,y=.012):
            d.panel((x,y,z),X*w,Z*h,color,PAINT,mapped=(w*h>2.4))
        paint(1.647,-10.61,1.384,25.88,"496864",.008)
        for x in (.976,2.316):
            paint(x,-10.61,.071,25.88,SAFETY)
        paint(1.647,-23.547,1.384,.079)
        for z in (-21.74,-14.401,-6.642,-.162):
            for side in (-1,1):
                with d.at(pos=(1.647+side*.155,.018,z),yaw=side*45):
                    d.panel(ZERO,X*.446,Z*.087,LINE,PAINT)
        for z in (2.786,8.397):
            paint(0,z,19.752,.111,LINE,.032)
        for i in range(10):
            paint(1.647,3.08+i*.526,1.435,.257,LINE,.032)
        for x in (-8.329,8.202):
            paint(x,-16.201,.068,11.767)
        for x in (-6.8,6.8):
            paint(x,-23.96,4.8,.101)
            paint(x,7.45,4.8,.082,SAFETY,.038)
            for i in (-1,1):
                paint(x+i*2.35,-24.957,.10,2.018)
                paint(x+i*2.35,8.15,.10,1.44,SAFETY,.038)
        for x,z,width,depth in ((0,-18,1.571,2.675),(3.531,-16.8,1.985,2.081)):
            for i in (-1,1):
                for j in (-1,1):
                    paint(x+i*width*.5,z+j*(depth-.381)*.5,.075,.381)
                    paint(x+i*(width-.451)*.5,z+j*depth*.5,.524,.075)
        for x in (-8.7,8.7):
            for z in (-.213,-4.207,-9.414):
                paint(x,z,2.352,.077,LINE)


def roof_height(z):
    return 6.321+((z+26.24)%7.034)*1.84/7.034


def roof(d):
    with d.at("North lights and portal frames"):
        # Five sawtooth bays. The high side of each roof lights the next working floor.
        for k in range(5):
            z=-26.24+7.034*k
            d.panel((0,7.24,z+3.517),-X*20.14,Y*1.84+Z*7.034,PLASTER,CLADDING,mapped=True)
            with d.at("Glass clerestory"):
                d.panel((0,7.24,z+7.034),X*20.01,Y*1.84,"daeeff",GLAZE)
            for x in range(-8,10,2):
                d.box((x,7.24,z+7.033),(.074,1.88,.088),BEAM,STEEL)
            for y in (6.33,8.121):
                d.box((0,y,z+7.014),(20.141,.104,.148),BEAM,PAINT)
            d.box((0,6.044,z+.086),(19.908,.416,.068),BEAM,PAINT)
            for y in (5.796,6.242):
                d.box((0,y,z+.086),(19.919,.078,.266),STEEL_BLUE,STEEL)
            for side in (-1,1):
                x=side*9.873
                if side<0 and k==3:
                    # The transfer header carries the frame over the observation window.
                    d.box((x,4.886,z+.086),(.186,2.878,.291),BEAM,PAINT)
                    d.box((x,3.544,-5.538),(.242,.182,6.23),BEAM,STEEL)
                else:
                    d.box((x,3.163,z+.086),(.186,6.327,.291),BEAM,PAINT)
                    d.box((x-side*.08,.638,z+.086),(.172,1.276,.339),SAFETY,ENAMEL)
                d.beam((x,4.782,z+.086),(x-side*2.121,5.98,z+.086),.145,.143,STEEL_BLUE,ENAMEL)
            for x in (-7.8,-3.8,0,3.8,7.8):
                d.beam((x,6.289,z),(x,8.076,z+7.019),.089,.106,STEEL_BLUE,ENAMEL)
        # A steel riser and a return duct along the service aisle.
        for x,y,r,tone in ((-6.71,5.511,.125,RED_OXIDE),(-6.355,5.427,.055,RED_OXIDE),
                           (5.51,5.32,.289,"a6b5bc")):
            d.rod((x,y,-26.195),(x,y,8.853),r,tone,STEEL,12)
            for k in range(10):
                z=7.481-3.379*k
                d.rod((x,y,z-.037),(x,y,z+.037),r+.028,BEAM,STEEL,12)
                d.rod((x,y,z),(x,roof_height(z),z),.012,BEAM,STEEL,5)
        for x in (-5.614,1.57,6.891):
            for z in (-22.443,-15.654,-7.941,-1.643,5.23):
                for side in (-1,1):
                    at=z+side*.927
                    d.rod((x,5.307,at),(x,roof_height(at),at),.012,GRAPH,STEEL,5)
                with d.at(pos=(x,5.31,z),yaw=90):
                    work_light(d,ZERO,2.168,"fff4db")
                    d.lamp((0,-.14,0),6.076,.43,"fff2d6")


def wall(d, edge, y0, y1, z0, z1, tone, finish=CLADDING):
    x=9.931*(-1 if edge=="west" else 1)
    d.panel((x,(y0+y1)*.5,(z0+z1)*.5),Z*(z1-z0)*(1 if edge=="west" else -1),Y*(y1-y0),tone,finish,mapped=True)


def architecture(d, art):
    slab(d)
    roof(d)
    with d.at("Sea blue skirt and rail"):
        for side in ("west","east"):
            for low,high in (((-26.239,-8.525),(-2.551,8.928)) if side=="west" else
                             ((-26.239,-22.321),(-10.514,8.928))):
                wall(d,side,0,1.079,low,high,BLUE,PAINT)
                wall(d,side,1.079,3.518,low,high,"d2d4ca")
                x=(-1 if side=="west" else 1)*9.88
                d.box((x,.973,(low+high)*.5),(.115,.19,high-low),GRAPH,ENAMEL)
                d.box((x,1.067,(low+high)*.5),(.116,.027,high-low),YELLOW,PAINT)
            wall(d,side,3.518,8.231,-26.239,8.929,"b2bfc1")
        for z,axis in ((-26.207,-1),(8.865,1)):
            for h,height,tone,mat in ((.695,1.39,BLUE,PAINT),(4.835,6.89,PEARL,CLADDING)):
                d.panel((0,h,z),X*19.948*axis,Y*height,tone,mat,mapped=True)
        for x,z,bay in ((-6.8,8.171,1),(6.8,8.171,2),(-6.8,-25.29,3),(6.8,-25.29,4)):
            with d.at("Sectional shutters", (x,0,z),yaw=180 if z<0 else 0):
                dock(d,art,bay)
        d.box((0,4.941,8.794),(7.216,1.52,.118),INK,PAINT)
        d.sign((0,4.94,8.729),6.98,1.39,art["vanline"])
        d.box((0,6.153,8.81),(19.819,.269,.172),BLUE,ENAMEL)
        d.box((0,6.109,8.704),(19.811,.053,.046),YELLOW,PAINT)
        # A two-sided sign suspended below the transfer bridge.
        for x in (-2.559,2.559):
            d.rod((x,3.651,-10.595),(x,4.471,-10.595),.022,GRAPH,STEEL)
        d.box((0,3.477,-10.598),(6.883,1.298,.127),INK,ENAMEL)
        d.sign((0,3.477,-10.666),6.756,1.23,art["brand"])
        d.sign((0,3.477,-10.529),6.756,1.23,art["brand"],SOUTH)
        d.box((0,2.828,-10.598),(6.904,.039,.159),SAFETY,ENAMEL)


def dock(d, art, bay):
    d.box((0,2.462,.531),(4.373,4.924,.241),GRAPH,STEEL)
    d.box((0,2.221,.365),(3.988,4.339,.16),"98a4a5",STEEL,mapped="s")
    d.box((0,.101,.331),(3.977,.109,.197),GRAPH,PAINT)
    for k in range(8):
        y=.519+.477*k
        d.box((0,y,.284),(3.965,.024,.021),STEEL_BLUE,ENAMEL)
        for x in (-1.718,1.718):
            d.box((x,y,.26),(.107,.127,.039),LIGHT,STEEL)
    for x in (-1.193,0,1.193):
        d.box((x,2.181,.264),(.947,.262,.027),GRAPH,ENAMEL)
        d.box((x,2.181,.247),(.876,.201,.009),"a6c1ce",GLAZE)
    for s in (-1,1):
        curb_post(d,s*1.95,0)
        d.box((s*2.054,2.253,.333),(.146,4.51,.305),GRAPH,ENAMEL)
        d.box((s*2.061,2.224,.165),(.024,4.371,.042),LIGHT,STEEL)
    d.box((-2.053,1.381,.097),(.218,.439,.121),STEEL_BLUE,ENAMEL)
    for y,tone in ((1.263,RED),(1.38,GRAPH),(1.502,"479566")):
        d.rod((-2.053,y,.029),(-2.053,y,-.014),.038,tone,GLAZE,9)
    d.box((0,4.834,.22),(4.433,.873,.342),INK,PAINT)
    d.sign((0,4.834,.043),2.492,.816,art["bay"+str(bay)])
    d.sign((.136,.978,.279),.802,.394,art["keep"],finish=PRINT)
    d.lamp((0,3.86,-.739),3.119,.691,"fff4df")


def carton(d, art, pos, size, label="ridge", yaw=0, band=False, light=False):
    w,h,depth=size
    with d.at(pos=pos,yaw=yaw):
        kraft=d.rng.choice(("b98054","b88859","c59a6d","d0a36b","b9804b","cb9762"))
        center=(0,h*.5,0)
        if light:
            d.box(center,size,kraft,PAINT,faces="swenu")
        else:
            d.curved(center,size,.009,kraft,PAINT,1,.004)
        tape="e5c698"
        d.panel((0,h+.001,0),X*.072,Z*depth,tape,GLAZE)
        d.panel((0,h-.054,-depth*.5-.001),X*.072,Y*.109,tape,GLAZE)
        if band:
            for k in (-.403,.403):
                d.panel((w*k,h+.002,0),X*.027,Z*depth,GRAPH,CLOTH)
                d.panel((w*k,h*.5,-depth*.5-.002),X*.027,Y*h,GRAPH,CLOTH)
        if label:
            d.sign((w*-.191,h*.604,-depth*.5-.003),w*.287,w*.187,art[label],finish=PRINT)
            d.sign((w*.227,h*.28,-depth*.5-.003),w*.243,w*.101,art["up"],finish=PRINT)
            if not light:
                d.panel((.197*w,h+.003,.122*depth),X*.171,Z*.111,"ffffff",PRINT,art[label])


def pallet(d, pos, width, depth, h=.18):
    with d.at(pos=pos):
        for s in (-.424,0,.424):
            d.box((s*width,.014,0),(.147,.027,depth),"92633c",OAK)
            for z in (-.415,0,.415):
                d.box((s*width,(h-.008)*.5,z*depth),(.132,h-.066,.142),"9d6c41",OAK)
        for z in (-.457,-.277,-.096,.094,.278,.457):
            d.box((0,h-.022,z*depth),(width,.044,.139),d.rng.choice(("b48550","b08a58","c5935c")),OAK)


def jack(d, x, z, yaw):
    """Parked with both blades lowered. The visible drawbar meets the two steering wheels."""
    with d.at("Pallet jack", (x,0,z),yaw=yaw):
        for side in (-1,1):
            xx=.203*side
            d.curved((xx,.098,.527),(.153,.083,1.095),.035,SAFETY,ENAMEL,2,.011)
            d.rod((xx-.052,.053,.912),(xx+.052,.053,.912),.052,GRAPH,CLOTH)
            d.rod((side*.017,.109,-.224),(side*.107,.109,-.224),.104,RUBBER,CLOTH,12)
            d.rod((side*.018,.109,-.224),(side*.111,.109,-.224),.052,LIGHT,STEEL)
            d.beam((xx,.125,.321),(xx,.346,-.049),.088,.154,SAFETY,ENAMEL)
        d.curved((0,.29,-.062),(.594,.167,.196),.025,SAFETY,ENAMEL,2,.012)
        d.rod((0,.178,-.221),(0,.419,-.221),.064,GRAPH,STEEL)
        d.rod((0,.324,-.221),(0,1.112,-.491),.03,RUBBER,ENAMEL)
        for side in (-1,1):
            d.rod((0,1.068,-.476),(side*.149,1.153,-.505),.019,RUBBER,ENAMEL)
            d.rod((side*.149,1.153,-.505),(side*.111,1.302,-.55),.019,RUBBER,ENAMEL)
        d.rod((-.116,1.302,-.55),(.116,1.302,-.55),.021,RUBBER,ENAMEL)
        d.rod((-.09,1.237,-.532),(.09,1.237,-.532),.012,RED,ENAMEL)


def rack(d,art,key,depth=1.12):
    """Soft orange beams, blue perforated uprights and timber boards. Positive Z points inward."""
    for y in (.17,1.15,2.13,3.11,4.09):
        d.box((0,y,.0),(2.079,.092,depth),"a9865b",OAK)
        for side in (-1,1):
            d.box((0,y,side*depth*.5),(2.078,.125,.083),RED_OXIDE,ENAMEL)
    for side in (-1,1):
        x=.98*side
        for z in (-.52,.52):
            d.box((x,2.21,z),(.087,4.413,.081),BLUE,ENAMEL)
            d.box((x,.218,z),(.117,.412,.116),HAZARD,ENAMEL)
            for j in range(8):
                d.box((x,.681+j*.426,z-.042),(.027,.094,.005),INK,PAINT)
        for k in range(4):
            d.beam((x,.229+.98*k,.49*(-1)**k),(x,1.18+.98*k,.49*(-1)**(k+1)),
                   .054,.044,BLUE,PAINT)
    for tier in range(5):
        for k in range(2):
            if tier>=2 and d.rng.random()<.13:
                continue
            w=.554 if tier<2 else d.rng.uniform(.478,.831)
            h=.546 if tier<2 else d.rng.uniform(.444,.744)
            carton(d,art,(-.48+.96*k,.221+.98*tier,0),(w,h,.629),d.rng.choice(("relay","ridge","cafe")),
                   d.rng.uniform(-6,6),band=(tier>=2 and k==0),light=True)
    d.box((0,2.185,-.625),(.58,.368,.035),INK,PAINT)
    d.sign((0,2.185,-.647),.542,.338,art[key],finish=PRINT)


def parcels(d, art):
    with d.at("West parcel racks"):
        for z,key in ((-12.70,"A1"),(-20.73,"A2")):
            with d.at(pos=(-9.23,0,z),yaw=-90):
                rack(d,art,key)
    with d.at("East despatch pallets"):
        for i,z in enumerate((-13.3,-16.85,-20.4)):
            pallet(d,(9.28,0,z),1.26,1.60)
            for j in range(2):
                for k in range(2 if i==1 else 1):
                    carton(d,art,(9.25,.18+j*.55,z+(.574*k-.287 if i==1 else 0)),
                           ((.531 if i==1 else .856),.55,.697),("cafe","relay","ridge")[i],
                           90+d.rng.uniform(-3,3),True)
        jack(d,8.943,-18.52,81)
    with d.at("Sorting pallet and floor scale"):
        pallet(d,(0,0,-18),1.297,2.22,.15)
        carton(d,art,(0,.151,-18.50),(.661,.626,.676),"relay",-12)
        carton(d,art,(0,.151,-17.48),(.563,.424,.45),"cafe",7)
        with d.at(pos=(3.53,0,-16.8)):
            d.curved((0,.117,0),(1.644,.229,1.80),.056,STEEL_BLUE,ENAMEL,2,.025)
            d.box((0,.219,0),(1.556,.042,1.717),LIGHT,STEEL)
            for x in (-.726,.726):
                d.box((x,.241,0),(.067,.012,1.705),YELLOW,PAINT)
            carton(d,art,(0,.24,0),(.788,.698,.772),"ridge",11,True)
            d.box((.692,.704,.686),(.085,.921,.082),LIGHT,STEEL)
            with d.at(pos=(.691,1.155,.686),yaw=18,pitch=9):
                d.box(ZERO,(.427,.205,.122),INK,ENAMEL)
                d.sign((0,0,-.064),.386,.154,art["scale"])
    with d.at("Cross-dock parcels"):
        carton(d,art,(-7.5,.015,1.3),(.51,.51,.51),"ridge",-11)
        carton(d,art,(-7.9,.015,1.85),(.38,.38,.38),"ridge",6)


def conveyor(d, art):
    """Boxes on both belts reset inside solid tunnels. See VenueMotion for the path equations."""
    with d.at("Sort line at waist height"):
        # Working side behind safety glass. The lower sill lines up with the original pallets.
        wall(d,"east",0,.861,-22.321,-10.514,BLUE,PAINT)
        wall(d,"east",3.016,3.519,-22.321,-10.514,PLASTER,CLADDING)
        d.box((11.889,1.79,-16.405),(.179,3.635,11.878),STEEL_BLUE,PAINT,mapped="w")
        d.box((10.821,3.292,-16.405),(2.11,.226,11.872),PLASTER,PAINT)
        d.box((10.81,.0,-16.405),(2.21,.116,11.872),PEWTER,PAINT)
        for y in (.903,2.986):
            d.box((9.876,y,-16.415),(.161,.101,11.87),BEAM,STEEL)
            d.box((9.789,y,-16.415),(.024,.069,11.87),SAFETY,ENAMEL)
        for i in range(6):
            z=-22.298+i*2.351
            d.box((9.887,1.951,z),(.129,2.113,.081),BEAM,STEEL)
            d.box((10.493,.692,z),(.101,1.223,.124),GRAPH,PAINT)
        with d.at("Glass sort screens"):
            d.panel((9.901,1.93,-16.416),-Z*11.821,Y*2.208,"dcecf8",GLAZE)
        d.box((10.775,1.23,-16.418),(1.091,.226,14.7),GRAPH,CLOTH)
        for x in (10.232,11.32):
            d.box((x,1.206,-16.403),(.097,.229,14.4),BLUE,ENAMEL)
            d.box((x,1.319,-16.403),(.092,.049,14.4),HAZARD,ENAMEL)
        for z in (-10.08,-22.751):
            d.box((10.812,2.596,z),(2.071,1.223,.86),INK,PAINT)
            d.box((10.812,1.032,z),(2.071,2.064,.801),"192328",CLOTH)
        with d.at(pos=(10.806,0,-16.412)):
            # Enclosed optical reader with a wide unobstructed path through the frame.
            for side in (-1,1):
                d.box((side*.591,1.701,0),(.096,1.051,.301),YELLOW,ENAMEL)
                d.box((side*.596,1.68,0),(.121,.22,.364),GRAPH,GLAZE)
            d.box((0,2.264,0),(1.331,.218,.409),YELLOW,ENAMEL)
            d.box((0,2.133,0),(.886,.077,.282),GRAPH,ENAMEL)
            d.box((0,2.09,0),(.534,.018,.104),"9fecd8",LENS)
            d.sign((-.671,2.264,0),.371,.128,art["reserve"],WEST,finish=PRINT)
            d.box((-.613,2.482,0),(.056,.227,.059),LIGHT,STEEL)
            d.turn((-.613,2.512,0),((.065,0),(.062,.134),(.041,.164)),"7dd9a2",LENS,8)
            for i in range(-7,8):
                d.rod((-.636,1.207,i*.7),(-.584,1.207,i*.7),.072,STEEL_BLUE,STEEL,10)
        for i,z in enumerate((-12.03,-16.394,-20.691)):
            with d.at(pos=(10.782,2.989,z),yaw=90):
                work_light(d,ZERO,1.924,"edfaff")
                d.lamp((0,-.145,0),3.628,.719,"e6efff")
            if i==1:
                d.box((9.759,3.294,z),(.144,.733,2.719),INK,ENAMEL)
                d.sign((9.683,3.294,z),2.659,.677,art["sort"],WEST)
        for i in range(8):
            with d.at("Loop East "+str(i)):
                n=i%3
                carton(d,art,(10.79,1.343,-22.78+1.63*i),(.648-n*.078,.484-.06*n,.574),
                       ("relay","cafe","ridge")[n],90+d.rng.uniform(-4,4),band=True,light=True)
    with d.at("Sort line transfer bridge"):
        # The bridge is high enough for the delivery van and suspended clear of the player.
        for x in (-8.273,-3.11,3.11,8.273):
            for z in (-10.619,-9.504):
                d.rod((x,4.163,z),(x,roof_height(z),z),.029,BEAM,STEEL)
            d.box((x,4.228,-10.066),(.116,.167,1.266),BEAM,STEEL)
        d.box((0,4.392,-10.066),(20.772,.177,.974),GRAPH,CLOTH)
        for z in (-10.566,-9.56):
            d.box((0,4.381,z),(19.827,.191,.077),RED_OXIDE,ENAMEL)
            d.rod((-9.852,4.726,z),(9.852,4.726,z),.024,LIGHT,STEEL)
            for k in range(-7,8):
                d.box((k*1.3,4.562,z),(.049,.351,.039),BEAM,STEEL)
        for side in (-1,1):
            x=side*9.776
            d.box((x,4.624,-10.066),(.64,1.149,1.488),INK,PAINT)
            d.box((x-side*.256,4.624,-10.066),(.168,.906,1.261),RUBBER,PAINT)
            d.box((x-side*.31,5.166,-10.066),(.134,.133,1.491),SAFETY,ENAMEL)
        for i in range(5):
            with d.at("Loop Bridge "+str(i)):
                carton(d,art,(-8.31+4.112*i,4.481,-10.064),(.711,.456,.585),"ridge",2*i-5,band=i%2,light=True)


def office(d, art):
    with d.at("Glazed dispatch office",(-9.926,0,-5.538),yaw=-90):
        # Split wall leaves an actual view through the observation window onto desk activity.
        d.box((0,1.735,3.081),(6.027,3.47,.172),PLASTER,PAINT,mapped="s")
        d.box((0,3.464,1.478),(6.034,.102,3.257),PLASTER,PAINT,mapped="d")
        d.box((0,-.024,1.558),(6.038,.064,3.107),PEWTER,CONCRETE)
        for x in (-2.966,2.966):
            d.box((x,1.747,1.503),(.123,3.493,3.021),PLASTER,PAINT)
        d.box((0,.464,.02),(6.021,.927,.085),BLUE,ENAMEL)
        d.box((0,3.02,.023),(6.025,1.034,.128),TEAL,PAINT)
        d.sign((-.55,3.004,-.05),3.38,.856,art["dispatch"])
        for x in (-2.924,-1.609,-.243,1.112,1.791,2.936):
            d.box((x,1.694,-.023),(.064,1.717,.099),GRAPH,ENAMEL)
        d.box((0,.924,-.013),(6.01,.103,.104),GRAPH,ENAMEL)
        d.box((0,2.451,-.013),(6.005,.102,.104),GRAPH,ENAMEL)
        with d.at("Glass office"):
            d.panel((-.557,1.689,.014),X*4.76,Y*1.489,"e5eff4",GLAZE)
        d.box((2.379,1.214,-.071),(1.114,2.428,.075),STEEL_BLUE,PAINT)
        d.sign((2.377,1.69,-.113),.788,.242,art["staff"],finish=PRINT)
        d.box((2.009,1.08,-.123),(.047,.302,.084),LIGHT,STEEL)
        d.box((2.081,1.128,-.182),(.172,.028,.035),LIGHT,STEEL)
        # Workstation available to a seated member of the cast.
        d.box((-.648,.744,-.359),(3.664,.067,.685),LIGHT,STEEL,mapped="u")
        for x in (-2.283,1.043):
            for z in (-.613,-.114):
                d.box((x,.356,z),(.062,.713,.062),BEAM,STEEL)
        staff_screen(d,(-.657,.778,-.274),art["monitor"])
        staff_chair(d,-.657,-1.261,0)
        mug(d,-1.303,.777,-.436,"d8843d")
        clipboard(d,(.448,.778,-.525),art["plan"],-11)
        d.box((-.598,.728,.745),(4.374,.082,.927),PLASTER,PAINT)
        for x in (-2.177,1.031):
            d.box((x,.39,.755),(.503,.779,.799),STEEL_BLUE,PAINT)
            staff_screen(d,(x,.776,.659),art["monitor"],180)
            staff_chair(d,x,1.58,180,STEEL_BLUE)
        framed(d,(-.476,1.815,2.94),1.626,1.161,art["plan"],edge=BEAM)
        locker(d,(1.848,0,2.61),4,"688080")
        cylinder(d,(-2.72,.041,-.155))
        for x in (-1.747,.807):
            work_light(d,(x,3.312,1.517))
            d.lamp((x,3.054,.815),3.711,.804,"fff3d8")
        with d.at(pos=(0,0,-.451)):
            work_light(d,(-.666,2.387,.042),1.508)
            d.lamp((-.666,2.111,.042),2.948,.459,"ffefdd")
    with d.at("Driver manifest window",(0,0,-26.071),yaw=180):
        d.box((0,1.512,.033),(5.459,3.024,.138),TEAL,CLADDING)
        d.box((0,1.45,-.057),(4.024,1.091,.071),BEAM,STEEL)
        d.box((0,1.452,-.099),(3.946,1.017,.022),"7a999f",GLAZE)
        d.box((0,1.452,-.131),(.049,1.026,.064),LIGHT,STEEL)
        d.box((0,2.512,-.142),(4.049,.935,.101),BEAM,ENAMEL)
        d.sign((0,2.512,-.197),3.93,.882,art["desk"])
        d.box((0,.754,-.527),(4.736,.057,.741),LIGHT,STEEL,mapped="u")
        for x in (-2.123,2.123):
            d.box((x,.375,-.537),(.054,.742,.549),BEAM,PAINT)
        staff_screen(d,(-1.154,.784,-.436),art["monitor"],-4)
        clipboard(d,(.486,.784,-.644),art["plan"],12)
        staff_screen(d,(1.112,.784,-.46),art["monitor"])
        for x in (-1.154,1.112):
            staff_chair(d,x,-1.488,0,"875238")
        work_light(d,(0,2.124,-.446),2.218)
        d.lamp((0,2.017,-.621),3.716,.755,"fff8df")
    with d.at("Dispatch board"):
        framed(d,(-9.823,2.408,-16.682),2.218,1.606,art["plan"],yaw=-90,edge=GRAPH)
        d.lamp((-8.751,2.054,-16.644),3.251,.586,"fef2dd")
        framed(d,(-9.865,1.875,1.136),1.213,1.044,art["caution"],yaw=-90,edge=GRAPH)
        framed(d,(9.859,2.208,-2.101),2.378,.579,art["protect"],yaw=90,edge=GRAPH)
        framed(d,(9.849,1.924,-7.224),1.217,1.051,art["caution"],yaw=90,edge=GRAPH)


def fleet(d, art, label):
    """Larger depot version of the small city delivery van seen outside Switchback."""
    van(d,art["van"])
    d.sign((.989,1.607,-.72),2.59,.598,art["van"],EAST,finish=PRINT)
    for side in (-1,1):
        x=side*.946
        d.box((side*1.016,.436,.778),(.24,.063,1.035),STEEL_BLUE,STEEL)
        d.rod((x,1.648,1.726),(side*1.079,1.537,1.715),.022,GRAPH,STEEL)
        d.box((side*.484,1.455,-2.336),(.938,1.589,.036),"dba949",GLAZE)
        d.box((side*.137,1.232,-2.366),(.179,.057,.047),GRAPH,STEEL)
        d.box((side*.99,1.278,-2.134),(.024,.394,.063),LIGHT,STEEL)
        for z in (-1.52,1.622):
            for i in range(6):
                y=.344+.149*cos(i*pi/3)
                zz=z+.149*sin(i*pi/3)
                d.rod((side*1.051,y,zz),(side*1.075,y,zz),.024,GRAPH,STEEL,6)
            d.box((side*1.051,.841,z),(.045,.048,.163),YELLOW,ENAMEL)
    d.box((0,.498,-2.369),(2.007,.177,.138),GRAPH,PAINT)
    d.box((0,.537,2.354),(1.951,.164,.124),GRAPH,PAINT)
    d.sign((0,1.619,-2.361),1.063,.301,art[label],finish=PRINT)
    d.box((0,1.05,2.368),(.875,.076,.017),GRAPH,ENAMEL)
    d.box((0,1.711,1.867),(.049,.667,.035),GRAPH,ENAMEL)
    for x in (-.389,.393):
        d.rod((x-.149,1.332,1.878),(x+.225,1.40,1.878),.013,GRAPH,STEEL)
    d.box((0,.668,2.423),(.337,.121,.024),PAPER,PAINT)
    d.sign((0,.668,2.439),.323,.111,art[label],SOUTH,finish=PRINT)


def traffic(d,art):
    with d.at("Van 18 at the shoulder",(-2.9,.039,4.35),yaw=-83):
        fleet(d,art,"B1")
    with d.at("Van 05 staged at receiving",(6.43,.04,6.43),yaw=79):
        fleet(d,art,"B2")
    with d.at("Dock crew safety fittings"):
        guard(d,(-2.02,.022,7.977),4.17)
        guard(d,(3.636,.022,7.977),1.574)
        for side in (-1,1):
            guard(d,(side*9.367,.022,5.361),3.744,yaw=90)
        for x,z in ((.7,3.15),(2.4,3.43),(4.05,3.75),(-6.7,3.10),(4.74,-16.05)):
            y=.033 if z>0 else .004
            d.curved((x,y+.025,z),(.386,.054,.386),.048,RUBBER,PAINT,2)
            d.turn((x,y,z),((.153,.052),(.142,.084),(.032,.546),(.021,.56)),RED_OXIDE,ENAMEL,12)
            d.turn((x,y,z),((.105,.252),(.08,.357)),PAPER,GLAZE,12,caps=False)
        for x in (5.9,8.7):
            with d.at(pos=(x,.027,4.35),yaw=-8):
                for side in (-1,1):
                    d.curved((side*1.01,.071,0),(.239,.122,.681),.031,RUBBER,PAINT,2)
                    d.box((side*1.01,.541,0),(.121,.861,.119),LIGHT,STEEL)
                d.box((0,.777,-.035),(2.31,.374,.098),PAPER,GLAZE)
                for i in range(8):
                    with d.at(pos=(-.988+i*.281,.776,-.088),roll=27):
                        d.panel(ZERO,X*.124,Y*.339,RED_OXIDE,PAINT)
                d.sign((0,.777,-.096),.61,.285,art["keep"],finish=PRINT)
        locker(d,(9.579,0,-.566),4,TEAL,90)
        cylinder(d,(9.695,0,-5.983),90)
        cylinder(d,(-9.708,0,-23.272),-90)
        framed(d,(1.561,2.967,8.68),2.723,.719,art["dock"],edge=GRAPH)
        d.box((1.561,1.249,8.738),(2.706,2.502,.159),GRAPH,PAINT)
        for side in (-1,1):
            x=1.561+.658*side
            d.box((x,1.223,8.626),(1.264,2.404,.077),STEEL_BLUE,ENAMEL)
            d.box((x,1.756,8.58),(.877,.724,.027),GRAPH,PAINT)
            d.box((x,1.756,8.558),(.811,.656,.021),"8baeb6",GLAZE)
            d.box((x,1.081,8.542),(.917,.089,.081),LIGHT,STEEL)
            d.box((x,.211,8.582),(1.222,.362,.017),LIGHT,STEEL)


def create():
    d=Design("ParcelExchange",471,sun=(.324,.658,.768))
    d.sky=vec((.698,.81,.961))
    d.ambient=vec((.642,.667,.694))
    d.direct=vec((.614,.507,.327))
    press=plates()
    art=press.plates
    architecture(d,art)
    conveyor(d,art)
    office(d,art)
    induction(d,art)
    parcels(d,art)
    traffic(d,art)
    existing_carts(d)
    return d,press


VIEWS = {
    "Arrival": ((4.9,1.64,-23.95),(-.246,1.991,-8.643),92),
    "Crossing": ((.173,1.655,-4.834),(-.135,1.847,5.36),94),
    "Office": ((-5.424,1.616,-7.291),(-9.65,1.782,-5.883),87),
    "Board": ((-6.061,1.635,-16.063),(-9.57,1.768,-17.737),90),
    "Scale": ((2.278,1.657,-18.217),(3.584,.795,-16.777),76),
    "Machine": ((7.278,1.623,-16.214),(10.648,1.365,-17.203),86),
    "Booth": ((.973,1.673,-21.895),(.089,1.428,-25.951),88),
    "Dock": ((1.089,1.543,-19.101),(-5.501,2.203,-26.216),90),
    "Bridge": ((1.683,1.672,-3.343),(-.949,3.019,-10.587),88)
}


def induction(d,art):
    """Barcode guns, peel-off labels and packing supplies. Leave the public collection desk free."""
    def printer(x,y,z,ticket):
        with d.at(pos=(x,y,z)):
            d.curved((0,.045,0),(.271,.089,.301),.028,BEAM,ENAMEL,2,.012)
            d.curved((0,.154,.019),(.261,.143,.256),.032,PEARL,ENAMEL,2,.015)
            d.box((0,.119,-.113),(.221,.027,.024),GRAPH,ENAMEL)
            with d.at(pos=(0,.095,-.172),pitch=-17):
                d.panel(ZERO,X*.149,Z*.106,"ffffff",PRINT,art[ticket])
            d.box((-.069,.226,-.03),(.068,.013,.034),"93f0bf",LENS)
            d.box((.076,.224,-.028),(.052,.024,.042),STEEL_BLUE,ENAMEL)
    def reader(x,y,z):
        with d.at(pos=(x,y,z),yaw=-18):
            d.curved((0,.019,0),(.123,.038,.165),.035,GRAPH,ENAMEL,2,.008)
            d.beam((0,.027,-.031),(0,.154,.043),.046,.046,RUBBER,ENAMEL)
            with d.at(pos=(0,.158,.04),pitch=10):
                d.curved(ZERO,(.092,.068,.135),.022,GRAPH,ENAMEL,2,.012)
                d.box((0,.003,-.066),(.064,.042,.016),RED,GLAZE)
                d.box((0,.036,.032),(.069,.009,.039),YELLOW,PAINT)
    with d.at("Labels and induction bench",(-9.486,0,-16.751),yaw=-90):
        d.box((0,.898,0),(2.548,.07,.694),"b99066",OAK,mapped="u")
        for x in (-1.174,1.174):
            for z in (-.253,.253):
                d.box((x,.433,z),(.071,.864,.071),BEAM,ENAMEL)
        d.box((0,.343,0),(2.423,.052,.554),STEEL_BLUE,ENAMEL)
        for x in (-.751,.754):
            d.curved((x,.523,0),(.531,.297,.396),.031,TEAL,PAINT,2)
            d.curved((x,.659,0),(.572,.059,.427),.036,TEAL,ENAMEL,2)
            d.box((x,.585,-.203),(.159,.041,.015),GRAPH,PAINT)
        printer(-.942,.933,.028,"ridge")
        reader(-.368,.933,-.031)
        for i in range(5):
            with d.at(pos=(.874,.951+.034*i,.043),yaw=d.rng.uniform(-8,10)):
                d.box(ZERO,(.356,.036,.258),"caa679",PAINT)
                d.panel((0,.0188,0),X*.346,Z*.073,"e8cfab",CLOTH)
        clipboard(d,(.205,.933,-.095),art["plan"],12)
        d.box((.176,.654,-.032),(.368,.419,.284),OCHRE,PAINT)
        d.box((.182,.654,-.185),(.11,.106,.023),BLUE,ENAMEL)
    with d.at("Driver receipts",(0,0,-26.071),yaw=180):
        printer(1.815,.783,-.519,"relay")
        reader(-1.891,.783,-.588)
        reader(.037,.783,-.543)
        for i in range(3):
            with d.at(pos=(-.535,.799+i*.032,-.585),yaw=4*i-7):
                d.box(ZERO,(.254,.031,.328),PLASTER,CLOTH)
                d.panel((0,.017,0),X*.159,Z*.11,PAPER,PRINT,art["plan"])
        d.box((0,2.125,-.237),(.142,.08,.439),STEEL_BLUE,STEEL)
        d.box((-.999,1.481,-.112),(.597,.431,.011),GRAPH,PAINT)
        d.sign((-.999,1.481,-.119),.583,.418,art["plan"],finish=PRINT)
