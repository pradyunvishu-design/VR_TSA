"""Photometric sanity checks for the artwork. No claim of headset or live UI verification."""
import argparse
from itertools import product
from pathlib import Path
from shutil import copyfile
import sys
from tempfile import TemporaryDirectory

import numpy as np
from PIL import Image

from studio import (DEFAULT_Y, GLASS, HEIGHT, OUT, PIER, ROOM, ROOT, SHARED, SURFACE_Z,
                    WIDTH, WORK, positioned)
from build_studio import models
from check_studio import reimport
from geometry import LENS, MATTE, PAINT, unit, vec
from preview import Preview


def luminance(rgb, linear):
    color = np.clip(rgb, 0, 255)/255.
    if linear:
        # The approximate gamma transfer in the installed UnityCG.cginc, half precision.
        v = color.astype(np.float16)
        value = v*(v*(v*.305306011+.682171111)+.012522878)
    else:
        value = np.where(color <= .04045, color/12.92, ((color+.055)/1.055)**2.4)
    return value.astype(np.float32) @ vec((.2126, .7152, .0722))


def close_up(room, screen, directory):
    # Limit the CPU scene to the instrument and textured wall directly behind it.
    form = positioned(room, screen)
    parts = {PIER, *(f.piece for f in screen.faces)}
    form.faces = [f for f in form.faces if f.piece in parts]
    with TemporaryDirectory(dir=WORK) as folder:
        folder = Path(folder)
        copyfile(SHARED/"Surface Grain.png", folder/"Surface Grain.png")
        for role in ("Bounce", "Print"):
            path = f"{ROOM} {role}.png"
            copyfile(directory/path, folder/path)
        return Preview(form, folder)


def panel(proof):
    # The active rectangle has a single tint, independent of obliquity or room shade.
    assert np.all(proof.kind[[f.piece == GLASS for f, _ in proof.design.triangles()[1]]] == LENS)
    expected = np.array([20, 40, 43])
    target = vec([(x, DEFAULT_Y+y, SURFACE_Z) for x, y in product(
        np.linspace(-WIDTH*.49, WIDTH*.49, 71), np.linspace(-HEIGHT*.49, HEIGHT*.49, 41))])
    count = 0
    for origin in product((-.831, -.037, .037, .831), (.937, 1.18, 1.65, 2.11), (-1., 0., .777)):
        eye = vec(origin)
        rgb = proof.pixels(eye, unit(target-eye))
        assert (rgb == expected).all(), "Moving highlight on the display"
        count += len(target)
    print(f"{count:,} backing samples remained one unlit color, #14282b")


def appearance(proof):
    # Trace the actual raised letters and a surrounding patch of plaster with a one-pixel
    # angular footprint. Repeat after shifts of a fraction of a pixel at three scales.
    _, refs = proof.design.triangles()
    letter = np.array([f.piece == PIER and f.finish == MATTE for f, _ in refs])
    wall = np.array([f.piece == PIER and f.finish == PAINT and f.mapped for f, _ in refs])
    contrast = np.full((2, 2), np.inf)
    max_hit, letter_change, flat_change = 0, 0, 0
    for vertical in (540, 720, 1080):
        pixel = 2*1.725*np.tan(np.radians(35))/vertical
        positions = vec([(x, y, 1.725) for x, y in product(
            np.arange(-.807, .84, pixel/2), np.arange(2.409, 2.591, pixel/2))])
        counts = []
        plaster = []
        for phase in (0, .26, .53, .79):
            eye = vec((phase*pixel, 1.65, 0))
            direction = unit(positions-vec((0, 1.65, 0)))
            hit = proof.rays.run(np.broadcast_to(eye, direction.shape).copy(),
                                 np.ascontiguousarray(direction), output=1)
            ids = hit["primID"]
            assert (ids >= 0).all()
            image = proof.pixels(eye, direction)
            mark = image[letter[ids]]
            plaster_here = image[wall[ids]]
            bar = abs(positions[:, 0]) > .49
            assert wall[ids][bar].all()
            plaster.append(image[bar].astype(np.float32))
            counts.append(len(mark))
            assert len(mark) > 140
            max_hit = max(max_hit, int(plaster_here.max()))
            for branch in (0, 1):
                fg = np.percentile(luminance(mark, branch), 90)
                bg = np.percentile(luminance(plaster_here, branch), 10)
                for j, scale in enumerate((1, .25)):
                    ratio = (bg*scale+.05)/(fg*scale+.05)
                    contrast[branch, j] = min(contrast[branch, j], ratio)
        letter_change = max(letter_change, np.ptp(counts)/np.mean(counts))
        flat_change = max(flat_change, max(np.abs(img-plaster[0]).mean() for img in plaster[1:]))
    print(f"Peak wall channel {max_hit}/255. Subpixel shift changes mark coverage by "
          f"{letter_change:.2%}, wall detail by {flat_change:.2f}/255 on average")
    for key, (nominal, dim) in zip(("Gamma", "Linear"), contrast):
        print(f"  {key} worst mark contrast {nominal:.2f}:1, quarter luminance {dim:.2f}:1")
    assert max_hit < 254 and letter_change < .08 and flat_change < 10
    assert contrast[:, 0].min() > 6.5 and contrast[:, 1].min() > 3


def compression(directory, proof):
    # These optional validation libraries are never included under Assets.
    sys.path.insert(0, str(ROOT/"scripts/WindowArt"))
    from check_compression import encode
    for role in ("Bounce", "Print"):
        with Image.open(directory/f"{ROOM} {role}.png") as image:
            rgba = np.array(image.convert("RGBA"))
        for codec in ("BC7", "ASTC"):
            rgb = encode(rgba, codec, False)[:, :, :3]
            error = np.abs(rgb.astype(np.float32)-rgba[:, :, :3])
            rms, p999 = np.sqrt((error**2).mean()), np.percentile(error, 99.9)
            print(f"{role} {codec} RMS {rms:.3f}, P99.9 {p999:.1f} of 255")
            assert rms < 4 and p999 < 45
            if role == "Bounce":
                proof.bounce = rgb
                appearance(proof)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--scratch", action="store_true")
    parser.add_argument("--codec", action="store_true")
    args = parser.parse_args()
    folder = WORK if args.scratch else OUT
    WORK.mkdir(parents=True, exist_ok=True)
    room, display, _ = models()
    reimport(room, display, folder)
    proof = close_up(room, display, folder)
    panel(proof)
    appearance(proof)
    if args.codec:
        compression(folder, proof)
