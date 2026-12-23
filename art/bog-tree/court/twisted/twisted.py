"""Banyan court, twisted: the columns wind round the trunk like a wrung rope, and the whole tree leans with the turn.
    python3 art/bog-tree/court/twisted/twisted.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parents[1] / 'kit'), str(HERE.parent)]
import grow


def build():
    return grow.court('BogTree_CourtTwisted', 53, lean=(2.8, -1.6), twist=1.7, columns=9, girth=1.05, curtain=9,
        limbs=(('east', .85, (10.4, 11.2, 6.4)), ('south', .95, (7.2, 11.9, 12.0)), ('southwest', 1.05, (-8.4, 11.6, 11.8)), ('northwest', .95, (-7.4, 12.3, -9.0)), ('northeast', .85, (8.0, 12.2, -9.2)), ('west', .75, (-10.4, 10.8, 7.2))),
        young=((10.6, 11.7, 6.8, 2.2, 1.1, 1.8, .3), (-8.6, 12.0, 11.8, 2.7, 1.3, 2.1, .1), (7.2, 12.4, 12.2, 1.8, 1.0, 1.5, 0), (-7.6, 12.8, -9.2, 2.4, 1.3, 2.0, .7), (8.2, 12.7, -9.4, 2.4, 1.3, 1.9, -.5), (-10.9, 11.7, 7.4, 1.5, .8, 1.3, .4)),
        crown=((3.0, 20.8, -1.8, 3.5, 1.8), (7.2, 17.4, -4.6, 2.7, 1.4), (-1.6, 17.0, -4.6, 2.8, 1.5), (-1.2, 16.7, 2.2, 2.6, 1.3), (6.8, 17.2, 2.0, 2.5, 1.3), (4.2, 19.0, -3.6, 2.4, 1.3)))


def finish(t):
    return grow.finish(t)


if __name__ == '__main__':
    finish(build()).save(HERE / 'twisted.glb')

