"""Fault injection against copies of the serialized scene text. Never save over a project."""
import contextlib
import io
from pathlib import Path
import re
import tempfile
import unittest

import check_scenes as scenes


class TestSceneGuard(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.assets = scenes.DEFAULT / "Assets"
        cls.guids = scenes.discover_guids(cls.assets)
        cls.path = cls.assets / "Practice/Scenes/Cafe_Anaphylaxis.unity"
        cls.text = cls.path.read_text()

    def assert_rejected(self, changed: str, message: str):
        self.assertNotEqual(self.text, changed)
        with tempfile.TemporaryDirectory() as tmp:
            fake = Path(tmp) / self.path.name
            fake.write_text(changed)
            with self.assertRaisesRegex(ValueError, message):
                scenes.check_scene(fake, self.guids)

    def test_real_project(self):
        with contextlib.redirect_stdout(io.StringIO()):
            scenes.check(scenes.DEFAULT)

    def test_missing_equipment(self):
        self.assert_rejected(self.text.replace("  actionId: epinephrine\n", "  actionId: water\n", 1),
                             "missing equipment")

    def test_missing_tray_label(self):
        self.assert_rejected(re.sub(r"(^  signs:\n)  - .*?\n", r"\1", self.text, count=1, flags=re.M),
                             "incomplete sign binding")

    def test_missing_hand(self):
        self.assert_rejected(re.sub(r"^  leftHand: .*", "  leftHand: {fileID: 0}", self.text, count=1, flags=re.M),
                             "leftHand")

    def test_unknown_asset(self):
        self.assert_rejected(re.sub(r"  config: (.+)guid: [a-f0-9]+", r"  config: \g<1>guid: " + "b" * 32,
                                    self.text, count=1), "unresolved")

    def test_orphaned_reference(self):
        self.assert_rejected(re.sub(r"^  incidentRoot: .*", "  incidentRoot: {fileID: 542938854101}", self.text,
                                    count=1, flags=re.M), "dangling")

    def test_lost_portal(self):
        self.assert_rejected(self.text.replace("  returnToHub: 1", "  returnToHub: 0"), "return portal")

    def test_lost_venue(self):
        self.assert_rejected(self.text.replace("m_Name: South concourse", "m_Name: East concourse"),
                             "venue anchor")

    def test_wind_ribbon_move(self):
        self.path = self.path.with_name("Trail_Frostbite.unity")
        self.text = self.path.read_text()
        self.assert_rejected(self.text.replace("{x: 3.15, y: 0.64, z: -26.12}", "{x: 3.25, y: 0.64, z: -26.12}"),
                             "wind mount Lookout rail post")

    def test_wind_emitter_missing(self):
        self.path = self.path.with_name("Trail_Frostbite.unity")
        self.text = self.path.read_text()
        self.assert_rejected(self.text.replace("m_Name: Drifting snow outside shelter", "m_Name: Gust", 1),
                             "east and west snow")

    def test_missing_socket(self):
        self.assert_rejected(self.text.replace("  - epinephrine\n", "  - water\n"), "missing targets")


if __name__ == "__main__":
    unittest.main()
