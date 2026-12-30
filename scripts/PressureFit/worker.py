"""Native Blender pose reimport for the two PULSE worker cases, in metres."""
from dataclasses import dataclass
from pathlib import Path
import math
import re
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts/CastPipeline'))
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

from build import DEFAULT_OUTPUT
from clearance import clear_torso
from review import clinical_reach, cuff_width, load, pose, wear
from review import CUFF_SIDES, CUFF_RADIUS, CUFF_HEIGHT
from rig import CAST, REFERENCE, coords
from surface import texcoords
from verify_clearance import skin
from verify import section

WARDROBE = DEFAULT_OUTPUT.parent / 'PulseWardrobe'
KIT = DEFAULT_OUTPUT.parent / 'FieldKit'
WORK = ROOT / 'tmp/pressure-fit'
DOC = ROOT / 'Design/PracticeDevelopment/Immersive/PressureFit'
ADULTS = tuple(name for name, (age, _) in CAST.items() if age >= 18)
UP = Vector((0., 0., 1.))
CASES = {2: ('PracticeWoman', 'Road'), 3: ('PracticeWorkshopMan', 'Workshop')}
RUNTIME = ROOT/'New Unity Project/Assets/Practice/Scripts'
PROFILES = {key:tuple(float(v.strip().rstrip('f')) for v in raw.split(','))
            for key,raw in re.findall(r'"(\w+)"\s*=> new SleeveFit\((.*?)\)',
                                      (RUNTIME/'Cast/PulseCastActor.Pressure.cs').read_text())}
assert set(PROFILES) == set(ADULTS)
assert all(len(values)==5 for values in PROFILES.values())


def normal(axis, forward):
    n = forward - axis * axis.dot(forward)
    if n.length_squared < .002:
        n = UP - axis * axis.z
    assert n.length_squared >= .002
    return n.normalized()


def smooth(x):
    x = min(max(float(x),0.),1.)
    return x*x*(3-2*x)


def basis(axis, n):
    # FBX survey points define local Unity XY with +Y along the fitted limb
    # and -Z through the device. The Unity-to-Blender world map reflects one axis.
    return np.column_stack([axis.cross(n), axis, -n])


def look(axis, up):
    z = axis.normalized()
    x = up.cross(z).normalized()
    assert x.length > .99
    return Matrix((x,z.cross(x),z)).transposed().to_quaternion()


def tangent(axis, n, side):
    x = axis.cross(n).normalized()
    return x if x.dot(side) > 0 else -x


@dataclass
class Site:
    middle: Vector
    axis: Vector
    n: Vector
    length: float
    radius: float
    centre: Vector
    toward: Vector
    outward: Vector
    band_radius: float
    upper: bool
    placement: float

    @property
    def pad(self):
        return self.middle + self.n*(self.radius + .004)

    def sleeve_coords(self, points):
        return (points - np.asarray(self.middle)) @ basis(self.axis, self.n)

    def strap_coords(self, points):
        return (points - np.asarray(self.centre)) @ basis(self.toward, self.outward)

    def cover_gap(self, points):
        x, y, z = self.sleeve_coords(points).T
        height = y / self.length
        theta = np.mod(np.arctan2(x, -z), math.tau/CUFF_SIDES) - math.pi/CUFF_SIDES
        radii = self.radius * math.cos(math.pi/CUFF_SIDES) * CUFF_RADIUS
        radial = np.hypot(x,z)*np.cos(theta)
        inside = radial < np.interp(height, CUFF_HEIGHT, radii)
        # Measure along each face of the 18-sided sleeve, including its
        # rounded, capped ends. The facet projection is conservative at edges.
        heights = CUFF_HEIGHT * self.length
        dx, dy = np.diff(radii), np.diff(heights)
        u = radial[:,None] - radii[:-1]
        v = y[:,None] - heights[:-1]
        t = np.clip((u*dx + v*dy)/(dx*dx + dy*dy),0.,1.)
        d = np.hypot(u-t*dx,v-t*dy).min(axis=1)
        return np.where(inside, -d, d)


class Worker:
    def __init__(self, name, case, level=0):
        self.name, self.h, self.case, self.level = name, CAST[name][1], case, level
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.rig, parts = load(DEFAULT_OUTPUT / (name+'.fbx'))
        self.body = parts['Body_LOD'+str(level)]
        for b in parts.values():
            b.hide_render = b != self.body
        self.uniform = wear(self.rig, WARDROBE, name)['Work_LOD'+str(level)]
        self.uniform.hide_render = False
        self.parts = parts
        self.bones = self.rig.pose.bones
        self.forward = self.j('AssessmentTarget') - self.j('Head')
        self.forward.z = 0
        self.forward.normalize()
        fingers = self.j('ColdHandTarget') - self.j('Hand_L')
        self.span = fingers.length
        self.thickness = PROFILES[name][3]*.001
        self.turnout = PROFILES[name][4]*.001
        across = self.j('UpperArm_R') - self.j('UpperArm_L')
        self.palm = look(fingers,across).inverted() @ self.bones['Hand_L'].matrix.to_quaternion()
        source, prefix = CASES[case]
        self.driver, hidden = load(REFERENCE.parent / (source+'.fbx'), True)
        for part in hidden.values():
            part.hide_render = True
        self.actions = {a.name.split('|')[-1][len(prefix):]: a for a in bpy.data.actions
                        if a.name.split('|')[-1].startswith(prefix)}
        self.torso, (self.left, self.right) = skin(self.body)
        self.cut = section(self.body.data, texcoords(self.body.data.uv_layers['ClinicalMask']))
        self.tris = np.array([list(t.vertices) for t in self.body.data.loop_triangles], int)
        self.gear_tris = np.array([list(t.vertices) for t in self.uniform.data.loop_triangles], int)
        self.left_faces = self.tris[np.isin(self.tris, self.left).all(axis=1)]
        self.right_weights = np.zeros(len(self.body.data.vertices))
        self.right_distal = np.zeros_like(self.right_weights)
        self.left_sleeve = np.zeros_like(self.right_weights)
        names = [g.name for g in self.body.vertex_groups]
        for v in self.body.data.vertices:
            self.right_weights[v.index] = sum(g.weight for g in v.groups if names[g.group] in ('UpperArm_R','Forearm_R'))
            self.right_distal[v.index] = sum(g.weight for g in v.groups if names[g.group] in ('Forearm_R','Hand_R'))
            self.left_sleeve[v.index] = sum(g.weight for g in v.groups if names[g.group]=='Forearm_L')
        mask = self.right_weights[self.tris].min(1) > .31
        self.arm_tris = self.tris[mask]

    def j(self, key):
        return self.bones[key].head.copy()

    def point(self, key):
        return np.array(self.j(key))

    def geometry(self):
        deps = bpy.context.evaluated_depsgraph_get()
        return [coords(o.evaluated_get(deps).data) for o in (self.body, self.uniform)]

    def sample(self, clip='Distress', frame=1, support=1., assist=0., baseline=False, sampler=pose):
        """Evaluate in the runtime order. The original pose is available for comparison."""
        sampler(self.rig, self.driver, self.actions[clip], frame)
        across = (self.j('UpperArm_R')-self.j('UpperArm_L')).normalized()
        if baseline:
            clinical_reach(self.rig, self.case, smooth(support))
        else:
            self.present_arm(across,smooth(support))
        clear_torso(self.rig, self.h, 'Work', self.case == 3)
        self.site = self.sites()
        if baseline and assist:
            self.old_assist(smooth(assist))
        if not baseline:
            s = self.site
            s.n = (s.n + tangent(s.axis,s.n,-across)*.63).normalized()
            if s.upper:
                s.outward = (s.outward + tangent(s.toward,s.outward,across)*.60).normalized()
            self.rest_hand(across,smooth(support*1.025))
            if assist:
                self.press(across,smooth(assist))
        bpy.context.view_layer.update()
        return self.site

    def sites(self):
        elbow = self.j('Forearm_R')
        line = self.j('Hand_R') - elbow
        axis = line.normalized()
        amount, span = (.25, .52) if self.case == 3 else (.385, .47)
        middle = elbow + amount*line
        pos = (middle-elbow).length - .0635
        upper = pos < .043 + .019
        toward = (self.j('UpperArm_R') - elbow).normalized() if upper else axis
        pos = .083 if upper else pos
        centre = elbow + toward*pos
        return Site(middle, axis, normal(axis,self.forward), line.length*span,
                    cuff_width(self.h), centre, toward, normal(toward,self.forward),
                    self.h*(.042 if upper else .031), upper, pos)

    def aim(self, root, child, direction, weight):
        centre = self.j(root)
        current = self.j(child) - centre
        if min(current.length_squared, direction.length_squared) < .00001:
            return
        q = current.rotation_difference(direction.normalized())
        if weight < 1.:
            q = Quaternion().slerp(q, weight)
        joint = self.bones[root]
        joint.matrix = Matrix.Translation(centre) @ q.to_matrix().to_4x4() @ Matrix.Translation(-centre) @ joint.matrix
        bpy.context.view_layer.update()

    def reach(self, goal, pole, weight):
        arm, elbow, wrist = [self.j(k) for k in ('UpperArm_L','Forearm_L','Hand_L')]
        delta = goal - arm
        first, second = (elbow-arm).length, (wrist-elbow).length
        d = np.clip(delta.length,abs(first-second)+.001,(first+second)*.985)
        axis = delta.normalized()
        bend = pole - axis*axis.dot(pole)
        if bend.length_squared < .00001:
            bend = elbow-arm-axis*axis.dot(elbow-arm)
        if bend.length_squared < .00001:
            return
        along = (first*first-second*second+d*d)/(2*d)
        across = math.sqrt(max(0,first*first-along*along))
        self.aim('UpperArm_L','Forearm_L',axis*along+bend.normalized()*across,weight)
        self.aim('Forearm_L','Hand_L',goal-self.j('Forearm_L'),weight)

    def old_assist(self, weight, depth=.031, palm_scale=.68):
        arm = self.j('UpperArm_L')
        across = (self.j('UpperArm_R')-arm).normalized()
        length = (self.j('ColdHandTarget') - self.j('Hand_L')).length
        palm = self.site.pad + self.site.n*depth
        reach = (palm-arm).normalized()
        self.reach(palm-reach*(length*palm_scale), -UP+self.forward*.48-across*.58, weight)
        self.aim('Hand_L','ColdHandTarget',palm-self.j('Hand_L'),weight)

    def present_arm(self, side, weight):
        up = (self.j('Neck') - self.j('Hips')).normalized()
        front = side.cross(up).normalized()
        if front.dot(self.forward) < 0:
            front = -front
        self.aim('UpperArm_R','Forearm_R',front*.93-up*.27+side*.34,weight)
        self.aim('Forearm_R','Hand_R',front*.67-up*.63-side*.40,weight)
        if self.case == 2:
            self.aim('Hand_R','GripTarget_R',front*.65-up*.55-side*.30,weight)

    def rotate_hand(self, orientation):
        joint = self.bones['Hand_L']
        joint.matrix = Matrix.Translation(joint.head) @ orientation.to_matrix().to_4x4()
        bpy.context.view_layer.update()

    def rest_hand(self, across, weight):
        s = self.site
        if self.case == 3:
            lateral = tangent(s.axis,s.n,-across)
            lateral = (lateral - s.axis.cross(lateral)*.85).normalized()
            heel = s.axis.cross(lateral)
            end = s.middle + s.axis*(s.length*.5)
            goal = end + (self.thickness+.0072)*s.axis + self.span*(lateral*.673+heel*.385)
            hint = (self.forward - UP*.50 - across*.36).normalized()
            turn = look(-lateral-s.axis*.071,-s.axis-heel*.052) @ self.palm
            arc = self.forward*.18 + s.axis*.15
        else:
            up = (self.j('Neck') - self.j('Hips')).normalized()
            front = across.cross(up).normalized()
            if front.dot(self.forward)<0:
                front = -front
            length = (self.j('UpperArm_L')-self.j('Forearm_L')).length
            goal = self.j('Chest') + length*(front*.95-across*.50-up*.38)
            hint = (front*.65-up*.72-across*.60).normalized()
            turn = look(across*.70+front*.04-up*.35,-front) @ self.palm
            arc = self.forward*.12 - across*.04
        if weight < 1.:
            # Blender's armature space is already local to the actor.
            origin = self.j('UpperArm_L')
            if not hasattr(self, 'opening'):
                start = self.j('Hand_L') - origin
                pole = self.j('Forearm_L') - origin
                self.opening = (start,(pole-pole.project(start)).normalized(),
                                self.bones['Hand_L'].matrix.to_quaternion())
            start, pole, first = self.opening
            begin = origin+start-across*self.turnout + UP*max(0.,self.turnout-.030)
            arc -= across*((self.turnout-.013)*1.5)
            goal = begin.lerp(goal,weight) + arc*math.sin(weight*math.pi)
            if pole.length_squared > .5:
                hint = pole.slerp(hint,weight)
            turn = first.slerp(turn,weight)
        self.reach(goal,hint,1.)
        self.rotate_hand(turn)

    def press(self, across, weight):
        s = self.site
        origin, start = self.j('UpperArm_L'), self.j('Hand_L')
        turn = self.bones['Hand_L'].matrix.to_quaternion()
        delta = s.middle - origin
        direction = (delta-delta.project(s.n)).normalized()
        # The Unity-to-armature conversion reflects one axis.
        heel = (-s.n).cross(direction)
        goal = s.middle+s.n*(s.radius+self.thickness)+self.span*(-direction*.605+heel*.375)
        arc = (s.n*.060+s.axis*.041) if self.case==3 else (s.n*.090-s.axis*.065)
        wrist = start.lerp(goal,weight)+arc*math.sin(weight*math.pi)
        pole = self.j('Forearm_L')-origin
        pole = (pole-pole.project(start-origin)).normalized()
        hint = (-UP+self.forward*.48-across*.58).normalized()
        if pole.length_squared > .5:
            hint = pole.slerp(hint,weight)
        self.reach(wrist,hint,1.)
        self.rotate_hand(turn.slerp(look(direction,-s.n) @ self.palm,weight))

    def seam(self, points):
        a,b,t = self.cut
        edge = points[a]+(points[b]-points[a])*t
        return float(-self.site.cover_gap(edge).max())
