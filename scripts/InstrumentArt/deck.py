"""Print the response stations with the same verified OFL typefaces used in the venues."""
from pathlib import Path
from functools import lru_cache
from hashlib import sha256
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'New Unity Project/Assets/Practice/Resources'
FOLDER=ROOT/'tmp/places-out/font'
FONT='barlowcondensed-BarlowCondensed-SemiBold.ttf'

@lru_cache(None)
def face(size):
    path=FOLDER/FONT
    if sha256(path.read_bytes()).hexdigest()!='7b619d14bc2327509a9ef32b0890f709626f7ecc9ff61191c2a4314c5499d2d9':
        raise ValueError("Restore the project fonts with scripts/Places first.")
    return ImageFont.truetype(str(path),size)

ink='#102532'
mint='#6ce7ca'
orange='#ffae55'
sky='#91caff'
snow='#f1fbf9'

def text(d, x,y,t,w,h,tint=snow):
    font=face(h)
    if d.textlength(t,font=font)>w:
        font=face(int(h*w/d.textlength(t,font=font)))
    d.text((x,y),t,tint,font=font,anchor='lm')

def icon(d,i,tint):
    def line(*pts):
        d.line(pts,tint,5,joint='curve')
    def rect(x,y,w,h,r=5):
        d.rounded_rectangle((x,y,x+w,y+h),radius=r,outline=tint,width=5)
    if i in (0,8,9,10,11):
        line((37,77),(28,59),(31,55),(43,64),(43,39),(49,36),(52,58),(52,30),
             (59,30),(60,57),(62,35),(68,35),(68,59),(73,43),(79,44),(77,71),(71,84),(43,84),(37,77))
        line((42,94),(73,94))
    elif i==1:
        rect(37,28,42,72,9)
        line((51,89),(65,89))
        line((49,39),(66,39))
    elif i==2:
        rect(33,35,49,62)
        rect(45,27,24,16)
        line((45,59),(69,59))
        line((45,72),(66,72))
    elif i==3:
        rect(45,29,25,12,2)
        line((46,41),(36,59),(36,93),(79,93),(79,59),(69,41))
        line((38,66),(78,66))
    elif i==4:
        rect(23,40,70,44,10)
        line((58,50),(58,73))
        line((46,62),(70,62))
    elif i==5:
        rect(28,47,61,42,7)
        rect(40,56,36,24,4)
        line((23,34),(96,34))
    elif i==6:
        for z in (0,13,26):
            line((26,58+z),(57,45+z),(88,58+z))
    elif i==7:
        rect(24,46,68,45)
        rect(43,31,30,15)
        line((26,66),(90,66))
    elif i==12:
        line((29,83),(74,38),(86,50),(41,95),(29,83))
        line((41,70),(53,82))
    elif i==13:
        rect(26,42,64,53,9)
        line((39,41),(39,30),(77,30),(77,41))
        line((26,60),(90,60))
    else:
        line((25,63),(43,63),(51,44),(63,83),(71,63),(90,63))

def sheet():
    # Cell indices shared with InstrumentDeck. Labels include a generous mip-safe gutter.
    rows=['Gloves','Phone','Check card','Water','Pressure pad','Tourniquet','Dry gauze','Dry layers',
          'Back blow','Thrust glove','Rub glove','Band release','Injector','Personal items','Recovery','Field kit']
    out=Image.new('RGB',(2048,1024),ink)
    for i,name in enumerate(rows):
        img=Image.new('RGB',(512,128),ink)
        d=ImageDraw.Draw(img)
        accent=orange if i in (4,5,8,9,10,11,12) else sky if i in (3,6,7) else mint
        d.rounded_rectangle((12,13,104,114),16,fill='#1b3e50')
        icon(d,i,accent)
        text(d,124,60,name,366,80)
        out.paste(img,(i%4*512,i//4*128))
    for i,(title,detail) in enumerate([('P U L S E','FIELD  EQUIPMENT'),('FIELD  KIT','LIFT  HANDLE'),('P U L S E','RESPONSE  STATION'),('Personal items','WITH  OWNER'),('Recovery kit','SEPARATE  STAND')]):
        img=Image.new('RGB',(512,128),ink)
        d=ImageDraw.Draw(img)
        if i>=3:
            d.rounded_rectangle((16,36,122,100),14,outline=mint,width=6)
            d.line([(16,59),(122,59)],mint,5)
            d.line([(45,37),(45,22),(90,22),(90,37)],mint,5)
            d.rounded_rectangle((58,52,80,74),5,fill=mint)
        else:
            d.line([(16,67),(42,67),(55,43),(72,95),(91,24),(105,67),(132,67)],mint,9,joint='curve')
        text(d,158,41,title,338,69)
        text(d,160,97,detail,336,34,mint)
        out.paste(img,(512*(i%4),512+(i//4)*128))
    out.save(OUT/'DeckPrint.png')

if __name__=='__main__':
    sheet()
