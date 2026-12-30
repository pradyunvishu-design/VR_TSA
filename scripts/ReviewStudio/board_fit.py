"""Offline typography and hit-region test using the real C# debrief layout and simulated runs."""
from functools import cache
from pathlib import Path
import argparse
import json
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/"PracticeQA"))
from compile import DEFAULT_PROJECT as PROJECT, NETSDK, DOTNET, WORK, compile_cs, environment
from logic_tests import RULES

TEST = WORK/"debrief"
ASSETS = PROJECT/"Assets/Practice"
OUTPUT = PROJECT.parent/"Design/PracticeDevelopment/Immersive/ReviewStudio"
FONT = Path(os.environ.get("PULSE_TEST_FONT", "/System/Library/Fonts/Supplemental/Arial.ttf"))
BOLD = Path(os.environ.get("PULSE_TEST_BOLD", FONT.with_name("Arial Bold.ttf")))
INK = dict(Text="#f3f9f7", Muted="#b7d1d2", Accent="#75edd3", Attention="#f8c984",
           Background="#091b23", Plane="#0d262e", Button="#15313a", Fine="#395a5e")


def layouts():
    TEST.mkdir(parents=True, exist_ok=True)
    exe = TEST/"Board.dll"
    sources = [ASSETS/"Scripts"/name for name in RULES] + [HERE/"ExerciseBoard.cs"]
    refs = list((NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    compile_cs(exe, sources, refs, ["PULSE_TESTS"], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":
        {"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
    data = exe.with_suffix(".json")
    subprocess.run([str(DOTNET),str(exe),str(data)], check=True, env=environment())
    return json.loads(data.read_text())


@cache
def font(size, bold):
    return ImageFont.truetype(str(BOLD if bold else FONT), size)


@cache
def fit(value, w, h, size, bold):
    # Leave three percent width for shaping differences and use full supported line spacing.
    for p in range(size, 23, -1):
        face = font(p, bold)
        lines = []
        for word in value.split():
            if lines and face.getlength(lines[-1]+" "+word) < w*.97:
                lines[-1] += " "+word
            else:
                lines.append(word)
        if not lines:
            return p, (), 0
        line = sum(face.getmetrics())
        if line*len(lines) <= h and max(face.getlength(x) for x in lines) <= w*.97:
            return p, lines, line
    raise AssertionError((value, w, h, size))


def proof(sheet, show):
    lowest = 100
    canvas = Image.new("RGB", (1820,1060), INK["Background"]) if show else None
    draw = ImageDraw.Draw(canvas) if show else None
    for item in sheet:
        kind = item["face"]
        x,y,w,h = (item[n] for n in ("x","y","w","h"))
        if kind=="Brand":
            if show:
                with Image.open(ASSETS/"Resources/PulseWordmark.png") as f:
                    logo = f.convert("RGBA").resize((w,h), Image.Resampling.LANCZOS)
                    canvas.paste(logo, (x,y), logo.getchannel("A"))
            continue
        ink = INK[item["ink"]]
        if kind in ("Action","Block"):
            if show:
                draw.rectangle((x,y,x+w-1,y+h-1), fill=ink)
            if kind=="Block":
                continue
            ink = INK["Background" if item["Primary"] else "Text"]
            x,y,w,h = x+16,y+5,w-32,h-10
        try:
            size, lines, step = fit(item["value"],w,h,item["size"],item["bold"])
        except AssertionError:
            print("Typography failed",item["name"])
            raise
        lowest = min(lowest,size)
        if not show:
            continue
        face = font(size,item["bold"])
        anchor = "mm" if kind in ("Action","Center") else "rm" if kind=="Right" else "lm"
        point = x+w*.5 if anchor=="mm" else x+w if anchor=="rm" else x
        base = y+h*.5 - (len(lines)-1)*step*.5
        for i,row in enumerate(lines):
            draw.text((point,base+i*step),row,font=face,fill=ink,anchor=anchor)
    return lowest,canvas


def main(document):
    selected = {"mistake-summary":"Summary","mistake-case1":"Case","mistake-case1-log1-0":"Corrections",
                "timeout-case2-log0-1":"Missed","handover-score":"Guide"}
    data = layouts()
    assert set(selected).issubset(data)
    minimum=100
    for key,sheet in data.items():
        value,board=proof(sheet,key in selected)
        minimum=min(value,minimum)
        if board:
            name=selected[key]
            board.save(TEST/(name+".png"))
            if document and name in ("Summary","Corrections"):
                sheet=Image.new("RGB",(1820,1134),"#051317")
                sheet.paste(board,(0,0))
                ImageDraw.Draw(sheet).text((910,1097),
                    "PULSE    /    OFFLINE LAYOUT CHECK    /    SIMULATED TEST DECISIONS    /    NO UNITY OR HEADSET CAPTURE",
                    font=font(24,True),fill="#f8c984",anchor="mm")
                sheet.save(OUTPUT/("QA-"+name+".png"),optimize=True)
    print("PASS",len(data),"layouts,",sum(len(v) for v in data.values()),"elements, smallest fit",minimum,"px")
    print("Arial reference and simulated C# inputs. Verify Unity's actual font and visual angle in Play Mode.")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--document",action="store_true")
    main(parser.parse_args().document)
