"""Guard house, the second one: a broad gothic hall with its ridge across, a gabled porch and one square tower at the corner."""
import numpy as np

import nave
from nave import (EDGE, HERE, INK, IRON, LIGHT, OAK, SIDE, SLATE, STONE, TURN, cloth, cuts, hall, keyboard, leaves, openings, paint, piers, portal, scales,
                  stains)
from bits import books, lantern
from clay import WASH, Model, Plan, X, Y, Z, noise, ramp, unit
from gothic import UP, arch_y, basis, box, brush, bud, courses, ink, lancet, pier, pinnacle, ridge, slates, spire, strip, wall, wedges
from palette import SENTENCED as P

EAVE, TOP = 4.30, 8.70                                      # hall: its eave and its ridge
Z1, Z0 = 3.34, -3.40
MID = (Z1 + Z0) / 2
TX0, TX1, TZ0, TZ1 = 1.72, 3.98, 1.12, 3.40                 # the tower stands on this corner
HEAD = 9.05


def furnish(m):
    """Fewer books than next door: one long row, and the scales by themselves."""
    dark = ('161514 292826 45423d', '1d0a0a 3d1011 6d2c28', '1c1611 382c21 5c4a38', '191a18 30322d 4f5148', '241c12 43341f 6b5636')
    books(m, np.array((.9, 1.53, -3.05)), np.array((-2.9, 1.53, -3.05)), Z, h=.34, cols=dark, lean=.0, deep=.28)
    scales(m, (2.2, 1.53, -3.05), -10)


def plane(m, a, b, x0, x1, n, seed, rows, cols, lo, hi, gone, strokes, heavy):
    """A roof plane that runs across, from the eave line at a to the ridge line at b."""
    S = lambda u, v: np.asarray(a, float) + np.multiply.outer(np.asarray(v, float), np.subtract(b, a)) + np.multiply.outer(x0 + (x1 - x0) * np.asarray(u, float), X)
    slates(m, S, n, SLATE, INK, rows, cols, seed, lo, hi, gone, strokes, heavy)


def slope(z):
    """Height of the hall roof over z."""
    return TOP - np.abs(z - MID) * (TOP - EAVE) / (Z1 - MID)


def ends(m, s):
    """A gable end: straight steep verge, two tall windows and a small one over them."""
    gaps = {1: [(2.13, .80), (0, .78), (-2.13, .80)], -1: [(2.13, .80), (.385, .42), (-1.5, .98)]}[s]
    spans = [(-s * z, a, 0) for z, a in gaps]
    c = -s * MID
    x = cuts(-3.36, 3.36, spans, (c,))
    low = np.minimum(openings(x, spans, k=.76), 3.2)
    high = slope(-s * x) + .20
    out = X * s
    wall(m, out, (s * 3.92, 0, 0), x, low, high, paint(.30, .58), .32, 6, (STONE, EDGE), .08)

    def inside(u, v):
        hole = v < UP + .02
        for q, h, _ in spans:
            hole |= (np.abs(u - q) < h + .06) & (v < UP + arch_y(np.minimum(np.abs(u - q), h + .05), h + .06, .8) + .04)
        for q in (-.78, .78):
            hole |= (np.abs(u - q) < .42) & (v > 3.6) & (v < 5.9)
        return (v < slope(-s * u) + .04) & ~hole
    courses(m, out, (s * 3.92, 0, 0), -3.36, 3.36, UP, TOP, inside, STONE, lambda u, v: .48 + .035 * (v - 2.2) + .20 * (noise(np.array([[u, v, 6. + s]]), 5, .8, 2)[0] - .5), .44, 1.02, seed=12 + s)
    for q in (-.78, .78):
        lancet(m, (s * 3.93, 5.15, -s * q), out, .24, 1.35, STONE, LIGHT, glow=.66, cut=4)
    lancet(m, (s * 3.93, 7.05, 0), out, .12, .32, STONE, LIGHT, bar=False, frame=.08, cut=3)
    for e in (-1, 1):
        d = np.array([0, EAVE - TOP, e * (Z1 - MID)])
        brush(m, (s * 3.94, TOP - .30, MID + e * .16), out, d, 2.7, .36, INK, .02)
        brush(m, (s * 3.94, 3.70, e * .78), out, (0, -1, 0), .8, .28, INK, .02)


def tower(m):
    """The square tower: buttressed corners, a row of narrow lights, an open top storey and a steep slate spire."""
    cx, cz, w = (TX0 + TX1) / 2, (TZ0 + TZ1) / 2, (TX1 - TX0) / 2
    for n, c in ((Z, (cx, 0, TZ1)), (-Z, (cx, 0, TZ0)), (X, (TX1, 0, cz)), (-X, (TX0, 0, cz))):
        low = UP if n[2] > 0 or n[0] > 0 else 4.6           # the inner sides start above the roof
        span = {2: [(-.05, .36, 0)], 0: [(-.13, .78, 0)]}[2 if abs(n[2]) else 0] if low == UP else []
        x = cuts(-w, w, span, (0,))
        y = openings(x, span) if span else np.full(len(x), low)
        with m.at(c, basis(n)):
            g = lambda t: np.column_stack((x, y + (HEAD - y) * t, 0 * x))
            t = np.linspace(0, 1, 6)
            for a, b in zip(t[:-1], t[1:]):
                strip(m, g(a), g(b), Z, paint(.30, .62, 2.2, HEAD)(g(a)), paint(.30, .62, 2.2, HEAD)(g(b)))
            if span:
                u = np.column_stack((x, y, 0 * x))
                strip(m, u, u - [0, 0, .3], -Y, ramp(STONE, .10), ramp(STONE, .06))

        def inside(u, v, span=span, low=low):
            hole = v < low + .02
            for q, h, _ in span:
                hole |= (np.abs(u - q) < h + .10) & (v < UP + arch_y(np.minimum(np.abs(u - q), h + .09), h + .10) + .03)
            hole |= (np.abs(u) < .34) & (v > 4.85) & (v < 6.75)
            hole |= (np.abs(u) < .72) & (v > HEAD - 1.65)
            return ~hole
        courses(m, n, c, -w, w, low, HEAD, inside, STONE, lambda u, v: .54 + .03 * (v - 2.2) + .18 * (noise(np.array([[u, v, n[0] * 3 + n[2]]]), 5, .8, 2)[0] - .5), .38, .84, seed=int(20 + n[0] * 2 + n[2]))
        c = np.asarray(c, float)
        lancet(m, c + Y * 6.20 + n * .01, n, .16, 1.15, STONE, LIGHT, 1.35, .10, .13, glow=.66, cut=4)
        for e in (-.36, .36):                               # the open storey: two tall lights a side
            q = np.cross(Y, n) * e
            lancet(m, c + q + Y * (HEAD - .70) + n * .01, n, .22, .78, STONE, LIGHT, 1.3, .09, .14, glow=.55, cut=4 if n[2] > 0 else 3)
        for e, l, k in ((-.62, 1.15, .30), (.10, .55, .24), (.70, .85, .28)):
            brush(m, c + np.cross(Y, n) * e + Y * (HEAD - 1.80) + n * .02, n, (0, -1, 0), l, k, INK, .02)
        for e in (-1, 1):
            brush(m, c + np.cross(Y, n) * e * (w - .34) + Y * 5.1 + n * .02, n, (0, -1, 0), 2.1, .34, INK, .02)
    for y, o, h in ((HEAD - 1.76, .07, .12), (HEAD, .10, .16)):    # string course and cornice
        box(m, (TX0 - o, y, TZ0 - o), (TX1 + o, y + h, TZ1 + o), STONE, .14)
    for sx, x in ((-1, TX0), (1, TX1)):                     # flat buttresses at the outer corners, a pinnacle on each corner
        for sz, z in ((-1, TZ0), (1, TZ1)):
            if sz > 0:
                pier(m, (x - sx * .20, 0, z - .04), Z, .38, UP, [(4.6, .34), (6.9, .20)], STONE, .10)
            if sx > 0:
                pier(m, (x - .04, 0, z - sz * .20), X, .38, UP, [(4.6, .26), (6.9, .16)], STONE, .10)
            pinnacle(m, (x - sx * .16, HEAD + .14, z - sz * .16), .34, 1.95, STONE, SLATE, INK, EDGE, sz > 0 and sx < 0)
    spire(m, (cx, HEAD + .14, cz), w * 1.10, 5.6, SLATE, INK, EDGE, 4, .10, np.pi / 4, .17, IRON)
    with m.at((cx, HEAD + .14, cz)):                        # small gabled lights at the foot of the spire
        for n in (Z, X, -X, -Z):
            with m.at((0, 0, 0), basis(n)):
                r = w * 1.10 * .72
                box(m, (-.24, .0, r - .45), (.24, .62, r - .02), STONE, .05)
                v = [(-.32, .60, r + .04), (.32, .60, r + .04), (0, 1.22, r + .04), (0, 1.22, r - .85)]
                m.add(v, [(0, 1, 2)], ramp(STONE, np.array([.45, .45, .75, .5])), crease=20)
                m.add([v[0], v[2], v[3], (-.32, .60, r - .55)], [(0, 1, 2), (0, 2, 3)], ramp(SLATE, np.array([.35, .62, .6, .3])), crease=20)
                m.add([v[1], v[2], v[3], (.32, .60, r - .55)], [(1, 0, 2), (2, 0, 3)], ramp(SLATE, np.array([.35, .62, .6, .3])), crease=20)
                lancet(m, (0, .50, r), Z, .09, .28, STONE, LIGHT, bar=False, frame=.05, deep=.05, cut=3)


def porch(m):
    """The gabled middle of the front: it breaks through the eave and carries the big window."""
    a, top = 1.62, 7.25
    k = (top - 4.25) / a
    spans = [(0, 1.0, 0)]
    x = cuts(-a, a, spans, (0,))
    z = Z1 + .02
    high = top - np.abs(x) * k
    wall(m, Z, (0, 0, z), x, openings(x, spans), high, paint(.34, .58), .34, 6, (STONE, EDGE))

    def inside(u, v):
        hole = ((np.abs(u) < 1.34) & (v < 3.98)) | (v < UP + .02) | ((np.abs(u) < .54) & (v > 4.35) & (v < 6.2))
        return (v < top - np.abs(u) * k - .14) & ~hole
    courses(m, Z, (0, 0, z), -a, a, UP, top, inside, STONE, lambda u, v: .54 + .035 * (v - 2.2), .34, .74, seed=5)
    portal(m, z, 1.0, UP, 4.62)
    for q in (-.21, .21):
        lancet(m, (q, 5.62, z + .01), Z, .17, .86, STONE, LIGHT, 1.35, .08, .13, glow=.66)
    bud(m, (0, top + .16, z - .16), .15, STONE)
    for s in (-1, 1):
        brush(m, (s * .12, top - .30, z + .02), Z, (s, -k, 0), 1.9, .28, INK, .02)
        brush(m, (s * 1.40, 4.0, z + .02), Z, (0, -1, 0), 1.5, .28, INK, .02)
        # its own small roof, running back into the big one
        back = MID + (Z1 - MID) * (TOP - top) / (TOP - EAVE)
        A, B = np.array([s * (a + .08), 4.20, 0]), np.array([0., top, 0])
        n = unit(np.array([s * (top - 4.20), a, 0]))
        S = lambda u, v: A + np.multiply.outer(np.asarray(v, float), B - A) + np.multiply.outer(
            z - .30 - np.asarray(u, float) * (z - .30 - back + .2), Z)
        slates(m, S, n, SLATE, INK, 7, 5, 31 + s, .36, .74, 1, 2, .34)
    ridge(m, (0, top + .02, MID + .9), (0, top + .02, z - .3), SLATE, EDGE, .16)


def chimney(m, x, z):
    """A plain stone stack, narrower at the top, with one long flue."""
    y0, y1 = slope(z) - .5, TOP + 1.15
    box(m, (x - .44, y0, z - .30), (x + .44, TOP + .20, z + .30), STONE, .0)
    box(m, (x - .50, TOP + .16, z - .36), (x + .50, TOP + .28, z + .36), STONE, .14, '')
    box(m, (x - .34, TOP + .28, z - .22), (x + .34, y1, z + .22), STONE, .04)
    box(m, (x - .44, y1, z - .32), (x + .44, y1 + .12, z + .32), STONE, .10, '')
    strip(m, [(x - .30, y1 + .125, z - .13), (x + .30, y1 + .125, z - .13)], [(x - .30, y1 + .125, z + .13), (x + .30, y1 + .125, z + .13)], Y, INK, INK)      # the flue, open to the sky
    brush(m, (x + .12, TOP + .12, z + .31), Z, (0, -1, 0), 1.0, .42, INK, .02)


def dormer(m, x, y):
    """A small gabled light in the roof: y is its sill on the slope."""
    z = MID + (Z1 - MID) * (TOP - y) / (TOP - EAVE) + .04
    w, h, t = .36, .52, 1.22
    back = lambda q: MID + (Z1 - MID) * (TOP - y - q) / (TOP - EAVE) - .05
    m.add([(x - w, y - .08, z), (x + w, y - .08, z), (x + w, y + h, z), (x, y + t, z), (x - w, y + h, z)], [(0, 1, 2), (0, 2, 3), (0, 3, 4)], ramp(STONE, np.array([.40, .40, .58, .78, .58])), WASH, crease=20)
    lancet(m, (x, y + .50, z), Z, .14, .40, STONE, LIGHT, 1.3, .08, .08, glow=.66, cut=4)
    for s in (-1, 1):
        strip(m, [(x + s * w, y - .08, z), (x + s * w, y + h, z)], [(x + s * w, y - .08, back(-.08)), (x + s * w, y + h, back(h))], X * s, ramp(STONE, np.array([.25, .45])), ramp(STONE, np.array([.15, .35])), crease=20)
        n = unit(np.array([s * (t - h), w, 0.]))
        e = np.array([s * .12, -.12 * (t - h) / w, 0])
        A, B = np.array([x + s * w, y + h, z + .12]) + e, np.array([x, y + t + .02, z + .12])
        strip(m, [A, B], [[*A[:2], back(h - .3)], [*B[:2], back(t)]], n, ramp(SLATE, np.array([.34, .74])), ramp(SLATE, np.array([.30, .66])), crease=20)
        m.beam(A + n * .02, B + n * .02, .10, .10, STONE, .0, 2, face=Z, mat=WASH, tone=.16)
        ink(m, [A + n * .05 - Z * .05, A + n * .05 + Z * (back(h - .3) - z - .1)], n, [.05, .16, .10], INK, .02, 3)


def valley(m, n):
    """Ink where the roof meets something: down both sides of the porch, along the tower and the verge, a few runs from the ridge."""
    k = (TOP - EAVE) / (Z1 - MID)
    on = lambda x, y: np.array([x, y, MID + (TOP - y) / k])
    for s, l in ((-1, 2.7), (1, 1.9)):
        a, b = on(s * .16, 7.12), on(s * 1.72, 4.55)
        brush(m, a, n, b - a, l, .46, INK, .06, cell=0 if s < 0 else 2)
    for x, y, l, w, c in ((-3.42, 8.72, 3.8, .56, 0), (-1.95, 8.72, 1.9, .66, 1), (.62, 8.72, 1.3, .52, 2), (1.44, 8.72, 3.4, .58, 1)):
        brush(m, on(x, y), n, (0, -k, 1), l, w, INK, .06, cell=c)
    for x, y, l, w in ((-3.3, 5.0, 1.9, .30), (-1.75, 4.62, -1.2, .24), (-.75, 7.55, -1.3, .26)):
        brush(m, on(x, y), n, (np.sign(l), 0, 0), abs(l), w, INK, .06, start=.06)


def roof(m):
    # the front wall left of the porch: a low arcade under the eave, with two small lights
    spans = [(-1.835, .36, 0), (-3.085, .38, 0)]
    x = cuts(-3.98, -1.30, spans)
    y1 = EAVE - .40
    wall(m, Z, (0, 0, Z1), x, openings(x, spans), np.full(len(x), y1), paint(.30, .50, 2.2, 4), .34, 3, (STONE, EDGE), .02)

    def inside(u, v):
        hole = v < UP + .02
        for c, h, _ in spans:
            hole |= (np.abs(u - c) < h + .10) & (v < UP + arch_y(np.minimum(np.abs(u - c), h + .09), h + .10) + .02)
        return ~hole
    courses(m, Z, (0, 0, Z1), -3.98, -1.60, UP, y1, inside, STONE, lambda u, v: .52, .34, .80, seed=6)
    for c, h, _ in spans:
        wedges(m, (c, UP, Z1), Z, h, STONE, 1.15, 0., .14, .025, 4, tone=.04, hood=False)
    for c in (-1.84, -3.10):
        lancet(m, (c, 3.42, Z1 + .01), Z, .12, .30, STONE, LIGHT, bar=False, frame=.07, cut=3)
    for q, y in ((-2.46, 3.45), (-3.80, 3.45)):
        pier(m, (q, 0, Z1 - .04), Z, .44, UP, [(y, .34)], STONE, .08)
        brush(m, (q + .10, y - .05, Z1 + .32), Z, (0, -1, 0), .95, .26, INK, .02)
    pinnacle(m, (-3.80, 3.60, Z1 + .06), .32, 1.70, STONE, SLATE, INK, EDGE)
    # the back: three broad arches under the eave
    spans = [(0, .9, 0), (-2.5, .85, 0), (2.5, .85, 0)]
    x = cuts(-3.98, 3.98, spans)
    wall(m, -Z, (0, 0, Z0), x, openings(x, spans, k=.76), np.full(len(x), y1), paint(.28, .46, 2.2, 4), .34, 3, (STONE, EDGE), .02)
    for q in (-3.72, -1.25, 1.25, 3.72):
        pier(m, (q, 0, Z0 + .04), -Z, .46, UP, [(3.2, .32)], STONE, .08)
        brush(m, (q, 3.15, Z0 - .30), -Z, (0, -1, 0), .9, .26, INK, .02)
    for s in (-1, 1):
        ends(m, s)
    # the big roof: in front it stops at the tower
    d = Z1 - MID
    over = .14
    drop = over * (TOP - EAVE) / d
    n = unit(np.array([0, d, TOP - EAVE]))
    plane(m, (0, EAVE - drop, Z1 + over), (0, TOP, MID), -3.66, TX0 + .02, n, 21, 12, 11, .34, .80, 1, 0, .50)
    t = (TZ0 - MID) / d
    plane(m, (0, TOP - t * (TOP - EAVE), TZ0), (0, TOP, MID), TX0 + .02, 3.66, n, 22, 5, 5, .50, .78, 0, 0, .40)
    valley(m, n)
    dormer(m, -2.62, 5.55)
    n = n * [1, 1, -1]
    plane(m, (0, EAVE - drop, Z0 - over), (0, TOP, MID), -3.66, 3.66, n, 23, 10, 11, .34, .78, 2, 4, .56)
    ridge(m, (-3.62, TOP + .02, MID), (3.62, TOP + .02, MID), SLATE, EDGE)
    for e, x0, x1 in ((1, -3.6, -1.7), (-1, -3.6, 3.6)):    # the eave catches the sky
        z = Z1 + over if e > 0 else Z0 - over
        ink(m, [(x0, EAVE - drop + .08, z), ((x0 + x1) / 2, EAVE - drop + .08, z), (x1, EAVE - drop + .08, z)], unit(np.array([0, .6, e])), [.03, .075, .03], EDGE, .02, 7)
    porch(m)
    tower(m)
    chimney(m, -2.55, MID - .55)
    cloth(m, (TX0 + TX1) / 2, 4.86, TZ1 + .06, .54, 1.62)


def build():
    p = Plan('guardhouse')
    m = Model('GuardHouse2', 57, dict(P, shade='302a24'))
    hall(m, p)
    with m.at((0, 0, 0), TURN):
        piers(m)
        furnish(m)
        leaves(m)
        stains(m)
        keyboard(m, (-1.84, 1.05, 3.25), Z)
        for x in (-1.22, 1.22):
            lantern(m, (x, 1.62, 3.53), .13, 'd9c48e', IRON, reach=1.9, hang=0, light='D8C49A')
        m.lamp((0, 2.2, 0), 'ead9b4', 3.6)
        m.lamp((0, 1.5, 3.9), 'c79f62', 2.6)
        m.lamp((0, 5.6, 4.4), 'b98a4a', 1.9)
        m.lamp((2.85, 7.9, 4.6), 'b98a4a', 2.3)
        m.part = 'Roof'
        roof(m)
    m.finish(HERE / 'tower.glb')


if __name__ == '__main__':
    build()
