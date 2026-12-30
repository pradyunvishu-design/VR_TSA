"""Build the PULSE workshop and trail visual layers from local practice assets."""
import argparse

from common import ADULTS,CODE,TEMP,OUT,metadata
import recovery
import trail


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('names',nargs='*',help='Recovery or adult names. Omit to export all.')
    parser.add_argument('--preview',action='store_true',help='Write only to tmp/field-care-art')
    args=parser.parse_args()
    folder=TEMP if args.preview else OUT
    folder.mkdir(exist_ok=True,parents=True)
    if folder==OUT:
        metadata(CODE)
        metadata(OUT)
        for path in CODE.glob('*.cs'): metadata(path)
    for name in args.names or ['Recovery',*ADULTS]:
        if name=='Recovery': recovery.build(folder)
        elif name in ADULTS: trail.build(name,folder)
        else: raise ValueError(name)
