"""Leaning giant: a willow that fell halfway and stopped. Long roots hold it back, new roots prop it from below.

Borrowed from veteran willow (the lean, the trailing leaves) and red mangrove (the stilts).
    python3 art/bog-tree/lean/lean.py
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np
from paint import Tree


def build():
    t = Tree('BogTree_Lean', 37, leaf='slim', moss_amount=.08)
    w, c = t.wood, t.crown
    r = np.random.RandomState(37)
    trunk = [(-2.3, -.7, 1.9, 3.1), (-1.9, 1.2, 1.6, 2.85), (-1.0, 3.6, .8, 2.5), (.5, 6.0, -.5, 2.2), (2.5, 8.0, -2.4, 1.95), (4.6, 9.9, -4.2, 1.6), (5.9, 12.2, -5.0, 1.2), (6.2, 14.6, -4.8, .8), (7.0, 16.6, -4.6, .35)]
    w.add(trunk, k=.7, flute=(.12, .16, .17, .15, .14, .12), lobes=9, twist=.16, seed=4)
    # Roots under strain behind the lean: high ridges, taut as ropes, all the way out.
    for i, (main, w0) in enumerate((([(-.6, 6.4, 1.6), (-2.6, 4.6, 2.6), (-4.6, 3.1, 3.2), (-6.4, 2.2, 3.8), (-8.0, 1.4, 4.7), (-9.7, .0, 6.3)], .80),
                                    ([(-1.6, 5.2, -.4), (-2.9, 3.6, -2.6), (-3.8, 2.5, -4.7), (-4.8, 1.7, -6.8), (-5.4, .7, -8.4), (-5.6, .0, -9.3)], .76),
                                    ([(1.6, 3.6, -1.6), (3.0, 2.4, -3.7), (3.9, 1.9, -5.2), (4.9, 1.4, -6.9), (5.4, .7, -8.4), (5.6, .0, -9.3)], .76))):
        w.add([(*p, w0 * (1 - .08 * j)) for j, p in enumerate(main)], k=.5, fin=.10, seed=20 + i, flute=.16, lobes=6, wiggle=.10)
        for s in (-1, 1):
            q = np.array(main[1:], float)
            d = np.gradient(q, axis=0)
            side = np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0]))
            side /= np.linalg.norm(side, axis=1)[:, None]
            q = q * [1, .7, 1] + s * side * np.linspace(.45, .85, len(q))[:, None]
            w.add([(*p, .42 - .035 * j) for j, p in enumerate(q)], k=.35, fin=.08, seed=30 + i * 2 + s, flute=.12, lobes=5, wiggle=.12)
    for i, a in enumerate((-8, 22, 50, 80, 112, 146, 176, 236, 268, 334)):
        a = math.radians(a + r.uniform(-5, 5))
        s, k = math.sin(a), math.cos(a)
        h = r.uniform(1.6, 3.4) if 0 < math.degrees(a) < 180 else r.uniform(3., 4.6)
        x0, z0 = -1.3, 1.0
        reach = 5.05
        w.add([(x0 + 1.6 * s, h, z0 + 1.6 * k, .62), (.5 * (x0 + 1.6 * s) + .5 * reach * s, h * .5, .5 * (z0 + 1.6 * k) + .5 * reach * k, .58), (.86 * reach * s, .75, .86 * reach * k, .52), (reach * s, .1, reach * k, .36)],
              k=.5, fin=.12, seed=i, flute=.14, lobes=6, wiggle=.1)
    w.toes(400)
    # Stilts: from the belly of the trunk down to the wall tiles under it.
    for i, (a, b, e, r0) in enumerate((((2.6, 7.2, -1.2), (4.0, 5.2, -.2), (4.6, .0, .4), .62), ((2.0, 7.4, -3.2), (2.4, 4.6, -3.6), (2.2, .0, -3.4), .58), ((1.8, 6.6, .0), (3.0, 4.2, 1.6), (3.3, .0, 2.4), .55),
                                       ((3.6, 8.4, -4.4), (3.9, 5.2, -5.4), (3.9, .4, -5.3), .60), ((4.9, 9.4, -5.2), (4.9, 5.6, -7.0), (4.9, .3, -7.2), .55), ((3.2, 8.0, -2.4), (4.4, 5.4, -2.0), (4.5, .0, -1.8), .5))):
        w.add([(*a, r0 * .8), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + .3, (a[2] + b[2]) / 2, r0 * .8), (*b, r0 * .72), ((b[0] + e[0]) / 2, b[1] * .45, (b[2] + e[2]) / 2, r0 * .85), (*e, r0 * 1.5)], k=.45, flute=.16, lobes=5, seed=40 + i, wiggle=.10)
    # Two far props come down from limbs on to the free stumps; the third stump is an old snapped root.
    props = (((7.0, 11.0, 3.8), (8.5, 3)), ((5.2, 10.5, 8.8), (5.5, 11)))
    for k, (top, (x, z)) in enumerate(props):
        for j in range(5):
            a = j * 1.26 + k
            dx, dz = .5 * math.sin(a), .95 * math.cos(a)
            w.add([(top[0] + dx * .25, top[1], top[2] + dz * .15, .3), (x + dx * .35, 6., z + dz * .25 - .3, .27), (x + dx * .5, 3., z + dz * .45, .28), (x + dx * .9, 1., z + dz * .85, .36), (x + dx, -.3, z + dz, .52)],
                  k=.3, flute=.14, lobes=5, seed=50 + k * 6 + j, wiggle=.10)
    for j, (dx, dz, h, rad) in enumerate(((0, -.3, 2.3, .72), (-.4, .8, 1.3, .55), (.4, .9, .8, .5), (.35, -1.0, 1.1, .5), (-.4, -1.0, .8, .45))):
        w.add([(-7.5 + dx, -.5, 10 + dz, rad), (-7.5 + dx, h * .6, 10 + dz, rad * .8), (-7.4 + dx, h, 10 + dz, rad * .62)], k=.4, flute=.2, lobes=6, seed=62 + j)
    for x, y, z, s in ((-3.2, 2.6, 3.2, 1.2), (.2, 4.6, 1.6, 1.1), (-2.4, 4.6, -.2, 1.0), (2.6, 7.6, -.6, .9)):
        w.blob(x, y, z, s, .8)
    w.cut([(-.6, 2.7, 2.6, .55), (-.2, 2.6, 5.4, .75)], .3)
    limbs = [
        ((1.0, 7.4, -.2), (4.6, 9.6, 1.6), (7.6, 11.6, 4.4), .85, (2.7, 1.5, 2.3)),
        ((.2, 6.6, .4), (3.0, 9.0, 4.6), (5.3, 10.6, 9.0), .84, (2.8, 1.5, 2.3)),
        ((-.6, 6.0, -.4), (-3.4, 9.6, -1.6), (-6.2, 12.4, -3.8), .75, (2.8, 1.6, 2.4)),
        ((5.6, 11.6, -4.9), (7.4, 14.0, -4.6), (9.0, 16.2, -4.6), .7, (3.0, 1.7, 2.6)),
        ((5.8, 11.8, -5.0), (4.4, 14.8, -6.8), (3.2, 17.0, -7.8), .7, (3.1, 1.7, 2.7)),
        ((6.1, 13.4, -4.9), (7.0, 16.4, -6.6), (7.4, 18.8, -7.8), .65, (3.4, 1.9, 3.0)),
        ((5.8, 12.6, -4.6), (4.4, 15.8, -3.6), (3.4, 18.4, -3.2), .6, (3.0, 1.7, 2.6)),
    ]
    for i, (a, b, e, r0, half) in enumerate(limbs):
        path = w.add([(*a, r0), (*b, r0 * .75), (*e, r0 * .38), (e[0] * 1.1, e[1] + .4, e[2] * 1.12, .13)], k=.6, flute=.13, lobes=6, seed=70 + i, wiggle=.25)
        for j in range(6):
            q = path[int(len(path) * (.40 + .09 * j))]
            g = r.uniform(0, 6.28)
            L = r.uniform(1.4, 2.5)
            w.tube([(*q[:3], max(.12, q[3] * .55)), (q[0] + .5 * L * math.sin(g), q[1] + .6, q[2] + .5 * L * math.cos(g), .11), (q[0] + L * math.sin(g), q[1] + .8, q[2] + L * math.cos(g), .04)], 5, .12, i * 9 + j)
        c.cloud(e[0], e[1] + (1.6 if i < 2 else .5), e[2] + .5 * (i < 2), *half, puffs=14, puff=(.9, 1.5), flat=.45, yaw=.5 * i, low=-.1, k=.35)
    c.cloud(5.6, 17.4, -5.3, 2.4, 1.6, 2.2, puffs=8, flat=.4)
    c.cloud(5.2, 18.6, -7.9, 2.0, 1.5, 1.8, puffs=8, flat=.4)
    c.cloud(-8.7, 11.6, -5.5, 2.0, 1.1, 1.6, puffs=10, puff=(.7, 1.2), flat=.5, yaw=.5)
    return t


def finish(t):
    t.make_wood(16000)
    t.ink()
    t.moss_dabs(420)
    t.shelves([(-20, 4.6, 5, .95, -1, 1), (60, 5.6, 4, .85, 0, 0), (200, 4.4, 4, .9, -1, 0), (-80, 3.4, 4, .9, -1, 1), (140, 7.4, 3, .7, 2, -2)])
    t.make_leaves()
    t.hang_moss(190, length=(1.6, 5.4), width=(.9, 1.5), each=(2, 5), willow=True, gap=.50, power=1.2, spread=.55)
    t.hang_moss(56, length=(1.6, 5.6), wood=18, seed=3, power=1.1, each=(7, 12))
    return t


if __name__ == '__main__':
    finish(build()).save(HERE / 'lean.glb')
