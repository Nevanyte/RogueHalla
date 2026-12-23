"""Shrine, the sister of the first: the same straight court, one side of it free piers, one of them broken long ago, flowers in front."""
from court import BEAM, HERE, TOP, beams
from marble import *


def broken(m, x, z, top=1.90, r=.35):
    """A pier that has lost its head: the stepped foot, a ragged stump, its pieces beside it, flowers in the break."""
    y = UPPER + .06
    box(m, (x - .46, y, z - .46), (x + .46, y + .16, z + .46), L.stone, .12, 'd', .05)
    turned(m, x, z, [(r + .07, y + .15, .42), (r + .07, y + .25, .80), (r + .02, y + .28, .62)], GOLD, top=False)
    a, b, c = ring(x, z, r + .02, y + .26), ring(x, z, r, y + .34), ring(x, z, r - .01, top)
    c[:, 1] += np.array([.10, .16, .04, -.10, -.16, -.06, .02, .13])
    d = c * [1, 0, 1] + [0, top - .10, 0] + (np.array([x, 0, z]) - c * [1, 0, 1]) * .55
    loft(m, [a, b, c, d], [.46, .54, .66, .40], L.stone, 24)
    n = 16
    p = np.column_stack((x + m.r.normal(size=n) * .12, top - .04 + .10 * m.r.rand(n), z + m.r.normal(size=n) * .12))
    m.dabs(p, unit(m.r.normal(size=(n, 3)) * .35 + Y + .3 * Z), .28, ramp('1f3a1c 3f6b2c 6f9a42 a9c46c', m.r.uniform(.2, .8, n)), tilt=.3, lift=.0)
    m.dabs(p[::4] + Y * .09, unit(Y + .5 * Z)[None].repeat(4, 0), .14, ramp('f0dcb0 fff6e4', m.r.rand(4)), tilt=.2, lift=.02)


def rays(m):
    """The sun as it comes up: a small half disc and long gilded rays on a marble block."""
    y, z = TOP + .86, -3.0
    box(m, (-1.70, TOP - .02, z - .52), (1.70, TOP + .52, z + .52), L.stone, .04, '', .06)
    box(m, (-1.90, TOP + .52, z - .64), (1.90, y - .06, z + .64), L.stone, .14, '', .07)
    strip(m, [(-1.4, TOP + .16, z + .535), (1.4, TOP + .16, z + .535)], [(-1.4, TOP + .30, z + .535), (1.4, TOP + .30, z + .535)], Z, ramp(TEAL, .5), ramp(TEAL, .6))
    for x in (-.8, .8):
        diamond(m, (x, TOP + .23, z + .56), .10, .16, .05)
    a = np.linspace(0, np.pi, 11)
    arc = lambda r, dz: np.column_stack((np.cos(a) * r, y - .06 + np.sin(a) * r, np.full(len(a), z + dz)))
    for f, dz in ((1, .13), (-1, -.13)):                    # a disc that swells a little toward the middle
        v = np.vstack(([[0, y - .06, z + dz * 1.5]], arc(.46, dz)))
        t = [(0, 1 + i, 2 + i) if f > 0 else (0, 2 + i, 1 + i) for i in range(len(a) - 1)]
        m.add(v, t, ramp(GOLD, np.r_[.86, np.full(len(a), .66)]), WASH, glow=.2)
    A, B = arc(.46, .13), arc(.46, -.13)
    for i in range(len(a) - 1):
        strip(m, A[i:i + 2], B[i:i + 2], A[i] + A[i + 1] - 2 * np.array([0, y - .06, z]), ramp(GOLD, .74), ramp(GOLD, .60))
    for i, b in enumerate(np.linspace(12, 168, 9)):
        d = np.array([np.cos(np.radians(b)), np.sin(np.radians(b)), 0])
        h = (.40, .62, .46, .72, .84, .72, .46, .62, .40)[i]
        diamond(m, np.array([0, y - .06, z]) + d * (.40 + h), .115 if i % 2 == 0 else .14, h, .07, rot('z', b - 90))


def build():
    m = low('Shrine2', 95)
    broken(m, 4.0, FRONT)
    for x, s in ((3.10, .20), (3.42, .15), (3.22, .12)):    # what fell from it, on the low wall behind the gate
        m.chunk((x, UPPER + .08 + s * .5, 2.0 + (x - 3.2) * .6), (s * 1.6, s, s * 1.3), L.stone, .04, .02, rot('y', x * 300), 'd', tone=.10)
    for s in (-1, 1):
        garden(m, *sorted((s * 2.56, s * 3.44)), FRONT, UPPER + .06)
    m.part = 'Roof'
    for s in (-1, 1):
        pier(m, s * 2.02, FRONT, 4.10, .37, .62)
        pier(m, s * 4.0, -3.0, BEAM + .02, .33, .50, None)
        pier(m, s * 2.0, -3.0, BEAM + .02, .33, .50, None)
    for z in (1.0, -1.0):
        pier(m, -4.0, z, BEAM + .02, .33, .50, None)
    pier(m, -4.0, FRONT, 4.70)
    pier(m, 4.0, -1.0, 3.95)
    pier(m, 4.0, 1.0, 3.95)
    pier(m, 0, -3.0, BEAM + .02, .33, .50, None)
    beams(m, (-1,))
    rays(m)
    m.finish(HERE / 'garden.glb')


if __name__ == '__main__':
    build()
