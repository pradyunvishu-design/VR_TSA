"""Offline regression checks. No Player, credentials, audio files or network."""
import csv
from io import StringIO
import unittest

from build import (BACKUP, DEST, DIALOGUE, DORMANT, FIELDS, HOLD, PERFORMERS, PRACTICE,
                   TAKE_FIELDS, catalogue_file, csv_bytes, tables, validate)


class DialogueChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cues,cls.takes=tables()

    def test_records_and_required_fields(self):
        required={"filename","category","scenario","description","duration_s","loop","channels","variations",
                  "trigger","priority","unity_folder","direction","recording","key","transcript","role","casting"}
        for name,fields,rows in (("Cues.csv",FIELDS,self.cues),("Takes.csv",TAKE_FIELDS,self.takes)):
            self.assertTrue(required<=set(fields))
            text=(DEST/name).read_text(encoding="utf-8")
            self.assertEqual(list(csv.DictReader(StringIO(text))),rows)
            self.assertFalse(any(marker in text for marker in ("/Users/","C:\\","@gmail.com")))
        self.assertEqual({x["key"] for x in self.cues if x["status"]==HOLD},DORMANT)
        self.assertEqual({x["key"] for x in self.takes if x["status"]==BACKUP},{"injector"})

    def test_every_declared_occurrence_quoted_exactly(self):
        for item in self.cues:
            source,lines=item["source"].split("#L")
            text=(PRACTICE/source).read_text().splitlines()
            self.assertEqual(len(lines.split(",L")),int(item["occurrences"]))
            for number in lines.split(",L"):
                self.assertIn(f'new Reply("{item["key"]}","{item["transcript"]}")',text[int(number)-1])

    def test_every_voice_and_no_reserved_keys(self):
        active={x["key"] for x in self.cues}-DORMANT
        self.assertEqual(set(PERFORMERS),{x["casting"] for x in self.takes})
        for name in PERFORMERS:
            self.assertEqual({DIALOGUE+name+"/"+k+".wav" for k in active},
                             {x["asset_path"] for x in self.takes if x["casting"]==name})

    def test_partner_keys_match_adjacent_turns(self):
        matched=[]
        for n,opening in enumerate(self.cues):
            if opening["turn"]!="Opening":
                continue
            answer=self.cues[n+1]
            self.assertEqual((opening["partner_key"],opening["key"],"Answer",opening["scenario"]),
                             (answer["key"],answer["partner_key"],answer["turn"],answer["scenario"]))
            matched.append(opening["scenario"])
        self.assertEqual({s:matched.count(s) for s in set(matched)},
                         {s:4 for s in ("Switchback Coffee","Relay Hall","Parcel Exchange",
                                         "Fabrication Workshop","North Ridge")})

    def test_unsafe_or_opportunistic_content_rejected(self):
        for raw in ('new Reply(dynamic,text)','new Reply("key",variable)',
                    'new Reply("key",$"value {variable}")','Reply x=new("key","value")',
                    'new Reply("key","one"); new Reply("key","two")'):
            with self.assertRaises(ValueError):
                catalogue_file(raw,"Scripts/SmallTalk/SmallTalkLines.cs",{})
        with self.assertRaises(ValueError):
            catalogue_file('new Reply("key","value")',"Unreviewed.cs",{})
        injected=dict(self.cues[0],transcript="=formula()")
        with self.assertRaises(ValueError):
            csv_bytes([injected],FIELDS)

    def test_routing_and_text_drift_rejected(self):
        first=self.takes[0]
        for change in ({"asset_path":first["asset_path"].lower()},{"casting":"Unapproved"},
                       {"key":"call_failed"},{"transcript":"New words"},{"channels":"Stereo"},
                       {"loop":"Loop"},{"duration_s":"100"}):
            with self.assertRaises(ValueError):
                validate(self.cues,[{**first,**change},*self.takes[1:]])
        with self.assertRaises(ValueError):
            validate(self.cues,self.takes[:-1])
        with self.assertRaises(ValueError):
            validate(self.cues,[first,*self.takes])


if __name__=="__main__":
    unittest.main()
