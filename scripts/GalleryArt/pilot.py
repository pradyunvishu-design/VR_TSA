"""Offline review of gallery finishes. No Unity import or scene changes."""
import argparse
from shutil import copyfile
from survey import Survey,ASSETS,WORK,vec
from routes import check
from proxies import context,GalleryBaker,GalleryPreview
from geometry import Design
from materials import sheets
import architecture
import garden
import entrances
import clinical

VIEWS={
    "Arrival":((0,1.657,-7),(0,2.605,4),102),
    "Entry":((-3.791,1.736,-5.598),(.628,2.726,6.687),92),
    "Upper":((-.954,1.643,-1.874),(.232,5.343,3.117),104),
    "Reverse":((3.934,1.641,10.199),(.109,2.319,-.783),98),
    "Gate":((-5.038,1.706,6.461),(-10.325,2.514,10.747),89),
    "Detail":((-6.864,1.637,8.524),(-9.366,1.731,11.007),66),
    "Planter":((-1.613,1.556,-1.419),(.033,1.248,1.014),75),
    "Window":((7.144,1.552,1.537),(2.97,2.54,13.81),103),
    "Welcome":((1.232,1.712,-3.538),(-.024,2.376,-9.169),77),
    "Cabinet":((-6.194,1.549,-2.132),(-8.856,1.372,-5.435),84),
    "Ring":((.271,1.512,8.793),(.207,2.633,15.318),112),
    "Study":((-10.598,1.576,2.719),(-14.17,2.232,4.221),69),
    "Radio":((11.483,1.678,4.537),(14.137,2.15,3.949),66)
}


def design(plain=False):
    site=Survey()
    d=Design("Reference" if plain else "Gallery", 742, sun=(.423,.807,.417))
    d.ambient=vec((.777,.762,.722))
    d.direct=vec((.407,.363,.275))
    d.sky=vec((.717,.828,.923))
    d.fog_density=0
    source=context(d,site)
    art=sheets()
    if not plain:
        architecture.fit(d,site,art.plates)
        garden.fit(d,site,art.plates)
        for i in range(len(site.exhibits)):
            entrances.blade(d,site,art.plates,i)
        clinical.fit(d,site,art.plates)
    return site,d,source,art


def bake(d,art,quality):
    WORK.mkdir(exist_ok=True,parents=True)
    art.sheet.save(WORK/(d.name+" Print.png"))
    copyfile(ASSETS/"Resources/Places/Surface Grain.png",WORK/"Surface Grain.png")
    print(f"{len(d.faces):,} faces")
    GalleryBaker(d,quality).bake(WORK/(d.name+" Bounce.png"))
    for face in d.faces:
        if face.piece.startswith("Ginkgo "):
            face.color=.61*face.color+.39*face.base


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--plain",action="store_true")
    parser.add_argument("--quality",action="store_true")
    parser.add_argument("--width",type=int,default=1024)
    parser.add_argument("--aa",type=int,default=2)
    parser.add_argument("--views",nargs="+")
    args=parser.parse_args()
    site,d,proxy,p=design(args.plain)
    check(site)
    bake(d,p,args.quality)
    camera=GalleryPreview(d,proxy,WORK)
    for key in args.views or VIEWS:
        camera.render(key,*VIEWS[key],width=args.width,aa=args.aa,folder=WORK)
