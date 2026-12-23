"""Shrine, the second one: a marble gallery with a round opening, a ribbed dome at its back, two garden beds in front."""
from marble import *

UNDER, TOP = 3.66, 4.26
R, MID = 2.92, .32                                          # the round opening
OX, OZ, END = 4.66, -3.70, 1.62                             # outer edge of the gallery and where it stops in front


def path(r):
    """The inner edge, from the right front round the back to the left front, r away from the middle."""
    a = np.linspace(0, np.pi, 23)
    return np.vstack(([(r, END), (r, (END + MID) / 2)], np.column_stack((np.cos(a) * r, MID - np.sin(a) * r)), [(-r, (END + MID) / 2), (-r, END)]))


def gallery(m):
    i = path(R)
    k = len(i)
    o = np.empty_like(i)
    for j, (x, z) in enumerate(i):
        if z >= MID - 1e-6:
            o[j] = np.sign(x) * OX, z
        else:
            d = np.array([x, z - MID])
            t = min(OX / max(abs(d[0]), 1e-6), (OZ - MID) / d[1])
            o[j] = d * t + [0, MID]
    for corner in ((OX, OZ), (-OX, OZ)):                    # keep the corners square
        o[np.argmin(((o - corner) ** 2).sum(1))] = corner
    at = lambda q, y: np.column_stack((q[:, 0], np.full(k, y), q[:, 1]))
    inn = lambda t: i + (o - i) * t[..., None] if np.ndim(t) else i + (o - i) * t
    r = np.random.RandomState(4)
    off = lambda d: i + unit(o - i) * d                     # this far behind the inner edge
    tone = np.repeat(r.uniform(-.05, .05, k // 2 + 1), 2)[:k]
    for j in range(k - 1):
        s = slice(j, j + 2)
        t = tone[j]
        n = np.array([-(i[j] + i[j + 1])[0], 0, 2 * MID - (i[j] + i[j + 1])[1]]) if 1 < j < k - 3 else X * -np.sign(i[j][0])
        b = .07
        strip(m, at(off(b), TOP)[s], at(o - unit(o - i) * b, TOP)[s], Y, ramp(L.stone, .84 + t), ramp(L.stone, .88 + t))
        strip(m, at(i, TOP - b)[s], at(off(b), TOP)[s], Y + n * .3, ramp(L.stone, .92), ramp(L.stone, .92))
        for y0, y1, c, t0, t1, d in ((UNDER, UNDER + .16, L.stone, .42, .50, .10), (UNDER + .16, UNDER + .21, GOLD, .55, .75, .04), (UNDER + .21, UNDER + .33, TEAL, .46, .58, .07), (UNDER + .33, TOP - b, L.stone, .60, .74, .0)):
            strip(m, at(off(d), y0)[s], at(off(d), y1)[s], n, ramp(c, t0), ramp(c, t1))
        e = np.array([0, 0, -1.]) if o[j][1] < OZ + .01 and o[j + 1][1] < OZ + .01 else X * np.sign(i[j][0] + i[j + 1][0])
        strip(m, at(o, UNDER)[s], at(o, TOP - b)[s], e, ramp(L.stone, .44), ramp(L.stone, .66))
        strip(m, at(o, TOP - b)[s], at(o - unit(o - i) * b, TOP)[s], Y + e * .3, ramp(L.stone, .92), ramp(L.stone, .92))
        for d0, d1, c, l in ((.26, .30, GOLD, .60), (.32, .43, TEAL, .60), (.45, .49, GOLD, .60)):
            strip(m, at(off(d0), TOP + .008)[s], at(off(d1), TOP + .008)[s], Y, ramp(c, l), ramp(c, l))
    for s in (-1, 1):                                       # the two ends that look to the front
        x0, x1 = sorted((s * R, s * OX))
        strip(m, [(x0, UNDER, END), (x1, UNDER, END)], [(x0, TOP - .07, END), (x1, TOP - .07, END)], Z, ramp(L.stone, .42), ramp(L.stone, .66))
        strip(m, [(x0 + .1, UNDER + .16, END + .01), (x1 - .1, UNDER + .16, END + .01)], [(x0 + .1, UNDER + .30, END + .01), (x1 - .1, UNDER + .30, END + .01)], Z, ramp(TEAL, .48), ramp(TEAL, .6))
        strip(m, [(x0, TOP - .07, END), (x1, TOP - .07, END)], [(x0, TOP, END - .06), (x1, TOP, END - .06)], Z + Y, ramp(L.stone, .92), ramp(L.stone, .92))
        for x in (3.3, 4.2):
            diamond(m, (s * x, UNDER + .24, END + .03), .11, .18, .06)
        crown(m, s * 4.0, TOP, 1.0, 1.15)
        crown(m, s * 4.0, TOP, -3.0, 1.35)
    tube(m, at(path(R + .03), TOP - .02), .05)
    for j in range(4, k - 4, 3):                            # gold points along the round edge
        c = at(i, UNDER + .02)[j]
        d = unit(np.array([0, 0, MID]) * [1, 0, 1] - c * [1, 0, 1])
        diamond(m, c + d * .02, .10, .20, .06, basis(d))


def garden(m, x0, x1, z, y):
    """A marble trough with low green leaves and white flowers."""
    box(m, (x0, y - .02, z - .36), (x1, y + .26, z + .36), L.stone, .10, 'd', .05)
    box(m, (x0 + .10, y + .22, z - .26), (x1 - .10, y + .30, z + .26), '241a10 3a2c1a 57452a', .0, 'd')
    n = 46
    p = np.column_stack((m.r.uniform(x0 + .08, x1 - .08, n), y + .34 + .16 * m.r.rand(n), z + m.r.uniform(-.28, .28, n)))
    m.dabs(p, unit(m.r.normal(size=(n, 3)) * .35 + Y + .3 * Z), .34, ramp('1f3a1c 3f6b2c 6f9a42 a9c46c', m.r.uniform(.2, .8, n)), tilt=.3, lift=.0)
    q = p[::4] + Y * .10
    m.dabs(q, unit(Y + .5 * Z)[None].repeat(len(q), 0), .15, ramp('f0dcb0 fff6e4', m.r.rand(len(q))), tilt=.2, lift=.02)


def build():
    m = low('Shrine2', 93)
    for s in (-1, 1):
        garden(m, *sorted((s * 2.56, s * 3.44)), FRONT, UPPER + .06)
    m.part = 'Roof'
    for s in (-1, 1):
        pier(m, s * 2.02, FRONT, 4.50, .37, .62)
        pier(m, s * 4.0, FRONT, 3.30)
        for z in (1.0, -1.0):
            pier(m, s * 4.0, z, UNDER + .02, .33, .50, None)
        pier(m, s * 4.0, -3.0, UNDER + .02, .33, .50, None)
        pier(m, s * 2.0, -3.0, UNDER + .02, .33, .50, None)
    pier(m, 0, -3.0, UNDER + .02, .33, .50, None)
    gallery(m)
    c = -3.05
    box(m, (-1.62, TOP - .02, c - 1.10), (1.62, TOP + .42, c + .74), L.stone, .02, '', .07)
    box(m, (-1.78, TOP + .42, c - 1.24), (1.78, TOP + .68, c + .90), L.stone, .14, '', .07)
    for x in (-1.2, -.4, .4, 1.2):
        diamond(m, (x, TOP + .38, c + .80), .11, .17, .05)
    dome(m, (0, TOP + .68, c - .15), .98, 1.15)
    m.finish(HERE / 'round.glb')


if __name__ == '__main__':
    build()
