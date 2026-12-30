"""Offline context only. Nothing marked Proxy is included in GalleryArt's FBX or print sheet."""
from PIL import Image
import re
import numpy as np
from survey import ASSETS,ZERO
from geometry import PAINT,OAK,LENS,STEEL,SIGN,PRINT,GLAZE,STONE
from printwork import Press
from baker import LightBaker, tracer
from preview import Preview

DARK="0c191e"
ACCENTS=("39b7ee","fda746","f85b53","df47a3","59bbec")
COLORS={
    "Gallery Flooring":("949d9a",STONE),
    "Gallery Ceramic":("ccd0cc",PAINT),
    "Warm Concrete":("888e89",STONE),
    "Floor Charcoal":("1a2528",PAINT),
    "Ceiling Walnut":("79593f",OAK),
    "Brushed Metal":("576161",STEEL),
    "Display Glass":(DARK,GLAZE),
    "Tree Trunk":("563222",OAK),
    "Amber Foliage":("b9581c",PAINT),
    "Lobby Cyan":("41cbea",LENS),
    "Ceiling Diffuser":("ffedc4",LENS),
    **{f"Scenario {i+1:02}":(tone,LENS) for i,tone in enumerate(ACCENTS)}
}


def plates():
    """Preview only the existing five exhibit views, project wordmark and runtime labels."""
    p=Press()
    art=ASSETS/"Resources"
    def photo(label,x,y,w,h,source):
        p.plate(label,x,y,w,h,DARK)
        with Image.open(source) as im:
            p.card=im.convert("RGB").resize((w,h),Image.Resampling.LANCZOS)
        p.ink()
    photo("Logo",8,8,864,240,art/"PulseWordmark.png")
    catalog=(ASSETS/"Scripts/ScenarioCatalog.cs").read_text()
    modules=re.findall(r'id=\d+, title="([^"]+)", location="([^"]+)", scene="([^"]+)"',catalog)
    assert len(modules)==5
    for i,(title,location,scene) in enumerate(modules):
        y=276+345*i
        photo(f"Photo{i}",8,y,512,256,art/"LocationViews"/(scene+"-photo.jpg"))
        p.label("Module Number"+str(i),(542,y,311,63),DARK,ACCENTS[i],f"MODULE {i+1:02}",42,"sans")
        p.label("Training Label"+str(i),(542,y+84,482,70),DARK,ACCENTS[i],location.upper(),36,"sans")
        d=p.plate("Scenario Title"+str(i),1041,y,614,181,DARK)
        lines=title.upper().split(" ") if i in (1,2) else [title.upper()]
        for j,line in enumerate(lines):
            p.text((307,89+(j-(len(lines)-1)*.5)*72),line,61,"f4f7f5","sans",800,"mm",583)
        p.ink()
    p.label("Offline Label",(904,8,514,81),DARK,"c3d8dc","WALK UP OR SELECT",44,"sans")
    p.label("Scenario gallery",(904,109,386,67),DARK,"ebedec","SCENARIOS 01-05",36,"sans")
    p.label("Gallery Subtitle",(1441,8,594,95),DARK,"cddeda","FIRST AID IN VR",61,"sans")
    p.label("Training instruction",(1302,133,723,57),DARK,"d4dcd9","Choose one of five emergency response scenarios",31,"sans")
    for i,data in enumerate((("01-03","Anaphylaxis  /  Choking  /  Severe bleeding"),
                             ("03-05","Severe bleeding  /  Limb loss  /  Frostbite"))):
        p.label("Directory heading"+str(i),(533,444+345*i,485,64),DARK,"edf3ee","SCENARIOS "+data[0],48,"sans")
        p.label("Directory destinations"+str(i),(533,528+345*i,769,55),DARK,"c9d6d2",data[1],34,"sans")
    d=p.plate("Cabinet label",1677,276,356,112,DARK)
    for j,line in enumerate(("FIRST AID","TRAINING SUPPLIES")):
        p.text((178,31+j*52),line,31,"f2f6f5","sans",800)
    p.ink()
    return p


def proxy_text(d,p,site):
    label=p.name
    if label=="Scenario Symbol": return
    shape={
        "Gallery Subtitle":(2.282,.364),"Module Number":(1.017,.206),
        "Training Label":(2.103,.305),"Scenario Title":(2.41,.711),
        "Offline Label":(1.463,.231),"Scenario gallery":(.931,.111),
        "Training instruction":(4.347,.343),"Directory heading":(2.492,.329),
        "Directory destinations":(3.348,.241),"Cabinet label":(1.076,.341)
    }[label]
    if label in ("Module Number","Training Label","Scenario Title"):
        label+=str(int(p.path.split("/")[-2][:2])-1)
    if label in ("Directory heading","Directory destinations"):
        label+=str(int(p.center[0]>0))
    with d.at("Proxy Letters",p.center,p.yaw):
        d.sign(ZERO,*shape,site.plates[label])


def context(d,site):
    p=plates()
    material={}
    for path in (ASSETS.parent/"Materials/FIRST180").glob("*.mat.meta"):
        uid=re.search(r"(?m)^guid: (\w+)",path.read_text())[1]
        material[uid]=path.stem[:-4]
    for part in site.gallery:
        pieces=part.components
        if "MeshRenderer" not in pieces: continue
        if "TextMesh" in pieces:
            proxy_text(d,part,p)
            continue
        shape=pieces["MeshFilter"]["m_Mesh"]["fileID"]
        uid=pieces["MeshRenderer"]["m_Materials"][0]["guid"]
        if shape==10210:
            with d.at("Proxy Wordmark",part.center,part.yaw):
                d.sign(ZERO,*part.size[:2],p.plates["Logo"])
            continue
        base=material[uid]
        tone,finish=COLORS[base]
        with d.at("Proxy "+part.name,part.center):
            if shape==10202:
                d.r=part.orientation
                d.box(ZERO,part.size,tone,finish)
            if shape==10207:
                d.r=part.orientation
                d.ovoid(ZERO,.5*part.size,tone,finish,count=9,bands=5)
            if shape==10206:
                d.r=part.basis
                count=28 if part.size[0]>1 else 9
                d.turn(ZERO,((.5,-1),(.5,1)),tone,finish,count=count)
    for i,bay in enumerate(site.exhibits):
        with d.at("Proxy Destination",bay.center,bay.yaw):
            d.sign((0,3.55,-.268),2.12,1.06,p.plates[f"Photo{i}"])
    # Match the fixture locations of the source scene for ambient preview light only.
    for lamp in site.gallery:
        if "Light" not in lamp.components: continue
        if lamp.name=="Oculus Bounce": d.lamp(lamp.center,8.87,.451,"ffe4ba")
        elif lamp.name=="Exhibit Light": d.lamp(lamp.center,5.886,.46,"d9e5ff")
        elif lamp.name=="Entry Fill": d.lamp(lamp.center,11,.327,"c4e1ed")
        elif lamp.name.startswith("Ceiling Wash"): d.lamp(lamp.center,7.419,.233,"ffeecf")
        elif "Gallery Fill" in lamp.name: d.lamp(lamp.center,7.172,.254,"d5e5ec")
    return p


class GalleryBaker(LightBaker):
    def __init__(self,design,quality):
        self.d=design
        self.quality=quality
        self.rng=np.random.default_rng(512)
        tri,refs=design.triangles()
        # The existing roof stays physically closed. Model its frosted diffuser as a
        # skylight when computing the daylight on the new decorative finishes.
        transparent=("Proxy Sealed roof","Proxy Canopy light diffuser","Oculus daylight","Frosted clerestory")
        mask=np.fromiter((not f.piece.startswith(transparent) for f,_ in refs),bool)
        self.world=tracer(tri[mask])


class GalleryPreview(Preview):
    def __init__(self,design,proxy,directory):
        super().__init__(design,directory)
        # Keep the original project's lettering and portal views outside the exported texture.
        self.print=np.concatenate([self.print,np.asarray(proxy.sheet)],axis=1)
        _,refs=design.triangles()
        side=np.fromiter((f.piece.startswith("Proxy ") for f,_ in refs),bool)
        mapped=(self.kind==SIGN)|(self.kind==PRINT)
        self.geometry[mapped,:,3]*=.5
        self.geometry[mapped&side,:,3]+=.5
