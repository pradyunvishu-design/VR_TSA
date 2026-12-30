"""Construct and check the independent room FBX and movable display FBX."""
import argparse
from shutil import copyfile

import numpy as np
from PIL import Image

from studio import DEFAULT_Y, LEAVES, OUTSIDE, PIER, ROOM, SHARED, VIEWS, WORK, blank, positioned
from atrium import landscape, sky
from baker import LightBaker, tracer
from export import export
from geometry import PAINT, SIGN, vec
from instrument import display, pier
from interior_studio import ceiling, entrance, walls, window
from preview import Preview
from prints import press
from printwork import prepare_fonts
from seating import coat_bench, reading


def models():
    prepare_fonts(download=False)
    p = press()
    room = blank(ROOM)
    walls(room)
    window(room)
    ceiling(room)
    pier(room)
    entrance(room, p.plates)
    reading(room, p.plates)
    coat_bench(room)
    sky(room, p.plates)
    landscape(room)
    return room, display(), p


def compact(room, path):
    """Keep the high-density pier chart and give the courtyard a smaller allocation."""
    size, bleed = 1024, 6
    original = np.asarray(Image.open(path))[::-1]
    n = original.shape[0]
    shapes = []
    for face in room.faces:
        if not face.mapped:
            continue
        lo = np.rint(face.light.min(axis=0)*n - .5).astype(int)
        hi = np.rint(face.light.max(axis=0)*n + .5).astype(int)
        shapes.append((face, lo, hi))
    for density in np.arange(1., .56, -.04):
        placements, rows = [], []
        rects = []
        for face, lo, hi in shapes:
            scale = 1 if face.piece == PIER else density
            if face.piece == OUTSIDE:
                scale *= .46
            w, h = np.maximum(5, np.rint((hi-lo) * scale).astype(int))
            rects.append((w, h, face, lo, hi))
        for w, h, face, lo, hi in sorted(rects, key=lambda r: (-r[1], -r[0])):
            for row in rows:
                if row[0]+w+2*bleed <= size:
                    break
            else:
                y = sum(row[2] for row in rows)
                if y+h+2*bleed > size:
                    break
                row = [0, y, h+2*bleed]
                rows.append(row)
            placements.append((row[0], row[1], w, h, face, lo, hi))
            row[0] += w+2*bleed
        else:
            break
    else:
        raise RuntimeError("Review daylight sheet too full")
    assert len(placements) == len(shapes)
    atlas = np.full((size, size, 3), 170, np.uint8)
    for x, y, w, h, face, lo, hi in placements:
        patch = Image.fromarray(original[lo[1]:hi[1], lo[0]:hi[0]])
        patch = np.asarray(patch.resize((w, h), Image.Resampling.LANCZOS))
        # Retain headroom even at the brightest grain value on the matte backing.
        if face.piece == PIER and face.finish == PAINT:
            # A diffuse wash above the moving panel keeps the dark metal letters
            # readable even with a dim display. It never reaches the active screen.
            u, v = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
            if face.light[1, 0] > face.light[0, 0]:
                u, v = v, u
            px = face.pts[0, 0] + u*(face.pts[3, 0]-face.pts[0, 0])
            py = face.pts[0, 1] + v*(face.pts[1, 1]-face.pts[0, 1])
            wash = .55*np.exp(-((py-2.495)/.333)**2 - (px/.817)**4)[..., None]
            fill = np.minimum(.74*patch + .26*163, 169)
            patch = np.uint8(np.maximum(fill, fill*(1-wash) + 167*wash)+.5)
        atlas[y:y+h+2*bleed, x:x+w+2*bleed] = np.pad(
            patch, ((bleed, bleed), (bleed, bleed), (0, 0)), mode="edge")
        lower = vec((x+bleed+.5, y+bleed+.5))
        corner = np.rint((face.light*n - lo - .5) / (hi-lo-1))
        face.light = vec((lower + corner*vec((w-1, h-1)))/size)
    Image.fromarray(atlas[::-1]).save(path)
    print(f"Packed {len(placements)} charts into one {size} px sheet at {density:.0%} interior density")


def bake(room, screen, p, final):
    # Hide the sky and moving display from shadow rays. The case must remain free
    # to move between seated and standing height without leaving a silhouette.
    work = positioned(room, screen)
    triangles, refs = room.triangles()
    baker = LightBaker(work, final)
    mask = np.fromiter((face.finish != SIGN for face, _ in refs), bool)
    baker.world = tracer(triangles[mask])
    WORK.mkdir(parents=True, exist_ok=True)
    copyfile(SHARED/"Surface Grain.png", WORK/"Surface Grain.png")
    p.sheet.save(WORK/(ROOM+" Print.png"))
    photon = WORK/(ROOM+" Bounce.png")
    baker.bake(photon)
    compact(work, photon)
    # Thin leaves transmit diffuse daylight. Give the paired front and back triangles a
    # common tint so a leaf never flashes between light and dark as the head turns.
    pairs = 0
    for a, b in zip(room.faces[:-1], room.faces[1:]):
        if a.piece == LEAVES and b.piece == LEAVES and np.array_equal(a.pts, b.pts[::-1]):
            a.color = np.clip(.557*(a.color + b.color[::-1]), 0, 1)
            b.color = a.color[::-1].copy()
            pairs += 1
    print(f"Matched {pairs} two-sided leaf faces")
    for local, world in zip(screen.faces, work.faces[len(room.faces):]):
        local.color = world.color
        local.light = world.light


def proofs(room, screen, shots, width, aa):
    for seated in (False, True):
        names = [s for s in shots if (s == "Seated") == seated]
        if not names:
            continue
        fit = positioned(room, screen, 1.14 if seated else DEFAULT_Y)
        proof = Preview(fit, WORK)
        for name in names:
            proof.render(name, *VIEWS[name], width=width, aa=aa, folder=WORK)


if __name__ == "__main__":
    from check_studio import clear_region, metadata, reimport
    from install_studio import install
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--draft", action="store_true")
    parser.add_argument("--install", action="store_true")
    parser.add_argument("--proof", choices=VIEWS, nargs="+")
    parser.add_argument("--width", type=int, default=1248)
    args = parser.parse_args()
    if args.install and args.draft:
        parser.error("Installation requires a full lighting bake.")
    room, screen, p = models()
    clear_region(room, screen)
    bake(room, screen, p, not args.draft)
    export(room, WORK)
    export(screen, WORK)
    reimport(room, screen, WORK)
    if args.install:
        install()
        metadata()
    if args.proof:
        proofs(room, screen, args.proof, args.width, 1 if args.draft else 2)
