"""Forge, the second one: a massive square furnace of black stone, open and burning at the top, with sheds of rough boards round its foot."""
from basalt import *

TOP = 9.3
W0, W1 = (2.55, 2.02), (1.72, 1.46)                         # half width and depth at head height and at the rim
EAVE, NECK = 3.40, 4.36                                     # the sheds
OX, OZ = 4.66, 3.72

half = lambda y: [a + (b - a) * (y - UP) / (TOP - UP) for a, b in zip(W0, W1)]


def stack(m):
    for i, n, H, w in batter(m, HEARTH, UP, TOP, W0, W1, 9, (.52, 1.05), hole=(1.12, 4.1, 7.0)):
        for x, l, k in ((-.95, 2.6, .50), (.2, 1.5, .42), (1.0, 3.0, .52)) if i else ((-1.38, 3.2, .44), (1.40, 2.5, .44)):
            brush(m, (x * (1 if i % 2 else -1), H - .02, .03), Z, (0, -1, 0), l, k, L.ink, .02)
        if i == 0:                                          # the working arch: stones that step out to carry the wall over a square mouth
            y = lambda q: q - UP
            m.add([(-.78, y(4.1), .035), (.78, y(4.1), .035), (.78, y(6.35), .035), (-.78, y(6.35), .035)], [(0, 1, 2), (0, 2, 3)], ramp(L.light, [.80, .80, .16, .16]), WASH, glow=.95)
            for s in (-1, 1):
                for j, (a, b, e) in enumerate(((4.1, 5.35, .78), (5.35, 5.85, .60), (5.85, 6.35, .40))):
                    box(m, (min(s * e, s * 1.16), y(a), .0), (max(s * e, s * 1.16), y(b) - .015, .22), L.stone, .10 + .03 * j, '')
            box(m, (-1.30, y(6.35), .0), (1.30, y(6.80), .28), L.stone, .16, '')
            box(m, (-.80, y(6.27), .02), (.80, y(6.35), .24), L.iron, .20, '')
    for y in (7.55, 8.55):
        w, d = half(y)
        collar(m, HEARTH, y, .15, w + .08, d + .08, .10, L.iron, .16)
    collar(m, HEARTH, TOP - .04, .30, W1[0] + .20, W1[1] + .20, .66, tone=.10, worn=.07)
    collar(m, HEARTH, TOP + .26, .34, W1[0] - .02, W1[1] - .02, .42, tone=.18, worn=.07)
    mouth(m, HEARTH, TOP + .58, W1[0] - .44, W1[1] - .44, .8)


def sheds(m):
    """Four slopes of boards from the walls up to the furnace."""
    w, d = half(NECK)
    z1, z0 = HEARTH[2] + d - .04, HEARTH[2] - d + .04
    w -= .04
    p = [(-OX, OZ), (OX, OZ), (OX, -OZ), (-OX, -OZ)]
    q = [(-w, z1), (w, z1), (w, z0), (-w, z0)]
    for i, c in enumerate((17, 13, 17, 13)):
        j = (i + 1) % 4
        a, b, e, f = (np.array([k[0], y, k[1]]) for k, y in ((p[i], EAVE), (p[j], EAVE), (q[j], NECK), (q[i], NECK)))
        S, n = slope(m, a, b, e, f, 3, c, 61 + i, L.roof, .06, .38, .72)
        m.beam(a + Y * .10, f + Y * .10, .20, .12, L.oak, .0, 2, face=Y, tone=.24)
        ink(m, [S(np.array(u), np.array(.985)) for u in (.04, .3, .7, .96)], n, [.10, .24, .18, .10], L.ink, .09, 8)            # shade where they meet the stone


def front(m):
    """The sheds stand open over the walls: posts, one beam, the glow of the fire behind them."""
    y1 = EAVE - .08
    for n, x0, x1, z in ((Z, -4.34, 4.34, 3.30), (-Z, -4.34, 4.34, 3.30), (X, -3.2, 3.2, 4.26), (-X, -3.2, 3.2, 4.26)):
        with m.at((0, 0, 0), basis(n)):
            m.add([(x0, UP, z - .30), (x1, UP, z - .30), (x1, y1, z - .30), (x0, y1, z - .30)], [(0, 1, 2), (0, 2, 3)], ramp(L.light, [.34, .34, .02, .02] if n[2] > 0 else [.18, .18, .0, .0]), WASH, glow=.55)
            door = n[2] > 0
            for x in ((-4.2, -3.0, -1.86, -.84, 1.84, 2.9, 4.2) if door else np.linspace(x0 + .15, x1 - .15, 5)):
                box(m, (x - .13, UP, z - .16), (x + .13, y1 + .02, z + .12), L.oak, .12, 'd')
            for a, b in (((x0, DOOR - 1.2), (DOOR + 1.2, x1)) if door else ((x0, x1),)):
                box(m, (a, UP, z - .18), (b, UP + .24, z + .16), L.oak, .04, '')
            box(m, (x0 - .1, y1 - .06, z - .02), (x1 + .1, y1 + .14, z + .24), L.oak, .24, '')
    box(m, (DOOR - 1.52, y1 - .30, 3.30), (DOOR + 1.52, y1 + .02, 3.66), L.oak, .22, '')           # the heavy lintel of the door


def build():
    m = low('Forge2', 73, [(-4.18, .60), (-3.0, .46), (-1.86, .46), (-.82, .56), (1.82, .56), (2.9, .46), (4.18, .60)])
    with m.at((0, 0, 0), TURN):
        m.lamp((DOOR, 2.9, 4.5), 'e8742a', 2.4)
        m.lamp((0, 5.2, 2.9), 'f08030', 2.6)
        m.lamp((0, 10.2, 0), 'f08030', 2.4)
        m.part = 'Roof'
        sheds(m)
        front(m)
        stack(m)
    m.finish(HERE / 'furnace.glb')


if __name__ == '__main__':
    build()
