"""Relay Hall, a covered station market with two north passes and a south garden grill."""
from math import sin, cos, pi
import numpy as np

from geometry import (Design, X, Y, Z, ZERO, OAK, STONE, CLOTH, STEEL, GLAZE, ENAMEL, PAINT,
                      PRINT, SIGN, LENS, TILE, FRONT, EAST, SOUTH, WEST, vec)
from fixtures import (INK, OAK_TONE, WALNUT, BRASS, existing_carts, booth, planter, mug, pram, framed,
                      bistro, saucers, tea_towels)
from relay_print import plates, ORANGE, BLUE, BONE, GOLD, MINT, SLATE

METAL = "a4b1b5"
IRON = "2e495b"
WHITE = "e0e6df"
GLAZED = "94b6b0"
RED = "c35138"


def shell(d,art):
    """The original playable footprint stays level. Serving windows expose the separate kitchen."""
    with d.at("Relay terrazzo and platform inlays"):
        d.box((0,-.105,-8.73),(20.14,.21,35.36),"c0ccc6",STONE,mapped=True,faces="u",tex=2.1)
        for side in (-1,1):
            d.box((8.401*side,.002,-8.64),(3.233,.005,35.21),"78918e",TILE,mapped=True,faces="u",tex=1.6)
            for i,tint in enumerate((IRON,BONE,RED)):
                x=(6.731-i*.088)*side
                d.box((x,.002,-8.63),(.077,.005,35.19),tint,ENAMEL,faces="u")
            for z in (-22.0,-16.1,-10.2,-4.3,1.6,7.5):
                d.box((3.23*side,.002,z),(6.46,.005,.024),"849a95",STEEL,faces="u")
        for x in (-3.23,0,3.23):
            d.box((x,.002,-8.64),(.023,.006,35.19),"849a95",STEEL,faces="u")
    with d.at("Glossed brick walls"):
        d.box((-10.003,2.38,-8.69),(.22,4.76,35.33),"e7e2d3",PAINT,mapped=True,faces="e",tex=1.3)
        d.box((-9.818,.718,-8.68),(.13,1.436,35.24),GLAZED,TILE,mapped=True,faces="e",tex=1.2)
        d.box((-9.754,1.46,-8.68),(.123,.068,35.24),BLUE,ENAMEL,faces="eud")
        d.box((-9.737,.105,-8.68),(.076,.21,35.24),IRON,ENAMEL,faces="eu")
        for z in (-24.59,-18.64,-12.69,-6.74,-.79,5.16):
            d.box((-9.629,2.159,z),(.219,4.318,.163),IRON,STEEL,faces="ens")
            d.box((-9.604,.384,z),(.24,.768,.31),BLUE,ENAMEL,faces="ens")
        # Brick facing on the south end, with one deep opening at the grill.
        d.box((2.96,2.22,-26.322),(14.11,4.44,.24),"c6cfc5",TILE,faces="n",mapped=True)
        d.box((-9.4,2.22,-26.322),(1.42,4.44,.24),"c6cfc5",TILE,faces="n",mapped=True)
        d.box((-6.38,.52,-26.322),(4.73,1.04,.24),BLUE,TILE,faces="n")
        d.box((-6.38,3.60,-26.322),(4.73,1.91,.24),BLUE,TILE,faces="n")
        for x in (-9.31,0,9.31):
            width = 6.98 if x==0 else 1.61
            d.box((x,2.26,8.931),(width,4.52,.212),BLUE,TILE,mapped="s",faces="sew")
        for x in (-6.1,6.1):
            d.box((x,.572,8.935),(5.28,1.144,.212),BLUE,TILE,faces="s")
            d.box((x,3.53,8.935),(5.28,1.92,.212),BLUE,TILE,faces="s")
        for z in (-26.37,8.957):
            for side in (-1,1):
                with d.at(pos=(4.89*side,4.514,z),roll=-side*5):
                    d.box(ZERO,(10.501,.311,.24),IRON,STEEL)
        d.box((0,4.384,-26.287),(20,.764,.165),"829ca4",PAINT,faces="n")
        d.box((0,4.384,8.910),(20,.764,.165),"829ca4",PAINT,faces="s")
    with d.at("South Commons overhead sign", (-1.58,3.22,-10.65)):
        d.curved(ZERO,(3.57,.784,.124),.038,WHITE,ENAMEL,3,.018)
        d.sign((0,0,-.065),3.48,.711,art["south"])
        d.sign((0,0,.065),3.48,.711,art["south"],SOUTH)
        for xx in (-1.47,1.47):
            d.rod((xx,.375,0),(xx,1.59,0),.014,BLUE,STEEL,6)
    with d.at("Porcelain tile portal surrounds"):
        for x in (7.127,8.873):
            d.box((x,1.31,-5),(.076,2.62,.207),BLUE,STEEL)
            d.box((x,1.31,-5.111),(.037,2.56,.011),GOLD,ENAMEL,faces="s")
        d.box((8,2.639,-5),(1.854,.112,.222),BLUE,STEEL)
        d.box((8,2.643,-5.119),(1.776,.041,.011),GOLD,ENAMEL,faces="s")
    existing_carts(d)


def roof(d):
    def profile(x):
        return 4.899-.0113*x*x
    with d.at("Vault and northlight"):
        for side in (-1,1):
            for i in range(4):
                a,b=sorted((side*(2.44+i*1.91),side*(2.44+(i+1)*1.91)))
                u=vec((a-b,profile(a)-profile(b),0))
                center=((a+b)/2,(profile(a)+profile(b))/2,-8.66)
                d.panel(center,u,Z*35.52,"eceddb",PAINT,mapped=True,tex=2.5)
            d.box((side*2.447,4.838,-8.67),(.195,.235,35.38),IRON,STEEL)
            d.box((side*7.78,4.131,-8.67),(.215,.226,35.38),IRON,STEEL)
        d.box((0,4.872,-8.67),(.15,.167,35.38),IRON,STEEL)
        for i in range(24):
            d.box((0,4.851,-25.84+i*1.479),(4.82,.082,.066),IRON,STEEL)
    with d.at("Glass skylight"):
        d.panel((0,4.875,-8.693),-X*4.81,Z*35.255,"ffffff")
    with d.at("Riveted station trusses"):
        for z in (-24.59,-18.64,-12.69,-6.74,-.79,5.16,8.48):
            for i in range(10):
                a,b=(i-5)*1.975,(i-4)*1.975
                d.beam((a,profile(a)-.117,z),(b,profile(b)-.117,z),.188,.126,IRON,STEEL)
                d.beam((a,profile(a)-.243,z),(b,profile(b)-.243,z),.043,.26,IRON,STEEL)
                low_a = profile(a)-.465
                low_b = profile(b)-.465
                d.beam((a,low_a,z),(b,low_b,z),.069,.112,"425c6c",STEEL)
                pivot=(a+b)/2
                for x,y in ((a,low_a),(b,low_b)):
                    d.beam((x,y,z),(pivot,profile(pivot)-.16,z),.042,.061,METAL,STEEL)
            for side in (-1,1):
                d.beam((side*9.60,2.44,z),(side*8.073,3.675,z),.109,.14,IRON,STEEL)
                d.box((side*9.61,2.403,z),(.167,.241,.287),METAL,STEEL)
        for x in (-6.52,6.52):
            d.rod((x,3.86,-26.2),(x,3.86,8.66),.083,METAL,STEEL,10)
            for i in range(11):
                z=-24.45+i*3.045
                d.rod((x,3.86,z),(x,3.86,z+.051),.103,BLUE,STEEL,9)
    with d.at("Porcelain pendant lights"):
        for i in range(6):
            z=-21.76+i*5.95
            for x in (-6.01,6.01):
                d.rod((x,4.53,z),(x,3.377,z),.016,IRON,STEEL,6)
                d.turn((x,3.316,z),[(.065,0),(.081,.042),(.042,.17)],IRON,STEEL,10)
                d.ovoid((x,3.09,z),(.234,.253,.234),"fff1d0",LENS,13,6)
                d.lamp((x,2.785,z),5.15,.73,"ffddab")
                d.lamp((x,3.425,z),2.33,.72,"fff2cc")
            d.lamp((0,4.22,z),5.891,.59,"f4fbff")


def clock(d, art):
    with d.at("Southbound station clock",(3.80,3.219,-2.23)):
        for x in (-.212,.212):
            d.rod((x,.45,0),(x,1.552,0),.019,BLUE,STEEL,6)
        d.rod((0,0,-.095),(0,0,.095),.565,IRON,ENAMEL,48)
        d.rod((0,0,-.103),(0,0,-.092),.533,BRASS,STEEL,48)
        d.rod((0,0,.096),(0,0,.118),.532,BLUE,ENAMEL,48)
        d.sign((0,0,.122),.867,.42,art["logo"],SOUTH)
        angles=np.linspace(0,-2*pi,48,endpoint=False)
        loop=vec(np.column_stack((np.cos(angles),np.sin(angles),np.zeros_like(angles))))
        uv=art["clock"]
        mapping=uv[0]+np.column_stack((uv[3]-uv[0],uv[1]-uv[0]))@vec((.5,.5))
        face_uv=mapping+loop[:,:2]*vec((uv[3,0]-uv[0,0],uv[1,1]-uv[0,1]))*.5
        d.face(loop*.517-Z*.108,"ffffff",SIGN,face_uv)
        d.rod((0,0,-.199),(0,0,-.106),.035,ORANGE,ENAMEL,12)
        for name,angle,length,width,depth,color in (
            ("Hours",-8.5,.226,.045,-.125,BLUE),("Minutes",-102,.362,.03,-.15,BLUE),
            ("Seconds",-225,.417,.014,-.174,ORANGE)):
            with d.at("Clock "+name,roll=angle):
                d.box((0,length/2-.042,depth),(width,length+.084,.011),color,ENAMEL)


def platform(d,art):
    with d.at("Arcade glazing and tiled sills"):
        d.box((9.968,.407,-8.68),(.207,.814,35.31),GLAZED,TILE,mapped=True,faces="w")
        d.box((9.943,3.766,-8.68),(.214,.397,35.31),IRON,STEEL,faces="wd")
        d.box((9.826,.828,-8.68),(.421,.093,35.31),WHITE,STONE,faces="wu")
        d.box((9.785,.734,-8.68),(.207,.086,35.31),ORANGE,ENAMEL,faces="w")
        for j in range(13):
            z=-26.172+j*2.918
            d.box((9.863,2.252,z),(.256,2.886,.084),IRON,STEEL,faces="wns")
        for z in (-24.59,-18.64,-12.69,-6.74,-.79,5.16,8.48):
            d.box((9.678,1.932,z),(.222,3.864,.227),IRON,STEEL,faces="wns")
            d.box((9.656,1.006,z),(.304,2.012,.314),BLUE,STEEL,faces="wns")
        d.box((9.891,2.977,-8.68),(.154,.042,35.312),IRON,STEEL,faces="wud")
    with d.at("Glass east arcade"):
        d.panel((9.936,2.177,-8.68),-Z*35.18,Y*2.818,"ffffff")
    with d.at("Shuttle stop and skyline"):
        d.box((12.85,-.135,-8.68),(5.73,.271,84.61),"d5d5c9",STONE,faces="u")
        d.box((15.33,.004,-8.68),(.451,.012,84.61),GOLD,PAINT,faces="u")
        d.box((18.563,-.854,-8.68),(6.215,.284,86.22),"657582",STONE,faces="u")
        for side in (-1,1):
            d.box((17.756+side*.791,-.6,-8.68),(.091,.126,84.75),METAL,STEEL)
        for i in range(11):
            z=-45+i*7.36
            d.box((13.42,1.988,z),(.196,4.54,.237),BLUE,STEEL)
            d.box((13.42,4.21,z),(4.57,.159,.168),BLUE,STEEL)
            d.box((13.42,4.39,z),(5.211,.14,7.32),"e1e6e2",PAINT,faces="d")
            if i%3==0:
                d.sign((13.218,2.849,z),2.161,.81,art["station"],WEST)
            if i%2:
                d.box((13.45,.433,z+1.524),(.58,.087,2.536),OAK_TONE,OAK)
                for gap in (-1,1):
                    d.box((13.45,.201,z+1.524+gap*.953),(.346,.409,.195),IRON,STEEL)
        # The two end walls mask the far end of the shuttle's motion.
        for z in (-45,29):
            d.box((16.314,1.93,z),(12.43,5.703,.253),IRON,STEEL)
        d.box((21.49,.012,-8.61),(.29,1.973,90.35),METAL,STEEL)
        for i in range(14):
            cx=32.9+d.rng.random()*10
            z=-57.5+i*8.57
            high=d.rng.uniform(3.288,11.43)
            d.box((cx,high*.5,z),(6.45,high,8.68),d.rng.choice(("c1c7c4","9cb3b9","d9d4b8")),PAINT)
            for k in range(1,int(high/2.4)+1):
                d.box((cx-3.24,k*2.4-.76,z),(.09,.791,8.019),"77929d",GLAZE,faces="w")
    with d.at("Ridge express", (17.756,0,-8.935)):
        d.curved((0,1.248,0),(2.789,3.09,22.77),.577,"e8e1cb",GLAZE,6,.136)
        d.curved((0,.266,0),(2.828,.632,22.801),.564,"29667a",GLAZE,6,.081)
        d.curved((0,2.799,0),(2.544,.202,22.54),.632,IRON,STEEL,5,.052)
        for i in range(12):
            z=-9.669+i*1.765
            if i in (1,6,10):
                for gap in (-.375,.375):
                    d.box((-1.406,1.184,z+gap),(.038,2.37,.72),GOLD,ENAMEL)
                    d.box((-1.428,1.622,z+gap),(.045,1.11,.581),SLATE,GLAZE)
                    d.box((-1.454,.927,z+gap*.39),(.035,.137,.096),BLUE,ENAMEL)
                    d.box((-1.467,.927,z+gap*.39),(.013,.063,.062),BONE,LENS)
                    d.box((-1.439,.094,z+gap),(.06,.089,.722),METAL,STEEL)
            else:
                d.box((-1.401,1.622,z),(.034,1.239,1.597),BLUE,ENAMEL)
                d.box((-1.419,1.622,z),(.041,1.141,1.503),"436c78",GLAZE)
                d.box((-1.429,1.891,z),(.046,.471,1.509),"5c8392",GLAZE)
        for z in (-4.384,5.148):
            d.sign((-1.454,.771,z),1.521,.337,art["train"],WEST,finish=PRINT)
        d.box((-1.413,2.464,0),(.039,.127,21.57),MINT,ENAMEL)
        for z in (-9.636,9.625):
            d.box((-1.401,.801,z),(.05,.424,.972),BLUE,STEEL)
            d.sign((-1.436,.802,z),.901,.397,art["logo"],WEST,finish=PRINT)
        for side in (-1,1):
            d.box((0,1.708,side*11.397),(1.698,1.245,.069),SLATE,GLAZE)
            for x in (-.892,.892):
                d.rod((x,.721,side*11.363),(x,.721,side*11.465),.159,"fff0c8",LENS,12)


def lunch_table(d,x,z,h,length,width):
    with d.at(pos=(x,0,z)):
        d.curved((0,h-.028,0),(width,.056,length),min(.13,width*.16),"e6af76",OAK,4,.008)
        d.curved((0,h-.071,0),(width-.071,.034,length-.061),.089,BLUE,ENAMEL,3)
        mounts = (0,) if length < 1.45 else (-length*.328,length*.328)
        for zz in mounts:
            d.rod((0,.039,zz),(0,h-.079,zz),.053,IRON,STEEL,10)
            d.curved((0,.026,zz),(width*.759,.052,.173),.069,IRON,STEEL,2,.007)
            d.curved((0,h-.104,zz),(width*.732,.041,.164),.061,METAL,STEEL,2,.006)


def canteen_bench(d,x,z,length,color):
    with d.at(pos=(x,0,z)):
        for offset in (-length*.341,length*.341):
            d.curved((0,.032,offset),(.428,.064,.137),.033,IRON,STEEL,2)
            for side in (-1,1):
                d.rod((side*.167,.055,offset),(side*.118,.41,offset),.027,METAL,STEEL,6)
        d.curved((0,.406,0),(.429,.061,length),.076,WALNUT,OAK,3,.01)
        d.curved((0,.463,0),(.445,.054,length+.014),.084,color,CLOTH,3,.017)
        for i in (-1,1):
            d.rod((i*.213,.43,-length*.443),(i*.213,.43,length*.443),.008,"e5b268",PAINT,5)


def cruet(d,x,h,z):
    with d.at(pos=(x,h,z)):
        d.curved((0,.018,0),(.288,.036,.184),.04,IRON,ENAMEL,2,.008)
        for sign in (-1,1):
            d.turn((.079*sign,.033,.037),[(.028,0),(.034,.011),(.029,.085),(.017,.098)],
                   "f2dfbc" if sign<0 else "633e31",GLAZE,8)
            d.turn((.079*sign,.123,.037),[(.025,0),(.025,.017),(.019,.023)],METAL,STEEL,8)
        d.curved((0,.09,-.041),(.174,.12,.051),.012,ORANGE,ENAMEL,2)
        d.box((0,.156,-.042),(.145,.031,.029),BONE,PAINT)


def tray(d,pos,tone="516c70",weight=.024):
    with d.at(pos=pos):
        d.curved((0,weight*.5,0),(.497,weight,.34),.028,tone,ENAMEL,2,.006)
        d.curved((0,weight+.001,0),(.445,.006,.284),.025,"ddd9bf",PAINT,2)


def dining(d,art):
    with d.at("Long communal tables"):
        for j,(x,z,yaw) in enumerate(((-3.45,3.65,0),(5.2,4.45,90))):
            with d.at(pos=(x,0,z),yaw=yaw):
                lunch_table(d,0,0,.76,3.2,1.04)
                for dx in (-.96,.96):
                    canteen_bench(d,dx,0,2.66,BLUE if j==0 else MINT)
                cruet(d,-.067,.76,-.238)
                mug(d,.212,.76,.497,"5d959c")
                d.box((.238,.773,.933),(.271,.026,.41),"e5d7ae",PAINT)
                d.panel((.238,.787,.933),X*.266,Z*.405,"ffffff",PRINT,art["menu1" if j==0 else "menu2"])
        planter(d,-8.75,0,3.90,1.39,"b65b3e")
        planter(d,8.85,0,4.65,1.556,"bb683e")
        booth(d,-9.012,-.80,2.22,"2f6673",back=-1)
        lunch_table(d,-8.14,-.80,.74,1.68,.78)
        cruet(d,-8.02,.74,-.79)
        for z in (-1.232,-.305):
            tray(d,(-8.199,.74,z))
            mug(d,-8.091,.769,z+.046,"ece7d7")
    with d.at("Family lunch table"):
        lunch_table(d,3.38,-16.90,.79,2.091,1.13)
        for x in (2.48,4.29):
            canteen_bench(d,x,-16.9,1.857,RED)
        cruet(d,3.398,.79,-16.942)
        for x,z in ((3.75,-17.555),(3.047,-16.279)):
            d.box((x,.80,z),(.176,.018,.214),"efdcac",CLOTH)
            for j in range(2):
                d.rod((x-.038+.076*j,.822,z-.078),(x-.038+.076*j,.822,z+.087),.006,METAL,STEEL,5)
    with d.at("Window lunch bays"):
        for z in (-12.6,-18.3,-22.1):
            with d.at(pos=(9.22,0,z),yaw=90):
                booth(d,0,0,1.038,BLUE)
            lunch_table(d,9.23,z+1.13,.79,1.097,.866)
            cruet(d,9.46,.79,z+1.414)
        for z in (-12.35,-20.75):
            booth(d,-9.40,z,1.32,"27747b",back=-1)
            bistro(d,-8.53,z,.74,.459)
            mug(d,-8.657,.74,z+.261,"57778e")
        planter(d,-9.05,0,-14.05,1.20,ORANGE)
        planter(d,8.991,0,-8.623,1.834,"856554")
    pram(d,"406e86")


def water_island(d,art):
    with d.at("Cold water dispenser", (0,0,-18)):
        d.curved((0,.053,0),(.855,.104,2.071),.101,SLATE,STEEL,4)
        d.curved((0,.519,0),(.92,.861,2.173),.081,BLUE,ENAMEL,4)
        for side in (-1,1):
            for i in range(2):
                x=side*.47
                z=-.493+.994*i
                d.box((x,.511,z),(.033,.693,.887),"438098",ENAMEL)
                d.rod((side*.518,.713,z-.162),(side*.518,.713,z+.162),.019,METAL,STEEL,6)
            d.sign((side*.491,.416,.491),.638,.197,art["water"],EAST if side>0 else WEST)
        d.curved((0,.981,0),(1.022,.088,2.242),.114,"d0d5d2",STEEL,4,.013)
        d.curved((0,1.399,-.616),(.723,.748,.448),.087,"638595",ENAMEL,5,.023)
        d.box((0,1.291,-.381),(.626,.441,.036),SLATE,ENAMEL)
        d.curved((0,1.647,-.386),(.718,.214,.249),.037,BLUE,ENAMEL,3,.011)
        d.sign((0,1.651,-.253),.656,.188,art["water"],SOUTH)
        d.sign((0,1.429,-.848),.572,.277,art["logo"])
        d.curved((0,1.051,-.267),(.689,.049,.295),.038,SLATE,STEEL,3)
        for j in range(8):
            d.box((0,1.079,-.348+j*.029),(.604,.009,.008),METAL,STEEL,faces="u")
        for x in (-.163,.163):
            d.turn((x,1.414,-.282),[(.019,0),(.021,.039),(.037,.048),(.037,.125)],"c6c9c4",STEEL,8)
            d.rod((x,1.489,-.265),(x,1.509,-.185),.015,IRON,STEEL,7)
            d.box((x,1.51,-.176),(.078,.04,.045),"68cad5",GLAZE)
        for z in (.339,.697):
            d.turn((-.23,1.023,z),[(.103,0),(.106,.168)],ORANGE,ENAMEL,12)
            for k in range(5):
                d.turn((-.23,1.139+k*.028,z),[(.052,0),(.056,.085),(.048,.093)],"eee5c9",CLOTH,8)
        d.lamp((0,2.722,-.174),3.821,.644,"ecfaff")


def return_shelf(d,art):
    with d.at("Dish collection and tray return",(-9.23,0,-6.42),yaw=-90):
        d.curved((0,.474,0),(2.74,.948,.862),.091,"304c63",ENAMEL,3,.023)
        d.box((0,1.015,0),(2.828,.123,.948),METAL,STEEL)
        for side in (-1,1):
            x=.655*side
            d.box((x,.446,-.439),(1.226,.756,.023),"688088",STEEL)
            d.box((x,.703,-.451),(.453,.083,.026),SLATE,ENAMEL)
            d.sign((x,.524,-.459),.862,.091,art["sm2" if side<0 else "sm3"])
            d.rod((1.302*side,1.077,-.29),(1.302*side,1.735,-.29),.035,METAL,STEEL,8)
        d.curved((0,1.746,0),(2.781,.082,.887),.046,METAL,STEEL,3)
        d.box((0,2.066,.145),(2.713,.723,.103),GOLD,ENAMEL)
        d.sign((0,2.065,.089),2.45,.681,art["return"])
        for i in range(6):
            tray(d,(-.721,1.075+i*.032,-.098), "496d65" if i%2 else BLUE)
        saucers(d,.354,1.075,-.074,6)
        saucers(d,.611,1.075,-.163,3)
        d.lamp((0,1.728,-.912),2.82,.69,"f6eed1")


def drink_kiosk(d,art):
    with d.at("Bottle cooler and fruit counter",(7.07,0,-25.55),yaw=180):
        d.curved((0,.077,0),(4.086,.136,.979),.058,SLATE,STEEL)
        d.curved((0,.556,0),(4.169,.839,1.03),.059,MINT,ENAMEL,4,.011)
        d.curved((0,1.001,0),(4.231,.094,1.101),.078,METAL,STEEL,4,.01)
        for i in range(2):
            x=-1.46+i*1.088
            d.curved((x,1.528,.011),(.996,.98,.713),.032,BLUE,ENAMEL,2)
            d.box((x,1.519,-.361),(.878,.764,.057),SLATE,GLAZE)
            for row in range(2):
                y=1.152+.36*row
                d.box((x,y,-.407),(.885,.031,.302),METAL,STEEL)
                for j in range(5):
                    xx=x+.162*j-.325
                    tint=("9b5630","b75236","c9863b","5e9052")[row+i*2]
                    d.turn((xx,y+.018,-.421),[(.047,0),(.049,.152),(.026,.199),(.025,.249)],tint,GLAZE,7)
                    d.turn((xx,y+.264,-.421),[(.023,0),(.026,.028)],GOLD,ENAMEL,7)
            d.box((x+.411,1.515,-.527),(.033,.397,.036),METAL,STEEL)
            with d.at("Glass bottle cooler"):
                d.panel((x,1.528,-.551),X*.942,Y*.864,"ffffff")
        for k in range(2):
            x=.625+k*.926
            d.curved((x,1.136,-.021),(.842,.184,.657),.084,OAK_TONE,OAK,3)
            for i in range(12):
                xx=x-.288+(i%4)*.19
                z=-.241+.211*(i//4)
                d.ovoid((xx,1.251,z),(.103,.097,.102),"d98738" if k else "be4738",GLAZE,8,4)
                d.rod((xx,1.327,z),(xx+.015,1.363,z+.016),.009,INK,OAK,4)
        for i in range(2):
            x=-1.005+i*2.01
            d.box((x,2.254,.236),(2.026,.416,.066),BLUE,ENAMEL)
            d.sign((x,2.25,.197),1.829,.177,art["sm1" if i==0 else "sm0"])
            d.lamp((x,2.571,-.717),3.218,.746,"e7f9ff")


def kitchen(d, pos, tint, yaw=0, station="grill"):
    """Meters of visible prep space behind a fixed counter. The original collision plane stays at the hatch."""
    with d.at("Open prep kitchens",pos,yaw=yaw):
        d.box((0,1.753,3.497),(5.822,3.617,.085),tint,TILE,faces="s",mapped=True)
        for side in (-1,1):
            d.box((side*2.739,1.728,1.616),(.129,3.654,3.893),WHITE,TILE,faces="ew")
        d.box((0,3.423,1.732),(5.674,.14,3.69),"cedad7",PAINT,faces="d")
        d.box((0,-.09,1.73),(5.489,.19,3.674),"828889",STONE,faces="u")
        d.box((0,.541,2.952),(5.356,1.021,.892),METAL,STEEL)
        d.box((0,1.076,2.947),(5.416,.106,.954),"c2c6c6",STEEL)
        for j in range(5):
            x=-2.016+j*1.01
            d.box((x,.563,2.485),(.974,.859,.083),"777f85",STEEL)
            d.box((x,.793,2.406),(.493,.038,.099),WHITE,STEEL)
            for k in range(3):
                d.box((x,.317+k*.067,2.436),(.62,.023,.021),SLATE,STEEL,faces="s")
        if station == "cold":
            # Stainless cold storage, squeeze bottles, salad pans and a rack of clean bowls.
            d.curved((-1.89,1.7,2.728),(1.19,1.219,.901),.046,METAL,STEEL,3,.013)
            for x in (-2.186,-1.603):
                d.box((x,1.717,2.263),(.554,1.074,.092),"617786",STEEL)
                d.box((x,1.806,2.199),(.48,.77,.041),"3a5a5f",GLAZE)
                d.box((x,1.255,2.196),(.337,.043,.06),"dee2d3",STEEL)
            for i in range(3):
                x=-1.068+i*.443
                d.curved((x,1.206,2.823),(.409,.138,.643),.045,METAL,STEEL,3,.011)
                for k in range(5):
                    d.ovoid((x-.071+.162*(k%2),1.281,2.641+k*.093),(.092,.071,.098),
                            ("739640","c65e38","92b356")[i],PAINT,7,3,False)
            d.box((-.243,2.113,3.287),(1.889,.083,.423),METAL,STEEL)
            for i in range(6):
                x=-.977+i*.251
                for j in range(3):
                    d.turn((x,2.166+j*.042,3.213),[(.046,0),(.093,.071),(.091,.081)],
                           "fff4d7",GLAZE,9)
            for k in range(5):
                x=1.019+k*.217
                d.turn((x,1.149,3.146),[(.071,0),(.069,.217),(.041,.252),(.012,.31)],
                       "c95d30" if k%2 else GOLD,GLAZE,8)
        else:
            d.box((-.997,1.139,2.925),(2.571,.055,.781),INK,STEEL)
            if station == "hot":
                for x in (-1.733,-.718):
                    d.turn((x,1.163,2.856),[(.237,0),(.26,.191),(.266,.29),(.275,.299)],"a4b3b6",STEEL,15)
                    d.turn((x,1.479,2.856),[(.274,0),(.242,.037),(.112,.068)],METAL,STEEL,15)
                    d.rod((x,1.528,2.856),(x,1.612,2.856),.044,INK,STEEL,8)
                    d.box((x,1.351,2.856),(.737,.043,.114),METAL,STEEL)
            else:
                for i in range(18):
                    d.box((-2.18+i*.131,1.181,2.952),(.031,.067,.634),METAL,STEEL)
                for x in (-1.654,-.777):
                    d.turn((x,1.214,2.854),[(.145,0),(.211,.099),(.203,.111)],"43434b",STEEL,12)
                    d.rod((x+.151,1.278,2.824),(x+.419,1.379,2.522),.034,INK,ENAMEL,7)
                d.lamp((-.794,1.81,2.712),2.08,.612,"ffc16a")
            d.box((-1.151,2.383,2.748),(2.728,.23,1.06),"9da5a7",STEEL)
            d.box((-1.151,2.891,2.97),(1.627,.866,.597),"a6afb3",STEEL)
            d.box((-1.151,2.269,2.331),(2.323,.022,.123),"fff3db",LENS,faces="ds")
            for k in range(7):
                x=.58+k*.268
                if station == "grill":
                    d.rod((x,1.555,3.018),(x,1.941,3.018),.013,METAL,STEEL,6)
                    d.box((x,1.439,3.018),(.144,.221,.041),METAL,STEEL)
                else:
                    d.box((x,2.048,3.13),(.224,.388,.171),BONE if k%2 else ORANGE,ENAMEL)
                    d.box((x,2.245,3.13),(.231,.043,.191),BLUE,ENAMEL)
            height = 1.944 if station=="grill" else 1.816
            d.box((1.345,height,3.158),(2.217,.073,.611),METAL,STEEL)
        d.curved((1.15,1.166,2.684),(1.156,.068,.419),.044,OAK_TONE,OAK)
        tea_towels(d,1.971,1.135,2.792)
        d.lamp((-.48,2.235,1.76),4.78,1.18,"fff5ef")
        d.lamp((1.731,2.568,2.442),3.61,.719,"fcf4da")


def pass_counter(d,pos,base,top):
    with d.at(pos=pos):
        d.curved((0,.096,0),(4.599,.191,.854),.061,SLATE,STEEL,3)
        d.curved((0,(top+.084)/2,0),(4.744,top-.193,1.04),.087,base,ENAMEL,4)
        d.box((0,.57,-.513),(4.534,.806,.053),base,TILE,faces="s",mapped="s",tex=.785)
        d.curved((0,top-.054,-.055),(4.949,.108,1.224),.12,"c3ced0",STEEL,3,.019)
        for i in range(3):
            z=-.622-i*.032
            d.rod((-2.336,top-.24,z),(2.336,top-.24,z),.014,METAL,STEEL,7)
        for x in (-2.22,0,2.22):
            d.box((x,top-.264,-.573),(.047,.034,.271),IRON,STEEL)
        for x in (-2.27,2.27):
            d.rod((x,top,.419),(x,top+1.335,.419),.035,METAL,STEEL,8)
        d.box((0,top+1.339,-.073),(4.678,.063,1.112),METAL,STEEL)
        d.box((0,top+1.298,-.465),(4.516,.025,.161),"fff0cf",LENS)
        d.sign((0,.509,-.554),1.569,.438,d.print["kiosk"])
        for x in (-1.55,1.55):
            d.lamp((x,top+1.109,-.313),2.393,.642,"ffe0ab")


def counters(d,art):
    d.print = art
    with d.at("Relay north stalls"):
        for j,x in enumerate((-6.25,6.25)):
            kitchen(d,(x,0,8.774),"aacfcd" if j==0 else "a3c1b7", station="hot" if j==0 else "cold")
            pass_counter(d,(x,0,7.91),ORANGE if j==0 else "368174",1.185)
            d.curved((x,3.279,7.941),(5.244,1.432,1.891),.074,BLUE,ENAMEL,3,.031)
            d.box((x,2.578,7.041),(5.252,.083,.114),GOLD,ENAMEL)
            d.sign((x,3.196,6.987),4.105,1.11,art["salad" if j else "plates"])
            with d.at("Glass hygienic shield"):
                d.panel((x,2.219,7.202),X*4.598,Y*.534,"ffffff")
            for u in (-1.739,1.637):
                d.curved((x+u,1.232,7.952),(.828,.097,.529),.055,METAL,STEEL,3,.01)
                d.curved((x+u,1.279,7.952),(.771,.029,.489),.051,SLATE,STEEL,3)
                for k in range(8):
                    xx=x+u-.282+(k%4)*.185
                    zz=7.821+k//4*.237
                    tint=("679352","ba5532","95a958","d6a13f")[k%4] if j else "ca7840" if k%2 else "e3be72"
                    d.ovoid((xx,1.314,zz),(.093,.067,.096),tint,PAINT,8,4,True)
                    if j:
                        for leaf in range(2):
                            d.ovoid((xx+.041*leaf,1.364,zz-.029*leaf),(.051,.017,.046),
                                    "849c48" if k%2 else "c95d30",PAINT,5,2)
            tea_towels(d,x-.984,1.187,8.095)
            d.rod((x+.846,1.781,7.67),(x+1.936,1.781,7.67),.013,METAL,STEEL,7)
            for dx in (.887,1.871):
                d.rod((x+dx,1.781,7.67),(x+dx,2.526,7.67),.011,METAL,STEEL,6)
            for k in range(4-j):
                with d.at(pos=(x+.971+.153*k,1.681,7.67),roll=(k-2)*3):
                    d.box(ZERO,(.116,.203,.008),"f0e1be",PAINT)
                    d.box((0,.087,0),(.039,.042,.022),RED,ENAMEL)
                    d.sign((0,.053,-.006),.09,.041,art["logo"],finish=PRINT)
        d.box((0,3.372,8.075),(6.947,1.506,1.367),BLUE,ENAMEL)
        d.box((0,2.679,7.391),(6.957,.114,.101),GOLD,ENAMEL)
        d.sign((0,3.396,7.381),6.493,1.29,art["hall"])
        for x,label in ((-1.331,"menu1"),(1.331,"menu2")):
            d.box((x,1.539,8.737),(1.864,1.917,.118),METAL,STEEL)
            d.sign((x,1.539,8.661),1.796,1.849,art[label])
            d.lamp((x,2.606,7.008),3.383,.759,"ffe9c5")
    with d.at("Garden grill south entrance"):
        kitchen(d,(-6.373,0,-26.25),"cf9a75",yaw=180)
        with d.at(pos=(-6,0,-25.15),yaw=180):
            pass_counter(d,ZERO,BLUE,1.064)
            d.curved((0,3.057,-.069),(5.154,1.235,1.704),.153,ORANGE,ENAMEL,4,.067)
            d.sign((0,3.024,-.929),3.989,1.083,art["garden"])
            d.box((0,2.456,-.943),(5.023,.069,.043),GOLD,ENAMEL)
            saucers(d,-1.576,1.067,.032,5)
            tea_towels(d,-1.976,1.069,.195)
            for i in range(4):
                d.curved((1.943,1.109+i*.078,.178),(.373,.079,.293),.028,"d6c89f",CLOTH,3)
                d.curved((1.943,1.147+i*.078,.178),(.393,.014,.307),.027,"ecdbb6",CLOTH,3)


def details(d,art):
    with d.at("Transit guide and market calendar"):
        for z,label,w,h,y in ((-15.491,"fruit",1.998,2.072,2.622),(-21.642,"lunch",2.47,1.798,2.596),
                              (-9.85,"map",4.13,1.82,2.561),(-3.135,"fruit",1.90,2.02,2.623),
                              (3.131,"lunch",2.039,1.496,2.461)):
            framed(d,(-9.711,y,z),w,h,art[label],yaw=-90,edge=IRON)
            d.lamp((-8.6,y+.31,z),3.1,.61,"f8fdff")
    water_island(d,art)
    return_shelf(d,art)
    drink_kiosk(d,art)
    clock(d,art)


def create():
    d=Design("RelayHall",296,sun=(.487,.809,-.328))
    d.sky=vec((.71,.83,.977))
    d.ambient=vec((.655,.683,.729))
    d.direct=vec((.511,.446,.314))
    press=plates()
    shell(d,press.plates)
    roof(d)
    platform(d,press.plates)
    dining(d,press.plates)
    counters(d,press.plates)
    details(d,press.plates)
    return d,press


VIEWS = {
    "Arrival": ((4.9,1.64,-23.95),(-.09,1.64,-3.95),92),
    "North": ((1.715,1.577,-2.81),(0,2.01,7.93),88),
    "Pass": ((4.491,1.612,5.971),(6.534,1.77,8.14),92),
    "Platform": ((6.673,1.661,-16.091),(10.714,1.602,-15.356),90),
    "Tables": ((1.67,1.585,.422),(4.803,1.102,4.416),93),
    "Water": ((1.855,1.6,-16.151),(-.193,1.23,-18.32),73),
    "Grill": ((-2.765,1.533,-21.432),(-6.208,1.944,-25.812),84),
    "Pram": ((-7.225,1.571,-19.943),(-8.636,.798,-19.012),65),
    "Clock": ((3.067,1.707,-5.532),(3.907,3.193,-2.276),65),
}
