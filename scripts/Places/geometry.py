"""Metric modelling primitives for PULSE. Coordinate convention is Unity X/right, Y/up, Z/north."""
from contextlib import contextmanager
from dataclasses import dataclass
from math import cos, sin, pi
from pathlib import Path
import random

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "New Unity Project/Assets/Practice"
OUT = ASSETS / "Resources/Places"
TMP = ROOT / "tmp/places-out"
TMP.mkdir(parents=True, exist_ok=True)

# Correspond to the display-space finishes in VenueSurface.shader.
MATTE, OAK, STONE, CLOTH, GLAZE, STEEL, PAINT, ENAMEL, PRINT, SIGN, LENS, PLANK, TILE = range(13)
CONCRETE, CLADDING, SNOW_TRAIL = 13, 14, 15
X, Y, Z = np.eye(3, dtype=np.float32)
ZERO = np.zeros(3, np.float32)
FRONT, EAST, SOUTH, WEST = (0, -1), (1, 0), (0, 1), (-1, 0)


def vec(a):
    return np.asarray(a, np.float32)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-8)


def rgb(c):
    return vec(tuple(bytes.fromhex(c))) / 255 if isinstance(c, str) else vec(c)


def rotation(yaw=0, roll=0, pitch=0):
    a, b, c = np.radians([yaw, roll, pitch])
    return (vec(((cos(a), 0, sin(a)), (0, 1, 0), (-sin(a), 0, cos(a)))) @
            vec(((cos(b), -sin(b), 0), (sin(b), cos(b), 0), (0, 0, 1))) @
            vec(((1, 0, 0), (0, cos(c), -sin(c)), (0, sin(c), cos(c)))))


@dataclass(slots=True)
class Face:
    piece: str
    pts: np.ndarray
    normals: np.ndarray
    uv: np.ndarray
    base: np.ndarray
    finish: int
    mapped: bool
    color: np.ndarray = None
    light: np.ndarray = None


class Design:
    """A set of named, static draw batches. Helpers never introduce colliders or gameplay objects."""
    def __init__(self, name, seed, sun=(.79, .53, .30)):
        self.name = name
        self.rng = random.Random(seed)
        self.faces = []
        self.lamps = []
        self.sun = unit(vec(sun))
        self.sky = vec((.68, .78, .89))
        self.ambient = vec((.71, .66, .60))
        self.direct = vec((.56, .45, .33))
        self.piece = "Architecture"
        self.origin = ZERO
        self.r = np.eye(3, dtype=np.float32)

    @contextmanager
    def at(self, name=None, pos=(0, 0, 0), yaw=0, roll=0, pitch=0):
        previous = self.piece, self.origin, self.r
        self.piece = name or self.piece
        self.origin = self.origin + self.r @ vec(pos)
        self.r = self.r @ rotation(yaw, roll, pitch)
        try:
            yield self
        finally:
            self.piece, self.origin, self.r = previous

    def lamp(self, position, radius, strength=.5, tint="ffcc8c"):
        self.lamps.append((self.origin + self.r @ vec(position), radius, rgb(tint)*strength))

    def face(self, points, color, finish=MATTE, uv=None, normals=None, mapped=False):
        """Create a convex polygon. Winding follows the exterior normal in working coordinates."""
        pts = vec(points)
        if normals is None:
            a, b = pts[1]-pts[0], pts[-1]-pts[0]
            n = unit(np.cross(a, b))
            if np.dot(n, n) < .99:
                raise ValueError(f"Degenerate polygon in {self.piece}: {pts}")
            normals = np.tile(n, (len(pts), 1))
        if uv is None:
            uv = np.column_stack((pts[:, 0] + .77*pts[:, 2], pts[:, 1] - .45*pts[:, 2]))
        if mapped and len(pts) != 4:
            raise ValueError("A mapped plane must be rectangular")
        self.faces.append(Face(self.piece, self.origin+pts@self.r.T, unit(vec(normals)@self.r.T),
                               vec(uv), rgb(color), finish, mapped))

    def panel(self, pos, u, v, color, finish=MATTE, uv=None, mapped=False, tex=1):
        """Width and height vectors, in left-to-right and bottom-to-top reading order."""
        p, a, b = vec(pos), vec(u)*.5, vec(v)*.5
        if uv is None:
            width, height = np.linalg.norm(a)*2/tex, np.linalg.norm(b)*2/tex
            uv = ((0, 0), (0, height), (width, height), (width, 0))
        self.face((p-a-b, p-a+b, p+a+b, p+a-b), color, finish, uv, mapped=mapped)

    def sign(self, pos, w, h, rect, facing=FRONT, tint="ffffff", finish=SIGN, mapped=False):
        """Atlas rectangles are in top-left pixel coordinates returned by the typesetting module."""
        u = (X*(-facing[1])+Z*facing[0])*w
        self.panel(pos, u, Y*h, tint, finish, rect, mapped=mapped)

    def box(self, center, dims, color, finish=MATTE, mapped=False, tex=1, faces="wensud"):
        """Construct joinery and wall planes. Map selected broad sides at true metric scale."""
        p = vec(center)
        w, h, d = dims
        for face, offset, u, v in (
            ("w", -.5*w*X, -d*Z, h*Y), ("e", .5*w*X, d*Z, h*Y),
            ("n", .5*d*Z, -w*X, h*Y), ("s", -.5*d*Z, w*X, h*Y),
            ("u", .5*h*Y, w*X, d*Z), ("d", -.5*h*Y, -w*X, d*Z)
        ):
            if face in faces:
                bake = mapped is True or bool(mapped and face in mapped)
                self.panel(p+offset, u, v, color, finish, mapped=bake, tex=tex)

    def beam(self, a, b, thick, depth, color, finish=MATTE):
        """Rectangular member along an arbitrary direction, with local depth parallel to Z if possible."""
        a, b = vec(a), vec(b)
        right = unit(b-a)
        up = unit(np.cross(Z if abs(right[2]) < .92 else X, right))
        delta = np.column_stack((right, up, np.cross(right, up)))
        with self.at(pos=(a+b)/2):
            self.r = self.r @ delta
            self.box(ZERO, (np.linalg.norm(b-a), thick, depth), color, finish)

    def rod(self, a, b, radius, color, finish=MATTE, count=8, top=None, caps=True):
        a, b = vec(a), vec(b)
        axis = unit(b-a)
        right = unit(np.cross(Z if abs(axis[2]) < .92 else X, axis))
        left = np.cross(right, axis)
        with self.at(pos=a):
            self.r = self.r @ np.column_stack((right, axis, left))
            self.turn(ZERO, ((radius, 0), (radius if top is None else top, np.linalg.norm(b-a))),
                      color, finish, count, caps)

    def turn(self, pos, profile, color, finish=MATTE, count=16, caps=True, smooth=True):
        """Lathe a radial profile from bottom to top. Repeat the wall in reverse for hollow vessels."""
        angles = np.arange(count, dtype=np.float32)*2*pi/count
        ring = np.column_stack((np.cos(angles), np.zeros_like(angles), np.sin(angles)))
        p = vec(pos)
        if caps:
            self.face(p + ring*profile[0][0] + Y*profile[0][1], color, finish)
            self.face(p + ring[::-1]*profile[-1][0] + Y*profile[-1][1], color, finish)
        for (r, y), (t, h) in zip(profile, profile[1:]):
            base = p + ring*r + Y*y
            top = p + ring*t + Y*h
            normals = unit(ring*(h-y) + Y*(r-t))
            for i in range(count):
                k = (i+1) % count
                normal = (normals[i], normals[i], normals[k], normals[k]) if smooth else None
                self.face((base[i], top[i], top[k], base[k]), color, finish, normals=normal)

    def ovoid(self, pos, radii, color, finish=MATTE, count=12, bands=6, smooth=True):
        """Low-poly ovoid with flat or smooth facets."""
        p = vec(pos)
        angles = np.arange(count, dtype=np.float32)*2*pi/count
        r = vec(radii)
        v = np.linspace(-.49*pi, .49*pi, bands+1)
        rows = np.stack([p+r*np.column_stack((np.cos(angles+a*.26)*cos(a),
                                             np.full(count, sin(a)), np.sin(angles+a*.26)*cos(a))) for a in v])
        normals = unit((rows-p)/(r*r))
        self.face(rows[0], color, finish)
        self.face(rows[-1, ::-1], color, finish)
        for j in range(bands):
            for i in range(count):
                k = (i+1) % count
                index = ([j, j+1, j+1, j], [i, i, k, k])
                self.face(rows[index], color, finish, normals=normals[index] if smooth else None)

    def curved(self, center, dims, radius, color, finish=MATTE, count=4, bevel=0):
        """Rounded rectangular plan, optional bevel along the upper and lower edge."""
        p = vec(center)
        w, h, d = vec(dims)*.5
        b = min(h*.95, radius*.85, bevel)
        radius = min(w*.999, d*.999, radius)
        angles = np.concatenate([np.linspace(i*pi/2, (i+1)*pi/2, count+1) for i in range(4)])
        directions = vec(np.column_stack((np.cos(angles), np.zeros_like(angles), np.sin(angles))))
        centers = np.repeat(vec(((w-radius, 0, d-radius), (radius-w, 0, d-radius),
                                 (radius-w, 0, radius-d), (w-radius, 0, radius-d))), count+1, axis=0)
        ring = p + centers + directions*(radius-b)
        self.face(ring-Y*h, color, finish)
        self.face(ring[::-1]+Y*h, color, finish)
        levels = [(radius-b, -h), (radius, b-h), (radius, h-b), (radius-b, h)] if b else [(radius, -h), (radius, h)]
        for (r, y), (t, a) in zip(levels, levels[1:]):
            lo = p + centers + directions*r + Y*y
            hi = p + centers + directions*t + Y*a
            normals = unit(directions*(a-y)+Y*(r-t))
            for i in range(len(angles)):
                j = (i+1) % len(angles)
                self.face((lo[i], hi[i], hi[j], lo[j]), color, finish,
                          normals=(normals[i], normals[i], normals[j], normals[j]))

    def triangles(self, include_glass=False, include_proxy=True):
        """Triangle table shared by the light baker, asset validator and offline preview."""
        points, faces = [], []
        for face in self.faces:
            if not include_glass and face.piece.startswith("Glass "):
                continue
            if not include_proxy and face.piece.startswith("Proxy "):
                continue
            for k in range(1, len(face.pts)-1):
                points.append(face.pts[[0, k, k+1]])
                faces.append((face, k))
        return vec(points), faces
