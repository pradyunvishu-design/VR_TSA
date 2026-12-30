"""Plan import-time venue cells from real air gaps, keeping the same renderer slots.

Prints the small, reviewable C# manifest to scratch on request. Nothing in this script
enables the Unity postprocessor or changes the project.
"""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import hashlib
import heapq

import numpy as np
from scipy.optimize import linear_sum_assignment

from measure_venues import Batch, EDITOR, PACK, MODELS, ROOT, extract, visible, views

# Fabrication is a negative control. Its existing spatial batches already perform well.
OPT_IN = (0, 1, 2, 4)
TMP = ROOT / "tmp/venue-performance"
CATALOG = "VenueCellCatalog.cs"


@dataclass
class Island:
    source: str
    faces: np.ndarray
    low: np.ndarray
    high: np.ndarray


def split(batch, ids, pieces):
    """Cut strictly through air with at least 9 mm to spare after rounding."""
    triangles = batch.vertices[batch.faces[ids], :3]
    low, high = triangles.min(1), triangles.max(1)
    best = None
    if len(ids) >= 48:
        for axis in (0, 2):
            order = np.argsort(low[:, axis], kind="stable")
            start = low[order, axis]
            end = np.maximum.accumulate(high[order, axis])
            width = start[1:] - end[:-1]
            for i in np.flatnonzero(width > .02):
                count = int(i + 1)
                if min(count, len(ids)-count) < 24:
                    continue
                score = float(width[i])**2 * count * (len(ids)-count)
                if best is None or score > best[0]:
                    boundary = round(float(end[i]+start[i+1])*.5, 3)
                    assert end[i]+.009 < boundary < start[i+1]-.009
                    best = score, axis, boundary, order[:count], order[count:]
    if best is None:
        pieces.append(Island(batch.name, ids, low.min(0), high.max(0)))
        return len(pieces)-1
    _, axis, cut, left, right = best
    return (axis, cut, split(batch, ids[left], pieces), split(batch, ids[right], pieces))


def merge(pieces, slots):
    """Agglomerate the cheapest pair until every selected renderer can take one zone."""
    # A generic volume sweep, independent of the evaluation routes. The penalty is a
    # preference for fewer candidate draws, not a conversion from triangles to GPU time.
    probes = np.array([[x, 0, z] for x in (-5.8, -.4, 2.1, 6.7)
                       for z in (5.2, 1.3, -2.4, -5.8, -10.8, -14.7, -19., -22.5)])
    stereo = views(probes, 1.42, stereo=True, headings=10, initial=2., pitches=(-10., 6.))
    # Include steep desktop angles. Otherwise pendants tend to merge with the tables
    # below, drawing much of the furniture when a visitor looks up at the ceiling.
    desk = views(probes, 1.42, stereo=False, headings=10, initial=2., pitches=(-46., 0., 46.))
    desk = (*desk[:2], np.repeat(desk[2], 2, axis=1))
    samples = tuple(np.concatenate([a, b]) for a, b in zip(stereo, desk))
    n = len(pieces)
    low = np.zeros((2*n, 3))
    high = np.zeros_like(low)
    size = np.zeros(2*n, np.int64)
    weight = np.zeros_like(size)
    low[:n], high[:n] = [p.low for p in pieces], [p.high for p in pieces]
    size[:n] = [len(p.faces) for p in pieces]
    groups = [[i] for i in range(n)]
    live = set(range(n))
    queue = []

    def cost(lo, hi, counts):
        candidates = visible(samples, np.stack((lo, hi), axis=1)).sum(0)
        return candidates * (counts + 250)

    def offer(a, b):
        total = size[a]+size[b]
        valid = np.flatnonzero(total*3 <= 65534)
        a, b = a[valid], b[valid]
        combined = cost(np.minimum(low[a], low[b]), np.maximum(high[a], high[b]), total[valid])
        for item in zip(combined-weight[a]-weight[b], a, b):
            heapq.heappush(queue, item)

    weight[:n] = cost(low[:n], high[:n], size[:n])
    left, right = np.triu_indices(n, 1)
    for k in range(0, len(left), 256):
        offer(left[k:k+256], right[k:k+256])
    while len(live) > slots:
        delta, a, b = heapq.heappop(queue)
        if a not in live or b not in live:
            continue
        k = len(groups)
        live.remove(a)
        live.remove(b)
        low[k], high[k] = np.minimum(low[a], low[b]), np.maximum(high[a], high[b])
        size[k] = size[a]+size[b]
        weight[k] = weight[a]+weight[b]+delta
        groups.append(groups[a]+groups[b])
        offer(np.array(sorted(live)), np.full(len(live), k))
        live.add(k)
    return [groups[i] for i in sorted(live)]


def simplify(tree, targets):
    if isinstance(tree, int):
        return targets[tree]
    axis, cut, left, right = tree
    a, b = simplify(left, targets), simplify(right, targets)
    if a == b:
        return a
    if isinstance(a, tuple) and a[0] == axis and a[3] == b:
        return a
    if isinstance(b, tuple) and b[0] == axis and b[2] == a:
        return b
    return axis, cut, a, b


def expression(tree, prefix):
    if isinstance(tree, int):
        return str(tree)
    axis, cut, left, right = tree
    test = f"{'xyz'[axis]} < {cut:g}f"
    a, b = expression(left, prefix+"    "), expression(right, prefix+"    ")
    inline = f"({test} ? {a} : {b})"
    if len(inline) <= 88:
        return inline
    return f"({test}\n{prefix}    ? {a}\n{prefix}    : {b})"


def plan(items):
    """Return expected meshes, import rules and slot-to-source counts."""
    names = sorted(name for name, batch in items.items() if not batch.fixed)
    pieces = []
    trees = [split(items[n], np.arange(len(items[n].faces)), pieces) for n in names]
    clusters = merge(pieces, len(names))
    # Maximize the fraction retained in the named source, then prefer nearby slots.
    counts = np.zeros((len(names), len(names)), np.int64)
    for zone, group in enumerate(clusters):
        for j in group:
            counts[zone, names.index(pieces[j].source)] += len(pieces[j].faces)
    centers = np.array([items[n].bounds.mean(0) for n in names])
    mid = (counts @ centers) / counts.sum(1, keepdims=True)
    separation = np.linalg.norm(mid[:, None, :]-centers[None, :, :], axis=2)
    scores = np.rint(1e6*counts/counts.sum(0)) + (counts > 0)*100000 - np.rint(separation)
    _, assignment = linear_sum_assignment(scores, maximize=True)
    counts = counts[np.argsort(assignment)]
    active = [i for i in range(len(names))
              if counts[i, i] != counts[i].sum() or counts[i, i] != counts[:, i].sum()]
    number = {name: i for i, name in enumerate(active)}
    targets = {j: number[slot] for zone, slot in enumerate(assignment) if slot in active
               for j in clusters[zone]}
    slots = []
    result = dict(items)
    mapping = {}
    for i in active:
        name = names[i]
        before, after = int(counts[:, i].sum()), int(counts[i].sum())
        slots.append((name, before, after, simplify(trees[i], targets)))
        mapping[name] = {names[j]: int(counts[i, j]) for j in np.nonzero(counts[i])[0]}
        vertices, faces, offset = [], [], 0
        for source in mapping[name]:
            obj = items[source]
            selected = [p.faces for j, p in enumerate(pieces) if p.source == source and targets[j] == number[i]]
            index = np.sort(np.concatenate(selected))
            original, ids = np.unique(obj.faces[index].ravel(), return_inverse=True)
            vertices.append(obj.vertices[original])
            faces.append(ids.reshape(-1, 3) + offset)
            offset += len(original)
        result[name] = Batch(name, np.concatenate(vertices), np.concatenate(faces).astype(np.int32))
        assert after == len(result[name].faces) and 3*after <= 65534
    assert sum(len(b.vertices) for b in result.values()) == sum(len(b.vertices) for b in items.values())
    return result, slots, mapping


def catalog(plans):
    rows = [
        "// Generated from the surveyed FBXs by scripts/VenuePerformance/plan_cells.py.",
        "// Each rule returns a zero-based destination slot in the same venue.",
        "namespace First180.Practice.Editor",
        "{",
        "    internal static class VenueCellCatalog",
        "    {",
        "        internal const string Folder = \"Assets/Practice/Resources/Places/\";",
        "        internal static readonly string[] Files =",
        "        {",
        *(f'            Folder + "{MODELS[i]}.fbx",' for i in OPT_IN),
        "        };",
        "",
        "        internal static VenueCellPlan Lookup(string path)",
        "        {",
        "            switch (path)",
        "            {",
    ]
    for i in OPT_IN:
        model = MODELS[i]
        n, slots = plans[i]
        sha = hashlib.sha256((PACK / (model + ".fbx")).read_bytes()).hexdigest()
        rows.append(f'                case Folder + "{model}.fbx":')
        rows.append(f'                    return new VenueCellPlan(path, {n},')
        rows.append(f'                        "{sha}",')
        emit = []
        for k, (name, a, b, tree) in enumerate(slots):
            begin = f'                        /* {k:02} */ new VenueSlot("{name}", {a}, {b}, (x, z) =>'
            prefix = " "*28
            logic = expression(tree, prefix)
            join = " " if len(begin)+len(logic) < 118 else "\n"+prefix
            emit.append(begin + join + logic + ")")
        rows.append(",\n".join(emit) + ");")
    rows.extend(["                default: return null;", "            }", "        }", "    }", "}"])
    return "\n".join(rows) + "\n"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true", help="write the candidate catalog into tmp/venue-performance")
    args = parser.parse_args()
    plans = {}
    for index in OPT_IN:
        source = extract(MODELS[index])
        _, table, _ = plan(source)
        plans[index] = (len(source), table)
    text = catalog(plans)
    if args.preview:
        TMP.mkdir(parents=True, exist_ok=True)
        target = TMP / CATALOG
        target.write_text(text)
        print("Review candidate in", target)
    else:
        assert text == (EDITOR / CATALOG).read_text(), "Source or recipe changed. Review a new preview."
        print("PASS catalog matches all four surveyed source FBXs")
