"""Bake only surveyed, reviewed positions into the desktop rehearsal."""
from __future__ import annotations

import argparse
import csv
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'Design/PracticeDevelopment/Immersive'
TARGET = ROOT / 'New Unity Project/Assets/Practice/Scripts/Showcase/RecordingShots.Marks.cs'
# Time relative to the first active frame of that venue.
CUTS = (
    ('hub_approach', 0, 5), ('hub_ring', 5, 9), ('hub_preview', 9, 12),
    ('cafe_order', 0, 2.1), ('cafe_pickup', 2.1, 5.25), ('cafe_aisle', 5.25, 9.65),
    ('cafe_cross', 9.65, 14.1), ('cafe_arrival', 14.1, 18.1),
    ('relay_lunch', 0, 12.45), ('parcel_floor', 0, 5), ('workshop_guard', 0, 5),
    ('ridge_refuge', 0, 5),
)


def point(data, axis):
    values = [float(data[axis + '_' + x]) for x in 'xyz']
    if not all(math.isfinite(x) for x in values):
        raise ValueError(data)
    return 'new(' + ','.join(f'{x:.3f}f' for x in values) + ')'


def bake():
    marks = {}
    for folder in ['ShowcaseLens', 'FollowStudy']:
        with (DOCS / folder / 'Marks.csv').open(encoding='utf-8-sig') as file:
            for row in csv.DictReader(file):
                key = (row['id'], int(row['key']))
                if key in marks:
                    raise ValueError(f'Duplicate {key}')
                marks[key] = row
    lines = [
        '// Reviewed positions from ShowcaseLens and FollowStudy. Regenerate with',
        '// python3 scripts/ShowcaseLens/export_marks.py --write after rechecking the paths.',
        'namespace First180.Practice', '{', '    internal static partial class RecordingShots',
        '    {', '        static readonly Move[] Moves =', '        {',
    ]
    last = {}
    for name, start, end in CUTS:
        a, b = (marks.pop((name, k)) for k in [0, 1])
        if any(a[k] != b[k] for k in ('vfov', 'scene', 'seed')):
            raise ValueError(f'Mismatched lenses on {name}')
        fov, scene, seed = (int(a[k]) for k in ('vfov', 'scene', 'seed'))
        if last.get(scene, 0) != start or end <= start or not 30 <= fov <= 80:
            raise ValueError(f'Invalid timing or angle on {name}')
        last[scene] = end
        points = [point(d, p) for p in ['eye', 'look'] for d in [a, b]]
        lines.extend([
            f'            new("{name}",{scene},{seed},{start},{end},{fov},',
            f'                {points[0]}, {points[1]},',
            f'                {points[2]}, {points[3]}),',
        ])
    if marks:
        raise ValueError(f'Unscheduled marks {list(marks)}')
    return '\n'.join([*lines, '        };', '    }', '}', ''])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    data = bake()
    if args.write:
        TARGET.write_text(data, encoding='utf-8')
    if data != TARGET.read_text(encoding='utf-8'):
        raise SystemExit('The desktop rehearsal no longer matches the measured lens paths.')
    print(f'PASS {len(CUTS)} desktop shots match both measured camera surveys.')
