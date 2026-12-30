"""Synthetic WAVs only. Run with python3 -B scripts/DialogueList/test_takes.py."""

import unittest
import wave
from pathlib import Path
from tempfile import TemporaryDirectory

from check_takes import verify


class Takes(unittest.TestCase):
    def setUp(self):
        source = TemporaryDirectory()
        self.addCleanup(source.cleanup)
        self.root = Path(source.name)
        self.actor = self.root / "Amara"
        self.actor.mkdir()

    def take(
        self, name="brought.wav", channels=1, rate=48000, bits=16, value=45, frames=7200
    ):
        path = self.actor / name
        with wave.open(str(path), "wb") as w:
            w.setparams((channels, bits // 8, rate, 0, "NONE", "NONE"))
            w.writeframes(value.to_bytes(bits // 8, "little") * frames * channels)
        return path

    def reject(self, reason, **kwargs):
        self.take(**kwargs)
        with self.assertRaisesRegex(ValueError, reason):
            verify(self.root, False, False)

    def test_partial(self):
        self.take()
        self.take("called.wav", bits=24, value=90)
        n, seconds, missing = verify(self.root, False, False)
        self.assertEqual(n, 2)
        self.assertGreater(missing, 0)
        self.assertAlmostEqual(seconds, 0.30)
        with self.assertRaisesRegex(ValueError, "missing"):
            verify(self.root, False, True)

    def test_delivery(self):
        self.reject("mono", channels=2)
        self.reject("48 kHz", rate=24000)
        self.assertEqual(verify(self.root, True, False)[0], 1)
        self.reject("supported", frames=2400)
        self.reject("silent", value=0)
        self.reject("16 or 24", bits=8)
        path = self.take()
        path.write_bytes(path.read_bytes()[:-200])
        with self.assertRaisesRegex(ValueError, "truncated"):
            verify(self.root, False, False)

    def test_names(self):
        self.reject("exact scheduled path", name="Brought.wav")

    def test_duplicate(self):
        self.take()
        self.reject("repeats", name="called.wav")


if __name__ == "__main__":
    unittest.main()
