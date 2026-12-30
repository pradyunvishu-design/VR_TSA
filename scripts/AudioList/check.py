"""Check the PULSE practice audio list against Unity source without launching the Editor.

Run with Python 3.10+ from any directory. Read-only. The CSV is the editable source.
No audio is generated. --delivery also checks that each non-optional base WAV is present.
"""
from __future__ import annotations

import argparse
from collections import Counter, defaultdict
import csv
from pathlib import Path
import re
import wave

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "New Unity Project/Assets/Practice"
PULSE = ASSETS / "Resources/PulseAudio"
SHEET = ROOT / "Design/PracticeDevelopment/Immersive/AudioList/Cues.csv"
COLUMNS = ("key filename category scenario description duration_s loop channels variations trigger "
           "priority unity_folder direction recording variant_files source review visual owner status").split()
SCENES = dict(Hub="Training Hub", Cafe="Switchback Coffee", Dining="Relay Hall",
              Parcel="Parcel Exchange", Workshop="Fabrication Workshop", Trail="North Ridge")
GROUPS = dict(Music="Music", Stingers="Stingers", Ambience="Ambience", Person="Patient",
              Tools="Foley", World="Foley", Interface="Interface")
ROOTS = {
    "Music": {"pulse"},
    "Stingers": {"case_end", "results"},
    "Ambience": {"room_"+key.lower() for key in SCENES},
    "World": {"incident_"+key.lower() for key in SCENES if key != "Hub"},
    "Person": {"heartbeat", "breath_rest", "breath_strained", "breath_recovery"},
    "Interface": {"select", "back", "transition", "training_success", "training_retry",
                  "phone_key", "phone_connect"},
}
SPOTS = "Scripts/Acoustics/SoundSpots.cs"
SUFFIX = re.compile(r"[a-z][a-z0-9_]*\.wav")


def check(ok, reason):
    if not ok:
        raise ValueError(reason)


def source(file):
    return (ASSETS / file).read_text(encoding="utf-8-sig")


def scan_local():
    # Direct and conditional keys. Do not treat telemetry events, weather particles
    # or ROOK gestures as audio. Unknown dynamic calls deliberately require review.
    found = defaultdict(set)
    calls = re.compile(r"\b(EmitLocalCue|EmitRecovery|Emit|Cue)\s*\(([^,\n)]*)")
    forwarded = {
        ("Scenarios/ScenarioLayer.cs","EmitLocalCue","cue"),
        ("Scripts/TreatmentManager.cs","EmitLocalCue","cue"),
        ("Scripts/Care/TreatmentManager.Recovery.cs","EmitLocalCue","id"),
        ("Scenarios/Dining/DiningActivity.cs","Cue","motion.sound"),
    }
    for path in sorted(ASSETS.rglob("*.cs")):
        name = path.relative_to(ASSETS).as_posix()
        if name.startswith(("Editor/", "Scripts/RookMotion/")):
            continue
        text = source(name)
        for n, line in enumerate(text.splitlines(),1):
            code = line.split("//",1)[0]
            for match in calls.finditer(code):
                fn, value = match[1], match[2].strip()
                if value.startswith("string ") or (name,fn,value) in forwarded:
                    continue
                if fn=="Emit" and value.startswith("new ParticleSystem."):
                    continue
                names = re.findall(r'"([^"]+)"',value)
                check(names, f"Inspect dynamic audio call in {name} line {n}")
                for key in names:
                    found[key].add(name)
        if name=="Scenarios/Dining/DiningActivity.cs":
            # Move(..., sound) is forwarded at the end of a tray animation.
            for key in re.findall(r'\bMove\([^;]+,\s*"([^"]+)"\s*\);', text):
                found[key].add(name)
    check({"dining.plate","dining.stack","patient.relief","care.thrust","kit.close"}<=found.keys(),
          "Review motion callbacks or conditional key extraction")
    return found


def scan_spots():
    data = defaultdict(list)
    text = source(SPOTS)
    statements = re.findall(r"static readonly SoundSpot\[\] (\w+)\s*=\s*\{(.*?)\};",text,re.S)
    check([s[0] for s in statements] == list(SCENES), "Check room spot groups")
    for room, group in statements:
        rows = re.findall(r'(Bed|Detail)\("([^"]+)",\s*"([^"]+)",\s*([^)]+)\)',group)
        check(len(rows)==len(re.findall(r'\b(?:Bed|Detail)\(',group)),f"Check spot syntax in {room}")
        for kind, feature, key, values in rows:
            args = [value.strip().removesuffix("f") for value in values.split(",")]
            x,y,z,radius,gain = map(float,args[:5])
            check(radius>0 and 0<gain<=1,f"Invalid spot settings for {key}")
            loop = kind=="Bed"
            check(len(args) in ((5,6) if loop else (7,)),f"Check sound spot parameters for {key}")
            stop = not loop or args[-1]=="true"
            cadence = "loop" if loop else f"{args[5]} to {args[6]} s"
            data[key].append((SCENES[room],feature,loop,stop,cadence,x,y,z,radius,gain))
    return data


def plan():
    local = scan_local()
    spots = scan_spots()
    expected = {k:group for group,keys in ROOTS.items() for k in keys}
    for key in local:
        group = ("World" if key.startswith(("cafe_", "dining.", "parcel.", "workshop.", "trail.")) or
                 key=="footstep" else "Person" if key.startswith("patient.") else "Tools")
        check(key not in expected,f"Ambiguous cue {key}")
        expected[key] = group
    for key in spots:
        check(key not in expected,f"Ambiguous spot {key}")
        expected[key] = "Ambience"
    catalog = source("Scripts/ScenarioCatalog.cs")
    check(all(f'location="{place}"' in catalog for place in list(SCENES.values())[1:]),
          "Reconcile location names in ScenarioCatalog")
    return local,spots,expected


def validate(sheet):
    local,spots,expected = plan()
    with sheet.open(encoding="utf-8-sig",newline="") as file:
        records = csv.DictReader(file,strict=True)
        check(records.fieldnames==COLUMNS,"Unexpected CSV header")
        rows = list(records)
    check(all(None not in row and all(v is not None for v in row.values()) for row in rows),
          "Check CSV shape. A row contains extra or missing values.")
    keys = Counter(r["key"] for r in rows)
    check(max(keys.values(),default=0)==1,"Duplicate or missing cue keys")
    check(set(keys)==set(expected),
          f"Missing {sorted(expected.keys()-keys.keys())}, unexpected {sorted(keys.keys()-expected.keys())}")
    names = {}
    for row in rows:
        key = row["key"]
        path = PULSE / expected[key]
        check(all(val.strip() or k=="variant_files" for k,val in row.items()),f"Blank field for {key}")
        check(all(val.strip()[:1] not in ("=", "+", "-", "@") for val in row.values()),
              f"Spreadsheet formula-like text in {key}")
        check(row["category"]==GROUPS[expected[key]],f"Category of {key}")
        zones = row["scenario"].split(" / ")
        check(set(zones) <= set(SCENES.values()) | {"Results", "Hub and all five rooms", "All five rooms"},
              f"Unrecognized location for {key}")
        if key.startswith(("room_", "incident_")):
            check(zones == [SCENES[key.split("_")[1].title()]],f"Check room for {key}")
        check(row["priority"] in ("P0","P1","P2","Optional"),f"Priority of {key}")
        check((row["priority"]=="Optional")== (expected[key]=="Stingers"),f"Stinger rule for {key}")
        check(row["unity_folder"]==path.relative_to(ROOT).as_posix()+"/",f"Folder of {key}")
        files = row["source"].split(" / ")
        check(all(f.startswith(("Scenarios/","Scripts/")) and ".." not in f and (ASSETS/f).is_file()
                  for f in files),f"Source path for {key}")
        if key in local:
            check(local[key]==set(files),f"Check physical sources for {key}. Expected {sorted(local[key])}")
        if key in spots:
            regions = list(dict.fromkeys(s[0] for s in spots[key]))
            check(files==[SPOTS] and row["scenario"].split(" / ")==regions,f"Spot placement of {key}")
            check(all(s[2]==(row["loop"]=="Loop") for s in spots[key]),f"Spot loop of {key}")
        loop = "Loop" if key.startswith(("breath_","room_")) or key in spots and spots[key][0][2] else (
            "Two regions" if key=="pulse" else "One-shot")
        check(row["loop"]==loop,f"Loop type of {key}")
        stereo = key=="pulse" or key.startswith("room_")
        check(row["channels"]==("Stereo" if stereo else "Mono"),f"Channel count of {key}")
        duration, count = float(row["duration_s"]), int(row["variations"])
        check(0<duration<=120 and 1<=count<=9,f"Duration or count for {key}")
        stem = key.replace(".","_")
        extras = [f"{stem}_{i:02d}.wav" for i in range(2,count+1)]
        check(row["filename"]==stem+".wav" and row["variant_files"]==" / ".join(extras),
              f"Inconsistent base or variation names for {key}")
        if key=="pulse":
            frame = 48000 * 60 * 4 // 80
            check(count==1 and duration*48000==32*frame and all(str(v*frame) in row["trigger"]
                  for v in (24,32)), "Music timing no longer matches the two sections")
        for i, name in enumerate([row["filename"], *extras]):
            check(SUFFIX.fullmatch(name) and name not in names, f"Invalid or repeated file {name}")
            names[name] = (path/name,row,i==0 and row["priority"]!="Optional")
    return rows,names,local,spots


def delivery(files,required):
    # Never create folders, clips, imports or metadata. Do not accept the old
    # LocationSound placeholders as delivered student recordings.
    # Separate speech deliveries have their own inventory. Still flag known
    # non-speech filenames placed in the wrong folder or at the top level.
    wavs = {p for p in PULSE.rglob("*")
            if p.is_file() and p.suffix.lower()==".wav" and
            (p.name in files or p.relative_to(PULSE).parts[0] in GROUPS)}
    for p in sorted(wavs):
        check(p.name in files,f"Unexpected file {p.name}")
        path,row,_ = files[p.name]
        check(p.relative_to(ROOT).as_posix()==path.relative_to(ROOT).as_posix(),f"Incorrect folder for {p.name}")
        with wave.open(str(p),"rb") as audio:
            check(audio.getnchannels()==(2 if row["channels"]=="Stereo" else 1),f"Channels of {p.name}")
            check(audio.getframerate()==48000 and audio.getsampwidth() in (2,3) and audio.getnframes()>0,
                  f"Expected 48 kHz, 16- or 24-bit integer PCM for {p.name}")
            if row["key"]=="pulse":
                check(audio.getnframes()==4608000,"Music master must be exactly 96 s at 48 kHz")
            audio.setpos(audio.getnframes()-1)
            check(len(audio.readframes(1))==audio.getsampwidth()*audio.getnchannels(),
                  f"Truncated WAV data for {p.name}")
    missing = sorted(p.name for p,_,base in files.values() if base and p not in wavs)
    print(f"Delivery: {len(wavs)} named WAVs found. {len(missing)} non-optional base files outstanding.")
    if required:
        check(not missing, "Awaiting "+", ".join(missing))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--delivery",action="store_true",help="Fail on missing non-optional base recordings")
    parser.add_argument("--spots",action="store_true",help="Print all configured world positions and playback settings")
    parser.add_argument("--sheet",type=Path,default=SHEET,help="Read a copy of the non-speech cue list")
    args = parser.parse_args()
    rows,files,local,spots = validate(args.sheet)
    print(f"Sheet: {len(rows)} base cues, {len(files)-len(rows)} alternate takes. "
          f"{len(local)} LocalCue keys, {sum(map(len,spots.values()))} sources sharing {len(spots)} clips.")
    print("Priorities:",dict(Counter(row["priority"] for row in rows)))
    delivery(files,args.delivery)
    if args.spots:
        for key, entries in spots.items():
            for zone, feature, _, stop, cadence, x,y,z,radius,volume in entries:
                mode = "fade on onset" if stop else "continue"
                print(f"{key}.wav | {zone} | {feature} | ({x:g}, {y:g}, {z:g}) | {radius:g} m | "
                      f"gain {volume:g} | {cadence} | {mode}")


if __name__ == "__main__":
    try:
        main()
    except (csv.Error, OSError, ValueError, EOFError, wave.Error) as error:
        raise SystemExit(f"Audio list check failed. {error or 'Incomplete WAV header.'}") from None
