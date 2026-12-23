"""Terrace cypress: a fluted mountain of a trunk under flat shelves of leaf, stacked like peaks in an ink scroll.

Borrowed from old bald cypress: the buttressed, fluted foot, the knees that rise from the mud, the flat old crown.
    python3 art/bog-tree/ideas/cypress/cypress.py
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / 'kit'))
import numpy as np
from paint import Tree


def build():
    t = Tree('BogTree_Cypress', 11, leaf='feather', moss_amount=.02)
    w, c = t.wood, t.crown
    r = np.random.RandomState(11)
    trunk = [(0, -.7, 0, 4.2), (0, .8, 0, 3.55), (.05, 2.6, 0, 2.95), (.15, 5, -.1, 2.45), (.1, 8, -.25, 2.1), (-.25, 11, -.3, 1.75),
             (-.1, 14, -.1, 1.35), (.35, 16.6, .1, .9), (.2, 18.6, -.1, .45)]
    w.add(trunk, k=.6, flute=(.10, .13, .15, .15, .14, .12), lobes=11, twist=.05, seed=3)
    # Buttresses: walls of wood that fall from the trunk to the mud, no two alike.
    for i, a in enumerate((8, 41, 78, 112, 150, 196, 231, 262, 300, 334)):
        a = math.radians(a + r.uniform(-5, 5))
        s, k = math.sin(a), math.cos(a)
        top, reach = r.uniform(4.6, 8.2), 5.05 + r.uniform(-.25, .2)
        bend = r.uniform(-.35, .35)
        path = [(1.5 * s, top, 1.5 * k, .55), (2.5 * s + bend * k, top * .60, 2.5 * k - bend * s, .52),
                (3.5 * s + bend * k, top * .30, 3.5 * k - bend * s, .50), (4.4 * s, .95, 4.4 * k, .46), (reach * s, .15, reach * k, .34)]
        w.add(path, k=.55, fin=.10, seed=i, flute=.10, lobes=5)
    # The three long roots run on along the plan as low ridges with side roots.
    for i, (main, w0) in enumerate((([(-1.6, 5.2, -1.8), (-2.9, 3.1, -3.5), (-4., 2.1, -5.2), (-4.9, 1.5, -6.9), (-5.4, .7, -8.4), (-5.6, .0, -9.3)], .74),
                                    ([(1.6, 6.0, -1.8), (2.8, 3.4, -3.5), (3.9, 2.2, -5.2), (4.9, 1.5, -6.9), (5.4, .7, -8.4), (5.6, .0, -9.3)], .74),
                                    ([(-1.8, 5.0, 1.2), (-3.9, 2.7, 2.3), (-5.9, 1.9, 3.3), (-7.6, 1.4, 4.3), (-9.0, .7, 5.6), (-9.7, .0, 6.3)], .80))):
        w.add([(*p, w0 * (1 - .09 * j)) for j, p in enumerate(main)], k=.5, fin=.12, seed=20 + i, flute=.14, lobes=6)
        for s in (-1, 1):
            q = np.array(main[1:], float)
            d = np.gradient(q, axis=0)
            side = np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0]))
            side /= np.linalg.norm(side, axis=1)[:, None]
            q = q * [1, .55, 1] + s * side * np.linspace(.35, .85, len(q))[:, None]
            w.add([(*p, .42 - .04 * j) for j, p in enumerate(q)], k=.4, fin=.10, seed=30 + i * 2 + s, flute=.1, lobes=5, wiggle=.08)
    # Knees: families of rounded cones where the plan has free stumps, a few more along the roots.
    for k, (x, z, fam) in enumerate(((8.5, 3, [(.0, .3, 2.7, .62), (-.45, -.8, 1.7, .5), (.45, -.75, 1.2, .42), (.42, 1.0, 1.5, .45), (-.45, 1.0, .9, .4)]),
                                     (-7.5, 10, [(.1, -.4, 2.4, .6), (-.45, .6, 1.8, .5), (.45, .7, 1.1, .42), (-.4, -1.0, 1.1, .4), (.0, 1.1, .7, .38)]),
                                     (5.5, 11, [(-.2, .2, 2.9, .62), (.45, -.8, 1.9, .5), (-.4, -1.0, 1.2, .42), (.45, .9, 1.4, .45), (-.4, 1.05, .8, .4)]))):
        for j, (dx, dz, h, rad) in enumerate(fam):
            lean = r.uniform(-.12, .12, 2)
            w.add([(x + dx, -.5, z + dz, rad * 1.25), (x + dx, h * .35, z + dz, rad * .82), (x + dx + lean[0], h * .75, z + dz + lean[1], rad * .56),
                   (x + dx + lean[0], h, z + dz + lean[1], rad * .46)], k=.35, flute=.13, lobes=6, seed=50 + k * 5 + j)
    # Limbs leave the trunk almost level and carry the shelves.
    #        angle  leaves  reach  height  half widths    yaw
    shelves = [(50, 6.9, 7.2, 9.3, 3.1, 2.4), (-47, 9.0, 7.4, 11.8, 3.4, 2.6), (136, 9.2, 7.4, 12.0, 3.3, 2.6), (-134, 7.4, 7.8, 9.8, 3.2, 2.5),
               (72, 11.6, 6.4, 14.6, 3.1, 2.5), (-104, 12.4, 6.0, 15.4, 3.0, 2.5)]
    for i, (a, y0, reach, y1, rx, rz) in enumerate(shelves):
        a = math.radians(a)
        s, k = math.sin(a), math.cos(a)
        r0 = .95 if i < 4 else .7
        path = w.add([(.4 * s, y0 - .8, .4 * k, r0 * 1.1), (1.7 * s, y0, 1.7 * k, r0), (reach * .5 * s, y0 + .55 * (y1 - y0) - .5, reach * .5 * k, r0 * .72),
                      (reach * .85 * s, y1 - .7, reach * .85 * k, r0 * .45), (reach * 1.15 * s, y1 - .1, reach * 1.15 * k, .16)],
                     k=.6, flute=.12, lobes=6, seed=70 + i, wiggle=.28)
        for j in range(5):
            b = path[int(len(path) * (.42 + .11 * j))]
            g = a + (1 if j % 2 else -1) * r.uniform(.6, 1.1)
            L = r.uniform(1.8, 2.9)
            w.tube([(*b[:3], max(.12, b[3] * .55)), (b[0] + .5 * L * math.sin(g), b[1] + .25, b[2] + .5 * L * math.cos(g), .11),
                    (b[0] + L * math.sin(g), b[1] + .7, b[2] + L * math.cos(g), .04)], 5, .12, i * 9 + j)
        c.cloud(reach * s, y1 + .25, reach * k, rx, .85, rz, puffs=20, puff=(.6, 1.1), flat=.6, yaw=a, low=-.05)
        c.cloud(reach * .62 * s + 1.4 * k, y1 + .1, reach * .62 * k - 1.4 * s, rx * .5, .6, rz * .55, puffs=7, puff=(.55, .9), flat=.6, yaw=a, low=-.05)
    # The old flat top: a table of leaf, broken on one side.
    for x, y, z, rx, rz in ((-1.6, 19.2, -.6, 4.2, 3.3), (2.9, 18.5, .9, 3.4, 2.7), (.6, 19.8, -2.2, 3.3, 2.4), (-3.4, 18.0, 2.0, 2.4, 1.9)):
        c.cloud(x, y, z, rx, .95, rz, puffs=18, puff=(.7, 1.25), flat=.6, low=-.05)
        w.add([(.1, 15.4 + .3 * abs(x) * .2, 0, .75), (x * .5, 17.2, z * .5, .45), (x, y - .2, z, .16)], k=.5, flute=.1, lobes=5, seed=90 + int(9 * x), wiggle=.2)
    return t


def finish(t):
    t.make_wood(15500)
    t.ink()
    t.moss_dabs(380)
    t.shelves([(-24, 5.0, 4, .95), (62, 4.2, 3, .85), (118, 6.0, 4, .9), (205, 4.6, 4, .95), (-100, 5.6, 3, .85), (24, 8.6, 2, .7)])
    t.make_leaves()
    t.hang_moss(58, wood=14)
    return t


if __name__ == '__main__':
    finish(build()).save(HERE / 'cypress.glb')
