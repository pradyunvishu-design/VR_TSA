"""Profile the five installed venue FBXs against compiled C# results, offline only."""
from __future__ import annotations

import argparse
from itertools import product
import re
from pathlib import Path

import numpy as np
from PIL import Image

from measure_venues import ASSETS, MODELS, PACK, ROOT, anchors, arrival, counts, scene, views, visible, volumes
from plan_cells import TMP, plan
from verify_cells import verify
from check_render_cost import MATTE, bindings, lighting, observe, tracer
from scene_layout import survey


def candidates(frusta, batches):
    """Cross-check optimized support tests by testing all eight box corners independently."""
    low, high, bias = frusta
    planes = low + high
    boxes = np.stack([b.bounds for b in batches.values()])
    mask = visible(frusta, boxes)
    for i, box in enumerate(boxes):
        corners = np.array(list(product(*zip(*box))))
        farthest = (planes @ corners.T).max(2)
        inside = (farthest[:, None, :] + bias >= -1e-5).all(2).any(1)
        assert np.array_equal(mask[:, i], inside)
    return mask.sum(1), mask @ np.array([len(b.faces) for b in batches.values()])


def checks(index, groups, seed=20261230, size=2048):
    """Draw supplemental positions inside the serialized static footprint and the installed art."""
    rng = np.random.default_rng(seed+index)
    survey_ = survey(scene(index))
    positions = rng.uniform([-9.35, -25.7], [9.35, 8.1], (size*4, 2))
    for shape in survey_["items"]:
        x, z, half_x, half_z, u, v = shape["rect"]
        dx, dz = (positions-[x, z]).T
        positions = positions[(np.abs(u*dx+v*dz) > half_x+.24) | (np.abs(-v*dx+u*dz) > half_z+.24)]
    at = np.column_stack((positions[:, 0], np.full(len(positions), .06), positions[:, 1]))
    occupancy = tracer(np.concatenate([obj.vertices[obj.faces, :3] for obj in groups.values()]))
    angle = np.arange(8)*np.pi/4
    disc = np.column_stack((np.cos(angle), np.zeros(8), np.sin(angle))) * .24
    origins = at[:, None, :] + np.vstack([np.zeros(3), disc])
    origins = np.ascontiguousarray(origins.reshape(-1, 3), dtype=np.float32)
    rays = np.zeros_like(origins)
    rays[:, 1] = 1
    distance = occupancy.run(origins, rays, output=1)["tfar"].reshape(-1, 9)
    eyes = at[(distance > 1.7).all(1)][:size]
    assert len(eyes) == size
    eyes[:, 1] = np.tile([1.18, 1.65], size//2)
    yaw, pitch, roll = rng.uniform([-180, -60, -24], [180, 40, 24], (len(eyes), 3)).T
    return (volumes(eyes, yaw, pitch, 70., 16./9),
            volumes(eyes, yaw, pitch, 110., 1., .064, roll))


def shader(groups, points):
    """Evaluate branch eligibility at opaque first hits of the original art."""
    opaque = [b for name, b in groups.items() if not name.startswith("Glass ")]
    tris = np.concatenate([b.vertices[b.faces] for b in opaque])
    finishes = np.rint(tris[:, 0, -1]*(16/255)).astype(int)
    mapped = tris[:, :, 8] > 0
    assert np.all(mapped == mapped[:, :1])
    keys = finishes + 16*mapped[:, 0]
    boxes = np.array([list(product(*zip(*b.bounds))) for b in opaque])
    ray_scene = tracer(np.ascontiguousarray(tris[:, :, :3]))
    histogram = np.zeros(32, np.int64)
    horizontal = np.degrees(2*np.arctan((16/9)*np.tan(np.radians(35))))
    for i, base in enumerate(points):
        eye = base + [0, [1.18, 1.65][i % 2], 0]
        yaw, pitch = np.radians([137.5*i, [-16, 0, 10][i % 3]])
        target = eye + [np.sin(yaw), np.tan(pitch), np.cos(yaw)]
        _, bins = observe((eye, target, horizontal), boxes, ray_scene, keys)
        histogram[:len(bins)] += bins
    combined = histogram[:16] + histogram[16:]
    total = histogram.sum()
    grain = total-combined[[0, 7, 8, 9, 10]].sum()
    paper = combined[[8, 9, 15]].sum()
    light = histogram[16:].sum()
    reflection = total-combined[MATTE].sum()
    return f"{total:,} | {grain/total:.1%} | {paper/total:.1%} | {light/total:.1%} | {reflection/total:.1%}"


def textures(model):
    surface = (PACK/f"{model} Finish.mat").read_text()
    files = [PACK/x for x in ("Surface Grain.png", f"{model} Print.png", f"{model} Bounce.png")]
    for i, file in enumerate(files):
        raw = Path(str(file)+".meta").read_text()
        uid = re.search(r"^guid: ([a-f0-9]{32})$", raw, re.M)[1]
        assert uid in surface and "enableMipMap: 1" in raw and "isReadable: 0" in raw
        with Image.open(file) as source:
            assert source.size == ((1024, 1024) if i == 0 else (2048, 2048))
            assert source.mode == ("RGBA" if i == 0 else "RGB")
        if i == 2:
            for key, value in (("Standalone", 25), ("Android", 48)):
                settings = raw.split("buildTarget: "+key)[1].split("buildTarget:")[0]
                assert "overridden: 1" in settings and f"textureFormat: {value}" in settings
        else:
            assert "textureFormat: -1" in raw and "overridden: 1" not in raw
    return sum(f.stat().st_size for f in files)


def footprint(side, block, bytes_per_block):
    result = 0
    while side:
        result += ((side+block-1)//block)**2 * bytes_per_block
        side //= 2
    return result/2**20


def table(name, heads, rows):
    return ["## "+name, "", "| " + " | ".join(heads) + " |", "|"+"---|"*len(heads),
            *("| " + x + " |" for x in rows), ""]


def metrics(model, label, values):
    d0, t0, d1, t1 = values
    return (f"{model} | {label} | {d0.mean():.1f} → {d1.mean():.1f} | {t0.mean():,.0f} → {t1.mean():,.0f} | "
            f"{1-t1.mean()/t0.mean():.1%} | {np.percentile(t0,95):,.0f} → {np.percentile(t1,95):,.0f} | "
            f"{np.mean(t1>t0):.2%} | {max(0, int((t1-t0).max())):,}")


def report():
    bindings()
    original, after, mappings = verify()
    cards, results, shaded, starts, validation, reject = [], [], [], [], [], []
    all_poses, active_poses = [], []
    slot_list = ["# Import slot guide", "",
                 "Each row lists the source batches and triangle counts inside one optimized mesh. "
                 "Names remain stable for the original asset hierarchy. A slot can now hold neighboring geometry. "
                 "Only changed slots appear here.", ""]
    chart = {}
    headings = ["Venue", "Probe", "Draws", "Mean triangles", "Reduction", "p95 triangles",
                "Poses with more triangles", "Largest increase"]
    for i, model in enumerate(MODELS):
        before, proposed = original[model], after[model]
        points = anchors(i)
        assert len(points) == 51
        if model in mappings:
            lines = [f"{name} | " + " · ".join(f"{n} ({count:,})" for n, count in sources.items())
                     for name, sources in mappings[model].items()]
            slot_list += table(model, ["Renderer slot", "Source batches"], lines)
        else:
            rejected, _, _ = plan(before)
        faces = sum(len(b.faces) for b in before.values())
        vertices = sum(len(b.vertices) for b in before.values())
        lights, shadows = lighting(scene(i))
        glass = sum(name.startswith("Glass ") for name in before)
        mesh = (vertices*44+faces*6)/2**20
        cards.append(f"{model} | {len(before)-glass} + {glass} | {vertices:,} | {faces:,} | {mesh:.2f} | "
                     f"{textures(model)/2**20:.2f} | {lights} / {shadows}")
        shaded.append(f"{model} | {shader(before, points)}")
        for kind, stereo in (("Desktop", False), ("Stereo", True)):
            for height in (1.18, 1.65):
                ray = views(points, height, stereo=stereo)
                samples = np.array([*candidates(ray, before), *candidates(ray, proposed)])
                assert samples.shape == (4, 1836)
                d0, t0, d1, t1 = samples
                if model in mappings:
                    assert t1.mean() < .82*t0.mean() and d1.mean() < d0.mean()
                    assert np.percentile(t1, 95) < np.percentile(t0, 95)
                    active_poses.append(samples)
                else:
                    assert np.array_equal(t1, t0) and np.array_equal(d1, d0)
                    reject.append(metrics(model, f"{kind} {height}", (*samples[:2], *counts(ray, rejected))))
                all_poses.append(samples)
                results.append(metrics(model, f"{kind} {height}", samples))

        origin, yaw = arrival(i)
        desktop = volumes(np.array([origin + [0, 1.65, 0]]), [yaw], [0], 70, 16/9)
        d0, t0 = counts(desktop, before)
        d1, t1 = counts(desktop, proposed)
        starts.append(f"{model} | {d0[0]} → {d1[0]} | {t0[0]:,} → {t1[0]:,}")
        for probe, label in zip(checks(i, before), ("Desktop", "Wide stereo")):
            sample = (*candidates(probe, before), *candidates(probe, proposed))
            if model in mappings:
                assert sample[3].mean() < sample[1].mean() and sample[2].mean() < sample[0].mean()
            validation.append(metrics(model, label, sample))
        if i == 0:
            # The first café plan grouped the north bar with overhead fixtures.
            # Its worst upward desk pose added 19,118 candidate faces on this seed.
            previous = checks(i, before, seed=180, size=1024)[0]
            delta = counts(previous, proposed)[1] - counts(previous, before)[1]
            assert delta.max() < 10000
            print("PASS café upward regression • largest increase", delta.max())
        sweeps = views(points, 1.18, stereo=True, headings=72, initial=0, pitches=(0.,))
        chart[model] = np.array([counts(sweeps, group)[1].reshape(-1, 72).mean(0)
                                 for group in (before, proposed)])
        print("PASS", results[-1], flush=True)

    evidence = ["# PULSE venue measurements", "",
                "Offline estimates from Blender FBX reimports and the compiled cell planner. "
                "The arrows compare original and proposed import layouts. Fabrication stays unchanged. "
                "These figures describe only the five venue art files.", ""]
    evidence += table("Installed files",
                      ["Venue", "Opaque + glass", "Vertices", "Triangles", "Mesh MiB", "PNG MiB", "Lights / shadowed"],
                      cards)
    bounce = footprint(2048, 4, 16)
    raw = footprint(2048, 1, 4)
    lo = bounce + footprint(2048, 4, 8) + footprint(1024, 4, 16)
    hi = 2*bounce + footprint(1024, 4, 16)
    evidence += [
        "Mesh estimates use 44 bytes per split vertex and six per triangle. PNG files include the shared "
        "1024² grain sheet in each row. Lights count enabled scene components whose parents are active.", "",
        f"Per venue the 2048² daylight chain uses {bounce:.2f} MiB at BC7 or ASTC 4×4. "
        f"With 8 bpp grain and an automatic print format modeled at 4 or 8 bpp, the three texture chains total "
        f"{lo:.2f} or {hi:.2f} MiB. A four-byte fallback for all three totals "
        f"{2*raw+footprint(1024, 1, 4):.2f} MiB. The import plan keeps these payloads unchanged.", ""]
    evidence += table("First desktop view", ["Venue", "Candidate draws", "Triangles"], starts)
    evidence += table("All route probes", headings, [
        metrics("Four proposed", "29,376 poses", np.concatenate(active_poses, axis=1)),
        metrics("All five", "36,720 poses", np.concatenate(all_poses, axis=1))])
    evidence += table("Routes and incident positions", headings, results)
    evidence += table("Independent floor probes", headings, validation)
    evidence += table("Rejected workshop candidate", headings, reject)
    evidence += table("Opaque first-hit shader paths", ["Venue", "Hits", "Grain", "Print", "Daylight", "Gloss"], shaded)
    evidence += ["The last four percentages overlap. Snow samples both print and fine grain. "
                 "The first-hit probe excludes glass and ignores later occlusion by gameplay elements.", ""]
    return {"Evidence.md": "\n".join(evidence), "SlotMap.md": "\n".join(slot_list),
            "HeadTurns.svg": head_turns(chart)}


def head_turns(chart):
    """Plot the direction sweep as a portable data figure. All four charts share one scale."""
    ink, teal, muted, rule = "#142e36", "#006b60", "#586b75", "#d8e1e2"
    svg = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1120 674" width="1120" height="674">',
           '<title>Candidate triangles during a seated head turn</title>',
           '<desc>Mean art triangles remaining after stereo frustum tests, before and after regrouping. '
           'Each venue is sampled in 72 directions at 51 locations.</desc>',
           '<rect width="1120" height="674" fill="#fafcfb"/>',
           '<g font-family="Helvetica, Arial, sans-serif">']

    def text(x, y, label, size=15, fill=muted, weight=400, anchor="start"):
        svg.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{fill}" font-weight="{weight}" '
                   f'text-anchor="{anchor}">{label}</text>')

    def line(x, y, end, color, width, dash=""):
        svg.append(f'<path d="M{x} {y}H{end}" fill="none" stroke="{color}" stroke-width="{width}"{dash}/>')

    text(40, 45, "Estimated triangles by viewing direction", 28, ink, 700)
    text(40, 75, "Offline model  ·  Seated stereo view  ·  51 locations per venue  ·  No occlusion")
    dashed = ' stroke-dasharray="6 4"'
    line(806, 45, 841, muted, 2.5, dashed)
    text(852, 50, "Original", 16, ink)
    line(941, 45, 976, teal, 3)
    text(987, 50, "Proposed", 16, ink)
    line(40, 97, 1080, rule, 1)
    for index, (model, name) in enumerate((("Switchback", "Switchback"), ("RelayHall", "Relay Hall"),
                                            ("ParcelExchange", "Parcel Exchange"), ("NorthRidge", "North Ridge"))):
        left, top, w, h = 93 + index % 2 * 544, 170 + index // 2 * 246, 440, 138
        original, proposed = chart[model]
        assert max(original.max(), proposed.max()) <= 90000
        text(left, top-28, name, 20, ink, 700)
        text(left+w, top-28, f"{1-proposed.mean()/original.mean():.1%} fewer", 17, teal, 700, "end")
        for level in range(4):
            y = top+h-level*h/3
            line(left, y, left+w, rule, 1)
            text(left-12, y+5, f"{level*30}k" if level else "0", 14, anchor="end")
        for j, label in enumerate(("N", "E", "S", "W", "N")):
            text(left+j*w/4, top+h+24, label, 14, anchor="middle")
        for values, color, dash in ((original, muted, dashed), (proposed, teal, "")):
            samples = np.append(values, values[0])
            xy = " ".join(f"{left+j*w/72:.1f},{top+h-y*h/90000:.1f}" for j, y in enumerate(samples))
            svg.append(f'<polyline points="{xy}" fill="none" stroke="{color}" stroke-width="3" '
                       f'stroke-linejoin="round"{dash}/>')
    line(40, 611, 1080, rule, 1)
    text(40, 645, "North follows the venue survey. Each line shows the mean at 5° intervals. "
         "Fabrication keeps its original layout.")
    return "\n".join([*svg, "</g>", "</svg>", ""])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true", help="write the tables in tmp/venue-performance")
    args = parser.parse_args()
    tables = report()
    for name, content in tables.items():
        if args.preview:
            (TMP/name).write_text(content)
        else:
            assert (ROOT/"Design/PracticeDevelopment/Immersive/VenuePerformance"/name).read_text() == content
    print("PASS analytical profile")
