"""Generate a safe public-facing review index from Git, with no Unity process.

    python3 -B scripts/PracticeSources/inventory.py --write
    python3 -B scripts/PracticeSources/inventory.py --check
    python3 -B scripts/PracticeSources/inventory.py --check --staged-report

Default input is the stage-zero index. --head selects a committed snapshot.
"""
from __future__ import annotations

import argparse
import csv
from dataclasses import asdict
from hashlib import sha256
from io import StringIO
from pathlib import PurePosixPath
import re
import sys

sys.dont_write_bytecode = True
from catalog import A, PIN, S, UNITY, files, sources
from software import EDITOR, FIELDS, VERSION, TOOLS, TOOL_FIELDS, packages
from snapshot import CONTEXT, OUTPUTS, REPORT, REPORTS, ROOT, RULES, SERIALIZED, TEXT, Snapshot
from report import render

DISPLAY = {".mat",".shader",".obj",".fbx",".prefab",".asset",".unity",".png",".jpg"}
MEDIA = {".wav",".ogg",".aif",".aiff",".mp3",".m4a",".flac"}
OMIT = {".meta",".cs",".py",".txt"}
NOPAIR = {s for s in files if s.endswith((".xml",".gradle"))}
PROJECT = "New Unity Project/"
# Reviewed print-only rebuild. Do not credit a stale PNG solely from a changed generator.
TRAIL_PRINT = A+"Scenarios/Trail/Resources/NorthRidge/RidgeInstruments Print.png"
TRAIL_BLOB = "b8f4b71bb10b1791f80ca14b77aafad587254fc6"
BARLOW = b"7b619d14bc2327509a9ef32b0890f709626f7ecc9ff61191c2a4314c5499d2d9"
GUID = re.compile(rb"^guid:\s*([a-f0-9]{32})\s*$",re.M)
REF = re.compile(rb"\bguid:\s*([a-f0-9]{32})\b")
WRITE_NAMES = ("file","type","in_resources","source_id","supplied_master","direct_source_inputs",
               "guid","git_blob","importer_blob","serialized_asset_guids")
PRIVATE = re.compile(r"(?i)(?:[a-z]:\\|/users/|/home/|/private/|/volumes/|localhost|(?:\bapi[_-]?key|[?&](?:token|sig|key))=|"
                     r"\bAIza[0-9a-z_-]{30,}|\bgh[pousr]_[a-z0-9]{20,}|[\w.+-]+@[\w.-]+\.[a-z]{2,})")


class Review(Exception):
    """Only fixed messages and aggregate counts are allowed in public diagnostics."""


def classify(entries):
    display, withheld, legacy, unsupported = set(), 0, 0, 0
    for name in entries:
        if not name.startswith(UNITY):
            continue
        path = name[len(PROJECT):]
        suffix = PurePosixPath(path).suffix.lower()
        if path in files:
            display.add(path)
        elif suffix in OMIT:
            continue
        elif suffix in MEDIA:
            if path.startswith("Assets/Practice/Resources/PracticeVoice/"):
                legacy += 1
            else:
                withheld += 1
        else:
            unsupported += 1
    if unsupported:
        raise Review(f"{unsupported} unreviewed asset(s). Check the local staged file list and add reviewed public paths only.")
    if not display:
        raise Review("No approved assets in this snapshot.")
    return sorted(display),legacy,withheld


def check_sources(blobs,paths,ids):
    # No author, permission or path inference from repository usernames or file metadata.
    if not re.search(rb"^m_EditorVersion: "+re.escape(EDITOR.encode())+rb"\s*$",blobs[VERSION],re.M):
        raise Review("Review package notices for the new Editor version.")
    pins = blobs[S+"CastPipeline/requirements.txt"].decode().splitlines()
    for k,v in (("bpy","5.3.1"),("numpy","2.6.0"),("scipy","1.18.1"),("Pillow","13.0.0")):
        if k+"=="+v not in pins:
            raise Review("Recheck the changed art toolchain.")
    printer = blobs[S+"Places/printwork.py"]
    if PIN.encode() not in printer or not re.search(
            rb'"head":\s*\("barlowcondensed",\s*"BarlowCondensed-SemiBold\.ttf",\s*"'+BARLOW+rb'"\)',printer):
        raise Review("Review the updated type sources.")
    instrument = blobs[S+"RoomCheck/Trail/instrument.py"].splitlines()
    lettering = [i for i,row in enumerate(instrument,1) if row.strip()==b'family, filename, digest = FONTS["head"]']
    if len(lettering)!=1 or ids.get(TRAIL_PRINT)!=TRAIL_BLOB:
        raise Review("Recheck the Trail print against the verified Barlow source before recording the licence.")
    for code in ("furniture","food","forest","industrial","vehicles"):
        grant = blobs[sources[code].evidence]
        if b"CC0" not in grant or b"Kenney" not in grant:
            raise Review("Review publisher notices before reusing the source mapping.")
    for label in sources.values():
        if set(label.inputs.split())-sources.keys():
            raise Review("Unknown provenance parent.")
    for p in paths:
        if files[p][0] not in sources:
            raise Review("A public file has no matching source.")
    return lettering[0]


def inspect(snapshot):
    paths,legacy,withheld = classify(snapshot.ids)
    if CONTEXT-snapshot.ids.keys():
        raise Review("Required provenance evidence missing. Review staged records.")
    needed = {PROJECT+p+".meta" for p in paths if p not in NOPAIR}
    if needed-snapshot.ids.keys():
        raise Review("An approved Unity file has no importer metadata.")
    blobs = snapshot.read(TEXT & snapshot.ids.keys())
    line = check_sources(blobs,paths,snapshot.ids)
    guid_at, by_guid = {}, {}
    for path in paths:
        if path in NOPAIR:
            continue
        found = GUID.findall(blobs[PROJECT+path+".meta"])
        if len(found)!=1 or found[0] in by_guid:
            raise Review("Duplicate or invalid Unity GUID.")
        by_guid[found[0]]=path
        guid_at[path]=found[0].decode("ascii")
    inventory=[]
    for path in paths:
        key,master = files[path]
        relation=set()
        if path.endswith(SERIALIZED):
            relation={by_guid[uid] for uid in REF.findall(blobs[PROJECT+path]) if uid in by_guid}
            relation.discard(path)
        related=sorted({files[x][0] for x in relation}-{key})
        ext=PurePosixPath(path).suffix.lower()
        if ext not in DISPLAY | MEDIA | {".xml", ".gradle", ".dylib"}:
            raise Review("Unexpected type in path catalogue.")
        inventory.append({
            "file":path, "type":ext[1:],
            "in_resources":"yes" if "Resources" in path.split("/") else "no",
            "source_id":key, "supplied_master":master, "direct_source_inputs":" ".join(related),
            "guid":guid_at.get(path,""), "git_blob":snapshot.ids[PROJECT+path],
            "importer_blob":snapshot.ids.get(PROJECT+path+".meta",""),
            "serialized_asset_guids":" ".join(sorted(guid_at[x] for x in relation)),
        })
    return inventory,list(packages(blobs)),legacy,withheld,line


def table(rows,fields):
    stream=StringIO(newline="")
    writer=csv.DictWriter(stream,fieldnames=fields,lineterminator="\n")
    writer.writeheader()
    for row in rows:
        # Never build spreadsheet formulas from paths or imported fields.
        values=[str(v) for v in row.values()]
        if any(v.lstrip().startswith(("=","+","-","@")) or "\n" in v or "\r" in v for v in values):
            raise Review("Unsafe field withheld.")
        writer.writerow(row)
    return stream.getvalue()


def source_record(row):
    """Evidence scope is independent of competition approval."""
    if row.id=="voice-hold":
        evidence="Terms unresolved"
    elif row.id in {"legacy-font"}:
        evidence="Engine resource"
    elif row.id in {"resting","mh"} or row.id.startswith("original-"):
        evidence="Supplied record. Verify individual rights."
    elif row.licence_record.startswith(("CC0","SIL Open")):
        evidence="Publisher grant on named input"
    else:
        evidence="Project record. Confirm contributors and upstream rights."
    return {**asdict(row),"rights_evidence":evidence,"entry_clearance":"Hold for review"}


def generate(snapshot):
    inventory,package_rows,legacy,withheld,line=inspect(snapshot)
    source_rows=[source_record(sources[code]) for code in sorted(sources)]
    tools=[dict(zip(TOOL_FIELDS,row,strict=True)) for row in TOOLS]
    outputs={
        "files.csv":table(inventory,WRITE_NAMES),
        "sources.csv":table(source_rows,list(source_rows[0])),
        "packages.csv":table(package_rows,FIELDS),
        "software.csv":table(tools,TOOL_FIELDS),
    }
    # A stable fingerprint of reviewed data. It does not identify a branch, a user,
    # a full repository snapshot, or work-in-progress audio.
    digest=sha256("".join(outputs.values()).encode()).hexdigest()
    outputs["README.md"]=render(inventory,package_rows,legacy,withheld,line,digest)
    if set(outputs)!=set(OUTPUTS) or any(PRIVATE.search(text) for text in outputs.values()):
        raise Review("Unapproved content would be included. No outputs written.")
    return {name:text.encode("utf-8") for name,text in outputs.items()}


def compare_and_write(snapshot,outputs,write=False,staged=False):
    if staged:
        if (set(REPORTS)|set(RULES))-snapshot.ids.keys():
            raise Review("Stage the report and generator before comparing index bytes.")
        blobs=snapshot.read(RULES+REPORTS)
        if any((ROOT/path).read_bytes().replace(b"\r\n",b"\n")!=blobs[path].replace(b"\r\n",b"\n") for path in RULES):
            raise Review("Local generator differs from the selected snapshot.")
    folder=ROOT/REPORT
    if folder.resolve()!=folder:
        raise Review("The designated report directory cannot be redirected.")
    if write:
        folder.mkdir(parents=True,exist_ok=True)
    if any((folder/key).is_symlink() for key in outputs):
        raise Review("Refusing redirected report files.")
    stale=[]
    for name,payload in outputs.items():
        if write:
            (folder/name).write_bytes(payload)
            continue
        if staged:
            actual=blobs[REPORT+name]
        else:
            actual=(folder/name).read_bytes().replace(b"\r\n",b"\n") if (folder/name).is_file() else None
        if actual!=payload:
            stale.append(name)
    if stale:
        raise Review("Report differs for "+", ".join(stale)+". Reconcile the snapshot, then regenerate.")


def main():
    args=argparse.ArgumentParser(description=__doc__)
    mode=args.add_mutually_exclusive_group()
    mode.add_argument("--write",action="store_true",help="write only the five local register files")
    mode.add_argument("--check",action="store_true",help="compare against the selected report, default")
    args.add_argument("--head",action="store_true",help="read assets and records at HEAD instead of the index")
    args.add_argument("--staged-report",action="store_true",help="also read report and check generator bytes from the selected snapshot")
    opts=args.parse_args()
    if opts.write and opts.staged_report:
        args.error("Use --staged-report only for verification")
    snapshot=Snapshot(opts.head)
    outputs=generate(snapshot)
    compare_and_write(snapshot,outputs,opts.write,opts.staged_report)
    print(("Updated" if opts.write else "Verified")+" five inventory files against "+("HEAD" if opts.head else "the Git index")+".")
    print("Practice review only. No permission, deployment or student authorship is certified.")


if __name__=="__main__":
    try:
        main()
    except Review as problem:
        sys.exit(str(problem))
    except (ValueError,KeyError,TypeError,UnicodeError,OSError,IndexError):
        sys.exit("Invalid or unavailable record. Check approved package versions, selected Git objects and local report files.")
