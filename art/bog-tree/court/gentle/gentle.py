"""Banyan court, gentle lean: the court of three.webp, but its trunk has settled to the left and back.
    python3 art/bog-tree/court/gentle/gentle.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parents[1] / 'kit'), str(HERE.parent)]
import grow


def build():
    return grow.court('BogTree_CourtGentle', 43, lean=(-3.0, -1.5), taut=(),
        limbs=(('east', .95, (10.0, 11.3, 6.2)), ('south', .92, (7.4, 11.7, 11.9)), ('southwest', .95, (-8.6, 11.4, 11.9)), ('northwest', .9, (-7.6, 12.3, -8.9)), ('northeast', .9, (7.6, 12.0, -9.0)), ('west', .8, (-10.6, 10.8, 7.4))),
        young=((10.0, 11.8, 6.6, 2.1, 1.1, 1.7, .3), (7.6, 12.2, 12.0, 2.0, 1.1, 1.7, 0), (-8.8, 11.9, 12.0, 2.4, 1.2, 1.9, .1), (-11.2, 11.4, 7.8, 1.7, .9, 1.5, .4), (-8.2, 12.8, -9.4, 2.4, 1.3, 2.0, .7), (7.8, 12.5, -9.2, 2.4, 1.2, 1.9, -.5)),
        crown=((-3.4, 20.6, -1.8, 3.6, 1.8), (.8, 17.2, -4.4, 2.9, 1.5), (-6.8, 17.4, -4.6, 3.0, 1.5), (-6.6, 16.9, 2.2, 2.7, 1.4), (1.6, 17.5, 1.6, 2.6, 1.3), (-1.2, 19.0, -2.4, 2.6, 1.4)))


def finish(t):
    return grow.finish(t)


if __name__ == '__main__':
    finish(build()).save(HERE / 'gentle.glb')

