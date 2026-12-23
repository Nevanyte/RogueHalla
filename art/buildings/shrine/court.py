"""Shrine, the first one: a straight court of piers on three sides, open in the middle and in front, half a sun over its back."""
from marble import *

BEAM, SLAB, TOP = 3.62, 4.02, 4.30


def beams(m, sides=(-1, 1)):
    """Marble beams from pier to pier, and one broad slab on them."""
    for s in sides:
        x0, x1 = sorted((s * 3.62, s * 4.42))
        box(m, (x0, BEAM, -2.4), (x1, SLAB, 1.42), L.stone, .0, '')
        x0, x1 = sorted((s * 3.36, s * 4.66))
        box(m, (x0, SLAB, -2.2), (x1, TOP, 1.66), L.stone, .14, '', .07)
        m.add([(x0 + .30, TOP + .006, -2.2), (x1 - .30, TOP + .006, -2.2), (x1 - .30, TOP + .006, 1.36), (x0 + .30, TOP + .006, 1.36)], [(0, 2, 1), (0, 3, 2)], ramp(TEAL, [.62] * 4), WASH)
        m.add([(x0 + .37, TOP + .010, -2.2), (x1 - .37, TOP + .010, -2.2), (x1 - .37, TOP + .010, 1.29), (x0 + .37, TOP + .010, 1.29)], [(0, 2, 1), (0, 3, 2)], ramp(L.stone, [.84] * 4), WASH)
        for z in (1.42,):
            strip(m, [(x0 + .30, BEAM + .10, z + .012), (x1 - .30, BEAM + .10, z + .012)], [(x0 + .30, BEAM + .22, z + .012), (x1 - .30, BEAM + .22, z + .012)], Z, ramp(TEAL, .5), ramp(TEAL, .6))
        diamond(m, (s * 4.02, SLAB - .02, 1.60), .13, .20, .07)
        for z in (-1.2, 0., 1.2):
            diamond(m, (s * 4.60, SLAB - .02, z), .13, .20, .07, basis(X * s))
        crown(m, s * 4.01, TOP, 1.0, 1.15)
    box(m, (-4.42, BEAM, -3.40), (4.42, SLAB, -2.62), L.stone, .0, '')
    box(m, (-4.66, SLAB, -3.66), (4.66, TOP, -2.36), L.stone, .14, '', .07)
    strip(m, [(-3.5, BEAM + .10, -2.605), (3.5, BEAM + .10, -2.605)], [(-3.5, BEAM + .22, -2.605), (3.5, BEAM + .22, -2.605)], Z, ramp(TEAL, .5), ramp(TEAL, .6))
    for x in np.arange(-3, 3.1, 1.):
        diamond(m, (x, SLAB - .02, -2.40), .13, .20, .07)
    for s in (-1, 1):
        crown(m, s * 4.01, TOP, -3.0, 1.15)


def sun(m):
    """Half a sun of gilded bronze on a marble block."""
    y, z = TOP + .86, -3.0
    box(m, (-2.20, TOP - .02, z - .52), (2.20, TOP + .52, z + .52), L.stone, .04, '', .06)
    box(m, (-2.40, TOP + .52, z - .64), (2.40, y - .06, z + .64), L.stone, .14, '', .07)
    strip(m, [(-1.9, TOP + .16, z + .535), (1.9, TOP + .16, z + .535)], [(-1.9, TOP + .30, z + .535), (1.9, TOP + .30, z + .535)], Z, ramp(TEAL, .5), ramp(TEAL, .6))
    for x in (-1.2, 0, 1.2):
        diamond(m, (x, TOP + .23, z + .56), .10, .16, .05)
    a = np.linspace(0, np.pi, 19)
    for R, w, d, t in ((1.42, .17, .14, .10), (1.02, .05, .06, .0)):
        q = lambda r, dz: np.column_stack((np.cos(a) * r, y - .06 + np.sin(a) * r, np.full(len(a), z + dz)))
        for A, B, n, k in ((q(R - w, d), q(R, d), Z, .72), (q(R, d), q(R, -d), None, .60), (q(R - w, -d), q(R - w, d), None, .40), (q(R, -d), q(R - w, -d), -Z, .5)):
            for i in range(len(a) - 1):
                mid = np.array([np.cos((a[i] + a[i + 1]) / 2), np.sin((a[i] + a[i + 1]) / 2), 0])
                nn = n if n is not None else mid * (1 if A is not None and k == .60 else -1)
                strip(m, A[i:i + 2], B[i:i + 2], nn, ramp(GOLD, k - .10 + t), ramp(GOLD, k + .12 + t))
    for i, b in enumerate(np.linspace(0, 180, 9)[1:-1]):
        big = i % 2
        d = np.array([np.cos(np.radians(b)), np.sin(np.radians(b)), 0])
        h = .44 if i == 3 else .34 if big else .22
        diamond(m, np.array([0, y - .06, z]) + d * (1.46 + h), .15 if big else .11, h, .08, rot('z', b - 90))
    diamond(m, (0, y + .42, z), .15, .40, .08)


def build():
    m = low('Shrine', 91)
    m.part = 'Roof'
    for s in (-1, 1):
        pier(m, s * 2.02, FRONT, 5.05, .37, .64)
        pier(m, s * 4.0, FRONT, 3.70)
        for z in (1.0, -1.0):
            pier(m, s * 4.0, z, BEAM + .02, .33, .50, None)
        pier(m, s * 4.0, -3.0, BEAM + .02, .33, .50, None)
        pier(m, s * 2.0, -3.0, BEAM + .02, .33, .50, None)
    pier(m, 0, -3.0, BEAM + .02, .33, .50, None)
    beams(m)
    sun(m)
    m.finish(HERE / 'court.glb')


if __name__ == '__main__':
    build()
