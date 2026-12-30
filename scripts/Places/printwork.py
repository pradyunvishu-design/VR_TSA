"""Original wayfinding, book covers, menu boards and surface textures. Rasterize OFL fonts offline."""
from functools import lru_cache
from hashlib import sha256
from urllib.parse import quote
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter

from geometry import TMP, vec

REV = "d50d12f162efc7bde4ce60f64b03949c56c9f317"
FONTS = {
    "serif": ("fraunces", "Fraunces[SOFT,WONK,opsz,wght].ttf",
              "177ff6c0f14e5550a3c624247cd1189611d4eb65d000b14944c63d967958abbb"),
    "sans": ("dmsans", "DMSans[opsz,wght].ttf",
             "8cd08d97e89c24d0aa92edd2f0f4c8ee6195eee9b7c9f154865a58b02f0c1c0d"),
    "head": ("barlowcondensed", "BarlowCondensed-SemiBold.ttf",
             "7b619d14bc2327509a9ef32b0890f709626f7ecc9ff61191c2a4314c5499d2d9")
}


def prepare_fonts(download=False):
    folder = TMP/"font"
    folder.mkdir(exist_ok=True)
    for family, name, digest in FONTS.values():
        path = folder/f"{family}-{name}"
        if not path.exists() and download:
            import requests
            base = f"https://raw.githubusercontent.com/google/fonts/{REV}/ofl/{family}/"
            for item in ("OFL.txt", "METADATA.pb", name):
                result = requests.get(base+quote(item), timeout=30)
                result.raise_for_status()
                (folder/f"{family}-{item}").write_bytes(result.content)
        if not path.exists() or sha256(path.read_bytes()).hexdigest() != digest:
            raise ValueError(f"Missing or modified OFL font {name}. Restore it with --fonts.")


@lru_cache(maxsize=180)
def typeface(kind, px, weight):
    family, name, _ = FONTS[kind]
    face = ImageFont.truetype(str(TMP/"font"/f"{family}-{name}"), px)
    if kind == "serif":
        face.set_variation_by_axes([72, weight, 25, 1])
    if kind == "sans":
        face.set_variation_by_axes([24, weight])
    return face


class Press:
    """One print atlas per venue. A bleed band surrounds each plate to keep distant text legible."""
    def __init__(self, size=2048):
        self.size = size
        self.sheet = Image.new("RGB", (size, size), "#404845")
        self.plates = {}
        self.reserved = []

    def plate(self, key, x, y, w, h, base):
        if key in self.plates or x < 6 or y < 6 or x+w+6 > self.size or y+h+6 > self.size:
            raise ValueError(f"Invalid plate {key}")
        for a, b, c, d, label in self.reserved:
            if x < c+12 and y < d+12 and x+w+12 > a and y+h+12 > b:
                raise ValueError(f"Overlapping {label} and {key}")
        self.reserved.append((x, y, x+w, y+h, key))
        u, v, du, dv = x/self.size, 1-(y+h)/self.size, w/self.size, h/self.size
        self.plates[key] = vec(((u, v), (u, v+dv), (u+du, v+dv), (u+du, v)))
        self.xy = x, y
        self.card = Image.new("RGB", (w, h), "#"+base)
        self.draw = ImageDraw.Draw(self.card)
        return self.draw

    def text(self, at, label, px, color, kind="sans", weight=600, anchor="mm", max_w=None):
        face = typeface(kind, px, weight)
        if max_w and self.draw.textlength(label, font=face) > max_w:
            px = max(7, int(px*max_w/self.draw.textlength(label, font=face)))
            face = typeface(kind, px, weight)
        self.draw.text(at, label, font=face, fill="#"+color, anchor=anchor)

    def ink(self):
        x, y = self.xy
        band = np.pad(np.asarray(self.card), ((6, 6), (6, 6), (0, 0)), mode="edge")
        self.sheet.paste(Image.fromarray(band), (x-6, y-6))

    def label(self, key, rect, base, color, label, px, kind="head", weight=600):
        self.plate(key, *rect, base)
        w, h = rect[2:]
        self.text((w//2, h//2-1), label, px, color, kind, weight, max_w=w*.90)
        self.ink()


def surface_grain(path):
    """Four independent, periodic finish patterns sharing a single material sampler."""
    rng = np.random.default_rng(180)
    n = 1024
    def noise(x, y):
        a = gaussian_filter(rng.standard_normal((n, n), dtype=np.float32), (y, x), mode="wrap")
        return a/a.std()
    t, s = np.indices((n, n), dtype=np.float32)*np.float32(2*np.pi/n)
    bands = t*119 + 4.7*np.sin(t*7+s*2) + 1.8*noise(82, 13) + noise(19, 3)*.3
    oak = noise(64, 2.4)*12 + noise(70, .45)*8 + 7*np.sin(bands) + 5*np.sin(bands*2)
    grit = noise(.25, .25)
    stone = 5*noise(14, 14) + 6*grit + 6*noise(33, 33)
    chips = np.asarray(rng.random((n, n)) < .004, np.float32)*rng.choice([-1, 1], (n, n))
    stone += gaussian_filter(chips, 1.35, mode="wrap")*650
    plaster = noise(8, 8)*4 + 5*grit + 5*noise(50, 50)
    cloth = grit*9 + 9*np.sin(t*155) + 8*np.sin(s*156+t*3) + 5*noise(8, 8)
    channels = np.stack((oak, stone, plaster, cloth), axis=-1)
    Image.fromarray(np.uint8(np.clip(channels+128, 32, 226))).save(path)
