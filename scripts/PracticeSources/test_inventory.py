"""Run local drift, provenance and privacy checks without writes to Git or project files."""
from __future__ import annotations

import csv
import io
import json
import re
import unittest
from pathlib import Path
from unittest.mock import patch

from catalog import A, CAST, UNITY, sources
from inventory import BARLOW, DISPLAY, PRIVATE, TRAIL_PRINT, Review, compare_and_write, generate, inspect, table
from snapshot import ALLOWED_BYTES, ROOT, REPORT, RULES, Snapshot, TEXT
from software import LOCK, MANIFEST, NOTICES, packages


class Dummy:
    """Independent copy of the test objects. Does not write to the Git index."""
    def __init__(self, snapshot, records):
        self.ids = snapshot.ids.copy()
        self.data = records.copy()

    def read(self, keys):
        if not set(keys) <= TEXT:
            raise AssertionError("Unexpected media read")
        return {key:self.data[key] for key in keys}


class Inventory(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.index=Snapshot()
        cls.data=cls.index.read(TEXT & cls.index.ids.keys())
        cls.outputs=generate(cls.index)
        cls.files={r["file"]:r for r in cls.rows("files.csv")}

    @classmethod
    def rows(cls,key):
        return list(csv.DictReader(io.StringIO(cls.outputs[key].decode())))

    def setUp(self):
        self.sim=Dummy(self.index,self.data)

    def test_one_row_per_tracked_display_asset(self):
        expected={p[len("New Unity Project/"):] for p in self.index.ids
                  if p.startswith(UNITY) and Path(p).suffix.lower() in DISPLAY}
        observed={s for s in self.files if Path(s).suffix.lower() in DISPLAY}
        self.assertTrue(len(self.files)==len(self.rows("files.csv")))
        self.assertTrue(expected==observed)
        self.assertTrue(all(self.files[p]["importer_blob"] for p in observed))

    def test_serialized_links(self):
        ids={r["guid"] for r in self.files.values() if r["guid"]}
        for row in self.files.values():
            self.assertFalse(set(row["serialized_asset_guids"].split())-ids)
            self.assertFalse(set(row["direct_source_inputs"].split())-sources.keys())
        base="Assets/Practice/Art/"
        for path,source in {
            "Field/Materials/Milled asphalt.mat":"asphalt_04",
            "Field/Materials/bench_vice_01 coat.mat":"bench_vice_01",
            "Field/Materials/car-kit palette.mat":"vehicles",
            "Interiors/Materials/Food palette.mat":"food",
            "Interiors/Materials/Furniture palette.mat":"furniture",
        }.items():
            self.assertIn(source,self.files[base+path]["direct_source_inputs"].split())

    def test_source_graph(self):
        def visit(id,chain):
            self.assertNotIn(id,chain)
            self.assertIn(id,sources)
            for upstream in sources[id].inputs.split():
                visit(upstream,chain+[id])
        for key in sources: visit(key,[])
        self.assertTrue(all(row["entry_clearance"]=="Hold for review" for row in self.rows("sources.csv")))
        root="Assets/Practice/Resources/"
        for name in CAST:
            for suffix in (".fbx","_Atlas.png"):
                self.assertEqual(self.files[root+"PulseCast/"+name+suffix]["supplied_master"],name+".blend")
        self.assertEqual(self.files[root+"RookMotion/RookRig.fbx"]["supplied_master"],"Man_Model_2_Bot.blend")

    def test_trail_lettering_requires_matching_pins_and_print(self):
        self.assertEqual(sources["gauge"].inputs, "barlow")
        for key, old in (("scripts/Places/printwork.py",BARLOW),
                         ("scripts/RoomCheck/Trail/instrument.py",b'FONTS["head"]')):
            changed=Dummy(self.index,self.data)
            changed.data[key]=changed.data[key].replace(old,b"changed")
            with self.assertRaises(Review):
                generate(changed)
        self.sim.ids[TRAIL_PRINT]="1"*40
        with self.assertRaises(Review):
            generate(self.sim)

    def test_public_links(self):
        text=self.outputs["README.md"].decode()
        for raw in re.findall(r"\]\(([^)]+)\)",text):
            if raw.startswith("https://"):
                continue
            link=raw.split("#")[0]
            path=(ROOT/REPORT/link).resolve().relative_to(ROOT)
            self.assertTrue((path.parent==(ROOT/REPORT).relative_to(ROOT) and path.name in self.outputs)
                            or (ROOT/path).is_file())
        self.assertFalse(PRIVATE.search(text))

    def test_no_worktree_or_media_reads(self):
        with patch.object(Path, "read_bytes", side_effect=AssertionError), \
             patch.object(Path, "read_text", side_effect=AssertionError):
            self.assertTrue(generate(self.index)==self.outputs)
        for path in ALLOWED_BYTES:
            self.assertFalse(path.endswith((".wav",".jpg",".png",".fbx",".obj",".dylib")))
            self.assertNotIn("PracticeVoice/",path)
        with self.assertRaises(ValueError):
            self.index.read([A+"Resources/PracticeVoice/excluded.wav"])

    def test_report_comparison_uses_staged_bytes(self):
        # Exercise the post-stage mode without writing to a real index.
        staged={name:(ROOT/name).read_bytes() for name in RULES}
        staged.update({REPORT+name:body for name,body in self.outputs.items()})
        self.sim.ids.update({key:"d"*40 for key in staged})
        with patch.object(self.sim,"read",return_value=staged):
            compare_and_write(self.sim,self.outputs,staged=True)
            staged[REPORT+"files.csv"]=b"changed"
            with self.assertRaises(Review):
                compare_and_write(self.sim,self.outputs,staged=True)
            staged[REPORT+"files.csv"]=self.outputs["files.csv"]
            staged[RULES[0]]=b"changed"
            with self.assertRaises(Review):
                compare_and_write(self.sim,self.outputs,staged=True)

    def test_unapproved_audio_suppressed_even_if_tracked(self):
        for path in ("Resources/PracticeVoice/private-marker.wav","Resources/Unreleased/private-marker.ogg"):
            self.sim.ids[A+path]="f"*40
        changed=generate(self.sim)
        self.assertFalse(any(b"private-marker" in doc for doc in changed.values()))
        self.assertTrue(changed["files.csv"]==self.outputs["files.csv"])
        self.assertNotEqual(changed["README.md"],self.outputs["README.md"])

    def test_new_visual_and_unrecognized_format_block_without_path(self):
        for suffix in (".png",".fbx",".ttf",".env",".secret"):
            temp=Dummy(self.index,self.data)
            temp.ids[A+"unapproved-marker"+suffix]="1"*40
            with self.assertRaises(Review) as err:
                generate(temp)
            self.assertNotIn("marker",str(err.exception))

    def test_drift_and_guid_integrity(self):
        key=A+"Resources/PulseWordmark.png"
        self.sim.ids[key]="9"*40
        current=generate(self.sim)
        self.assertNotEqual(self.outputs["files.csv"],current["files.csv"])
        self.assertNotEqual(self.outputs["README.md"],current["README.md"])
        self.sim.data[key+".meta"]=self.sim.data[A+"Resources/RookInstructor.png.meta"]
        with self.assertRaises(Review):
            inspect(self.sim)
        del self.sim.ids[key+".meta"]
        with self.assertRaises(Review):
            inspect(self.sim)

    def test_package_scope_and_notice_versions(self):
        records=list(packages(self.data))
        self.assertTrue({row["package"] for row in records}==
                        (set(json.loads(self.data[LOCK])["dependencies"]) |
                         set(json.loads(self.data[MANIFEST])["dependencies"])))
        self.assertTrue(all(not r["licence_sha256"] or len(r["licence_sha256"])==64 for r in records))
        for key,record in NOTICES.items():
            current=next((r for r in records if r["package"]==key),None)
            if current and (current["locked"],current["locked_source"])==record[:2]:
                self.assertEqual(current["licence_sha256"],record[4])
        altered=json.loads(self.data[LOCK])
        altered["dependencies"]["com.unity.xr.openxr"]["version"]="9.0.0"
        self.sim.data[LOCK]=json.dumps(altered)
        row=next(r for r in packages(self.sim.data) if r["package"]=="com.unity.xr.openxr")
        self.assertFalse(row["licence_sha256"])
        self.assertIn("verify terms",row["status"])

    def test_package_paths_and_formulas_rejected(self):
        for change in ("file:private-marker", "https://invalid.example/private-marker"):
            altered=json.loads(self.data[MANIFEST])
            altered["dependencies"]["com.unity.ugui"]=change
            self.sim.data[MANIFEST]=json.dumps(altered)
            with self.assertRaises(ValueError) as err:
                list(packages(self.sim.data))
            self.assertNotIn("marker",str(err.exception))
        with self.assertRaises(Review):
            table([{"value":"=1+1"}],["value"])


if __name__=="__main__":
    unittest.main()
