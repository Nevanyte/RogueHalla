"""Forge: a heavy hall of basalt under three straight roofs of unequal height, with one great stack over the open hearth."""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

from bits import lantern, tally
from clay import WASH, Model, Plan, X, Y, Z, noise, ramp, rot, unit
from gothic import (UP, Look, base, box, brush, courses, doors, facade, ink, lancet, lean, mist, pier, pinnacle, pitched, porch, posts, ridge, shaft, strip,
                    wedges)
from palette import FIRE as P

L = Look(stone='101112 25282a 43484a 6b7070 a29f97', roof='0d0908 1d1410 33241b 4f382a 785c48', oak='0f0b08 1f150e 36251a 543b28 7a5a40',
         iron='0e0d0d 1b1a1a 302e2d 54504c', light='5a1604 c2480c ff9a38 ffdc92', ink='090807', edge='b3a28c')
TURN = rot('y', 180)                                        # the plan has its big door at the back; here it is in front
Z1, Z0 = 3.34, -3.38
DOOR = .5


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
                lancet(m, (x, .62, n[2] * .87), n, .19, .30, L.stone, L.light, 1.1, .08, .08, bar=False, glow=.9, cut=4)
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


def stains(m):
    """Soot low on the walls: one broad stroke down each pier."""
    for i, x in enumerate((-4.2, -3.01, -1.83, -.76, 1.76, 2.86, 4.2)):
        brush(m, (x + (.12 if i % 2 else -.12), 2.2, 3.485), Z, (0, -1, 0), 1.8, .28, L.ink, .012, cell=i % 4)
    for s in (-1, 1):
        for i, z in enumerate((3.2, .2, -3.2) if s < 0 else (3.2, 1.05, -1.05, -3.2)):
            brush(m, (s * 4.485, 2.2, z), X * s, (0, -1, 0), 1.7, .28, L.ink, .012, cell=i % 4)


def stack(m):
    """The great stack: three stages with sloping shoulders, soot down its faces, a glow far down in its mouth."""
    top = 13.6
    stages = [(UP, 4.9, 1.36, .88), (4.9, 10.0, .86, .74), (10.0, top, .68, .62)]
    shaft(m, L, (0, 0, -.5), stages, 3, (.46, .90), .02, closed=False)
    with m.at((0, 0, -.5)):
        for s in (-1, 1):                                   # the hood stands on arches over the hearth
            wedges(m, (0, UP, s * .89), Z * s, .95, L.stone, .8, 0., .26, .04, 7, tone=.06, hood=False)
            for x, y, d, l in ((-.26, top - .56, .63, 2.5), (.34, top - .56, .63, 1.5), (.10, 9.88, .75, 2.2)):
                brush(m, (x * s, y, s * d), Z * s, (0, -1, 0), l, .50, L.ink, .02)
            for z, y, d, l in ((-.12, top - .56, .69, 2.2), (.16, 9.88, .87, 2.4)):
                brush(m, (s * d, y, z), X * s, (0, -1, 0), l, .50, L.ink, .02)
        for y, o, h in ((top - .55, .07, .12), (top, .18, .22)):
            w, d = .68 + o, .62 + o
            for a, b in (((-w, y, .44), (w, y + h, d)), ((-w, y, -d), (w, y + h, -.44)), ((-w, y, -.44), (-.50, y + h, .44)), ((.50, y, -.44), (w, y + h, .44))):
                box(m, a, b, L.stone, .12, '')
        for n, w, d in ((Z, .50, -.44), (-Z, .50, -.44), (X, .44, -.50), (-X, .44, -.50)):
            r = np.cross(Y, n)
            strip(m, [-r * w + n * d + Y * (top - .7), r * w + n * d + Y * (top - .7)], [-r * w + n * d + Y * (top + .2), r * w + n * d + Y * (top + .2)], -n * -1, ramp(L.light, .40), ramp(L.stone, .02), glow=0.)
        strip(m, [(-.50, top - .35, -.44), (.50, top - .35, -.44)], [(-.50, top - .35, .44), (.50, top - .35, .44)], Y, ramp(L.light, .50), ramp(L.light, .28), glow=1.)


MAIN = dict(c=.5, half=2.36, eave=4.75, top=8.95)
WEST = dict(c=-3.16, half=1.30, eave=3.55, top=6.05)


def front(m, z, n, back=False):
    """One end of the building: a high gable, a low one beside it and a lean-to on the other side."""
    f = n[2]
    M = lambda x: MAIN['top'] + .22 - np.abs(np.asarray(x, float) * f - MAIN['c']) * (MAIN['top'] - MAIN['eave']) / MAIN['half']
    W = lambda x: WEST['top'] + .20 - np.abs(np.asarray(x, float) * f - WEST['c']) * (WEST['top'] - WEST['eave']) / WEST['half']
    E = lambda x: 4.32 - (np.asarray(x, float) * f - 2.86) * .80
    side = lambda a, b: (min(a * f, b * f), max(a * f, b * f))
    mid = [(.5 * f, 1.0, 0)] if not back else [(-.65 * f, .85, 0), (1.65 * f, .85, 0)]
    lo, hi = (.34, .60) if not back else (.28, .52)
    q = [(-1.05, .46, 4.55, 6.10), (.54, 1.46 - .92 + .0, 4.55, 6.45), (.54, 2.05, 4.55, 6.10)]
    holes = [(*side(-.62, 1.62), 4.45, 6.95), (*side(-.85, 1.85), UP, 4.0)] if not back else [(*side(-.62, 1.62), 4.6, 6.6)]
    a, b = side(-1.86, 2.86)
    facade(m, L, n, (0, 0, z), a, b, M, mid, holes, (MAIN['c'] * f,), seed=4 if back else 2, size=(.40, .92), lo=lo, hi=hi, thick=.36)
    a, b = side(-4.46, -1.86)
    spans = [(-3.62 * f, .38, 0), (-2.42 * f, .38, 0)] if not back else [(-3.1 * f, .85, 0)]
    facade(m, L, n, (0, 0, z - f * .06), a, b, W, spans, [(*side(-3.6, -2.72), 3.45, 4.75)], (WEST['c'] * f,), seed=6 if back else 5, size=(.40, .86), lo=lo - .02, hi=hi - .04, thick=.34, k=1.15 if not back else .8)
    a, b = side(2.86, 4.46)
    facade(m, L, n, (0, 0, z - f * .06), a, b, E, [(3.53 * f, .40 if not back else .5, 0)], [], (), seed=8 if back else 7, size=(.40, .86), lo=lo - .04, hi=hi - .08, thick=.34, k=1.15)
    # tall lights, the middle one highest
    for x, h, w in ((-.24, 1.05, .19), (.5, 1.40, .25), (1.24, 1.05, .19)):
        lancet(m, (x, 5.72 if x != .5 else 6.05, z + f * .01), n, w, h, L.stone, L.light, 1.35, .11, .15, glow=.85, cut=4)
    lancet(m, (-3.16, 4.28, z - f * .05), n, .17, .66, L.stone, L.light, 1.3, .10, .13, glow=.8, cut=4)
    zz = z + f * .02
    for s in (-1, 1):                                       # ink under the verges, heavy at the top
        d = np.array([s * MAIN['half'], MAIN['eave'] - MAIN['top'], 0.])
        brush(m, (.5 + s * .16, MAIN['top'] - .28, zz), n, d, 3.0, .42, L.ink, .02)
        brush(m, (.5 + s * 2.12, 4.7, zz), n, (0, -1, 0), 2.0, .40, L.ink, .02)
        d = np.array([s * WEST['half'], WEST['eave'] - WEST['top'], 0.])
        brush(m, (WEST['c'] + s * .12, WEST['top'] - .26, zz - f * .06), n, d, 1.8, .30, L.ink, .02)
    for x, w, l in ((-.72, .44, 1.0), (1.74, .46, 1.15), (3.2, .34, .9)):
        brush(m, (x, 4.36 if x < 3 else 3.75, zz if x < 3 else zz - f * .06), n, (0, -1, 0), l, w, L.ink, .02)
    if not back:
        box(m, (-1.80, 4.36, z), (2.80, 4.48, z + .13), L.stone, .18, '')
    for x, w, st in ((-1.86, .52, [(4.1, .46), (5.6, .28)]), (2.86, .52, [(4.1, .46), (5.6, .28)]), (-4.24, .44, [(3.0, .34)]), (4.24, .44, [(2.75, .32)])):
        pier(m, (x, 0, z - f * .04), n, w, UP, st, L.stone, .08)
        brush(m, (x + .08, st[0][0] - .06, z + f * (st[0][1] - .03)), n, (0, -1, 0), min(1.7, st[0][0] - 2.28), .30, L.ink, .02)
    for x, y in ((-1.86, 5.75), (2.86, 5.75)):
        pinnacle(m, (x, y, z - f * .02), .40, 1.75, L.stone, L.roof, L.ink, L.edge, not back)


def long_side(m, s):
    """The outer wall on one long side, open between its piers, and the high wall over the low roof."""
    n = X * s
    spans = [(-1.5, .92, 0), (1.35, .78, 0)] if s < 0 else [(2.1, .72, 0), (0, .72, 0), (-2.1, .72, 0)]
    spans = [(-s * z if s < 0 else z, a, e) for z, a, e in spans]
    y = 3.42 if s < 0 else 2.98
    facade(m, L, n, (s * 4.40, 0, 0), -3.30, 3.30, lambda x: np.full(np.shape(x), y), spans, seed=10 + s, size=(.40, .90), lo=.28, hi=.44, thick=.30, lip=.02, rows=2, k=.78, trim=.0)
    x = -1.86 if s < 0 else 2.86
    h0, h1 = (4.1, 4.9) if s < 0 else (4.0, 4.9)
    v = lambda y: np.array([(x, y, z) for z in np.linspace(Z0 + .3, Z1 - .3, 7)])
    strip(m, v(h0), v(h1), n, ramp(L.stone, .22), ramp(L.stone, .44))


def roof(m):
    front(m, Z1, Z)
    front(m, Z0, -Z, True)
    porch(m, L, DOOR, Z1, 1.0, UP, 4.30)
    for s in (-1, 1):
        long_side(m, s)
    pitched(m, L, **MAIN, z0=Z0 + .24, z1=Z1 - .24, rows=11, cols=11, seed=21, lo=.34, hi=.78, gone=1, strokes=6, heavy=.56)
    pitched(m, L, **WEST, z0=Z0 + .22, z1=Z1 - .30, rows=7, cols=11, seed=31, lo=.30, hi=.66, gone=1, strokes=5, heavy=.42, over=.16)
    lean(m, L, (4.62, 2.98), (2.88, 4.34), Z0 + .22, Z1 - .30, (.8, 1, 0), 5, 10, 41, .28, .56)
    for a, b in ((Z0 + .1, -1.2), (.2, Z1 - .3)):
        ridge(m, (MAIN['c'], MAIN['top'] + .02, a), (MAIN['c'], MAIN['top'] + .02, b), L.roof, L.edge)
    ridge(m, (WEST['c'], WEST['top'] + .02, Z0 + .1), (WEST['c'], WEST['top'] + .02, Z1 - .3), L.roof, L.edge, .16)
    stack(m)


def build():
    p = Plan('forge')
    m = Model('Forge', 41, dict(P, shade='2a2624'))
    base(m, p, L, '241f1c', '4a4744 625d57 7f776c', skip=lambda r, c: r in (3, 4) and 3 <= c <= 5)
    mist(m, p, '6f665b')
    with m.at((0, 0, 0), TURN):
        posts(m, L, [(x, 3.12, w, .72) for x, w in ((-4.2, .56), (-3.01, .44), (-1.83, .60), (-.76, .48), (1.76, .48), (2.86, .56), (4.2, .56))]
              + [(x, -3.12, .56, .72) for x in (-4.2, -1.86, .5, 2.86, 4.2)]
              + [(-4.12, z, .72, .56) for z in (-.22, 2.45, -2.78)] + [(4.12, z, .72, .52) for z in (1.05, -1.05)])
        coals(m)
        tools(m)
        stains(m)
        doors(m, L, DOOR, 1.0, 2.58, 3.38)
        for x in (-.76, 1.76):
            lantern(m, (x, 1.62, 3.53), .13, 'ffb45c', L.iron, reach=1.9, hang=0, light='FFA050')
        m.lamp((0, 1.8, -.4), 'ff9a45', 4.4)
        m.lamp((DOOR, 1.4, 4.0), 'ff8c3c', 2.8)
        m.lamp((DOOR, 6.2, 4.6), 'e8742a', 2.6)
        m.lamp((0, 14.1, .6), 'e8742a', 2.0)
        m.part = 'Roof'
        roof(m)
    m.finish(HERE / 'hall.glb')


if __name__ == '__main__':
    build()
