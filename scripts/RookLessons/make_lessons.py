"""Render actual project models to disposable offline proofs in tmp/rook-lessons."""
import argparse
import bpy
from shots import CLIPS
from studio import render
from trainer import cap,thigh
from weather import shelter,protect
from parcel import preserve
from control import pressure,tourniquet
from airway import backblows,thrusts

BUILDERS=dict(epinephrine=cap,thigh=thigh,shelter=shelter,protect=protect,preserve=preserve,
              pressure=pressure,tourniquet=tourniquet,backblows=backblows,thrusts=thrusts)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--full',action='store_true',help='Double-size final render for downsampling')
    parser.add_argument('clips',nargs='*',help='Optional ids to restrict rendering')
    args=parser.parse_args()
    if set(args.clips)-set(CLIPS):parser.error('Unknown clip')
    for name in args.clips or CLIPS:
        for index in range(CLIPS[name]):
            print('Preparing',name,index,flush=True)
            bpy.ops.wm.read_factory_settings(use_empty=True)
            BUILDERS[name](index)
            render(name+str(index),args.full)


if __name__=='__main__':main()
