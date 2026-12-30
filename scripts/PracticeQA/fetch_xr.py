"""Cache exact XR compile dependencies outside the Unity project. Explicit opt-in, no Editor launch."""
from __future__ import annotations

import hashlib
import json
import shutil
import subprocess
import tarfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "tmp/offline-validation/registry"
PACKAGES = ("com.unity.xr.core-utils", "com.unity.xr.management", "com.unity.xr.openxr",
            "com.unity.xr.legacyinputhelpers")


def fetch(url: str, dest: Path) -> None:
    subprocess.run(["curl", "--proto", "=https", "--proto-redir", "=https", "-fsSL",
                    "--max-time", "120", "--retry", "1", url, "--output", str(dest)], check=True)


def cache_packages() -> None:
    CACHE.mkdir(parents=True, exist_ok=True)
    lock = json.loads((ROOT / "New Unity Project/Packages/packages-lock.json").read_text())["dependencies"]
    for name in PACKAGES:
        version = lock[name]["version"]
        folder = CACHE / f"{name}@{version}"
        if (folder / ".verified").exists():
            print(f"Already cached {name} {version}")
            continue
        info = CACHE / (name + ".json")
        fetch("https://packages.unity.com/" + name, info)
        package = json.loads(info.read_text())["versions"][version]["dist"]
        url = package["tarball"]
        if not url.startswith(f"https://download.packages.unity.com/{name}/"):
            raise ValueError(f"Unexpected package location for {name}")
        archive = CACHE / f"{name}-{version}.tgz"
        fetch(url, archive)
        # Registry supplies SHA1 checksums for these versions. Verify the bytes before extraction.
        digest = hashlib.sha1(archive.read_bytes()).hexdigest()
        if digest != package["shasum"]:
            raise ValueError(f"Registry checksum mismatch for {name} {version}")
        with tarfile.open(archive, "r:gz") as src:
            for entry in src:
                path = Path(entry.name)
                if not entry.isfile() or not path.parts or path.parts[0] != "package" or ".." in path.parts:
                    continue
                # Source and definitions only. No package executables or binaries are needed.
                if path.suffix not in (".cs", ".asmdef", ".asmref", ".meta", ".json", ".md", ".txt"):
                    continue
                destination = folder.joinpath(*path.parts[1:])
                destination.resolve().relative_to(folder.resolve())
                destination.parent.mkdir(parents=True, exist_ok=True)
                with src.extractfile(entry) as source, open(destination, "wb") as target:
                    shutil.copyfileobj(source, target)
        (folder / ".verified").write_text(f"{digest}\n")
        print(f"Verified and cached {name} {version}", flush=True)


if __name__ == "__main__":
    cache_packages()
