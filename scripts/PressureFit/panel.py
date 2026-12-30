#!/usr/bin/env python3
"""Render native close-ups and caption them as an offline fit review."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from worker import DOC, WORK, Worker
from instruments import Instrument
from measure import contacts, fit, trees
from studio import appearance, cover, render

# name, scene, source clip, native frame, assisting palm, device, turns, camera, crop, centre, caption
VIEWS = [
    ('Ethan', 2, 'Pressure', 25, 1, None, 0, (.04,-1,.35), .61, .24, 'Palm centred on the cloth'),
    ('Daniel', 2, 'Monitor', 18, 0, 'pad', 0, (.52,-1,.27), .63, .29, 'Secured cover in the early resolution'),
    ('Evelyn', 2, 'Pressure', 30, 1, 'band', .125, (.68,-1,.67), .50, .58, 'Raised windlass clears the hand'),
    ('Amara', 3, 'Distress', 34, 0, None, 0, (.12,-1,.06), .60, .24, 'Palm supports the closed end'),
    ('Olivia', 3, 'Pressure', 22, 1, 'band', .25, (.37,-1,.21), .53, .52, 'Quarter turn with the palm in place'),
    ('Marcus', 3, 'Monitor', 42, 0, 'lock', .50, (.72,-1,.49), .62, .52, 'Lock engaged and arm supported'),
]
TOOLS = Path('/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg')
FONT = Path(os.environ.get('PULSE_FONTS', '/System/Library/Fonts/Supplemental'))
DARK, CAPTION, WHITE, MINT, GOLD = '0F1B22', 'B4C4CE', 'F0F5F7', '7CE9D1', 'F2C17F'


def photograph(view, quality):
    name, case, clip, frame, assist, mode, turns, angle, scale, mix, _ = view
    actor = Worker(name,case)
    equipment = None
    if mode:
        equipment = Instrument('pressure_applied' if mode=='pad' else 'tourniquet_applied')
    site = actor.sample(clip,frame,support=.98 if clip=='Monitor' else 1.,assist=assist)
    if mode:
        equipment.place(site,turns=turns,locked=mode=='lock',**({} if mode=='pad' else fit(actor)))
        hit = contacts(equipment,trees(actor,*actor.geometry()))
        assert not hit, (name,mode,hit)
    scene = appearance(actor,quality)
    cover(actor)
    render(actor,scene,WORK/(name+'.png'),view=angle,scale=scale,mix=mix)


def label(text, x, y, size, face='Arial', color=WHITE):
    path = FONT/(face+'.ttf')
    assert path.exists() and not set(text).intersection("':,;")
    return (f"drawtext=fontfile='{path}':text='{text}':fontsize={size}:fontcolor=0x{color}:"
            f"x={x}:y={y}:y_align=baseline")


def panel():
    DOC.mkdir(parents=True,exist_ok=True)
    output = DOC/'WorkerFit.jpg'
    ff = os.environ.get('PULSE_FFMPEG') or (str(TOOLS) if TOOLS.exists() else shutil.which('ffmpeg'))
    call = [ff, '-hide_banner', '-loglevel', 'error', '-nostdin', '-filter_complex_threads', '2']
    for name,*_ in VIEWS:
        call += ['-i', str(WORK/(name+'.png'))]
    filters = [
        ''.join(f'[{i}:v]' for i in range(6)) + 'xstack=inputs=6:layout=' +
        '|'.join(f'{i%3*644}_{i//3*650}' for i in range(6)) + f':fill=0x{DARK}',
        f'pad=2016:1472:52:114:color=0x{DARK}',
        label('PULSE', 52, 73, 42, 'Arial Black', MINT),
        'drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill',
        label('Worker poses    /    Hand and equipment fit', 275, 73, 39, 'Arial Bold'),
        label('BLENDER FBX REIMPORT', '1964-text_w', 48, 20, 'Arial Bold', MINT),
        label('Unity review pending', '1964-text_w', 80, 21, color=CAPTION),
    ]
    for i,(name,case,clip,frame,*_,caption) in enumerate(VIEWS):
        x, y = 52 + i%3*644, 684 + i//3*650
        venue = 'Parcel Exchange' if case==2 else 'Workshop'
        prefix = 'Road' if case==2 else 'Workshop'
        filters += [
            label(f'{i+1:02d}', x, y-1, 22, 'Courier New Bold', MINT if case==2 else GOLD),
            label(f'{name}    /    {venue}', x+48, y, 28, 'Arial Bold'),
            label(caption, x+48, y+33, 22, color=CAPTION),
            label(f'{prefix}{clip} · {frame}', f'{x+624}-text_w', y, 17, 'Courier New', CAPTION),
        ]
    filters += [
        'drawbox=x=52:y=1403:w=1912:h=1:color=0x3E535F:t=fill',
        label('Original cast and workwear    /    Plain cover for visibility', 52, 1444, 20, color=CAPTION),
        label('Pose study    /    Individual states shown under studio lighting', '1964-text_w', 1444,
              20, color=CAPTION),
    ]
    subprocess.run(call + ['-filter_complex', ','.join(filters), '-frames:v', '1', '-update', '1',
                           '-q:v', '2', '-pix_fmt', 'yuvj444p', '-y', str(output)],check=True)
    print(output.name,output.stat().st_size,'bytes')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--samples', type=int, default=20)
    parser.add_argument('--captions-only', action='store_true')
    parser.add_argument('--name', choices=[v[0] for v in VIEWS])
    args = parser.parse_args()
    WORK.mkdir(parents=True,exist_ok=True)
    if not args.captions_only:
        for view in VIEWS:
            if not args.name or view[0]==args.name:
                photograph(view,args.samples)
    if not args.name:
        panel()


if __name__=='__main__':
    main()
