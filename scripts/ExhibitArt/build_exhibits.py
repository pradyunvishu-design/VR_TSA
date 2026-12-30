"""Author two independent local FBX housings with one material and one pair of compact atlases."""
from shutil import copyfile
import argparse
from stations import OUT,WORK,STATIONS,exhibits
from showroom import GALLERY,scene,bake,views,Proof
from check_exhibits import checks,reimport,metadata
from export import export,guid,meta
from printwork import prepare_fonts


def install():
    OUT.mkdir(parents=True,exist_ok=True)
    for name in ["Exhibit Print.png","Exhibit Bounce.png"]+[s.name+".fbx" for s in STATIONS]:
        target=OUT/name
        copyfile(WORK/name,target)
        meta(target)
    # Reuse the gallery's shader and surface grain. Keep the new atlas references local.
    template=(GALLERY/"Gallery Finish.mat").read_text()
    material=template.replace("m_Name: Gallery Finish","m_Name: Exhibit Finish")
    for kind in ("Print","Bounce"):
        old=guid(GALLERY/f"Gallery {kind}.png")
        assert old in material
        material=material.replace(old,guid(OUT/f"Exhibit {kind}.png"))
    path=OUT/"Exhibit Finish.mat"
    path.write_text(material)
    meta(path)
    metadata()


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fonts",action="store_true")
    parser.add_argument("--draft",action="store_true")
    parser.add_argument("--install",action="store_true")
    parser.add_argument("--proof",nargs="+",choices=views())
    parser.add_argument("--width",type=int,default=1312)
    args=parser.parse_args()
    if args.draft and args.install: parser.error("Installation requires a full-quality bake")
    prepare_fonts(args.fonts)
    local,p=exhibits()
    site,room,placed,proxy=scene(local)
    checks(site,room,local,placed)
    bake(room,local,placed,p,not args.draft)
    for model in local.values():
        export(model,WORK)
    reimport(local,WORK)
    if args.install: install()
    if args.proof:
        proof=Proof(room,proxy,placed)
        for key in args.proof:
            proof.render(key,*views()[key],width=args.width,aa=1 if args.draft else 2,folder=WORK)
