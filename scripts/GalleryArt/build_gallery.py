"""Stage and verify the optional PULSE gallery layer, with opt-in installation."""
import argparse
from shutil import copyfile
from survey import ASSETS,OUT,WORK
from pilot import VIEWS,design,bake
from proxies import GalleryPreview
from check_gallery import verify,assets,metadata
from printwork import prepare_fonts
from export import export,guid,meta


def install():
    shared=ASSETS/"Resources/Places"
    OUT.mkdir(exist_ok=True,parents=True)
    for name in ("Gallery Print.png","Gallery Bounce.png","Gallery.fbx"):
        target=OUT/name
        copyfile(WORK/name,target)
        meta(target)
    # Keep the existing shader, grain and material structure. Route the two new atlases locally.
    base=(shared/"Switchback Finish.mat").read_text()
    material=base.replace("m_Name: Switchback Finish","m_Name: Gallery Finish")
    for plate in ("Print","Bounce"):
        previous=guid(shared/f"Switchback {plate}.png")
        current=guid(OUT/f"Gallery {plate}.png")
        assert previous in material
        material=material.replace(previous,current)
    destination=OUT/"Gallery Finish.mat"
    destination.write_text(material)
    meta(destination)
    metadata()


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--install",action="store_true",help="Replace only GalleryArt resources after offline checks pass")
    parser.add_argument("--fonts",action="store_true",help="Fetch missing, checksum-pinned OFL fonts")
    parser.add_argument("--proof",nargs="+",choices=VIEWS)
    parser.add_argument("--width",type=int,default=1344)
    args=parser.parse_args()
    prepare_fonts(args.fonts)
    site,d,source,p=design()
    verify(site,d)
    bake(d,p,True)
    export(d,WORK)
    assets(d,WORK)
    if args.install: install()
    if args.proof:
        preview=GalleryPreview(d,source,WORK)
        for view in args.proof: preview.render(view,*VIEWS[view],width=args.width,aa=2,folder=WORK)
