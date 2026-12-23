"""Banyan court: a bundle of fused columns under one wide roof, with pillar roots standing on every root of the plan.

Borrowed from banyan and strangler fig: the lattice trunk, the roots that drop from the limbs and turn into pillars.
    python3 art/bog-tree/banyan/banyan.py
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np
from paint import Tree
from wood import inside


def build():
    t = Tree('BogTree_Banyan', 41, leaf='round', moss_amount=.03)
    w, c = t.wood, t.crown
    r = np.random.RandomState(41)
    w.add([(0, -.7, 0, 2.6), (0, 2, 0, 2.2), (.1, 5, -.1, 1.9), (0, 8, 0, 1.8), (.1, 11, -.1, 1.45), (0, 14.6, 0, .7)], k=.5, flute=.2, lobes=8, twist=.12, seed=3)
    # The columns: roots of a strangler that swallowed its host long ago.
    for i in range(13):
        a = i * 2 * math.pi / 13 + r.uniform(-.14, .14)
        s, k = math.sin(a), math.cos(a)
        R = 4.35 + r.uniform(-.5, .35)
        tw = r.uniform(-.5, .5)
        s2, k2 = math.sin(a + tw), math.cos(a + tw)
        rad = r.uniform(.46, .78)
        w.add([(R * 1.06 * s, -.5, R * 1.06 * k, rad * 1.5), (R * s, .7, R * k, rad * 1.1), (R * .84 * s, 2.6, R * .84 * k, rad), (R * .66 * s2, 5., R * .66 * k2, rad * .95), (1.6 * s2, 7.6, 1.6 * k2, rad * 1.05), (1.0 * s2, 9.4, 1.0 * k2, rad)],
              k=.32, flute=.16, lobes=5, twist=.3, seed=10 + i, wiggle=.16)
    for i in range(9):      # cross braces that weld the columns
        a = r.uniform(0, 6.28)
        y = r.uniform(1.2, 5.6)
        R = 3.9 - .30 * y
        b = a + r.uniform(.5, .9) * (1 if i % 2 else -1)
        w.add([(R * math.sin(a), y, R * math.cos(a), .34), (R * 1.04 * math.sin((a + b) / 2), y + .5, R * 1.04 * math.cos((a + b) / 2), .30), (R * .96 * math.sin(b), y + 1.3, R * .96 * math.cos(b), .34)], k=.35, flute=.1, lobes=4, seed=30 + i)
    # Pillars. Each stands on wall tiles and carries a limb.
    pillars = [  # x, z of the foot   half spread    limb height  strands
        (8.5, 3.0, .55, 1.05, 8.6, 6), (5.5, 11.0, .55, 1.05, 9.0, 6), (-7.5, 10.0, .55, 1.05, 8.8, 6), (-4.7, -6.6, .8, .7, 9.0, 5), (4.8, -6.7, .8, .7, 9.0, 5), (-7.6, 4.3, .8, .6, 8.4, 5)]
    for k, (x, z, sx, sz, top, n) in enumerate(pillars):
        for j in range(n):
            a = j * 6.283 / n + k
            dx, dz = sx * math.sin(a) * (1 if j else .1), sz * math.cos(a) * (1 if j else .1)
            rad = (.40 if j == 0 else .25) * r.uniform(.85, 1.15)
            w.add([(x + dx * 1.05, -.4, z + dz * 1.05, rad * 1.8), (x + dx * .85, .8, z + dz * .85, rad * 1.15), (x + dx * .5, 3., z + dz * .5, rad), (x + dx * .42, 6., z + dz * .42, rad * .9), (x + dx * .7, top, z + dz * .7, rad)],
                  k=.28, flute=.14, lobes=5, twist=.3, seed=50 + k * 7 + j, wiggle=.12)
    # Low roots join trunk and pillars along the plan.
    for i, main in enumerate(([(-2.4, 1.6, -3.), (-3.4, 1.3, -4.6), (-4.6, 1.0, -6.6), (-5.4, .5, -8.4), (-5.6, .0, -9.3)], [(2.4, 1.6, -3.), (3.4, 1.3, -4.6), (4.7, 1.0, -6.6), (5.4, .5, -8.4), (5.6, .0, -9.3)],
                              [(-3.4, 1.6, 1.8), (-5.4, 1.2, 3.), (-7.4, 1.0, 4.2), (-9.0, .6, 5.6), (-9.7, .0, 6.3)])):
        for s in (-1, 0, 1):
            q = np.array(main, float)
            d = np.gradient(q, axis=0)
            side = np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0]))
            side /= np.linalg.norm(side, axis=1)[:, None]
            q = q * [1, 1 if s == 0 else .65, 1] + s * side * np.linspace(.6, .8, len(q))[:, None]
            w.add([(*p, .46 - .05 * j) for j, p in enumerate(q)], k=.35, fin=.08, seed=90 + i * 3 + s, flute=.12, lobes=5, wiggle=.2)
    w.toes(500)
    # Limbs: low, long and level, each to its pillar and beyond.
    limbs = [((8.5, 8.8, 3.0), .95, (10.0, 11.3, 6.2)), ((5.5, 9.2, 11.0), .92, (7.4, 11.7, 11.9)), ((-7.5, 9.0, 10.0), 1.0, (-8.1, 11.4, 11.9)), ((-4.7, 9.2, -6.6), .90, (-7.3, 12.3, -8.7)),
             ((4.8, 9.2, -6.7), .95, (7.7, 12.1, -9.1)), ((-7.6, 8.7, 4.3), .85, (-10.2, 10.6, 7.6)), ((-6.6, 10.4, -4.0), .75, (-10., 11.4, -6.0))]
    for i, (p, r0, e) in enumerate(limbs):
        a = math.atan2(p[0], p[2])
        s, k = math.sin(a), math.cos(a)
        path = w.add([(.8 * s, 7.4, .8 * k, r0 * 1.1), (2.6 * s, 8.1, 2.6 * k, r0), (p[0] * .62, 8.7, p[2] * .62, r0 * .8), (*p, r0 * .62), (*e, .16)], k=.55, flute=.14, lobes=6, seed=120 + i, wiggle=.22)
        for j in range(9):
            q = path[int(len(path) * (.28 + .078 * j))]
            g = a + (1 if j % 2 else -1) * r.uniform(.5, 1.3)
            L = r.uniform(1.8, 3.2)
            w.tube([(*q[:3], max(.13, q[3] * .5)), (q[0] + .5 * L * math.sin(g), q[1] + .8, q[2] + .5 * L * math.cos(g), .11), (q[0] + L * math.sin(g), q[1] + 1.6, q[2] + L * math.cos(g), .04)], 5, .15, i * 11 + j)
            # Hanging roots in uneven groups; only over wall tiles do they reach the mud.
            if j % 2 == 0:
                for m in range(r.randint(2, 6)):
                    x, z = q[0] + r.normal() * .5, q[2] + r.normal() * .5
                    y = q[1] - .2
                    land = inside(x, z) > .25
                    low = -.1 if land and r.rand() < .6 else 6.1 + r.uniform(0, 1.6)
                    if y - low < .5:
                        continue
                    w.tube([(x, y, z, .09), (x + r.normal() * .08, (y + low) / 2, z + r.normal() * .08, .065), (x + r.normal() * .05, low, z + r.normal() * .05, .03 if low > 1 else .13)], 4, .05, 900 + i * 50 + j * 7 + m, .9)
    # Its young: leaf masses of every size over the pillars, kept off the four lines of sight to the trunk.
    for i, (x, y, z, rx, ry, rz, turn) in enumerate(((10.0, 11.8, 6.6, 2.1, 1.1, 1.7, .3), (7.6, 12.2, 12.0, 2.0, 1.1, 1.7, 0), (-8.2, 11.9, 12.0, 2.5, 1.3, 2.0, .1), (-10.8, 11.2, 7.8, 1.7, .9, 1.5, .4),
                                                     (-7.4, 12.8, -8.8, 2.4, 1.3, 2.0, .7), (-10.4, 12.0, -6.2, 1.7, .9, 1.5, .5), (7.8, 12.6, -9.2, 2.7, 1.4, 2.1, -.5))):
        c.cloud(x, y, z, rx, ry, rz, puffs=14, puff=(.7, 1.3), flat=.55, yaw=turn, low=-.1, k=.4)
    # A curtain of roots round the trunk: groups of thin ones, some already in the ground, some still reaching.
    for g in range(15):
        a = g * 6.283 / 15 + r.uniform(-.15, .15)
        R = r.uniform(3.3, 4.9)
        for m in range(r.randint(2, 6)):
            x, z = R * math.sin(a) + r.normal() * .38, R * math.cos(a) + r.normal() * .38
            if inside(x, z) < .3:
                continue
            low = -.1 if r.rand() < .55 else r.uniform(2.4, 5.6)
            w.tube([(x * .86, r.uniform(8.2, 9.4), z * .86, .10), (x * .97 + r.normal() * .1, 5.5 + low * .2, z * .97, .07), (x, low, z, .025 if low > 1 else .15)], 4, .07, 3000 + g * 9 + m, .9)
    # The mountain: one great crown in steps, far above the young ones.
    for x, y, z, a, b in ((-1.0, 19.3, -.6, 3.8, 1.8), (4.4, 16.6, -3.4, 3.2, 1.5), (-4.6, 17.2, -3.6, 3.5, 1.7), (-4.4, 16.4, 3.2, 3.1, 1.5), (3.9, 17.4, 2.8, 3.0, 1.5), (2.4, 18.2, -1.0, 2.6, 1.4)):
        c.cloud(x, y, z, a, b, a * .88, puffs=17, puff=(.95, 1.75), flat=.5, low=-.12, k=.35)
        w.add([(0, 10.6, 0, 1.0), (x * .5, (10.2 + y) / 2, z * .5, .6), (x, y - .3, z, .18)], k=.5, flute=.12, lobes=5, seed=150 + int(7 * x), wiggle=.2)
    return t


def finish(t):
    t.make_wood(19000)
    t.ink()
    t.moss_dabs(380)
    t.shelves([(-14, 4.4, 4, .85), (70, 3.6, 3, .8), (128, 5.0, 4, .85), (215, 4.4, 4, .9), (-80, 5.2, 3, .8)])
    t.make_leaves()
    t.hang_moss(80, length=(1.4, 5.6), wood=20, power=1.2, each=(8, 13))
    return t


if __name__ == '__main__':
    finish(build()).save(HERE / 'banyan.glb')
