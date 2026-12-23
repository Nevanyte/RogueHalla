"""Strider: the whole tree stands on arched stilts, the trunk begins above a fighter's head.

Borrowed from red mangrove: prop roots that arch from the trunk and hold it over the tide.
    python3 art/bog-tree/ideas/mangrove/mangrove.py
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / 'kit'))
import numpy as np
from paint import Tree


def build():
    t = Tree('BogTree_Mangrove', 53, leaf='round', moss_amount=.03)
    w, c = t.wood, t.crown
    r = np.random.RandomState(53)
    w.add([(0, 3.4, 0, .9), (0, 4.8, 0, 1.9), (.1, 6.4, 0, 2.35), (.15, 8.4, -.1, 2.0), (-.1, 10.6, -.2, 1.6), (.2, 13, 0, 1.1), (.4, 15.4, .1, .5)], k=.7, flute=.17, lobes=9, twist=.12, seed=3)
    for i in range(12):
        a = i * 2 * math.pi / 12 + r.uniform(-.16, .16)
        s, k = math.sin(a), math.cos(a)
        R = 4.95 + r.uniform(-.35, .15)
        rad = r.uniform(.50, .80)
        y0 = r.uniform(5.4, 7.4)
        w.add([(1.2 * s, y0, 1.2 * k, rad), (2.5 * s, y0 + .1, 2.5 * k, rad * .95), (R * .80 * s, y0 * .66, R * .80 * k, rad * .82), (R * .96 * s, y0 * .32, R * .96 * k, rad * .75), (R * s, -.4, R * k, rad * 1.1)],
              k=.45, flute=.16, lobes=5, twist=.2, seed=10 + i, wiggle=.12)
        b = a + r.uniform(.2, .4) * (1 if i % 2 else -1)
        w.add([(R * .74 * s, y0 * .74, R * .74 * k, rad * .6), (R * .66 * math.sin(b), y0 * .40, R * .66 * math.cos(b), rad * .5), (R * .62 * math.sin(b), -.4, R * .62 * math.cos(b), rad * .75)], k=.35, flute=.14, lobes=5, seed=30 + i, wiggle=.1)
    for i, main in enumerate(([(-1.2, 7.0, -1.2), (-2.8, 6.6, -3.4), (-4.0, 4.8, -5.4), (-5.0, 2.4, -7.4), (-5.5, -.3, -8.9)], [(1.2, 7.4, -1.2), (2.7, 6.8, -3.4), (3.9, 5.0, -5.4), (5.0, 2.4, -7.4), (5.5, -.3, -8.9)],
                              [(-1.4, 7.0, .8), (-3.8, 6.2, 2.2), (-6.0, 4.6, 3.3), (-8.0, 2.4, 4.6), (-9.4, -.3, 5.9)])):
        w.add([(*p, .86 - .07 * j) for j, p in enumerate(main)], k=.5, flute=.16, lobes=6, seed=50 + i, wiggle=.12)
        for f in (.42, .62, .8):
            q = np.array(main)
            p = np.array([np.interp(f, np.linspace(0, 1, 5), q[:, d]) for d in range(3)])
            w.add([(*p, .36), (p[0] * 1.02, p[1] * .5, p[2] * 1.02, .30), (p[0] * 1.03, -.4, p[2] * 1.03, .55)], k=.35, flute=.14, lobes=5, seed=60 + i * 3 + int(9 * f), wiggle=.08)
    for k, (x, z) in enumerate(((8.5, 3), (-7.5, 10), (5.5, 11))):
        top = (2.6, 2.2, 2.9)[k]
        for j in range(7):
            a = j * .9 + k
            dx, dz = .62 * math.sin(a), 1.1 * math.cos(a)
            w.add([(x, top, z, .34), (x + dx * .7, top * .86, z + dz * .6, .27), (x + dx, top * .4, z + dz * .95, .24), (x + dx * 1.05, -.3, z + dz * 1.05, .36)], k=.25, flute=.12, lobes=4, seed=80 + k * 7 + j)
        w.add([(x, top - .3, z, .42), (x + .1, top + .7, z, .30), (x + .05, top + 1.2, z, .14)], k=.3, flute=.15, lobes=5, seed=110 + k)
    limbs = [(45, 8.6, 7.0, 11.6), (-45, 9.0, 7.2, 12.0), (135, 9.0, 7.0, 12.0), (-135, 8.6, 7.4, 11.4), (0, 11.4, 4.2, 14.4), (90, 11., 5.4, 13.8), (180, 11.2, 5., 14.0), (-90, 11., 5.6, 14.0)]
    for i, (a, y0, reach, y1) in enumerate(limbs):
        a = math.radians(a)
        s, k = math.sin(a), math.cos(a)
        path = w.add([(.5 * s, y0 - .8, .5 * k, .9), (2. * s, y0 + .3, 2. * k, .75), (reach * .6 * s, y0 + 1.6, reach * .6 * k, .5), (reach * s, y1, reach * k, .16)], k=.6, flute=.13, lobes=6, seed=130 + i, wiggle=.25)
        for j in range(5):
            q = path[int(len(path) * (.45 + .1 * j))]
            g = r.uniform(0, 6.28)
            L = r.uniform(1.5, 2.6)
            w.tube([(*q[:3], max(.12, q[3] * .55)), (q[0] + .5 * L * math.sin(g), q[1] + .6, q[2] + .5 * L * math.cos(g), .11), (q[0] + L * math.sin(g), q[1] + 1.2, q[2] + L * math.cos(g), .04)], 5, .12, i * 9 + j)
        c.cloud(reach * .92 * s, y1 + .5, reach * .92 * k, 3.5, 1.9, 3.1, puffs=20, puff=(.8, 1.4), flat=.5, yaw=a, low=-.1)
    c.cloud(.2, 15.8, 0, 5.2, 2.6, 4.8, puffs=30, puff=(.9, 1.6), flat=.5, low=-.1)
    return t


def finish(t):
    t.make_wood(18000)
    t.ink()
    t.moss_dabs(380)
    t.shelves([(-24, 7.0, 4, .8), (70, 7.6, 3, .8), (160, 7.0, 4, .8), (-110, 7.4, 3, .8)])
    t.make_leaves()
    t.hang_moss(50, wood=22)
    return t


if __name__ == '__main__':
    finish(build()).save(HERE / 'mangrove.glb')
