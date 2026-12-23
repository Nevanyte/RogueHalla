"""Burrow: a tall narrow chapel that has gone into the ground up to its arches. Low mossy roofs lean on it from both sides."""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

from bits import lantern
from clay import WASH, Model, Plan, X, Y, Z, ramp, rot, unit
from gothic import (UP, Look, arch, arch_y, bank, base, box, brush, bud, courses, cuts, doors, facade, lancet, loft, moss, oblong, pier, pinnacle, pitched,
                    porch, posts, ridge, slates, strip, sunk, wall, wedges)
from palette import PLAGUE as P

L = Look(stone='171b17 30362d 565d4b 848a70 b9bc9b', roof='0b1010 1b2422 303c39 4f5e57 788779', oak='0d0d09 1c1b12 322f1f 4d4830 716a49',
         iron='0b0d0d 191d1d 2c3332 4e5856', light='10200f 35551f 8fac45 e2e9a0', ink='060a0a', edge='aeb896')
MOSS = '1a210c 36421a 5f6c2a 8f9a44 c2c672'
FLOOR, JOINT = '4b5148 62685a 7e8472', '1c221d'
TURN = rot('y', -90)                                        # the plan has its doors at the sides; here they are front and back
DOOR = .5

WEST, EAST = -1.5, 2.5                                      # side walls of the chapel
EAVE, TOP = 5.95, 10.0
LOW, FALL = 2.46, .95                                       # the low roofs: their eaves and how fast they rise
OUT, CUT = 4.68, 7.30                                       # eaves: along the sides (x) and across the corners (x + z)
END = 4.34                                                  # faces of the two gables

side = lambda x: LOW + FALL * (OUT - abs(x))
slant = lambda x, z: LOW + FALL * (CUT - abs(x) - abs(z)) / np.sqrt(2)


def plane(m, a, b, c, d, rows, cols, seed, strokes=3, heavy=.44, lo=.32, hi=.78, low=1., high=.55, more=0., nu=16, nv=9, gone=1):
    """A flat roof slope with its eave from a to b and its upper edge from d to c, with moss on it."""
    a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d))
    S = lambda u, v: (a + np.multiply.outer(np.asarray(u, float), b - a)) * (1 - np.asarray(v, float))[..., None] + (d + np.multiply.outer(np.asarray(u, float), c - d)) * np.asarray(v, float)[..., None]
    n = np.cross(b - a, d - a)
    n = unit(n if n[1] > 0 else -n)
    slates(m, S, n, L.roof, L.ink, rows, cols, seed, lo, hi, gone, strokes, heavy, eave=False)
    moss(m, S, n, MOSS, seed + 3, low, high, nu, nv, more=more)
    return S, n


def low_roofs(m):
    """Three slopes on each side of the chapel, folded round the corners."""
    r2 = np.sqrt(2)
    for s, wall_x, cols in ((-1, WEST, 11), (1, EAST, 11)):
        x = abs(wall_x)
        z = CUT - r2 * (OUT - x) - x                        # where the folds meet the chapel
        h = side(x)
        plane(m, (s * OUT, LOW, 2.62), (s * OUT, LOW, -2.62), (wall_x, h, -z), (wall_x, h, z), 7 if s < 0 else 5, cols, 40 + s, 4)
        for f in (1, -1):
            e = 4.06
            plane(m, (s * OUT, LOW, f * 2.62), (s * (CUT - 4.40), LOW, f * 4.40), (wall_x, slant(x, e), f * e), (wall_x, h, f * z), 6 if s < 0 else 4, 7, 50 + 3 * s + f, 0, nu=12, nv=8)
            ridge(m, (s * OUT, LOW + .05, f * 2.62), (wall_x, h + .06, f * z), L.roof, L.edge, .17)


def clerestory(m, s, x):
    """The upper wall of the chapel over the low roof."""
    h = side(abs(x)) - .3
    y1 = EAVE - .1
    n = X * s
    hole = lambda u, v: np.ones(np.shape(u), bool)
    q = [(x, 0, -END + .2), (x, 0, END - .2)]
    strip(m, [p + Y * h for p in np.array(q)], [p + Y * y1 for p in np.array(q)], n, ramp(L.stone, .20), ramp(L.stone, .42))
    if s > 0:
        lights = (-2.5, 0., 2.5)
        courses(m, n, (x, 0, 0), -END + .3, END - .3, h, y1, lambda u, v: np.all([np.abs(np.asarray(u) - c) > .34 for c in lights], 0), L.stone, lambda u, v: .44, .36, .8, seed=5)
        for z in lights:
            lancet(m, (x, 5.18, z), n, .16, .42, L.stone, L.light, 1.3, .09, .10, glow=.8, cut=3)


def great_window(m, c, z):
    """One tall window: two pointed lights and a plain pointed eye under a single arch."""
    a, h = .82, 1.10
    y = 5.90
    lancet(m, (c, y, z), Z, a, h, L.stone, L.light, 1.25, .13, .17, bar=False, glow=.8, cut=6)
    with m.at((c, y, z)):
        for s in (-1, 1):
            A, B = arch(.31, h, 1.3, 5), arch(.31, h, 1.3, 5, .085)
            to = lambda p, d: np.column_stack((p[:, 0] + s * .40, p[:, 1], np.full(len(p), d)))
            strip(m, to(A, .10), to(B, .10), Z, ramp(L.stone, .40), ramp(L.stone, .52), crease=20)
            strip(m, to(A, .10), to(A, .015), -Z * .0 + np.column_stack((-(A[:, 0]), 0 * A[:, 0], .2 + 0 * A[:, 0]))[:-1], ramp(L.stone, .10), ramp(L.stone, .02), crease=20)
            for k in (-.42, -.85):                          # flat iron bars in the lights
                box(m, (s * .40 - .31, k, .02), (s * .40 + .31, k + .045, .06), L.iron, .10, '')
        E = np.array([(0, .62), (.17, .86), (0, 1.22), (-.17, .86)])
        G = (E - [0, .90]) * 1.42 + [0, .90]
        for i in range(4):
            j = (i + 1) % 4
            strip(m, np.column_stack((E[[i, j]], [.10] * 2)), np.column_stack((G[[i, j]], [.10] * 2)), Z, ramp(L.stone, .44), ramp(L.stone, .56), crease=20)


def bell_cote(m, c, z):
    """The gable runs on into a narrow wall with one open arch in it; the sky shows through."""
    w, a, y0, y1, d = .64, .30, TOP - .55, TOP + 1.95, .30
    x = cuts(-w, w, [(0, a, 0)], (0,))
    spring = TOP + 1.12
    low = np.where(np.abs(x) <= a + 1e-9, spring + arch_y(x, a), y0)
    high = y1 + .62 - np.abs(x) * .95
    paint = lambda v: ramp(L.stone, .62 + .22 * (v[:, 1] - y0) / 2.6)
    at = (c, 0, z)
    wall(m, Z, at, x, low, high, paint, d, 3, (L.stone, L.edge), .06)
    m.add([(-a, TOP + .10, 0), (a, TOP + .10, 0), (a, TOP + .10, -d), (-a, TOP + .10, -d)] + np.array(at), [(0, 1, 2), (0, 2, 3)], ramp(L.stone, .6))
    for s in (-1, 1):
        strip(m, np.array([(s * a, TOP - .2, 0), (s * a, TOP - .2, -d)]) + at, np.array([(s * a, spring, 0), (s * a, spring, -d)]) + at, -X * s, ramp(L.stone, .16), ramp(L.stone, .30))
    box(m, (c - a, y0, z - d + .02), (c + a, TOP + .10, z - .02), L.stone, .0, '')
    bud(m, (c, y1 + .74, z - d / 2), .15, L.stone)


def end(m, f):
    """One end of the building, seen from outside; f = -1 is the far end, turned round."""
    c = DOOR * f
    x0, x1 = (WEST, EAST) if f > 0 else (-EAST, -WEST)
    k = (TOP - EAVE) / 2
    high = lambda x: TOP + .22 - np.abs(np.asarray(x, float) - c) * k
    facade(m, L, Z, (0, 0, END), x0, x1, high, [(c, 1., 0)], [(c - 1.42, c + 1.42, UP, 4.2), (c - 1.02, c + 1.02, 4.5, 6.5), (c - .80, c + .80, 6.4, 7.1), (c - .42, c + .42, 7.0, 7.75)], (c,), seed=3 + f, size=(.38, .84),
           lo=.36, hi=.74, thick=.38)
    great_window(m, c, END + .01)
    porch(m, L, c, END, 1.0, UP, 4.25, lo=.40, hi=.66)
    a, b = (-2.52, WEST) if f > 0 else (-WEST, 2.52)        # the end wall of the wider low roof
    facade(m, L, Z, (0, 0, END - .06), a, b, lambda x: slant(np.abs(x), 4.34) + .10, [], [], (), seed=9 + f, size=(.36, .7), lo=.26, hi=.44, thick=.34, rows=2, trim=.12)
    for s in (-1, 1):
        x = c + s * 1.98
        pier(m, (x, 0, END - .04), Z, .50, UP, [(4.3, .46), (6.0, .28)], L.stone, .04)
        brush(m, (x + .06, 4.22, END + .42), Z, (0, -1, 0), 1.85, .32, L.ink, .02)
        brush(m, (c + s * .16, TOP - .30, END + .02), Z, (s, -k, 0), 3.0, .40, L.ink, .02)
        brush(m, (c + s * 1.58, 5.6, END + .02), Z, (0, -1, 0), 2.1, .40, L.ink, .02)
        if (s, f) == (-1, 1):                               # this one broke off long ago
            ring = lambda y, t: oblong((x, 0, END - .04), .22, .22, y, .06) + np.outer([1, .6, -.5, -1, -1, -.7, .3, .9], [0, t, 0])
            loft(m, [ring(6.1, 0), ring(6.62, .16), ring(6.64, .17)], [.36, .62, .84], L.stone)
        else:
            pinnacle(m, (x, 6.12, END - .04), .42, 1.8, L.stone, L.roof, L.ink, L.edge)
    box(m, (c - 1.72, 4.36, END), (c + 1.72, 4.50, END + .15), L.stone, .16, '')
    # moss that has settled on every ledge
    for x, y, z, w, d in ((c - 1.0, 4.50, END + .07, .52, .12), (c + 1.25, 4.50, END + .07, .34, .11)):
        m.lathe((x, y - .02, z), [(1., 0), (.86, .07), (.45, .13), (.01, .15)], MOSS, 8, crease=180, basis=np.diag([w, 1., d]))
    if f > 0:
        bell_cote(m, c, END + .02)
    else:
        bud(m, (c, TOP + .34, END - .19), .19, L.stone)


def roof(m):
    for f in (1, -1):
        with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
            end(m, f)
    low_roofs(m)
    for s, x in ((-1, WEST), (1, EAST)):
        clerestory(m, s, x)
    z0, z1 = -END + .30, END - .30
    pitched(m, L, DOOR, 2.0, EAVE, TOP, z0, z1, 10, 11, 21, .32, .80, 1, 6, .52, .22)
    k = (TOP - EAVE) / 2
    for s in (-1, 1):
        a, b = np.array([DOOR + s * 2.22, EAVE - .22 * k, 0.]), np.array([DOOR, TOP, 0.])
        S = lambda u, v: a + np.multiply.outer(np.asarray(v, float), b - a) + np.multiply.outer(z0 + (z1 - z0) * np.asarray(u, float), Z)
        moss(m, S, (s * (b[1] - a[1]), 2.22, 0), MOSS, 30 + s, .95, .25, 18, 9, more=-.10)
    ridge(m, (DOOR, TOP + .02, z0 - .05), (DOOR, TOP + .02, z1), L.roof, L.edge)


def jars(m):
    """A few plain clay jars on the ledges, long forgotten; the floor stays free."""
    for x, z, s, tone in ((3.92, .02, .30, 0), (4.08, .42, .22, 1), (3.86, -1.42, .26, 1), (-3.92, -.12, .32, 1), (-4.06, 1.38, .24, 0), (-3.88, 1.70, .18, 1)):
        rows = [(s * .55, 0), (s * .98, s * .75), (s * .62, s * 1.65), (s * .44, s * 1.8), (s * .60, s * 2.0), (s * .34, s * 1.75)]
        m.lathe((x, 1.50, z), rows, ('2a1f16 5b4532 8f7253 bfa27a', '1d2420 3d4a40 69786a 9aa792')[tone], 8, cap=False)


def low(name, seed):
    """Everything under head height, the same for both siblings."""
    p = Plan('burrow')
    m = Model(name, seed, dict(P, shade='26302a'))
    base(m, p, L, JOINT, FLOOR)
    bank(m, p, MOSS)
    return m


def common(m):
    posts(m, L, [(x, f * 4.12, w, .72) for f in (1, -1) for x, w in ((-2.24, .50), (-1.50, .50), (-.76, .48), (2.0, .96))]
          + [(s * 3.10, f * 3.10, .70, .70) for s in (-1, 1) for f in (1, -1)] + [(s * 4.12, z, .72, .52) for s in (-1, 1) for z in (-2.22, -.75, .75, 2.22)], .02)
    for s in (-1, 1):
        for z in (-1.485, 0., 1.485):
            sunk(m, L, (s * 4.24, .34, z), X * s, .40)
        for i, z in enumerate((-2.22, -.75, .75, 2.22)):
            brush(m, (s * 4.482, 2.2, z + .10), X * s, (0, -1, 0), 1.5, .28, L.ink, .012, cell=i % 4)
    for f in (1, -1):
        for i, x in enumerate((-2.24, -1.5, -.76, 1.80)):
            brush(m, (x + (.10 if i % 2 else -.10), 2.2, f * 4.482), Z * f, (0, -1, 0), 1.5, .28, L.ink, .012, cell=i % 4)
        for s in (-1, 1):
            brush(m, (s * 3.0, 2.2, f * 3.452), Z * f, (0, -1, 0), 1.4, .28, L.ink, .012, cell=1)
    for f in (1, -1):
        with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
            doors(m, L, DOOR * f, 1.0, 3.56, 4.38)
            for x in (-1.26, 1.26):
                lantern(m, (DOOR * f + x, 1.62, 4.53), .13, 'cfe08a', L.iron, reach=1.9, hang=0, light='C6D27A')
            m.lamp((DOOR * f, 1.4, 4.9), 'a9bd62', 2.6)
    jars(m)
    m.lamp((0, 2.0, 0), 'dfe3a8', 4.0)


def build():
    m = low('Burrow', 51)
    with m.at((0, 0, 0), TURN):
        common(m)
        m.lamp((DOOR, 6.0, 5.6), 'a3b85c', 2.5)
        m.part = 'Roof'
        roof(m)
    m.finish(HERE / 'chapel.glb')


if __name__ == '__main__':
    build()
