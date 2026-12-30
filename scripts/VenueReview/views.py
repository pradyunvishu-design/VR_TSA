"""Player-height proofs. Actual project meshes in an offline ray caster, never a Unity screenshot."""
from __future__ import annotations

import argparse
from functools import cache
from pathlib import Path
import re
from types import SimpleNamespace
import sys

import numpy as np
from PIL import Image

from layout import Scene, TMP, HERE, DESIGN, MODELS
from reimport import PLACES, assemble, affine, unit
from preview import Preview, tracer, vec, sample, texture
sys.path.insert(0, str(HERE.parent / "VenuePerformance"))
from measure_venues import arrival

FOV = np.degrees(2 * np.arctan((16/9) * np.tan(np.radians(35))))
DOC = HERE.parents[1] / "Design/PracticeDevelopment/Immersive/VenueReview"
PROOFS = (
    {"Arrival", "Seated", "Exit", "Service", "Bakery", "Reading", "Kit", "KitNorth", "Orders"},
    {"Deli", "Aisle"}, {"Dispatch"}, {"Island"}, {"Lookout", "Register", "Centre"},
)


class Film:
    # Preview.pixels mutates the first hit array in place when resolving backfaces.
    def __init__(self, triangles):
        self.bvh = tracer(triangles)
        self.first = None

    def run(self, *args, **kw):
        ray = self.bvh.run(*args, **kw)
        if self.first is None:
            self.first = ray
        return ray


@cache
def tex(path):
    with Image.open(path) as file:
        return np.asarray(file.convert("RGBA"))


def light_and_air(scene):
    profile = next(x for x in DESIGN.splitlines() if '("'+scene.name+'",' in x)
    pitch, yaw, k, r, g, b = map(float, re.findall(r"(-?\d*\.?\d+)f", profile))
    sun = -affine(rotation=(pitch, yaw, 0))[:3, 2]
    data = scene.file.read_text()
    fog_color = vec(tuple(map(float, re.search(r"m_FogColor: {r: (.+), g: (.+), b: (.+),", data).groups())))
    density = float(re.search(r"m_FogDensity: (.+)", data)[1])
    return SimpleNamespace(name=scene.name, sun=vec(sun), key=vec((r,g,b))*k,
                           fog_density=density, fog_color=fog_color)


class Frame(Preview):
    """Surface shader + baked atlases via Places.preview. Approximate unbaked pieces separately."""
    def __init__(self, scene, parts):
        self.design = light_and_air(scene)
        self.grain = texture(PLACES/"Surface Grain.png")
        self.print = texture(PLACES/(scene.name+" Print.png"))
        self.bounce = texture(PLACES/(scene.name+" Bounce.png"))
        glass = [x.data[:, :, :3] for x in parts if x.mode=="glass"]
        self.glass = tracer(np.concatenate(glass)) if glass else None
        self.decals = [x for x in parts if x.mode in ("ink","decal")]
        self.alpha = tracer(np.concatenate([x.data[:, :, :3] for x in self.decals]))
        self.card = np.repeat(np.arange(len(self.decals)), [len(x.data) for x in self.decals])
        self.cross = np.concatenate([x.data[:, :, 6:8] for x in self.decals])
        self.parts = sorted((x for x in parts if x.mode in ("venue","lit","kit")), key=lambda x: x.mode!="venue")
        data = np.concatenate([x.data for x in self.parts])
        self.part = np.repeat(np.arange(len(self.parts)), [len(x.data) for x in self.parts])
        self.dyn = next(k for k, x in enumerate(self.parts) if x.mode!="venue")
        self.rays = Film(data[:, :, :3])
        self.kind = np.where(self.part < self.dyn, np.rint(data[:, 0, 13]*16), 0).astype(np.int32)
        assert self.kind.min() >= 0 and self.kind.max() < 16
        self.geometry = data[:, :, 3:13].copy()
        self.aux = data[:, :, 8:10].copy()
        self.geometry[self.part >= self.dyn, :, 5:7] = 0
        self.shadow = tracer(data[self.part >= self.dyn, :, :3])

    def pixels(self, origin, directions):
        self.rays.first = None
        frame = super().pixels(origin, directions)
        hit = self.rays.first
        ids = hit["primID"]
        keep = (ids >= 0) & (self.part[ids] >= self.dyn)
        if keep.any():
            index = ids[keep]
            u, v = hit["u"][keep], hit["v"][keep]
            weights = np.column_stack((1-u-v, u, v))
            data = np.einsum("ijk,ij->ik", self.geometry[index], weights)
            extra = np.einsum("ijk,ij->ik", self.aux[index], weights)
            normal, uv, c = unit(data[:, :3]), data[:, 3:5], data[:, 7:10].copy()
            which = self.part[index]
            for k in np.unique(which):
                file = self.parts[k].texture
                if not file:
                    continue
                take = which==k
                c[take] *= sample(tex(file), uv[take])[:, :3]
            sun = self.design.sun
            key = np.clip((normal @ sun[:,None]+.12)*.89, 0, 1)
            dist = hit["tfar"][keep, None]
            eyes = -directions[keep]
            point = origin-dist*eyes
            blocked = self.shadow.run(point+.001*normal, np.broadcast_to(sun, point.shape).copy())>=0
            key[blocked] *= .24
            ambient = vec((.493,.506,.518)) + normal[:, 1:2]*vec((.078,.093,.107))
            lit = c * (ambient + key*.79*self.design.key)
            highlight = np.clip((unit(eyes+sun)*normal).sum(1, keepdims=True), 0, 1)
            gloss = np.where(extra[:, 0:1]>0, 1-extra[:, 0:1], .24)
            lit += self.design.key*(highlight**(7+102*gloss**2))*gloss**2*.35
            lit += (c-lit)*np.clip(extra[:, 1:2], 0, 1)
            fog = np.exp(-(dist*self.design.fog_density)**2)
            lit = lit*fog + (1-fog)*self.design.fog_color
            frame[keep] = np.uint8(np.clip(lit*255+.5, 0, 255))
        sign = self.alpha.run(np.broadcast_to(origin,directions.shape).copy(), directions, output=1)
        mask = (sign["primID"]>=0) & (sign["tfar"]<hit["tfar"])
        ids = sign["primID"][mask]
        if len(ids):
            u, v = sign["u"][mask], sign["v"][mask]
            uv = np.einsum("ijk,ij->ik", self.cross[ids], np.column_stack((1-u-v,u,v)))
            base = frame[mask].astype("f")/255
            for k in np.unique(self.card[ids]):
                card = self.decals[k]
                keep = self.card[ids]==k
                atlas = tex(card.texture) if card.mode=="decal" else card.texture
                value = sample(atlas,uv[keep],False)
                tint = card.data[0,0,10:14]
                color = tint[:3] if card.mode=="ink" else value[:, :3]*tint[:3]
                base[keep] += (color-base[keep])*value[:, -1:]*tint[3]
            frame[mask] = np.uint8(np.clip(base*255+.5, 0, 255))
        return frame


def cameras(index):
    feet, yaw = arrival(index)
    eyes = feet + (0.,1.65,0.)
    front = affine(rotation=(0.,yaw,0.))[:3, 2]
    yield "Arrival", eyes, eyes+front
    yield "Seated", eyes-(0,.47,0), eyes+front-(0,.47,0)
    yield "Exit", (5.5,1.65,-1), (8,1.5,-5)
    yield "Front", (5.7,1.65,-9.15), (8,1.5,-5)
    yield "Kit", (-3.7,1.65,-20.05), (-2.95,1.07,-18)
    yield "KitNorth", (-1.42,1.65,-15.88), (-2.95,.97,-18)
    yield "KitSeat", (-1.42,1.18,-15.88), (-2.95,.97,-18)
    yield "Reading", (-5.6,1.65,-15), (-8,1.2,-16.1)
    yield "Aisle", (-.7,1.65,-7.16), (-5.35,1.65,-3.35)
    yield "Island", (2.6,1.65,-18.65), (-.2,1.04,-17.95)
    yield "Centre", (.4,1.65,-1.4), (.05,1.47,5.75)
    if index == 0:
        yield "Service", (.1,1.65,.1), (-4,1.60,5.9)
        yield "Pickup", (-5.30,1.65,3.80), (-6.20,1.43,5.60)
        yield "Bakery", (5.2,1.65,-22.14), (5.35,1.8,-25.3)
        yield "Staging", (-5.2,1.65,2.98), (-4.71,1.87,5.7)
        yield "Orders", (-3.9,1.65,3.95), (-4.48,1.17,5.55)
        yield "WindowTable", (7.48,1.65,2.71), (7.85,.78,4.15)
    elif index==1:
        yield "Deli", (-3.12,1.65,4.15), (-6.45,1.33,7.08)
    elif index==2:
        yield "Dispatch", (-4.64,1.65,-.62), (-6.49,1.25,1.19)
    elif index==3:
        yield "Machine", (1.73,1.65,2.46), (3.25,1.41,4.42)
    elif index==4:
        yield "Lookout", (-4.51,1.65,-19.23), (-6.6,1.18,-18.11)
        yield "Register", (-5.28,1.65,-2.35), (-6.89,1.13,-.2)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--rooms", nargs="+", type=int, choices=range(5), default=[0])
    p.add_argument("--shots", nargs="+", default=["Arrival"])
    p.add_argument("--width", type=int, default=1024)
    p.add_argument("--aa", type=int, default=1)
    p.add_argument("--proof", action="store_true")
    args = p.parse_args()
    folder = DOC if args.proof else TMP
    folder.mkdir(parents=True, exist_ok=True)
    TMP.mkdir(parents=True, exist_ok=True)
    for i in args.rooms:
        scene = Scene(i)
        parts = list(assemble(scene))
        view = Frame(scene, parts)
        for label, eye, target in cameras(i):
            if label in args.shots or "all" in args.shots or ("review" in args.shots and label in PROOFS[i]):
                view.render("Reimport-"+label, eye, target, FOV, args.width, args.aa, TMP)
                if args.proof:
                    stem = f"{scene.name}-Reimport-{label}"
                    with Image.open(TMP/(stem+".png")) as source:
                        source.save(DOC/(stem+".jpg"),quality=92,subsampling=0,optimize=True)
        del view, parts


if __name__ == "__main__":
    main()
