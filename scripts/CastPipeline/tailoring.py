"""Measured fit and occlusion for optional clothing on the supplied PULSE bodies.

All garment calculations use the actor's own height as one unit, in the
Blender armature frame. Multiply by height only when writing geometry.
"""
import math

import numpy as np
from rig import BONES, CAST, coords, loop_indices, smooth
from scipy.ndimage import gaussian_filter1d, map_coordinates
from scipy.spatial import ConvexHull, cKDTree
from surface import TILES, texcoords

KINDS = ('Cold', 'Work', 'Cafe')
TRAIL_BOOTS = {'Olivia', 'Ava', 'Lucas', 'Maya', 'Noah'}
GAITERS = {'Maya', 'Lucas', 'Noah'}


def kinds_for(name):
    if name == "Isla":
        return ()
    return KINDS if CAST[name][0] >= 18 else ('Cold',)


def tile(uv, name):
    u, v, w, h = np.array(TILES[name]) / 16.
    return (uv[:, 0] >= u) & (uv[:, 0] < u + w) & (uv[:, 1] >= v) & (uv[:, 1] < v + h)


def skin_matrix(body):
    groups = {g.index: BONES.index(g.name) for g in body.vertex_groups}
    weights = np.zeros((len(body.data.vertices), len(BONES)), np.float32)
    for vertex in body.data.vertices:
        for member in vertex.groups:
            weights[vertex.index, groups[member.group]] = member.weight
    return weights


def arm_weight(weights):
    return weights[:, [i for i, key in enumerate(BONES)
                       if key.startswith(('UpperArm', 'Forearm', 'Hand'))]].sum(1)


def landmarks(rig, name):
    height = CAST[name][1]
    return {b.name: np.array(b.head_local) / height for b in rig.data.bones}


def hat_edge(joints, height, y, helmet):
    """Height of the angled brim above eyebrows, falling to the nape at the back."""
    eye = joints['AssessmentTarget'][2] + .036 / height
    center = joints['Head'][1] + .002
    return eye + (.016 if helmet else .007) - (y-center) * (.195 if helmet else .239)


def wardrobe_mask(body, rig, name):
    """Unity TEXCOORD2.x hides covered work sections, .y hides cold sections."""
    mesh = body.data
    mask = np.zeros((len(mesh.loops), 2), np.float32)
    if name != 'Isla':
        h = CAST[name][1]
        j = landmarks(rig, name)
        ix = loop_indices(mesh)
        x, y, z = (coords(mesh)[ix] / h).T
        uv = texcoords(mesh.uv_layers['Atlas'])
        arm = arm_weight(skin_matrix(body))[ix]
        trim = (uv[:, 0] >= .625) & (uv[:, 0] < .75) & (uv[:, 1] < .125)
        hair = tile(uv, 'Hair') | (trim & (z > j['Head'][2] - .022))
        if name in ('Sofia', 'Maya', 'Ava'):
            hair |= trim & (y > .012) & (z > .60) & (abs(x) < .086)
        for index, helmet in enumerate((True, False)):
            if helmet and CAST[name][0] < 18:
                continue
            level = hat_edge(j, h, y, helmet)
            # Interpolated ramps produce a smooth hair boundary even at LOD1.
            mask[hair, index] = np.clip(.5 + (z[hair] - level[hair] + .001) * 7, 0, 1)
        if name == 'Sofia':
            nape = j['Head'][2] + .028 - .24 * (y - j['Head'][1])
            nape += .024 * smooth(.016, .051, abs(x))
            mask[hair, 0] = np.maximum(mask[hair, 0], np.clip(.5 + (nape[hair]-z[hair])*12, 0, 1))
        if name in TRAIL_BOOTS:
            low_top = tile(uv, 'Shoes') | (trim & (z < .098))
            mask[low_top, 1] = 1.
            if name == 'Olivia':
                mask[low_top, 0] = 1.
            if name in GAITERS:
                lower = tile(uv, 'Lower') & (z < .13)
                mask[lower, 1] = np.clip(.5 + (.077-z[lower])*8, 0., 1.)
        waist = j['Hips'][2]
        cloth = tile(uv, 'Upper') | tile(uv, 'Inner shirt')
        cuff = np.where(x < 0, j['Hand_L'][2], j['Hand_R'][2])
        cloth |= (trim & ~hair & (z > waist - .052))
        # Ava's bib belongs to the same fabric chart as her trousers.
        cloth |= tile(uv, 'Lower') & (z > waist + .036)
        mask[cloth, 1] = 1.
        # The original low necklines leave an underlying skin flange extending
        # to the shoulders. Draw only the neck inside the insulated collar.
        neck = tile(uv, 'Skin') & (arm < .12) & (z < j['Neck'][2] + .050)
        mask[neck, 1] = np.clip(.5 + (abs(x[neck]) - .034) * 11., 0., 1.)
        arms = tile(uv, 'Skin') & (arm > .6)
        mask[arms, 1] = np.clip(.5 + (z[arms] - cuff[arms] - .017) * 9, 0, 1)
    uv = mesh.uv_layers.new(name="WardrobeMask", do_init=False)
    uv.uv.foreach_set("vector", mask.ravel())
    mesh.uv_layers.active = mesh.uv_layers['Atlas']
    mesh.uv_layers["Atlas"].active_render = True


def polar(theta):
    return np.stack((np.sin(theta), -np.cos(theta)), axis=-1)


def outline(points, angles):
    """Trace a smooth convex section around measured clothes, respecting posture."""
    points = np.r_[points, points * (-1., 1.)]
    center = (points[:, 1].min() + points[:, 1].max()) * .5
    hull = ConvexHull(points - (0., center))
    tangent = polar(angles) @ hull.equations[:, :2].T
    radius = np.min(-hull.equations[:, 2] / np.maximum(.0001, tangent), axis=1)
    return center, radius


class Fit:
    """Continuous measured torso sections, arm anchors and head dimensions."""
    layers = np.linspace(.34, .88, 109)
    resolution = 96

    def __init__(self, body, rig, name):
        self.name = name
        self.age, self.height = CAST[name]
        self.j = j = landmarks(rig, name)
        self.waist, self.shoulder = j['Hips'][2], j['UpperArm_R'][2]
        self.eye = j['AssessmentTarget'] + (0., .049/self.height, .036/self.height)
        self.p = points = coords(body.data) / self.height
        self.w = weights = skin_matrix(body)
        self.arm = arm_weight(weights)
        uv = np.zeros((len(points), 2))
        uv[loop_indices(body.data)] = texcoords(body.data.uv_layers['Atlas'])
        self.uv = uv
        core = tile(uv, 'Upper') | tile(uv, 'Lower') | tile(uv, 'Inner shirt')
        self.core = core & (self.arm < .43)
        torso = self.core & (points[:, 2] > .30)
        self.tree = cKDTree(points[torso])
        self.garment_weights = weights[torso]
        self._torso(points[torso])
        cap = core & (abs(points[:, 0]) > .037) & (points[:, 2] > self.shoulder - .099)
        self.cap_tree = cKDTree(points[cap])
        self.cap_weights = weights[cap]
        self.caps = {sign: ConvexHull(points[cap & (points[:, 0]*sign > 0)]).equations
                     for sign in (-1, 1)}
        face = points[tile(uv, 'Face') | tile(uv, 'Skin')]
        self.head = face[face[:, 2] > j['Head'][2]]
        band = self.head[(self.head[:, 2] > self.eye[2] + .007) & (self.head[:, 2] < self.eye[2] + .030)]
        self.skull_x = float(np.quantile(abs(band[:, 0]), .98))
        self.skull_front = float(np.min(band[:, 1]))
        self.skull_back = float(np.max(band[:, 1]))
        self.hat_y = (self.skull_front + self.skull_back)*.5
        self.skull_y = (self.skull_back - self.skull_front)*.5

    def _torso(self, points):
        rays = np.arange(self.resolution) * (math.tau / self.resolution)
        readings = []
        for level in self.layers:
            ring = points[np.abs(points[:, 2]-level) < .010]
            if len(ring) < 9 or level > self.shoulder + .034:
                if readings:
                    readings.append(readings[-1])
                    continue
                raise ValueError("Missing lower-body calibration on " + self.name)
            center, radius = outline(ring[:, :2], rays)
            readings.append(np.r_[center, radius])
        raw = gaussian_filter1d(np.array(readings), 1.35, axis=0)
        self.centers = raw[:, 0]
        # Pad the periodic axis to keep the zipper line continuous at zero.
        self.radii = np.pad(gaussian_filter1d(raw[:, 1:], 1.15, axis=1, mode='wrap'),
                            ((0, 0), (2, 2)), mode='wrap')

    def torso(self, theta, z, extra=0.):
        theta, z, extra = np.broadcast_arrays(theta, z, extra)
        center = np.interp(z, self.layers, self.centers)
        i = (z - self.layers[0]) / (self.layers[1] - self.layers[0])
        j = (theta % math.tau) * self.resolution / math.tau + 2
        r = map_coordinates(self.radii, np.array([i.ravel(), j.ravel()]),
                            order=1, mode='nearest').reshape(i.shape) + extra
        return np.stack((r * np.sin(theta), center - r * np.cos(theta), z), axis=-1)

    def shoulder_contact(self, points, side, rear, t, margin=.006):
        """Drape straps over the measured hull of the wearer's actual shoulder."""
        original = points.shape
        p = points.reshape(-1, 3)
        t = t.ravel()
        a = smooth(.35, .98, t) * math.pi * .5
        direction = np.stack([np.zeros_like(a), (1 if rear else -1) * np.cos(a), np.sin(a)], axis=1)
        planes = self.caps[side]
        distances = margin - p @ planes[:, :3].T - planes[:, 3]
        projected = direction @ planes[:, :3].T
        step = np.min(np.where(projected > .02, distances / np.maximum(.02, projected), 1.), axis=1)
        step = np.clip(step, -.017*smooth(.76, .98, t), .043)
        p = p + direction * (step*smooth(.42, .66, t))[:, None]
        return p.reshape(original)

    def sleeve(self, sign, levels):
        """Fit each sleeve independently, including the asymmetric forward hands."""
        side = '_L' if sign < 0 else '_R'
        shoulder, forearm, wrist = (self.j[part+side] for part in ('UpperArm', 'Forearm', 'Hand'))
        skin = tile(self.uv, 'Skin')
        fabric = tile(self.uv, 'Upper')
        arm = self.p[(self.arm > .57) & (self.p[:, 0] * sign > 0) & (skin | fabric)]
        layers = np.linspace(wrist[2], shoulder[2], 27)
        raw = []
        for level in layers:
            ring = arm[abs(arm[:, 2] - level) < .016]
            if len(ring) < 4:
                raise ValueError(f"Missing {side} sleeve sample on {self.name}")
            lo, hi = np.quantile(ring[:, :2], [.02, .98], axis=0)
            mid, radius = (hi+lo)*.5, (hi-lo)*.5
            t = (level - wrist[2]) / (shoulder[2]-wrist[2])
            anchor = np.array([np.interp(level, [wrist[2], forearm[2], shoulder[2]],
                                         [wrist[k], forearm[k], shoulder[k]]) for k in range(2)])
            weight = smooth(.65, .95, t)
            mid = mid * (1-weight) + anchor * weight
            radius = np.clip(radius + .006, (.021, .022), (.034, .040))
            raw.append(np.r_[mid, radius])
        profile = gaussian_filter1d(np.array(raw), 1.6, axis=0)
        return np.stack([np.interp(levels, layers, column) for column in profile.T], axis=-1)

    def bind(self, points, section):
        """Close-fitting cloth uses measured cloth weights. Insulated shells bend at joints."""
        n = len(points)
        out = np.zeros((n, len(BONES)), np.float32)
        z = points[:, 2]

        def put(key, value):
            out[:, BONES.index(key)] = value

        if section == 'head':
            put('Head', 1)
        elif section == 'collar':
            neck = smooth(self.shoulder - .019, self.shoulder + .084, z) * .35
            put('Chest', 1-neck)
            put('Neck', neck)
        elif section.startswith('arm'):
            side = section[-2:]
            elbow, hand = self.j['Forearm'+side][2], self.j['Hand'+side][2]
            chest = smooth(self.shoulder - .027, self.shoulder + .075, z) * .66
            lower = 1 - smooth(elbow-.045, elbow+.045, z)
            palm = (1 - smooth(hand-.018, hand+.018, z)) * .58
            put('UpperArm'+side, 1-lower-chest)
            put('Forearm'+side, lower-palm)
            put('Hand'+side, palm)
            put('Chest', chest)
        elif section in ('shell', 'vest'):
            spine = smooth(self.j['Spine'][2] - .074, self.j['Spine'][2] + .074, z)
            chest = smooth(self.j['Chest'][2] - .072, self.j['Chest'][2] + .072, z)
            put('Hips', 1.-spine)
            put('Spine', spine * (1.-chest))
            put('Chest', spine * chest)
            # Use the same leg split as the original pants along the lower hem.
            # Otherwise the rising thigh can poke through a rigid jacket on a step.
            legs = 1 - smooth(self.waist-.078, self.waist+.023, z)
            across = smooth(-.037, .037, points[:, 0])
            out *= (1-legs)[:, None]
            put('Thigh_L', legs * (1-across))
            put('Thigh_R', legs * across)
            if section == 'vest':
                original = self.bind(points, 'cloth')
                distance, index = self.cap_tree.query(points, k=6)
                proximity = np.maximum(.002, distance) ** -2
                cap = np.sum(self.cap_weights[index] * proximity[:, :, None], axis=1) / proximity.sum(1)[:, None]
                attach = smooth(self.shoulder-.008, self.shoulder+.030, z)[:, None]
                original = original * (1.-attach) + cap * attach
                # Follow local shirt deformations at the arm openings.
                amount = smooth(self.shoulder-.096, self.shoulder+.017, z)[:, None]
                out = out * (1-amount) + original * amount
        elif section == 'cloth':
            d, i = self.tree.query(points, k=6)
            w = np.maximum(.002, d) ** -2
            out = np.sum(self.garment_weights[i] * w[:, :, None], axis=1) / w.sum(1)[:, None]
        elif section.startswith('skirt'):
            side = section[-2:]
            leg = 1 - smooth(self.waist-.084, self.waist+.032, z)
            put('Thigh'+side, leg)
            put('Hips', 1.-leg)
            waist = smooth(self.waist-.046, self.waist+.037, z)[:, None]
            out = out * (1-waist) + self.bind(points, 'cloth') * waist
        elif section.startswith('boot'):
            side = section[-2:]
            foot = 1 - smooth(.047, .088, z)
            put('Foot'+side, foot)
            put('Shin'+side, 1-foot)
        else:
            raise ValueError("Unknown binding region " + section)
        return out
