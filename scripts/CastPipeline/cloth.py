"""Original swatches and a small indexed panel builder for the PULSE wardrobe."""
import math

import bpy
import numpy as np
from PIL import Image
from rig import BONES, assign_weights, loop_indices
from scipy.ndimage import gaussian_filter

# The rows are bottom to top in the imported atlas. The first two rows carry
# the wearer-specific colours. Other rows supply fittings, trim and knitting.
PALETTE = {
    'ocean': '315A78', 'storm': '334259', 'aurora': '286965', 'brick': '98403A',
    'spruce': '28574B', 'pearl': 'E2E4DF', 'orchid': '775D87', 'cedar': 'AA5936',
    'clay': 'BB8659', 'saffron': 'E6A82E', 'pool': '378590', 'cobalt': '345EB1',
    'red': 'AC3537', 'ink': '1E2934', 'denim': '37576A', 'wine': '703746',
    'lemon': 'D6E83F', 'orange': 'FB7B29', 'lemon_low': '9EAC39', 'orange_low': 'B34B23',
    'reflective': 'D8E2E3', 'halo': 'E8F3AA', 'safety': 'ECB132', 'shell': 'EEECE5',
    'rubber': '20242A', 'binding': '2C363E', 'brass': 'BC9560', 'steel': '85949E',
    'leather': '8E5537', 'tan': 'CA8850', 'canvas': '234240', 'stone': 'C6C4B8',
    'knit_ink': '253549', 'knit_storm': '495968', 'knit_snow': 'D3D8CE', 'knit_orchid': 'A985AB',
    'knit_saffron': 'DC942D', 'knit_berry': '8F3D4C', 'knit_pool': '367978', 'knit_forest': '2D4E46',
    'visor': '28434D', 'glint': 'BDD6D6', 'brim': 'D9921A', 'peak': 'FFF5D5',
    'stitched': 'D7B782', 'stripe': 'FECC44', 'seam': '202D3A', 'zip': '3F4C58',
    'cocoa': '513D36', 'moss': '596657', 'rust': '904A36', 'night': '303A4C',
    'canvas_dark': '192F2D', 'canvas_light': '30514D', 'apricot': 'D37B4D', 'mist': 'A6B7B4',
    'auburn': '663013', 'russet': '823F16', 'cord': '9C8C72', 'welt': '625D54',
}
INDEX = {name: i for i, name in enumerate(PALETTE)}


def make_atlas(path):
    """Bake the original procedural fabric, webbing and trim swatches once."""
    rng = np.random.default_rng(12791)
    side = 64
    rgb = np.full((8*side, 8*side, 3), 38, np.uint8)
    y, x = np.mgrid[0:side, 0:side]
    for i, (name, color) in enumerate(PALETTE.items()):
        base = np.frombuffer(bytes.fromhex(color), np.uint8)
        noise = rng.normal(size=(side, side))
        grain = gaussian_filter(noise, 3.7, mode='wrap')
        twill = np.cos((x + .5*y)*math.tau / 4) * np.sin(y*math.tau / 3)
        value = 1 + .19*grain + .029*noise + .028*twill
        if name.startswith('knit'):
            value += .111*np.cos(x*math.tau/4) + .069*np.sin((x*.7+y)*math.tau/5)
        elif name in ('auburn', 'russet'):
            value += .082*np.sin((x + .075*y)*math.tau/3) + .1*np.cos(x*math.tau/9)
        elif i < 16:
            # Panels use the whole chart so edge darkening follows the quilting.
            distance = np.minimum(y, side-y) / side
            value *= .82 + .18*np.clip((distance-.07)/.15, 0., 1.)
        elif name in ('visor', 'glint', 'brim', 'peak', 'shell', 'safety', 'rubber', 'steel', 'brass'):
            value = 1 + .005*noise + .04*np.sin(y/side*math.pi)
        elif name == 'reflective':
            value += .071*np.cos((x+y)*math.tau/4) + .104*np.cos(y*math.tau/side)
        elif name == 'stitched':
            value *= .6 + .4*(np.sin(x*math.tau/13) > -.42)
        elif name == 'zip':
            value *= .70 + .5*(np.cos(y*math.tau/7) > 0)
        elif name in ('lemon', 'orange'):
            value += .05*np.cos(math.tau*x/3) * np.cos(math.tau*y/3)
        tile = np.clip(value[:, :, None]*base, 0, 255).astype(np.uint8)
        px, py = (i % 8) * side, (i // 8) * side
        rgb[py:py+side, px:px+side] = tile
    Image.fromarray(rgb[::-1]).save(path, optimize=True)


def normalize(vectors):
    return vectors / np.maximum(np.linalg.norm(vectors, axis=-1, keepdims=True), 1e-9)


def angles(count):
    return np.linspace(-math.pi, math.pi, count, endpoint=False)


def uv_origin(key):
    i = INDEX[key]
    return np.array((i % 8, i // 8), np.float32) / 8.


class Panels:
    """Collect all pieces for a single role and level in one skinned mesh."""
    def __init__(self, fit, role, lod):
        self.fit = fit
        self.lod = lod
        self.role = role
        self.n = 14 if lod else 32
        self.parts, self.triangles, self.texcoords, self.sections = [], [], [], []
        self.count = 0

    def grid(self, rows, textile, section, closed=False, reverse=False, smooth=True):
        """Rows run from hem to shoulder. Angular columns start at the back."""
        p = np.asarray(rows, dtype=np.float64)
        assert p.ndim == 3 and p.shape[2] == 3 and np.isfinite(p).all()
        n, k, _ = p.shape
        assert n >= 2 and k >= 2
        w = k if closed else k-1
        j, i = np.mgrid[0:n-1, 0:w]
        a = (j*k + i).ravel()
        b = (j*k + ((i+1) % k)).ravel()
        quad = np.stack((a, b, b+k, a+k), axis=-1)
        tri = [0, 2, 1, 0, 3, 2] if reverse else [0, 1, 2, 0, 2, 3]
        indices = quad[:, tri].reshape(-1, 3)
        self.triangles.append((self.count + indices, smooth))
        # UVs belong to corners so a wrapped tube has a single, smooth join.
        u = np.stack((i, i+1, i+1, i), axis=-1).reshape(-1, 4) / w
        v = np.stack((j, j, j+1, j+1), axis=-1).reshape(-1, 4) / (n-1)
        local = np.stack((u[:, tri], v[:, tri]), axis=-1)
        if isinstance(textile, str):
            origin = uv_origin(textile)
        else:
            tiles = np.broadcast_to(np.asarray(textile), (n-1, w)).ravel()
            origin = np.asarray([uv_origin(tag) for tag in tiles])[:, None, :]
        tex = origin + (.074 + local * .852) / 8.
        self.texcoords.append(tex.reshape(-1, 2))
        self.parts.append(p.reshape(-1, 3))
        self.sections.extend([section] * (n*k))
        self.count += n*k

    def pipe(self, points, radius, textile, section, sides=6):
        """Small piping, metal frames, grab loops and edging along a fitted path."""
        p = np.asarray(points)
        axis = normalize(np.gradient(p, axis=0))
        first = np.eye(3)[np.argmin(np.abs(axis[0]))]
        sideways = []
        for tangent in axis:
            perpendicular = first - tangent * (first @ tangent)
            if np.linalg.norm(perpendicular) < 1.e-6:
                perpendicular = np.cross(tangent, np.eye(3)[np.argmin(abs(tangent))])
            first = normalize(perpendicular)
            sideways.append(first)
        ux = np.array(sideways)
        uy = np.cross(axis, ux)
        a = angles(sides)
        ring = ux[:, None, :]*np.cos(a)[None, :, None] + uy[:, None, :]*np.sin(a)[None, :, None]
        self.grid(p[:, None, :] + ring * np.broadcast_to(radius, len(p))[:, None, None],
                  textile, section, closed=True)

    def finish(self, rig, material):
        points = np.vstack(self.parts)
        triangles = np.vstack([item[0] for item in self.triangles])
        uv = np.vstack(self.texcoords).reshape(-1, 3, 2)
        normals = np.concatenate([np.full(len(faces), value, bool) for faces, value in self.triangles])
        weights = np.zeros((len(points), len(BONES)), np.float32)
        names = np.array(self.sections)
        clinical = np.zeros((len(points), 2), np.float32)
        for section in sorted(set(self.sections)):
            sel = names == section
            weights[sel] = self.fit.bind(points[sel], section)
            if section == 'arm_R' and self.fit.age >= 18:
                elbow = self.fit.j['Forearm_R']
                span = self.fit.j['Hand_R'] - elbow
                clinical[sel, 0] = np.clip((points[sel] - elbow) @ span / (span @ span), 0, 1)
        limit = 2 if self.lod else 4
        weights[weights < .002] = 0
        order = np.argsort(weights, axis=1)
        np.put_along_axis(weights, order[:, :-limit], 0., axis=1)
        weights /= weights.sum(1, keepdims=True)
        assert np.isfinite(weights).all() and weights.min() >= 0
        quant = np.round(weights * 255).astype(int)
        quant[np.arange(len(quant)), weights.argmax(1)] += 255 - quant.sum(1)
        label = f"{self.role}_LOD{self.lod}"
        mesh = bpy.data.meshes.new(label)
        vertices = points * self.fit.height
        a, b, c = vertices[triangles].transpose(1, 0, 2)
        keep = np.linalg.norm(np.cross(b-a, c-a), axis=1) > 1.e-10
        mesh.from_pydata(vertices.tolist(), [], triangles[keep].tolist())
        mesh.polygons.foreach_set("use_smooth", normals[keep])
        mesh.materials.append(material)
        atlas = mesh.uv_layers.new(name="Atlas")
        atlas.uv.foreach_set("vector", uv[keep].ravel().astype(np.float32))
        region = mesh.uv_layers.new(name="ClinicalMask", do_init=False)
        region.uv.foreach_set("vector", clinical[loop_indices(mesh)].ravel())
        mesh.uv_layers.active = mesh.uv_layers["Atlas"]
        mesh.uv_layers["Atlas"].active_render = True
        mesh.update()
        obj = bpy.data.objects.new(label, mesh)
        bpy.context.scene.collection.objects.link(obj)
        assign_weights(obj, quant.astype(float) / 255)
        obj.parent = rig
        obj.modifiers.new('Wearer', 'ARMATURE').object = rig
        return obj
