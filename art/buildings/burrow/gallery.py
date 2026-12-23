"""Burrow, the second one: on the sunken stone a house of cypress posts and packed clay, under a steep roof with a wide low skirt all round."""
from swamp import *

HX, HZ = 2.42, 2.20                                         # half the upper room, to the outside of its walls
OUT, CUT = 4.74, 7.40                                       # eaves: along the sides and across the corners
EAVE, NECK = 2.66, 3.86                                     # the skirt: its eave and where it meets the room
HEAD, RIDGE, HALF = 5.50, 8.55, 1.05                        # top of the room's walls, the ridge, half its length


def skirt(m):
    """Eight low slopes. In front of each door the roof is lifted a little."""
    q = CUT - OUT
    for s in (-1, 1):
        plane(m, (s * OUT, EAVE, q), (s * OUT, EAVE, -q), (s * HX, NECK, -HZ), (s * HX, NECK, HZ), 5, 9, 40 + s, 0, .22, .44, .74, more=-.06)
        for f in (1, -1):
            plane(m, (s * OUT, EAVE, f * q), (s * q, EAVE, f * OUT), (s * HX, NECK, f * HZ), (s * HX, NECK, f * HZ), 5, 6, 50 + 3 * s + f, 0, .3, .44, .74, more=.0, gone=0)
            for a in ((s * OUT, EAVE + .06, f * q), (s * q, EAVE + .06, f * OUT)):
                m.beam(a, (s * HX, NECK + .06, f * HZ), .15, .10, L.roof, .0, 2, face=Y, tone=.22)
    for f in (1, -1):
        with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
            c, w = DOOR * f, 1.62
            up = lambda z: EAVE + (NECK - EAVE) * (OUT - z) / (OUT - HZ)
            for a, b, n in ((-q, c - w, 3), (c + w, q, 1)):
                if b - a > .2:
                    plane(m, (a, EAVE, OUT), (b, EAVE, OUT), (b, NECK, HZ), (max(a, -HX), NECK, HZ), 5, n, 60 + f + n, 0, .3, .44, .74, nu=8, more=-.05, gone=0)
            y0, y1 = 3.36, NECK + .12                       # the lifted piece
            plane(m, (c - w - .12, y0, OUT + .06), (c + w + .12, y0, OUT + .06), (c + w + .12, y1, HZ), (c - w - .12, y1, HZ), 5, 7, 70 + f, 0, .3, .48, .78, low=.7, more=-.16)
            box(m, (c - w - .06, y0 - .22, 4.50), (c + w + .06, y0 - .02, 4.68), L.oak, .22, '')
            for s in (-1, 1):                               # its cheeks, and the posts that carry it
                x = c + s * w
                m.add([(x, EAVE, OUT - .1), (x, y0, OUT - .1), (x, y1, HZ), (x, NECK, HZ)], [(0, 1, 2), (0, 2, 3)] if s < 0 else [(0, 2, 1), (0, 3, 2)], ramp(CLAY, [.30, .42, .42, .30]), WASH)
                m.tube([(c + s * 1.44, UP + .04, 4.20), (c + s * 1.44, y0 - .1, 4.44)], .15, L.oak, 8, 2, wob=.02, cap=False, tone=.14)
            box(m, (c - w, UP, 4.24), (c + w, UP + .26, 4.50), L.oak, .10, '')
            m.add([(c - w, UP + .2, 4.30), (c + w, UP + .2, 4.30), (c + w, y0, 4.30), (c - w, y0, 4.30)], [(0, 1, 2), (0, 2, 3)], ramp(L.oak, [.02, .02, .06, .06]), WASH)


def room(m):
    """The upper room: posts, clay between them, one wide shuttered light on every side."""
    for n, w, d in ((Z, HX, HZ), (-Z, HX, HZ), (X, HZ, HX), (-X, HZ, HX)):
        with m.at((0, 0, 0), basis(n)):
            u, v = np.meshgrid(np.linspace(-w, w, 13), np.linspace(NECK - .25, HEAD, 4))
            q = np.column_stack((u.ravel(), v.ravel(), np.full(u.size, d - .06)))
            i = (np.arange(3)[:, None] * 13 + np.arange(12)).ravel()
            m.add(q, np.vstack((np.column_stack((i, i + 1, i + 14)), np.column_stack((i, i + 14, i + 13)))),
                  ramp(CLAY, .50 + .20 * (q[:, 1] - NECK) + .34 * (noise(q @ basis(n).T, 5, .9, 2) - .5)), WASH, crease=180)
            k = 4
            for j in range(k):                              # upright posts
                x = -w + .12 + (2 * w - .24) * j / (k - 1)
                box(m, (x - .11, NECK - .2, d - .10), (x + .11, HEAD, d + .05), L.oak, .14, 'd', .03)
            box(m, (-w - .06, HEAD - .20, d - .10), (w + .06, HEAD - .02, d + .09), L.oak, .20, '', .03)
            a = (2 * w - .24) / (k - 1)
            for x in (0.,):
                m.add([(x - .56, 4.44, d - .04), (x + .56, 4.44, d - .04), (x + .56, 5.02, d - .04), (x - .56, 5.02, d - .04)], [(0, 1, 2), (0, 2, 3)], ramp(L.light, [.50, .55, .80, .75]), WASH, glow=.8)
                for y in (4.37, 5.02):
                    box(m, (x - .62, y, d - .06), (x + .62, y + .07, d + .06), L.oak, .22, '')
                for e in (-.19, .19):
                    m.beam((x + e, 4.44, d - .02), (x + e, 5.02, d - .02), .05, .04, L.oak, .0, 2)


def crown(m):
    """The steep roof over the room."""
    x, z = HX + .30, HZ + .30
    y = HEAD - .14
    a, b, c, d = (-x, y, z), (x, y, z), (x, y, -z), (-x, y, -z)
    r, s = (0, RIDGE, HALF), (0, RIDGE, -HALF)
    plane(m, a, b, r, r, 9, 9, 80, 0, .42, .46, .84, more=-.10)
    plane(m, c, d, s, s, 9, 9, 81, 0, .42, .46, .84, more=-.10)
    plane(m, b, c, s, r, 9, 9, 82, 0, .18, .44, .84, more=-.06)
    plane(m, d, a, r, s, 9, 9, 83, 0, .18, .44, .84, more=-.14)
    for p, q in ((a, r), (b, r), (c, s), (d, s), (r, s)):
        m.beam(np.array(p) + Y * .07, np.array(q) + Y * .07, .20, .12, L.roof, .0, 2, face=Y, tone=.26)
    for p, q, n in ((b, r, (y - RIDGE, 0, 0)), (d, s, (RIDGE - y, 0, 0)), (a, r, (0, 0, 1)), (c, s, (0, 0, -1))):       # ink in the shade beside the hips
        p, q = np.array(p), np.array(q)
        n = unit(np.array([np.sign(p[0]) * (RIDGE - y), x, 0.]) if not n[2] else np.array([0., z - HALF, n[2] * (RIDGE - y)]))
        t = np.cross(n, q - p)
        t = unit(t) * np.sign(t @ (np.array([p[0], 0, 0]) if n[2] else np.array([0, 0, p[2]]))) * -.17
        ink(m, [p + t * 1.6 + (q - p) * .06, p + t + (q - p) * .4, p + t + (q - p) * .82], n, [.04, .20, .12, .02], L.ink, .075, 6)


def chimney(m):
    """Clay packed on a frame of sticks, thick below and narrow above."""
    c = np.array([-1.18, 0, -.55])
    loft(m, [oblong(c, .52, .46, 5.6, .14), oblong(c, .44, .39, 7.0, .13), oblong(c, .36, .32, 8.3, .12), oblong(c, .43, .39, 8.36, .12), oblong(c, .43, .39, 8.52, .12), oblong(c, .27, .23, 8.54, .08), oblong(c, .25, .21, 8.2, .08)],
         [.40, .58, .66, .60, .84, .20, .0], CLAY, 60, top=True)
    for y in (6.9, 7.7):
        w = .44 - (y - 7.0) * .06
        m.tube([c + [w, y, w * .9], c + [-w, y, w * .9], c + [-w, y, -w * .9], c + [w, y, -w * .9], c + [w, y, w * .9]], .03, L.oak, 4, 9, cap=False)


def build():
    m = low('Burrow2', 63)
    with m.at((0, 0, 0), TURN):
        common(m)
        m.lamp((DOOR, 4.6, 3.6), 'c8c67c', 1.8)
        m.part = 'Roof'
        skirt(m)
        room(m)
        crown(m)
        chimney(m)
        q = CUT - OUT
        for i, (a, b, o) in enumerate((((-q, EAVE, OUT), (-1.3, EAVE, OUT), Z), ((2.2, EAVE, OUT), (OUT, EAVE, q), (1, 0, 1)), ((OUT, EAVE, q), (OUT, EAVE, -q), X), ((-OUT, EAVE, q), (-OUT, EAVE, -q), -X), ((-OUT, EAVE, q), (-q, EAVE, OUT), (-1, 0, 1)))):
            beard(m, a, b, o, 10, .40, i)
    m.finish(HERE / 'gallery.glb')


if __name__ == '__main__':
    build()
