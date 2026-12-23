"""Farmland scenery at dusk: a low iron rail, wheat in the wind over stubble, slate headstones under a bare tree.

    python3 art/scenery/sentenced.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit
from wild import bare_tree, crow

EVE = (1.12, 1.10, 1.02)
T = lambda c, **k: tones('sentenced', c, **k)
BONE_S, DARK_S, RED_S = THINGS['sentenced']
OAK, IRON, STONE = '786C5E', '23252D', '9497A4'
PALE = np.stack([col('3E382E'), col('7F7048'), col('BFA873'), col('EAD9A6')])         # wheat: dark foot, light tip
DRY = np.stack([col('2B2C2A'), col('5E5A40'), col('8F8557'), col('C9B985')])          # long grass


def rail():
    """A knee-high rail of black iron on old oak posts. Its top bar is worn bright in one place. Long grass leans through it."""
    p = Piece('sentenced', 'SentencedRail', 51, sides=EVE)
    # bare earth along the near side, in a few broad strokes
    for k, (z, a, b, w) in enumerate(((.42, -1.75, 1.55, .20), (.56, -1.30, 1.80, .17), (.31, -.9, 1.2, .10))):
        p.drag((a, z), (b, z + .02), w, '74736F', '7A7664', k, .010 + .002 * k)
    for k in range(5):
        p.foot(-.72 + k * .36, .46 + (.075 if k % 2 else -.075), 0, '62625F' if k % 2 else '5C5C5C', .26, .018, k % 2 == 0)
    posts = (-1.62, -.54, .54, 1.62)
    for i, x in enumerate(posts):
        h = .27
        p.plank((x, h, 0), (.045, h, .045), None, T(OAK), .012, .15, '-y', 0)
        p.ink([(x + .030, .50, .046), (x + .026, .28, .047), (x + .030, .04, .046)], (0, 0, 1), .034, i, dry=2)
        p.ink([(x - .022, .40, .046), (x - .018, .14, .047)], (0, 0, 1), .016, 10 + i, dry=0)
    iron = np.stack([col('14151C'), col('23252D'), col('343742'), col('6A6E80')])
    for y, half in ((.455, .017), (.255, .012)):         # two flat bars; the lower one is gone from the last field
        for i in range(3):
            if y < .3 and i == 2:
                continue
            p.plank(((posts[i] + posts[i + 1]) / 2, y, .050), (.54, half, .010), None, iron, .004, .1, '-y -z', 0)
    p.plank((1.02, .10, .10), (.50, .012, .010), (3, 0, -10), iron, .004, .1, '-y -z', 0)     # it lies below, one end still held
    p.ink([(-.34, .474, .050), (.0, .474, .050), (.34, .474, .050)], (0, 1, .4), .018, 20, '9A978F', dry=0)      # worn by hands
    p.grass(-1.85, 1.75, -.20, 34, .46, DRY, 1, .85, .034, .13)
    p.grass(-1.75, 1.5, -.42, 22, .52, DRY, 2, .85, .038, .10)
    crow(p, (1.20, .015, .30), 172)
    return p.done()


def sweep(p, x0, x1, z, high, count, seed, lean=.55):
    """Standing corn in the wind: one bent stem after another, each with a heavy ear that hangs over."""
    r = np.random.RandomState(seed)
    m = p.mark()
    for k in range(count):
        x = x0 + (x1 - x0) * (k + r.uniform(.1, .9)) / count
        wave = .5 + .5 * np.sin(x * 2.2 + z * 3)
        h = high * (1.04 - .16 * wave) * r.uniform(.90, 1.06)
        L = lean * h * (.55 + .8 * wave) * r.uniform(.9, 1.1)
        zz, lev = z + r.uniform(-.06, .06), r.uniform(-.08, .08)
        q = np.array([(x, 0, zz), (x + L * .22, h * .55, zz), (x + L * .70, h * .90, zz + .01)])
        s = np.array([.013, 0, 0])
        p.add([q[0] - s, q[0] + s, q[1] - s, q[1] + s, q[2] - s * .4, q[2] + s * .4], (-.3, .7, .6), ramp(PALE, np.array([.12, .12, .44, .50, .62, .70]) + lev), [(0, 3, 1), (0, 2, 3), (2, 5, 3), (2, 4, 5)])
        E, a = r.uniform(.19, .25), np.radians(24 - 40 * wave + r.uniform(-8, 8))
        t = np.array([0, .32, .68, 1.])
        c = np.array([q[2] + E * np.array([u * np.cos(a - .5 * u), u * np.sin(a - .75 * u), .12 * u]) for u in t])
        n = unit(np.cross(unit(np.gradient(c, axis=0)), [0, .78, .626])) * np.array([[.35], [1.], [.72], [0]]) * .017
        p.add([c[0] - n[0], c[0] + n[0], c[1] - n[1], c[1] + n[1], c[2] - n[2], c[2] + n[2], c[3]], (-.35, .85, .45), ramp(PALE, np.array([.60, .66, .74, .96, .84, 1., 1.]) + lev), [(0, 3, 1), (0, 2, 3), (2, 5, 3), (2, 4, 5), (4, 6, 5)])
    p.calm(m, .45)


def wheat():
    """A strip of wheat bent by the wind. In front of it stubble, one thin sheaf left lying, and a notched stick beside it."""
    p = Piece('sentenced', 'SentencedWheat', 52, sides=EVE)
    r = np.random.RandomState(7)
    p.loft([(-.12, 0, -.66, 1.40, .15), (-.06, .15, -.66, 1.34, .12), (.0, .26, -.66, 1.22, .07)], 12, lambda v, n: ramp(PALE, .26 + 1.1 * v[:, 1] + .08 * p.light(n)), .06, 7)
    for z, h, c in ((-.80, .55, 28), (-.63, .49, 29), (-.45, .41, 31)):
        sweep(p, -1.60, 1.30, z, h, c, int(-z * 100))
    for k, x in enumerate((-1.42, -.86, -.30, .30, .92)):          # ink at the foot, along the bend
        p.ink([(x, .0, -.37), (x + .05, .20, -.37), (x + .20, .40, -.37)], (0, .5, .8), .042, k, dry=3)
    for z, h, c in ((-.50, .36, 24), (-.36, .24, 26)):          # leaves and broken stems hide the foot of it
        p.grass(-1.62, 1.30, z, c, h, PALE, int(-z * 90), .75, .040, .06)
    # cut rows
    for i, z in enumerate((-.10, .20, .50)):
        p.drag((-1.45 + .2 * i, z), (1.2 + .1 * i, z + .02), .10, '85774A', '9A8B54', i, .010, 5)
        for x in np.linspace(-1.35, 1.3, 15):
            h = r.uniform(.07, .13)
            o = np.array([x + r.uniform(-.05, .05), 0, z + r.uniform(-.03, .03)])
            t = r.uniform(-.02, .03)
            p.add([o + [-.012, 0, 0], o + [.012, 0, 0], o + [.012 + t, h, 0], o + [-.012 + t, h * .8, 0]], (0, .7, .7), ramp(PALE, np.array([.1, .1, .78, .70])), [(0, 1, 2), (0, 2, 3)])
    # the sheaf, lying: a flat fan of stalks out of one dark band
    m = p.mark()
    for k in range(17):
        a = (k / 16 - .5)
        y = .045 + .05 * np.cos(a * 3.1) * (.5 + .5 * (k % 2))
        lo, mid, hi = np.array([-.36, y * .6, a * .20]), np.array([.0, y + .02, a * .07]), np.array([.30 + .05 * np.cos(k * 2.), y * .8, a * .26])
        s = np.array([0, 0, .011])
        c = ramp(PALE, np.array([.40, .40, .52, .52, .74, .74]) + .10 * ((k % 3) - 1))
        p.add([lo - s, lo + s, mid - s * .8, mid + s * .8, hi - s, hi + s], (0, 1, .2), c, [(0, 1, 3), (0, 3, 2), (2, 3, 5), (2, 5, 4)])
        d = unit(np.array([1., -.10, a * 1.1]))
        n = unit(np.cross(d, [0, 1, 0])) * .019
        p.add([hi, hi + d * .08 - n, hi + d * .08 + n, hi + d * .19], (0, 1, .2), ramp(PALE, np.array([.7, .88, .96, 1.])), [(0, 1, 2), (1, 3, 2)])
    p.ink([(-.01, .060, -.075), (.0, .118, .0), (-.01, .050, .085)], [(0, .5, -1), (0, 1, 0), (0, .5, 1)], .034, 40, RED_S, dry=0)
    p.calm(m, .5)
    p.move(m, (-.42, .0, .30), (-14, 0, 0))
    m = p.mark()         # the stick
    p.plank((0, .022, 0), (.27, .016, .020), None, T(OAK), .006, .15, '-y', 0)
    for k in range(9):
        p.stroke(np.array([(-.20 + k * .042, .040, -.018), (-.198 + k * .042, .041, 0), (-.20 + k * .042, .040, .018)]), (0, 1, 0), .012, DARK_S)
    p.move(m, (.30, 0, .36), (9, 0, 0))
    return p.done()


def lancet(w, h, spring=.70, n=5):
    """The outline of a narrow pointed stone: straight sides, then two arcs that meet in a point."""
    s = h * spring
    r = (w * w + (h - s) ** 2) / (2 * w)          # arcs with their middle on the spring line
    t = np.linspace(0, np.arcsin(min(1, (h - s) / r)), n + 1)[1:]
    right = np.column_stack([w - r + r * np.cos(t), s + r * np.sin(t)])
    left = right[:-1][::-1] * [-1, 1]
    return np.vstack([[(-w, 0), (w, 0), (w, s)], right, left, [(-w, s)]])


def stones():
    """Three narrow pointed slates, one leaning, each with four worn strokes, in long grass under a bare tree."""
    p = Piece('sentenced', 'SentencedStones', 53, True, EVE)
    bare_tree(p, (1.15, 0, -.55), 3.0, 5, lean=.16)
    for i, (x, z, w, h, roll, yaw) in enumerate(((-.94, .02, .165, 1.18, 0, 4), (-.22, -.12, .150, .92, -8, -3), (.52, .06, .175, 1.34, 0, -5))):
        m = p.mark()
        O = lancet(w, h)
        paint = lambda v, n, h=h: p.wash(STONE, v, n, .34, h, .44, .50)
        p.slab(O, .13, paint, .018)
        p.plank((0, .045, .0), (w + .05, .055, .115), None, T('4B4E5A'), .015, .15, '-y', 0)
        f = .071
        q = O[2:-1] * [.80, 1] * [1, .94]          # one ink line inside the edge: full on the right, gone on the left
        right = np.vstack([[(w * .80, h * .16)], q[:len(q) // 2 + 1]])
        p.ink(np.column_stack([right, np.full(len(right), f)]), (0, 0, 1), .026, i, dry=2)
        p.ink([(-w * .78, h * .30, f), (-w * .80, h * .60, f)], (0, 0, 1), .012, 10 + i, dry=0)
        for k in range(4):         # the strokes, cut once and rubbed shallow
            xx, y0, y1 = (k - 1.5) * w * .30, h * .66, h * .66 - .22
            p.stroke(np.array([(xx + .004, y0, f), (xx + .004, (y0 + y1) / 2, f), (xx + .004, y1, f)]), (0, 0, 1), .024, tint(STONE, -.85), .002, .004, .35)
            p.stroke(np.array([(xx - .003, y0 - .01, f), (xx - .003, (y0 + y1) / 2, f), (xx - .003, y1 + .015, f)]), (0, .3, 1), .012, 'A9A9B2', .005, .002, .35)
        p.crack((w * .50, .10, f), (w * .20, h * .42, f), (0, 0, 1), .040, 20 + i)
        p.ink([(-w * .62, .11, f), (-w * .60, h * .26, f)], (0, 0, 1), .046, 30 + i, dry=3)
        p.move(m, (x, -.01, z), (yaw, -3, roll))
        p.grass(x - w - .16, x + w + .06, z + .17, 11, .30, DRY, 60 + i, .8, .030, .04)
        p.grass(x - w - .2, x + w + .1, z - .16, 9, .42, DRY, 70 + i, .8, .032, .05)
    # a bundle of thin stalks, long dry, at the middle stone
    for k in range(7):
        a = (k - 3) * .06
        p.stroke(np.array([(-.34, .10, .22 + a * .3), (-.16, .115, .23 + a * .1), (.06, .10, .24 + a)]), (0, 1, .3), .016, ramp(PALE, np.array([.55 + .06 * (k % 3)]))[0], .004 * (k % 3))
    p.ink([(-.17, .10, .205), (-.165, .135, .23), (-.17, .10, .26)], [(0, .6, -1), (0, 1, 0), (0, .6, 1)], .022, 90, RED_S, dry=0)
    return p.done()


PIECES = (rail, wheat, stones)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
