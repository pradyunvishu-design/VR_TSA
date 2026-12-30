#!/usr/bin/env python3
"""Check the sandwich lift at 10 ms intervals, including the former sleeve brush."""

import sys

sys.dont_write_bytecode = True

from venue_pose import Stage, meal, spread
from worker import ADULTS


def main():
    samples = 0
    for name in ADULTS:
        for level in (0, 1):
            actor = Stage(name, level)
            actor.outfit(1)
            for centiseconds in range(46, 89):
                seconds = centiseconds * 0.01
                actor.animate("load", spread=spread(actor), post=lambda a: meal(a, seconds))
                assert not any(actor.contacts()), (name, level, seconds, actor.contacts())
                samples += 1
    print("Sandwich lift samples", samples)


if __name__ == "__main__":
    main()
