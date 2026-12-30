"""Desktop rehearsal. Unity XYZ metres, Y up. Scratch files stay out of Assets."""
from pathlib import Path
import csv
from io import StringIO
import json
import re
import sys

sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
SCRIPTS=ROOT/"New Unity Project/Assets/Practice/Scripts"
DOC=ROOT/"Design/PracticeDevelopment/Immersive/CareLens"
WORK=ROOT/"tmp/lens-care-study"

PARTS=tuple((kind,int(i),int(seed)) for kind,i,seed in re.findall(
    r"new\(RecordingKind\.(Prepare|Coach|Assessment),(\d),(\d+)",
    (SCRIPTS/"Showcase/RecordingRun.cs").read_text()))
assert len(PARTS)==6 and set(i for _,i,_ in PARTS)==set(range(5))

# Eye XYZ offset from the actor's feet. Keep the two focus heights identical
# in both comparisons. The assisted stance is measured on the floor.
DINER={
    "backblows":(1.21,(-.78,1.52,.47),(.78,1.52,.47)),
    "thrusts":(1.08,(-.23,1.52,.85),(.90,1.22,.47))
}
ACTIONS=(("epinephrine",),("backblows","thrusts"),("pressure","tourniquet"),
         ("pressure","tourniquet"),("shelter","protect"))
FOV=56


def temp(name):
    WORK.mkdir(exist_ok=True,parents=True)
    result=WORK/name
    assert result.resolve()==result
    return result


def cases():
    return json.loads(temp("roster.json").read_text())


def table(name,rows,write):
    stream=StringIO(newline="")
    printer=csv.DictWriter(stream,fieldnames=tuple(rows[0]),lineterminator="\n")
    printer.writeheader()
    printer.writerows(rows)
    path=DOC/(name+".csv")
    assert path.resolve()==path
    if write:
        DOC.mkdir(parents=True,exist_ok=True)
        path.write_bytes(stream.getvalue().encode())
    else:
        assert path.read_text()==stream.getvalue(),"Review "+path.name


def assert_framing():
    view=(SCRIPTS/"Showcase/RecordingView.cs").read_text()
    for snippet in (
        "Vector3.Cross(Vector3.up,front)",
        "Vector3 raw=actor ? actor.Facing : -person.forward;",
        "stance=person.position+front*1.45f+Vector3.Cross(Vector3.up,front)*.20f+Vector3.up*1.49f",
        "focus=Vector3.Lerp(care.ReferencePoint(0,CheckArea.Chest),care.ReferencePoint(0,CheckArea.Face),.36f);",
        "stance=person.position-.47f*front-(abdominal?.90f:.78f)*right+",
        "Vector3.up*(abdominal?1.22f:1.52f)",
        "focus=person.position+Vector3.up*(abdominal?1.08f:1.21f)",
        "var offset=part.place==2 ? near : front*2.35f+Vector3.up*1.52f;",
        'return Position("arrival",lead+offset,lead+Vector3.up*1.19f,54);',
        'return Position("assessment",stance,focus,53);',
        "var band=Vector3.ProjectOnPlane(worker.BandNormal,Vector3.up);",
        "if (float.IsFinite(band.sqrMagnitude) && band.sqrMagnitude>.05f)",
        "flat=band.normalized;",
        "reach=.76f;",
        "rise=.42f;",
        'float rise=cue.item=="epinephrine"?.58f:.34f;',
        "float reach=.98f;",
        "stance=target+flat*reach+Vector3.up*rise;",
        "focus=target+Vector3.up*.035f;",
        "Position(cue.item,stance,focus,56)"
    ):
        assert snippet in view,("Recheck desktop offsets",snippet)
    mount=(SCRIPTS/"Cast/PulseCastStage.cs").read_text()
    assert "view.transform.localRotation = source.transform.localRotation;" in mount
    assert "view.transform.localPosition = source.transform.localPosition;" in mount
    check=(SCRIPTS/"Cast/PulseCastActor.cs").read_text()
    assert 'Bone("AssessmentTarget").position - head.position' in check
    assert "baseFacing = Anchor.InverseTransformDirection(forward.normalized);" in check
    kit=(SCRIPTS/"Showcase/RecordingView.Supplies.cs").read_text()
    assert "take ? lens.transform.position : zip.position-zip.forward*.74f+Vector3.up*.36f" in kit
    assert 'Position("pouch",eye,target,47)' in kit
    assert "new Vector3(-.187f,.645f,-.68f)" in kit and "new Vector3(-.187f,.075f,0)" in kit
    assert 'Position("worktop",eye,focusPoint,54)' in kit
