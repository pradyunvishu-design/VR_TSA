"""Generate or verify a recording checklist from runtime text. Never reads audio."""
from __future__ import annotations

import argparse
import csv
from dataclasses import dataclass
import io
from pathlib import Path
import re
import sys

sys.dont_write_bytecode = True
from directions import ALL, BACKUP, HOLD, READY, ROOMS, notes

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
ASSETS=ROOT/"New Unity Project/Assets"
PRACTICE=ASSETS/"Practice"
CODE=PRACTICE/"Scripts"
DEST=ROOT/"Design/PracticeDevelopment/Immersive/DialogueList"
DIALOGUE="Assets/Practice/Resources/PulseAudio/Dialogue/"
PERFORMERS=("Amara","Daniel","Ethan","Evelyn","Marcus","Olivia","Sofia")
DORMANT={"call_failed","space_failed"}
EXCHANGE="Scripts/Communication/Exchange.cs"
SMALL_TALK="Scripts/SmallTalk/SmallTalkLines.cs"
FIELDS=("key transcript role scenario priority duration_s trigger direction recording turn partner_key filename "
        "unity_folder category description loop channels variations casting stage format priority_group "
        "caption_s source occurrences status").split()
TAKE_FIELDS=["casting","priority","filename","transcript","role","direction","duration_s","status"]+[
    x for x in FIELDS if x not in {"casting","priority","filename","transcript","role","direction","duration_s","status"}
]+["asset_path"]
RANK={"P0":"First pass","P1":"Support","P2":"Atmosphere and fallback","Hold":"Definition only"}
ROLES=(
    {6:"coffee runner",9:"customer heading to the seats",11:"guest with espresso",14:"window guest"},
    {6:"tray runner",9:"guest heading to lunch",11:"diner with a tray",13:"seated diner",14:"lunch companion"},
    {6:"dispatch runner",9:"loading attendant",11:"parcel receiver",7:"shift coordinator",
     8:"delivery driver",14:"booking clerk",15:"driver check-in clerk"},
    {6:"parts runner",9:"floor supervisor",11:"tool inspector",7:"workshop instructor",8:"visiting technician",
     14:"worker checking a bracket",15:"worker comparing the plans"},
    {6:"trail guide",9:"hiker on the ridge",11:"map reader",10:"returning walker",
     13:"walker resting at the lookout",15:"person waiting for a hiker"},
)
LITERAL=re.compile(r'new\s+Reply\s*\(\s*"([a-z0-9_]+)"\s*,\s*"([^"\\\n]+)"\s*\)')
VOID=re.compile(r'new\s+Reply\s*\(\s*""\s*,\s*caption\s*,\s*gesture\s*\)')
PAIR=re.compile(r'new\((\d+),(\d+),[\d.]+f,\s*new Reply\("(ambient_\w+)","[^"]+"\),'
                r'\s*new Reply\("(ambient_\w+)","[^"]+"\)\)')


def require(condition,reason):
    if not condition:
        raise ValueError(reason)


@dataclass
class Line:
    text: str
    source: str
    numbers: list[int]


def catalogue_file(code,src,found):
    # The one nonliteral constructor is the named nonverbal-only Observe method.
    if src==EXCHANGE:
        require(len(VOID.findall(code))==1 and 'new Reply("",caption,gesture)' in code,
                "Review the nonverbal reply constructor.")
        code=VOID.sub("",code)
    declarations=list(re.finditer(r'\bnew\s+Reply\s*\(',code))
    require(not re.search(r'\bReply\s+\w+\s*(?:=>|=)\s*new\s*\(',code),
            "Review target-typed dialogue construction.")
    for match in declarations:
        value=LITERAL.match(code,match.start())
        require(value is not None,"A Reply constructor needs review for dynamic or escaped content.")
        key,text=value.groups()
        require(src in (EXCHANGE,SMALL_TALK),"New source of spoken lines. Review before listing.")
        line=found.setdefault(key,Line(text,src,[]))
        require((line.text,line.source)==(text,src),f"Conflicting transcript or owner for {key}")
        line.numbers.append(code.count("\n",0,match.start())+1)


def catalogue():
    found={}
    for path in sorted(ASSETS.rglob("*.cs")):
        if "Editor" in path.relative_to(ASSETS).parts:
            continue
        code=path.read_text(encoding="utf-8-sig")
        if "Reply" not in code:
            continue
        src=path.relative_to(PRACTICE).as_posix() if PRACTICE in path.parents else ""
        catalogue_file(code,src,found)
    require(len(set(x.text for x in found.values()))==len(found),"Two keys now share one transcript. Review their uses.")
    return found


def roles():
    source=(PRACTICE/SMALL_TALK).read_text().split("static readonly SmallTalkPair[][] Rooms =")[1]
    rooms=source.split("new SmallTalkPair[]")[1:]
    require(len(rooms)==5,"Review the room order.")
    pairs=[]
    for id,room in enumerate(rooms):
        for a,b,first,second in PAIR.findall(room):
            host=ROLES[id][int(a)]
            other=ROLES[id][int(b)]
            pairs.extend(((first,id,host,other,False),(second,id,other,host,True)))
    return pairs


def validate_sources():
    roster=(CODE/"Cast/CastRoster.cs").read_text()
    members=re.findall(r'new CastMember\("([A-Za-z]+)",\s*(\d+),\s*[\d.]+f(,\s*true)?\)',roster)
    adults=tuple(sorted(name for name,age,months in members if int(age)>=(216 if months else 18)))
    require(len(members)==roster.count('new CastMember("') and adults==PERFORMERS,"Review new cast membership.")
    guards={
        "Cast/CastRoster.cs":("Adult => months >= 18 * 12","m.Adult && m != walking[0]"),
        "Communication/Exchange.cs":("gesture==ReplyGesture.Talk","!string.IsNullOrWhiteSpace(key)",".85f+text.Length*.059f"),
        "Communication/RoomTalk.cs":("if (t.Young && line.Voiced) return false;",
            "if (line.Voiced) Line?.Invoke","Exchange.Finished(WitnessDuty.Call,true)",
            "duty is WitnessDuty.None or WitnessDuty.Answer or WitnessDuty.Call",
            "Exchange.Finished(duty,success)",'Notify("The simulated call did not connect.")',
            "DeviceReport.InPouch : DeviceReport.Unknown"),
        "ScenarioRoutine.Reactions.cs":("DutyFinished?.Invoke(w.role, oldDuty, true)",),
        "ScenarioRoutine.Navigation.cs":("DutyFinished?.Invoke(w.role, duty, success)",
            "BeginWalk(w, ContactState.ToDoor)","BeginWalk(w, ContactState.ApproachingSupplies)",
            "BeginWalk(w, ContactState.BringingKit)"),
        "SmallTalk/RoomTalk.SmallTalk.cs":("t.actor.Member.Adult","a.actor.Member.name==b.actor.Member.name",
            "Say(person,line,false)","t.witness.SawIncident"),
        "SmallTalk/SmallTalkPace.cs":("plan.certification &&","OnsetCue.CallFromNearby"),
    }
    for name,parts in guards.items():
        code=(CODE/name).read_text()
        require(all(x in code for x in parts),f"Review casting, stage or delivery guards in {name}")
    room=(CODE/"Communication/RoomTalk.cs").read_text()
    require(room.count("Exchange.Finished(")==2,"Review newly added duty callback.")
    nav=(CODE/"ScenarioRoutine.Navigation.cs").read_text()
    require(nav.count("BeginWalk(w,")==3,"Review additional walking tasks.")
    callbacks=sum(path.read_text().count("DutyFinished?.Invoke(") for path in CODE.glob("ScenarioRoutine*.cs"))
    require(callbacks==2,"Review additional witness callbacks.")


def duration(text,caption):
    # Give a short answer a comfortable minimum. Longer takes can extend the subtitle at runtime.
    beats=len(text.split())/3.3
    pause=.11*(text.count(",")+text.count(". "))+(.23 if "..." in text else 0)
    return round(max(.65,min(caption-.12,beats+pause+.14)),2)


def context(key,state):
    if state==HOLD:
        return "No spoken dispatch"
    if key.startswith("ambient_witness_"):
        return "Certification, before recognition"
    if key.startswith("ambient_"):
        return "Before onset"
    if key=="okay":
        return "Before onset or witness after onset"
    return "After onset"


def tables():
    validate_sources()
    lines=catalogue()
    pairs=roles()
    info=notes(pairs)
    partners={}
    for pos in range(0,len(pairs),2):
        opening,answer=pairs[pos][0],pairs[pos+1][0]
        require(opening!=answer and opening not in partners and answer not in partners,
                "Duplicate conversation turn. Review rehearsal partners.")
        partners[opening]=("Opening",answer,pos)
        partners[answer]=("Answer",opening,pos+1)
    require(set(partners)=={k for k in lines if k.startswith("ambient_") and not k.startswith("ambient_witness_")},
            "Review new background conversation lines.")
    require(info.keys()==lines.keys(),f"Review dialogue directions for {sorted(info.keys()^lines.keys())}")
    require({k for k,v in info.items() if v.status==HOLD}==DORMANT,"Review dormant keys")
    cues=[]
    for key,line in lines.items():
        note=info[key]
        turn,partner,_=partners.get(key,("Standalone","None",0))
        caption=min(6,max(1.8,.85+len(line.text)*.059))
        scenario="All five rooms" if note.rooms==ALL else " / ".join(ROOMS[int(x)] for x in note.rooms)
        cues.append(dict(
            key=key, filename=key+".wav", category="Dialogue", scenario=scenario,
            description=note.description, duration_s=f"{duration(line.text,caption):.2f}", loop="One-shot",
            channels="Mono", variations="0" if note.status==HOLD else "1", trigger=note.trigger,
            priority=note.priority, unity_folder=DIALOGUE+"{CastMember.name}/", direction=note.direction,
            recording=note.recording, transcript=line.text, role=note.role,turn=turn,partner_key=partner,
            casting="Unassigned" if note.status==HOLD else " / ".join(PERFORMERS),
            stage=context(key,note.status), format="48 kHz integer PCM WAV, 16 or 24 bits",
            priority_group=RANK[note.priority], caption_s=f"{caption:.2f}",
            source=line.source+"#L"+",L".join(map(str,line.numbers)),occurrences=str(len(line.numbers)),
            status=note.status))
    cues.sort(key=lambda r:(list(RANK).index(r["priority"]),r["stage"],r["scenario"],
                            partners[r["key"]][2] if r["key"] in partners else -1,r["role"],r["key"]))
    takes=[]
    for actor in PERFORMERS:
        for row in cues:
            if row["status"]==HOLD:
                continue
            folder=DIALOGUE+actor+"/"
            takes.append({**row,"casting":actor,"unity_folder":folder,"asset_path":folder+row["filename"]})
    return cues,takes


def validate(cues,takes):
    index={item["key"]:item for item in cues}
    require(len(index)==len(cues),"Duplicate cue key.")
    for row in cues:
        if row["turn"]=="Standalone":
            require(row["partner_key"]=="None","Unexpected partner for a standalone line.")
            continue
        partner=index.get(row["partner_key"])
        require(partner and partner["partner_key"]==row["key"] and
                {partner["turn"],row["turn"]}=={"Opening","Answer"} and
                partner["scenario"]==row["scenario"],"Dialogue pair does not match.")
    expected={(performer,key) for performer in PERFORMERS for key in index if key not in DORMANT}
    require(len(takes)==len(expected) and {(x["casting"],x["key"]) for x in takes}==expected,
            "Unexpected, missing or repeated performer path.")
    require(len({x["asset_path"].casefold() for x in takes})==len(takes),"Duplicate file name in a performer folder.")
    for take in takes:
        k=take["key"]
        require(take["asset_path"]==DIALOGUE+take["casting"]+"/"+k+".wav","Incorrect path case or extension.")
        require(take["unity_folder"]+take["filename"]==take["asset_path"],"Path mismatch")
        require(take["status"] in (READY,BACKUP) and take["variations"]=="1","Bad recording status")
        require(take["channels"]=="Mono" and take["loop"]=="One-shot" and take["category"]=="Dialogue" and
                take["format"]=="48 kHz integer PCM WAV, 16 or 24 bits","Incorrect audio format")
        require(0<float(take["duration_s"])<=float(take["caption_s"])<=6,"Review target duration")
        for field in set(FIELDS)-{"casting","unity_folder"}:
            require(take[field]==index[k][field],"Performer row differs from the cue sheet.")


def csv_bytes(rows,fields):
    out=io.StringIO(newline="")
    writer=csv.DictWriter(out,fieldnames=fields,lineterminator="\n")
    writer.writeheader()
    for row in rows:
        require(row.keys()==set(fields) and all(v.strip() and not v.lstrip().startswith(("=","+","-","@"))
                and "\n" not in v and "\r" not in v for v in row.values()),"Incomplete or unsafe spreadsheet field")
        writer.writerow(row)
    return out.getvalue().encode("utf-8")


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    mode=parser.add_mutually_exclusive_group()
    mode.add_argument("--write",action="store_true",help="Refresh only the two recording tables.")
    mode.add_argument("--check",action="store_true",help="Read-only comparison, default.")
    parser.add_argument("--paths",action="store_true",help="Also exercise the real C# dispatch with managed doubles.")
    args=parser.parse_args()
    cues,takes=tables()
    validate(cues,takes)
    if args.paths:
        from paths import exercise
        exercise(cues,takes)
    if args.write:
        DEST.mkdir(parents=True,exist_ok=True)
    for name,rows,fields in (("Cues.csv",cues,FIELDS),("Takes.csv",takes,TAKE_FIELDS)):
        dest=DEST/name
        require(dest.resolve()==dest,"Refusing redirected recording list.")
        payload=csv_bytes(rows,fields)
        if args.write:
            dest.write_bytes(payload)
        else:
            require(dest.read_bytes().replace(b"\r\n",b"\n")==payload.replace(b"\r\n",b"\n"),
                    "Review the changes, then refresh "+name)
    print(f"PASS {len(cues)} keys, {len(takes)} possible performer files. No audio reviewed.")
    for priority in RANK:
        active=[x for x in cues if x["priority"]==priority]
        label="no takes" if priority=="Hold" else f"{sum(float(x['duration_s']) for x in active):.1f} target seconds per adult"
        print(f"{priority} / {len(active)} keys, {label}")


if __name__=="__main__":
    try:
        main()
    except (ValueError,KeyError) as exc:
        sys.exit(str(exc))
