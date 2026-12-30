"""Inspect the managed target matrix after compile.py all. No preview audio is read."""
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[2]
TARGETS=("editor","editor-win","mac","mac-new","quest","win")


def check():
    tracked=subprocess.check_output(["git","ls-files","-z"],cwd=ROOT).decode().split("\0")
    if any("/pulsepreviewspeech/" in ("/"+p.lower()+"/") for p in tracked):
        raise ValueError("A private preview path is in the Git index.")
    probe="tmp/PulsePreviewSpeech/Olivia/test.wav"
    if subprocess.run(["git","check-ignore","-q","--",probe],cwd=ROOT).returncode:
        raise ValueError("The practice preview directory is not ignored.")
    for name in TARGETS:
        lib=ROOT/"tmp"/"offline-validation"/"build"/name/"Assembly-CSharp.dll"
        payload=lib.read_bytes()
        def found(label):
            return label.encode() in payload or label.encode("utf-16le") in payload
        editor=name.startswith("editor")
        if any(found(token)!=editor for token in ("EditorTake","PulsePreviewSpeech")):
            raise ValueError("Unexpected Editor preview inclusion in "+name)
        if not found("PulseAudio/Dialogue/") or found("GEMINI_API_KEY"):
            raise ValueError("Review dialogue path or speech-service reference in "+name)
    print("PASS Editor-only preview markers, team loader in six offline assemblies and private directory ignored.")


if __name__=="__main__":
    check()
