"""Watchtower, the second one: a tower of round logs on a stone foot, with a wider room on top and a broad roof of boards."""
from frost import *

STONE = 4.55                                                # the stone foot ends here
W, D = 1.98, 1.72                                           # half width and depth of the log tower
WIDE, DEEP = 2.50, 2.24                                     # and of the room on top
FLOOR_Y, EAVE_Y, RIDGE = 7.45, 9.42, 11.75
R = .165


def cabin(m, w, d, y0, y1, holes=(), ends=.26, tone=.0):
    """Walls of round logs, crossed at the corners. holes: (side, centre, half width, from, to)."""
    n = int(round((y1 - y0) / (R * 1.86)))
    step = (y1 - y0) / n
    box(m, (-w + .06, y0, -d + .06), (w - .06, y1, d - .06), L.oak, -.22, '')
    for i in range(n):
        for j, (axis, a, b) in enumerate((('x', w, d), ('z', d, w))):
            y = y0 + step * (i + .5 + .5 * j) - .04
            for s in (-1, 1):
                side = {('x', 1): 0, ('x', -1): 1, ('z', 1): 2, ('z', -1): 3}[axis, s]
                cut = [(-a - ends - m.u(.05), a + ends + m.u(.05))]
                for k, c, h, lo, hi in holes:
                    if k == side and lo - .06 < y < hi + .06:
                        cut = [(cut[0][0], c - h), (c + h, cut[0][1])]
                for p, q in cut:
                    e = lambda t: (t, y, s * b) if axis == 'x' else (s * b, y, t)
                    m.tube([e(p), e(q)], R * (1 + m.u(.06)), L.oak, 7, 2, end='d8bd93 a98c65', tone=tone + m.u(.09), wob=.03)


def window(m, side, c, h, lo, hi, w, d, lit):
    n = (Z, -Z, X, -X)[side]
    k = {0: 1, 1: -1, 2: -1, 3: 1}[side]                    # which way the wall runs seen from outside
    with m.at(n * (d if side < 2 else w), basis(n)):
        opening(m, c * k, (lo + hi) / 2, h, (hi - lo) / 2, lit, L.oak, .20, seed=side)


def tower(m):
    for i, n, H, w in batter(m, (0, 0, 0), 3.0, STONE, (2.36, 2.08), (2.24, 1.97), 17, (.44, .96), tone=.20):
        snow_ridge(m, [(-w(H) + .02, H + .03, -.10), (0, H + .05, -.10), (w(H) - .02, H + .03, -.10)], [.15, .20, .15], SNOW, 7, 8, .55, i)
    low_holes = [(0, -.55, .20, 5.55, 6.10), (3, .3, .20, 5.6, 6.1)]
    cabin(m, W, D, STONE, FLOOR_Y - .30, low_holes)
    for k, c, h, lo, hi in low_holes:
        window(m, k, c, h, lo, hi, W, D, False)
    for i, o in enumerate((.10, .30, .50)):                 # the upper logs step out and carry the room
        y = FLOOR_Y - .52 + i * .22
        for x in np.linspace(-W, W, 5):
            m.tube([(x, y, -D - o), (x, y, D + o)], .12, L.oak, 7, 2, end='d8bd93 a98c65', tone=-.02, wob=.03)
        for z in np.linspace(-D * .6, D * .6, 3):
            m.tube([(-W - o, y + .02, z), (W + o, y + .02, z)], .12, L.oak, 7, 2, end='d8bd93 a98c65', tone=-.02, wob=.03)
    holes = [(0, .35, .62, 8.02, 8.62), (1, -.4, .34, 8.02, 8.55), (2, .2, .34, 8.02, 8.55), (3, -.2, .34, 8.02, 8.55)]
    cabin(m, WIDE, DEEP, FLOOR_Y, EAVE_Y, holes, .24, .05)
    for k, c, h, lo, hi in holes:
        window(m, k, c, h, lo, hi, WIDE, DEEP, k == 0)


def roof(m):
    a, b, r = WIDE + .52, DEEP + .50, .95
    p = [(-a, b), (a, b), (a, -b), (-a, -b)]
    q = [(-r, 0), (r, 0), (r, 0), (-r, 0)]
    for i in range(4):
        j = (i + 1) % 4
        A, B, C, E = (np.array([k[0], y, k[1]], float) for k, y in ((p[i], EAVE_Y), (p[j], EAVE_Y), (q[j], RIDGE), (q[i], RIDGE)))
        S, n = slope(m, A, B, C, E, 5, 13 if i % 2 == 0 else 11, 61 + i, L.oak, .07, .34, .66)
        snow(m, S, n, 71 + i, (.42, .34, .16, .40)[i], .96, .15, 17, .17, a=.06, b=.94)
        m.beam(A + Y * .10, E + Y * .10, .22, .13, L.oak, .0, 2, face=Y, tone=.20)
        d = unit(B - A)
        box_y = EAVE_Y - .10
        m.beam(A + Y * (box_y - EAVE_Y) + d * .1, B + Y * (box_y - EAVE_Y) - d * .1, .16, .16, L.oak, .0, 2, face=Y, tone=.06)
    snow_ridge(m, [(-r - .1, RIDGE + .10, 0), (0, RIDGE + .14, 0), (r + .1, RIDGE + .10, 0)], [.18, .23, .18], SNOW, 7, 8, .7, 9)


def build():
    m = low('Watchtower2', 83)
    m.lamp((.35, 8.2, 3.3), 'ffb060', 2.2)
    m.part = 'Roof'
    coat(m, (2.28, 2.00), 3.80, 9)
    tower(m)
    roof(m)
    m.finish(HERE / 'logs.glb')


if __name__ == '__main__':
    build()
