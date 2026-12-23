"""What both forges share: basalt laid in level courses, walls that lean inward as they rise, square openings under one stone, rough timber, a charcoal fire.

The forms are those of smithies and charcoal furnaces from before the age of machines.
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
from functools import partial

import numpy as np

import plain

from bits import lantern, tally
from clay import WASH, Model, Plan, X, Y, Z, noise, ramp, rot, unit
from gothic import UP, Look, base, basis, box, brush, courses, facade, ink, loft, mist, oblong, posts, slates, strip
from palette import FIRE as P

L = Look(stone='0f1012 24272a 42474a 6a6f70 a09e98', roof='0e0a09 211813 3b2c23 5c473a 8a7260', oak='0f0b08 21160e 3d2a1b 60452f 8a6848',
         iron='0e0d0d 1b1a1a 302e2d 54504c', light='5a1604 c2480c ff9a38 ffdc92', ink='090807', edge='b3a28c')
TURN = rot('y', 180)                                        # the plan has its big door at the back; here it is in front
FRONT, REAR, DOOR = 3.36, -3.36, .5
HEARTH = np.array([0., 0., -.5])


def hatch(m, c, n, w, h):
    """A square hole with fire behind it, under one flat stone."""
    with m.at(c, basis(n)):
        m.add([(-w, -h, .012), (w, -h, .012), (w, h, .012), (-w, h, .012)], [(0, 1, 2), (0, 2, 3)], ramp(L.light, [.62, .62, .20, .20]), WASH, glow=.9)
        box(m, (-w - .12, h, .0), (w + .12, h + .12, .07), L.stone, .10, '')


def coals(m):
    """The hearth: a raised bed of fire on a block of cut stone, open on all four sides under the hood."""
    top = 1.02
    with m.at((0, 0, -.5)):
        for n, w, d in ((Z, 1.36, .86), (-Z, 1.36, .86), (X, .86, 1.36), (-X, .86, 1.36)):
            r = np.cross(Y, n)
            for y0, y1, o, t in ((0, .26, .06, .30), (.26, top, .0, .42)):
                q = [-r * (w + o) + n * (d + o), r * (w + o) + n * (d + o)]
                strip(m, [p + Y * y0 for p in q], [p + Y * y1 for p in q], n, ramp(L.stone, t - .16), ramp(L.stone, t + .10), crease=20)
            courses(m, n, n * d, -w, w, .28, top, lambda u, v: np.ones(np.shape(u), bool), L.stone, lambda u, v: .50, .37, .8, seed=int(5 + n[0] + 2 * n[2]))
        for x in (-.86, 0., .86):                           # ash holes with fire behind them
            for n in (Z, -Z):
                hatch(m, (x, .52, n[2] * .862), n, .20, .17)
        for a, b in (((-1.46, top, .60), (1.46, top + .14, .95)), ((-1.46, top, -.95), (1.46, top + .14, -.60)), ((-1.46, top, -.60), (-1.10, top + .14, .60)), ((1.10, top, -.60), (1.46, top + .14, .60))):
            box(m, a, b, L.stone, .14, '')                  # the rim: broad cut stones
        r = np.random.RandomState(4)
        m.add([(-1.10, top + .05, -.60), (1.10, top + .05, -.60), (1.10, top + .05, .60), (-1.10, top + .05, .60)], [(0, 2, 1), (0, 3, 2)], ramp(L.light, .52), WASH, glow=1.)
        for x in np.linspace(-.98, .98, 7):
            for z in np.linspace(-.46, .46, 4):
                e = abs(x) / 1.1 + abs(z) / .6
                s = r.uniform(.14, .24)
                m.chunk((x + r.uniform(-.05, .05), top + .07 + s * .3, z + r.uniform(-.05, .05)), (s * 1.3, s, s), '0c0807 1c0f0b 4a1c0d a8481a', .03, .01, rot('y', r.uniform(0, 90)) @ rot('x', r.uniform(-20, 20)), 'd', tone=.25 - .28 * e + r.uniform(-.1, .1))
        for x, z, h in ((-.52, .05, .70), (-.05, -.12, .98), (.42, .10, .78)):       # low flames
            for a in (0, 90):
                with m.at((x, top + .08, z), rot('y', a + 20)):
                    m.add([(-.13, 0, 0), (.13, 0, 0), (.09, h * .45, 0), (.0, h, 0), (-.11, h * .4, 0)], [(0, 1, 2), (0, 2, 4), (4, 2, 3), (2, 1, 0), (4, 2, 0), (3, 2, 4)], ramp(L.light, np.array([.95, .95, .70, .40, .70])), WASH, glow=1., bake=False)


def tools(m):
    """What the work needs, worn, on the broad ledges of the walls: the floor stays free."""
    y = 1.53
    for i, (z, l) in enumerate(((.30, 1.25), (-.02, 1.15), (.22, 1.3))):               # shovels, laid down side by side
        x = 3.84 + i * .16
        m.beam((x, y + .05, z - l * .5), (x, y + .05, z + l * .42), .05, .05, L.oak, .0, 2, tone=.20)
        box(m, (x - .07, y + .01, z + l * .42), (x + .07, y + .07, z + l * .42 + .26), L.iron, .26, '')
    with m.at((-4.0, y, 1.35), rot('y', 90)):               # an anvil on its block, a hammer beside it
        box(m, (-.20, 0, -.16), (.20, .16, .16), L.oak, .10, '')
        box(m, (-.13, .16, -.09), (.13, .26, .09), L.iron, .05, '')
        box(m, (-.32, .26, -.11), (.28, .39, .11), L.iron, .28, '')
        m.beam((.40, .05, -.12), (.86, .05, .06), .05, .05, L.oak, .0, 2, tone=.2)
        box(m, (.80, .0, -.03), (.94, .12, .16), L.iron, .22, '')
    tally(m, (-3.96, 1.12, 3.27), X, Y, 2, .26, .085, 'cfc3ae', .045)


slope, batter, collar = partial(plain.slope, L=L), partial(plain.batter, L=L), partial(plain.collar, L=L)


def mouth(m, c, y, w, d, deep=.7):
    """The open top: dark sides, fire below."""
    q = lambda a, b, h: [np.array([c[0] + s * a, h, c[2] + t * b]) for s, t in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
    lo, hi = q(w * .82, d * .82, y - deep), q(w, d, y + .04)
    for i in range(4):
        j = (i + 1) % 4
        strip(m, [lo[i], lo[j]], [hi[i], hi[j]], 2 * np.array([c[0], y, c[2]]) - lo[i] - lo[j], ramp(L.light, .36), ramp(L.stone, .08), crease=20)
    v = np.array([np.mean(lo, 0), *lo])
    m.add(v, [(0, 1 + i, 1 + (i + 1) % 4) for i in range(4)], ramp(L.light, np.array([.80, .44, .44, .44, .44])), WASH, glow=1.)


def low(name, seed, front):
    """Walls to head height, the fire, the tools and the lights. front: where stone piers stand in the front wall."""
    p = Plan('forge')
    m = Model(name, seed, dict(P, shade='2a2624'))
    base(m, p, L, '241f1c', '4a4744 625d57 7f776c', skip=lambda r, c: r in (3, 4) and 3 <= c <= 5)
    mist(m, p, '6f665b')
    with m.at((0, 0, 0), TURN):
        posts(m, L, [(x, 3.10, w, .74) for x, w in front] + [(x, -3.12, .58, .72) for x in (-4.18, -1.4, 1.4, 4.18)]
              + [(-4.12, z, .72, .56) for z in (-.22, 2.45, -2.78)] + [(4.12, z, .72, .56) for z in (1.05, -1.05)], .04)
        coals(m)
        tools(m)
        for i, (x, w) in enumerate(front):                  # soot low on the piers
            brush(m, (x + (.10 if i % 2 else -.10), 2.18, 3.485), Z, (0, -1, 0), 1.6, .26, L.ink, .012, cell=i % 4)
        for x in (DOOR - 1.28, DOOR + 1.28):
            lantern(m, (x, 1.62, 3.53), .13, 'ffb45c', L.iron, reach=1.9, hang=0, light='FFA050')
        m.lamp((0, 1.8, -.4), 'ff9a45', 4.4)
        m.lamp((DOOR, 1.4, 4.0), 'ff8c3c', 2.8)
    return m
