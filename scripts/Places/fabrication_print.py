"""Technical drawing for the North Ridge sign bracket and the fabrication shop's enamel plates."""
from math import cos, sin, pi
from printwork import Press

RUST, CREAM, INK = "aa4230","fff2d4","203531"
CYAN, BLUE, OIL = "9fdbe4","214a70","375852"
MARIGOLD="e3a449"


def bolt(d, x, y, radius, tone, fill):
    d.regular_polygon((x,y,radius),6,rotation=30,fill="#"+tone)
    d.ellipse((x-radius*.50,y-radius*.50,x+radius*.50,y+radius*.50),fill="#"+fill)


def blueprint(p):
    # Orthographic views of an imaginary horizontal sign support. All dimensions are fictional.
    d=p.plate("plan",8,8,1008,706,BLUE)
    for x in range(23,996,32):
        d.line((x,20,x,574),fill="#2c5877")
    for y in range(23,574,32):
        d.line((21,y,985,y),fill="#2c5877")
    d.rectangle((21,20,987,683),outline="#"+CYAN,width=3)
    def path(*pts,w=3,tone=CREAM):
        d.line(pts,fill="#"+tone,width=w,joint="curve")
    def circle(x,y,r,tone=CREAM,w=3):
        d.ellipse((x-r,y-r,x+r,y+r),outline="#"+tone,width=w)
    def leader(x1,x2,y,caption):
        path((x1,y-16),(x1,y+15),tone=CYAN)
        path((x2,y-16),(x2,y+15),tone=CYAN)
        path((x1,y),(x2,y),tone=CYAN)
        for x,side in ((x1,1),(x2,-1)):
            path((x+11*side,y-6),(x,y),(x+11*side,y+6),tone=CYAN)
        p.text(((x1+x2)//2,y-23),caption,23,CYAN,"sans",525)
    # Front elevation with fixing plate, folded flange and four holes.
    p.text((52,69),"NORTH RIDGE   /   TRAIL SIGN",31,CREAM,"sans",690,"lm")
    d.rounded_rectangle((83,117,289,478),22,outline="#"+CREAM,width=4)
    for x in (127,245):
        for y in (162,433):
            circle(x,y,15)
            path((x-26,y),(x+26,y),w=2,tone=CYAN)
            path((x,y-26),(x,y+26),w=2,tone=CYAN)
    d.rectangle((124,246,249,319),outline="#"+CREAM,width=4)
    d.rectangle((135,257,238,308),outline="#"+CREAM,width=3)
    leader(83,289,531,"90")
    path((186,319),(186,351),(370,351),(407,305),tone=CYAN)
    circle(412,297,6,CYAN)
    p.text((415,276),"B",24,CYAN)
    # Section with triangulated gusset and bolt sleeve.
    d.rectangle((481,139,507,472),outline="#"+CREAM,width=4)
    d.rectangle((507,179,920,247),outline="#"+CREAM,width=4)
    path((507,247),(751,247),(507,412),(507,247),w=4)
    path((527,264),(690,264),(527,373),(527,264),w=3)
    for x in (768,868):
        circle(x,214,16)
        path((x-29,214),(x+29,214),w=2,tone=CYAN)
        path((x,184),(x,242),w=2,tone=CYAN)
    for k in range(13):
        y=144+k*25
        path((484,y+16),(505,y),w=1)
    leader(507,920,110,"180")
    leader(768,868,302,"44")
    path((589,355),(691,416),(916,416),tone=CYAN)
    p.text((802,389),"GUSSET",23,CYAN)
    p.text((699,516),"SECTION   B",27,CREAM)
    path((21,575),(987,575),tone=CYAN)
    path((667,575),(667,683),tone=CYAN)
    path((833,575),(833,683),tone=CYAN)
    p.text((49,626),"SIGN BRACKET",61,CREAM,"head",600,"lm")
    p.text((499,627),"P  /  110",39,CYAN,"head")
    p.text((749,605),"UNITS",22,CYAN)
    p.text((749,651),"mm",35,CREAM)
    p.text((908,605),"ISSUE",22,CYAN)
    p.text((908,651),"04",35,CREAM)
    p.ink()


def plates():
    p=Press()
    blueprint(p)
    d=p.plate("shop",1032,8,1005,210,RUST)
    bolt(d,117,108,85,CREAM,RUST)
    p.text((239,91),"FABRICATION",149,CREAM,"head",600,"lm",726)
    d.line((244,180,958,180),fill="#"+CREAM,width=4)
    p.ink()
    d=p.plate("assembly",1032,234,1005,219,INK)
    d.rectangle((0,0,213,219),fill="#"+RUST)
    p.text((107,99),"04",164,CREAM,"head")
    p.text((246,99),"ASSEMBLY FLOOR",125,CREAM,"head",600,"lm",720)
    p.ink()
    p.label("office",(1032,469,1005,245),OIL,CREAM,"SUPERVISOR",178)
    d=p.plate("eyes",8,730,474,539,"f8e9c7")
    d.rectangle((0,0,474,86),fill="#"+OIL)
    p.text((237,41),"WORKSHOP",52,CREAM,"sans",820)
    d.ellipse((112,107,364,359),fill="#"+BLUE)
    d.line(((135,206),(188,190),(286,190),(341,206)),fill="#"+CREAM,width=9)
    for x in (188,286):
        d.rounded_rectangle((x-41,212,x+41,274),19,outline="#"+CREAM,width=11)
        d.line((x-25,253,x-9,232),fill="#"+CREAM,width=6)
    d.line((219,228,252,228),fill="#"+CREAM,width=13)
    p.text((239,412),"EYE PROTECTION",58,INK,"head")
    p.text((240,476),"REQUIRED",74,INK,"head")
    p.ink()
    d=p.plate("isolate",498,730,474,539,MARIGOLD)
    d.rectangle((9,9,464,529),outline="#"+INK,width=6)
    d.polygon(((52,305),(237,29),(421,305)),fill="#"+INK)
    d.rounded_rectangle((185,188,289,262),13,fill="#"+MARIGOLD)
    d.arc((204,132,270,215),180,360,fill="#"+MARIGOLD,width=15)
    for x in (211,263):
        d.line((x,164,x,202),fill="#"+MARIGOLD,width=15)
    d.ellipse((226,204,248,226),fill="#"+INK)
    d.line((237,216,237,240),fill="#"+INK,width=6)
    p.text((238,365),"ISOLATE BEFORE",60,INK,"head",600,"mm",417)
    p.text((238,452),"SERVICE",87,INK,"head")
    p.ink()
    d=p.plate("machine",988,730,567,407,INK)
    d.rectangle((0,0,567,69),fill="#"+OIL)
    p.text((23,34),"Inspection cell",36,CREAM,"sans",750,"lm")
    d.ellipse((511,18,546,53),fill="#9ad2a1")
    p.text((23,118),"Sign bracket",33,CREAM,"sans",630,"lm")
    p.text((534,117),"P  /  110",31,CREAM,"head",600,"rm")
    for i,label in enumerate(("Guard","Probe","Carrier")):
        y=198+i*72
        d.line((19,y-32,542,y-32),fill="#"+CYAN,width=2)
        p.text((24,y+4),label,29,CYAN,"sans",530,"lm")
        p.text((529,y+4),("Closed","Online","Locked")[i],29,CREAM,"sans",640,"rm")
    p.ink()
    d=p.plate("apron",1571,730,466,539,OIL)
    bolt(d,233,167,134,CREAM,OIL)
    p.text((235,370),"TOOL CRIB",76,CREAM,"head")
    p.text((235,465),"BAY    04",42,CREAM,"sans",850)
    p.ink()
    p.label("tag",(988,1153,567,116),RUST,CREAM,"LOCKED OUT",78)
    for k,(key,name) in enumerate((("robot","INSPECTION CELL"),("store","STOCK ROOM"),
                                   ("equipment","SAFETY EQUIPMENT"))):
        p.label(key,(8+681*k,1285,666,162),RUST if k!=1 else OIL,CREAM,name,109)
    p.label("bay",(8,1463,408,217),RUST,CREAM,"BAY   04",103)
    p.label("fit",(432,1463,615,217),OIL,CREAM,"FITTING",121)
    p.label("visitor",(1063,1463,974,217),OIL,CREAM,"OBSERVATION WINDOW",133)
    for k,tag in enumerate(("D-04","D-05","D-06","A-01","A-02","P-110")):
        p.label(tag,(8+341*k,1696,324,153),MARIGOLD,INK,tag,107)
    p.label("crib",(8,1865,609,173),RUST,CREAM,"TOOL CRIB",113)
    p.label("review",(633,1865,748,173),OIL,CREAM,"DRAWING OFFICE",108)
    p.label("parts",(1397,1865,641,173),INK,CREAM,"PARTS DESK",112)
    return p
