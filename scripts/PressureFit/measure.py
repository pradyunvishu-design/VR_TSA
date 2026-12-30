"""Fit the rigid hardware to the reimported worker. Quantities are metres except the profile table."""
import math
import numpy as np
from mathutils.bvhtree import BVHTree

from worker import CUFF_HEIGHT, CUFF_RADIUS, CUFF_SIDES, PROFILES, texcoords

# Millimetres in the fitted frame. The axis from elbow to shoulder is Y, +X
# points toward the affected shoulder and -Z points out through the hardware.
def fit(worker):
    x,z,r = np.asarray(PROFILES[worker.name][:3])*.001
    site = worker.site
    direction = worker.j('UpperArm_R')-worker.j('UpperArm_L')
    if site.toward.cross(site.outward).dot(direction) < 0:
        x = -x
    return dict(radius=r,offset=(x,z)) if worker.site.upper else {}


def sleeve_template():
    angles = (np.arange(CUFF_SIDES)/CUFF_SIDES-.5)*math.tau
    profile = np.column_stack([-np.sin(angles),np.cos(angles)])
    rings = (profile[None,:,:]*CUFF_RADIUS[:,None,None]).reshape(-1,2)
    heights = np.repeat(CUFF_HEIGHT,CUFF_SIDES)
    faces = []
    for level in range(1,len(CUFF_RADIUS)):
        for i in range(CUFF_SIDES):
            a,b = level*CUFF_SIDES+i,level*CUFF_SIDES+(i+1)%CUFF_SIDES
            faces += [(a-CUFF_SIDES,b,b-CUFF_SIDES),(a-CUFF_SIDES,a,b)]
    return np.column_stack([rings,heights]),np.asarray(faces)


PROFILE, FACES = sleeve_template()


def sleeve(site):
    side = site.axis.cross(site.n).normalized()
    frame = np.asarray([side*site.radius,site.n*site.radius,site.axis*site.length])
    return PROFILE@frame + np.asarray(site.middle),FACES


def tree(v,f):
    return BVHTree.FromPolygons(v,f,all_triangles=True)


class Patch:
    """Reuse compact triangle indices when evaluating a moving mesh."""
    def __init__(self, faces):
        self.take,remap = np.unique(faces,return_inverse=True)
        self.faces = remap.reshape(-1,3).tolist()

    def __call__(self, points):
        return tree(points[self.take].tolist(),self.faces)


def visible_faces(worker):
    mesh = worker.body.data
    loops = np.array([t.loops[:] for t in mesh.loop_triangles],int)
    visible = texcoords(mesh.uv_layers['WardrobeMask'])[loops,0].min(1)<.5
    if worker.case == 3:
        visible &= texcoords(mesh.uv_layers['ClinicalMask'])[loops,0].min(1)<.24
    return visible


def opposite_arm(worker):
    """Clip the partial triangles at the same UV2 cutoff as the Workshop shader.

    A coarse LOD triangle can span most of the unmasked forearm. Merely testing
    whether one corner survives falsely reports touches beyond the closed end.
    """
    keep = visible_faces(worker) & (worker.right_distal[worker.tris].min(1)>.48)
    faces = worker.tris[keep]
    if worker.case!=3:
        return Patch(faces)
    mesh = worker.body.data
    loops = np.array([tri.loops[:] for tri in mesh.loop_triangles],int)[keep]
    mask = texcoords(mesh.uv_layers['ClinicalMask'])[loops,0]
    inside = mask < .24
    full = inside.all(1)
    triangles = faces[full].tolist()
    first,second,weight = [],[],[]
    for corners,values,shown in zip(faces[~full],mask[~full],inside[~full]):
        polygon = []
        for i in range(3):
            j = (i+1)%3
            if shown[i]:
                polygon.append(corners[i])
            if shown[i]!=shown[j]:
                polygon.append(len(mesh.vertices)+len(first))
                first.append(corners[i])
                second.append(corners[j])
                weight.append((.24-values[i])/(values[j]-values[i]))
        for i in range(1,len(polygon)-1):
            triangles.append([polygon[0],polygon[i],polygon[i+1]])
    clipped = Patch(np.asarray(triangles))
    mix = np.asarray(weight)[:,None]

    def evaluate(vertices):
        extra = vertices[first]+(vertices[second]-vertices[first])*mix
        return clipped(np.concatenate((vertices,extra)))
    return evaluate


def trees(worker, body, gear):
    if not hasattr(worker,'visible'):
        worker.visible = visible_faces(worker)
    active = worker.tris[worker.visible]
    arm = worker.right_weights[active].max(1) > .08
    palm = np.isin(active,worker.left).any(axis=1)
    return {
        'arm':tree(body,active[arm]), 'hand':tree(body,active[palm]),
        'other':tree(body,active[~(arm|palm)]), 'vest':tree(gear,worker.gear_tris),
        'cover':tree(*sleeve(worker.site))
    }


def overlaps(collider, targets):
    return {name:count for name,t in targets.items() if (count:=len(collider.overlap(t)))}


def contacts(instrument, targets):
    return {part:overlap for part in instrument.fitted if (overlap:=overlaps(instrument.tree(part),targets))}
