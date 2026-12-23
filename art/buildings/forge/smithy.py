"""Forge, the first one: a long low smithy of black stone under roofs of sooty tiles, with one great leaning chimney over the hearth."""
from basalt import *

RZ = -.5                                                    # the ridge runs from side to side over the hearth
EAVE, RIDGE = 2.96, 5.95                                    # the main roof
LOWER, CREST = 2.62, 4.55                                   # the charcoal store beside it
SPLIT, W, E = -1.80, -4.64, 4.64
OZ = 3.80


def roof_line(eave, top, out=OZ):
    """Height of a roof along the depth of the building, as a wall that faces sideways sees it (u runs from front to back or back to front)."""
    return lambda z: np.where(z > RZ, top - (z - RZ) * (top - eave) / (out - RZ), top - (RZ - z) * (top - eave) / (out + RZ))


def slabs(m):
    for x0, x1, e, t, c, s in ((SPLIT + .30, E - .42, EAVE, RIDGE, 8, 21), (W + .42, SPLIT - .02, LOWER, CREST, 4, 31)):
        slope(m, (x0, e, OZ), (x1, e, OZ), (x1, t, RZ), (x0, t, RZ), 7 if c > 4 else 6, c, s, gone=1 if c > 4 else 0)
        slope(m, (x1, e, -OZ), (x0, e, -OZ), (x0, t, RZ), (x1, t, RZ), 6, c, s + 1)
        box(m, (x0, t - .02, RZ - .24), (x1, t + .16, RZ + .24), L.roof, .20, '')
    # ink gathers beside the walls and under the chimney
    n = unit(np.array([0, OZ - RZ, RIDGE - EAVE]))
    d = np.array([0, EAVE - RIDGE, OZ - RZ])
    for x, l, w in ((SPLIT + .52, 2.6, .34), (E - .62, 2.0, .30)):
        brush(m, (x, RIDGE - .10, RZ + .15), n, d, l, w, L.ink, .13, first=1.)
    ink(m, [(-1.40, 5.22, .62), (0, 5.18, .68), (1.40, 5.22, .62)], n, [.16, .30, .16], L.ink, .13, 7)


def gables(m):
    """Thick walls that stand a little over the slabs: at both ends and between smithy and store."""
    for n, x, e, t, seed, thick in ((X, 4.42, EAVE, RIDGE, 3, .42), (-X, -4.42, LOWER, CREST, 4, .42), (-X, SPLIT, EAVE, RIDGE, 5, .34)):
        f = -1 if n[0] > 0 else 1                           # which way u runs
        line = roof_line(e, t)
        facade(m, L, n, (x, 0, 0), -3.66, 3.66, lambda u: line(np.asarray(u, float) * f) + .24, [], [(-.5, .5, 3.5, 4.4)] if x > 4 else [], (RZ * f,), seed=seed, size=(.44, .95), lo=.32, hi=.52, thick=thick, lip=.04, rows=3, tone=.02)
    hatch(m, (4.43, 3.95, 0), X, .34, .34)


def front(m):
    """The front over head height: one long beam on the piers, and the door under a roof of boards on heavy timber."""
    for z0, z1 in ((3.02, 3.44), (-3.44, -3.02)):
        for x0, x1 in ((-4.30, SPLIT - .1), (SPLIT + .1, 4.30)):
            box(m, (x0, UP, z0), (x1, UP + .36, z1), L.oak, .06, '')
    # the entrance: a low gable of boards on two heavy posts, so the door is found at once
    a, e, t, z = 1.72, 3.02, 4.62, 4.08
    k = (t - e) / a
    wall = z - .22
    for s in (-1, 1):
        x = DOOR + s * 1.36
        box(m, (x - .17, UP, 3.14), (x + .17, e + .22, 3.56), L.oak, .22, 'd')
        slope(m, *((DOOR + s * a, e, z), (DOOR + s * a, e, 1.2), (DOOR, t, 1.2), (DOOR, t, z)), 3, 8, 51 + s, L.roof, .07, .46, .80, shine=False)
        m.beam((DOOR + s * (a - .02), e + .02, z - .06), (DOOR, t + .02, z - .06), .13, .24, L.oak, .0, 2, face=Z, tone=.34)
    box(m, (DOOR - .13, t + .02, 1.3), (DOOR + .13, t + .16, z + .04), L.roof, .30, '')
    xs = np.linspace(-1.5, 1.5, 9)
    for i, (x0, x1) in enumerate(zip(xs[:-1], xs[1:])):     # upright boards, a little uneven
        h = t - .10 - k * max(abs(x0), abs(x1))
        box(m, (DOOR + x0 + .012, e - .02, wall - .06 + .02 * (i % 2)), (DOOR + x1 - .012, max(h, e + .10), wall + .02 * (i % 2)), L.oak, (.10, .20, .14, .24)[i % 4], '')
    box(m, (DOOR - 1.56, UP + .52, wall - .16), (DOOR + 1.56, e + .06, wall + .12), L.oak, .30, '')
    hatch(m, (DOOR, 3.62, wall + .025), Z, .26, .20)
    m.add([(DOOR - 1.2, UP, 3.16), (DOOR + 1.2, UP, 3.16), (DOOR + 1.2, e, 3.16), (DOOR - 1.2, e, 3.16)], [(0, 1, 2), (0, 2, 3)], ramp(L.light, [.40, .40, .06, .06]), WASH, glow=.5)


def chimney(m):
    top = 11.6
    w0, w1 = (1.62, 1.20), (.86, .74)
    for i, n, H, w in batter(m, HEARTH, 3.0, top, w0, w1, 7):
        for x, l, k in ((-.30, 3.0, .46), (.34, 1.9, .40)):
            brush(m, (x * (1 if i % 2 else -1), H - .02, .03), Z, (0, -1, 0), l, k, L.ink, .02)
    at = lambda y: [a + (b - a) * (y - 3.) / (top - 3.) for a, b in zip(w0, w1)]
    for y in (7.1, 9.5):                                    # iron bands hold it together
        w, d = at(y)
        collar(m, HEARTH, y, .14, w + .07, d + .07, .10, L.iron, .16)
    collar(m, HEARTH, top - .04, .22, w1[0] + .14, w1[1] + .14, .42, tone=.10)
    collar(m, HEARTH, top + .18, .26, w1[0] + .04, w1[1] + .04, .30, tone=.16)
    mouth(m, HEARTH, top + .40, w1[0] - .26, w1[1] - .26)


def build():
    m = low('Forge', 71, [(-4.18, .60), (-3.0, .46), (-1.80, .62), (-.80, .54), (1.80, .54), (3.0, .46), (4.18, .60)])
    with m.at((0, 0, 0), TURN):
        m.lamp((DOOR, 3.0, 4.6), 'e8742a', 2.4)
        m.lamp((0, 12.4, .4), 'e8742a', 2.2)
        m.part = 'Roof'
        slabs(m)
        gables(m)
        front(m)
        chimney(m)
    m.finish(HERE / 'smithy.glb')


if __name__ == '__main__':
    build()
