"""Compile both symbol states and verify real C# output against Blender, without starting Unity."""
from __future__ import annotations

from collections import Counter
from io import BytesIO
import os
from pathlib import Path
import json
import re
import struct
import subprocess
import tempfile

import numpy as np

from measure_venues import ASSETS, Batch, EDITOR, HERE, MODELS, PACK, extract
from plan_cells import OPT_IN, CATALOG, TMP, catalog, plan
import compile as qa  # scripts/PracticeQA, on the path via check_render_cost


def compile_fixture(directory, env):
    assert qa.VERSION in (qa.DEFAULT_PROJECT/"ProjectSettings/ProjectVersion.txt").read_text()
    assert ASSETS == qa.DEFAULT_PROJECT/"Assets/Practice"
    sources = sorted(EDITOR.glob("*.cs"))
    assert len(sources) == 4

    def compile_files(target, files, refs, defines, executable=False):
        args = ["-target:" + ("exe" if executable else "library"), "-warnaserror+", f'-out:"{target}"']
        if defines:
            args.append("-define:" + ",".join(defines))
        args.extend(f'-r:"{f}"' for f in dict.fromkeys(refs))
        args.extend(f'"{f}"' for f in files)
        # Keep response files under the temporary test directory, including on Windows.
        switches = target.with_suffix(".rsp")
        switches.write_text("\n".join(args) + "\n")
        subprocess.run([*qa.compiler(), f"@{switches}"], cwd=directory, env=env, check=True)

    for target in ("editor", "editor-win"):
        for enabled in (True, False):
            dll = directory/f"{target}_{int(enabled)}.dll"
            flags = qa.BASE + qa.TARGETS[target] + (["PULSE_VENUE_CELLS"] if enabled else [])
            compile_files(dll, sources, qa.references(True), flags)
            assert (b"VenueCellPostprocessor" in dll.read_bytes()) == enabled
    print("PASS warnings-as-errors for Mac and Windows Editor symbols, opt-in on and off")
    test = directory/"VerifyCells.dll"
    refs = list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    compile_files(test, [HERE/"VerifyCells.cs", EDITOR/CATALOG, EDITOR/"VenueCellPlan.cs"], refs, [], True)
    test.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    return test


def guard_sources(mapped_names):
    # SoundSpots records the original artist label as provenance and uses an absolute position.
    # Neither renderer lookup nor dynamics may depend on a rebalanced slot.
    for file in ASSETS.parent.rglob("*.cs"):
        if file.is_relative_to(EDITOR) or file == ASSETS/"Scripts/Acoustics/SoundSpots.cs":
            continue
        text = file.read_text(encoding="utf-8-sig", errors="ignore")
        for name in mapped_names:
            assert name not in text, f"Check new renderer dependency on {name} in {file}"
    required = [EDITOR.with_suffix(".meta"), *(f.with_suffix(".cs.meta") for f in EDITOR.glob("*.cs"))]
    ids = Counter()
    for path in ASSETS.parent.rglob("*.meta"):
        uid = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(errors="ignore"), re.M)
        if uid:
            ids[uid[1]] += 1
    for path in required:
        assert ids[re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(), re.M)[1]] == 1
    guids = {re.search(r"^guid: ([0-9a-f]{32})$", (PACK/(MODELS[i]+".fbx.meta")).read_text(), re.M)[1]
             for i in OPT_IN}
    for pattern in ("*.unity", "*.prefab", "*.asset"):
        for path in ASSETS.parent.rglob(pattern):
            data = path.read_bytes()
            assert not any(uid.encode() in data for uid in guids), f"Check new serialized reference {path}"
    print("PASS protected names, serialized venue references and Unity GUIDs")


def raw_records(data):
    data = np.ascontiguousarray(data).reshape(len(data), -1)
    return data.view(f"V{data[0].nbytes}").ravel()


def repack(source, rng):
    # Exact full-row weld, then shuffle vertex and face order. This is a stress input,
    # not a claim about Unity's specific optimizer or platform vertex packing.
    _, pick, ids = np.unique(raw_records(source.vertices), return_index=True, return_inverse=True)
    order = rng.permutation(len(pick))
    vertices = source.vertices[pick[order]]
    remap = np.argsort(order)[ids]
    faces = remap[source.faces[rng.permutation(len(source.faces))]].astype(np.int32)
    return Batch(source.name, vertices, faces)


def transfer(rows, fixture, directory, env):
    data = BytesIO()
    for _, _, slots, _ in rows:
        for selected in slots:
            data.write(struct.pack("<i", len(selected)))
            for mesh in selected.values():
                name = mesh.name.encode()
                data.write(struct.pack("<i", len(name)))
                data.write(name)
                data.write(struct.pack("<i", len(mesh.vertices)))
                data.write(mesh.vertices.astype("<f4", copy=False).tobytes())
                data.write(struct.pack("<i", mesh.faces.size))
                data.write(mesh.faces.astype("<i4", copy=False).tobytes())

    result = subprocess.run([str(qa.DOTNET), str(fixture), str(qa.DEFAULT_PROJECT)],
                            cwd=directory, input=data.getvalue(), stdout=subprocess.PIPE, env=env, check=True)
    stream = BytesIO(result.stdout)

    def read(kind, width, unit):
        (count,) = struct.unpack("<i", stream.read(4))
        return np.frombuffer(stream.read(count * unit * 4), dtype=kind).reshape(-1, width)

    actual = {}
    for model, expected, variants, _ in rows:
        result = dict(expected)
        for v, selected in enumerate(variants):
            vertices = 0
            for name in selected:
                mesh = Batch(name, read("<f4", 14, 14), read("<i4", 3, 1))
                before = expected[name]
                assert len(mesh.vertices) < 65535 and np.isfinite(mesh.vertices).all()
                assert mesh.faces.min() == 0 and mesh.faces.max() == len(mesh.vertices)-1
                assert np.unique(mesh.faces).size == len(mesh.vertices)
                assert np.array_equal(mesh.bounds, before.bounds)
                vertices += len(mesh.vertices)
                if not v:
                    assert before.vertices.tobytes() == mesh.vertices.tobytes(), name
                    assert before.faces.tobytes() == mesh.faces.tobytes(), name
                    result[name] = mesh
                else:
                    assert np.array_equal(np.sort(raw_records(before.vertices[before.faces])),
                                          np.sort(raw_records(mesh.vertices[mesh.faces]))), name
            assert vertices == sum(len(group.vertices) for group in selected.values())
        actual[model] = result
    assert stream.read() == b""
    return actual


def verify():
    tmp = TMP.resolve()
    tmp.mkdir(exist_ok=True, parents=True)
    rows, plans, original = [], {}, {}
    rng = np.random.default_rng(180)
    for index, model in enumerate(MODELS):
        items = extract(model)
        original[model] = items
        if index not in OPT_IN:
            continue
        expected, table, mapping = plan(items)
        selected = {name: items[name] for name in mapping}
        assert all(not obj.fixed for obj in selected.values())
        variants = [selected, {name: repack(mesh, rng) for name, mesh in selected.items()}]
        plans[index] = len(items), table
        rows.append((model, expected, variants, mapping))
    assert catalog(plans) == (EDITOR/CATALOG).read_text(), "FBX, cut or catalog mismatch"
    guard_sources({name for _, _, _, table in rows for name in table})
    with tempfile.TemporaryDirectory(dir=tmp) as work:
        env = dict(qa.environment(), DOTNET_CLI_HOME=work, DOTNET_ROOT=str(qa.NETSDK), TMPDIR=work)
        directory = Path(work)
        fixture = compile_fixture(directory, env)
        actual = transfer(rows, fixture, directory, env)
    mappings = {model: table for model, _, _, table in rows}
    for model, src in original.items():
        after = actual.setdefault(model, src)
        assert src.keys() == after.keys()
        assert all((obj is after[name]) for name, obj in src.items() if obj.fixed)
        if model in mappings:
            # Check the actual union of oriented triangle payloads independently of assignment.
            def payloads(groups):
                return np.sort(raw_records(np.concatenate([
                    groups[n].vertices[groups[n].faces] for n in mappings[model]
                ])))
            assert np.array_equal(payloads(src), payloads(after)), model
    print("PASS exact indexed payloads, oriented face multisets and zero extra vertices")
    return original, actual, mappings


if __name__ == "__main__":
    verify()
