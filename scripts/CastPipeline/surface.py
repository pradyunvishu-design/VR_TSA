"""Pack the supplied MPFB surfaces into one relightable Unity texture per person.

Run inside the bpy Python environment. All edits apply to the in-memory source
copy. Nothing in this module saves a Blender project or writes next to a master.
"""
from __future__ import annotations

import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, map_coordinates

# Coordinates in a 16 × 16 atlas, origin lower left. Eight pixels of gutter
# per chart at 2048. Head skin gets a second crop around the original 4K detail.
TILES = {
    "Skin": (0, 8, 8, 8), "Face": (6, 2, 6, 6), "Upper": (8, 8, 8, 8),
    "Lower": (0, 2, 6, 6), "Hair": (12, 4, 4, 4), "Shoes": (12, 0, 4, 4),
    "Iris": (0, 0, 2, 2), "Lashes": (2, 0, 2, 2), "Brows": (4, 0, 2, 2),
    "Inner shirt": (6, 0, 3, 2), "Teeth and gingiva": (9, 0, 1, 1), "Tongue": (9, 1, 1, 1),
}
FACE_ORIGIN = np.array((.715, .326))
FACE_SPAN = np.array((.282, .307))
GUTTER = 1 / 256


def texcoords(layer):
    a = np.empty(len(layer.uv) * 2, np.float32)
    layer.uv.foreach_get("vector", a)
    return a.reshape(-1, 2)


def atlas_uv(name, uv):
    tile = np.array(TILES[name]) / 16
    return tile[:2] + GUTTER + uv * (tile[2:] - GUTTER * 2)


def srgb(linear):
    x = np.maximum(np.array(linear), 0)
    return np.where(x <= .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)


def principled(mat):
    return next(node for node in mat.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')


def _barycentric(points, triangle):
    basis = triangle[1:] - triangle[0]
    if abs(np.linalg.det(basis)) < 1e-12:
        return np.full((len(points), 3), -1.)
    yz = (points - triangle[0]) @ np.linalg.inv(basis)
    return np.column_stack([1 - yz.sum(1), yz])


def _brows_on_skin(objects, rgba):
    """Bake the actual translucent brow cards into the face rather than opaque cutouts.

    Project their original alpha and color through the front of the face. The
    brows then move with the forehead during blinks and expression changes.
    """
    skin = next(o.data for o in objects if 'exposed skin' in o.name)
    brow = next(o.data for o in objects if o.name == 'Brows')
    size = len(rgba)
    atlas = texcoords(skin.uv_layers["Atlas"]) * size - .5
    scalp = np.array([p.co for p in skin.vertices])
    card = np.array([p.co for p in brow.vertices])
    # Isla lies on her back.
    xy, depth = ([0, 1], 2) if 'Isla' in skin.materials[0].name else ([0, 2], 1)
    lower, upper = card.min(0) - .022, card.max(0) + .022
    sites, pixels = [], []
    for tri in skin.loop_triangles:
        pp = scalp[list(tri.vertices)]
        if np.any(pp.max(0) < lower) or np.any(pp.min(0) > upper):
            continue
        q = atlas[list(tri.loops)]
        x0, y0 = np.maximum(0, np.floor(q.min(0)).astype(int))
        x1, y1 = np.minimum(size-1, np.ceil(q.max(0)).astype(int))
        xy_idx = np.mgrid[x0:x1+1, y0:y1+1].reshape(2, -1).T
        w = _barycentric(xy_idx, q)
        ok = (w >= 0).all(1)
        sites.append(w[ok] @ pp)
        pixels.append(xy_idx[ok])
    positions, pixels = np.concatenate(sites), np.concatenate(pixels)
    source = texcoords(brow.uv_layers["Source"])
    texture = next(n.image for n in brow.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image.name != "Baked base")
    buf = np.empty(len(texture.pixels), np.float32)
    texture.pixels.foreach_get(buf)
    image = buf.reshape(texture.size[1], texture.size[0], 4)
    resolved = np.zeros((len(positions), 4))
    for tri in brow.loop_triangles:
        points = card[list(tri.vertices)]
        near = ((positions[:, xy] >= points[:, xy].min(0)) & (positions[:, xy] <= points[:, xy].max(0))).all(1)
        if not near.any():
            continue
        weights = _barycentric(positions[near][:, xy], points[:, xy])
        ok = (weights >= 0).all(1) & (abs(weights @ points[:, depth] - positions[near, depth]) < .017)
        indices = np.flatnonzero(near)[ok]
        uv = weights[ok] @ source[list(tri.loops)] * texture.size[:] - .5
        for channel in range(4):
            resolved[indices, channel] = map_coordinates(image[:, :, channel], uv.T[::-1], order=1)
    x, y = pixels.T
    opacity = resolved[:, 3:4]*.83
    rgba[y, x, :3] = rgba[y, x, :3]*(1-opacity) + resolved[:, :3]*opacity


class Atlas:
    def __init__(self):
        self.swatches = {}
        self.textures = {}
        self.groom_layers = []
        self.hair_density = []
        self.lock_texture = None

    def capture_roots(self, guides, person):
        """Record original guide roots for short hair, facial hair and part lines."""
        if person not in ("Marcus", "Evelyn", "Olivia", "Isla"):
            return
        for obj in guides:
            if 'flyaways' in obj.name or (person == 'Marcus' and 'beard' not in obj.name):
                continue
            raw = np.empty(len(obj.data.points)*3, np.float32)
            obj.data.points.foreach_get('position', raw)
            roots = raw.reshape(len(obj.data.curves), -1, 3)[:, 0]
            matrix = np.array(obj.matrix_world)
            roots = roots @ matrix[:3, :3].T + matrix[:3, 3]
            color = np.array(principled(obj.data.materials[0]).inputs['Base Color'].default_value[:3])
            if 'beard' in obj.name:
                density, radius = .86, .0026
            elif person == 'Isla':
                density, radius = .14, .0009
            else:
                density, radius = .83, .0030
            self.hair_density.append((roots, color, density, radius))

    def _bake_roots(self, skin, rgba):
        if not self.hair_density:
            return
        from mathutils.bvhtree import BVHTree
        from scipy.spatial import cKDTree

        # Sample the scalp in surface space to carry density across UV seams.
        # Use actual nearest original follicles rather than a generic hairline.
        vertices = np.array([p.co for p in skin.vertices])
        faces = np.array([t.vertices for t in skin.loop_triangles])
        tree = BVHTree.FromPolygons(vertices, faces, all_triangles=True)
        samples = []
        for roots, color, opacity, radius in self.hair_density:
            projected = [tree.find_nearest(point) for point in roots]
            positions = np.array([p for p, _, _, d in projected if d < .022])
            samples.append((cKDTree(positions), color, opacity, radius))
        atlas = texcoords(skin.uv_layers["Atlas"]) * len(rgba) - .5
        points = np.concatenate([tree.data for tree, *_ in samples])
        lower, upper = points.min(0) - .016, points.max(0) + .016
        selected = ((vertices[faces].min(1) < upper) & (vertices[faces].max(1) > lower)).all(1)
        pixels, distances = [], []
        for i in np.flatnonzero(selected):
            tri = skin.loop_triangles[i]
            q = atlas[list(tri.loops)]
            x0, y0 = np.maximum(0, np.floor(q.min(0)).astype(int))
            x1, y1 = np.minimum(len(rgba)-1, np.ceil(q.max(0)).astype(int))
            indices = np.mgrid[x0:x1+1, y0:y1+1].reshape(2, -1).T
            weights = _barycentric(indices, q)
            ok = (weights >= 0).all(1)
            pixels.append(indices[ok])
            distances.append(weights[ok] @ vertices[faces[i]])
        x, y = np.concatenate(pixels).T
        sites = np.concatenate(distances)
        for tree, color, opacity, radius in samples:
            # A finite query distance avoids unrelated tuft marks on face and neck.
            nearest = tree.query(sites, k=3, distance_upper_bound=radius*2)[0]
            distances = np.minimum(nearest, radius*2).mean(1)
            amount = opacity * np.exp(-.43 * (distances / radius)**3.2)
            amount = amount[:, None]
            rgba[y, x, :3] = rgba[y, x, :3]*(1-amount) + color*amount

    def solid(self, linear):
        """Return a stable, mip-safe texture point for a fabric trim or groom."""
        key = tuple(np.round(np.array(linear[:3]), 6))
        if key not in self.swatches:
            i = len(self.swatches)
            if i >= 64:
                raise ValueError("Add more swatch space before adding more materials.")
            self.swatches[key] = (40 + i % 8, i // 8)
        return (np.array(self.swatches[key]) + .5) / 64

    def remap(self, obj):
        """Retain seams and source UVs during baking, then reuse the new UVs for both LODs."""
        mesh = obj.data
        layer = mesh.uv_layers.active
        if not layer:
            layer = mesh.uv_layers.new()
        layer.name = "Source"
        src = texcoords(layer)
        dst = np.zeros_like(src)
        starts = np.array([p.loop_start for p in mesh.polygons])
        count = np.array([p.loop_total for p in mesh.polygons])
        slots = np.repeat([p.material_index for p in mesh.polygons], count)
        textured = False
        for index, mat in enumerate(mesh.materials):
            sel = slots == index
            if not np.any(sel):
                continue
            role = mat.name.split('   ')[0]
            role = {"01": "Upper", "02": "Lower", "03": "Shoes"}.get(role, role)
            color = principled(mat).inputs["Base Color"]
            if role not in TILES or not color.is_linked:
                dst[sel] = self.solid(color.default_value)
                continue
            self.textures[role] = mat
            textured = True
            dst[sel] = atlas_uv(role, np.clip(src[sel], 0, 1))
            if role == "Skin":
                face = (src - FACE_ORIGIN) / FACE_SPAN
                valid = np.logical_and(face >= 0, face <= 1).all(1)
                # A whole polygon must use the same chart.
                choose = np.repeat(np.logical_and.reduceat(valid, starts), count)
                dst[choose] = atlas_uv("Face", face[choose])
        uv = mesh.uv_layers.new(name="Atlas", do_init=False)
        uv.uv.foreach_set("vector", dst.ravel())
        mesh.uv_layers.active = uv
        uv.active_render = True
        return textured

    @staticmethod
    def _emission(mat, canvas):
        """Keep procedural weave, pigmentation and iris detail, omitting studio illumination."""
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        uv = nodes.new("ShaderNodeUVMap")
        uv.uv_map = "Source"
        for node in list(nodes):
            if node.type == 'TEX_IMAGE' and not node.inputs["Vector"].is_linked:
                links.new(uv.outputs[0], node.inputs["Vector"])
            if node.type == 'TEX_COORD':
                for link in list(node.outputs["UV"].links):
                    links.new(uv.outputs[0], link.to_socket)
        base = principled(mat).inputs["Base Color"]
        em = nodes.new('ShaderNodeEmission')
        if base.is_linked:
            links.new(base.links[0].from_socket, em.inputs["Color"])
        else:
            em.inputs["Color"].default_value = base.default_value
        out = next(n for n in nodes if n.type == 'OUTPUT_MATERIAL')
        links.new(em.outputs[0], out.inputs["Surface"])
        # Cut off expensive displacement graphs, which would alter the rest pose.
        for link in list(out.inputs["Displacement"].links):
            links.remove(link)
        target = nodes.new("ShaderNodeTexImage")
        target.image = canvas
        nodes.active = target

    def bake(self, objects, output, size=2048):
        """One Cycles emission pass over the actual meshes, including object-space stripe patterns."""
        assert size % 256 == 0
        canvas = bpy.data.images.new("Baked base", size, size, alpha=True, float_buffer=True)
        canvas.colorspace_settings.name = "Non-Color"
        scene = bpy.context.scene
        scene.render.engine = 'CYCLES'
        scene.cycles.device = 'CPU'
        scene.cycles.samples = 1
        scene.render.threads_mode = 'FIXED'
        scene.render.threads = 4
        scene.render.bake.margin_type = 'EXTEND'
        scene.render.bake.use_selected_to_active = False
        scene.render.bake.use_clear = True
        scene.render.bake.target = 'IMAGE_TEXTURES'
        bpy.ops.object.select_all(action='DESELECT')
        copies = []
        for src in objects:
            obj = bpy.data.objects.new("Bake", src.data.copy())
            scene.collection.objects.link(obj)
            obj.select_set(True)
            copies.append(obj)
        bpy.context.view_layer.objects.active = copies[0]
        bpy.ops.object.join()
        merged = bpy.context.object
        for mat in set(merged.data.materials):
            self._emission(mat, canvas)
        bpy.ops.object.bake(type='EMIT', margin=size // 256, uv_layer="Atlas")
        pixels = np.empty(size * size * 4, np.float32)
        canvas.pixels.foreach_get(pixels)
        rgba = pixels.reshape(size, size, 4)
        _brows_on_skin(objects, rgba)
        self._bake_roots(next(o.data for o in objects if 'exposed skin' in o.name), rgba)
        # Extend the diffuse bake into unused texels. Each chart stays within
        # its own tile, including after the low-detail mesh changes its seams.
        for role in (*self.textures, "Face"):
            x, y, w, h = [n*size//16 for n in TILES[role]]
            tile = rgba[y:y+h, x:x+w]
            unused = tile[:, :, 3] < .01
            if not unused.any() or unused.all():
                continue
            distance, indices = distance_transform_edt(unused, return_indices=True)
            fill = unused & (distance <= size/64)
            tile[fill, :3] = tile[indices[0][fill], indices[1][fill], :3]
        # Keep non-cutout charts opaque. Texture alpha affects only brows, lashes and hair.
        rgba[:, :, 3] = 1
        for color, (x, y) in self.swatches.items():
            w = size // 64
            rgba[y*w:(y+1)*w, x*w:(x+1)*w, :3] = color
        for role in ("Hair", "Brows", "Lashes"):
            if role not in self.textures:
                continue
            mat = self.textures[role]
            tex = next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image != canvas)
            buf = np.empty(len(tex.pixels), np.float32)
            tex.pixels.foreach_get(buf)
            a = buf.reshape(tex.size[1], tex.size[0], 4)[:, :, 3].copy()
            x, y, width, height = [n * size // 16 for n in TILES[role]]
            g = size // 256
            scaled = Image.fromarray(a).resize((width - 2*g, height - 2*g), Image.Resampling.LANCZOS)
            # Preserve thin strands when converted from blended to alpha-tested material.
            alpha = np.clip(scaled, 0, 1)
            alpha = np.sqrt(alpha) if role == 'Hair' else alpha * .74
            rgba[y:y+height, x:x+width, 3] = np.pad(alpha, g, mode='edge')
        for i, image in enumerate(self.groom_layers):
            side = size // 8
            x, y = (6 + i % 2)*side, (2 + i // 2)*side
            rgba[y:y+side, x:x+side] = image
        if self.lock_texture is not None:
            rgba[size//4:size//2, 3*size//4:] = self.lock_texture
        for row in range(0, size, 256):
            rgb = rgba[row:row+256, :, :3]
            rgb[:] = srgb(rgb)
        data = np.clip(rgba[::-1] * 255 + 0.5, 0, 255).astype(np.uint8)
        Image.fromarray(data).save(output, compress_level=8)
        bpy.data.objects.remove(merged, do_unlink=True)
