"""Guard house: a narrow gothic counting hall. High middle, low sides, a thin spire on the ridge."""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

from bits import books, flags, key, lantern
from clay import BRUSH, GRAIN, WASH, Model, Plan, X, Y, Z, bend, ease, noise, ramp, rgb, rot, unit
from gothic import UP, arch, arch_y, ashlar, basis, box, brush, bud, courses, foot, ink, cuts, lancet, mist, openings, pier, pinnacle, ridge, slates, spire, strip, wall, wedges
from palette import SENTENCED as P

SLATE = '0c0a08 19140f 2c241c 43382c 65563f'
OAK = '0f0b08 1d150f 30231a 493627 6b533f'
STONE = '1e1811 392e22 5b4b39 83715a b5a486'
IRON = '100e0c 1d1a17 332e29 575048'
RED = '22090a 420f12 751E1f 9a4438'
LIGHT = '1e1409 4a3014 96682a d9ae62'
INK, EDGE = '0a0a0a', 'b3a993'
TURN = rot('y', 180)                                        # the plan has its door at the back; here it is in front


def paint(lo=.28, hi=.62, y0=2.2, y1=8., seed=5):
    """Soft stone: darker towards the ground and in broad clouds."""
    return lambda v: ramp(STONE, lo + (hi - lo) * ((v[:, 1] - y0) / (y1 - y0)).clip(0, 1) + .22 * (noise(v, seed, .8, 2) - .5))


def hall(m, p, top=1.45):
    """Walls, piers and floor."""
    for f in p.faces():
        out = f[5] == 'out'
        ashlar(m, f, top, STONE, .26 if out else .05, tone=.02 if out else .08)
        if out:
            foot(m, f, STONE)
    m.caps(p, lambda q: np.full(len(np.atleast_2d(q)), top + .06), STONE, .16, 2.2, 0., .004, batter=.10, bevel=.03, tone=lambda q: .10)
    mist(m, p, '83775f')
    flags(m, p, '5f5140 7b6b55 998870', '2e261d', wob=.01, tone=lambda q: .04)


FRONT = (-3.72, -2.45, -1.22, 1.22, 2.45, 3.72)             # piers along the front
SIDE = (3.22, 1.05, -1.05, -3.22)


def piers(m, door=(-2.5, -.5)):
    """Everything of the piers that stands below head height, on the wall tiles."""
    for x in FRONT:
        m.chunk((x, UP / 2, 3.12), (.50, UP, .70), STONE, .065, .004, skip='d', tone=.08)
        m.chunk((x, .20, 3.18), (.62, .40, .60), STONE, .04, .004, skip='d', tone=.10)
    for x in (-3.72, -1.25, 1.25, 3.72):
        m.chunk((x, UP / 2, -3.12), (.50, UP, .70), STONE, .065, .004, skip='d', tone=.08)
    for s in (-1, 1):
        for z in SIDE[1:-1] if s > 0 else (1.05, -.28, -2.72):
            m.chunk((s * 3.62, UP / 2, z), (.70, UP, .46), STONE, .065, .004, skip='d', tone=.08)


def stains(m):
    """Ink low on the walls: one broad stroke down each pier, and the corners behind them."""
    for i, x in enumerate(FRONT):
        e = 1 if i % 2 else -1
        brush(m, (x + e * .13, 2.2, 3.475), Z, (0, -1, 0), 1.8, .26, INK, .012, cell=i % 4)
    for x in (-3.10, -1.84, 1.84, 3.10):
        brush(m, (x - .36, 1.34, 3.26), Z, (1, 0, 0), .78, .30, INK, .02)
    for s in (-1, 1):
        for i, z in enumerate(SIDE if s > 0 else (3.22, 1.05, -.36, -2.90)):       # nothing across the side door
            brush(m, (s * 3.985, 2.2, z + .10), X * s, (0, -1, 0), 1.7, .26, INK, .012, cell=i % 4)


def furnish(m):
    """Account books, small and in the shade."""
    dark = ('161514 292826 45423d', '1d0a0a 3d1011 6d2c28', '1c1611 382c21 5c4a38', '191a18 30322d 4f5148', '241c12 43341f 6b5636')
    for a, b, n in (((2.9, 1.53, -3.05), (-2.9, 1.53, -3.05), Z), ((3.55, 1.53, 1.9), (3.55, 1.53, -2.4), -X)):
        books(m, np.array(a), np.array(b), n, h=.34, cols=dark, lean=.0, deep=.28)


def scales(m, c, turn=0., s=.30):
    """A small pair of scales. It stands on the ledge, level, in the shade."""
    with m.at(c, rot('y', turn)):
        m.lathe((0, 0, 0), [(.13, 0), (.10, .04), (.025, .07), (.02, .44), (.035, .47), (.004, .52)], IRON, 6)
        box(m, (-s, .42, -.012), (s, .45, .012), IRON, .25, '')
        for k in (-1, 1):
            m.lathe((k * s, .20, 0), [(.03, 0), (.10, .03), (.12, .06), (.02, .04)], '3a3330 6b5f4a 9a8a66', 7, cap=False)
            for q in (-.07, .07):
                m.beam((k * s + q, .25, 0), (k * s, .43, 0), .008, .008, IRON, .0, 2, tone=.2)


def keyboard(m, c, n):
    """An oak board with keys on it."""
    with m.at(c, basis(n)):
        box(m, (-.36, -.24, 0), (.36, .22, .05), OAK, .12, '')
        for i, (x, k) in enumerate(((-.24, .26), (-.08, .20), (.08, .28), (.24, .22))):
            key(m, (x, .12, .06), k, Z, '15151a 3a3a40 77736c a9a294')


def cloth(m, x, y, z, w, h, n=Z):
    """A long narrow hanging, dark red, cut to a point."""
    r = np.cross(Y, n)
    o = np.array([x, y, z])
    def S(u, v):
        u, v = np.asarray(u, float), np.asarray(v, float)
        tip = np.where(v > .86, (v - .86) / .14, 0) * np.abs(2 * u - 1) * h * .12
        return o + np.multiply.outer((u - .5) * w, r) - np.multiply.outer(v * h - tip, Y) + np.multiply.outer(.03 * np.sin(u * 9 + 1), n)
    m.sheet(S, 6, 6, lambda u, v, q: ramp(RED, .62 - .42 * v + .16 * np.sin(u * 9 + 1)), flip=np.cross(S(np.array([.6]), np.array([.5]))[0] - S(np.array([.5]), np.array([.5]))[0], -Y) @ n < 0, crease=180)
    m.beam(o - r * w * .62 + n * .02, o + r * w * .62 + n * .02, .05, .05, IRON, .0, 2, tone=.2)
    for s in (-.3, .28):
        ink(m, [o + r * s * w + n * .05 - Y * .1, o + r * s * w + n * .05 - Y * h * .85], n, [.02, .09, .03], '18060a', .02, 4)


def portal(m, z, a=1.0, spring=UP, high=4.9):
    """The door: a deep pointed arch in two rows of wedge stones, under a steep gable of its own."""
    b = a + .46
    k = (high - spring - .16) / b
    tri = lambda x: high - np.abs(x) * k
    x = cuts(-b, b, [(0, a + .20, 0)], (0,))
    low = np.minimum(openings(x, [(0, a + .20, 0)], k=1.1), tri(x) - .02)
    wall(m, Z, (0, 0, z + .26), x, low, tri(x), paint(.36, .60, 2.2, high), .26, 3, (STONE, EDGE), .07)
    courses(m, Z, (0, 0, z + .26), -b, b, UP, high, lambda u, v: (v < tri(u) - .16) & ((np.abs(u) > a + .44) | (v > UP + arch_y(np.minimum(np.abs(u), a + .43), a + .44, 1.08) + .02)), STONE, lambda u, v: .56 + .06 * (v - 2.2), .30, .55, seed=7)
    wedges(m, (0, spring, z + .26), Z, a + .20, STONE, 1.1, 0., .20, .03, 9, tone=.10)
    wedges(m, (0, spring, z + .10), Z, a, STONE, 1.15, 0., .22, .03, 9, tone=-.06, hood=False)
    bud(m, (0, high + .08, z + .16), .13, STONE)
    for s in (-1, 1):                                       # ink gathers under the gable
        brush(m, (s * .10, high - .34, z + .30), Z, (s * b, -(high - spring), 0), 1.6, .20, INK, .03)


def leaves(m):
    """Oak door leaves with iron straps, folded back against the jambs."""
    for s in (-1, 1):
        for i in range(3):
            z = 2.60 + i * .27
            box(m, (s * .955 - .035, .04, z), (s * .955 + .035, 2.10, z + .25), OAK, .04 * (i % 2))
        for y in (.45, 1.65):
            box(m, (s * .92 - .02, y, 2.62), (s * .92 + .02, y + .09, 3.36), IRON, .25, '')


def build():
    p = Plan('guardhouse')
    m = Model('GuardHouse', 31, dict(P, shade='302a24'))      # plain grey in the corners: the light brings its own hue
    hall(m, p)
    with m.at((0, 0, 0), TURN):
        piers(m)
        furnish(m)
        leaves(m)
        stains(m)
        scales(m, (-2.25, 1.53, -3.05), 8)
        keyboard(m, (1.84, 1.05, 3.25), Z)
        for x in (-1.22, 1.22):
            lantern(m, (x, 1.62, 3.53), .13, 'd9c48e', IRON, reach=1.9, hang=0, light='D8C49A')
        m.lamp((0, 2.2, 0), 'ead9b4', 3.6)
        m.lamp((0, 1.5, 3.9), 'c79f62', 2.6)
        m.lamp((0, 6.3, 4.5), 'b98a4a', 2.3)
        m.lamp((0, 5.2, -4.4), 'b98a4a', 1.9)
        m.part = 'Roof'
        roof(m)
    m.finish(HERE / 'nave.glb')


NAVE, EAVE, TOP = 2.20, 5.05, 8.75                          # half width of the high middle, its eave, its ridge


def roof(m):
    z1, z0 = 3.34, -3.40
    # the front, one piece: high gable, low shoulders, three openings below
    spans = [(0, 1.0, 0), (-1.835, .36, 0), (1.835, .36, 0), (-3.085, .38, 0), (3.085, .38, 0)]
    x = cuts(-3.98, 3.98, spans, (0,))
    step = NAVE + .24
    x = np.sort(np.r_[x, -step, -step, step, step])
    k = np.arange(len(x))
    first = np.r_[False, np.diff(x) < 1e-9]
    inner = np.abs(x) < step - 1e-6
    for i in np.where(first)[0]:
        inner[i if x[i] < 0 else i - 1] = True
    high = np.where(inner, TOP + .22 - np.abs(x) * (TOP - EAVE) / NAVE, 4.32 - (np.abs(x) - step) * .92)
    wall(m, Z, (0, 0, z1), x, openings(x, spans), high, paint(.32, .54), .34, 7, (STONE, EDGE))
    def inside(u, v):
        a = np.abs(u)
        top = np.where(a < step, TOP + .22 - a * (TOP - EAVE) / NAVE, 4.32 - (a - step) * .92) - .14
        hole = ((a < 1.30) & (v < 4.0)) | (v < UP + .02)
        for c, h, _ in spans[1:]:
            hole |= (np.abs(u - c) < h + .10) & (v < UP + arch_y(np.minimum(np.abs(u - c), h + .09), h + .10) + .02)
        return (v < top) & ~hole
    courses(m, Z, (0, 0, z1), -3.98, 3.98, UP, 8.9, inside, STONE, lambda u, v: .52 + .035 * (v - 2.2) + .20 * (noise(np.array([[u, v, 0.]]), 5, .8, 2)[0] - .5), .36, .82, seed=4)
    for c, h, _ in spans[1:]:
        wedges(m, (c, UP, z1), Z, h, STONE, 1.15, 0., .14, .025, 4, tone=.04, hood=False)
    portal(m, z1)
    # a string course under the windows, and what the rain has drawn below it
    box(m, (-step + .2, 4.98, z1), (step - .2, 5.09, z1 + .13), STONE, .18, '')
    for c, a, h, y in ((0, .24, 1.25, 6.45), (-.78, .17, 1.00, 6.10), (.78, .17, 1.00, 6.10)):
        lancet(m, (c, y, z1 + .01), Z, a, h, STONE, LIGHT, 1.35, .10, .13, glow=.66)
    lancet(m, (0, 7.75, z1 + .01), Z, .10, .28, STONE, LIGHT, bar=False, frame=.08)
    for u, w, l in ((-1.22, .34, .85), (1.24, .36, .95), (-.50, .20, .34), (.52, .22, .36)):
        brush(m, (u, 4.96, z1 + .02), Z, (m.u(.04), -1, 0), l, w, INK, .02)
    for s in (-1, 1):                                       # under the gable: heavy at the top, dry towards the eaves
        d = np.array([s * NAVE, EAVE - TOP, 0.])
        brush(m, (s * .16, TOP - .30, z1 + .02), Z, d, 2.6, .34, INK, .02)
        brush(m, (s * 1.35, TOP - 2.40, z1 + .02), Z, d, 1.5, .24, INK, .02)
        brush(m, (s * 2.05, EAVE + .02, z1 + .02), Z, (0, -1, 0), 1.7, .30, INK, .02)
        brush(m, (s * (step + .28), 3.88, z1 + .02), Z, (s, -.92, 0), 1.2, .22, INK, .02)
        lancet(m, (s * 3.10, 3.30, z1 + .01), Z, .12, .30, STONE, LIGHT, bar=False, frame=.08)
        # buttresses that carry the front
        pier(m, (s * step, 0, z1 - .04), Z, .46, UP, [(4.2, .42), (5.7, .26)], STONE, .08)
        for y, l, w in ((4.16, 1.7, .26), (5.68, 1.2, .24)):
            brush(m, (s * (step - .10), y, z1 + (.40 if y < 5 else .24)), Z, (0, -1, 0), l, w, INK, .02)
        pinnacle(m, (s * step, 5.86, z1 + .02), .34, 1.95, STONE, SLATE, INK, EDGE)
        pier(m, (s * 3.80, 0, z1 - .04), Z, .42, UP, [(2.95, .34)], STONE, .08)
        pinnacle(m, (s * 3.80, 3.02, z1 - .06), .30, 1.45, STONE, SLATE, INK, EDGE)
        cloth(m, s * 1.76, 4.92, z1 + .12, .52, 1.62)
    # the back
    spans = [(0, .9, 0), (-2.5, .85, 0), (2.5, .85, 0)]
    x = cuts(-3.98, 3.98, spans, (0,))
    x = np.sort(np.r_[x, -step, -step, step, step])
    inner = np.abs(x) < step - 1e-6
    for i in np.where(np.r_[False, np.diff(x) < 1e-9])[0]:
        inner[i if x[i] < 0 else i - 1] = True
    high = np.where(inner, TOP + .22 - np.abs(x) * (TOP - EAVE) / NAVE, 4.32 - (np.abs(x) - step) * .92)
    wall(m, -Z, (0, 0, z0), x, openings(x, spans, k=.8), high, paint(.30, .58), .34, 5, (STONE, EDGE))
    def behind(u, v):
        a = np.abs(u)
        top = np.where(a < step, TOP + .22 - a * (TOP - EAVE) / NAVE, 4.32 - (a - step) * .92) - .14
        hole = v < UP + .02
        for c, h, _ in spans:
            hole |= (np.abs(u - c) < h + .06) & (v < UP + arch_y(np.minimum(np.abs(u - c), h + .05), h + .06, .8) + .04)
        for c in (-.62, .62):
            hole |= (np.abs(u - c) < .42) & (v > 4.05) & (v < 6.5)
        return (v < top) & ~hole
    courses(m, -Z, (0, 0, z0), -3.98, 3.98, UP, 8.9, behind, STONE, lambda u, v: .46 + .035 * (v - 2.2) + .20 * (noise(np.array([[u, v, 3.]]), 5, .8, 2)[0] - .5), .44, 1.02, seed=9)
    for c, a, h, y in ((-.62, .26, 1.5, 5.7), (.62, .26, 1.5, 5.7)):
        lancet(m, (c, y, z0 - .01), -Z, a, h, STONE, LIGHT, glow=.66)
    for s in (-1, 1):
        d = np.array([s * NAVE, EAVE - TOP, 0.])
        brush(m, (s * .16, TOP - .30, z0 - .02), -Z, d, 2.6, .34, INK, .02)
        brush(m, (s * .62, 3.98, z0 - .02), -Z, (0, -1, 0), .8, .30, INK, .02)
    for s in (-1, 1):
        pinnacle(m, (s * 3.80, 3.02, z0 + .10), .30, 1.35, STONE, SLATE, INK, EDGE, False)
        pinnacle(m, (s * step, 4.75, z0 + .05), .32, 1.75, STONE, SLATE, INK, EDGE, False)
    for s in (-1, 1):
        sides(m, s, z0, z1)
    ridge(m, (0, TOP + .02, z0 + .1), (0, TOP + .02, z1 - .3), SLATE, EDGE)
    fleche(m, (0, TOP - .55, -.9))


def sides(m, s, z0, z1):
    out = X * s
    # outer wall, open between the piers
    gaps = {1: [(2.13, .80), (0, .78), (-2.13, .80)], -1: [(2.13, .80), (.385, .42), (-1.5, .98)]}[s]
    spans = [(-s * z, a, 0) for z, a in gaps]
    x = cuts(-3.36, 3.36, spans)
    low = np.minimum(openings(x, spans, k=.72), 2.86)
    wall(m, out, (s * 3.92, 0, 0), x, low, np.full(len(x), 2.98), paint(.24, .40, 2.2, 3.), .30, 1, (STONE, EDGE), .02)
    # the low roof
    a, b = np.array([s * 4.22, 2.98, 0]), np.array([s * (NAVE + .02), 4.35, 0])
    n = unit(np.array([s * (b[1] - a[1]), abs(a[0] - b[0]), 0]))
    S = lambda u, v: a + np.multiply.outer(np.asarray(v, float), b - a) + np.multiply.outer(z0 + .3 + (z1 - z0 - .62) * np.asarray(u, float), Z)
    slates(m, S, n, SLATE, INK, 5, 12, 11 + s, .30, .58, 2, 4, .38)
    ink(m, [a + Z * (z0 + .35) + n * .09, a + Z * z1 * .0 + n * .09, a + Z * (z1 - .35) + n * .09], unit(n + out * .5), [.05, .11, .05], EDGE, .012, 5)
    # the high wall with its windows
    x = np.linspace(z0 + .3, z1 - .3, 9)
    v = np.vstack([np.column_stack((np.full(9, s * NAVE), np.full(9, y), x)) for y in (4.1, EAVE + .15)])
    strip(m, v[:9], v[9:], out, ramp(STONE, .20), ramp(STONE, .42))
    for z in (2.05, .72, -.72, -2.05):
        lancet(m, (s * (NAVE + .01), 4.80, z), out, .15, .32, STONE, LIGHT, bar=False, frame=.07, deep=.08, cut=3)
    # thin arches that lean against it
    for z in (1.38, 0., -1.38):
        t = np.linspace(0, 1, 5)
        q = np.column_stack((s * (3.86 - 1.62 * t), 3.35 + 1.55 * np.sin(t * np.pi / 2) ** .9, np.full(5, z)))
        for i in range(4):
            m.beam(q[i], q[i + 1] + (q[i + 1] - q[i]) * .06, .155, .155, STONE, .0, 2, face=Y, mat=WASH, tone=.10)
        ink(m, q + [0, .09, 0], Y, [.02, .06, .03], EDGE, .02, 6)
        pinnacle(m, (s * 3.86, 2.96, z), .28, 1.50, STONE, SLATE, INK, EDGE, False)
    # the high roof
    a, b = np.array([s * (NAVE + .30), EAVE - .28, 0]), np.array([0, TOP, 0])
    n = unit(np.array([s * (b[1] - a[1]), abs(a[0]), 0]))
    slates(m, S_plane(a, b, z0 + .22, z1 - .22), n, SLATE, INK, 11, 12, 21 + s, .32, .76, 4, 7, .52)


def S_plane(a, b, z0, z1):
    return lambda u, v: a + np.multiply.outer(np.asarray(v, float), b - a) + np.multiply.outer(z0 + (z1 - z0) * np.asarray(u, float), Z)


def fleche(m, c):
    """The thin spire on the ridge, with a small light in it."""
    c = np.asarray(c, float)
    s = .36
    m.chunk(c + [0, .42, 0], (s * 2.4, .84, s * 2.4), OAK, .03, .004, tone=.0)
    m.lathe(c + [0, .84, 0], [(s * .72, 0), (s * .68, .80)], LIGHT, 8, glow=.7, cap=False)
    for i in range(8):
        a = (i + .5) * np.pi / 4
        d = np.array([np.cos(a), 0, np.sin(a)])
        m.beam(c + d * s * 1.05 + Y * .82, c + d * s * 1.0 + Y * 1.72, .09, .09, OAK, .0, 2, tone=.12, face=d)
    m.lathe(c + [0, 1.62, 0], [(s * 1.05, 0), (s * 1.22, .05), (s * 1.22, .14), (s * 1.0, .16)], OAK, 8)
    spire(m, c + [0, 1.74, 0], s * 1.08, 3.0, SLATE, INK, EDGE, 8, .16, None, .09, IRON)


if __name__ == '__main__':
    build()
