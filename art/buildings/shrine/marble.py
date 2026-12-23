"""What both shrines share with the great temple of their region: white marble, eight-sided piers on stepped feet under thick square slabs,
blue-green domes with gold ribs and tips, gold diamonds, turquoise lines. The middle of each stands open to the sky.
"""
import sys
from functools import partial
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

from bits import flags
from clay import WASH, Model, Plan, X, Y, Z, noise, ramp, rot, unit
from gothic import UP, Look, along, ashlar, basis, box, foot, loft, oblong, strip
from palette import HOLY as P

MARBLE = '5b6072 9698a4 d0c9be f0e8db fffaf0'
GOLD = '4a3418 85632c c2913c ecd07c fff3c4'
TEAL = '0b2430 124456 1b6673 43968f a5d6c6'
L = Look(stone=MARBLE, roof=TEAL, oak='2a1c12 4c3622 7d5f40 a98a64 d3b78e', iron=GOLD, light='a06a20 eab24c ffdf94 fff8dc', ink='2b3048', edge='fffaf0')
FLOOR, JOINT = 'bdb3a4 cbc2b2 d8d0c0', '9a8458'
UPPER = 1.40
FRONT = 3.0                                                 # the wall with the door; the piers of the gate stand on it


def ring(x, z, r, y, n=8):
    """n corners round a point, a flat side in front. r: distance to the middle of a side."""
    a = (np.arange(n) + .5) * 2 * np.pi / n
    r = r / np.cos(np.pi / n)
    return np.column_stack((x + np.sin(a) * r, np.full(n, y), z + np.cos(a) * r))[::-1]


def turned(m, x, z, rows, col, n=8, crease=24, top=True):
    """rows: (distance to the side, height, tone), lowest first."""
    loft(m, [ring(x, z, r, y, n) for r, y, _ in rows], [t for *_, t in rows], col, crease, top=top)


def diamond(m, c, w, h, d=None, turn=None, col=GOLD, tone=0.):
    """A long eight-faced crystal of gilded bronze, the temple's ornament."""
    d = w if d is None else d
    v = np.array([(0, h, 0), (w, 0, 0), (0, 0, d), (-w, 0, 0), (0, 0, -d), (0, -h, 0)], float)
    f = [(0, 2, 1), (0, 3, 2), (0, 4, 3), (0, 1, 4), (5, 1, 2), (5, 2, 3), (5, 3, 4), (5, 4, 1)]
    with m.at(c, turn):
        m.add(v, f, ramp(col, np.array([1., .74, .92, .62, .52, .46]) + tone), WASH, crease=10, glow=.30)


def crown(m, x, y, z, s=1.):
    """The small blue-green cap with its gold tip that every whole pier wears."""
    turned(m, x, z, [(.33 * s, y - .01, .45), (.33 * s, y + .06 * s, .75), (.27 * s, y + .075 * s, .85)], GOLD)
    turned(m, x, z, [(.27 * s, y + .06 * s, .30), (.26 * s, y + .16 * s, .46), (.19 * s, y + .28 * s, .60), (.07 * s, y + .36 * s, .78)], TEAL)
    diamond(m, (x, y + .50 * s, z), .10 * s, .22 * s)


def pier(m, x, z, top, r=.35, wide=.60, cap='crown', s=1.):
    """An eight-sided pier. Below head height it belongs to the walls, above that to the roof."""
    with m.on('Walls'):
        y = UPPER + .06                                     # its stepped foot stands on the low wall
        box(m, (x - .46, y, z - .46), (x + .46, y + .16, z + .46), L.stone, .12, 'd', .05)
        turned(m, x, z, [(r + .07, y + .15, .42), (r + .07, y + .25, .80), (r + .02, y + .28, .62)], GOLD, top=False)
        turned(m, x, z, [(r + .02, y + .26, .46), (r, y + .34, .54), (r - .015, UP, .62)], L.stone)
    e = r - .05
    turned(m, x, z, [(r - .015, UP, .60), (e, top - .52, .60)], L.stone, top=False)
    turned(m, x, z, [(e + .02, top - .60, .45), (e + .05, top - .56, .80), (e + .05, top - .48, .72), (e + .01, top - .45, .55)], GOLD, top=False)
    turned(m, x, z, [(e, top - .46, .46), (e + .12, top - .30, .60)], L.stone, top=False)
    box(m, (x - wide, top - .30, z - wide), (x + wide, top, z + wide), L.stone, .10, '', .07)
    for n in (Z, X, -X):
        diamond(m, np.array([x, top - .42, z]) + n * (wide - .16), .11, .15, .05, basis(n))
    if cap == 'crown':
        crown(m, x, top, z, s)


def inlay(m, f, y, h, col, out=.02, inset=.10):
    """A thin band of coloured stone let into a wall face."""
    a, b, _, n = along(f, inset)
    a, b = a + n * out, b + n * out
    strip(m, [a + Y * y, b + Y * y], [a + Y * (y + h), b + Y * (y + h)], n, ramp(col, .46), ramp(col, .60))


def low(name, seed):
    """Low marble walls, the bright place in the middle of the floor."""
    p = Plan('shrine')
    m = Model(name, seed, dict(P, shade='5d6076'))
    for f in p.faces():
        out = f[5] == 'out'
        ashlar(m, f, UPPER, L.stone, .12 if out else .06, .62, 1.7, tone=.08 if out else .12)
        if out:
            foot(m, f, L.stone)
            inlay(m, f, 1.12, .035, GOLD, .035, .12)
            inlay(m, f, .98, .11, '1b6673 2f8583 5fb0a4', .03, .12)
    m.caps(p, lambda q: np.full(len(np.atleast_2d(q)), UPPER + .07), L.stone, .18, 3.2, 0., .003, batter=.10, bevel=.04, tone=lambda q: .24)
    flags(m, p, FLOOR, JOINT, wob=.01, tone=lambda q: .06)
    with m.on('Floor'):
        y = .032                                            # the bright place: nine warm slabs in a frame of gold and turquoise
        q = lambda x0, z0, x1, z1, y: [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]
        up = [(0, 2, 1), (0, 3, 2)]
        for h, c, k, dy in ((1.74, GOLD, .50, 0.), (1.68, '1b6673 2f8583 6bb8ab', .55, .003), (1.56, GOLD, .62, .006), (1.50, '8a744c', .5, .009)):
            m.add(q(-h, -h, h, h, y + dy), up, ramp(c + ' ' + c if len(c) == 6 else c, [k] * 4), WASH)
        r = np.random.RandomState(3)
        for i in range(3):
            for j in range(3):
                x, z = i - 1.5 + .02, j - 1.5 + .02
                m.add(q(x, z, x + .96, z + .96, y + .013), up, ramp('e2b56c f3d59a ffeec6', [.62 + r.uniform(-.12, .12)] * 4), WASH, glow=.50)
    m.lamp((0, 1.2, 0), 'fff0c0', 3.6)
    return m


def tube(m, pts, r, col=GOLD, n=5, tone=.12):
    m.tube(pts, r, col, n, len(pts), mat=WASH, tone=tone, wob=.0)


def dome(m, c, R, H, n=12):
    """Blue-green shells between gold ribs, a gold rim, a small cap and a tip."""
    x, y, z = c
    turned(m, x, z, [(R + .12, y, .42), (R + .12, y + .12, .80), (R + .02, y + .15, .86)], GOLD, n)
    prof = [(1., .0), (.985, .16), (.90, .40), (.74, .62), (.50, .82), (.20, .97)]
    rows = [(R * a, y + .12 + H * b, .22 + .13 * i) for i, (a, b) in enumerate(prof)]
    turned(m, x, z, rows, TEAL, n, 30)
    corner = [ring(x, z, r + .012, h, n) for r, h, _ in rows]
    for k in range(n):
        tube(m, [q[k] for q in corner], .036, n=4)
    for i in (2, 4):
        tube(m, [corner[i][k % n] for k in range(n + 1)], .026, n=4)
    t = y + .12 + H * .97
    turned(m, x, z, [(R * .24, t - .04, .45), (R * .24, t + .07, .80), (R * .17, t + .09, .86)], GOLD, n)
    turned(m, x, z, [(R * .17, t + .07, .40), (R * .14, t + .22, .60), (R * .04, t + .34, .82)], TEAL)
    diamond(m, (x, t + .60, z), .13, .34)


def garden(m, x0, x1, z, y):
    """A marble trough with low green leaves and white flowers."""
    box(m, (x0, y - .02, z - .36), (x1, y + .26, z + .36), L.stone, .10, 'd', .05)
    box(m, (x0 + .10, y + .22, z - .26), (x1 - .10, y + .30, z + .26), '241a10 3a2c1a 57452a', .0, 'd')
    n = 46
    p = np.column_stack((m.r.uniform(x0 + .08, x1 - .08, n), y + .34 + .16 * m.r.rand(n), z + m.r.uniform(-.28, .28, n)))
    m.dabs(p, unit(m.r.normal(size=(n, 3)) * .35 + Y + .3 * Z), .34, ramp('1f3a1c 3f6b2c 6f9a42 a9c46c', m.r.uniform(.2, .8, n)), tilt=.3, lift=.0)
    q = p[::4] + Y * .10
    m.dabs(q, unit(Y + .5 * Z)[None].repeat(len(q), 0), .15, ramp('f0dcb0 fff6e4', m.r.rand(len(q))), tilt=.2, lift=.02)
