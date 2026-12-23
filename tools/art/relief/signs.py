"""The twelve signs of docs/LORE.md, section 4, on a grid 4 wide and 6 tall, y up, the temple's way up."""
from math import cos, pi, sin

import numpy as np

import sculpt as S

NAMES = 'Sill Cup Hand Name Step Noon Turn Scale Witness Link Gate Due'.split()
STROKES = dict(zip(NAMES, [
    [(0, 0, 4, 0), (0, 6, 3, 2)],
    [(0, 6, 1, 0), (1, 0, 3, 0), (3, 0, 4, 3)],
    [(0, 4, 2, 0), (2, 0, 4, 4), (1, 6, 3, 6)],
    [(0, 0, 0, 6), (2, 6, 4, 6), (2, 3, 4, 3)],
    [(0, 0, 2, 2), (2, 2, 4, 0), (0, 4, 2, 6), (2, 6, 4, 4)],
    [(0, 0, 4, 0), (1, 4, 3, 4), (3, 4, 3, 6), (3, 6, 1, 6), (1, 6, 1, 4)],
    [(0, 6, 4, 6), (1, 4, 4, 4), (2, 2, 4, 2), (3, 0, 4, 0)],
    [(0, 2, 4, 6), (1, 0, 2, 2), (2, 2, 3, 0)],
    [(0, 2, 0, 6), (4, 2, 4, 6), (2, 0, 2, 3)],
    [(0, 0, 4, 0), (4, 0, 4, 3), (4, 3, 0, 3), (0, 3, 0, 0), (2, 3, 2, 6)],
    [(1, 0, 0, 2), (0, 2, 1, 4), (3, 0, 4, 2), (4, 2, 3, 4), (0, 6, 4, 6)],
    [(0, 0, 4, 0), (4, 0, 4, 3), (4, 3, 2, 6), (2, 6, 0, 3), (0, 3, 0, 0)]]))

VIOLET, CREST, EDGE = '7048e0', '8f6cff', '4a31a0'


def lines(name, church, at, right, up, height):
    """Centre lines of a sign in space. The church's is the temple's turned half round: (x, y) becomes (4-x, 6-y)."""
    at, right, up = (np.asarray(v, float) for v in (at, right, up))
    out = []
    for a, b, c, d in STROKES[name]:
        if church:
            a, b, c, d = 4 - a, 6 - b, 4 - c, 6 - d
        out.append(tuple(at + right * (x - 2) * height / 6 + up * (y - 3) * height / 6 for x, y in ((a, b), (c, d))))
    return out


def glow(strength):
    """Vertex tag for the steady light of Stone.shader. Strength 0 is painted stone, 1 shows the paint as pure light."""
    return 0, .51 + .25 * strength


def cut(strokes, normal, width, y, strength=1., halo=.09, stone='15131d'):
    """Violet strokes sunk in dark stone: a bright bed, dimmer sides and a soft edge of light on the stone."""
    n = np.asarray(normal, float)
    for i, (a, b) in enumerate(strokes):
        along = S.unit(b - a)
        side = np.cross(n, along)
        w = width / 2
        rise = n * (y + .0004 * i)
        # The light on the stone, below the cut.
        e = w + halo
        p = [a - along * w + rise, b + along * w + rise] + \
            [q + side * s * o + rise for s, o in ((1, e), (-1, e)) for q in (a, b)] + [a - along * e + rise, b + along * e + rise]
        fall = [glow(.34 * strength)] * 2 + [glow(0)] * 6
        S.mesh(p, [(0, 1, 3), (0, 3, 2), (1, 0, 4), (1, 4, 5), (0, 2, 6), (0, 6, 4), (1, 7, 3), (1, 5, 7)], [EDGE] * 2 + [stone] * 6, fall)
        # The cut itself: a chisel line, pointed at both ends.
        rise = n * (y + .004)
        p = [a - along * w + rise, a + side * w + rise, b + side * w + rise, b + along * w + rise, b - side * w + rise,
             a - side * w + rise, a + rise, b + rise]
        fall = [glow(k * strength) for k in (.62, .62, .62, .62, .62, .62, 1, 1)]
        S.mesh(p, [(0, 6, 1), (1, 6, 7), (1, 7, 2), (2, 7, 3), (3, 7, 4), (4, 7, 6), (4, 6, 5), (5, 6, 0)], [VIOLET] * 6 + [CREST] * 2, fall)


def raise_gold(strokes, normal, width, y, rise=.03, edge='7a4a1c', gold='d8922c ffcf62 fff0b0'):
    """Gold strokes standing out of pale stone: a dark foot, then a ridge that takes the sun."""
    n = np.asarray(normal, float)
    for i, (a, b) in enumerate(strokes):
        along = S.unit(b - a)
        side = np.cross(n, along)
        for w, low, high, ink in ((width / 2 + .028, y + .0003 * i, y + .0003 * i, edge), (width / 2, y + .002, y + rise, None)):
            p = [a - along * w + n * low, a + side * w + n * low, b + side * w + n * low, b + along * w + n * low,
                 b - side * w + n * low, a - side * w + n * low, a + n * high, b + n * high]
            c = ink if ink else [S.ramp(gold, .3)] * 6 + [S.ramp(gold, 1)] * 2
            S.mesh(p, [(0, 6, 1), (1, 6, 7), (1, 7, 2), (2, 7, 3), (3, 7, 4), (4, 7, 6), (4, 6, 5), (5, 6, 0)], c)


FLOOR = dict(right=(1, 0, 0), up=(0, 0, -1))
RADIUS, RING_SIGN = 2.7, .66


def ring(church, centre):
    """Name and centre lines of the twelve ring signs. The temple's half lies on the door side of its centre, first hour
    on the left as you walk in; the church's is the same half turned round its own centre."""
    out = []
    for i, name in enumerate(NAMES):
        a = pi - (i + .5) * pi / 12
        way = np.array([cos(a), 0, sin(a)]) * (-1 if church else 1)
        # Every head points at the centre in the temple, away from it in the church.
        up = np.array([-cos(a), 0, -sin(a)])
        right = np.array([sin(a), 0, -cos(a)])
        out.append((name, lines(name, church, np.array([centre[0], 0, centre[1]]) + way * RADIUS, right, up, RING_SIGN)))
    return out
