"""Regenerate visual components for the personal accessories. Requires the original PULSE character exports."""
import argparse
from kit import CODE,TARGET,TEMP,meta,write
from pouch import pouch
from wrist import watch
from tailor import measurements

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--preview',action='store_true')
    p.add_argument('names',nargs='*')
    args=p.parse_args()
    folder=TEMP if args.preview else TARGET
    folder.mkdir(exist_ok=True,parents=True)
    if folder==TARGET:
        meta(CODE)
        meta(TARGET)
        for source in CODE.glob('*.cs'): meta(source)
    for name in args.names or ['Wrist','Pouch']:
        if name=='Wrist': write(watch(),folder)
        elif name=='Pouch': write(pouch(measurements()),folder)
        else: raise ValueError(name)
