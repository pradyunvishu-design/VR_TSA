"""Offline practice art authoring. Default output is scratch only. Never opens the Editor."""
import argparse
import importlib
from pathlib import Path
from time import perf_counter

from baker import LightBaker
from export import export
from geometry import OUT, TMP
from printwork import prepare_fonts, surface_grain


def build(args):
    start = perf_counter()
    prepare_fonts(args.fonts)
    source = importlib.import_module(args.venue)
    design, printwork = source.create()
    print(f"{len(design.faces):,} surfaces in {perf_counter()-start:.1f}s")
    target = OUT if args.install else TMP
    printwork.sheet.save(target/(design.name+" Print.png"))
    if not (target/"Surface Grain.png").exists() or args.grain:
        surface_grain(target/"Surface Grain.png")
    LightBaker(design, args.install or args.quality).bake(target/(design.name+" Bounce.png"))
    print(f"Illumination baked in {perf_counter()-start:.1f}s")
    if args.install or args.fbx:
        export(design, target)
    if args.preview:
        from preview import Preview
        camera = Preview(design, target)
        views = source.VIEWS if args.preview == ["all"] else args.preview
        for view in views:
            camera.render(view, *source.VIEWS[view], width=args.width, aa=args.aa)
    print(f"Finished {design.name} in {perf_counter()-start:.1f}s")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("venue", choices=["switchback", "relay", "parcel", "fabrication", "ridge"])
    p.add_argument("--install", action="store_true", help="write the final bake and FBX to Resources/Places")
    p.add_argument("--fonts", action="store_true", help="cache pinned OFL fonts in tmp/places-out/font")
    p.add_argument("--quality", action="store_true", help="full-quality scratch bake")
    p.add_argument("--grain", action="store_true", help="refresh the common surface grain atlas")
    p.add_argument("--fbx", action="store_true", help="export an FBX in scratch")
    p.add_argument("--preview", nargs="+", help="offline camera names, e.g. Arrival Windows or all")
    p.add_argument("--width", type=int, default=1280)
    p.add_argument("--aa", type=int, default=1, choices=[1, 2, 3])
    build(p.parse_args())
