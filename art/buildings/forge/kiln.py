"""Forge, the second one: an eight-sided kiln of basalt in the middle, open to the sky, with low steep roofs on all four sides."""
import numpy as np

import hall
from hall import HERE, L, P, TURN, coals, tools
from bits import lantern
from clay import WASH, Model, Plan, X, Y, Z, ramp, rot, unit
from gothic import (UP, base, basis, box, brush, bud, courses, doors, facade, ink, lancet, mist, pier, pinnacle, pitched, porch, posts, ridge, slates, strip,
                    wedges)

Z1, Z0 = 3.34, -3.38
DOOR = .5
C = np.array([0., 0., -.40])                                # middle of the kiln, over the hearth
T8 = np.tan(np.pi / 8)
LOW, MID, TOP = 4.6, 8.3, 12.3                              # kiln: where it leaves the roofs, its shoulder, its rim
EAVE, NECK = 3.35, 5.75                                     # the low roofs


def eight(m, y0, y1, a0, a1, tone, seed, size=(.44, .86), hole=None):
    """Eight upright faces that narrow towards the top. a0, a1: distance of a face from the middle."""
    H = np.hypot(y1 - y0, a0 - a1)
    for i in range(8):
        n = np.array([np.sin(i * np.pi / 4), 0, np.cos(i * np.pi / 4)])
        r = np.cross(Y, n)
        up = unit((Y * (y1 - y0) + n * (a1 - a0)))
        with m.at(C + n * a0 + Y * y0, np.column_stack((r, up, np.cross(r, up)))):
            w = lambda v: (a0 + (a1 - a0) * v / H) * T8
            for a, b in zip(np.linspace(0, 1, 4)[:-1], np.linspace(0, 1, 4)[1:]):
                g = lambda t: [(-w(t * H), t * H, 0), (w(t * H), t * H, 0)]
                strip(m, g(a), g(b), Z, ramp(L.stone, .24 + tone + .20 * a), ramp(L.stone, .24 + tone + .20 * b), crease=20)

            def inside(u, v):
                bad = np.abs(u) > w(v) - .10
                if hole:
                    bad |= (np.abs(u) < hole[0]) & (v > hole[1]) & (v < hole[2])
                return ~bad
            courses(m, Z, (0, 0, 0), -w(0), w(0), 0, H, inside, L.stone, lambda u, v: .44 + tone + .20 * v / H, *size, seed=seed + i)
            yield i, n, H, w


def rim(m, y, a, h, out, tone=.12):
    """A moulding round the kiln."""
    for i in range(8):
        t = (i + .5) * np.pi / 4
        p, q = (C + Y * y + np.array([np.sin(e), 0, np.cos(e)]) * (a + out) / np.cos(np.pi / 8) for e in (t - np.pi / 4, t))
        d = unit(q - p)
        n = np.array([np.sin(t - np.pi / 8), 0, np.cos(t - np.pi / 8)])
        b0, b1 = p - n * (out + .10), q - n * (out + .10)
        strip(m, [p, q], [p + Y * h, q + Y * h], n, ramp(L.stone, .36 + tone), ramp(L.stone, .58 + tone), crease=20)
        strip(m, [p + Y * h, q + Y * h], [b0 + Y * h * 1.1, b1 + Y * h * 1.1], Y, ramp(L.stone, .80), ramp(L.stone, .66), crease=20)
        strip(m, [p, q], [b0, b1], -Y, ramp(L.stone, .06), ramp(L.stone, .04), crease=20)


def kiln(m):
    a0, a1, a2, a3 = 2.18, 1.72, 1.55, 1.28
    for i, n, H, w in eight(m, LOW, MID, a0, a1, .02, 60, hole=(.36, 1.15, 3.1)):
        lancet(m, (0, 2.45, .01), Z, .20, 1.05, L.stone, L.light, 1.35, .11, .14, glow=.85, cut=3)
        for s in (-1, 1):
            brush(m, (s * (w(H) - .22), H - .02, 0), Z, (s * .10, -1, 0), 2.3 if (i + s) % 3 else 1.5, .40, L.ink, .03)
    for i, n, H, w in eight(m, MID + .30, TOP, a2, a3, .06, 80):
        brush(m, (.12 * (-1) ** i, H - .02, 0), Z, (0, -1, 0), (2.9, 1.7, 2.3)[i % 3], .56, L.ink, .03)
    for i in range(8):                                      # ribs on the corners, a pinnacle where they end
        t = (i + .5) * np.pi / 4
        d = np.array([np.sin(t), 0, np.cos(t)])
        e = 1 / np.cos(np.pi / 8)
        m.beam(C + d * (a0 * e + .02) + Y * LOW, C + d * (a1 * e + .02) + Y * (MID + .1), .34, .158, L.stone, .0, 2, face=d, mat=WASH, tone=.04)
        m.beam(C + d * a2 * e + Y * (MID + .2), C + d * a3 * e + Y * TOP, .24, .155, L.stone, .0, 2, face=d, mat=WASH, tone=.10)
        with m.at(C + d * (a1 * e + .04) + Y * (MID + .08), rot('y', np.degrees(t))):
            pinnacle(m, (0, 0, 0), .32, 1.55, L.stone, L.roof, L.ink, L.edge, False)
    rim(m, MID, a1, .20, .14)
    # the sloping shoulder between the two stages
    ring = lambda a, y: [C + Y * y + np.array([np.sin(t), 0, np.cos(t)]) * a / np.cos(np.pi / 8) for t in (np.arange(8) + .5) * np.pi / 4]
    A, B = ring(a1 + .1, MID + .2), ring(a2 - .02, MID + .42)
    for i in range(8):
        j = (i + 1) % 8
        strip(m, [A[i], A[j]], [B[i], B[j]], A[i] + A[j] - 2 * C + Y, ramp(L.stone, .80), ramp(L.stone, .62), crease=20)
    rim(m, TOP - .75, a3 + .05, .12, .08)
    rim(m, TOP, a3, .30, .20, .16)
    # the mouth: dark inside, fire below, a few iron bars across
    q0, q1 = ring(a3 - .30, TOP - .75), ring(a3 - .12, TOP + .32)
    for i in range(8):
        j = (i + 1) % 8
        strip(m, [q0[i], q0[j]], [q1[i], q1[j]], 2 * C - A[i] - A[j] + Y * .1, ramp(L.light, .34), ramp(L.stone, .10), crease=20)
    v = np.array([C + Y * (TOP - .72), *q0])
    m.add(v, [(0, 1 + i, 1 + (i + 1) % 8) for i in range(8)], ramp(L.light, np.array([.78] + [.42] * 8)), WASH, glow=1.)
    for x in (-.55, 0., .55):
        w = np.sqrt(max(0., 1.12 ** 2 - x * x))
        m.beam(C + [x, TOP + .20, -w], C + [x, TOP + .20, w], .08, .10, L.iron, .0, 2, tone=.05)


def skirt(m):
    """Four steep slopes from the walls up to the kiln, with lead on the hips."""
    ox, oz1, oz0, ix, iz = 4.58, 3.55, -3.58, 1.78, 1.78
    out = [np.array([sx * ox, EAVE - .10, z]) for sx, z in ((-1, oz1), (1, oz1), (1, oz0), (-1, oz0))]
    top = [np.array([sx * ix, NECK, C[2] + sz * iz]) for sx, sz in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
    for i, (rows, cols, strokes) in enumerate(((8, 14, 0), (8, 11, 4), (6, 13, 5), (8, 11, 4))):
        a, b, c, d = out[i], out[(i + 1) % 4], top[(i + 1) % 4], top[i]
        S = lambda u, v, a=a, b=b, c=c, d=d: (a + np.multiply.outer(np.asarray(u, float), b - a)) * (1 - np.asarray(v, float))[..., None] + (d + np.multiply.outer(np.asarray(u, float), c - d)) * np.asarray(v, float)[..., None]
        n = np.cross(b - a, d - a)
        n = unit(n if n[1] > 0 else -n)
        slates(m, S, n, L.roof, L.ink, rows, cols, 71 + i, .32, .74, 1, strokes, .52)
        q = [a + (b - a) * t + n * .055 + (d - a) * .015 for t in (.01, .5, .99)]
        ink(m, q, unit(n * [1.5, .6, 1.5]), [.03, .075, .03], L.edge, .012, 7)
        ridge(m, a + (d - a) * .02 + Y * .05, d + Y * .05, L.roof, L.edge, .18)
        if i == 0:                                          # in front the ink gathers beside the gable and the hips
            for u, l, w in ((.10, 1.7, .5), (.30, 2.2, .56), (.80, 2.0, .54), (.93, 1.3, .44)):
                p = S(np.array(u), np.array(.98))
                brush(m, p, n, S(np.array(u), np.array(.2)) - p, l, w, L.ink, .055)


def gable(m):
    """The entrance: a gable that stands forward of the low roofs, with two tall lights."""
    a, top = 1.86, 7.05
    k = (top - 3.95) / a
    z = Z1 + .02
    high = lambda x: top + .1 - np.abs(np.asarray(x, float) - DOOR) * k
    facade(m, L, Z, (0, 0, z), DOOR - a, DOOR + a, high, [(DOOR, 1.0, 0)], [(DOOR - 1.38, DOOR + 1.38, UP, 3.98), (DOOR - .62, DOOR + .62, 4.2, 6.0)], (DOOR,), seed=3, size=(.38, .80), lo=.36, hi=.60, thick=.36)
    porch(m, L, DOOR, z, 1.0, UP, 4.30)
    for s in (-1, 1):
        lancet(m, (DOOR + s * .27, 5.35, z + .01), Z, .19, .95, L.stone, L.light, 1.35, .10, .14, glow=.85, cut=4)
        brush(m, (DOOR + s * .14, top - .22, z + .02), Z, (s, -k, 0), 2.2, .34, L.ink, .02)
        brush(m, (DOOR + s * 1.62, 4.2, z + .02), Z, (0, -1, 0), 1.7, .34, L.ink, .02)
        pier(m, (DOOR + s * a, 0, z - .04), Z, .50, UP, [(3.7, .44), (4.7, .26)], L.stone, .08)
        brush(m, (DOOR + s * a + .06, 3.64, z + .40), Z, (0, -1, 0), 1.3, .30, L.ink, .02)
        pinnacle(m, (DOOR + s * a, 4.85, z), .38, 1.75, L.stone, L.roof, L.ink, L.edge)
    pitched(m, L, DOOR, a, 3.95, top, .95, z - .30, 7, 5, 91, .38, .78, 0, 2, .42, .10)
    ridge(m, (DOOR, top + .02, 1.1), (DOOR, top + .02, z - .3), L.roof, L.edge, .17)
    bud(m, (DOOR, top + .26, z - .18), .16, L.stone)


def around(m):
    """The low walls over the arches on all four sides, and a pinnacle on every corner."""
    y = EAVE - .22
    flat = lambda x: np.full(np.shape(x), y)
    f = lambda n, at, a, b, spans, seed, k=1.15, lo=.32: facade(m, L, n, at, a, b, flat, spans, seed=seed, size=(.36, .86), lo=lo, hi=lo + .16, thick=.30, lip=.02, rows=2, k=k, trim=.0)
    f(Z, (0, 0, Z1), -4.42, -1.30, [(-3.62, .36, 0), (-2.42, .36, 0)], 11)
    f(Z, (0, 0, Z1), 2.30, 4.42, [(3.30, .48, 0)], 12)
    f(-Z, (0, 0, Z0), -4.42, 4.42, [(-3.05, .85, 0), (-1.0, .85, 0), (1.05, .85, 0), (3.05, .85, 0)], 13, .78, .28)
    f(-X, (-4.42, 0, 0), -3.30, 3.30, [(-1.5, .92, 0), (1.35, .78, 0)], 14, .78, .28)
    f(X, (4.42, 0, 0), -3.30, 3.30, [(2.1, .72, 0), (0, .72, 0), (-2.1, .72, 0)], 15, .78, .28)
    for c, a in ((-3.62, .36), (-2.42, .36), (3.30, .48)):
        wedges(m, (c, UP, Z1), Z, a, L.stone, 1.15, 0., .14, .025, 4, tone=.04, hood=False)
    for sx in (-1, 1):
        for z, n in ((Z1, Z), (Z0, -Z)):
            pier(m, (sx * 4.22, 0, z - n[2] * .04), n, .48, UP, [(3.1, .34)], L.stone, .08)
            brush(m, (sx * 4.22, 3.05, z + n[2] * .31), n, (0, -1, 0), .82, .30, L.ink, .02)
            pinnacle(m, (sx * 4.24, 3.24, z - n[2] * .02), .40, 2.05, L.stone, L.roof, L.ink, L.edge, n[2] > 0)


def build():
    p = Plan('forge')
    m = Model('Forge2', 43, dict(P, shade='2a2624'))
    base(m, p, L, '241f1c', '4a4744 625d57 7f776c', skip=lambda r, c: r in (3, 4) and 3 <= c <= 5)
    mist(m, p, '6f665b')
    with m.at((0, 0, 0), TURN):
        posts(m, L, [(x, 3.12, w, .72) for x, w in ((-4.2, .56), (-3.01, .44), (-1.60, .60), (-.76, .48), (1.76, .48), (2.52, .50), (4.2, .56))]
              + [(x, -3.12, .56, .72) for x in (-4.2, -2.03, .03, 2.05, 4.2)]
              + [(-4.12, z, .72, .56) for z in (-.22, 2.45, -2.78)] + [(4.12, z, .72, .52) for z in (1.05, -1.05)])
        coals(m)
        tools(m)
        for i, x in enumerate((-4.2, -3.01, -1.60, -.76, 1.76, 2.52, 4.2)):
            brush(m, (x + (.12 if i % 2 else -.12), 2.2, 3.485), Z, (0, -1, 0), 1.8, .28, L.ink, .012, cell=i % 4)
        for s in (-1, 1):
            for i, z in enumerate((3.2, .2, -3.2) if s < 0 else (3.2, 1.05, -1.05, -3.2)):
                brush(m, (s * 4.485, 2.2, z), X * s, (0, -1, 0), 1.7, .28, L.ink, .012, cell=i % 4)
        doors(m, L, DOOR, 1.0, 2.58, 3.38)
        for x in (-.76, 1.76):
            lantern(m, (x, 1.62, 3.53), .13, 'ffb45c', L.iron, reach=1.9, hang=0, light='FFA050')
        m.lamp((0, 1.8, -.4), 'ff9a45', 4.4)
        m.lamp((DOOR, 1.4, 4.0), 'ff8c3c', 2.8)
        m.lamp((DOOR, 5.6, 4.5), 'e8742a', 2.3)
        m.lamp((0, 7.4, 3.0), 'e8742a', 2.6)
        m.lamp((0, 12.9, 0), 'f08030', 2.4)
        m.part = 'Roof'
        around(m)
        skirt(m)
        gable(m)
        kiln(m)
    m.finish(HERE / 'kiln.glb')


if __name__ == '__main__':
    build()
