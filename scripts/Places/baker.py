"""Offline diffuse bake for the venue models. No play-mode baking, ray tracing or camera effects."""
from math import ceil, pi
import numpy as np
from embreex import rtcore_scene
from embreex.mesh_construction import TriangleMesh
from PIL import Image
from scipy.ndimage import gaussian_filter

from geometry import OUT, TMP, SIGN, LENS, X, Y, vec, unit


def tracer(triangles):
    scene = rtcore_scene.EmbreeScene()
    TriangleMesh(scene, np.ascontiguousarray(triangles, np.float32))
    return scene


def pack_planes(faces, size):
    """Pack the broad light-receiving faces, keeping a gutter for each chart."""
    sides = [(face, np.linalg.norm(face.pts[3]-face.pts[0]), np.linalg.norm(face.pts[1]-face.pts[0]))
             for face in faces if face.mapped]
    pad = 6
    for density in np.linspace(62*size/2048, 6*size/2048, 110):
        charts = []
        for face, w, h in sides:
            turns = h > w
            if turns:
                w, h = h, w
            charts.append((max(5, ceil(w*density)), max(5, ceil(h*density)), turns, face))
        charts.sort(key=lambda item: (-item[1], -item[0]))
        rows, packed = [], []
        for width, height, turns, face in charts:
            w, h = width+pad*2, height+pad*2
            if w > size:
                break
            for index, (x, y, _) in enumerate(rows):
                if w+x <= size:
                    rows[index][0] += w
                    break
            else:
                y = sum(row[2] for row in rows)
                if y+h > size:
                    break
                x = 0
                rows.append([w, y, h])
            packed.append((face, x+pad, y+pad, width, height, turns))
        else:
            print(f"{len(packed)} light charts, {density:.1f} texels/m")
            return packed, pad
    raise RuntimeError("Bake atlas overflow")


class LightBaker:
    def __init__(self, design, quality):
        self.d = design
        self.quality = quality
        self.rng = np.random.default_rng(27183)
        triangles, refs = design.triangles()
        # A moving carton must not leave a permanent baked silhouette on the belt or walls.
        static = np.fromiter((not face.piece.startswith(("Loop ", "Rotor ", "Robot ", "Gondola ")) for face, _ in refs),
                             dtype=bool, count=len(refs))
        self.world = tracer(triangles[static])

    def trace(self, starts, directions):
        return self.world.run(np.ascontiguousarray(starts), np.ascontiguousarray(directions), query="DISTANCE")

    def irradiance(self, pts, norms, samples, smooth=False):
        """Short-range contact occlusion, window light, direct sun and warm lamp pools in display space."""
        size = len(pts)
        origin = pts+norms*.003
        tangent = unit(np.cross(norms, np.where(np.abs(norms[:, 1:2]) > .9, X, Y)))
        bitangent = np.cross(norms, tangent)
        phase = self.rng.random((size, 1), np.float32)*2*pi
        if not smooth:
            # Shared azimuth avoids stippling on adjoining trim pieces and narrow chair legs.
            phase.fill(.25)
        ao = np.zeros(size, np.float32)
        open_sky = np.zeros(size, np.float32)
        for i in range(samples):
            r2 = (i+.5)/samples
            angle = i*2.39996323 + phase
            direction = (norms*(1-r2)**.5 + tangent*(np.cos(angle)*r2**.5) +
                         bitangent*(np.sin(angle)*r2**.5))
            hit = self.trace(origin, direction)
            ao += 1 / (1 + hit*4.5)
            open_sky += np.minimum(1, hit*.09) * np.clip(.5 + direction[:, 1], 0, 1)
        contact = np.clip(1 - .81*ao/samples, .28, 1)
        sky = open_sky / samples
        hemi = .87 + .14*norms[:, 1]
        result = self.d.ambient * hemi[:, None] + self.d.sky * sky[:, None]*.43
        # Parallel sunlight rays include the actual glazing openings, shelves, trees and fixed furniture.
        cos_sun = norms@self.d.sun
        lit = cos_sun > .001
        if lit.any():
            rays = origin[lit]
            visibility = np.zeros(len(rays), np.float32)
            n = 5 if smooth and self.quality else 1
            for k in range(n):
                direction = self.d.sun if k == 0 else unit(self.d.sun+vec((np.cos(k*pi*.5), np.sin(k*pi*.5), 0))*.009)
                visibility += self.trace(rays, np.broadcast_to(direction, rays.shape)) > 65
            result[lit] += self.d.direct * (visibility*cos_sun[lit]/n)[:, None]

        low, high = pts.min(axis=0), pts.max(axis=0)
        for pos, radius, color in self.d.lamps:
            if np.any(pos < low-radius) or np.any(pos > high+radius):
                continue
            vecs = pos - pts
            dist2 = np.einsum("ij,ij->i", vecs, vecs)
            reach = np.einsum("ij,ij->i", vecs, norms)
            active = (dist2 < radius*radius) & (reach > 0)
            if not active.any():
                continue
            distance = np.sqrt(dist2[active]) + .00001
            incidence = reach[active]/distance
            ratio = distance/radius
            energy = incidence * (1-ratio*ratio)**2/(1+7.5*ratio*ratio)
            visibility = self.trace(origin[active], vecs[active]/distance[:, None]) > distance-.025
            result[active] += color*(energy*(.35 + .65*visibility))[:, None]
        return np.clip(result*contact[:, None], .11, 1.5)

    def bake(self, path):
        size = 2048 if self.quality else 1024
        atlas = np.full((size, size, 3), 170, np.uint8)
        charts, gutter = pack_planes(self.d.faces, size)
        for face, x, y, w, h, turns in charts:
            p = face.pts
            a, b = p[3]-p[0], p[1]-p[0]
            if turns:
                a, b = b, a
            u, v = np.meshgrid(np.linspace(.001, .999, w, dtype=np.float32), np.linspace(.001, .999, h, dtype=np.float32))
            points = p[0] + u.reshape(-1, 1)*a + v.reshape(-1, 1)*b
            result = []
            for start in range(0, len(points), 65536):
                chunk = points[start:start+65536]
                norms = np.broadcast_to(face.normals[0], chunk.shape)
                result.append(self.irradiance(chunk, norms, 24 if self.quality else 9, True))
            image = gaussian_filter(np.concatenate(result).reshape(h, w, 3),
                                    sigma=(1.1, 1.1, 0), mode="nearest")
            atlas[y-gutter:y+h+gutter, x-gutter:x+w+gutter] = np.pad(
                np.uint8(np.clip(image*170+.5, 0, 255)), ((gutter, gutter), (gutter, gutter), (0, 0)), mode="edge")
            face.light = vec(((x+.5, y+.5), (x+.5, y+h-.5), (x+w-.5, y+h-.5), (x+w-.5, y+.5)))/size
            if turns:
                face.light = face.light[[0, 3, 2, 1]]
            face.color = np.tile(face.base, (4, 1))

        points, normals, faces = [], [], []
        for face in self.d.faces:
            if face.mapped:
                continue
            face.light = np.zeros((len(face.pts), 2), np.float32)
            if face.finish in {SIGN, LENS} or face.piece.startswith("Glass "):
                face.color = np.tile(face.base, (len(face.pts), 1))
                continue
            # Inset sampling slightly to keep coplanar bevels from shadowing themselves.
            delta = face.pts.mean(axis=0)-face.pts
            inset = np.maximum(1, np.linalg.norm(delta, axis=1, keepdims=True)*9)
            points.append(face.pts + delta*.12/inset)
            normals.append(face.normals)
            faces.append(face)
        if points:
            points, normals = np.vstack(points), np.vstack(normals)
            values = np.concatenate([self.irradiance(points[k:k+65536], normals[k:k+65536], 20 if self.quality else 8)
                                     for k in range(0, len(points), 65536)])
            index = 0
            for face in faces:
                end = index+len(face.pts)
                face.color = np.clip(face.base * values[index:end], 0, 1)
                index = end
        Image.fromarray(atlas[::-1]).save(path)
