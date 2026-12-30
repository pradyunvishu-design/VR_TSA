"""Fabrication Workshop, bay 04. Timber tie trusses, an inspection robot and a rotating job."""
from math import pi, sin, cos, atan2, degrees, sqrt
from geometry import (Design,X,Y,Z,ZERO,OAK,STONE,CLOTH,STEEL,GLAZE,ENAMEL,PAINT,PRINT,SIGN,LENS,
                      CONCRETE,CLADDING,TILE,FRONT,EAST,SOUTH,WEST,vec)
from industrial import (staff_screen,staff_chair,clipboard,guard,cylinder,locker,work_light,
                        GRAPH,STEEL_BLUE,LIGHT,HAZARD,RUBBER,RED)
from fixtures import existing_carts,framed,mug,planter
from fabrication_print import plates,RUST,CREAM,INK,CYAN,BLUE,OIL,MARIGOLD
from site_models import workshop_kit

POPLAR="c99762"
LINSEED="936040"
OXIDE="a94130"
CHAR="333731"
PLASTER="ded3bc"
ENAMEL_GREEN="466460"
TIMBER="a77348"
ALUMINUM="a9b6b4"
CAST="787e7a"
MOSS="48645d"
HOOD="59766b"
CHALK="eadfce"
SHADE="343534"
SAFETY="d8902a"
AMBER="de8839"
BROWN="523f32"
YELLOW="eba43f"


def floor(d):
    with d.at("Workshop slab and bay lines"):
        d.panel((0,.002,-8.68),X*19.978,Z*35.164,"ada493",CONCRETE,mapped=True,tex=2.85)
        # Dark work mats and painted returns mark the actual cells. Keep the crossing aisle light.
        def mat(x,z,w,h,tone="474d47"):
            d.panel((x,.006,z),X*w,Z*h,tone,CLOTH,mapped=True)
            for side in (-1,1):
                d.panel((x,.009,z+side*(h*.5-.023)),X*w,Z*.042,SAFETY,PAINT)
                d.panel((x+side*(w*.5-.022),.009,z),X*.044,Z*h,SAFETY,PAINT)
        mat(3.34,4.32,3.337,3.377)
        mat(-4.744,4.511,5.709,2.972,"696154")
        mat(0,-18.073,2.261,3.408,"645747")
        for z in (-13.60,-19.80): mat(8.649,z,2.456,3.887)
        for z in (-12.67,-20.71): mat(-8.698,z,2.337,2.984)
        for z in (-10.069,2.254):
            d.panel((0,.011,z),X*19.879,Z*.061,CHALK,PAINT)
            for x in (-8.673,-5.21,-1.731,1.73,5.21,8.671):
                d.panel((x,.013,z-.079),X*3.142,Z*.072,"bb6536",PAINT)
        for x in (-7.467,7.367):
            d.panel((x,.012,-18.077),X*.066,Z*14.972,CHALK,PAINT)
        d.panel((4.591,.011,-5.858),X*6.419,Z*.073,CHALK,PAINT)
        d.panel((8.931,.011,-5.858),X*1.647,Z*.073,CHALK,PAINT)


def roof(d):
    with d.at("Trussed timber roof"):
        for side in (-1,1):
            d.panel((side*4.982,5.826,-8.656),-X*9.968+Y*side*1.562,Z*35.244,
                    "dad2ba",PAINT,mapped=True)
            for i in range(1,6):
                x=i*side*1.72
                d.box((x,6.511-i*.270,-8.627),(.141,.171,35.233),TIMBER,OAK)
        d.box((0,6.443,-8.683),(.361,.269,35.24),TIMBER,OAK)
        for z in (-25.043,-19.455,-13.869,-8.281,-2.693,2.895,8.483):
            d.box((0,4.757,z),(19.889,.189,.178),LINSEED,OAK)
            d.box((0,5.523,z),(.151,1.554,.166),LINSEED,OAK)
            for side in (-1,1):
                d.beam((0,6.351,z),(side*9.872,4.815,z),.209,.238,TIMBER,OAK)
                d.beam((0,4.833,z),(side*4.032,5.681,z),.113,.121,LINSEED,OAK)
                d.beam((side*3.989,5.633,z),(side*6.442,4.855,z),.101,.113,LINSEED,OAK)
                d.rod((side*4.011,4.696,z),(side*4.011,5.697,z),.023,CHAR,STEEL)
                for a in (-1,1):
                    d.box((side*4.013,4.788,z+.096*a),(.231,.323,.023),CHAR,STEEL)
                    d.box((side*9.502,4.802,z+.107*a),(.616,.286,.032),CHAR,STEEL)
            for a in (-1,1):
                d.box((0,4.824,z+.106*a),(.257,.397,.034),CHAR,STEEL)
        # Cross-shop dust collection. The ducts run at the edges, clear of the fan swept volumes.
        for x,tone,height,r in ((-7.111,"878e82",4.14,.217),(7.511,OXIDE,4.371,.089)):
            d.rod((x,height,-26.201),(x,height,8.898),r,tone,STEEL,12)
            for k in range(11):
                z=7.293-k*3.171
                d.rod((x,height,z-.045),(x,height,z+.045),r+.031,CHAR,STEEL,11)
                d.rod((x,height,z),(x,6.595-.158*abs(x),z),.014,CHAR,STEEL,5)
        for x in (-4.316,4.317):
            for z in (-22.72,-17.603,-11.654,-5.876,.021,5.872):
                with d.at(pos=(x,4.063,z),yaw=90):
                    work_light(d,ZERO,2.737,"fff6df")
                    for s in (-1,1):
                        d.rod((s*1.061,0,0),(s*1.061,1.839,0),.011,CHAR,STEEL,5)
                    d.lamp((0,-.106,0),5.43,.512,"ffe9c2")
        for name,z in (("South",-21.878),("North",-5.413)):
            with d.at(pos=(.18,4.107,z)):
                d.rod(ZERO,(0,2.405,0),.029,CHAR,STEEL)
                d.turn(ZERO,((.109,-.113),(.19,-.06),(.18,.091),(.112,.156)),ENAMEL_GREEN,STEEL,12)
                with d.at("Rotor "+name):
                    for i in range(5):
                        with d.at(yaw=i*72,roll=6):
                            d.box((.643,0,0),(1.223,.016,.054),CHAR,STEEL)
                            d.curved((1.027,.003,0),(.987,.034,.153),.044,"8a9a91",STEEL,2,.006)
                            d.box((1.482,.004,0),(.055,.037,.144),SAFETY,ENAMEL)


def envelope(d,art):
    with d.at("Painted workshop brick and steel"):
        for x in (-9.892,9.892):
            side=1 if x>0 else -1
            # Full-height openings for the supervisor office and the sealed robot lab.
            spans=((-26.238,-8.16),(-1.079,8.879)) if side<0 else ((-26.238,-4.656),(2.522,8.879))
            for z0,z1 in spans:
                for y,h,tone,material in ((.661,1.322,MOSS,TILE),(2.266,1.888,PLASTER,TILE)):
                    d.panel((x,y,(z0+z1)*.5),-Z*side*(z1-z0),Y*h,tone,material,mapped=True,tex=.781)
                for y,h,tone in ((.098,.196,CHAR),(1.347,.067,CHALK),(1.423,.066,OXIDE)):
                    d.box((x-side*.031,y,(z0+z1)*.5),(.063,h,z1-z0),tone,PAINT)
            for y,h,tone in ((3.264,.136,BROWN),(4.868,.407,PLASTER)):
                d.box((x,y,-8.651),(.143,h,35.156),tone,PAINT)
            d.box((x,3.957,-8.668),(.084,.048,35.164),CHAR,ENAMEL)
            with d.at("Glass workshop clerestories"):
                d.panel((x,3.98,-8.665),-Z*side*35.169,Y*1.455,"e9edeb",GLAZE)
            for i in range(23):
                z=-26.187+1.59*i
                d.box((x,3.945,z),(.173,1.566,.074),CHAR,STEEL)
            for i in range(6):
                z=-24.749+i*5.82
                with d.at(pos=(side*17.25,0,z)):
                    d.box((0,1.971,0),(2.981,3.953,5.64),d.rng.choice(("9a7e6b","a59b88","897e77")),TILE)
                    d.box((0,3.978,0),(3.118,.116,5.893),"554e47",STEEL)
                    for k in range(3):
                        d.box((-side*1.501,3.398,-1.768+k*1.842),(.052,.834,1.361),"789093",GLAZE)
        for z,front in ((8.856,1),(-26.193,-1)):
            d.panel((0,1.622,z),X*front*19.864,Y*3.244,"b67453",TILE,mapped=True,tex=.731)
            d.panel((0,4.115,z),X*front*19.878,Y*1.81,PLASTER,TILE,mapped=True,tex=.751)
            d.face(((0,6.655,z),(9.981*front,4.98,z),(-9.981*front,4.98,z)),PLASTER,PAINT)
            for y,h,tone in ((.169,.337,CHAR),(3.257,.133,BROWN)):
                d.box((0,y,z-front*.017),(19.868,h,.163),tone,STEEL)
            for i in range(-3,4):
                x=i*3.014
                d.box((x,1.676,z-front*.04),(.17,3.351,.099),"ae6c48",TILE,tex=.719)
        # The existing location name is visible at the end of the assembly aisle.
        d.box((0,3.927,8.721),(6.704,1.247,.149),OXIDE,PAINT)
        d.sign((0,3.927,8.641),6.472,1.151,art["shop"])
        for x in (-2.159,2.159):
            d.rod((x,3.424,-10.735),(x,6.254,-10.735),.018,CHAR,STEEL)
        d.box((0,3.239,-10.735),(5.162,1.073,.127),INK,PAINT)
        d.sign((0,3.239,-10.806),5.089,1.032,art["assembly"])
        d.sign((0,3.239,-10.664),5.089,1.032,art["assembly"],SOUTH)
        for x,z,r in ((-9.657,-10.832,-90),(-9.743,1.139,-90),(9.686,-9.676,90),(9.681,5.772,90)):
            cylinder(d,(x,.032,z),r)


def fastener(d,x,y,z,r=.015,tone=ALUMINUM):
    d.turn((x,y,z),((r,.0),(r,r*.7),(r*.82,r*.83)),tone,STEEL,6,smooth=False)


def riser(d,x,y,z,scale,yaw=0):
    """Poly Haven's vise handle reaches below its foot by 85.59 mm at file scale."""
    with d.at(pos=(x,y,z),yaw=yaw):
        plate=.08559*scale
        d.curved((0,plate*.5,.0167*scale),(.268*scale,plate,.268*scale),.026,
                 STEEL_BLUE,STEEL,2,.008)
        for u in (-1,1):
            for v in (-1,1):
                fastener(d,.106*u*scale,plate,(.0167+.105*v)*scale,.013)


def cabinet(d,pos,width,height=.879,tone=OXIDE):
    with d.at(pos=pos):
        d.box((0,.06,0),(width-.065,.119,.621),CHAR,PAINT)
        d.curved((0,height*.5+.027,0),(width,height-.054,.695),.035,tone,ENAMEL,2,.012)
        h=(height-.133)*.2
        for i in range(5):
            y=height-.072-h*(i+.5)
            d.box((0,y,-.356),(width-.055,h-.013,.031),tone,ENAMEL)
            d.box((0,y+h*.3,-.39),(width-.112,.029,.042),ALUMINUM,STEEL)
            if i<3:
                d.box((-width*.311,y-.01,-.375),(.095,.035,.011),SHADE,PAINT)
                d.box((-width*.311,y-.01,-.381),(.074,.023,.004),CREAM,CLOTH)


def bench(d,pos,width,depth,top,tone,storage=True,yaw=0):
    with d.at(pos=pos,yaw=yaw):
        d.box((0,top-.071,0),(width,.141,depth),POPLAR,OAK,mapped="u")
        d.box((0,top-.127,0),(width+.016,.033,depth+.017),LINSEED,OAK)
        for s in (-1,1):
            x=s*(width*.5-.106)
            for a in (-1,1):
                z=a*(depth*.5-.092)
                d.box((x,top*.449,z),(.095,top*.879,.095),tone,STEEL)
                d.box((x,.051,z),(.123,.102,.127),CHAR,ENAMEL)
                for row in range(4):
                    d.box((x,.33+.12*row,z-.052),(.026,.024,.005),CHAR,PAINT)
            d.box((x,.234,0),(.087,.074,depth-.147),tone,STEEL)
        d.box((0,.244,0),(width-.181,.055,depth-.114),CAST,STEEL)
        if storage:
            cabinet(d,(-width*.5+.558,.011,0),.797,top-.156,tone)


def hex_tool(d, size):
    """An open-ended spanner hanging by the upper jaw."""
    d.box((0,-size*.42,0),(size*.101,size*.815,size*.065),ALUMINUM,STEEL)
    for y,s in ((0,1),(-size*.819,-1)):
        d.rod((0,y,-size*.038),(0,y,size*.038),size*.109,CAST,STEEL,8)
        for k in (-1,1):
            d.beam((0,y,0),(k*size*.141,y+s*size*.112,0),size*.069,size*.071,ALUMINUM,STEEL)
            d.beam((k*size*.141,y+s*size*.112,0),(k*size*.148,y+s*size*.206,0),size*.069,size*.071,ALUMINUM,STEEL)


def hanging_tools(d, center, count, variant):
    for i in range(count):
        span=.201
        with d.at(pos=(center[0]+(i-(count-1)*.5)*span,center[1],center[2])):
            kind=(i+variant)%8
            tone=(MARIGOLD,INK,OXIDE)[i%3]
            d.rod((0,.011,.069),(0,.011,-.025),.012,CAST,STEEL,5)
            if kind<3:
                hex_tool(d,.422-.065*kind)
            elif kind==3:
                d.rod((0,-.373,0),(0,.043,0),.019,POPLAR,OAK,8)
                d.box((0,.021,0),(.166,.061,.067),CAST,STEEL)
                d.box((.062,.021,0),(.052,.084,.079),ALUMINUM,STEEL)
            elif kind==4:
                d.rod((0,-.076,-.013),(0,-.076,.012),.032,CAST,STEEL)
                for s in (-1,1):
                    d.beam((s*.026,.036,0),(-s*.031,-.192,0),.026,.023,CAST,STEEL)
                    d.rod((-s*.027,-.165,0),(-s*.052,-.312,0),.018,OXIDE,ENAMEL,6)
            else:
                d.turn((0,-.304,0),((.008,0),(.009,.166),(.018,.167),(.024,.215),
                                     (.025,.298),(.018,.32)),tone,ENAMEL,7)
                d.rod((0,-.327,0),(0,-.129,0),.009,ALUMINUM,STEEL,6)
                d.box((0,-.001,0),(.05,.014,.051),CHAR,ENAMEL)


def pegboard(d,pos,w,h,art,tag,yaw=0,tone=HOOD,variant=0):
    with d.at(pos=pos,yaw=yaw):
        d.box(ZERO,(w,h,.081),tone,PAINT,mapped="s")
        for s in (-1,1):
            d.box((s*(w*.5-.023),0,-.053),(.046,h,.071),BROWN,STEEL)
            d.box((0,s*(h*.5-.016),-.043),(w,.041,.091),POPLAR,OAK)
        for row in range(int((h-.086)/.128)):
            for i in range(int((w-.032)/.126)):
                d.panel((.126*i+.118-w*.5,.128*row+.089-h*.5,-.042),X*.021,Y*.022,INK,PAINT)
        n=int((w-.157)/.21)
        hanging_tools(d,(0,.219,-.101),n,variant)
        d.box((0,-h*.375,-.104),(w-.085,.05,.189),LIGHT,STEEL)
        if tag:
            d.sign((0,h*.387,-.045),.337,.153,art[tag],finish=PRINT)
        d.box((0,h*.47,-.173),(w+.123,.067,.38),tone,ENAMEL)
        d.box((0,h*.47-.04,-.289),(w-.089,.024,.06),"fff3cd",LENS)
        d.lamp((0,h*.47-.094,-.257),1.618,.523,"ffe9bc")


def parts_bin(d,pos,tone,w=.262):
    with d.at(pos=pos):
        d.box((0,.026,0),(w,.044,.313),tone,ENAMEL)
        d.box((0,.101,.146),(w,.194,.036),tone,ENAMEL)
        d.box((0,.063,-.138),(w,.11,.036),tone,ENAMEL)
        for x in (-w*.453,w*.453):
            d.box((x,.091,0),(.025,.164,.313),tone,ENAMEL)
        d.box((0,.072,-.159),(w*.471,.038,.008),CREAM,PAINT)
        for i in range(3):
            d.rod((-.065,.075+.019*i,.031*i),(.047,.075+.019*i,-.039*i),.018,CAST,STEEL,6)


def fitting(d,art):
    with d.at("Bench and tool issue"):
        bench(d,(-4.15,0,4.75),3.75,1.26,.97,ENAMEL_GREEN)
        riser(d,-3.15,.97,4.39,.25/.28523,140)
        # A ledge extends the original timber bench under its existing side cabinet.
        d.box((-2.774,.293,4.773),(.932,.036,.791),TIMBER,OAK)
        for x in (-5.798,-2.577):
            d.box((x,1.77,5.291),(.073,1.677,.094),ENAMEL_GREEN,STEEL)
        d.box((-4.24,1.28,5.211),(1.855,.489,.184),STEEL_BLUE,STEEL)
        with d.at("Proxy Runtime hook board"):
            d.box((-4.24,1.26,5.10),(1.75,.5,.045),ENAMEL_GREEN,ENAMEL)
        pegboard(d,(-4.186,2.016,5.296),3.344,.965,art,None,yaw=0,variant=2)
        d.box((-4.15,2.715,5.276),(1.816,.551,.094),OIL,PAINT)
        d.sign((-4.15,2.715,5.225),1.575,.492,art["fit"])
        parts_bin(d,(-5.644,.974,5.066),MARIGOLD)
        parts_bin(d,(-5.321,.974,5.066),OXIDE)
    with d.at("East assembly stations"):
        for i,z in enumerate((-13.60,-19.80)):
            bench(d,(9.21,0,z),3.044,1.239,1.02,OXIDE if i else ENAMEL_GREEN,yaw=90)
            riser(d,9.12,1.02,z-.44,.30/.28523)
            pegboard(d,(9.759,1.813,z),2.934,1.362,art,"A-0"+str(i+1),90,
                     variant=3*i,tone=HOOD if i else "83523a")
            with d.at(pos=(9.21,1.021,z),yaw=90):
                for j in range(3):
                    parts_bin(d,(-1.149+.306*j,0,.208),(OXIDE,OIL,BLUE)[j])
                clipboard(d,(-.363,0,-.333),art["plan"],-8)
                with d.at(pos=(.977,.022,-.211),yaw=-38,pitch=90):
                    hex_tool(d,.265)
        framed(d,(9.753,2.139,-16.654),1.436,1.626,art["eyes"],yaw=90,edge=BROWN)
    with d.at("Assembly island"):
        bench(d,(0,0,-18),2.263,1.209,.98,OXIDE,True,90)
        riser(d,0,.98,-18.48,.32/.28523)
        d.box((0,.984,-17.32),(.552,.008,.389),"e6dfcb",PAINT)
        d.panel((0,.989,-17.32),X*.54,Z*.378,"ffffff",PRINT,art["plan"])
        for x in (-.412,.413):
            d.box((x,.679,-18.867),(.313,.333,.301),MOSS,ENAMEL)
        for i in range(4):
            d.rod((-.49+.082*i,.997,-18.989),(-.49+.082*i,.997,-18.558),.016,ALUMINUM,STEEL)


def drill_cell(d,art,tag,pos,yaw,width,top):
    """Isolated machine. The spanner pickup remains on the *outside* of the transparent guard."""
    with d.at(pos=pos,yaw=yaw):
        depth=1.275 if tag=="D-04" else 1.161
        bench(d,ZERO,width,depth,top,HOOD)
        height=1.397 if tag=="D-04" else 1.519
        half=width*.5-.099
        front=-.434 if tag=="D-04" else -.427
        back=.556 if tag=="D-04" else .483
        for side in (-1,1):
            x=side*half
            for z in (front,back):
                d.box((x,top+.5*height,z),(.054,height,.059),SAFETY,ENAMEL)
            for y in (top+.034,top+height-.034):
                d.box((x,y,(front+back)*.5),(.069,.067,back-front),SAFETY,ENAMEL)
            for row in range(1,6):
                d.rod((x,top+.2*row,front),(x,top+.2*row,back),.009,STEEL_BLUE,STEEL,5)
        for z in (front,back):
            for y in (top+.026,top+height):
                d.box((0,y,z),(width-.119,.062,.076),SAFETY,ENAMEL)
        d.box((0,top+.5*height,back),(width-.186,height,.031),MOSS,PAINT,mapped="s")
        with d.at("Glass drill guards"):
            d.panel((0,top+height*.5,front),X*(width-.188),Y*height,"e6efe8",GLAZE)
            d.panel((0,top+height,(front+back)*.5),X*(width-.181),Z*(back-front),"d6e4da",GLAZE)
            for side in (-1,1):
                d.panel((half*side,top+.5*height,(front+back)*.5),Z*(back-front)*side,Y*height,"dae5df",GLAZE)
        # Hardware makes the front clear panel legible in VR.
        for y in (top+.216,top+height-.154):
            d.box((-half+.136,y,front-.036),(.261,.042,.063),CAST,STEEL)
            d.rod((-half+.032,y-.051,front-.047),(-half+.032,y+.051,front-.047),.022,CHAR,STEEL)
        d.box((half-.074,top+.21,front-.077),(.171,.315,.143),SAFETY,ENAMEL)
        d.rod((half-.074,top+.219,front-.159),(half-.074,top+.219,front-.183),.061,GRAPH,STEEL)
        d.rod((half-.074,top+.219,front-.183),(half-.074,top+.219,front-.216),.049,RED,GLAZE,10)
        d.box((half-.151,top+.466,front-.043),(.225,.095,.049),RED,ENAMEL)
        d.sign((half-.151,top+.466,front-.071),.221,.071,art["tag"],finish=PRINT)
        # Small padlock, shackle and service tag. The isolator is on the closed side.
        for dx in (-.02,.02):
            d.rod((half-.191+dx,top+.25,front-.137),(half-.191+dx,top+.351,front-.137),
                  .007,ALUMINUM,STEEL,6)
        d.rod((half-.211,top+.35,front-.137),(half-.171,top+.35,front-.137),.007,ALUMINUM,STEEL)
        d.curved((half-.191,top+.257,front-.137),(.079,.083,.046),.012,OXIDE,ENAMEL,2,.004)
        d.rod((half-.171,top+.338,front-.137),(half-.084,top+.338,front-.119),.008,CAST,STEEL)
        for side in (-1,1):
            for i in range(3):
                with d.at(pos=(side*(half-.125-i*.068),top+height-.117,front-.007),roll=34):
                    d.panel(ZERO,X*.025,Y*.11,CHALK,PAINT)
        d.sign((-.547,top+height-.156,front-.024),.432,.209,art[tag],finish=PRINT)
        d.box((0,top+height-.092,.199),(.941,.038,.105),"fff3ce",LENS)
        d.lamp((0,top+height-.16,.012),1.776,.556,"ffe9cc")
        d.rod((0,top+height+.08,.29),(0,3.127,.29),.088,ALUMINUM,STEEL,12)
        d.turn((0,top+height,.29),((.241,0),(.234,.053),(.098,.207)),CAST,STEEL,12)
        for i in (-1,1):
            d.box((i*.641,top-.211,front-.026),(.332,.051,.062),CHAR,ENAMEL)


def machinery(d,art):
    with d.at("North drilling cell"):
        drill_cell(d,art,"D-04",(3.34,0,4.46),0,2.56,.97)
        d.rod((3.34,3.125,4.75),(3.34,4.931,4.75),.088,ALUMINUM,STEEL,12)
        d.turn((3.34,4.912,4.75),((.089,0),(.141,.043),(.132,.143)),CAST,STEEL,12)
        d.rod((3.34,4.881,4.75),(3.34,6.051,4.75),.091,CAST,STEEL,12)
        d.box((3.34,2.781,4.527),(1.547,.491,.104),RUST,ENAMEL)
        d.box((3.34,2.781,4.633),(.287,.109,.177),CHAR,STEEL)
        d.sign((3.34,2.781,4.471),1.497,.438,art["tag"])
        parts_bin(d,(3.85,.273,4.366),STEEL_BLUE,.301)
        parts_bin(d,(4.222,.273,4.354),OXIDE,.299)
        d.lamp((3.047,1.761,3.959),1.197,.527,"dfffef")
    with d.at("West drilling cells"):
        for i,z in enumerate((-12.67,-20.71)):
            drill_cell(d,art,("D-05","D-06")[i],(-9.16,.0,z),-90,2.23,1.02)
            d.rod((-9.45,3.12,z),(-9.45,4.142,z),.088,CAST,STEEL,11)
            d.rod((-9.45,4.142,z),(-7.108,4.142,z),.088,CAST,STEEL,11)
            d.ovoid((-9.45,4.142,z),(.108,.108,.108),ALUMINUM,STEEL,9,4)
            d.box((-9.811,1.847,z),(.098,1.683,2.64),OXIDE,PAINT)
        framed(d,(-9.77,1.975,-18.442),.899,1.02,art["isolate"],yaw=-90,edge=CHAR)
        framed(d,(-9.77,1.975,-14.805),.899,1.02,art["eyes"],yaw=-90,edge=CHAR)
        framed(d,(-9.757,2.804,-16.664),2.155,.623,art["parts"],yaw=-90,edge=CHAR)


def ear_defenders(d):
    # The steel headband bridges two padded ear cups.
    for s in (-1,1):
        d.rod((s*.109,-.161,0),(s*.109,.014,0),.007,CAST,STEEL,6)
        d.ovoid((s*.112,-.17,0),(.035,.073,.053),MARIGOLD,ENAMEL,9,6)
        d.ovoid((s*.084,-.171,0),(.024,.067,.052),RUBBER,CLOTH,9,5)
        d.rod((s*.103,0,0),(s*.059,.059,0),.011,GRAPH,ENAMEL,6)
    d.rod((-.063,.057,0),(.063,.057,0),.016,RUBBER,CLOTH)


def glasses(d):
    for s in (-1,1):
        with d.at(pos=(s*.045,0,0),yaw=-s*14):
            d.curved((0,-.004,0),(.088,.054,.017),.008,"9ac1bd",GLAZE,2,.004)
            d.box((0,.024,.0),(.092,.008,.022),GRAPH,ENAMEL)
            d.rod((s*.04,.022,0),(s*.04,.006,.118),.006,GRAPH,ENAMEL,5)
    d.rod((-.015,.013,0),(.015,.013,0),.009,GRAPH,STEEL,6)


def protective_gear(d,art):
    with d.at("Safety equipment", (6.298,0,-25.683),yaw=180):
        locker(d,(-1.746,0,-.025),4,ENAMEL_GREEN)
        locker(d,(1.745,0,-.024),4,ENAMEL_GREEN)
        d.box((0,1.099,.067),(1.821,2.109,.085),BROWN,PAINT)
        for h in (.217,.628,1.157,1.493,2.103):
            d.box((0,h,-.166),(1.874,.049,.46),POPLAR,OAK)
        for i in range(5):
            x=-.704+i*.354
            with d.at(pos=(x,1.218,-.294),yaw=4*(i-2)):
                glasses(d)
            with d.at(pos=(x,1.933,-.206)):
                d.rod((0,.046,.241),(0,.046,-.016),.017,ALUMINUM,STEEL)
                ear_defenders(d)
            with d.at(pos=(x,.654,-.175),yaw=i*3):
                d.turn(ZERO,((.148,.002),(.148,.019),(.132,.029),(.116,.106),
                             (.078,.151),(.028,.157)),MARIGOLD if i<3 else CHALK,GLAZE,12)
                d.box((0,.153,0),(.061,.018,.091),MARIGOLD if i<3 else CHALK,ENAMEL)
        for i in (-1,0,1):
            parts_bin(d,(i*.503,.247,-.185),BLUE,.429)
        framed(d,(0,2.691,.288),4.251,1.042,art["equipment"],edge=CHAR)
        work_light(d,(0,2.081,-.398),1.806)
        d.lamp((0,1.947,-.45),2.296,.723,"fff0d9")
    with d.at("South tool crib"):
        for i,x in enumerate((-7.4,-5.5)):
            pegboard(d,(x,1.956,-26.04),1.694,1.437,art,None,180,
                     variant=4*i,tone=(MOSS,HOOD)[i])
            d.lamp((x,1.764,-24.592),2.598,.483,"ffebd1")
        framed(d,(-6.478,3.153,-26.036),3.427,.856,art["crib"],yaw=180,edge=BROWN)


def storage(d,art):
    with d.at("Timber and tube storage",(-9.256,0,5.113),yaw=-90):
        for x in (-2.487,0,2.491):
            d.box((x,1.258,.381),(.098,2.523,.122),ENAMEL_GREEN,STEEL)
            for y in (.176,.788,1.411,2.017):
                d.box((x,y,0),(.153,.105,.927),SAFETY,ENAMEL)
                d.box((x,y+.109,-.401),(.113,.153,.09),SAFETY,ENAMEL)
        for j,y in enumerate((.231,.842,1.466,2.071)):
            if j%2==0:
                for n in range(4):
                    d.box((.093-.09*n,y+.052+n*.102,-.101+.044*n),
                          (5.228+.169*n,.102,.308),d.rng.choice((POPLAR,TIMBER,LINSEED)),OAK)
            else:
                for n in range(6):
                    length=5.44+.183*sin(n*3)
                    a=(length*.5,y+.074+.132*(n//3),-.273+.161*(n%3))
                    b=(-length*.5,a[1],a[2])
                    d.rod(a,b,.071,ALUMINUM if n<3 else CAST,STEEL,10)
                    for q in (a,b):
                        d.rod(q,(q[0]+.007*(1 if q[0]>0 else -1),q[1],q[2]),.05,CHAR,PAINT,9)
        framed(d,(0,2.916,.341),2.978,.662,art["store"],edge=CHAR)
        guard(d,(0,0,-.516),5.516,tone=SAFETY,height=.674)


def bracket(d,pos,yaw=0,scale=1):
    """Simple folded job referenced in the shop drawing and on the trail sign."""
    with d.at(pos=pos,yaw=yaw):
        d.box((0,.078*scale,0),(.09*scale,.156*scale,.011*scale),LIGHT,STEEL)
        d.box((0,.126*scale,-.09*scale),(.057*scale,.03*scale,.18*scale),CAST,STEEL)
        d.beam((0,.033*scale,-.004*scale),(0,.114*scale,-.114*scale),
               .011*scale,.018*scale,ALUMINUM,STEEL)
        for x in (-.029,.029):
            for y in (.024,.135):
                d.rod((x*scale,y*scale,.006*scale),(x*scale,y*scale,-.008*scale),.005*scale,CHAR,STEEL,6)


def robot(d,art):
    # Articulated pantograph, centres shared with VenueMotion. The terminal gauge hangs plumb.
    a=vec((11.468,1.18,.651))
    b=vec((11.468,2.063,.251))
    c=vec((11.468,1.816,-.846))
    def disc(center,r,tone):
        d.rod(center-X*.205,center+X*.205,r,tone,ENAMEL,16)
        d.rod(center-X*.229,center-X*.206,r*.79,GRAPH,STEEL,16)
        d.rod(center-X*.236,center-X*.224,r*.46,LIGHT,STEEL,12)
        for i in range(6):
            pt=center+(Y*cos(i*pi/3)+Z*sin(i*pi/3))*r*.587
            d.rod(pt-X*.244,pt-X*.221,.012,LIGHT,STEEL,6)
    with d.at("Inspection fixture"):
        d.turn((a[0],.007,a[2]),((.538,0),(.538,.068),(.409,.157),(.409,.702),(.441,.721),
                                  (.441,.791)),GRAPH,ENAMEL,14)
        d.turn((a[0],.8,a[2]),((.364,0),(.364,.046),(.304,.198),(.216,.341)),AMBER,ENAMEL,14)
        for i in range(7):
            fastener(d,a[0]+.481*cos(i*.897),.078,a[2]+.481*sin(i*.897),.029)
        d.box((11.475,.39,-.864),(1.022,.781,1.418),OIL,PAINT)
        d.box((11.475,.797,-.864),(1.075,.067,1.422),LIGHT,STEEL)
        for j in range(3):
            z=-.524-j*.312
            d.box((11.448,.86,z),(.409,.054,.259),MOSS,ENAMEL)
            bracket(d,(11.468,.887,z),yaw=90)
        d.sign((10.954,.627,-.871),.472,.186,art["P-110"],WEST,finish=PRINT)
    with d.at("Robot upper arm"):
        disc(a,.224,AMBER)
        d.rod(a,b,.177,AMBER,ENAMEL,9,.155)
        d.beam(a-X*.164,b-X*.147,.068,.078,AMBER,ENAMEL)
        d.rod(a+Z*.182,b+Z*.165,.036,GRAPH,STEEL,8)
        d.rod(a+Z*.183,a+(b-a)*.57+Z*.176,.059,CHAR,ENAMEL,8)
    with d.at("Robot forearm"):
        disc(b,.207,AMBER)
        d.rod(b,c,.146,AMBER,ENAMEL,9,.092)
        d.rod(b+Y*.127,c+Y*.111,.028,CHAR,CLOTH,7)
        d.rod(b-X*.138,c-X*.089,.031,AMBER,STEEL,7)
        d.rod(b+(c-b)*.408,b+(c-b)*.56,.137,GRAPH,STEEL,9)
    with d.at("Robot probe"):
        disc(c,.144,GRAPH)
        d.turn(c,((.086,-.392),(.107,-.375),(.107,-.141),(.099,-.107)),SAFETY,ENAMEL,12)
        d.rod(c-Y*.421,c-Y*.375,.101,GRAPH,STEEL,12)
        d.rod(c-Y*.566,c-Y*.406,.041,ALUMINUM,STEEL,9)
        d.rod(c-Y*.591,c-Y*.531,.052,"74e4ce",LENS,9)
        d.rod(c-Y*.607,c-Y*.583,.036,CHAR,ENAMEL,8)


def inspection_window(d,art):
    with d.at("Inspection lab"):
        # View from the main aisle looking east. The sealed screen is the original room boundary.
        d.box((11.632,.02,-1.065),(3.758,.104,7.283),CAST,CONCRETE,mapped="u")
        d.box((11.632,3.202,-1.065),(3.758,.12,7.283),PLASTER,PAINT,mapped="d")
        d.box((13.47,1.596,-1.065),(.157,3.285,7.384),MOSS,TILE,mapped="w",tex=.743)
        for z in (-4.651,2.513):
            d.box((11.636,1.597,z),(3.675,3.199,.117),PLASTER,PAINT)
        for i in range(3):
            z=-3.556+2.413*i
            with d.at(pos=(11.352,2.983,z),yaw=90):
                work_light(d,ZERO,1.847,"ebf9fa")
                d.lamp((0,-.158,0),3.146,.916,"dff6ff")
        for z in (-3.25,-2.09,1.687):
            with d.at(pos=(12.942,0,z),yaw=90):
                cabinet(d,ZERO,.944,.898,STEEL_BLUE)
                parts_bin(d,(0,.904,0),MARIGOLD,.436)
        framed(d,(13.321,1.959,-.33),1.968,1.379,art["plan"],yaw=90,edge=CHAR)
        for y,h,tone in ((.423,.846,ENAMEL_GREEN),(3.003,.443,INK)):
            d.box((9.844,y,-1.067),(.191,h,7.228),tone,PAINT)
        # Mullions divide the screen, with the full robot stroke visible in the centre pane.
        for z in (-4.622,-2.408,1.347,2.492):
            d.box((9.831,1.85,z),(.165,2.141,.106),CHAR,STEEL)
            d.box((9.729,1.853,z),(.064,2.094,.044),SAFETY,ENAMEL)
        for y in (.856,2.803):
            d.box((9.821,y,-1.067),(.198,.091,7.241),CHAR,STEEL)
            d.box((9.719,y,-1.068),(.017,.037,7.226),MARIGOLD,ENAMEL)
        with d.at("Glass observation window"):
            d.panel((9.815,1.85,-1.071),-Z*7.181,Y*2.112,"dce8ef",GLAZE)
        d.sign((9.734,3.029,-.019),2.318,.419,art["visitor"],WEST)
        d.box((9.683,1.551,1.979),(.231,.768,.936),INK,ENAMEL)
        d.sign((9.561,1.551,1.979),.813,.586,art["machine"],WEST)
        d.box((9.621,1.121,1.978),(.255,.138,.871),ENAMEL_GREEN,ENAMEL)
        d.sign((9.744,.546,-.27),1.989,.481,art["robot"],WEST)
    robot(d,art)


def office(d,art):
    with d.at("Supervisor office",(-9.894,0,-4.619),yaw=-90):
        d.box((0,1.644,3.219),(7.347,3.301,.122),PLASTER,PAINT,mapped="s")
        d.box((0,3.206,1.631),(7.165,.094,3.349),CHALK,PAINT)
        d.box((0,.011,1.631),(7.165,.04,3.349),TIMBER,OAK)
        for x in (-3.527,3.527):
            d.box((x,1.605,1.528),(.077,3.224,3.225),PLASTER,TILE)
        d.box((0,.456,0),(7.14,.911,.131),BROWN,PAINT)
        d.box((0,2.856,0),(7.115,.745,.131),OIL,PAINT)
        d.sign((.247,2.866,-.072),2.723,.657,art["office"])
        d.box((2.667,1.164,-.123),(1.273,2.323,.151),ENAMEL_GREEN,ENAMEL)
        d.box((2.667,1.61,-.203),(.852,.841,.033),CHAR,ENAMEL)
        d.box((2.667,1.61,-.229),(.786,.765,.031),"8bb0b4",GLAZE)
        d.box((2.179,1.049,-.24),(.072,.246,.121),ALUMINUM,STEEL)
        for x in (-3.498,-1.647,.181,2.013,3.412):
            d.box((x,1.679,-.006),(.078,1.695,.109),TIMBER,OAK)
        for y in (.922,2.462):
            d.box((0,y,0),(7.123,.069,.142),TIMBER,OAK)
        with d.at("Glass office"):
            d.panel((0,1.624,.051),X*7.086,Y*1.786,"dededa",GLAZE)
        for x in (-2.227,1.53):
            work_light(d,(x,3.023,1.731),1.917)
            d.lamp((x,2.908,1.736),4.235,.861,"ffebc5")
        framed(d,(-.42,1.948,3.13),1.993,1.397,art["plan"],edge=BROWN)
        d.box((.196,.739,.636),(3.015,.068,.858),POPLAR,OAK)
        for x in (-.957,1.41):
            cabinet(d,(x,0,.694),.593,.708,HOOD)
        staff_chair(d,.056,1.456,180)
        staff_screen(d,(.056,.774,.558),art["plan"],180)
        planter(d,-2.884,0,1.453,1.691,MOSS)
        locker(d,(-2.249,0,2.784),5,MOSS)
        d.box((-1.006,.737,-.374),(3.371,.089,.681),TIMBER,OAK,mapped="u")
        for x in (-2.464,.459):
            d.box((x,.362,-.366),(.083,.723,.554),CHAR,STEEL)
        staff_chair(d,-1.469,-1.328,0,OXIDE)
        staff_screen(d,(-1.469,.783,-.351),art["plan"])
        mug(d,-.783,.782,-.417,MOSS)
        clipboard(d,(-.291,.782,-.416),art["plan"],8)
        d.lamp((-1.411,2.522,-.482),3.018,.557,"ffedc6")
        framed(d,(-2.951,1.672,-.103),.596,.679,art["eyes"],edge=CHAR)


def jointed_lamp(d,pos,yaw):
    with d.at(pos=pos,yaw=yaw):
        d.turn(ZERO,((.095,0),(.092,.027),(.043,.055)),MOSS,ENAMEL,10)
        a,b,c=(0,.042,0),(-.18,.383,0),(.116,.503,0)
        for s in (-1,1):
            offset=Z*s*.023
            d.rod(vec(a)+offset,vec(b)+offset,.009,CAST,STEEL,7)
            d.rod(vec(b)+offset,vec(c)+offset,.009,CAST,STEEL,7)
        d.rod(vec(b)-Z*.038,vec(b)+Z*.038,.029,MOSS,ENAMEL)
        with d.at(pos=c,roll=17):
            d.turn(ZERO,((.084,-.128),(.089,-.121),(.049,-.025),(.032,.006)),OXIDE,ENAMEL,12)
            d.rod((0,-.139,0),(0,-.122,0),.074,"fff2c5",LENS,12)
            d.lamp((0,-.145,0),.986,.742,"ffda93")


def drawing(d,art):
    with d.at("Drawing office",(0,0,-25.675),yaw=180):
        d.box((0,.727,.006),(4.714,.073,.813),POPLAR,OAK,mapped="u")
        for x in (-2.233,2.233,0):
            d.box((x,.362,0),(.081,.725,.713),CHAR,ENAMEL)
        for i,x in enumerate((-1.061,1.061)):
            staff_chair(d,x,-1.003,0,ENAMEL_GREEN)
            jointed_lamp(d,(x-.733,.764,.142),-22)
            with d.at(pos=(x,.765,-.064),yaw=-9+i*14):
                d.panel((0,.002,0),X*.591,Z*.414,"ffffff",PRINT,art["plan"])
                d.rod((.298,.008,-.143),(.271,.008,.054),.007,"c37623",OAK,5)
            for n in range(2):
                y=.782+.001*n
                z=.245+n*.047
                d.rod((x-.318,y,z),(x+.376,y,z),.021,CREAM,CLOTH,10)
            bracket(d,(x+.462,.764,.039),yaw=-15,scale=1.4)
        d.box((0,1.631,.437),(4.31,1.426,.067),OIL,PAINT)
        framed(d,(.17,1.649,.396),1.831,1.278,art["plan"],edge=BROWN)
        for i in range(5):
            x=-1.754+i*.144
            d.box((x,1.635,.389),(.087,1.109,.017),d.rng.choice((POPLAR,ALUMINUM,CREAM,OXIDE,MOSS)),GLAZE)
        d.sign((1.619,1.815,.398),.771,.349,art["P-110"],finish=PRINT)
        framed(d,(0,2.911,.366),3.69,.861,art["review"],edge=CHAR)
        d.lamp((0,2.658,-.261),3.109,.526,"fff1ca")


def loading(d,art):
    with d.at("Fabrication loading doors"):
        d.box((0,1.586,8.654),(5.203,3.169,.263),BROWN,OAK)
        for s in (-1,1):
            x=1.22*s
            d.box((x,1.521,8.531),(2.377,2.998,.135),MOSS,PAINT,mapped="s")
            for dx in (-.765,0,.765):
                d.box((x+dx,2.164,8.447),(.632,.921,.057),CHAR,ENAMEL)
                d.box((x+dx,2.164,8.411),(.547,.829,.032),"88a6a8",GLAZE)
            for y in (.257,1.537,2.896):
                d.box((x,y,8.445),(2.341,.069,.061),ENAMEL_GREEN,STEEL)
            d.beam((x-1.115,.31,8.418),(x+1.115,1.485,8.418),.073,.079,ENAMEL_GREEN,STEEL)
            d.box((.198*s,1.273,8.403),(.087,.438,.081),ALUMINUM,STEEL)
            d.box((x,.127,8.419),(2.345,.142,.046),CAST,STEEL)
            guard(d,(4.359*s,0,8.101),3.062,tone=SAFETY)
        d.box((0,3.18,8.371),(9.681,.101,.241),CHAR,STEEL)
        framed(d,(3.771,2.195,8.607),1.953,1.006,art["bay"],edge=CHAR)
        framed(d,(-4.494,2.189,8.645),1.015,1.17,art["isolate"],edge=CHAR)
        locker(d,(7.447,0,8.28),7,MOSS)
        locker(d,(-7.269,0,8.276),6,OXIDE)
        for side in (-1,1):
            work_light(d,(4.527*side,3.309,8.033),2.634,"ffe2af")
            d.lamp((4.529*side,3.146,7.93),3.378,.588,"ffe7ac")


def create():
    d=Design("Fabrication",350,sun=(.768,.412,-.421))
    d.sky=vec((.758,.803,.826))
    d.ambient=vec((.712,.642,.563))
    d.direct=vec((.626,.491,.313))
    press=plates()
    art=press.plates
    floor(d)
    roof(d)
    envelope(d,art)
    fitting(d,art)
    machinery(d,art)
    storage(d,art)
    protective_gear(d,art)
    inspection_window(d,art)
    office(d,art)
    drawing(d,art)
    loading(d,art)
    existing_carts(d)
    workshop_kit(d)
    return d,press


VIEWS = {
    "Arrival": ((4.9,1.64,-23.95),(.134,1.883,-7.429),93),
    "North": ((-.671,1.66,-2.238),(-.613,1.843,5.388),97),
    "Machine": ((1.672,1.636,1.723),(3.24,1.389,4.237),76),
    "Fitting": ((-3.049,1.602,2.268),(-4.057,1.494,4.915),93),
    "Window": ((7.771,1.593,-1.286),(11.375,1.409,-.211),76),
    "Island": ((.343,1.571,-19.372),(-.08,1.063,-17.925),85),
    "Equipment": ((4.824,1.664,-22.362),(6.162,1.396,-25.589),76),
    "Office": ((-6.441,1.626,-7.063),(-9.373,1.501,-4.833),94),
    "Tools": ((-4.112,1.585,-21.78),(-6.592,1.487,-25.963),78),
    "Plan": ((-.068,1.531,-22.754),(-.175,1.629,-25.98),93),
    "East": ((6.621,1.616,-20.574),(9.038,1.416,-19.822),81)
}
