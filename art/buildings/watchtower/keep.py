"""Watchtower, the first one: a plain square tower of field stone that leans inward as it rises, with a walk round its top and a signal fire."""
from frost import *

TOP = 8.9
W0, W1 = (2.36, 2.06), (1.92, 1.68)
OUT = (W1[0] + .34, W1[1] + .34)                            # the parapet stands out over the wall
FLOOR_Y, RIM = TOP + .22, TOP + 1.18


def shaft(m):
    for i, n, H, w in batter(m, (0, 0, 0), 3.0, TOP, W0, W1, 13, (.44, .96), tone=.20):
        if i == 0:
            opening(m, .42, 3.55, .24, .34, True, seed=1)
            opening(m, -.70, 1.75, .13, .30, seed=2)
        elif i == 1:
            opening(m, -.35, 3.3, .15, .32, seed=3)
        else:
            opening(m, .30 if i == 2 else -.25, 2.5 if i == 2 else 3.7, .15, .32, seed=4 + i)
        ink(m, [(-w(H) + .1, H - .42, .05), (-.4, H - .46, .05), (w(H) - .1, H - .42, .05)], Z, [.14, .30, .18], L.ink, .02, 7)       # shade under the walk
    for n, a, d in ((Z, W1[0], W1[1]), (-Z, W1[0], W1[1]), (X, W1[1], W1[0]), (-X, W1[1], W1[0])):
        with m.at((0, 0, 0), basis(n)):
            for x in np.linspace(-a, a, 6 if a > 1.8 else 5):               # stones that carry the walk
                box(m, (x - .13, TOP - .34, d - .20), (x + .13, TOP + .02, d + .30), L.stone, .02, '')


def walk(m):
    """The top: a wall to lean on, a floor with trodden snow."""
    w, d = OUT
    collar(m, (0, 0, 0), TOP, .24, w + .05, d + .05, .50, tone=.20)
    m.add([(-w + .1, FLOOR_Y, -d + .1), (w - .1, FLOOR_Y, -d + .1), (w - .1, FLOOR_Y, d - .1), (-w + .1, FLOOR_Y, d - .1)], [(0, 2, 1), (0, 3, 2)], ramp(L.stone, [.42] * 4), WASH)
    r = np.random.RandomState(5)
    for n, a, e in ((Z, w, d), (-Z, w, d), (X, d - .34, w), (-X, d - .34, w)):
        with m.at((0, 0, 0), basis(n)):
            for j, (y0, y1) in enumerate(((TOP + .22, TOP + .62), (TOP + .62, TOP + 1.02))):
                xs = np.linspace(-a, a, 5) if j else np.r_[-a, np.linspace(-a * .75, a * .75, 4), a]
                xs[1:-1] += r.uniform(-.08, .08, len(xs) - 2)
                for x0, x1 in zip(xs[:-1], xs[1:]):
                    box(m, (x0 + .008, y0, e - .34), (x1 - .008, y1 - .012, e + r.uniform(-.015, .015)), L.stone, r.uniform(.0, .16), 'd')
            xs = np.linspace(-a - .04, a + .04, 4)
            for x0, x1 in zip(xs[:-1], xs[1:]):
                box(m, (x0 + .01, TOP + 1.02, e - .40), (x1 - .01, RIM, e + .06), L.stone, .24, 'd')
            end = a * .10 if n[2] > 0 else a + .02          # the fire keeps one corner clear
            t = np.linspace(-a - .02, end, 6)
            snow_ridge(m, [(x, RIM - .01, e - .17) for x in t], [.20, .24, .19, .25, .21, .16], SNOW, 7, 9, .55, int(3 * n[0] + 5 * n[2]))
    drift(m, -w + .30, w - .30, -d + .30, d - .30, FLOOR_Y, 23)


def hut(m):
    """A stone shelter for the one on watch, under a steep roof of thick slates."""
    cx, cz, a, b = -.42, -.62, 1.12, .84
    e, t = 1.55, 2.62                                       # eave and ridge over the walk
    line = lambda u: t + .10 - np.abs(np.asarray(u, float)) * (t - e) / b
    with m.at((cx, FLOOR_Y - UP, cz)):
        flat = lambda u: np.full(np.shape(u), UP + e)
        for n, at, k in ((Z, (0, 0, b), 0), (-Z, (0, 0, -b), 1)):
            facade(m, L, n, at, -a, a, flat, [], [(-.02, .72, UP, UP + 1.18)] if k == 0 else [], (), seed=31 + k, size=(.36, .72), lo=.36, hi=.56, thick=.20, lip=.0, rows=2, tone=.04, trim=.0)
        for i in range(3):                                  # a door of three broad boards
            box(m, (-.01 + i * .243, UP, b - .02), (.225 + i * .243, UP + 1.17, b + .06), L.oak, (.26, .36, .22)[i], '')
        for y in (.28, .86):
            box(m, (-.01, UP + y, b + .05), (.56, UP + y + .07, b + .09), L.iron, .16, '')
        box(m, (-.22, UP + 1.18, b - .04), (.92, UP + 1.38, b + .12), L.oak, .24, '')
        for s in (-1, 1):
            facade(m, L, X * s, (s * a, 0, 0), -b, b, lambda u: UP + line(u), [], [], (0.,), seed=35 + s, size=(.36, .72), lo=.36, hi=.60, thick=.22, lip=.03, rows=2, tone=.04)
        o = b + .20
        h = UP + e - .20 * (t - e) / b
        for s in (-1, 1):
            q = [(-a + .16, h, s * o), (a - .16, h, s * o), (a - .16, UP + t, 0), (-a + .16, UP + t, 0)]
            S, n = slope(m, *(q if s > 0 else [q[1], q[0], q[3], q[2]]), 4, 6, 41 + s, None, .06, .38, .74)
            snow(m, S, n, 51 + s, .50 if s > 0 else .12, .98, .10, 11, .13)
        snow_ridge(m, [(-a + .1, UP + t + .06, 0), (0, UP + t + .08, 0), (a - .1, UP + t + .06, 0)], [.14, .17, .14], SNOW, 7, 6, .7, 3)


def beacon(m):
    """An iron fire basket on three legs."""
    c = np.array([1.12, FLOOR_Y, .86])
    for a in (30, 150, 270):
        d = np.array([np.cos(np.radians(a)), 0, np.sin(np.radians(a))])
        m.beam(c + d * .42, c + d * .20 + Y * 1.02, .07, .07, L.iron, .0, 2, tone=.10)
    m.lathe(c + Y * .98, [(.16, 0), (.34, .14), (.46, .40)], L.iron, 10, cap=False, crease=30)
    m.lathe(c + Y * 1.36, [(.49, 0), (.49, .08), (.42, .08)], L.iron, 10, cap=False, crease=30)
    for i in range(9):
        a = i * 2.4
        r = .30 * np.sqrt(i / 9)
        m.chunk(c + [np.cos(a) * r, 1.40 + .03 * (i % 3), np.sin(a) * r], (.22, .18, .18), '1c0f0b 6a2410 d8622a ffb060', .03, .01, rot('y', i * 40), 'd', tone=.18 - .3 * r)
    for a, h in ((10, .92), (70, .72), (130, .80)):
        with m.at(c + Y * 1.42, rot('y', a)):
            m.add([(-.24, 0, 0), (.24, 0, 0), (.17, h * .45, 0), (.02, h, 0), (-.20, h * .4, 0)], [(0, 1, 2), (0, 2, 4), (4, 2, 3), (2, 1, 0), (4, 2, 0), (3, 2, 4)],
                  ramp(L.light, np.array([.98, .98, .74, .42, .74])), WASH, glow=1., bake=False)
    m.lamp(c + Y * 1.9, 'ffa24a', 3.6)


def build():
    m = low('Watchtower', 81)
    m.lamp((.42, 6.5, 2.9), 'ffb060', 1.6)
    m.part = 'Roof'
    coat(m, (W0[0] - .08, W0[1] - .08), 3.86, 7)
    shaft(m)
    walk(m)
    hut(m)
    beacon(m)
    m.finish(HERE / 'keep.glb')


if __name__ == '__main__':
    build()
