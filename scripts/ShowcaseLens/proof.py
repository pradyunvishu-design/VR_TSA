"""Single-frame optics checks. Blender approximation only, no game capture or animation."""
from __future__ import annotations

import argparse
from io import BytesIO
from PIL import Image

from paths_cast import WORK, DOC, SEEDS, visits
from sets import location,read_fbx
from framing import SHOTS
from studio import setup,set_eye,save
from visitors import people


def verify_print(image,tag):
    assert image.format=="JPEG" and image.size==(1152,648)
    assert not image.getexif() and image.info["comment"]==tag
    low,high=image.convert("L").getextrema()
    assert high-low>135,"Check for missing content."


def prints(write):
    # JPEG is the only publication conversion. Preserve the whole 16:9 frame,
    # with no overlays and no incidental file or machine metadata.
    ready={}
    for shot in SHOTS:
        target=DOC/f"Blender-{shot.id}.jpg"
        assert target.resolve()==target
        tag=(f"PULSE / offline Blender approximation / {shot.id} / {shot.at(shot.preview)[2]:.3f}s"
             f" / {shot.vfov} degree vertical / no Unity capture").encode("ascii")
        if write:
            with Image.open(WORK/f"{shot.id}.png") as source:
                assert source.format=="PNG" and source.size==(1152,648)
                assert source.info["Camera"]=="Desktop" and int(source.info["cycles.ViewLayer.samples"])==16
                memory=BytesIO()
                source.convert("RGB").save(memory,"JPEG",quality=92,subsampling=0,optimize=True,comment=tag)
                ready[target]=memory.getvalue()
                with Image.open(BytesIO(ready[target])) as image:
                    verify_print(image,tag)
        else:
            with Image.open(target) as image:verify_print(image,tag)
    for path,data in ready.items():
        path.write_bytes(data)
    print(f"PASS {len(SHOTS)} uncropped 1152 x 648 Blender stills")


def render(index,shots,width,samples,roster=None):
    parts=location(index)
    scene,objects=setup(index,parts,width,samples)
    for shot in shots:
        if shot.scene!=index:continue
        for key in (0.,shot.preview,1.):
            set_eye(scene,shot,key)
        t=set_eye(scene,shot,shot.preview)
        if roster:
            with people(roster[index],shot,t,parts,objects):
                save(scene,WORK/(shot.id+".png"))
        else:
            save(scene,WORK/(shot.id+".png"))
    read_fbx.cache_clear()


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions. Remove -O.")
    p=argparse.ArgumentParser()
    p.add_argument("ids",nargs="*")
    p.add_argument("--width",type=int,default=448)
    p.add_argument("--samples",type=int,default=2)
    p.add_argument("--empty",action="store_true")
    p.add_argument("--stills",action="store_true",help="Render and save all ten reference JPEGs to the study.")
    p.add_argument("--check",action="store_true",help="Validate the saved JPEGs without rendering.")
    args=p.parse_args()
    if args.check:
        if args.stills:p.error("Choose either --stills or --check.")
        prints(False)
        raise SystemExit
    if args.stills:
        if args.empty or args.ids:p.error("Use all ten populated shots for the reference set.")
        args.width=1152
        args.samples=16
    if args.width<320 or args.width%16 or args.samples<1:p.error("Use a width divisible by 16 and at least one sample.")
    if set(args.ids)-{s.id for s in SHOTS}:p.error("Unknown shot ID.")
    chosen=[s for s in SHOTS if not args.ids or s.id in args.ids]
    roster=None if args.empty else visits()
    for scene in SEEDS:
        if scene in {s.scene for s in chosen}:
            render(scene,chosen,args.width,args.samples,roster)
    if args.stills:prints(True)
