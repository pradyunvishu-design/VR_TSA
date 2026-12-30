#!/usr/bin/env python3
"""Replay a managed trace on the original FBX rest poses and inspect contacts."""

import json
from dataclasses import dataclass
from functools import lru_cache
import sys

sys.dont_write_bytecode = True
from cast import OUT, Stage, BRIDGE
import bpy
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
from scipy.spatial.transform import Rotation
from surface import FACE_ORIGIN, FACE_SPAN, atlas_uv, texcoords
from rig import loop_indices


@dataclass
class Pose:
    venue: int
    seed: int
    seat: int
    name: str
    frame: int
    action: str
    strength: float
    face: np.ndarray
    p: np.ndarray
    r: np.ndarray

    @property
    def prop(self):
        return {(0, 0): "book", (0, 1): "mug", (1, 0): "food", (1, 3): "book"}.get((self.venue, self.seat))


def traces(path="seated.tsv"):
    rows = []
    with (OUT / path).open() as f:
        for line in f:
            x = line.split(" ", 6)
            a = np.fromstring(x[6], sep=" ")
            data = a[6:].reshape(-1, 7)
            rows.append(
                Pose(
                    int(x[0]),
                    int(x[1]),
                    int(x[2]),
                    x[3],
                    int(x[4]),
                    x[5],
                    float(a[0]),
                    a[1:6],
                    data[:, :3],
                    Rotation.from_quat(data[:, 3:]).as_matrix(),
                )
            )
    return rows


def book():
    xyz = []
    f = []
    colour = []
    for row in (OUT / "book.obj").read_text().splitlines():
        k, *data = row.split()
        if k == "v":
            xyz.append([float(x) for x in data])
        if k == "g":
            mat = int(data[0])
        if k == "f":
            f.append([int(x) - 1 for x in data])
            colour.append(mat)
    return np.array(xyz)[np.array(f)], np.array(colour)


@lru_cache
def accessory(name):
    if name == "book":
        return book()[0]
    return np.load(OUT / f"prop-{0 if name == 'mug' else 2}.npy")[:, :, :3]


def item(pose):
    return accessory(pose.prop) @ pose.r[1].T + pose.p[1]


def surface(xyz):
    p = xyz.reshape(-1, 3)
    return BVHTree.FromPolygons(p, np.arange(len(p)).reshape(-1, 3), all_triangles=True)


@lru_cache
def station(venue, seat):
    data = np.load(OUT / f"room-{venue}-{seat}.npz")
    return surface(data["triangles"]), data["triangles"], data["labels"][data["key"]]


def angle(a, b):
    return round(
        float(np.degrees(np.arccos(np.clip(np.dot(a, b) / np.linalg.norm(a) / np.linalg.norm(b), -1, 1)))),
        1,
    )


class Replay:
    def __init__(self, name, level=0):
        self.actor = a = Stage(name, level)
        self.names = [
            line.split("\t")[1]
            for line in (OUT / "bones.tsv").read_text().splitlines()
            if line.startswith(name + "\t")
        ]
        self.parent = np.array(
            [self.names.index(a.bones[k].parent.name) if a.bones[k].parent else -1 for k in self.names]
        )
        self.rest = np.array([np.array(a.bones[k].bone.matrix_local) for k in self.names])
        self.pose_basis = BRIDGE @ self.rest[:, :3, :3]
        self.origin = self.rest[:, :3, 3] @ BRIDGE.T
        self.index = {name: i for i, name in enumerate(self.names)}
        self.skin_style = None
        m = a.body.data
        uv = texcoords(m.uv_layers["Atlas"])
        lo, hi = atlas_uv("Face", np.array([[0.0, 0.0], [1.0, 1.0]]))
        local = (uv - lo) / (hi - lo)
        inside = ((local >= 0.0) & (local <= 1.0)).all(1)
        u, v = (local * FACE_SPAN + FACE_ORIGIN).T
        self.lips = np.unique(
            loop_indices(m)[inside & (u > 0.889) & (u < 0.93) & (abs(v - 0.48316) < 0.022)]
        )
        self.hand = []
        headbone = a.body.vertex_groups["Head"].index
        self.head = np.array(
            [p.index for p in m.vertices if any(g.group == headbone and g.weight > 0.6 for g in p.groups)]
        )
        for name in ("Hand_L", "Hand_R"):
            i = a.body.vertex_groups[name].index
            self.hand.append(
                np.array(
                    [p.index for p in m.vertices if any(g.group == i and g.weight > 0.7 for g in p.groups)]
                )
            )

    def apply(self, row):
        a = self.actor
        if self.skin_style != row.venue:
            a.outfit(row.venue, clip=None)
            self.skin_style = row.venue
        poses = row.r[2:]
        locations = row.p[2:]
        local_parent = poses[self.parent].transpose(0, 2, 1)
        local_parent[0] = np.eye(3)
        diff = locations - locations[self.parent]
        diff[0] = locations[0]
        rest = self.origin - self.origin[self.parent]
        rest[0] = self.origin[0]
        offset = (local_parent @ diff[:, :, None])[:, :, 0] - rest
        rot = self.pose_basis.transpose(0, 2, 1) @ local_parent @ poses @ self.pose_basis
        t = (self.pose_basis.transpose(0, 2, 1) @ offset[:, :, None])[:, :, 0]
        m = np.broadcast_to(np.eye(4), (len(rot), 4, 4)).copy()
        m[:, :3, :3] = rot
        m[:, :3, 3] = t
        for k, v in zip(self.names, m):
            a.bones[k].matrix_basis = Matrix(v)
        mesh = a.body.data
        if mesh.shape_keys:
            for k, w in zip(("Speech", "Blink", "GazeLeft", "GazeRight", "Concern"), row.face):
                mesh.shape_keys.key_blocks[k].value = w / 100
        bpy.context.view_layer.update()
        actual = np.array([list(a.bones[k].head) for k in self.names]) @ BRIDGE.T
        error = np.max(abs(actual - locations))
        assert error < 0.0001, (a.name, error)
        return a.geometry() @ BRIDGE.T


def gauge(rows, level=0):
    result = []
    for name in sorted({x.name for x in rows}):
        guest = Replay(name, level)
        a = guest.actor
        handfaces = None
        for x in rows:
            if x.name != name:
                continue
            geometry = guest.apply(x)
            props = x.prop
            project, xyz, labels = station(x.venue, x.seat)
            faces = a.indices["Visible"]
            measures = dict(
                room=x.venue,
                seed=x.seed,
                seat=x.seat,
                name=x.name,
                frame=x.frame,
                state=x.action,
                weight=round(x.strength, 4),
                speech=x.face[0],
                prop=props,
                lowest=round(float(geometry[:, 1].min()), 4),
            )
            head = guest.index["Head"] + 2
            if props:
                pieces = item(x)
                art = surface(pieces)
                hit = project.overlap(art)
                measures["propCollisions"] = sorted({str(labels[i]) for i, j in hit})
                measures["propHits"] = len({j for i, j in hit})
                measures["propCenter"] = [round(float(q), 4) for q in x.p[1]]
                measures["headAngle"] = angle(x.r[head, :, 2], x.p[1] - x.p[head])
                for label, indices in [
                    ("lip", guest.lips),
                    ("left", guest.hand[0]),
                    ("right", guest.hand[1]),
                ]:
                    measures[label] = (
                        round(min(art.find_nearest(t)[-1] for t in geometry[indices]) * 1000, 2)
                        if len(indices)
                        else None
                    )
            if props:
                # Compare actual triangles between the hands and against the
                # face. The two fingers of a cupped grip may otherwise cross.
                if handfaces is None:
                    body = a.indices["Visible"]
                    handfaces = [
                        body[np.any(np.isin(body, ids), axis=1)] for ids in [*guest.hand, guest.head]
                    ]
                left, right, face = [surface(geometry[q]) for q in handfaces]
                measures["handOverlap"] = len(left.overlap(right))
                measures["handFace"] = len(left.overlap(face)) + len(right.overlap(face))
            # The cushion and floor can support a guest. Distinguish contact
            # above seat level and near hands from simple support contact.
            triangles = faces[geometry[faces, 1].max(1) > 0.59]
            body = BVHTree.FromPolygons(geometry, triangles, all_triangles=True)
            hits = project.overlap(body)
            if hits:
                contacted = np.unique(triangles[np.unique([i for j, i in hits])])
                measures["handAtDesk"] = sum(int(len(np.intersect1d(contacted, t))) for t in guest.hand)
                from collections import Counter

                measures["above"] = dict(Counter(str(labels[j]) for j, i in hits))
                body_contact = geometry[triangles[np.unique([i for j, i in hits])]]
                measures["contactTop"] = round(float(body_contact[:, :, 1].max()), 4)
                if x.venue == 0 and x.seat == 1:
                    # The upholstered backrest and table share one venue part.
                    part = xyz[np.unique([j for j, i in hits])]
                    at_table = (
                        (part[:, :, 0].max(1) <= 9.20)
                        & (part[:, :, 1].max(1) > 0.645)
                        & (part[:, :, 1].min(1) < 0.722)
                    )
                    measures["windowTable"] = int(at_table.sum())
            if props:
                collides = art.overlap(body)
                measures["touchFaces"] = len({i for _, i in collides})
                if collides:
                    region = np.unique(triangles[np.array([i for _, i in collides])])
                    measures["clipHead"] = int(np.intersect1d(region, guest.head).size)
                    measures["clippedHands"] = [
                        int(np.intersect1d(region, indices).size) for indices in guest.hand
                    ]
                    measures["beyondHands"] = len(region) - sum(measures["clippedHands"])
                    measures["betweenHands"] = int(len(region))
            result.append(measures)
        print("GUEST", name, len(result), flush=True)
    return result


if __name__ == "__main__":
    import argparse

    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--variant", default="current", choices=["current", "baseline", "quick", "mirror"])
    p.add_argument("--level", default=0, type=int, choices=[0, 1])
    p.add_argument("--interrupt", action="store_true")
    args = p.parse_args()
    if args.variant == "mirror":
        BRIDGE[0, 0] = -1
    filename = args.variant + "-seated.tsv" if args.variant in ("baseline", "mirror") else "seated.tsv"
    if args.interrupt:
        assert args.variant in ("current", "mirror")
        filename = "mirror-interrupt.tsv" if args.variant == "mirror" else "normal-interrupt.tsv"
    rows = traces(filename)
    if args.variant == "quick":
        chosen = [row for row in rows if row.frame in (1, 60, 125, 175) and row.seed == 180]
    else:
        chosen = [
            row
            for row in rows
            if row.prop or (row.venue == 1 and row.seat == 1) or row.frame in (1, 60, 125, 175, 350)
        ]
    suffix = "-interrupt" if args.interrupt else ""
    (OUT / f"{args.variant}{suffix}-{args.level}.json").write_text(
        json.dumps(gauge(chosen, args.level), indent=2)
    )
