"""Banyan court, open crown: leaf pads with sky between them, long moss, and the walking limbs in full view.
    python3 art/bog-tree/court/open/open.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parents[1] / 'kit'), str(HERE.parent)]
import grow


def build():
    return grow.court('BogTree_CourtOpen', 59, lean=(-3.6, -1.2), pillars=('south', 'southwest', 'northwest', 'northeast'), curtain=17, fork=10.2, full=1.095,
        limbs=(('south', .88, (7.0, 11.6, 12.0)), ('southwest', .9, (-8.4, 11.4, 11.8)), ('northwest', .9, (-7.4, 12.2, -9.0)), ('northeast', .85, (7.6, 12.0, -9.0)), ((6.6, 10.6, 1.6), .8, (11.0, 12.6, 3.0))),
        young=((6.4, 12.2, 12.6, 1.6, .6, 1.2, 0), (8.5, 12.9, 11.0, 1.2, .5, .9, 0), (-7.8, 12.0, 12.4, 1.7, .6, 1.3, 0), (-10.0, 12.7, 10.8, 1.2, .5, .9, 0), (7.0, 12.4, -9.4, 1.7, .6, 1.3, 0), (9.5, 13.1, -7.6, 1.2, .5, .9, 0), (-7.0, 12.5, -9.8, 1.6, .6, 1.3, 0), (-9.2, 13.2, -8.2, 1.1, .5, .9, 0), (11.6, 12.9, 3.6, 1.4, .55, 1.1, 0), (10.0, 13.6, 1.6, 1.0, .45, .8, 0)),
        crown=((-3.6, 20.4, -1.2, 2.2, .75), (-5.9, 19.6, -2.8, 1.3, .55), (-1.6, 19.7, -.2, 1.2, .5), (-9.9, 17.7, -2.0, 1.7, .6), (-11.3, 17.2, -3.8, 1.1, .5), (-7.2, 16.8, 4.0, 1.7, .6), (-9.2, 17.4, 4.6, 1.1, .5), (-1.0, 17.6, -5.8, 1.8, .65), (1.1, 18.2, -5.0, 1.1, .5), (1.6, 17.2, 2.2, 1.7, .6), (3.4, 17.8, 1.2, 1.1, .5), (-6.8, 18.4, -6.8, 1.5, .55),
               # fill the gaps on top, then tufts on the barest limbs
               (4.5, 18.9, -3.8, 1.5, .6), (-6.0, 18.4, 1.4, 1.35, .55),
               (5.0, 11.9, .7, 1.1, .5), (4.4, 10.5, 8.5, 1.0, .45), (-5.3, 10.3, 7.1, 1.0, .45), (-4.6, 10.7, -5.5, 1.0, .45), (4.1, 10.6, -4.9, 1.0, .45)))


def finish(t):
    return grow.finish(t, leaves=1.15, moss=95, long=7., shelves=((-14, 4.4, 4, .85), (84, 4.0, 4, .8), (172, 4.8, 4, .85), (-84, 4.6, 3, .8)))


if __name__ == '__main__':
    finish(build()).save(HERE / 'open.glb')

