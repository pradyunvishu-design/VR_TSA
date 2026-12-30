"""Restricted Git snapshots for the practice source register.

Read object IDs from one index listing or a committed tree. Read bytes only for
the named project records, Unity text metadata and serialized dependencies. No
history walk, network, untracked directory walk, media decoding or Unity launch.
"""
from __future__ import annotations

from pathlib import Path
import os
import re
import subprocess

from catalog import UNITY, files, sources
from software import MANIFEST, LOCK, VERSION, TOOLS

ROOT = Path(__file__).resolve().parents[2]
REPORT = "Design/PracticeDevelopment/Immersive/Sources/"
OUTPUTS = ("README.md","files.csv","sources.csv","packages.csv","software.csv")
SCRIPTS = ("catalog.py","software.py","snapshot.py","inventory.py","report.py")
SERIALIZED = (".prefab",".mat",".unity",".asset")
RULES = ["scripts/PracticeSources/"+name for name in SCRIPTS]
REPORTS = [REPORT+name for name in OUTPUTS]
CONTEXT = {path for src in sources.values() for path in (src.original_source,src.evidence)
           if path.startswith(("scripts/","tools/","New Unity Project/","Design/"))}
CONTEXT.update(v[-1] for v in TOOLS)
TEXT = {
    VERSION, LOCK, MANIFEST, "scripts/Places/printwork.py",
    "scripts/CastPipeline/requirements.txt","scripts/RoomCheck/Trail/instrument.py",
    "Design/PracticeDevelopment/Immersive/EventReview.md",
    *(s.evidence for s in sources.values() if s.evidence.endswith("License.txt")),
}
TEXT.update("New Unity Project/"+path+".meta" for path in files)
TEXT.update("New Unity Project/"+path for path in files if path.endswith(SERIALIZED))
ALLOWED_BYTES = TEXT | set(RULES) | set(REPORTS)


def git(*arguments, data=None):
    result = subprocess.run(["git","--no-optional-locks","--no-replace-objects",*arguments],cwd=ROOT,
                            input=data,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,check=False,
                            env=dict(os.environ,GIT_NO_LAZY_FETCH="1",GIT_TERMINAL_PROMPT="0"))
    if result.returncode:
        raise ValueError("Git snapshot unavailable. Check the local checkout and index.")
    return result.stdout


class Snapshot:
    def __init__(self, head=False):
        paths = sorted({UNITY, MANIFEST, LOCK, VERSION, *CONTEXT, *RULES, *REPORTS} |
                       {path for path in TEXT if not path.startswith(UNITY)})
        raw = (git("ls-tree","--full-tree","-rz","HEAD","--",*paths) if head else
               git("ls-files","--stage","-z","--",*paths))
        self.ids = {}
        for row in raw.split(b"\0"):
            if not row:
                continue
            flags, name = row.split(b"\t",1)
            mode, second, third = flags.decode("ascii").split()
            if not head and third != "0":
                raise ValueError("Resolve index conflicts before recording sources")
            if mode not in ("100644","100755"):
                raise ValueError("A linked or nonregular object needs review")
            key = name.decode("utf-8")
            if key in self.ids:
                raise ValueError("Repeated project entry")
            self.ids[key] = third if head else second

    def read(self, keys):
        if not set(keys) <= ALLOWED_BYTES:
            raise ValueError("Unexpected read request, no raw asset names printed")
        if set(keys)-self.ids.keys():
            raise ValueError("Missing required index records")
        paths = sorted(keys)
        request = "".join(self.ids[key]+"\n" for key in paths)
        response = git("cat-file","--batch",data=request.encode("ascii"))
        cursor, data = 0, {}
        for key in paths:
            line = response.index(b"\n",cursor)
            oid, kind, size = response[cursor:line].split()
            if kind!=b"blob" or oid.decode("ascii")!=self.ids[key] or not re.fullmatch(rb"\d+",size):
                raise ValueError("Unable to verify source object")
            first = line+1
            cursor = first+int(size)+1
            if cursor>len(response) or response[cursor-1]!=10:
                raise ValueError("Truncated record")
            data[key] = response[first:cursor-1]
        if cursor!=len(response):
            raise ValueError("Unexpected record count")
        return data
