"""Bake walk-in arrival spaces with the existing PULSE venue toolkit. Local north is +Z."""
import sys
from math import sin, cos, pi
from baker import LightBaker
from export import export
from geometry import Design, OUT, X, Y, Z, OAK, PAINT, TILE, STEEL, ENAMEL, LENS, PLANK, CONCRETE, SOUTH
from fixtures import bistro, chair, mug, pendant, planter, stack
from printwork import Press, prepare_fonts
from switchback_print import hills

# Opening half widths match ArrivalCourt in the Unity runtime.
rooms = [
    ("BookCourt", 3.12, "Switchback", "COFFEE  &  READING ROOM", "Book exchange", "1e5148", "ca6937"),
    ("MarketCourt", 2.94, "Relay Hall", "MARKET  &  DINING", "Orchard market", "234762", "cd5133"),
    ("FreightCourt", 1.03, "Parcel Exchange", "SORTING  FLOOR", "Express freight", "243d49", "df8130"),
    ("DraftCourt", 1.01, "Workshop", "FABRICATION  FLOOR", "Design studio", "244960", "dc9a38"),
    ("SummitCourt", 1.15, "North Ridge", "REFUGE  TRAIL", "Summit spur", "254756", "bd5230")
]
cream, dark, timber, bronze = "f8ebca", "223037", "965f3b", "d9ab68"


def signs(i):
    name, gap, title, subtitle, local, color, highlight = rooms[i]
    p = Press(1024)
    face = "serif" if i == 0 else "head"
    p.label("arch", (8,8,1008,160), color, cream, title, 136, face)
    p.label("local", (8,184,1008,164), highlight, cream, local, 130, face)
    p.label("way", (8,364,1008,92), cream, color, subtitle, 74)
    for j, label in enumerate([
        ("Borrow", "Return"), ("Citrus", "Apples"), ("West  07", "East  12"),
        ("Prototype A", "Prototype B"), ("West face", "East face")][i]):
        p.label(str(j), (8+j*508,472,495,106), color, cream, label, 84, face)
    board = p.plate("mural",8,594,1008,420,"ecdeb4")
    board.ellipse((670,40,882,252),fill="#"+highlight)
    hills(board,1007,420,192,i,(bronze,color,dark))
    p.text((44,76),local,82,color,face,670,"lm",580)
    p.text((48,153),"P U L S E     /     0"+str(i+1),32,dark,"sans",620,"lm")
    p.ink()
    return p


def hall(d, art, i):
    _, gap, _, _, _, paint, accent = rooms[i]
    industrial = i >= 2
    floor = ("b18458","cdc6ac","98938b","a6a09a")[i]
    with d.at("Entry hall"):
        d.box((0,-.08,-3.8),(12,.16,7.6),floor,(PLANK,TILE,CONCRETE,CONCRETE)[i],mapped="u")
        d.box((0,4.06,-3.8),(12,.12,7.6),"e2d7bc",PAINT,mapped="d")
        d.box((0,2,-7.58),(12,4,.16),cream,PAINT,mapped="n")
        for side in (-1,1):
            d.box((side*6,2,-3.8),(.16,4,7.6),cream,PAINT,mapped=True)
            d.box((side*5.89,.58,-3.8),(.10,1.16,7.6),paint,PAINT)
            d.box((side*5.81,1.17,-3.8),(.10,.08,7.6),bronze,STEEL)
            d.box((side*(6+gap)/2,2,-.225),(6-gap,4,.19),paint,PAINT,mapped="s")
            for k in range(13):
                x=side*(gap+.15+k*(5.62-gap)/13)
                d.box((x,1.89,-.342),(.067,3.72,.07),dark if industrial else timber,OAK)
            d.box((side*(gap+.01),1.54,-.05),(.17,3.08,.80),dark,STEEL)
            d.box((side*(gap-.08),1.52,-.46),(.044,3.04,.036),bronze,STEEL)
            d.box((side*(gap-.10),1.56,-.48),(.016,2.52,.018),"fff4d2",LENS)
            d.box((side*1.01,.004,-3.8),(.072,.008,7.6),accent,PAINT)
            for z in (-1.37,-3.61,-5.85):
                d.box((side*5.79,2.56,z),(.16,2.12,1.92),paint,STEEL)
                d.box((side*5.69,2.56,z),(.063,1.87,1.75),"cde4e9",LENS)
                for j in range(7):
                    d.box((side*5.61,1.754+j*.271,z),(.117,.045,1.89),dark if industrial else timber,STEEL)
                d.lamp((side*5.40,2.48,z),3.55,.65,"cce7fe")
        d.box((0,3.48,-.20),(gap*2+.22,1.20,.32),paint,PAINT)
        d.box((0,2.91,-.03),(gap*2+.29,.13,.82),dark,STEEL)
        w = min(4.05,gap*1.87)
        d.sign((0,3.51,-.371),w,w*.159,art["arch"])
        d.box((0,2.68,-.411),(w+.06,w*.092+.054,.078),bronze,STEEL)
        d.sign((0,2.68,-.455),w,w*.092,art["way"])
        d.sign((0,3.23,.155),w,w*.163,art["local"],SOUTH)
        d.box((0,3.23,.111),(w+.068,w*.163+.07,.08),dark,STEEL)
        d.box((0,2.05,-7.33),(5.98,2.53,.17),timber,OAK)
        d.sign((0,2.05,-7.235),5.77,2.405,art["mural"],SOUTH)
        for k in range(4):
            z=-1.15-k*1.87
            d.box((0,3.88,z),(11.87,.24,.151),dark if industrial else timber,STEEL if industrial else OAK)
            for sign in (-1,1):
                if industrial:
                    d.box((sign*3,3.73,z),(3,.09,.118),"fff6cf",LENS)
                    d.lamp((sign*3,3.53,z),4,.91,"ffefd7")
                elif k%2==0:
                    pendant(d,sign*3.98,z-.72,2.34,.39,4,paint)
            d.lamp((0,3.15,z),3.58,.64,"ffebc9")
        for j in range(3):
            for s in (-1,1):
                with d.at(pos=(s*.176,.011,-3.21+.51*j),yaw=s*30):
                    d.box((0,0,0),(.424,.009,.085),cream,PAINT)
        for s in (-1,1):
            d.box((s*4.14,1.66,-.481),(2.04,.56,.138),dark,STEEL)
            d.sign((s*4.14,1.66,-.554),1.94,.453,art[str(int(s>0))])
            d.box((s*4.25,1.08,-7.12),(3.34,2.16,.62),paint,PAINT)
            for y in (.09,.61,1.14,1.67,2.18):
                d.box((s*4.25,y,-6.777),(3.37,.067,.21),timber if not industrial else bronze,OAK)


def coffee(d):
    with d.at("Library stacks"):
        for s in (-1,1):
            for row in range(4):
                x=s*4.25-1.60
                while x<s*4.25+1.53:
                    w=d.rng.uniform(.048,.142)
                    h=d.rng.uniform(.245,.45)
                    y=.129+row*.526
                    tone=d.rng.choice(("923d2d","d19b43","d0b891","316358","233b54","6a877f"))
                    d.box((x+w/2,y+h/2,-6.737),(w,h,.187),tone,PAINT,faces="neu")
                    d.box((x+w/2,y+.081,-6.639),(w*.74,.023,.014),cream,PAINT)
                    x+=w+.009
            x=4.13*s
            bistro(d,x,-3.56,.74,.67)
            for j in (-1,1):
                chair(d,x,-3.56+j*1.06,(x,-3.56))
            mug(d,x+.22,.74,-3.48)
            for k,tone in enumerate((timber,"314847","eac16e")):
                with d.at(pos=(x-.25,.765+k*.052,-3.5),yaw=k*9):
                    d.box((0,0,0),(.263,.05,.357),tone,PAINT)
                    d.box((.01,0,0),(.252,.039,.344),cream,PAINT)
            planter(d,5.23*s,0,-5.93,1.93)


def market(d):
    from relay import lunch_table
    with d.at("Fruit stalls"):
        for s in (-1,1):
            x=4.13*s
            lunch_table(d,x,-3.58,.76,3.02,1.36)
            for row in range(3):
                z=-4.53+.95*row
                d.box((x,.84,z),(1.28,.16,.92),timber,OAK)
                for j in range(3):
                    d.box((x,.82+.065*j,z),(1.31,.039,.94),bronze,OAK)
                for a in range(8):
                    for b in range(5):
                        tone=d.rng.choice(("f9ab35","db7127","f5be52") if s<0 else ("c34431","9ca74a","b32e29"))
                        d.ovoid((x-.52+a*.15,.956+d.rng.uniform(0,.06),z-.31+b*.15),(.081,.081,.081),tone,PAINT,7,4)
            for z in (-5.01,-2.15):
                d.rod((x,.77,z),(x,2.32,z),.038,dark,STEEL)
            for j in range(11):
                z=-4.93+j*.268
                shade="c44833" if j%2 else cream
                for side in (-1,1):
                    with d.at(pos=(x+.36*side,2.23,z),roll=-side*15):
                        d.box((0,0,0),(.766,.033,.27),shade,PAINT)
                    d.box((x+.72*side,2.036,z),(.04,.168,.27),shade,PAINT)
            for j in range(4):
                for k in range(8):
                    stack(d,s*4.25-1.42+.404*k,.13+.525*j,-6.744,4 if k%2 else 3,cream)


def freight(d, art):
    from parcel import pallet, carton
    with d.at("Dispatch racks"):
        for s in (-1,1):
            x=4.13*s
            for j in range(4):
                for k in range(5):
                    carton(d,art,(4.24*s-1.28+.64*k,.13+j*.525,-6.99),(.595,.424,.55),None,light=True)
            for b in range(2):
                z=-4.39+b*1.62
                pallet(d,(x,0,z),1.44,1.56)
                for level in range(2 if b==0 else 3):
                    for a in (-1,1):
                        for c in (-1,1):
                            if level==2 and a==s: continue
                            y=.18+level*.41
                            carton(d,art,(x+a*.35,y,z+c*.36),(.68,.41,.694),None,band=c>0)
                            d.sign((x+a*.35,y+.235,z+c*.36-.348),.31,.112,art[str(int(s>0))])
            for a in (-1,1):
                for z in (-5.3,-1.86):
                    d.turn((x+a*.695,0,z),[(.08,0),(.08,.13),(.056,.14),(.056,.81)],"f5ab37",STEEL,10)
                    d.turn((x+a*.695,0,z),[(.057,.6),(.057,.71)],dark,PAINT,10)
            for j in range(11):
                with d.at(pos=(s*3.04,.01,-5.43+.366*j),yaw=24):
                    d.box((0,0,0),(.52,.009,.129),"ffb83b",PAINT)


def studio(d):
    from fabrication import bench, hanging_tools
    with d.at("Truss models"):
        for s in (-1,1):
            x=4.13*s
            bench(d,(x,0,-3.58),3.23,1.32,.887,"2c4851",yaw=s*90)
            for k in range(2):
                hanging_tools(d,(s*4.25,1.56+.515*k,-6.66),13,k)
            for a in (-1,1):
                d.box((x+.34*a,.921,-3.58),(.07,.068,2.91),dark,STEEL)
                for j in range(7):
                    z=-5.02+.48*j
                    y=1.065+(.49*sin(pi*j/6) if s==1 else .396*(j%2))
                    d.rod((x+.34*a,.92,z),(x+.34*a,y,z),.024,bronze,STEEL,8)
                    if a==1:
                        d.rod((x-.34,y,z),(x+.34,y,z),.017,dark,STEEL,7)
                    if j:
                        d.rod((x+.34*a,last,z-.48),(x+.34*a,y,z),.033,"bf482e",ENAMEL,8)
                        d.rod((x+.34*a,.94,z-.48),(x+.34*a,y,z),.017,dark,STEEL,6)
                    last=y
            d.box((x,.961,-3.58),(.636,.024,2.916),"cbb591",OAK)


def summit(d,art):
    from snowline import spruce, talus, SNOW
    from ridge import section_post
    with d.at("Overlook deck"):
        for j in range(41):
            d.box((0,-.083,-.094-j*.1854),(12,.166,.184),"9b785c" if j%3 else "b69271",OAK,mapped="u")
        for s in (-1,1):
            for z in (-.48,-3.8,-7.36):
                d.rod((5.68*s,-4,z),(5.68*s,-.14,z),.215,timber,OAK,9)
            for a in (-1,1):
                d.beam((s*5.68,-2.33,-3.8),(s*5.68,-.14,-3.8+a*2.54),.172,.188,timber,OAK)
            for j in range(6):
                section_post(d,5.82*s,-.2-1.451*j,1.12)
            for y in (.46,.993,1.14):
                d.box((5.82*s,y,-3.81),(.101,.097,7.38),SNOW if y>1 else timber,OAK)
                d.box((3.47*s,y,-.16),(4.83,.097,.107),SNOW if y>1 else timber,OAK)
            d.curved((4.13*s,.116,-3.58),(1.62,.23,2.46),.31,dark,STEEL,4)
            d.ovoid((4.13*s,.242,-3.58),(.828,.246,1.18),SNOW,PAINT,11,5)
            spruce(d,4.13*s,-3.68,3.14 if s==1 else 3.88,.116,True)
            d.box((1.2*s,1.61,-.255),(.12,3.22,.138),timber,OAK)
            d.box((1.2*s,1.9,-.37),(.17,.32,.11),"ffb846",LENS)
            d.lamp((1.19*s,1.9,-.53),1.38,.9,"ffc65b")
        for j in range(9):
            section_post(d,-5.82+j*1.455,-7.455,1.12)
        for y in (.42,.79,1.1,1.18):
            d.box((0,y,-7.455),(11.7,.087,.12),SNOW if y>1.12 else timber,OAK)
        d.box((0,2.982,-.254),(2.96,.72,.161),dark,STEEL)
        d.sign((0,3.052,-.343),2.8,.439,art["arch"])
        d.sign((0,2.77,-.344),1.62,.151,art["way"])
        d.sign((0,2.982,-.161),2.8,.46,art["local"],SOUTH)
        d.box((0,3.37,-.258),(3.14,.102,.302),SNOW,PAINT)
        d.box((0,1.34,-7.305),(2.24,.914,.14),timber,OAK)
        d.sign((0,1.34,-7.224),2.1,.875,art["mural"],SOUTH)
        for j in range(3):
            for s in (-1,1):
                with d.at(pos=(s*.176,.011,-3.21+.51*j),yaw=s*30):
                    d.box((0,0,0),(.424,.009,.085),cream,PAINT)


def furnish(d,art,i):
    if i==1: market(d)
    if i==2: freight(d,art)
    if i==3: studio(d)
    if i==4: summit(d,art)


def make(i):
    d=Design(rooms[i][0],935+i)
    press=signs(i)
    if i!=4:
        hall(d,press.plates,i)
    if i==0:
        coffee(d)
    else:
        furnish(d,press.plates,i)
    press.sheet.save(OUT/(d.name+" Print.png"))
    LightBaker(d,True).bake(OUT/(d.name+" Bounce.png"))
    export(d)


if __name__=="__main__":
    prepare_fonts()
    for arg in sys.argv[1:]:
        make(int(arg))
