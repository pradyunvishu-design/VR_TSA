"""Caption the Blender stills with FFmpeg. No Editor evidence is implied."""
import os
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT/'tmp/cast-motion/rook'
OUT = ROOT/'Design/PracticeDevelopment/Immersive/RookMotion/RookMotion.jpg'
TOOLS = Path('/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg')
FONT = Path(os.environ.get('PULSE_FONTS', '/System/Library/Fonts/Supplemental'))
ROWS = [
    ('Original', 'Team model', 'Original OBJ and palette'),
    ('Blink', 'Idle', 'Brief blink during a slow hover'),
    ('Attend', 'Attend', 'Head tilt and a small nod'),
    ('Explain', 'Explain', 'Open arm and a slight smile'),
    ('Correct', 'Correct', 'Raised hand and a gentle shake'),
    ('Celebrate', 'Celebrate', 'Both arms up and smiling eyes'),
    ('Point', 'Point', 'Tracks a position or object'),
    ('Reduced', 'Reduced motion', 'Steady point without a hover'),
]
DARK = '0F1B22'
CAPTION = 'B4C4CE'
WHITE = 'F0F5F7'
MINT = '7CE9D1'
GOLD = 'F2C17F'


def label(text, x, y, size, face='Arial', color=WHITE):
    path = FONT / (face+'.ttf')
    assert path.exists() and not set(text).intersection("':,;")
    return (f"drawtext=fontfile='{path}':text='{text}':fontsize={size}:fontcolor=0x{color}:"
            f"x={x}:y={y}:y_align=baseline")


def main():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get('PULSE_FFMPEG') or (str(TOOLS) if TOOLS.exists() else shutil.which('ffmpeg'))
    call = [ff, '-hide_banner', '-loglevel', 'error', '-nostdin', '-filter_complex_threads', '2']
    # Keep the native 432 by 432 studio frames at their original scale.
    for stem, _, _ in ROWS:
        call += ['-i', str(WORK / (stem+'.png'))]
    filters = [
        ''.join(f'[{i}:v]' for i in range(8)) + 'xstack=inputs=8:layout=' +
        '|'.join(f'{i%4*448}_{i//4*544}' for i in range(8)) + f':fill=0x{DARK}',
        f'pad=1880:1264:52:114:color=0x{DARK}',
        label('PULSE', 52, 73, 42, 'Arial Black', MINT),
        'drawbox=x=242:y=40:w=2:h=42:color=0x3E535F:t=fill',
        label('ROOK    /    Silent training gestures', 275, 73, 39, 'Arial Bold'),
        label('BLENDER FBX REIMPORT', '1828-text_w', 48, 20, 'Arial Bold', MINT),
        label('Unity review pending', '1828-text_w', 80, 21, color=CAPTION),
    ]
    for i, (_, heading, description) in enumerate(ROWS):
        x, y = 52 + i % 4 * 448, 587 + i // 4 * 544
        accent = GOLD if i == 0 else MINT
        filters += [
            label('OBJ' if i == 0 else f'{i:02d}', x, y-2, 21, 'Courier New Bold', accent),
            label(heading, x+55, y, 29, 'Arial Bold'),
            label(description, x+55, y+33, 21, color=CAPTION),
        ]
    filters += [
        'drawbox=x=52:y=1199:w=1776:h=1:color=0x3E535F:t=fill',
        label('Original geometry    /    14 joints    /    Two eye shapes', 52, 1240, 20, color=CAPTION),
        label('Poses from the C# sampler    /    Studio lighting', '1828-text_w', 1240, 20, color=CAPTION),
    ]
    subprocess.run(call + ['-filter_complex', ','.join(filters), '-frames:v', '1', '-update', '1',
                           '-q:v', '2', '-pix_fmt', 'yuvj444p', '-y', str(OUT)], check=True)
    print(OUT.name, OUT.stat().st_size, 'bytes')


if __name__ == '__main__':
    main()
