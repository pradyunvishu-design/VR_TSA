"""Desktop insert between two frozen ShowcaseLens marks. Coordinates in Unity metres."""
from pathlib import Path
import sys
import csv
from io import StringIO

ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/"tmp/follow-study"
DOC=ROOT/"Design/PracticeDevelopment/Immersive/FollowStudy"
sys.dont_write_bytecode=True
sys.path.insert(0,str(ROOT/"scripts/ShowcaseLens"))
import paths_cast
paths_cast.WORK=WORK
from framing import SHOTS as FROZEN,Shot,at_time,screen

SHOTS=(
    Shot("cafe_aisle",0,
         (-4.15,1.51,-22.18, -6.65,1.08,-18.09),
         (-2.77,1.51,-22.24, -5.48,.70,-19.30),54,(5.25,9.65),193/264),
    Shot("cafe_cross",0,
         (.12,1.45,-22.67, -3.51,1.02,-19.22),
         (.91,1.45,-23.87, -1.31,.76,-20.44),49,(9.65,14.10),223/267)
)


def table(file,rows,write):
    path=DOC/file
    assert path.resolve()==path
    body=StringIO(newline="")
    writer=csv.DictWriter(body,fieldnames=tuple(rows[0]),lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    if write:
        DOC.mkdir(parents=True,exist_ok=True)
        path.write_bytes(body.getvalue().encode())
    else:
        assert path.read_text()==body.getvalue(),"Revisit "+file
