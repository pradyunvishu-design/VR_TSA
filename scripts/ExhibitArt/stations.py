"""Measured, independent display housings in their local Unity coordinate systems.

The station owner supplies the two anchor transforms, complete UI, kit and physics.
These models deliberately leave the display faces blank and the work surface clear.
"""
from dataclasses import dataclass,replace
from pathlib import Path
import sys
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"GalleryArt"))
from survey import ASSETS,ROOT,X,Y,ZERO,rotation,vec
from routes import WEST,EAST,YAW
from geometry import Design,OAK,PAINT,ENAMEL,STEEL,STONE,LENS
from materials import BIRCH,BLACKENED,BRASS,BRONZE,CERAMIC,CHAMPAGNE,CHROME,INK,LEAF,PORCELAIN,TEAK
from entrances import edge
from printwork import Press

OUT=ASSETS/"Resources/ExhibitArt"
WORK=ROOT/"tmp/places-exhibits"
DARK="12262b"
FACE="0b1b21"
PINE="234f48"
SMOKE="435354"
JADE="5b8274"
ICE="d6ded3"
PEARL="ece8db"
MINT="90dace"
WARM="e8d9b9"


@dataclass(frozen=True)
class Station:
    name:str
    origin:tuple
    yaw:float
    canvas:tuple
    size:tuple
    solids:tuple

    def world(self,points):
        return vec(points)@rotation(self.yaw).T+vec(self.origin)


PROGRESS=Station("ProgressConsole",WEST,-YAW,(0,1.470,-.328),(2.048,1.152),
                 (((0,.395,0),(2.37,.79,.88)),((0,1.480,-.086),(2.30,1.38,.44))))
EQUIPMENT=Station("EquipmentCounter",EAST,YAW,(.780,1.229,.242),(.704,.352),
                  (((0,.44,0),(2.44,.88,.90)),((.780,1.171,.316),(.80,.582,.12))))
STATIONS=(PROGRESS,EQUIPMENT)


def press():
    """Only maker marks and cabinet identification. No controls are baked into the art."""
    p=Press(1024)
    for i,(key,bg,fg,light) in enumerate((("light",PORCELAIN,PINE,JADE),("dark",DARK,PEARL,MINT))):
        d=p.plate(key,8,8+i*226,864,208,bg)
        path=((36,109),(64,109),(82,77),(110,147),(144,39),(173,171),(195,109),(227,109))
        d.line(path,fill="#"+light,width=13,joint="curve")
        for x,y in path: d.ellipse((x-6,y-6,x+6,y+6),fill="#"+light)
        for j,ch in enumerate("PULSE"):
            p.text((318+114*j,104),ch,152,fg,"sans",712)
        p.ink()
    p.label("case",(8,461,1006,120),DARK,PEARL,"PRACTICE EQUIPMENT",83,"sans",588)
    p.label("station",(8,597,1006,120),DARK,PEARL,"TRAINING STATION",83,"sans",588)
    return p


def plate(d,pos,w,h,depth,radius,tone,finish,count=5,bevel=.002):
    """A vertically mounted pressed panel with rolled corners and a true bevel."""
    if min(w,h)<.023:
        # Stamp the tiny vent apertures into the face without spending a full solid per slot.
        r=min(radius,.415*min(w,h))
        x,y=w/2,h/2
        pts=((-x,-y+r),(-x,y-r),(-x+r,y),(x-r,y),(x,y-r),(x,-y+r),(x-r,-y),(-x+r,-y))
        d.face([vec(pos)+vec((a,b,-.5*depth)) for a,b in pts],tone,finish)
        return
    with d.at(pos=pos,pitch=-90):
        d.curved(ZERO,(w,depth,h),radius,tone,finish,count,bevel)


def screw(d,x,y,z,r=.009,tone=CHROME,angle=27):
    """Shallow quarter-turn seam, facing local -Z."""
    d.rod((x,y,z+.003),(x,y,z-.003),r,tone,STEEL,10)
    with d.at(pos=(x,y,z-.003),roll=angle):
        d.box((0,0,-.001),(r*1.32,r*.207,.003),DARK,PAINT,faces="s")


def register(d,x,y,z,rows,span,dy=.018):
    for i in range(rows):
        # The 2 mm stamp stays underneath the light sampler's normal offset.
        plate(d,(x,y+i*dy,z),span,.007,.004,.003,DARK,PAINT,3,.0008)


def foot(d,equipment):
    span=2.262 if equipment else 2.19
    # Recessed dark kick plate and a slim brushed shoe above a compliant rubber foot.
    d.curved((0,.037,.01),(span,.074,.764),.089,DARK,PAINT,6,.009)
    d.curved((0,.082,.01),(span+.027,.031,.787),.087,BRONZE,STEEL,6,.005)
    d.curved((0,.108,.01),(span+.026,.026,.785),.085,BLACKENED,STEEL,6,.004)


def surround(d,equipment):
    """Bent walnut end returns with narrow brass ends. Air can pass between the raised ribs."""
    h=.68 if equipment else .593
    x=1.157 if equipment else 1.119
    height=.12+.5*h
    for sign in (-1,1):
        d.curved((sign*(x-.059),height,0),(.159,h,.797),.061,TEAK,OAK,6,.008)
        d.curved((sign*(x-.038),height,.003),(.136,h-.019,.683),.049,BIRCH,OAK,5,.004)
        for i in range(12):
            z=-.273+i*.05
            d.curved((sign*(x+.03),height,z),(.024,h-.049,.029),.008,BIRCH,OAK,2)
        for side in (-1,1):
            d.box((sign*(x-.071),height,side*.399),(.027,h-.014,.009),BRASS,STEEL)
        for y in (.136,.104+h if equipment else .096+h):
            d.curved((sign*(x-.033),y,.003),(.158,.018,.714),.047,BRONZE,STEEL,4,.002)


def service(d,equipment):
    """Back face visible to a visitor walking the outer ring."""
    with d.at(yaw=180):
        top=.762 if equipment else .677
        half=(top-.154)*.5
        plate(d,(0,.154+half,-.381),2.008,half*2,.021,.047,PINE,ENAMEL,6,.006)
        for x in (-.93,.93):
            for y in (.191,top-.038): screw(d,x,y,-.393,.013,CHAMPAGNE)
        for i in (-1,1):
            register(d,.581*i,.246,-.3915,6,.344,.022)
            d.box((.318*i,.154+half,-.394),(.009,.104,.009),BRONZE,STEEL)
        plate(d,(0,.154+half,-.394),.521,.162,.014,.017,DARK,ENAMEL)
        return .154+half


def cabinet(d,art,equipment):
    foot(d,equipment)
    surround(d,equipment)
    height=.666 if equipment else .582
    d.curved((0,.118+.5*height,0),(2.154,height,.772),.089,BLACKENED,ENAMEL,7,.009)
    center=service(d,equipment)
    with d.at(yaw=180):
        if equipment:
            d.sign((0,center,-.405),.42,.101,art["dark"],tint="dbe2dc")
        else:
            register(d,0,center-.045,-.401,6,.398)


def panel_end(d,equipment):
    """Solid-surface perimeter with a slim down-facing light under the front edge."""
    y=.779 if equipment else .696
    width=2.378 if equipment else 2.314
    d.curved((0,y+.012,0),(width,.042,.851),.094,BRONZE,STEEL,6,.005)
    d.curved((0,y+.042,0),(width-.008,.019,.846),.092,INK,PAINT,6,.003)
    d.box((0,y-.01,-.421),(1.986,.009,.015),WARM,LENS)
    for x in (-.625,0,.625): d.lamp((x,y-.047,-.429),.531,.446,"f4dfbe")


def pedestal(d,art):
    cabinet(d,art,False)
    # The screen is the only interaction surface. Cabinet faces are intentionally uninterrupted.
    plate(d,(0,.404,-.386),2.042,.519,.028,.041,LEAF,ENAMEL,6,.007)
    plate(d,(0,.409,-.399),1.922,.443,.009,.029,PINE,ENAMEL,5,.003)
    for i in range(-10,11):
        if abs(i)<=4: continue
        d.curved((i*.088,.404,-.406),(.026,.367,.015),.006,LEAF,ENAMEL,2)
    plate(d,(0,.421,-.411),.602,.187,.021,.041,DARK,ENAMEL,6,.006)
    d.sign((0,.422,-.425),.531,.128,art["dark"],tint="dde3dd")
    for x in (-.979,.979):
        for y in (.172,.636): screw(d,x,y,-.401,.009,CHAMPAGNE)
    panel_end(d,False)
    d.curved((0,.766,0),(2.37,.05,.88),.089,CERAMIC,STONE,7,.009)
    # Low return below the bezel and a carrying spine at the rear.
    d.curved((0,.808,-.101),(2.173,.058,.404),.061,DARK,PAINT,6,.008)
    d.curved((0,.831,-.114),(2.162,.019,.446),.058,BRONZE,STEEL,6,.003)


def screen(d,art):
    # The frame wraps an empty dark plane 8 mm behind the owner's 16:9 Canvas.
    plate(d,(0,1.477,-.187),2.296,1.359,.24,.114,CERAMIC,PAINT,9,.013)
    plate(d,(0,1.472,-.296),2.274,1.332,.039,.103,BLACKENED,STEEL,8,.006)
    edge(d,(0,1.47,-.345),2.285,1.342,.111,.014,.047,BRASS,STEEL)
    edge(d,(0,1.47,-.344),2.248,1.305,.093,.048,.042,DARK,ENAMEL)
    edge(d,(0,1.47,-.338),2.146,1.201,.041,.009,.026,BLACKENED,STEEL)
    d.panel((0,1.47,-.32),X*2.185,Y*1.243,FACE,LENS)
    for s in (-1,1):
        # Flush speaker slots cut into the lower border, away from the live panel.
        for i in range(15):
            x=s*(.712+i*.021)
            plate(d,(x,.843,-.345),.008,.018,.004,.003,"060d0f",PAINT,3,.0005)
        for y in (.947,1.993): screw(d,1.097*s,y,-.346,.007,SMOKE)
    plate(d,(0,.842,-.346),.078,.009,.006,.004,MINT,LENS,4,.001)
    # A serviceable, gently stepped shell closes the rear view.
    plate(d,(0,1.484,-.035),2.198,1.259,.107,.099,PEARL,PAINT,8,.016)
    plate(d,(0,1.493,.039),1.783,.962,.071,.119,JADE,ENAMEL,8,.014)
    plate(d,(0,1.487,.078),1.739,.913,.032,.107,PINE,ENAMEL,8,.008)
    with d.at(yaw=180):
        for s in (-1,1):
            register(d,s*.56,1.71,-.094,5,.308)
            register(d,s*.56,1.168,-.094,4,.308)
            for y in (1.158,1.815): screw(d,s*.809,y,-.095,.012,BRASS)
            d.box((s*.19,1.032,-.089),(.061,.458,.074),BRONZE,STEEL)
        plate(d,(0,1.491,-.102),.876,.311,.026,.057,ICE,PAINT,6,.005)
        d.sign((0,1.495,-.118),.765,.184,art["light"],tint="ccd3cc")
        d.sign((0,1.288,-.098),.627,.075,art["station"],tint="dfe5df")
    d.lamp((0,1.417,-.513),.917,.159,"a9d3c8")


def drawers(d,art):
    cabinet(d,art,True)
    # Large, flush end doors and a closed central drawer bank.
    for side in (-1,1):
        x=side*.755
        plate(d,(x,.457,-.387),.583,.609,.034,.046,LEAF,ENAMEL,6,.006)
        plate(d,(x,.455,-.402),.519,.531,.016,.031,PINE,ENAMEL,6,.004)
        for y in (.228,.673): screw(d,side*.978,y,-.412,.011,BRONZE)
        if side>0:
            plate(d,(x,.457,-.411),.362,.171,.012,.023,DARK,ENAMEL)
            d.sign((x,.479,-.421),.297,.0715,art["dark"],tint="e4eae4")
            d.sign((x,.408,-.421),.289,.0345,art["case"],tint="e4eae4")
        else:
            plate(d,(x,.457,-.411),.236,.236,.012,.052,LEAF,ENAMEL,7,.003)
            plate(d,(x,.457,-.422),.056,.174,.011,.008,PEARL,PAINT,4,.002)
            for s in (-1,1):
                plate(d,(x+.056*s,.457,-.422),.057,.056,.011,.006,PEARL,PAINT,4,.002)
    for i in range(3):
        y=.248+i*.208
        plate(d,(0,y,-.389),.89,.19,.033,.023,PINE if i==0 else LEAF,ENAMEL,5,.005)
        plate(d,(0,y+.043,-.407),.349,.038,.014,.014,DARK,ENAMEL,5,.003)
        plate(d,(0,y+.059,-.417),.338,.012,.009,.004,CHAMPAGNE,STEEL,3,.001)
        for x in (-.393,.393): screw(d,x,y,-.406,.008,CHROME)
    panel_end(d,True)


def counter(d):
    # A continuously flat top at y .880, with only the front bearing the laminated trim.
    d.curved((0,.854,0),(2.44,.052,.90),.074,"c2cebf",PAINT,8,.008)
    d.curved((0,.83,0),(2.411,.014,.874),.073,BRASS,STEEL,6,.002)
    d.box((0,.853,-.452),(2.167,.009,.007),PINE,ENAMEL)
    # The equipment, hinged case and all cues belong to the live layer.


def status(d):
    x=.78
    d.curved((x,.896,.316),(.497,.032,.141),.045,BLACKENED,STEEL,6,.006)
    d.curved((x,.91,.316),(.451,.016,.111),.044,BRONZE,STEEL,6,.003)
    for px in (-.116,.116):
        d.curved((x+px,.966,.316),(.088,.113,.069),.017,BRONZE,STEEL,5,.003)
        d.rod((x+px,.992,.286),(x+px,.992,.256),.009,BRASS,STEEL,8)
    y=1.229
    plate(d,(x,y,.318),.797,.452,.109,.051,CERAMIC,PAINT,7,.011)
    edge(d,(x,y,.231),.793,.447,.052,.009,.054,BRASS,STEEL)
    edge(d,(x,y,.237),.773,.425,.039,.018,.043,DARK,ENAMEL)
    d.panel((x,y,.25),X*.753,Y*.407,FACE,LENS)
    for s in (-1,1):
        register(d,x+s*.297,y-.206,.237,1,.084)
    plate(d,(x,y-.206,.237),.051,.006,.004,.002,MINT,LENS,4,.0005)
    plate(d,(x,y,.378),.731,.395,.027,.049,LEAF,ENAMEL,6,.005)
    with d.at(yaw=180):
        register(d,-x,y-.037,-.3915,5,.221)
        for s in (-.317,.317): screw(d,-x+s,y,-.392,.009,BRONZE)


def broad_faces(d):
    """Split broad flat caps into an irradiance-mapped field and two curved returns."""
    def parts(f):
        if len(f.pts)<16 or np.ptp(f.pts[:,0])<.337 or max(np.ptp(f.pts[:,1:],axis=0))<.088:
            yield f
            return
        x=f.pts[:,0]
        k=np.argmax(np.abs(x-np.roll(x,1)))
        lo,hi=sorted((x[k-1],x[k]))
        corners=(np.abs(x-lo)<1e-5)|(np.abs(x-hi)<1e-5)
        assert int(corners.sum())==4 and hi-lo>.242,(f.piece,f.pts)
        for mask,mapped in ((x<=lo+1e-5,False),(corners,True),(x>=hi-1e-5,False)):
            yield replace(f,pts=f.pts[mask],normals=f.normals[mask],uv=f.uv[mask],mapped=mapped)
    d.faces=[f for previous in d.faces for f in parts(previous)]


def local(spec,art):
    d=Design(spec.name,218)
    if spec==PROGRESS:
        with d.at("Progress plinth"): pedestal(d,art)
        with d.at("Progress display"): screen(d,art)
    else:
        with d.at("Equipment drawers"): drawers(d,art)
        with d.at("Equipment worktop"): counter(d)
        with d.at("Equipment display"): status(d)
    broad_faces(d)
    return d


def exhibits():
    p=press()
    return {spec:local(spec,p.plates) for spec in STATIONS},p
