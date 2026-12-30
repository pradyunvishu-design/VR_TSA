"""Check live rehearsal layout calls offline. This tool never opens Unity or captures an image."""
import argparse
import json
import re
import sys
from collections import Counter, defaultdict
from itertools import combinations
from pathlib import Path
from tempfile import TemporaryDirectory

sys.dont_write_bytecode = True
from probe import BOLD, FONT, ROOT, font, measure, one, probe, read

OUTPUT = ROOT.parents[3]/"tmp/take-layout"


def require(value, why):
    if not value:
        raise ValueError(why)


def rectangle(row):
    r = row["rect"]
    return r["x"], r["y"], r["x"]+r["w"], r["y"]+r["h"]


def separation(a, b):
    l, t, r, d = a
    x, y, u, v = b
    return max(l-u, x-r, t-v, y-d)


def rook():
    # This independent screen-space Canvas uses bottom-left coordinates. Reserve
    # the larger actual lesson area even where only the instructor may be visible.
    source = read("RookInstructor")
    lesson = read("RookLessons/RookInstructor.Lesson")
    tool = read("Care/TreatmentManager.Injector")
    care = read("PracticeRoom.Care")
    def values(text, expression):
        return tuple(float(n) for n in one(text, expression))
    require("new Vector2(1600, 900)" in source and "rect.pivot = Vector2.zero" in source and
            "text.resizeTextForBestFit = true" in source, "Recheck ROOK anchoring, scale or type fit")
    x, y = values(source, r"card.anchoredPosition = spatial .*?new Vector2\((\d+), (\d+)\)")
    w, h, small = values(lesson, r"card.sizeDelta = new Vector2\((\d+), open \? (\d+) : (\d+)\)")
    left, closed = values(lesson, r"float inset = open \? (\d+) : (\d+)")
    title_y, title_alt = values(lesson, r"title.rectTransform.anchoredPosition = new Vector2\(inset, open \? (\d+) : (\d+)\)")
    title_r, title_h = values(lesson, r"title.rectTransform.sizeDelta = new Vector2\((\d+) - inset, (\d+)\)")
    caption_y = float(one(lesson,r"caption.rectTransform.anchoredPosition = new Vector2\(inset, (\d+)\)"))
    caption_r, caption_h, short_h = values(lesson, r"caption.rectTransform.sizeDelta = new Vector2\((\d+) - inset, open \? (\d+) : (\d+)\)")
    title_size = int(one(source, r'title = Label\("Instructor", \d+, (\d+),'))
    body_size = int(one(source, r'caption = Label\("Instruction", \d+, (\d+),'))
    floor = int(one(source,r"text.resizeTextMinSize = (\d+)"))
    prefix = one(care, r'feedback = Assessment \? "Action recorded\." : "([^"]+)" \+')
    messages = {
        "error": prefix+one(tool,r'case Signal.Capped:\s*Miss\("([^"]+)"\);'),
        "correct": one(tool,r'Report\("(Keep fingers clear[^"]+)"\)'),
        "guard": one(tool,r'Report\("(Inspect the orange guard[^"]+)"\)'),
    }
    labels = {}
    base = 900-y
    for mode, text in messages.items():
        title = one(source, r'RookGesture.Correct => "([^"]+)"' if mode=="error" else r'_ => "(ROOK[^"]+)"')
        for open_card in (False, True):
            inset = left if open_card else closed
            yy = title_y if open_card else title_alt
            hh = caption_h if open_card else short_h
            boxes = []
            for value, bold, top, right, height, size in (
                (title, True, yy, title_r, title_h, title_size),
                (text, False, caption_y, caption_r, hh, body_size),
            ):
                width = right-inset
                selected = size
                while selected>floor and measure(value,width,selected,bold)[1]>height:
                    selected-=1
                ink, block, lines = measure(value,width,selected,bold)
                require(ink<=width*.97 and block<=height and top>=0 and top+height<=(h if open_card else small)
                        and right<=w, f"ROOK content outside card: {value!r}")
                boxes.append((x+inset, base-top-height,x+right,base-top))
                labels[mode,open_card,bold] = (selected, lines, ink, block)
            require(separation(*boxes)>=0, "ROOK title overlaps message")
    return (x,base-h,x+w,base), labels


def inspect(frames):
    card, rook_sizes = rook()
    violations = set()
    summaries = defaultdict(list)
    scaling = defaultdict(Counter)
    sizes = set()
    all_copy = set()
    distances = []
    coverage = Counter()
    inside = []
    clocks = []
    for frame in frames:
        name = frame["name"]
        section = name.split("/")[0]
        width, height = frame["width"], frame["height"]
        require(width*9==height*16, "The rehearsal study is scoped to 16:9")
        scale = width/1600
        trace = frame["trace"]
        coverage[width,section]+=1
        if section=="board":
            require(not trace, "IMGUI obscures the separate spatial report")
            continue
        labels = [r for r in trace if "value" in r]
        require(labels,"Empty view "+name)
        copy = {r["value"] for r in labels}
        if section=="menu":
            require(any("Rehearse" in value for value in copy),"Missing menu entry")
        if name.endswith("/Ask"):
            require("Permission received" in copy and len(copy)>=7,"Missing consent response")
        if name.endswith("KeyLocation"):
            require("SIMULATED PHONE" in copy and any(c.startswith("911") for c in copy),"Missing confirmation")
        if name=="error/retry":
            require(any("retry" in c for c in copy),"Missing retry notice")
        if name.startswith("review/log-"):
            require("ATTEMPT LOG" in copy and len(labels)>=20,"No log fallback")
        if name.startswith("review/frame-"):
            require(any(r["kind"]=="still" for r in trace),"Missing frame reserve")
        for item in trace:
            l,t,r,d = rectangle(item)
            m = item["matrix"]
            require(abs(m["scale"]["x"]-scale)<1e-5 and abs(m["scale"]["y"]-scale)<1e-5 and
                    abs(m["offset"]["x"])+abs(m["offset"]["y"])<.001, "Unexpected 16:9 matrix "+name)
            if l<-.01 or t<-.01 or r>1600.01 or d>900.01 or r<=l or d<=t:
                violations.add(f"{name} off screen: {item}")
            if section=="coach":
                gap = separation(card,(l,t,r,d))
                distances.append(gap)
                if gap<0:
                    violations.add(f"{name} overlaps the expanded ROOK card")
            if item["kind"]=="fill":
                continue
            if min(l,1600-r)<32 or min(t,900-d)<18:
                violations.add(f"{name} text or illustration enters the outer 2%: {item}")
            if "value" not in item:
                continue
            p = item["padding"]
            w = r-l-p["l"]-p["r"]
            h = d-t-p["t"]-p["b"]
            size = item["fontSize"]
            words = item["value"]
            tw, th, lines = measure(words,w,size,item["bold"],item["wordWrap"])
            if tw>w*.97+.001 or th>h+.001:
                violations.add(f"{name} overflow {tw:.1f}×{th} vs {w:.1f}×{h}: {words!r}")
            if size<17:
                violations.add(f"{name} {size} px at reference size: {words!r}")
            scaling[width][size]+=1
            if width==1600:
                if re.fullmatch(r"\d{2}:\d{2}\s*/\s*02:30",words):
                    clocks.append((lines, tw, w, size))
                sizes.add((size,item["bold"]))
                all_copy.add(words)
                inside.append((l,t,1600-r,900-d))
                summaries[section].append((size,lines,w*.97-tw,h-th,item["requested"]-size,words))
        content = [item for item in trace if item["kind"]!="fill"]
        for a,b in combinations(content,2):
            if separation(rectangle(a),rectangle(b))<0:
                violations.add(f"{name} overlap: {a.get('value',a['kind'])!r} and {b.get('value',b['kind'])!r}")
    require(set(scaling)=={1280,1600,1920} and len({sum(c.values()) for c in scaling.values()})==1,
            "Inconsistent label count across target sizes")
    required = {"menu","count","gallery","loading","error","prepare","end","coach","assessment","venue","review","board"}
    for width in scaling:
        require(required=={group for pixels,group in coverage if pixels==width}, "Missing scenario or menu group")
    require({"error","correct","guard"}=={f["rook"] for f in frames if f["rook"]}, "Missing ROOK examples")
    require(any(c.startswith("The blue safety top") for c in all_copy),"Missing recorded correction")
    print(f"{len(frames)} states across {len(scaling)} sizes, {len(all_copy)} distinct text values")
    print("Reference 1600×900       states  labels  min px  max lines   slack x    y   shrunk")
    for group, data in sorted(summaries.items()):
        px, rows, slack, room, saved, content = zip(*data)
        print(f"  {group:21} {coverage[1600,group]:5} {len(data):7} {min(px):7} {max(rows):10} "
              f"{min(slack):9.1f} {min(room):4.0f} {sum(bool(x) for x in saved):8}")
    print("Minimum text edge margins L T R B", *(round(min(axis),1) for axis in zip(*inside)))
    require(clocks,"Missing elapsed time")
    rows, used, allotted, size = max(clocks)
    print(f"Clock  {rows} line(s)  {used:.1f}/{allotted:.1f} width  {size}px")
    if rows>1:
        print("WARNING the clock wrapped. Check spacing at the target font size.")
    print("ROOK reserved card",card,"minimum outside separation",min(distances))
    for mode in ("error","correct","guard"):
        print("  "+mode+" closed / open font size and lines",*(rook_sizes[mode,o,False][:2] for o in (False,True)))
    for width, counts in sorted(scaling.items()):
        scale = width/1600
        cap = min(font(size,bold).getbbox("H")[3]-font(size,bold).getbbox("H")[1] for size,bold in sizes)
        print(f"{width}×{width*9//16}  {sum(counts.values())} labels  min {min(counts)*scale:.1f}px  "
              f"min H ink {cap*scale:.1f}px  {sum(n for size,n in counts.items() if size*scale<16)} labels under 16px")
    require(not violations,"\n".join(sorted(violations)))
    print("PASS no estimated clips, overlapping content rectangles or unsafe label positions")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--trace",action="store_true",help="Keep numeric and text traces under tmp/take-layout")
    args=parser.parse_args()
    for face in (FONT,BOLD):
        require(face.is_file(),"Select installed fonts with PULSE_TEST_FONT and PULSE_TEST_BOLD.")
    print(f"Font proxies {FONT.name}, {BOLD.name}")
    OUTPUT.mkdir(parents=True,exist_ok=True)
    with TemporaryDirectory(dir=OUTPUT) as directory:
        path=Path(directory)
        frames=probe(path)
        if args.trace:
            (OUTPUT/"calls.json").write_text(json.dumps(frames,ensure_ascii=False),encoding="utf-8")
        inspect(frames)
