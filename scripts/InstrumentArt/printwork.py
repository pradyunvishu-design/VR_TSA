"""Original marks, letterforms and surface printing for the PULSE field instruments."""
from dataclasses import dataclass
from functools import lru_cache

import numpy as np
from PIL import Image, ImageDraw

# Hand-drawn, seven-unit caps. Each pair is a point. Spaces lift the pen.
PATHS = {
    'A':'07051120405557 0555', 'B':'07004051524303 4354564707',
    'C':'5140100106174756', 'D':'0700304152563707',
    'E':'50000757 0444', 'F':'070050 0444', 'G':'50201001061747565434',
    'H':'0007 5057 0353', 'I':'2027 0040 0747', 'J':'10505647170605',
    'K':'0007 0450 2357', 'L':'000757', 'M':'0700235057',
    'N':'07005750', 'O':'104051564717060110', 'P':'07004051534404',
    'Q':'104051564717060110 3557', 'R':'07004051534404 3457',
    'S':'514010010213435456471706', 'T':'0060 3037', 'U':'000617475650',
    'V':'00273750', 'W':'0017335760', 'X':'0057 0750',
    'Y':'003460 3437', 'Z':'00500757',
    '0':'104051564717060110 1542', '1':'022027 0747',
    '2':'01104051520757', '3':'0050334354564707 2343', '4':'4047 30140565',
    '5':'50000343545556471706', '6':'5040200106174756544304',
    '7':'005017', '8':'104051524313020110 1304061747565443', '9':'53564707 534413020110405153',
    ' ':'','/':'0740','.':'0607',':':'0102 0506','-':'0343','+':'0353 3136',
}


# sRGB color, microsurface roughness and finish.
SWATCHES = {
    'night': ('101F2A', .58, ''), 'ink': ('1A3443', .52, ''), 'rubber': ('21323A', .71, 'grain'),
    'carbon': ('364756', .55, ''), 'stone': ('667C83', .62, ''), 'sea': ('195761', .43, 'grain'),
    'teal': ('16766F', .48, ''), 'mint': ('68CCB7', .45, ''), 'frost': ('B6DED8', .56, ''),
    'ice': ('D4ECE8', .48, ''), 'pale': ('F5F3E8', .45, ''), 'ivory': ('DFE3DA', .45, 'grain'),
    'amber': ('FFB34D', .38, ''), 'orange': ('FA681B', .34, ''), 'rust': ('B84426', .56, ''),
    'blue': ('1264E1', .36, ''), 'deepblue': ('164293', .4, ''), 'sky': ('7EC1EA', .47, ''),
    'metal': ('A0B6B9', .24, ''), 'chrome': ('D1DAD7', .19, ''), 'gunmetal': ('52626D', .31, ''),
    'white': ('FFFFFF', .54, ''), 'grey': ('AFBABE', .44, ''), 'trainer': ('CFD4DA', .44, ''),
    'web': ('273945', .91, 'web'), 'flap': ('4D6269', .83, 'web'),
    'wool': ('196465', .97, 'grain'), 'cuff': ('224955', .87, 'web'),
    'glove': ('52BAB4', .65, 'grain'), 'glove2': ('278E91', .65, 'grain'),
    'pad': ('EBE8D8', .93, 'gauze'), 'edge': ('C3C8B7', .92, 'web'),
    'sterile': ('F7F5E8', .86, 'gauze'), 'fleece': ('CC522C', .9, 'grain'),
    'bottle': ('70A9C1', .36, ''), 'seal': ('347AA8', .48, ''),
    'cold': ('98D5E0', .57, 'grain'), 'glass': ('0E1921', .11, ''),
    'brick': ('922F24', .76, 'web'), 'stitch': ('87ABA5', .85, ''),
}


def color(name):
    h = SWATCHES[name][0] if name in SWATCHES else name
    return tuple(bytes.fromhex(h))


def text_pen(draw, string, box, tint='ink', weight=1, spacing=2.1, align='middle'):
    glyphs = []
    width = 0.
    for letter in string:
        lines = []
        maxx = 0
        for stroke in PATHS[letter].split():
            points = [(int(x), int(y)) for x, y in zip(stroke[::2], stroke[1::2])]
            maxx = max(maxx, max(x for x, y in points))
            lines.append(points)
        glyphs.append((width, lines))
        width += max(maxx, 1 if letter != ' ' else 2.3) + spacing
    width -= spacing
    x, y, sx, sy = box
    k = min(sx/(width + weight), sy/(7 + weight))
    x += (sx-k*width)*.5 if align == 'middle' else k*weight*.5
    y += (sy-k*7)*.5
    line = max(1, round(weight*k))
    for offset, strokes in glyphs:
        for points in strokes:
            coords = [(x + k*(xx+offset), y + k*yy) for xx, yy in points]
            draw.line(coords, fill=color(tint), width=line, joint='curve')
            if line < 2:
                continue
            r = (line-1)*.5
            for u, v in coords:
                draw.ellipse((u-r, v-r, u+r, v+r), fill=color(tint))


class Label:
    def __init__(self, width, height, base='pale'):
        self.im = Image.new('RGB', (width*2, height*2), color(base))
        self.draw = ImageDraw.Draw(self.im)
        self.w, self.h = width, height

    def type(self, text, x, y, w, h, tint='ink', weight=1, spacing=2.1, align='middle'):
        text_pen(self.draw, text, (x*2, y*2, w*2, h*2), tint, weight, spacing, align)
        return self

    def rect(self, x, y, w, h, tint, r=0):
        self.draw.rounded_rectangle((2*x, 2*y, 2*(x+w), 2*(y+h)), fill=color(tint), radius=2*r)
        return self

    def line(self, points, tint='mint', w=3):
        self.draw.line([(x*2, y*2) for x, y in points], fill=color(tint), width=round(w*2), joint='curve')
        return self

    def dot(self, x, y, r, tint):
        self.draw.ellipse(((x-r)*2, (y-r)*2, (x+r)*2, (y+r)*2), fill=color(tint))
        return self

    def wave(self, x, y, w, tint):
        coords = [(0, .5), (.2, .5), (.34, .32), (.46, .80), (.58, .08), (.7, .5), (1, .5)]
        return self.line([(x+u*w, y+v*w) for u, v in coords], tint, max(2, .086*w))


def artwork():
    panels = {}
    def add(key, art, roughness=.59, emission=0):
        panels[key] = (art.im.resize((art.w, art.h), Image.Resampling.LANCZOS), roughness, emission)

    # The cap and tip cues are also readable by shape and in profile.
    sleeve = Label(864, 424, 'trainer')
    sleeve.rect(0,0,864,44,'ink').type('PULSE     /     EPINEPHRINE', 38,8,790,28,'white',1.1,2.8)
    sleeve.type('TRAINER',126,77,612,94,'ink',1.75,2.45)
    sleeve.rect(108,200,648,65,'ink',13)
    sleeve.type('NO NEEDLE   /   NO MEDICINE',119,216,626,34,'pale',1.24)
    sleeve.type('OUTER THIGH    /    3 S AFTER POP',84,290,711,31,'ink',1.08)
    for x, s, tint in ((54,-1,'deepblue'),(808,1,'rust')):
        for k in range(2):
            stem = x + s*(k*25-10)
            sleeve.line([(stem-9*s,95),(stem+9*s,124),(stem-9*s,153)],tint,11)
    sleeve.rect(0,369,864,55,'grey').type('PRACTICE DEVICE ONLY',20,382,824,27,'ink',1.05,3)
    add('barrel', sleeve, .42)
    cap = Label(350, 88, 'deepblue').type('PULL',108,23,209,42,'white',1.4,3)
    cap.line([(33,43),(92,43)],'white',7).line([(52,23),(30,43),(52,63)],'white',7)
    add('pull', cap, .4)

    for connected in (False, True):
        phone = Label(328, 644, 'night')
        phone.wave(23,14,51,'mint').type('PULSE',89,28,114,22,'ice',1.4,2.8)
        for i in range(4): phone.rect(251+i*13,47-4*i,8,7+4*i,'ice',3)
        phone.rect(26,79,276,2,'carbon')
        phone.type('SIMULATED CALL',20,110,288,21,'frost',1.0,2.6)
        phone.type('911',16,164,296,98,'white',1.5)
        phone.type('CONNECTED' if connected else 'EMERGENCY',24,296,280,24,'mint',1.05,2.6)
        for i in range(29):
            high = (np.cos(i*1.26)**2*.61+np.cos(i*3.9)**2*.35)*48 if connected else 2
            phone.rect(35+i*9,373-high*.5,4,high+1,'mint',2)
        phone.dot(164,483,60,'rust' if connected else 'teal')
        if connected:
            phone.line([(131,500),(131,483),(142,474),(185,474),(196,483),(196,500)],'white',11)
        else:
            phone.line([(146,449),(131,462),(135,477),(152,496),(176,511),(186,511),(201,496)],'white',12)
            phone.line([(146,449),(161,464),(151,477)],'white',12)
            phone.line([(201,497),(186,482),(176,493)],'white',12)
        phone.type('PRACTICE ONLY',25,588,278,16,'grey',1.0)
        add('live' if connected else 'phone', phone, .26, .40)

    head = Label(700, 160, 'sea')
    head.wave(18,11,134,'mint').type('PULSE',194,30,351,72,'white',1.53,2.73)
    head.type('FIELD  KIT',195,117,346,22,'ice',1.15,3.2)
    for x in (581,610,639):
        head.line([(x,113),(x+30,43)],'amber' if x==639 else 'mint',13)
    add('brand',head)
    inner = Label(719,156,'ink').wave(24,19,123,'mint')
    inner.type('FIELD KIT',181,20,493,66,'white',1.52,2.35,'left')
    inner.type('PULSE   /   SIMULATION',183,108,468,26,'mint',.98,2.4,'left')
    add('case',inner)
    for code, primary, secondary, hue in (
            ('press', 'PRESSURE', 'WOUND DRESSING','rust'),
            ('dry', 'DRY GAUZE', 'LOOSE  /  SOFT','seal'),
            ('cloth', 'CLOTH', 'CLEAN + DAMP','teal'),
            ('bag', 'SEALED BAG', 'WATERPROOF','teal'),
            ('icebag', 'COOLING', 'OUTER POUCH','seal'),
            ('carry', 'RECOVERY', 'INSULATED KIT','teal'),
            ('summer', 'DRINKING', 'WATER','seal'),
            ('warm', 'DRY LAYERS', 'THERMAL KIT','sea'),
            ('gloves', 'GLOVES', 'ONE PAIR','teal'),
            ('loose', 'PRACTICE', 'HAND CONTACT','carbon'),
            ('tqc', 'TOURNIQUET','PRACTICE','rust'),
            ('record', 'CHECK', 'OBSERVATIONS','sea')):
        t = Label(352,126,'white').rect(0,0,23,126,hue)
        for y in (21,38,55):
            t.rect(7,y,9,8,'white')
        t.type(primary,42,14,297,46,'night',1.46,1.72,'left')
        t.rect(44,70,274,3,hue).type(secondary,45,87,282,21,hue,1.1,2.28,'left')
        add(code,t,.76 if code!='bag' else .52)
    tab = Label(310,120,'pale').type('TIME',18,12,260,33,'ink',1.27,2.7)
    tab.rect(24,91,98,5,'ink').rect(184,91,98,5,'ink').dot(153,72,4,'ink').dot(153,87,4,'ink')
    add('time',tab,.82)
    arrow = Label(146,60,'orange').line([(20,30),(120,30)],'night',7)
    arrow.line([(94,10),(120,30),(94,50)],'night',7)
    add('arrow',arrow)
    memo = Label(270,315,'pale').type('CHECK',16,21,233,38,'sea',1.25)
    for i in range(4):
        y=91+56*i
        memo.rect(24,y,30,30,'teal',4).rect(29,y+5,20,20,'pale',2).rect(71,y+14,168,4,'grey')
    add('form',memo,.82)
    for i in range(6):
        t=Label(66,46,'carbon').type('0'+str(i+1),11,8,44,30,'ice',1.18)
        add('slot'+str(i),t)
    return panels


@dataclass
class Ink:
    corner: tuple
    scale: tuple
    finish: tuple

    def uv(self, uvs):
        return np.asarray(uvs) * self.scale + self.corner


@lru_cache(maxsize=1)
def atlas():
    panels = artwork()
    rng = np.random.default_rng(1418)
    for key,(hue,rough,cloth) in SWATCHES.items():
        size = 90 if cloth else 24
        tint = np.ones((size,size))
        if cloth:
            y,x = np.mgrid[0:size,0:size]
            tint += rng.normal(0,.024 if cloth!='grain' else .014,(size,size))
            if cloth=='web':
                tint += .113*np.sin(x*2.09) + .063*np.cos(y*1.26 + x*1.53)
            if cloth=='gauze':
                tint += .078*np.sin(x*1.57) + .064*np.sin(y*1.57)
        pixels = np.clip(tint[:,:,None]*np.array(color(hue)),0,255).astype('uint8')
        panels[key] = (Image.fromarray(pixels),rough,0)

    # Skyline allocation includes twelve texels of edge extrusion to protect small prints in the mip chain.
    side, pad = 2048,12
    canvas = Image.new('RGB',(side,side),color('stone'))
    heights = np.zeros(side,dtype=int)
    lookup={}
    for key,(im,rough,lit) in sorted(panels.items(), key=lambda pair:-pair[1][0].height):
        w,h=im.size
        span=w+pad*2
        levels=np.lib.stride_tricks.sliding_window_view(heights,span).max(axis=1)
        x=int(np.argmin(levels))
        y=int(levels[x])
        heights[x:x+span]=y+h+pad*2
        if heights.max()>side:
            raise ValueError(f'Print atlas full at {key} ({heights.max()})')
        canvas.paste(Image.fromarray(np.pad(np.array(im),((pad,pad),(pad,pad),(0,0)), mode='edge')),(x,y))
        lookup[key]=Ink(((x+pad+.5)/side,1-(y+pad+h-.5)/side),((w-1)/side,(h-1)/side),(rough,lit))
    return canvas,lookup


if __name__=='__main__':
    from pathlib import Path
    atlas()[0].save(Path(__file__).resolve().parents[2]/'tmp/instrument/print.png')
