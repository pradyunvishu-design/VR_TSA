"""An open timber refuge on the existing stepped plinth. All dimensions in metres."""
from math import pi, atan2, degrees, sin, cos, sqrt
from geometry import X,Y,Z,ZERO,OAK,STEEL,PAINT,CLOTH,GLAZE,ENAMEL,PRINT,LENS,PLANK,vec
from fixtures import framed, mug
from ridge_print import SPRUCE,ROSE,IVORY,GOLD,DEEP
from snowline import SNOW,ICE,BARK,facet

LOG="805033"
TIMBER="ab7446"
PINE="cb945c"
IRON="32464a"
TAR="2f3334"
OIL="446454"
GREY="94a8ad"
WARM="ffda90"
CLOAK="bb4335"


def lantern(d,pos,yaw=0):
    with d.at(pos=pos,yaw=yaw):
        d.box((0,.08,-.018),(.126,.391,.044),TAR,STEEL)
        d.box((0,.206,-.117),(.035,.037,.214),IRON,STEEL)
        d.turn((0,0,-.219),((.017,.109),(.017,.221)),IRON,STEEL,6)
        d.turn((0,0,-.219),((.133,.12),(.133,.133),(.041,.182)),IRON,ENAMEL,8,smooth=False)
        d.turn((0,0,-.219),((.092,-.117),(.106,.127)),"ffcf75",LENS,8,smooth=False)
        d.turn((0,0,-.219),((.087,-.143),(.125,-.113),(.125,-.095)),IRON,ENAMEL,8,smooth=False)
        for i in range(4):
            t=pi*(.25+i*.5)
            d.rod((.097*sin(t),-.11,.097*cos(t)-.219),(.109*sin(t),.123,.109*cos(t)-.219),
                  .009,TAR,STEEL,5)
        d.lamp((0,.006,-.347),1.83,.84,"ffbe57")


def window(d,x,width):
    # Module faces south (negative Z), with oiled jambs on both sides.
    with d.at(pos=(x,1.865,0)):
        for y in (-.601,.601):
            d.box((0,y,0),(width+.188,.126,.246),TIMBER,OAK)
        d.box((0,-.695,-.058),(width+.283,.061,.413),LOG,OAK)
        d.box((0,-.634,-.159),(width+.228,.063,.187),SNOW,PAINT)
        for u in (-width*.5,width*.5):
            d.box((u,0,0),(.105,1.193,.202),TIMBER,OAK)
        for t in (-1,1):
            c=(width*.5-.083)*t
            d.box((c,0,0),(.057,1.076,.124),DEEP,OAK)
            d.box((0,.511*t,0),(width-.188,.056,.119),DEEP,OAK)
        d.box((0,0,0),(.049,1.059,.09),SPRUCE,PAINT)
        d.box((0,.119,0),(width-.154,.045,.088),SPRUCE,PAINT)
        with d.at("Glass Refugium"):
            d.panel(ZERO,X*(width-.127),Y*1.11,"abc8cc",GLAZE)
            d.panel((0,0,.011),-X*(width-.127),Y*1.11,"abc8cc",GLAZE)


def wall(d,w,window_x=0,window_width=0):
    # Narrow horizontal reveal lines preserve legibility even in shadow.
    spans=[(-w*.5,w*.5)]
    if window_width:
        spans=[(-w*.5,window_x-window_width*.5),(window_x+window_width*.5,w*.5)]
        for h,y in ((1.069,.730),(.587,2.746)):
            d.box((window_x,y,0),(window_width,h,.14),TIMBER,OAK,mapped="n")
        window(d,window_x,window_width)
    for a,b in spans:
        d.box(((a+b)*.5,1.608,0),(b-a,2.822,.14),TIMBER,OAK,mapped="n")
    for i in range(17):
        y=.280+i*.165
        sections=spans if 6<=i<=13 else [(-w*.5,w*.5)]
        for a,b in sections:
            tone=d.rng.choice((OIL,"46665b","48665b","4e7061"))
            d.box(((a+b)*.5,y,-.085),(b-a,.156,.045),tone,OAK,
                  mapped="s",faces="wesd")
    d.box((0,.313,0),(w+.016,.177,.258),LOG,OAK)
    d.box((0,2.858,0),(w+.049,.216,.24),LOG,OAK)


def truss(d,z,end=False):
    with d.at(pos=(0,0,z)):
        edge=-1 if z<0 else 1
        d.box((0,2.848,0),(5.647,.158,.161),TIMBER,OAK)
        d.box((0,3.641,0),(.171,1.585,.157),TIMBER,OAK)
        for s in (-1,1):
            d.beam((0,4.349,0),(3.221*s,2.573,0),.153,.178,LOG,OAK)
            d.beam((1.188*s,2.877,0),(0,4.115,0),.103,.113,TIMBER,OAK)
            if not end:
                d.beam((2.326*s,2.396,0),(1.894*s,2.848,0),.105,.145,TIMBER,OAK)
        if end:
            d.box((0,3.987,.091*edge),(.226,.271,.023),IRON,STEEL)
            for h in (3.927,4.049):
                d.rod((0,h,.10*edge),(0,h,.128*edge),.032,GREY,STEEL,6)


def shell(d,art):
    with d.at("Cedar deck and posts"):
        d.box((0,.066,-.089),(5.096,.267,5.858),LOG,OAK,faces="wens")
        # Top at 0.20 m, matching Unity's original step.
        d.panel((0,.20,-.089),X*5.096,Z*5.858,PINE,PLANK,mapped=True)
        d.box((0,.17,-3.029),(5.076,.059,.041),IRON,STEEL)
        for x in (-2.484,2.484):
            for z in (-2.627,2.623):
                d.box((x,1.594,z),(.226,2.835,.236),LOG,OAK,mapped=True)
                d.box((x,.344,z),(.241,.313,.248),IRON,STEEL)
        for x in (-1.342,1.342):
            d.box((x,1.473,-2.635),(.146,2.565,.316),PINE,OAK,mapped=True)
            for z in (-2.805,-2.465):
                d.box((x,.349,z),(.186,.295,.049),TAR,STEEL)
        d.box((0,2.642,-2.63),(3.031,.181,.342),LOG,OAK)
        for x in (-1.928,1.928):
            with d.at(pos=(x,0,-2.628)):
                wall(d,1.146)
                lantern(d,(0,1.971,-.118))
        for s in (-1,1):
            with d.at(pos=(s*2.52,0,0),yaw=-90*s):
                wall(d,5.194,window_x=-.47*s,window_width=1.437)
        with d.at(pos=(0,0,2.63),yaw=180):
            with d.at(pos=(0,0,0)):
                wall(d,2.716)
            for s in (-1,1):
                with d.at(pos=(s*1.939,0,0)):
                    wall(d,1.162,window_width=.762)
        for z in (-2.644,2.644):
            for t in (-1,1):
                facet(d,((-2.667,2.825,z+.068*t),(2.667,2.825,z+.068*t),(0,4.434,z+.068*t)),
                      Z*t,OIL if t*z>0 else PINE,OAK)
    with d.at("Post and beam roof"):
        for z in (-2.827,-1.35,.265,1.619,2.827):
            truss(d,z,abs(z)>2.7)
        d.box((0,4.257,-.147),(.221,.194,6.917),LOG,OAK)
        pitch=degrees(atan2(1.776,3.221))
        span=sqrt(1.776**2+3.221**2)
        for s in (-1,1):
            with d.at(pos=(1.61*s,3.578,-.148),roll=-s*pitch):
                d.box(ZERO,(span+.169,.13,6.789),PINE,OAK,mapped="d")
                d.box((0,.084,0),(span+.222,.054,6.825),IRON,STEEL)
                for z in (-3.366,3.366):
                    d.box((0,.004,z),(span+.215,.274,.164),LOG,OAK)
                    d.box((0,.128,z),(span+.267,.063,.184),ROSE,PAINT)
                d.box((0,.226,0),(span+.206,.219,6.904),SNOW,PAINT,mapped="u")
                for k in range(16):
                    z=k*.426-3.15
                    d.ovoid(((span*.5+.086)*s,.232,z),(.134,.121,.291),
                            d.rng.choice((SNOW,"c7d9e7")),PAINT,7,3)
                    if k%4!=1:
                        drop=d.rng.uniform(.119,.394)
                        start=vec(((span*.5+.161)*s,.17,z+.071))
                        v=vec((s*.483,-.876,0))
                        d.rod(start,start+drop*v,.031,ICE,GLAZE,6,top=.003)
            d.box((s*3.181,2.643,-.152),(.134,.138,6.844),LOG,OAK)
        for k in range(8):
            d.ovoid((0,4.779,k*.866-3.162),(.357,.115,.542),SNOW,PAINT,7,3)
    with d.at("Timber refuge signage"):
        framed(d,(0,3.113,-2.992),2.669,.648,art["ridge"],edge=LOG)
        framed(d,(0,2.639,-2.842),1.611,.259,art["hut"],edge=LOG)
        for x in (-1.277,1.277):
            d.box((x,3.059,-2.843),(.104,.559,.247),LOG,OAK)
        d.box((0,2.626,-2.766),(1.506,.235,.149),LOG,OAK)
        for s in (-1,1):
            for h in (2.849,3.368):
                d.rod((s*1.29,h,-3.024),(s*1.29,h,-3.049),.023,GREY,STEEL,6)


def thermos(d,x,y,z,art,tone=SPRUCE):
    with d.at(pos=(x,y,z)):
        d.turn(ZERO,((.058,0),(.063,.012),(.063,.235),(.051,.247)),tone,ENAMEL,14)
        d.turn(ZERO,((.053,.241),(.059,.245),(.059,.316),(.054,.319)),"b9c7c4",STEEL,14)
        d.turn(ZERO,((.063,.008),(.065,.01),(.065,.029)),GREY,STEEL,14)
        d.box((0,.172,-.062),(.082,.051,.007),SPRUCE,PAINT)
        d.sign((0,.172,-.066),.077,.049,art["tea"],finish=PRINT)


def stack(d,x,y,z,colors):
    for i,tone in enumerate(colors):
        with d.at(pos=(x,y+i*.085,z+.014*sin(i)),yaw=sin(i*2.669)*5):
            d.curved((0,.042,0),(.521,.084,.389),.052,tone,CLOTH,count=3,bevel=.021)
            for a in (-.176,-.142,.142,.176):
                d.box((a,.084,0),(.012,.003,.349),IVORY,CLOTH,faces="u")
                d.box((a,.042,-.195),(.012,.041,.003),IVORY,CLOTH,faces="s")


def heater(d):
    with d.at("Cast iron stove",(-1.983,.201,.64),yaw=-90):
        d.curved((0,.024,0),(.902,.049,.797),.067,IRON,STEEL,3)
        for x in (-.221,.221):
            for z in (-.148,.148):
                d.beam((x*1.16,.031,z*1.22),(x,.163,z),.067,.061,TAR,STEEL)
        d.curved((0,.416,0),(.602,.588,.446),.061,TAR,ENAMEL,4,bevel=.026)
        d.curved((0,.714,0),(.645,.043,.484),.055,IRON,STEEL,3)
        d.box((0,.458,-.226),(.464,.334,.033),IRON,STEEL)
        d.box((0,.466,-.246),(.399,.276,.014),"8a3912",LENS)
        for k in range(9):
            x=.042*k-.165
            h=d.rng.uniform(.067,.211)
            d.ovoid((x,.344+h*.382,-.256),(.029,h*.55,.009),
                    d.rng.choice(("ff782a","ffb637","e86b2a")),LENS,6,3)
        for x in (-.114,0,.114):
            d.box((x,.465,-.265),(.011,.279,.015),TAR,STEEL)
        for y in (.382,.489):
            d.box((0,y,-.266),(.409,.011,.017),TAR,STEEL)
        for y in (.384,.556):
            d.box((-.227,y,-.251),(.049,.047,.033),GREY,STEEL)
        d.box((.218,.471,-.268),(.033,.034,.064),GREY,STEEL)
        d.box((.276,.471,-.31),(.129,.033,.029),LOG,OAK)
        for x in (-.077,-.026,.026,.077):
            d.box((x,.227,-.224),(.023,.062,.007),"111c1f",PAINT)
        d.turn((0,.733,.094),((.128,0),(.093,.052),(.093,3.67)),TAR,STEEL,12)
        for h in (1.297,2.049,2.841,3.619):
            d.turn((0,h,.094),((.106,0),(.106,.042)),GREY,STEEL,12)
        d.turn((0,3.981,.094),((.101,0),(.143,.116),(.143,.279)),IRON,STEEL,10)
        d.turn((0,4.283,.094),((.209,0),(.209,.044),(.029,.127)),IRON,STEEL,10)
        for x in (-.102,.102):
            d.rod((x,4.213,.094),(x,4.324,.094),.011,TAR,STEEL,5)
        d.lamp((0,.527,-.386),1.436,.824,"ff8132")
        for x in (-.405,.405):
            d.rod((x,.029,-.381),(x,.59,-.381),.019,IRON,STEEL,7)
            d.rod((x,.578,-.38),(x,.578,.29),.018,IRON,STEEL,7)
            d.rod((x,.578,.29),(x,.032,.29),.019,IRON,STEEL,7)
        for h in (.148,.358,.577):
            d.rod((-.405,h,-.381),(.405,h,-.381),.017,IRON,STEEL,7)


def firewood(d):
    with d.at("Split log store",(-3.026,0,1.229),yaw=90):
        for s in (-1,1):
            d.box((s*.992,.811,0),(.118,1.68,.638),LOG,OAK)
            d.beam((s*.906,1.338,-.214),(s*.673,1.596,-.214),.067,.061,TIMBER,OAK)
        d.box((0,.265,0),(2.184,.151,.699),TIMBER,OAK)
        with d.at(pos=(0,1.626,0),pitch=-11):
            d.box(ZERO,(2.278,.116,.886),OIL,OAK)
            d.box((0,.116,0),(2.269,.127,.874),SNOW,PAINT)
        for row in range(6):
            count=9 if row%2==0 else 8
            for col in range(count-(0 if row<5 else 3)):
                x=(col-(count-1)*.5)*.207
                y=.444+row*.178
                r=d.rng.uniform(.088,.102)
                z=d.rng.uniform(-.327,-.173)
                d.rod((x,y,z),(x,y,.29),r,d.rng.choice((LOG,BARK,"664733")),OAK,7)
                d.rod((x,y,z-.006),(x,y,z),r*.884,d.rng.choice((PINE,"d7ad76","ab8654")),OAK,7)


def interior(d,art):
    with d.at("Hearth and tea bench"):
        d.box((0,.699,1.923),(3.999,.122,.539),LOG,OAK)
        for i in (-1,0,1):
            d.box((0,.781,1.92+i*.178),(4.003,.041,.163),PINE,OAK,mapped="u")
        for x in (-1.851,-.82,.82,1.851):
            d.box((x,.441,1.921),(.143,.492,.431),LOG,OAK)
            d.beam((x,.551,1.948),(x+.28,.705,1.948),.081,.081,TIMBER,OAK)
        d.box((0,1.032,2.222),(4.016,.256,.086),TIMBER,OAK)
        for x in (-1.88,-.51,.51,1.88):
            d.box((x,.806,2.272),(.086,.748,.076),LOG,OAK)
        framed(d,(0,1.989,2.485),1.904,1.516,art["guide"],edge=LOG)
        stack(d,1.455,.805,1.921,(ROSE,"567675","b15137"))
        stack(d,.907,.805,1.914,("45575b",TIMBER))
        with d.at(pos=(-1.38,.804,1.922),yaw=-6):
            d.curved((0,.021,0),(.746,.041,.372),.041,LOG,OAK,3)
            d.curved((0,.042,0),(.692,.014,.318),.038,PINE,OAK,3)
            thermos(d,-.208,.052,.056,art)
            thermos(d,-.059,.052,.052,art,CLOAK)
            mug(d,.184,.052,-.036,"d5d4bd")
            with d.at(pos=(.026,.052,-.066),yaw=125):
                mug(d,0,0,0,"cadad7")
        with d.at(pos=(2.436,1.676,-1.636),yaw=90):
            d.box(ZERO,(1.528,.169,.058),PINE,OAK)
            for x in (-.552,-.285,.0,.285,.552):
                d.rod((x,.028,-.014),(x,.064,-.147),.018,IRON,STEEL,7)
                d.rod((x,.064,-.147),(x,.112,-.151),.018,IRON,STEEL,7)
            for x,tone in ((-.48,ROSE),(.031,"f7dfa5"),(.458,"597d72")):
                with d.at(pos=(x,0,-.119),roll=x*15):
                    d.box((0,-.226,-.018),(.263,.659,.059),tone,CLOTH)
                    for y in (-.417,-.446):
                        d.box((0,y,-.053),(.264,.017,.012),IVORY,CLOTH)
                    for k in range(8):
                        d.box((k*.032-.116,-.571,-.027),(.015,.044,.028),tone,CLOTH)
        for x,z in ((0,-1.35),(-1.321,1.619),(1.321,1.619)):
            d.rod((x,2.377,z),(x,2.897,z),.016,TAR,STEEL,6)
            d.turn((x,2.423,z),((.177,0),(.18,.041),(.061,.159),(.032,.194)),OIL,ENAMEL,12)
            d.ovoid((x,2.404,z),(.136,.094,.136),WARM,LENS,10,4)
            d.lamp((x,2.238,z),3.57,.771 if z>0 else 1.05,"ffd38f")
        d.lamp((0,1.603,.084),3.51,.544,"ffcca1")
    heater(d)
    firewood(d)


def refuge(d,art):
    with d.at(pos=(-5,0,4.11)):
        shell(d,art)
        interior(d,art)
