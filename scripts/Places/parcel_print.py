"""Riverside depot. Enamel lane numbers, carton markings and a shared dispatch timetable."""
from printwork import Press

INK, PAPER, YELLOW = "163543","fcf3db","f3b648"
TEAL, CORAL, BLUE = "176764","c65532","2c5167"


def stencil(d, x, y, width, base, stripe):
    """A folded carrying strap connects two opposing corners of a shipping carton."""
    def corners(*points):
        return [(x+a*width, y+b*width) for a,b in points]
    d.polygon(corners((.08,.29),(.51,.06),(.93,.29),(.5,.52)),fill="#"+base)
    d.polygon(corners((.08,.34),(.48,.56),(.48,.96),(.08,.74)),fill="#"+base)
    d.polygon(corners((.93,.34),(.53,.56),(.53,.96),(.93,.74)),fill="#"+base)
    d.polygon(corners((.27,.19),(.4,.12),(.818,.36),(.818,.61),(.707,.676),(.707,.43)),fill="#"+stripe)


def manifest(p, key, x, base, terminal=False):
    # A repeated route and scheduled arrival tie printed labels, depot signage and clerk monitor together.
    d=p.plate(key,x,438,761,551,base)
    dark=terminal
    fg, line=(PAPER,"84b7be") if dark else (INK,"687a82")
    d.rectangle((0,0,760,93),fill="#"+(TEAL if dark else INK))
    stencil(d,14,6,80,YELLOW,INK)
    p.text((104,43),"Dispatch desk" if dark else "RIVERSIDE    /    DOCK PLAN",46,PAPER,
           "sans" if dark else "head",744,"lm",550)
    p.text((720,46),"B2",38,PAPER,"head",600,"rm")
    for xx,txt in ((30,"BAY"),(147,"ROUTE"),(500,"VAN"),(623,"TIME")):
        p.text((xx,137),txt,25,line,"sans",730,"lm")
    for j,(label,destination,code,when) in enumerate((
        ("01","North Ridge","18","09.30"),("02","Relay Hall","24","10.15"),
        ("03","Switchback","05","11.20"),("04","Workshop","11","12.45"))):
        top=164+j*81
        d.line((27,top,716,top),fill="#"+line,width=2)
        for xx,txt in ((38,label),(144,destination),(515,code),(618,when)):
            p.text((xx,top+39),txt,36,fg,"sans",668,"lm")
    d.line((27,490,716,490),fill="#"+line,width=2)
    p.text((27,518),"MORNING SHIFT     /     LOCAL RUNS",24,line,"sans",655,"lm")
    p.ink()


def sticker(p,key,y,van,route,tag,tone):
    d=p.plate(key,1562,y,476,310,"fbf7e8")
    d.rectangle((0,0,475,73),fill="#"+tone)
    p.text((23,32),route,43,PAPER,"sans",850,"lm",312)
    p.text((443,33),tag,47,PAPER,"head",600,"rm")
    p.text((24,110),"VAN   "+van,45,INK,"head",600,"lm")
    p.text((449,111),"RIVERSIDE     7",29,INK,"sans",650,"rm")
    d.line((21,147,453,147),width=3,fill="#"+INK)
    # Decorative inventory strokes only. These do not encode a real destination.
    for i in range(45):
        x=22+i*9.53
        d.rectangle((x,165,x+1+(i*i*3+i)%7,246),fill="#"+INK)
    p.text((238,279),"PX   07180   "+van+"  /  0"+tag,24,INK,"sans",740)
    p.ink()


def plates():
    p=Press()
    d=p.plate("brand",8,8,1288,236,INK)
    stencil(d,21,15,199,YELLOW,INK)
    p.text((251,112),"PARCEL EXCHANGE",167,PAPER,"head",600,"lm",1000)
    p.ink()
    d=p.plate("van",1312,8,726,236,YELLOW)
    stencil(d,12,7,213,INK,YELLOW)
    p.text((255,64),"PARCEL",104,INK,"head",600,"lm")
    p.text((255,164),"EXCHANGE",106,INK,"head",600,"lm",445)
    p.ink()
    for i,tag in enumerate(("RECEIVING","RECEIVING","OUTBOUND","OUTBOUND")):
        d=p.plate("bay"+str(i+1),8+512*i,260,494,164,INK)
        d.rectangle((0,0,155,164),fill="#"+YELLOW)
        p.text((79,74),f"0{i+1}",121,INK,"head")
        p.text((325,78),tag,71,PAPER,"head",600,"mm",301)
        p.ink()
    manifest(p,"plan",8,PAPER)
    manifest(p,"monitor",785,"193343",True)
    sticker(p,"cafe",438,"05","Switchback","03",TEAL)
    sticker(p,"relay",764,"24","Relay Hall","02",BLUE)
    sticker(p,"ridge",1090,"18","North Ridge","01",CORAL)
    d=p.plate("caution",8,1005,465,397,YELLOW)
    d.rectangle((8,8,456,388),outline="#"+INK,width=7)
    d.polygon(((66,179),(149,29),(232,179)),fill="#"+INK)
    p.text((149,118),"!",102,YELLOW,"head")
    p.text((341,94),"SLOW",82,INK,"head",600,"mm",185)
    p.text((236,245),"WATCH FOR",68,INK,"sans",880)
    p.text((236,320),"PEDESTRIANS",63,INK,"sans",880,"mm",396)
    p.ink()
    d=p.plate("scale",489,1005,555,216,"273840")
    d.rounded_rectangle((21,20,531,173),20,fill="#b6d7be")
    p.text((332,87),"38.50",125,INK,"head",600,"rm",284)
    p.text((467,92),"kg",87,INK,"sans",700,"rm")
    p.text((276,194),"PX   250      /      FLOOR SCALE",20,PAPER)
    p.ink()
    p.label("dock",(489,1237,555,165),BLUE,PAPER,"FREIGHT ACCESS",88)
    d=p.plate("keep",1060,1005,486,233,YELLOW)
    p.text((240,106),"KEEP CLEAR",93,INK,"head")
    for y in (0,202):
        for i in range(-1,8):
            x=i*75
            d.polygon(((x,y),(x+35,y),(x+53,y+31),(x+18,y+31)),fill="#"+INK)
    p.ink()
    p.label("staff",(1060,1254,486,148),TEAL,PAPER,"STAFF ONLY",83)
    for i,(key,tag,tone) in enumerate((("dispatch","DISPATCH OFFICE",TEAL),
                                         ("vanline","RIVERSIDE    /    07",INK),
                                         ("sort","PARCEL SORT",BLUE))):
        p.label(key,(8+681*i,1419,666,170),tone,PAPER,tag,112)
    for i,(key,tag) in enumerate((("A1","A 01"),("A2","A 02"),("B1","B 01"),("B2","B 02"))):
        p.label(key,(8+277*i,1605,261,204),YELLOW,INK,tag,119)
    p.label("desk",(1116,1605,922,204),TEAL,PAPER,"DRIVER CHECK-IN",146)
    p.label("protect",(8,1825,901,211),BLUE,PAPER,"USE WALKWAY",146)
    p.label("reserve",(925,1825,599,211),YELLOW,INK,"SORT  03",134)
    d=p.plate("up",1540,1825,498,211,INK)
    for x in (65,147):
        d.polygon(((x,30),(x+33,88),(x+11,88),(x+11,157),(x-11,157),(x-11,88),(x-33,88)),fill="#"+PAPER)
    d.line((32,174,185,174),fill="#"+PAPER,width=10)
    p.text((318,66),"THIS SIDE",48,PAPER,"head")
    p.text((318,133),"UP",79,PAPER,"head")
    p.ink()
    return p
