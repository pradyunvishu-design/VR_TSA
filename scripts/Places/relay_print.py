"""Painted enamel wayfinding, ingredients, an analog dial and the Relay transit diagram."""
from math import cos, pi, sin
from printwork import Press

BLUE, ORANGE, BONE, GOLD = "203f5c", "c14c32", "fcf1d4", "ecaf44"
MINT, SLATE = "5d9588", "213846"


def roundel(d, x, y, r, base, accent):
    for offset in (-1, 1):
        d.arc((x-r,y-r,x+r,y+r), 16+(offset+1)*90, 164+(offset+1)*90, fill="#"+base, width=int(r*.226))
    d.line((x-r*1.1,y,x+r*1.1,y),fill="#"+accent,width=int(r*.19))
    d.ellipse((x-r*.26,y-r*.26,x+r*.26,y+r*.26),fill="#"+accent)


def menu(p,key,x,title,items,base):
    d = p.plate(key,x,729,495,511,base)
    p.text((26,57),title,55,BONE,"sans",820,"lm",430)
    d.line((28,103,465,103),fill="#"+GOLD,width=5)
    for i,(dish,side,price) in enumerate(items):
        y = 155+i*108
        p.text((29,y),dish,37,BONE,"sans",700,"lm",364)
        p.text((459,y),price,36,BONE,"sans",750,"rm")
        p.text((29,y+40),side,23,"f8e9b3","sans",475,"lm",425)
    d.line((29,449,463,449),fill="#"+GOLD,width=3)
    p.text((29,475),"LUNCH    /    11 AM – 3 PM",22,BONE,"sans",730,"lm")
    p.ink()


def plates():
    p=Press()
    d=p.plate("hall",8,8,1301,262,BLUE)
    roundel(d,147,130,101,BONE,GOLD)
    p.text((275,118),"RELAY HALL",236,BONE,"head",600,"lm",962)
    p.ink()
    d=p.plate("station",1325,8,711,262,GOLD)
    roundel(d,122,132,83,BLUE,ORANGE)
    p.text((225,84),"NORTH RIDGE",87,BLUE,"head",600,"lm",456)
    p.text((229,177),"SHUTTLE    /    04",45,BLUE,"sans",850,"lm",469)
    p.ink()
    for i,(key,tag,base,number) in enumerate((("plates","HOT PLATES",ORANGE,"01"),
                                               ("salad","SALAD BOWLS","306962","02"),
                                               ("garden","GARDEN GRILL",BLUE,"03"))):
        d=p.plate(key,8+i*680,286,665,180,base)
        d.ellipse((23,27,149,153),fill="#"+BONE)
        p.text((86,86),number,73,base,"head")
        p.text((177,83),tag,95,BONE,"head",600,"lm",453)
        p.ink()
    p.label("south",(8,482,810,174),BLUE,BONE,"SOUTH COMMONS",112,"head")
    p.label("return",(834,482,595,174),GOLD,SLATE,"TRAY RETURN",111,"head")
    p.label("water",(1445,482,592,174),BLUE,BONE,"COLD WATER",103,"head")
    for i, label in enumerate(("FRESH FRUIT","DRINKS","DISHES","CUTLERY")):
        p.label("sm"+str(i),(8+i*510,672,494,42),SLATE,BONE,label,40,"head")

    menu(p,"menu1",8,"Hot plates",(("Roast chicken","Herbed rice and lemon","11"),
                                      ("Baked lasagna","Tomato and basil","10"),
                                      ("Soup of the day","With a warm roll","6")),BLUE)
    menu(p,"menu2",519,"Salad bowls",(("Garden crunch","Greens, cucumber, radish","8"),
                                        ("Autumn grain","Barley, pumpkin, feta","9"),
                                        ("Citrus chicken","Orange, mint, wild rice","11")),"276456")
    d=p.plate("clock",1030,729,511,511,BONE)
    for minute in range(60):
        t=2*pi*minute/60
        r=215 if minute%5==0 else 229
        line=lambda a: (255+a*sin(t),255-a*cos(t))
        d.line((line(r),line(242)),fill="#"+BLUE,width=9 if minute%5==0 else 3)
        if minute%5==0:
            p.text(line(178),str(minute//5 or 12),60,BLUE,"head")
    roundel(d,255,184,24,BLUE,ORANGE)
    p.text((255,334),"RELAY",28,BLUE,"sans",800)
    p.ink()
    d=p.plate("fruit",1557,729,481,511,"e49e38")
    p.text((29,72),"Market day",77,BLUE,"serif",590,"lm",426)
    p.text((31,150),"SATURDAYS   8 – 11",35,BLUE,"sans",750,"lm")
    for i,(x,y,s,c) in enumerate(((294,281,95,"c25033"),(93,397,125,"cc5a30"),(319,465,147,"f9cf72"))):
        d.ellipse((x-s,y-s,x+s,y+s),fill="#"+c)
        d.ellipse((x-.72*s,y-.32*s,x-.32*s,y+.11*s),fill="#efab47")
        d.polygon(((x,y-.88*s),(x+.63*s,y-1.11*s),(x+s,y-1.58*s),(x+.29*s,y-1.31*s)),fill="#2f6557")
    p.ink()

    d=p.plate("map",8,1256,1271,554,BONE)
    roundel(d,81,75,48,BLUE,ORANGE)
    p.text((157,75),"The neighborhood line",59,BLUE,"sans",800,"lm")
    d.line(((0,391),(207,391),(340,253),(732,253),(900,391),(1269,391)),fill="#"+ORANGE,width=23)
    d.line(((122,550),(312,348),(809,348),(1010,156),(1280,156)),fill="#"+MINT,width=21)
    for x,y,name,dy in ((113,391,"Switchback",-61),(393,253,"Relay Hall",-56),
                        (682,253,"The Exchange",-56),(1107,391,"North Ridge",63),
                        (498,348,"Library",61),(1181,156,"Works",54)):
        d.ellipse((x-22,y-22,x+22,y+22),fill="#"+BONE,outline="#"+BLUE,width=11)
        p.text((x,y+dy),name,31,BLUE,"sans",760)
    d.line((802,501,859,501),fill="#"+ORANGE,width=11)
    p.text((876,499),"01  LOCAL",22,BLUE,"sans",720,"lm")
    d.line((1008,501,1065,501),fill="#"+MINT,width=11)
    p.text((1082,499),"04  EXPRESS",22,BLUE,"sans",720,"lm")
    p.ink()
    d=p.plate("lunch",1295,1256,743,554,"f4e7c4")
    p.text((36,54),"Lunch on the line",69,BLUE,"sans",780,"lm")
    p.text((40,122),"RELAY HALL    /    LUNCH SERVICE",28,ORANGE,"sans",790,"lm")
    d.polygon(((55,283),(672,283),(656,473),(533,540),(210,540),(79,468)),fill="#2c786b")
    d.ellipse((55,188,672,390),fill="#256052")
    d.ellipse((80,203,649,373),fill="#f0bf6e")
    for x,y,c in ((317,252,"b24828"),(376,300,"e1923e"),(455,287,"b85529"),(180,305,"b14b2c")):
        d.ellipse((x-51,y-26,x+51,y+26),fill="#"+c)
    d.ellipse((193,223,342,313),fill="#fff1da")
    d.ellipse((233,240,306,296),fill="#efa133")
    d.line((540,279,670,120), fill="#"+BLUE,width=12)
    d.line((518,265,635,104), fill="#"+BLUE,width=12)
    p.ink()
    p.label("train",(8,1826,881,211),BLUE,BONE,"04   /   RIDGE EXPRESS",88,"head")
    p.label("kiosk",(905,1826,680,211),ORANGE,BONE,"ORDER & PICK UP",85,"head")
    d=p.plate("logo",1601,1826,437,211,BLUE)
    roundel(d,88,106,64,BONE,GOLD)
    p.text((175,100),"RELAY",88,BONE,"head",600,"lm")
    p.ink()
    return p
