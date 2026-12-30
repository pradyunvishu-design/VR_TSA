"""Check versioned practice assets for local user paths, including packed Blender data."""
from pathlib import Path
import argparse
import re
import subprocess
import sys
import zlib

ROOT = Path(__file__).resolve().parents[2]
ASSETS = {".png", ".blend", ".fbx", ".webp", ".gif", ".pdf", ".jpeg", ".jpg", ".mp3",
          ".wav", ".ogg", ".glb", ".gltf", ".unity", ".asset", ".mat", ".meta", ".anim",
          ".prefab", ".controller", ".obj", ".dae", ".tga", ".exr", ".cs", ".shader",
          ".hlsl", ".py", ".sh", ".md", ".txt", ".html", ".json", ".csv", ".toml", ".yaml", ".yml",
          ".asmdef", ".mm", ".cpp", ".swift", ".h", ".c", ".uxml", ".uss", ".plist", ".xml"}
DIRECTORY = re.compile(rb"(?:[A-Za-z]:[\\/]+users[\\/]+|/(?:users|home)/)[A-Za-z0-9._~-]+", re.I)
LENGTH = 256 * 1024 * 1024


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def inspect(raw, extension):
    if extension == ".blend":
        if raw.startswith(b"\x28\xb5\x2f\xfd"):
            raw = subprocess.check_output(["zstd", "-qdc"], input=raw)
        elif raw.startswith(b"\x1f\x8b"):
            raw = zlib.decompress(raw, 31)
        if not raw.startswith(b"BLENDER"):
            raise ValueError("Unrecognized Blender file")
    if DIRECTORY.search(raw):
        return False
    # Catch a path in UTF-16LE or BE metadata without expanding a large mesh.
    if any(key.encode("utf-16-le") in raw for key in ("/Users/", "/home/", "\\Users\\", "/users/")):
        if DIRECTORY.search(raw.replace(b"\x00", b"")):
            return False
    return True


def check(base, head):
    # Read the proposed index, not untracked material in concurrent workspaces.
    args = ["diff", "--name-only", "--diff-filter=ACMRT", "-z"]
    args += [base, head] if head else ["--cached", base]
    paths = git(*args).decode().split("\0")
    prefix = (head or "") + ":"
    assets = [p for p in paths if Path(p).suffix.lower() in ASSETS]
    bad = []
    with subprocess.Popen(["git", "cat-file", "--batch"], cwd=ROOT, stdin=subprocess.PIPE,
                          stdout=subprocess.PIPE) as cat:
        try:
            for path in assets:
                if "\n" in path:
                    raise ValueError("Unexpected newline in asset name")
                cat.stdin.write((prefix + path + "\n").encode())
                cat.stdin.flush()
                info = cat.stdout.readline().split()
                if len(info) != 3 or info[1] != b"blob" or int(info[2]) > LENGTH:
                    raise ValueError("Unable to inspect " + path)
                payload = cat.stdout.read(int(info[2]))
                if len(payload) != int(info[2]) or cat.stdout.read(1) != b"\n":
                    raise ValueError("Unexpected Git payload length")
                if not inspect(payload, Path(path).suffix.lower()):
                    bad.append(path)
        finally:
            cat.stdin.close()
    if bad:
        for name in bad:
            print("Local profile path in", name, file=sys.stderr)
        raise SystemExit(1)
    print(f"PASS {len(assets)} changed assets inspected for local profile paths")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="origin/main")
    parser.add_argument("--head", help="Omit to check the Git index")
    options = parser.parse_args()
    check(options.base, options.head)
