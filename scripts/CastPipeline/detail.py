"""Convert supplied hair grooms and add small, runtime-controllable expressions."""
import zlib

import bpy
import numpy as np
from rig import coords, loop_indices, smooth
from surface import FACE_ORIGIN, FACE_SPAN, atlas_uv, principled, texcoords

EXPRESSIONS = ("Blink", "Speech", "Concern", "GazeLeft", "GazeRight")


def expression_names(rig):
    return EXPRESSIONS + (("LipSwelling",) if rig.age >= 18 else ())


def unit(v):
    return v / np.maximum(1e-8, np.linalg.norm(v, axis=-1, keepdims=True))


def lock_texture(size, color):
    """Eight tapered hair cards sharing the source groom's base shade."""
    from scipy.ndimage import gaussian_filter1d
    rng = np.random.default_rng(621)
    side = size // 4
    data = np.empty((side, side, 4), dtype=np.float32)
    length = np.linspace(0, 1, side)[:, None]
    width = side // 8
    across = np.linspace(0, 1, width)[None, :]
    for i in range(8):
        grain = gaussian_filter1d(rng.normal(0, .43, width), .75)
        tone = rng.uniform(.72, 1.13) * np.clip(1+grain, .54, 1.47)
        root = .58 + .42*smooth(0., .18, length)
        shade = (1 - .15*smooth(.74, 1., length))*tone*root
        cutoff = rng.uniform(.86, 1., width)
        opacity = (1 - smooth(cutoff-.08, cutoff, length))
        opacity *= smooth(.008, .065, across) * (1-smooth(.935, .992, across))
        data[:, i*width:(i+1)*width, :3] = shade[:, :, None]*color
        data[:, i*width:(i+1)*width, 3] = opacity
    return data


def groom(obj, rig, atlas, lod, atlas_size):
    """Sample the actual guides. Ribbons approximate wisps, curls and directional locks."""
    rng = np.random.default_rng(zlib.crc32((rig.name + obj.name).encode()))
    n = len(obj.data.curves)
    if 'layers' in obj.name:
        count, segments, width = [(154, 14, .0135), (60, 8, .024)][lod]
    elif 'flyaways' in obj.name:
        count, segments, width = [(28, 10, .0014), (0, 0, 0)][lod]
    elif 'beard' in obj.name:
        count, segments, width = [(325, 2, .00065), (65, 1, .0009)][lod]
    elif rig.name in ('Amara', 'Noah'):
        count, segments, width = [(695, 4, .0018), (125, 2, .0035)][lod]
    elif rig.name == 'Marcus':
        count, segments, width = [(345, 2, .0006), (58, 1, .0008)][lod]
    elif rig.infant:
        count, segments, width = [(115, 2, .00023), (15, 1, .00031)][lod]
    else:
        count, segments, width = [(160, 2, .0016), (24, 1, .0021)][lod]
    if not count:
        return None
    # Use an identical subset prefix in the two LODs to avoid unrelated hairstyles.
    selected = rng.permutation(n)[:count]
    pos = np.empty(len(obj.data.points) * 3, np.float32)
    obj.data.points.foreach_get("position", pos)
    pos = pos.reshape(-1, 3)
    times = np.linspace(0, 1, segments+1)
    indices = np.array([obj.data.curves[i].first_point_index +
                        np.rint(times*(len(obj.data.curves[i].points)-1)).astype(int)
                        for i in selected])
    world = np.array(obj.matrix_world)
    guide = rig.local(pos[indices] @ world[:3, :3].T + world[:3, 3])
    if rig.name in ('Ethan', 'Daniel', 'Lucas', 'Ava', 'Maya', 'Sofia'):
        # Thin, translucent wisps have to be attached to the hair mass. Drop
        # individual cutout fragments that would float over the face or ears.
        keep = ((guide[:, :, 2].min(1) - rig.eye[2]) > .042*rig.head_ratio)
        keep |= (guide[:, :, 1].min(1) - rig.eye[1]) > .14*rig.head_ratio
        guide = guide[keep]
        count = len(guide)
        if not count:
            return None
    if rig.name in ('Amara', 'Noah'):
        guide = guide[:, :1] + (guide - guide[:, :1]) * .94
    if segments >= 7:
        from scipy.ndimage import gaussian_filter1d
        guide = gaussian_filter1d(guide, .52, axis=1, mode='nearest')
        guide[:, 0, 2] -= .003
    tangent = unit(np.gradient(guide, axis=1))
    # Orient wide locks around the scalp, narrower tufts around their own direction.
    if segments >= 7:
        scalp = np.array([0, rig.eye[1]+.085, rig.eye[2]+.037])
        radial = guide - scalp
        radial[:, :, 2] = np.maximum(0, radial[:, :, 2])
    else:
        radial = rng.normal(size=(count, 1, 3))
    right = unit(np.cross(tangent, radial))
    # Parallel transport the cross section to avoid twisted, inverted quads.
    for i in range(1, segments+1):
        flip = (right[:, i] * right[:, i-1]).sum(1) < 0
        right[flip, i] *= -1
    taper = 1 - (.54 * times**3 if segments >= 7 else .94 * times**1.8)
    edge = right * (taper * width * .5)[None, :, None] * rng.uniform(.65, 1.4, (count, 1, 1))
    points = rig.world(np.stack([guide-edge, guide+edge], axis=2).reshape(-1, 3))
    rows = np.arange(count*(segments+1)).reshape(count, -1)[:, :-1].ravel() * 2
    quads = rows[:, None] + np.array([0, 1, 3, 2])
    mesh = bpy.data.meshes.new("Groom ribbons")
    mesh.from_pydata(points.tolist(), [], quads.tolist())
    mesh.update()
    base = np.array(principled(obj.data.materials[0]).inputs["Base Color"].default_value[:3])
    if segments >= 7:
        if atlas.lock_texture is None:
            atlas.lock_texture = lock_texture(atlas_size, base)
        choice = rng.integers(0, 8, count)
        strips = np.zeros((count, segments+1, 2, 2), np.float32)
        strips[:, :, :, 0] = .75 + (choice[:, None, None] + [.012, .988])/32
        strips[:, :, :, 1] = .25 + (.005+.99*times[None, :, None])*.25
        uv = strips.reshape(-1, 2)[quads]
    else:
        palette = np.array([atlas.solid(base * factor) for factor in (.58, .78, .89, 1.02, 1.16, 1.35)])
        choice = rng.integers(0, len(palette), count)
        uv = np.repeat(palette[choice], segments*4, axis=0)
    mesh.uv_layers.new(name='Atlas').uv.foreach_set('vector', uv.astype(np.float32).ravel())
    out = bpy.data.objects.new("Beard" if 'beard' in obj.name else "Groom", mesh)
    bpy.context.scene.collection.objects.link(out)
    return out


def expression_deltas(obj, role, rig):
    """Per-person control centres from rest geometry, with the same five key names for all."""
    original = coords(obj.data)
    p = rig.local(original)
    x, y, z = p.T
    s = rig.head_ratio
    dx = (abs(x) - rig.eye[0])/s
    dy = (y - rig.eye[1])/s
    dz = (z - rig.eye[2])/s
    mx = abs(x)/s
    mz = (z - rig.lip[2])/s
    my = (y - rig.lip[1])/s
    changes = {key: np.zeros_like(p) for key in expression_names(rig)}
    blink, speech, concern, left, right = (changes[k] for k in EXPRESSIONS)
    if role in ('skin', 'lashes'):
        amount = (1-smooth(.011, .022, abs(dx))) * (1-smooth(.009, .022, abs(dz)))
        amount *= (1-smooth(-.003, .009, dy))
        if role == 'lashes':
            amount = 1-smooth(.013, .024, abs(dx))
        blink[:, 2] = -np.clip(dz + .0022, -.007, .010) * s * amount
        blink[:, 1] = -.0018 * s * amount
        concern[:, 2] = -.0011 * s * np.sign(dz) * amount
    if role in ('skin', 'brows'):
        brow = 1 - smooth(.003, .015, abs(dz-.016))
        brow *= (1 - smooth(.014, .029, abs(dx))) * (1 - smooth(.002, .017, dy))
        if role == 'brows':
            brow = np.ones(len(p))
        concern[:, 2] += (.0058 - .008* smooth(-.014, .014, dx)) * brow * s
        concern[:, 0] = -.0017 * np.sign(x) * brow * s
    if role in ('skin', 'teeth', 'tongue', 'beard'):
        jaw = 1 - smooth(-.018, .013, mz)
        seam = 1 - smooth(-.002, .002, mz)
        if role == 'skin':
            # The upper and lower lips meet in world space. Their original UV
            # bands distinguish the lower vermilion even at the corners.
            uv = texcoords(obj.data.uv_layers["Atlas"])
            bounds = atlas_uv("Face", np.array([[0, 0], [1, 1]]))
            relative = (uv - bounds[0]) / (bounds[1] - bounds[0])
            in_chart = ((relative >= 0) & (relative <= 1)).all(1)
            original_uv = relative[in_chart] * FACE_SPAN + FACE_ORIGIN
            seam[loop_indices(obj.data)[in_chart]] = smooth(.9055, .911, original_uv[:, 0])
            if "LipSwelling" in changes:
                # Only the outer lip bands move. Avoid opening the mouth or
                # displacing the tongue/teeth when this symptom is enabled.
                u, v = original_uv.T
                influence = smooth(.889, .899, u) * (1 - smooth(.920, .930, u))
                influence *= 1 - smooth(.010, .022, abs(v-.48316))
                swell = changes["LipSwelling"]
                ids = loop_indices(obj.data)[in_chart]
                swell[ids, 1] = -.0043 * s * influence
                swell[ids, 2] = .0023 * s * influence * np.clip(mz[ids]/.005, -1, 1)
                swell[ids, 0] = .00095 * s * influence * np.sign(x[ids])
        lips = (1-smooth(.009, .028, mx)) * (1-smooth(.007, .019, abs(mz)))
        jaw = jaw*(1-lips) + seam*lips
        jaw *= (1-smooth(.023, .072, mx)) * (1-smooth(.016, .096, my))
        jaw *= (1-smooth(.036, .085, -mz))
        if role == 'teeth':
            jaw = (mz < -.0018).astype(float) * (1-smooth(.02, .093, my))
        if role == 'tongue':
            jaw = .85 * (1-smooth(.02, .095, my))
        speech[:, 2] = -.0108 * s * jaw
        speech[:, 1] = .0036 * s * jaw
        if role == 'skin':
            corner = np.exp(-(((mx - .024) / .011)**2 + (mz/.011)**2))
            concern[:, 2] += -.0037 * s * corner * (1-smooth(.016, .034, my))
    if role == 'eye':
        # Rotate the globe about its centre, keeping the iris attached to the sclera.
        pivot = np.array((np.sign(x.mean()) * rig.eye[0], rig.eye[1]+.004*s, rig.eye[2]))
        for key, angle in ((left, -.175), (right, .175)):
            c, t = np.cos(angle), np.sin(angle)
            turned = (p-pivot) @ np.array([[c,t,0],[-t,c,0],[0,0,1]])
            key[:] = turned + pivot - p
        blink[:, 1] = .006*s
    return {key: rig.world(p + change) - original for key, change in changes.items()}


def add_expressions(obj, role, rig):
    if role not in ('skin', 'eye', 'lashes', 'brows', 'teeth', 'tongue', 'beard'):
        return
    obj.shape_key_add(name='Basis', from_mix=False)
    base = coords(obj.data)
    for key, delta in expression_deltas(obj, role, rig).items():
        shape = obj.shape_key_add(name=key, from_mix=False)
        shape.data.foreach_set("co", (base + delta).astype(np.float32).ravel())


def curl_shells(cap, guides, rig, atlas, size):
    """Rasterise the actual coiled guides into four concentric, alpha-tested layers.

    The source afro includes intersecting guide cards. Keeping those cards as
    opaque cutouts produces a visible grid in close-ups. Sample guide coverage
    around the original scalp instead, retaining a few loose individual curls.
    """
    from rig import edges
    from scipy.ndimage import gaussian_filter
    from scipy.sparse import csr_matrix
    from scipy.sparse.csgraph import connected_components
    from scipy.spatial import cKDTree

    mesh = cap.data
    p = coords(mesh)
    e = edges(mesh)
    _, parts = connected_components(csr_matrix((np.ones(len(e)), e.T), shape=(len(p), len(p))), directed=False)
    keep = parts == np.bincount(parts).argmax()
    v = p[keep]
    tris = np.array([t.vertices for t in mesh.loop_triangles])
    faces = (np.cumsum(keep)-1)[tris[keep[tris].all(1)]]
    raw = np.empty(len(guides.data.points)*3, np.float32)
    guides.data.points.foreach_get("position", raw)
    guides_xyz = raw.reshape(len(guides.data.curves), -1, 3)
    matrix = np.array(guides.matrix_world)
    guides_xyz = guides_xyz @ matrix[:3,:3].T + matrix[:3,3]
    center = np.array((0, rig.eye[1]+.089, rig.eye[2]+.022))
    up = unit(v - center)
    max_angle = np.arccos(up[:, 2]).max() * 1.05

    def mapping(p):
        ray = unit(p - center)
        angle = np.arccos(np.clip(ray[..., 2:], -1., 1.))
        return .5 + .485 * unit(ray[..., :2]) * angle / max_angle

    # Fit depth to each person's actual strand lengths rather than a uniform sphere.
    nearest = cKDTree(guides_xyz[:, 0]).query(v, k=44)[1]
    tip = guides_xyz[nearest, -1] - guides_xyz[nearest, 0]
    scale = np.maximum(0, np.quantile((tip * up[:, None, :]).sum(2), .70, axis=1))
    base_color = np.array(principled(guides.data.materials[0]).inputs['Base Color'].default_value[:3])
    side = size // 8
    # Use an equal-angle overhead projection with no longitude seam. Partial
    # coverage in the higher shells recreates the changing outline at glancing angles.
    grain = np.random.default_rng(173)
    for i, coverage in enumerate((1., .76, .47, .20)):
        s = guides_xyz.shape[1] // 4
        path = mapping(guides_xyz[:, i*s:(i+1)*s])
        points = np.clip((path * (side * 2)).astype(int), 0, side*2-1)
        field = np.zeros((side*2, side*2))
        np.add.at(field, (points[..., 1], points[..., 0]), 1.)
        field = gaussian_filter(field, .50)
        field = field.reshape(side, 2, side, 2).mean((1, 3))
        density = field / (gaussian_filter(field, 5.) + .082)
        density *= grain.uniform(.65, 1.35, density.shape)
        tint = .29 + .65 * np.clip(density, 0., 1.8)
        image = np.ones((side, side, 4), dtype=np.float32)
        image[:, :, :3] = base_color * tint[..., None]
        if i:
            threshold = np.quantile(density[field > .005], 1 - coverage)
            image[:, :, 3] = np.clip(.34 * density / max(.01, threshold), 0, 1)
        atlas.groom_layers.append(image)

    levels = []
    for lod, layers in enumerate(((0, 1, 2, 3), (0, 2))):
        vertices, triangles, charts = [], [], []
        for i in layers:
            offset = (.31, .51, .67, .81)[i]
            if lod and i == 0:
                offset = .37
            points = v + up * (scale * offset)[:, None]
            uv = (mapping(points) + [6+i%2, 2+i//2])/8
            vertices.extend(points)
            triangles.extend(faces + (len(vertices)-len(points)))
            charts.extend(uv[faces].reshape(-1, 2))
        m = bpy.data.meshes.new("Curl layers")
        m.from_pydata(vertices, [], triangles)
        m.update()
        m.uv_layers.new(name='Atlas').uv.foreach_set('vector', np.asarray(charts, np.float32).ravel())
        obj = bpy.data.objects.new("Curl layers", m)
        bpy.context.scene.collection.objects.link(obj)
        levels.append(obj)
    return levels


def short_shell(guides, rig, atlas, size):
    """Fit a polar mesh through the supplied crop, preserving hairline, part and crown."""
    from scipy.ndimage import binary_closing, gaussian_filter, maximum_filter
    from scipy.spatial import cKDTree
    source, palette = [], []
    for obj in guides:
        if 'beard' in obj.name:
            continue
        points = np.empty(len(obj.data.points)*3, np.float32)
        obj.data.points.foreach_get('position', points)
        matrix = np.array(obj.matrix_world)
        source.append(points.reshape(-1, 3) @ matrix[:3, :3].T + matrix[:3,3])
        palette.append(principled(obj.data.materials[0]).inputs['Base Color'].default_value[:3])
    points = np.concatenate(source)
    if rig.name in ("Ethan", "Daniel"):
        # The original short crop uses low-opacity flyaways around the ears.
        # Exclude these isolated guides from the solid shell so the cheekbone
        # and ear stay clear. Sparse real guide ribbons still define the edge.
        depth = (points[:, 1] - rig.eye[1])/rig.head_ratio
        line = (.045 - .067*smooth(.046, .085, depth) + .027*smooth(.093, .111, depth)
                - .115*smooth(.121, .162, depth))
        points = points[(points[:, 2] - rig.eye[2])/rig.head_ratio > line]
    center = np.array((0, rig.eye[1]+.095, rig.eye[2]+.021))
    ray = unit(points - center)
    angle = np.arccos(np.clip(ray[:, 2:], -1., 1.))
    amplitude = float(angle.max() / .47)
    uv = .5 + unit(ray[:, :2]) * angle / amplitude
    radii = np.linalg.norm(points-center, axis=1)
    samples = cKDTree(uv)
    texels = size // 4
    field = np.zeros((texels, texels))
    x, y = np.clip((uv * texels).astype(int).T, 0, texels-1)
    np.add.at(field, (y, x), 1.)
    # Accumulate coverage from the real guides. Give the skin at the
    # hairline some room to show through rather than painting a solid cap.
    flux = gaussian_filter(field, 1.8)
    coverage = binary_closing(flux > .12, iterations=4)
    alpha = gaussian_filter(coverage.astype(float), 1.95)
    detail = gaussian_filter(field, .71) / (.36 + gaussian_filter(field, 4.2))
    tone = .59 + .47 * np.clip(detail, 0, 2.2)
    tint = np.mean(palette, axis=0)
    tex = np.ones((texels, texels, 4), np.float32)
    tex[:, :, :3] = tone[:, :, None] * tint
    tex[:, :, 3] = np.clip(alpha * (.68 + .43*detail), 0., 1.)
    atlas.lock_texture = tex
    levels = []
    for resolution in (42, 22):
        rows = np.linspace(.015, .985, resolution)
        grid = np.stack(np.meshgrid(rows, rows), axis=2).reshape(-1, 2)
        n = unit(grid-.5)
        theta = np.linalg.norm(grid-.5, axis=1, keepdims=True) * amplitude
        directions = np.column_stack((n*np.sin(theta), np.cos(theta)))
        nearest = samples.query(grid, k=120)[1]
        span = np.quantile(radii[nearest], .76, axis=1)
        span = gaussian_filter(span.reshape(resolution, resolution), .58).ravel()
        surface = center + directions * (span+.0012)[:, None]
        # Drop the unused outside surface. Keep at least a one-ring gutter
        # around the cutout so both LODs retain the exact same hairline.
        keep = maximum_filter(coverage, size=2*texels//resolution+3)
        used = keep[tuple((grid*texels).astype(int).T[::-1])]
        start = np.arange(len(grid)).reshape(resolution, resolution)[:-1, :-1].ravel()
        quads = start[:, None] + [0, 1, 1+resolution, resolution]
        quads = quads[used[quads].any(1)]
        unique, reverse = np.unique(quads, return_inverse=True)
        m = bpy.data.meshes.new('Crop')
        m.from_pydata(surface[unique].tolist(), [], reverse.reshape(-1, 4).tolist())
        m.update()
        packed = (.75, .25) + .25*grid[quads]
        m.uv_layers.new(name='Atlas').uv.foreach_set('vector', packed.astype(np.float32).ravel())
        obj = bpy.data.objects.new('Cropped hair', m)
        bpy.context.scene.collection.objects.link(obj)
        levels.append(obj)
    return levels
