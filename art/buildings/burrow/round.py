"""Burrow, the second one: an eight-sided house under a steep tent roof, sunk between low mossy slopes on all sides."""
import numpy as np

from chapel import DOOR, END, HERE, L, LOW, MOSS, OUT, TURN, common, low, plane
from clay import WASH, Y, Z, rot, unit
from gothic import (UP, brush, bud, eight, facade, lancet, loft, moss, pier, pinnacle, pitched, porch, ridge, rim, slates)

C = np.zeros(3)
NECK, HEAD, TIP = 5.00, 7.15, 13.3                          # where the low roofs end, the eaves of the tent, its tip
IN = 2.12                                                   # middle of the house to its upper walls
SKIRT = [(-2.62, OUT), (2.62, OUT), (OUT, 2.62), (OUT, -2.62), (2.62, -OUT), (-2.62, -OUT), (-OUT, -2.62), (-OUT, 2.62)]

corner = lambda i, a, y: np.array([np.sin((i - .5) * np.pi / 4), 0, np.cos((i - .5) * np.pi / 4)]) * a / np.cos(np.pi / 8) + Y * y


def low_roofs(m):
    """Eight slopes from the low walls up to the house, lead on the folds, moss along the eaves. The doors cut into two of them."""
    rise = (NECK - LOW) / (OUT - (IN - .1))
    for i in range(8):
        a, b = SKIRT[i], SKIRT[(i + 1) % 8]
        a, b = np.array([a[0], LOW, a[1]]), np.array([b[0], LOW, b[1]])
        c, d = corner(i + 1, IN - .1, NECK), corner(i, IN - .1, NECK)
        ridge(m, a + Y * .05, d + Y * .05, L.roof, L.edge, .17)
        if i % 4:
            plane(m, a, b, c, d, 6, 8 if i % 2 == 0 else 6, 60 + i, 3, .42, low=1., high=-.4, nu=12, nv=7)
            continue
        f = 1 if i == 0 else -1
        t = (OUT - END + .30) / (OUT - (IN - .1))           # behind the gable wall
        a1, b1 = a + (d - a) * t, b + (c - b) * t
        plane(m, a1, b1, c, d, 5, 8, 60 + i, 0, low=-.3, high=.3, nu=8, nv=5)
        for x, q, r in ((DOOR - 1.80, a, a1) if f > 0 else (DOOR + 1.80, a, a1), (DOOR + 1.80, b, b1) if f > 0 else (DOOR - 1.80, b, b1)):
            e, h = np.array([x, LOW, f * OUT]), np.array([x, a1[1], a1[2]])
            plane(m, *((q, e, h, r) if q is a else (e, q, r, h)), 2, 3 if abs(x - q[0]) > .6 else 1, 70 + i, 0, low=.8, high=.6, nu=6, nv=3, gone=0)


def drum(m):
    """The short upright wall over the low roofs, with one tall light in every side."""
    for i, n, H, w in eight(m, L, C, NECK - .35, HEAD, IN, IN - .04, .06, 30, (.38, .80), (.40, .55, 2.15)):
        lancet(m, (0, 1.45, .01), Z, .25, .66, L.stone, L.light, 1.3, .12, .15, glow=.8, cut=4)
        for s in (-1, 1):
            brush(m, (s * (w(H) - .24), H - .02, 0), Z, (s * .02, -1, 0), 1.35 if (i + s) % 3 else .9, .30, L.ink, .02)
    for i in range(8):
        d = unit(corner(i, 1., 0))
        m.beam(corner(i, IN + .03, NECK - .3), corner(i, IN - .01, HEAD), .30, .15, L.stone, .0, 2, face=d, mat=WASH, tone=.12)
    rim(m, L, C, HEAD - .14, IN - .04, .16, .12)


def tent(m):
    """The steep roof: eight even slopes to one point."""
    r0, r1, y1 = IN + .24, .22, 12.5
    for i in range(8):
        a, b, c, d = corner(i, r0, HEAD - .02), corner(i + 1, r0, HEAD - .02), corner(i + 1, r1, y1), corner(i, r1, y1)
        S = lambda u, v, a=a, b=b, c=c, d=d: (a + np.multiply.outer(np.asarray(u, float), b - a)) * (1 - np.asarray(v, float))[..., None] + (d + np.multiply.outer(np.asarray(u, float), c - d)) * np.asarray(v, float)[..., None]
        n = np.cross(b - a, d - a)
        n = unit(n if n[1] > 0 else -n)
        slates(m, S, n, L.roof, L.ink, 11, 3, 80 + i, .38, .92, 1 if i % 2 else 0, 0)
        for u, v, l, w in ((.30, .97, 2.6, .30), (.72, .80, 1.9, .34), (.16, .52, 1.6, .30)) if i % 2 else ((.62, .95, 2.0, .30), (.86, .42, 1.3, .28)):
            p = S(np.array(u), np.array(v))
            brush(m, p, n, S(np.array(u), np.array(0.)) - p, l, w, L.ink, .055, first=1.)
        if i in (3, 6, 7):
            moss(m, S, n, MOSS, 90 + i, .95, .0, 8, 11, more=-.05)
        ridge(m, a + Y * .06, d + Y * .06, L.roof, L.edge, .15)
        k = .085
        e0, e1 = a + n * k, b + n * k
        m.stroke([e0 + (e1 - e0) * .03, (e0 + e1) / 2, e1 - (e1 - e0) * .03], unit(n + [n[0], 0, n[2]]), [.05, .10, .05], L.edge, None, .012, 4)
    ring = lambda r, y: [corner(i, r, y) for i in range(8)]
    loft(m, [ring(.30, y1 - .25), ring(.36, y1 - .18), ring(.36, y1 - .02), ring(.22, y1 + .08), ring(.05, TIP)], [.30, .42, .66, .62, .84], L.roof)
    bud(m, (0, TIP - .06, 0), .15, L.stone)


def entrance(m, f):
    """The gable over a door; f = -1 is the far one, turned round."""
    c, a, top, eave = DOOR * f, 1.80, 6.05, 3.30
    k = (top - eave) / a
    facade(m, L, Z, (0, 0, END), c - a, c + a, lambda x: top + .16 - np.abs(np.asarray(x, float) - c) * k, [(c, 1., 0)], [(c - 1.42, c + 1.42, UP, 4.15), (c - .5, c + .5, 4.3, 5.6)], (c,), seed=13 + f, size=(.38, .80), lo=.38, hi=.74, thick=.36)
    porch(m, L, c, END, 1.0, UP, 4.25, lo=.40, hi=.66)
    lancet(m, (c, 4.98, END + .01), Z, .20, .42, L.stone, L.light, 1.3, .12, .16, glow=.8, cut=4)
    for s in (-1, 1):
        x = c + s * a
        pier(m, (x, 0, END - .04), Z, .48, UP, [(3.35, .44)], L.stone, .06)
        brush(m, (x + .06, 3.28, END + .40), Z, (0, -1, 0), 1.02, .30, L.ink, .02)
        brush(m, (c + s * .14, top - .22, END + .02), Z, (s, -k, 0), 2.1, .34, L.ink, .02)
        pinnacle(m, (x, 3.66, END - .02), .40, 1.6, L.stone, L.roof, L.ink, L.edge)
    pitched(m, L, c, a, eave, top, 1.7, END - .30, 6, 4, 100 + f, .34, .84, 0, 2, .36, .10)
    ridge(m, (c, top + .02, 1.7), (c, top + .02, END - .3), L.roof, L.edge, .17)
    bud(m, (c, top + .28, END - .18), .16, L.stone)


def build():
    m = low('Burrow2', 53)
    with m.at((0, 0, 0), TURN):
        common(m)
        m.lamp((DOOR, 5.2, 5.5), 'a3b85c', 2.0)
        m.part = 'Roof'
        low_roofs(m)
        drum(m)
        tent(m)
        for f in (1, -1):
            with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
                entrance(m, f)
    m.finish(HERE / 'round.glb')


if __name__ == '__main__':
    build()
