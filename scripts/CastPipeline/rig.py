"""Fit the PULSE practice hierarchy to the supplied rest poses in metres."""
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components, dijkstra
from surface import texcoords

PRACTICE = Path(__file__).resolve().parents[2] / 'New Unity Project' / 'Assets' / 'Practice'
REFERENCE = PRACTICE / 'Characters' / 'PracticeWoman.fbx'
# Name -> (age in years, height in metres), from the supplied Credits.txt.
CAST = {
    "Amara": (34, 1.727), "Olivia": (26, 1.6764), "Sofia": (42, 1.626),
    "Evelyn": (58, 1.651), "Ethan": (28, 1.829), "Marcus": (39, 1.880),
    "Daniel": (52, 1.778), "Maya": (16, 1.626), "Noah": (15, 1.702),
    "Ava": (8, 1.270), "Lucas": (6, 1.168), "Isla": (0.75, 0.711),
}
SIDES = (("_L", -1), ("_R", 1))  # Existing practice animation convention, in Blender axes.
# Shoulder seam positions on the four short-sleeve garments, as a fraction of height.
SHORT_SLEEVES = {"Olivia": .718, "Ethan": .741, "Marcus": .721, "Ava": .690}
BONES = ["Hips", "Spine", "Chest", "Neck", "Head"] + [
    part + side for side, _ in SIDES
    for part in ("Thigh", "Shin", "Foot", "UpperArm", "Forearm", "Hand")
]


def coords(mesh):
    v = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", v)
    return v.reshape(-1, 3)


def edges(mesh):
    e = np.empty(len(mesh.edges) * 2, np.int32)
    mesh.edges.foreach_get("vertices", e)
    return e.reshape(-1, 2)


def loop_indices(mesh):
    i = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", i)
    return i


def smooth(lo, hi, values):
    x = np.clip((values - lo) / (hi - lo), 0, 1)
    return x*x*(3 - 2*x)


def center(points):
    return (points.min(0) + points.max(0)) * .5


def skin_parts(mesh):
    """The source deliberately removes skin under clothing. Separate disconnected hands."""
    e = edges(mesh)
    n = len(mesh.vertices)
    g = csr_matrix((np.ones(len(e)), e.T), shape=(n, n))
    total, labels = connected_components(g, directed=False)
    if total != 3:
        raise ValueError("Resting cast skin must have head/neck and two arm components.")
    return labels != np.bincount(labels).argmax()


def sleeve_influence(mesh, v, outer, short=False):
    """Distances along the fabric avoid capturing a nearby trouser leg in an arm weight."""
    e = edges(mesh)
    g = csr_matrix((np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1), e.T), shape=(len(v), len(v)))
    x, _, z = v.T
    x = abs(x)
    top = np.zeros(len(v), bool)
    loops = loop_indices(mesh)
    slot = np.repeat([p.material_index for p in mesh.polygons], [p.loop_total for p in mesh.polygons])
    top[loops[slot == 0]] = True

    def distance(mask):
        return np.minimum(dijkstra(g, directed=False, indices=np.where(mask)[0], min_only=True), 1)

    torso = distance((x < .047) | ~top)
    # Seed sleeves above the waist. A flared jacket hem can be wider than its
    # sleeves and must never acquire hand weights, especially under the cuff mask.
    arm = distance((x > outer - .008) & (z > .628) & (z < .798) & top)
    influence = smooth(-.042, .10, torso - arm) * smooth(.043, .088, x) * top
    if short:
        # A short sleeve's open boundary follows the moving bicep. Seeding from
        # the exterior alone lets the inside edge drift into the arm on a reach.
        edge_indices = np.empty(len(mesh.loops), np.int32)
        mesh.loops.foreach_get("edge_index", edge_indices)
        boundary = np.zeros(len(v), bool)
        boundary[e[np.bincount(edge_indices, minlength=len(e)) == 1]] = True
        cuff = boundary & top & (x > .079) & (z > .66) & (z < .778)
        if cuff.any():
            influence = np.maximum(influence, (1 - smooth(.014, .059, distance(cuff))) * top)
    return influence


def tuck_underlayers(obj, role, rig):
    """Keep the cut edges of the supplied static meshes beneath moving fabric."""
    if role == 'feet' and rig.infant:
        # The supplied bootie almost touches the leg. Extend its hidden opening
        # into the trouser cuff while preserving the heel and toe silhouette.
        p = coords(obj.data)
        forward = p[:, 1] + np.where(p[:, 0] < 0, -.0104, 0)
        p[:, 1] += .009 * smooth(-.302, -.280, forward)
    elif role == 'skin' and not rig.infant:
        p = coords(obj.data) / rig.height
        arm = skin_parts(obj.data)
        x, _, z = p.copy().T
        lateral = smooth(.042, .084, abs(x)) * (1 - smooth(.839, .862, z)) * ~arm
        p[:, 0] -= np.sign(x) * lateral * .017
        p[:, 2] -= lateral * .021
        if rig.name in SHORT_SLEEVES:
            # Only the open portion tucked under the shirt is narrowed.
            edge = SHORT_SLEEVES[rig.name]
            taper = smooth(edge - .002, edge + .029, z)
            for sign in (-1, 1):
                inside = arm & (x * sign > 0) & (taper > 0)
                if inside.any():
                    core = center(p[inside, :2])
                    p[inside, :2] += .31 * taper[inside, None] * (core - p[inside, :2])
        p *= rig.height
    else:
        return
    obj.data.vertices.foreach_set("co", p.ravel())
    obj.data.update()


def drape_hair(obj, rig):
    """Follow the rear shoulder line with enough room for a fitted outer layer."""
    profiles = {
        'Sofia': [.020, .022, .028, .030, .022, .003, 0.],
        'Maya': [.014, .024, .031, .033, .020, .004, 0.],
        'Olivia': [.0, .0, .0, .011, .007, .002, 0.],
    }
    if rig.name not in profiles:
        return
    p = coords(obj.data) / rig.height
    y, z = p[:, 1], p[:, 2]
    clearance = np.interp(z, [.62, .685, .745, .805, .845, .888, .905], profiles[rig.name])
    p[:, 1] += clearance * smooth(-.010, .015, y)
    obj.data.vertices.foreach_set('co', (p * rig.height).ravel())
    obj.data.update()


class Skeleton:
    def __init__(self, name, objects):
        self.name = name
        self.age, self.height = CAST[name]
        self.infant = name == "Isla"
        self.joints = {}
        skin = next(o.data for o in objects if 'exposed skin' in o.name)
        shirt = next(o.data for o in objects if o.name.startswith(('Outfit', '01 ')))
        legs = next(o.data for o in objects if o.name.startswith(('Outfit', '02 ')))
        eye = next(o.data for o in objects if o.name.startswith("Eye"))
        self.eye = center(self.local(coords(eye)))
        self.eye[0] = abs(self.eye[0])
        uv, ix = texcoords(skin.uv_layers["Source"]), loop_indices(skin)
        self.skin = self.local(coords(skin))
        # Use the preserved MakeHuman UVs as identity-independent landmarks.
        def landmark(u, v):
            return self.skin[ix[np.argmin(np.sum((uv - (u, v)) ** 2, axis=1))]]
        self.lip = (landmark(.91372, .48315) + landmark(.90307, .48317)) / 2
        self.head_ratio = float(self.eye[0] / .030)
        if self.infant:
            self._supine()
        else:
            self._standing(uv, ix, coords(shirt), coords(legs))

    def local(self, points):
        if not self.infant:
            return points
        # Isla remains supine in the FBX. Temporary head-up coordinates are only
        # used to measure and skin her separate infant pose.
        return points[..., [0, 2, 1]] * (1., -1., 1.) + (0., .09, .35)

    def world(self, points):
        if not self.infant:
            return points
        return ((np.asarray(points) - (0., .09, .35)) * (1., -1., 1.))[..., [0, 2, 1]]

    def _standing(self, uv, ix, shirt, legs):
        j, h, child = self.joints, self.height, self.age < 12
        s = shirt / h
        self.outer = np.quantile(abs(s[(s[:, 2] > .78) & (s[:, 2] < .82), 0]), .99)
        shoulder_z = h * (.787 if child else .803)
        hip_z = h * (.487 if child else .517)
        head_z = self.eye[2] - .074 * self.head_ratio
        neck_y = self.eye[1] + .097 * self.head_ratio
        for key, point in {
            "Root": (0, 0, 0), "Hips": (0, -.009*h, hip_z),
            "Spine": (0, -.012*h, hip_z + .076*h), "Chest": (0, -.013*h, h*.689),
            "Neck": (0, neck_y, shoulder_z + .019*h), "Head": (0, neck_y, head_z),
            "AssessmentTarget": (0, self.eye[1] - .049, self.eye[2] - .036),
            "ClothingTarget": (0, -.095*h, .7*h),
        }.items():
            j[key] = np.array(point)
        for side, sign in SIDES:
            shoulder_x = (self.outer - .029) * h
            shell = shirt[(shirt[:, 0]*sign > shoulder_x*.89) & (abs(shirt[:, 2] - shoulder_z) < .017*h)]
            shoulder = np.array((sign*shoulder_x, center(shell)[1], shoulder_z))
            # Both hand charts terminate at the wrist, even with short sleeves.
            hand = self.skin[np.unique(ix[(uv[:, 1] < .20) & (uv[:, 0] > .36) & (uv[:, 0] < .765)])]
            hand = hand[(hand[:, 0]*sign > h*.05) & (hand[:, 2] < .67*h)]
            wrist = center(hand[hand[:, 2] > hand[:, 2].max() - .011*h])
            fingertips = hand[hand[:, 2] < np.quantile(hand[:, 2], .13)].mean(0)
            if side == "_L":
                j["ColdHandTarget"] = wrist + .72*(fingertips-wrist) + (0., -.014, 0.)
            else:
                j["GripTarget_R"] = wrist + .65*(fingertips-wrist)
            elbow = shoulder*.47 + wrist*.53
            elbow += (sign*.013*h, .016*h, 0.)
            j["UpperArm"+side], j["Forearm"+side], j["Hand"+side] = shoulder, elbow, wrist
            j["Thigh"+side] = np.array((sign*.049*h, -.009*h, hip_z))
            for key, height in (("Shin", .269 if child else .281), ("Foot", .055)):
                ring = legs[(legs[:, 0]*sign > 0) & (abs(legs[:, 2]/h - height) < .029)]
                c = center(ring) if len(ring) else np.array([sign*.066*h, -.013*h, height*h])
                j[key+side] = np.array((c[0], c[1], height*h))
        j["WoundTarget"] = j["Forearm_R"]*.76 + j["Hand_R"]*.24 + (.011*h, -.050*h, 0)
        j["UpperArmTarget"] = (j["UpperArm_R"] + j["Forearm_R"])*.5 + (.012*h, -.043*h, 0)
        j["ThighTarget"] = (j["Thigh_R"] + j["Shin_R"])*.5 + (.021, -.091, 0)

    def _supine(self):
        # Fitted to the supplied tucked arms and flexed knees. Never use a walking or clinical clip.
        self.outer = .16
        j = self.joints
        for key, point in {
            "Root": (0, .09, .35), "Hips": (0, -.008, .308), "Spine": (0, -.014, .389),
            "Chest": (0, -.015, .446), "Neck": (0, -.006, .511), "Head": (0, -.01, .552),
            "AssessmentTarget": (0, -.105, .591), "ClothingTarget": (0, -.114, .411),
        }.items():
            j[key] = np.array(point)
        for side, sign in SIDES:
            for key, (x, y, z) in {
                "Thigh": (.045, -.01, .306), "Shin": (.065, -.102, .19),
                "Foot": (.065, -.023, .079), "UpperArm": (.075, -.015, .483),
                "Forearm": (.099, -.037, .384), "Hand": (.065, -.095, .325),
            }.items():
                j[key+side] = np.array((sign*x, y, z))
        j["ColdHandTarget"] = j["Hand_L"]
        j["GripTarget_R"] = np.array((.032, -.128, .322))
        j["WoundTarget"] = j["Forearm_R"]
        j["UpperArmTarget"] = j["UpperArm_R"]
        j["ThighTarget"] = j["Thigh_R"]

    def armature(self):
        """Reuse exact legacy bind rotations, fitting only joint centres. No imported actions."""
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(REFERENCE), use_anim=False)
        imported = set(bpy.context.scene.objects) - before
        rig = next(o for o in imported if o.type == "ARMATURE")
        for o in imported - {rig}:
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.ops.object.select_all(action='DESELECT')
        rig.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        bones = rig.data.edit_bones
        grip = bones.new("GripTarget_R")
        grip.parent = bones["Hand_R"]
        grip.head = Vector(self.world(self.joints["GripTarget_R"]))
        grip.tail = grip.head + Vector((0, -.035, 0))
        grip.use_deform = False
        if set(bones.keys()) != set(self.joints):
            raise ValueError("The PracticeWoman rig hierarchy has changed. Recheck the cast bindings.")
        for b in bones:
            b.use_connect = False
        for b in bones:
            offset = Vector(self.world(self.joints[b.name])) - b.head
            b.translate(offset)
            b.length *= self.height / 1.61
        bpy.ops.object.mode_set(mode='OBJECT')
        # The reference FBX contains a slightly active arm pose even with
        # use_anim=False. Never carry its first frame into the new bind pose.
        for pose in rig.pose.bones:
            pose.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        if self.infant:
            rig.name = "Infant Rig"
        return rig

    def weights(self, obj, role):
        v = self.local(coords(obj.data))
        x, _, z = v.T
        h, j = self.height, self.joints
        w = np.zeros((len(v), len(BONES)), np.float32)

        def add(name, value):
            w[:, BONES.index(name)] += value

        if role == 'hair':
            follow = smooth(j['Neck'][2] - .055*h, j['Head'][2], z)
            add("Head", follow)
            add("Chest", 1 - follow)
        elif role in ('eye', 'brows', 'lashes', 'tongue', 'teeth'):
            add("Head", 1)
        else:
            arms = np.zeros(len(v))
            if role == 'skin':
                arms = skin_parts(obj.data).astype(float)
            elif role == 'sleeve':
                arms[:] = 1.
            elif role == 'outfit':
                arms = sleeve_influence(obj.data, v/h, self.outer, self.name in SHORT_SLEEVES)
            if self.infant and role == 'outfit':
                # Arms curl across the abdomen and do not share the adult side seams.
                arms = np.maximum(arms, smooth(.067, .099, abs(x)) * smooth(.285, .35, z))
            legs = (1 - smooth(j['Hips'][2] - .078*h, j['Hips'][2] + .023*h, z)) * (1 - arms)
            if role == 'feet':
                legs[:] = 1.
            torso = 1 - arms - legs
            for side, sign in SIDES:
                arm = arms * (x*sign > 0)
                elbow = 1 - smooth(-.035*h, .035*h, z - j["Forearm"+side][2])
                wrist = 1 - smooth(-.018*h, .018*h, z - j["Hand"+side][2])
                if self.infant and role == 'skin':
                    arm = arms * (x*sign >= 0)
                    wrist[:] = 1.
                    elbow[:] = 1.
                add("UpperArm"+side, arm*(1-elbow))
                add("Forearm"+side, arm*elbow*(1-wrist))
                add("Hand"+side, arm*elbow*wrist)
                # Blend across cloth spanning both thighs. Preserve independent
                # pant legs once the fabric physically divides below the hip.
                waist = smooth(-.14*h, -.08*h, z-j["Hips"][2])
                leg = legs * ((x*sign >= 0)*(1-waist) + waist*smooth(-.037*h, .037*h, x*sign))
                ankle = smooth(-.022*h, .022*h, j["Foot"+side][2] - z)
                knee = smooth(-.052*h, .052*h, j["Shin"+side][2] - z)
                if role == 'feet':
                    ankle[:] = 1.
                    knee[:] = 1.
                add("Thigh"+side, leg*(1-knee))
                add("Shin"+side, leg*knee*(1-ankle))
                add("Foot"+side, leg*knee*ankle)
            for key, following, width in (("Hips","Spine",.074), ("Spine","Chest",.072),
                                          ("Chest","Neck",.035), ("Neck","Head",.027)):
                pivot = j[following][2]
                blend = smooth(-width*h, width*h, z-pivot)
                if following == "Neck":
                    # Keep broad shoulders planted without pinning the temples or ears.
                    blend *= 1 - smooth(.026*h, .063*h, abs(x)) * (1-smooth(0., .05*h, z-pivot))
                add(key, torso*(1-blend))
                torso *= blend
            add("Head", torso)
        if (w.sum(axis=1) < .001).any():
            raise ValueError(f"Unweighted points in {obj.name}")
        return w / w.sum(axis=1, keepdims=True)


def assign_weights(obj, weights):
    """Quantise to 1/255, then normalize and limit after mesh reduction."""
    for name, column in zip(BONES, weights.T):
        a = np.rint(column * 255).astype(int)
        if not np.any(a):
            continue
        group = obj.vertex_groups.new(name=name)
        for q in np.unique(a):
            if q:
                group.add(np.flatnonzero(a == q).tolist(), float(q / 255), 'REPLACE')
