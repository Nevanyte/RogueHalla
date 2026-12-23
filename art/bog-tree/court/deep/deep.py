"""Banyan court, deep lean: half fallen to the right, held by straight struts, the long left root pulled tight.
    python3 art/bog-tree/court/deep/deep.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parents[1] / 'kit'), str(HERE.parent)]
import grow


def build():
    return grow.court('BogTree_CourtDeep', 47, lean=(4.3, -1.7), pillars=('east', 'south', 'southwest', 'northwest', 'northeast'), taut=('west',), props=((78, 6.6, .62), (112, 7.2, .70), (140, 6.8, .58), (52, 6.2, .5)),
        limbs=(('east', .8, (10.6, 11.0, 6.4)), ('south', .9, (7.2, 11.8, 12.0)), ('southwest', 1.05, (-8.6, 11.6, 11.9)), ('northwest', .95, (-7.6, 12.4, -8.9)), ('northeast', .8, (8.4, 12.0, -9.6))),
        young=((10.8, 11.6, 7.0, 2.1, 1.1, 1.7, .3), (8.9, 13.0, 8.7, 1.1, .6, .9, 0), (7.4, 12.2, 12.2, 1.8, .9, 1.5, 0), (-8.8, 12.0, 12.0, 2.3, 1.2, 1.8, .1), (-11.0, 13.0, 10.2, 1.3, .7, 1.1, 0), (-7.8, 12.9, -9.2, 2.2, 1.1, 1.8, .7), (-10.2, 13.8, -7.4, 1.3, .7, 1.1, 0)),
        crown=((4.6, 20.4, -1.6, 3.1, 1.6), (8.4, 18.6, -3.4, 2.5, 1.2), (11.3, 16.4, -5.4, 1.9, .9), (10.6, 16.0, 1.4, 1.9, .9), (2.0, 17.6, -5.0, 2.5, 1.2), (.9, 17.0, 1.9, 2.2, 1.1), (7.0, 18.2, 1.4, 1.8, .9)), stem=14.0)


def finish(t):
    return grow.finish(t, shelves=((-14, 4.4, 4, .85), (24, 3.4, 2, .7), (172, 4.8, 4, .85), (-88, 5.0, 3, .8)))


if __name__ == '__main__':
    finish(build()).save(HERE / 'deep.glb')

