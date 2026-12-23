"""Split elder: one trunk torn in two by age. Two living halves lean apart round a hollow, a dead shard stands between them.

Borrowed from old crack willow and hollow cypress: the trunk that splits under its own weight and goes on growing.
    python3 art/bog-tree/split/split.py
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np
from paint import Tree


def build():
    t = Tree('BogTree_Split', 23, leaf='round', moss_amount=.05)
    w, c = t.wood, t.crown
    r = np.random.RandomState(23)
    left = [(-1.8, -.7, .1, 3.3), (-2.1, 1., .1, 2.95), (-2.6, 3.4, 0, 2.35), (-3.2, 6.2, -.2, 1.95), (-4.3, 9., -.3, 1.6), (-5.0, 11.8, 0, 1.25), (-4.8, 14.2, .2, .8), (-5.2, 16.4, .1, .35)]
    right = [(2.1, -.7, -.2, 3.1), (2.3, 1., -.2, 2.7), (2.6, 3.2, -.3, 2.05), (3.3, 5.8, -.4, 1.65), (4.7, 8.2, -.3, 1.35), (5.7, 10.4, 0, 1.0), (5.6, 12.6, .3, .65), (6.2, 14.4, .4, .28)]
    w.add(left, k=.7, flute=(.10, .15, .17, .17, .14, .12), lobes=9, twist=.10, seed=2)
    w.add(right, k=.7, flute=(.10, .15, .17, .17, .14, .12), lobes=8, twist=-.12, seed=5)
    # The dead heart: a tall broken shard at the back and two short ones.
    w.add([(.2, -.7, -2.4, 2.4), (.1, 1.5, -2.7, 1.8), (.0, 4., -2.9, 1.15), (.3, 6.6, -3.0, .75), (.1, 8.6, -3.1, .42), (.5, 10.4, -3.2, .05)], k=.6, flute=.22, lobes=7, twist=.2, seed=8)
    w.add([(1.2, 3., -2.9, .8), (1.4, 5.4, -3.2, .5), (1.8, 7.2, -3.3, .05)], k=.4, flute=.2, lobes=5, seed=9)
    # Fallen-in wood fills the hollow, so nobody takes it for a room.
    w.add([(-1.4, .5, 1.0, .7), (.1, .75, 1.7, .55), (1.6, .5, 2.8, .5)], k=.4, flute=.2, lobes=6, seed=10)
    # Burls and a rim for the side windows.
    for x, y, z, s in ((-4.1, 4.4, 1.1, 1.35), (-3.0, 2.0, 3.0, 1.1), (4.0, 3.4, .9, 1.25), (3.0, 6.3, .8, .8), (2.4, 1.6, -3.2, 1.2), (-2.6, 6.6, -1.6, .9), (-3.0, 8.4, .9, .8)):
        w.blob(x, y, z, s, .8)
    # Roots: broad toes round the foot, long ones along the plan.
    for i, a in enumerate((-22, 24, 62, 98, 152, 178, 206, 255, 285, 312)):
        a = math.radians(a + r.uniform(-5, 5))
        s, k = math.sin(a), math.cos(a)
        h, reach = r.uniform(2.4, 4.6), 5.05 + r.uniform(-.2, .2)
        b = r.uniform(-.4, .4)
        w.add([(2.0 * s, h, 2.0 * k, .7), (3.2 * s + b * k, h * .52, 3.2 * k - b * s, .72), (4.3 * s + b * k, .8, 4.3 * k - b * s, .62), (reach * s, .1, reach * k, .4)],
              k=.6, fin=.12, seed=i, flute=.14, lobes=6)
    for i, (main, w0) in enumerate((([(-2.4, 4.0, -1.8), (-3.2, 2.7, -3.7), (-4., 2.1, -5.2), (-4.9, 1.5, -6.9), (-5.4, .7, -8.4), (-5.6, .0, -9.3)], .84),
                                    ([(2.4, 4.0, -1.8), (3.0, 2.8, -3.7), (3.9, 2.0, -5.2), (4.9, 1.5, -6.9), (5.4, .7, -8.4), (5.6, .0, -9.3)], .84),
                                    ([(-2.8, 4.4, 1.2), (-4.2, 2.8, 2.4), (-5.9, 2.0, 3.3), (-7.6, 1.5, 4.3), (-9.0, .8, 5.6), (-9.7, .0, 6.3)], .90))):
        w.add([(*p, w0 * (1 - .08 * j)) for j, p in enumerate(main)], k=.5, fin=.12, seed=20 + i, flute=.16, lobes=7, wiggle=.12)
        for s in (-1, 1):
            q = np.array(main[1:], float)
            d = np.gradient(q, axis=0)
            side = np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0]))
            side /= np.linalg.norm(side, axis=1)[:, None]
            q = q * [1, .6, 1] + s * side * np.linspace(.35, .85, len(q))[:, None]
            w.add([(*p, .44 - .04 * j) for j, p in enumerate(q)], k=.4, fin=.10, seed=30 + i * 2 + s, flute=.12, lobes=5, wiggle=.12)
    w.toes(300, skip=(1,))
    # The free stumps are pieces of the lost third of the trunk: split shells, still standing.
    for k, (x, z, turn) in enumerate(((8.5, 3, .3), (-7.5, 10, 2.2), (5.5, 11, 4.0))):
        for j in range(5):
            a = turn + j * 1.05
            h = (2.7, 1.9, 1.2, 1.0, 2.2)[j] * (1.05, .9, 1.1)[k]
            dx, dz = .42 * math.sin(a), .82 * math.cos(a)
            w.add([(x + dx * 1.15, -.5, z + dz * 1.15, .52), (x + dx, h * .5, z + dz, .36), (x + dx * .95, h * .82, z + dz * .95, .26), (x + dx * .8, h, z + dz * .8, .05)],
                  k=.3, flute=.2, lobes=5, seed=50 + k * 5 + j)
    # The hollow: a chamber open to the sky, a tall mouth in front, a slit behind, a window in each half.
    w.cut([(0, 1.7, 0, .9), (0, 3.4, .1, 1.35), (0, 6., .1, 1.7), (0, 9.5, .1, 2.5)], .5)
    w.cut([(.05, 1.7, .5, 1.0), (.1, 1.75, 3., 1.08), (.15, 1.95, 6., 1.2)], .3)
    w.cut([(.1, 3.3, 1., 1.2), (.1, 3.5, 6., 1.55)], .3)
    w.cut([(.1, 5.4, 0, 1.3), (.1, 5.8, 6., 1.9)], .35)
    w.cut([(-4.2, 4.5, 1.2, .62), (-6.6, 4.6, 2.0, .85)], .3)
    w.cut([(4.0, 3.5, 1.0, .58), (6.4, 3.6, 1.7, .8)], .3)
    w.cut([(-1.5, 4.8, -2., .5), (-2.4, 5.2, -6., .8)], .3)
    # Limbs and two crowns that lean away from each other, open sky between.
    limbs = [  # from           via                  to (x, y, z)          r     cloud half widths
        ((-3.9, 8.0, .3), (-4.8, 9.4, 3.2), (-7.9, 12.4, 6.6), .80, (2.2, 1.2, 1.8)),
        ((-4.0, 8.6, -.8), (-4.7, 10.4, -3.4), (-7.2, 13.4, -7.0), .80, (2.6, 1.4, 2.1)),
        ((-4.9, 12.0, .3), (-5.4, 14.8, .9), (-5.4, 17.7, 1.1), .75, (3.6, 2.3, 3.0)),
        ((-4.9, 12.6, -.2), (-4.4, 15.6, -1.8), (-4.0, 18.5, -2.4), .7, (3.4, 2.1, 2.9)),
        ((4.3, 7.6, .0), (5.0, 9.0, 3.0), (8.0, 12.0, 6.5), .72, (2.0, 1.1, 1.7)),
        ((4.6, 8.4, -.8), (5.2, 9.8, -3.4), (7.4, 12.6, -7.0), .72, (2.4, 1.3, 2.0)),
        ((5.6, 10.6, .1), (5.8, 13.4, .0), (5.7, 16.8, -.6), .65, (3.3, 2.1, 2.8)),
    ]
    for i, (a, b, e, r0, half) in enumerate(limbs):
        path = w.add([(*a, r0), (*b, r0 * .8), (*e, r0 * .4), (e[0] * 1.12, e[1] + 1., e[2] * 1.2, .14)], k=.6, flute=.13, lobes=6, seed=70 + i, wiggle=.22)
        for j in range(6):
            q = path[int(len(path) * (.40 + .09 * j))]
            g = r.uniform(0, 6.28)
            L = r.uniform(1.5, 2.6)
            w.tube([(*q[:3], max(.12, q[3] * .55)), (q[0] + .5 * L * math.sin(g), q[1] + .5, q[2] + .5 * L * math.cos(g), .11), (q[0] + L * math.sin(g), q[1] + 1.2, q[2] + L * math.cos(g), .04)], 5, .12, i * 9 + j)
        c.cloud(e[0], e[1] + .7, e[2], *half, puffs=15, puff=(1.0, 1.75) if half[0] > 3 else (.75, 1.35), flat=.5, yaw=.4 * i, low=-.2, k=.35)
    # Loose tufts between the great masses, so that no outline closes to a ball.
    for i, (x, y, z, a, b) in enumerate(((-10.4, 12.6, 4.4, 1.3, .8), (-9.8, 15.0, -4.0, 1.6, 1.0), (10.2, 12.2, 4.6, 1.2, .7), (9.4, 13.8, -4.4, 1.5, .9))):
        c.cloud(x, y, z, a, b, a * .8, puffs=8, puff=(.7, 1.15), flat=.5, yaw=i, k=.4)
        w.add([(x * .55, y - 2.2, z * .6, .30), (x * .8, y - .9, z * .85, .2), (x, y + .2, z, .08)], k=.4, flute=.1, lobes=4, seed=190 + i, wiggle=.25)
    # Dead wood: old limbs that lost their leaves and still reach out of the crown.
    for i, (a, b, e, r0) in enumerate((((-5.2, 13.5, .6), (-8.0, 17.4, .4), (-10.6, 19.8, 1.6), .42), ((5.4, 12.5, -.2), (7.4, 16.6, -1.6), (9.6, 19.4, -1.2), .38), ((4.6, 7.4, .6), (7.4, 8.4, 1.4), (10.4, 10.0, .6), .55),
                                       ((-4.4, 7.2, .4), (-7.2, 8.6, .4), (-10.2, 9.6, -.8), .5))):
        path = w.add([(*a, r0), (*b, r0 * .62), (*e, .10)], k=.45, flute=.12, lobes=5, seed=170 + i, wiggle=.3)
        for j in range(4):
            q = path[int(len(path) * (.42 + .14 * j))]
            g = r.uniform(0, 6.28)
            L = r.uniform(1.2, 2.4)
            w.tube([(*q[:3], max(.10, q[3] * .6)), (q[0] + .5 * L * math.sin(g), q[1] + .35 * L, q[2] + .5 * L * math.cos(g), .09), (q[0] + .8 * L * math.sin(g + .5), q[1] + .9 * L, q[2] + .8 * L * math.cos(g + .5), .03)], 5, .14, 400 + i * 9 + j)
    return t


def finish(t):
    t.make_wood(16000)
    t.ink()
    t.moss_dabs(420)
    t.shelves([(-38, 5.4, 5, .95), (48, 5.0, 4, .9), (100, 5.4, 3, .8), (190, 4.6, 4, .95), (-95, 7.6, 4, .85), (150, 3.4, 3, .8), (-15, 2.0, 2, .6)])
    t.make_leaves()
    t.hang_moss(80, length=(1.4, 6.4), wood=18, power=1.2, each=(9, 14))
    return t


if __name__ == '__main__':
    finish(build()).save(HERE / 'split.glb')
