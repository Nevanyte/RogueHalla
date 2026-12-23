"""Farmland scenery at dusk: a low iron rail, wheat in the wind over stubble, headstones under a bare tree, a coat on a stake,
sheaves, cart tracks, tally sticks, a plough, a scale, an empty barn.

    python3 art/scenery/sentenced.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from built import laid, shingles
from colours import *
from shape import Clay, Piece, noise, ramp, rgb, unit
from wild import bare_tree, crow

EVE = (1.12, 1.10, 1.02)
S_ = lambda text: rgb(text)
SLATE, STONE, WOOD = S_('0C0A08 19140F 2C241C 43382C 65563F'), S_('1E1811 392E22 5B4B39 83715A B5A486'), S_('0F0B08 1D150F 30231A 493627 6B533F')
IRON, EARTH, RED = S_('100E0C 1D1A17 332E29 575048'), S_('2C2218 382C1F 4A3B2A 65523A'), S_('22090A 420F12 751E1F 9A4438')
EDGE = 'B3A993'
PALE = S_('2E2419 75613C 90794A B39C66 CDB882')         # wheat: dark foot, light tip
DRY = S_('2E2419 5A4A30 75613C 90794A B39C66')          # long grass


def rail():
    """A knee-high rail of black iron on old oak posts. Its top bar is worn bright in one place. Long grass leans through it."""
    p = Piece('sentenced', 'SentencedRail', 51, sides=EVE)
    # bare earth along the near side, in a few broad strokes
    for k, (z, a, b, w) in enumerate(((.42, -1.75, 1.55, .20), (.56, -1.30, 1.80, .17), (.31, -.9, 1.2, .10))):
        p.drag((a, z), (b, z + .02), w, '5A4A36', '6B5A42', k, .010 + .002 * k)
    for k in range(5):
        p.foot(-.72 + k * .36, .46 + (.075 if k % 2 else -.075), 0, '46382A' if k % 2 else '403326', .26, .018, k % 2 == 0)
    posts = (-1.62, -.54, .54, 1.62)
    for i, x in enumerate(posts):
        h = .27
        p.plank((x, h, 0), (.045, h, .045), None, WOOD, .012, .15, '-y', 0)
        p.ink([(x + .030, .50, .046), (x + .026, .28, .047), (x + .030, .04, .046)], (0, 0, 1), .034, i, dry=2)
        p.ink([(x - .022, .40, .046), (x - .018, .14, .047)], (0, 0, 1), .016, 10 + i, dry=0)
    iron = IRON
    for y, half in ((.455, .017), (.255, .012)):         # two flat bars; the lower one is gone from the last field
        for i in range(3):
            if y < .3 and i == 2:
                continue
            p.plank(((posts[i] + posts[i + 1]) / 2, y, .050), (.54, half, .010), None, iron, .004, .1, '-y -z', 0)
    p.plank((1.02, .10, .10), (.50, .012, .010), (3, 0, -10), iron, .004, .1, '-y -z', 0)     # it lies below, one end still held
    p.ink([(-.34, .474, .050), (.0, .474, .050), (.34, .474, .050)], (0, 1, .4), .018, 20, EDGE, dry=0)      # worn by hands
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
    p.loft([(-.12, 0, -.66, 1.40, .15), (-.06, .15, -.66, 1.34, .12), (.0, .26, -.66, 1.22, .07)], 12, lambda v, n: ramp(PALE, .26 + 1.1 * v[:, 1] + .08 * p.light(n)), .06, 7)
    for z, h, c in ((-.80, .55, 26), (-.63, .49, 27), (-.45, .41, 29)):
        sweep(p, -1.60, 1.30, z, h, c, int(-z * 100))
    for k, x in enumerate((-1.42, -.86, -.30, .30, .92)):          # ink at the foot, along the bend
        p.ink([(x, .0, -.37), (x + .05, .20, -.37), (x + .20, .40, -.37)], (0, .5, .8), .042, k, dry=3)
    for z, h, c in ((-.50, .36, 22), (-.36, .24, 23)):          # leaves and broken stems hide the foot of it
        p.grass(-1.62, 1.30, z, c, h, PALE, int(-z * 90), .75, .040, .06)
    for i, z in enumerate((-.10, .20, .50)):
        stubble(p, -1.35, 1.3, z, 15, i)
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
    p.ink([(-.01, .060, -.075), (.0, .118, .0), (-.01, .050, .085)], [(0, .5, -1), (0, 1, 0), (0, .5, 1)], .034, 40, RED[2], dry=0)
    p.calm(m, .5)
    p.move(m, (-.42, .0, .30), (-14, 0, 0))
    m = p.mark()         # the stick
    p.plank((0, .022, 0), (.27, .016, .020), None, WOOD, .006, .15, '-y', 0)
    for k in range(9):
        p.stroke(np.array([(-.20 + k * .042, .040, -.018), (-.198 + k * .042, .041, 0), (-.20 + k * .042, .040, .018)]), (0, 1, 0), .012, WOOD[0])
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
    """Three narrow pointed stones, one leaning, each with four worn strokes, in long grass under a bare tree."""
    p = Piece('sentenced', 'SentencedStones', 53, True, EVE)
    bare_tree(p, (1.15, 0, -.55), 3.0, 5, lean=.16, bark='493627')
    for i, (x, z, w, h, roll, yaw) in enumerate(((-.94, .02, .165, 1.18, 0, 4), (-.22, -.12, .150, .92, -8, -3), (.52, .06, .175, 1.34, 0, -5))):
        m = p.mark()
        O = lancet(w, h)
        paint = lambda v, n, h=h: p.wash(STONE, v, n, .34, h, .44, .60)
        p.slab(O, .13, paint, .018)
        p.plank((0, .045, .0), (w + .05, .055, .115), None, SLATE, .015, .15, '-y', 0)
        f = .071
        q = O[2:-1] * [.80, 1] * [1, .94]          # one ink line inside the edge: full on the right, gone on the left
        right = np.vstack([[(w * .80, h * .16)], q[:len(q) // 2 + 1]])
        p.ink(np.column_stack([right, np.full(len(right), f)]), (0, 0, 1), .026, i, dry=2)
        p.ink([(-w * .78, h * .30, f), (-w * .80, h * .60, f)], (0, 0, 1), .012, 10 + i, dry=0)
        for k in range(4):         # the strokes, cut once and rubbed shallow
            xx, y0, y1 = (k - 1.5) * w * .30, h * .66, h * .66 - .22
            p.stroke(np.array([(xx + .004, y0, f), (xx + .004, (y0 + y1) / 2, f), (xx + .004, y1, f)]), (0, 0, 1), .024, STONE[0], .002, .004, .35)
            p.stroke(np.array([(xx - .003, y0 - .01, f), (xx - .003, (y0 + y1) / 2, f), (xx - .003, y1 + .015, f)]), (0, .3, 1), .012, EDGE, .005, .002, .35)
        p.crack((w * .50, .10, f), (w * .20, h * .42, f), (0, 0, 1), .040, 20 + i)
        p.ink([(-w * .62, .11, f), (-w * .60, h * .26, f)], (0, 0, 1), .046, 30 + i, dry=3)
        p.move(m, (x, -.01, z), (yaw, -3, roll))
        p.grass(x - w - .16, x + w + .06, z + .17, 11, .30, DRY, 60 + i, .8, .030, .04)
        p.grass(x - w - .2, x + w + .1, z - .16, 9, .42, DRY, 70 + i, .8, .032, .05)
    # a bundle of thin stalks, long dry, at the middle stone
    for k in range(7):
        a = (k - 3) * .06
        p.stroke(np.array([(-.34, .10, .22 + a * .3), (-.16, .115, .23 + a * .1), (.06, .10, .24 + a)]), (0, 1, .3), .016, ramp(PALE, np.array([.55 + .06 * (k % 3)]))[0], .004 * (k % 3))
    p.ink([(-.17, .10, .205), (-.165, .135, .23), (-.17, .10, .26)], [(0, .6, -1), (0, 1, 0), (0, .6, 1)], .022, 90, RED[2], dry=0)
    return p.done()


def stubble(p, x0, x1, z, count, seed):
    """One cut row: short stems on a dry streak of earth."""
    r = np.random.RandomState(seed)
    p.drag((x0 - .1, z), (x1 - .1, z + .02), .10, '6B5A38', '7C693F', seed, .010, 5)
    for x in np.linspace(x0, x1, count):
        h, o, t = r.uniform(.07, .13), np.array([x + r.uniform(-.05, .05), 0, z + r.uniform(-.03, .03)]), r.uniform(-.02, .03)
        p.add([o + [-.012, 0, 0], o + [.012, 0, 0], o + [.012 + t, h, 0], o + [-.012 + t, h * .8, 0]], (0, .7, .7), ramp(PALE, np.array([.1, .1, .78, .70])), [(0, 1, 2), (0, 2, 3)])


def coat():
    """An old empty coat hung over a stake in the wheat, sleeves flat and straight down, a wisp of straw at the collar, a felt hat on the end of the stake. A crow sits beside the hat."""
    p = Piece('sentenced', 'SentencedCoat', 54, True, EVE)
    sweep(p, -1.25, .95, -.36, .50, 24, 1)
    p.rope([(0, -.02, 0, .036), (.004, .70, 0, .032), (0, 1.56, 0, .026)], .03, WOOD, 6, .5, twist=False)
    p.ink([(.012, .50, .034), (.016, .28, .036), (.012, .04, .038)], (.2, 0, 1), .026, 45, dry=2)
    cloth = S_('1D1814 40362B 75674F B5A486')
    paint = lambda v, n: ramp(cloth, .38 + .44 * p.light(n) + .06 * noise(v, 3, 2.2, 1) + .14 * (v[:, 1] - .9))
    seam = np.radians(20)
    at = p.loft([(.012, .52, .015, .205, .120, 1), (.008, .72, .01, .178, .105, .9), (.002, .98, 0, .150, .085, .6), (.0, 1.16, 0, .160, .080, .3), (.0, 1.265, 0, .172, .070, .1), (.0, 1.325, 0, .120, .062, 0), (.0, 1.365, .004, .072, .056, 0)], 14, paint, .16, 5, .5, seam)
    F = lambda t, a, o=.008: at(np.asarray(t, float), np.asarray(a, float), o)
    front = np.pi / 2
    for k, (t0, t1, da, w, dry) in enumerate(((5.6, .02, .10, .026, 2), (3.0, .0, .72, .036, 3), (2.4, .05, -.62, .034, 3))):          # the closing edge and the folds
        t = np.linspace(t0, t1, 6)
        o = F(t, np.full(6, front - da))
        p.ink(o[0], o[1], w, k, dry=dry)
    for t in (4.4, 3.2):          # two bone buttons; the third is gone
        o, n = F(t, front + .10, .010)
        p.lathe([(.015, 0, STONE[1]), (.013, .008, EDGE), (0, .010, EDGE)], 6, o, (0, 90, 0))
    q = F([1.75, 1.75, 1.15, 1.15], [front - .30, front - .78, front - .74, front - .26], .010)          # a patch
    p.add(q[0], q[1], ramp(STONE, np.array([.86, .80, .70, .78])), [(0, 1, 2), (0, 2, 3)])
    for i, j in ((0, 1), (1, 2), (2, 3), (3, 0)):          # its stitches
        a, b = q[0][i] + q[1][i] * .004, q[0][j] + q[1][j] * .004
        for u in (.25, .75):
            c, d = a + (b - a) * u, unit(np.cross(q[1][i], b - a)) * .013
            p.stroke(np.array([c - d, c, c + d]), q[1][i], .008, cloth[0], .002)
    for k in range(17):          # the hem, worn to threads
        a = .15 + k * .175
        o, n = F([.04, .0], [a, a], .001)
        e = np.array([-np.sin(a), 0, np.cos(a)]) * .012
        p.add([o[1] - e, o[1] + e, o[1] + [.012, -.030 - .034 * ((k * .618) % 1), .006]], n[0], cloth[1 + k % 2] * .9, [(0, 1, 2)])
    for s in (-1, 1):          # sleeves, empty, straight down
        rings = [(s * .150, 1.275, .0, .040, .046), (s * .196, 1.200, .004, .044, .040), (s * .214, 1.02, .012, .044, .030), (s * .222, .84, .020, .044, .026), (s * .226, .725, .024, .052, .028)]
        p.loft(rings, 8, paint, .05, 2, .3, cap=False)
        p.ink([(s * .208 + .010, 1.17, .046), (s * .218 + .012, .98, .044), (s * .226 + .012, .75, .054)], (.2, 0, 1), .024, 20 + s, dry=3)
        a = np.arange(8) * np.pi / 4
        p.add(np.column_stack([s * .226 + np.cos(a) * .042, np.full(8, .728), .024 + np.sin(a) * .020]), (0, -.2, 1), INK['sentenced'], [(0, j, j + 1) for j in range(1, 7)])
        for k in range(4):          # a few straws left in the cuff
            x = s * .226 + (k - 1.5) * .018
            p.twig([(x, .74, .034), (x + .004, .685, .040), (x + .012 * (k - 1), .655 - .035 * (k % 2), .046)], .012, ramp(PALE, np.array([.5, .5, .8, .8, 1.])), (0, .2, 1))
    for k in range(13):          # straw at the collar, loose
        a = k * 2.4
        o = np.array([np.cos(a) * .045, 1.350, .004 + np.sin(a) * .036])
        d = np.array([np.cos(a) * .050 + .010, .075 + .035 * (k % 3), np.sin(a) * .040])
        p.twig([o, o + d * .6, o + d * [1.25, .95, 1.25]], .020, ramp(PALE, np.array([.40, .40, .72, .72, 1.]) - .05 * (k % 3)), (0, .5, .8))
    m, felt = p.mark(), S_('17120E 30281F 5E5140 9A8A6C')          # the hat
    fp = lambda v, n: ramp(felt, .40 + .46 * p.light(n))
    p.loft([(0, -.006, 0, .170, .150), (0, .004, 0, .168, .148), (0, .012, 0, .092, .084), (0, .070, 0, .080, .072), (0, .094, 0, .048, .042)], 14, fp, .04, 2, .4)
    p.ink([(-.045, .098, .012), (.0, .100, .004), (.040, .098, -.010)], (0, 1, .2), .022, 40, dry=2)          # the dent in its crown
    p.move(m, (.006, 1.515, .006), (14, 6, -9))
    crow(p, (-.165, 1.262, .0), 196, .78)
    sweep(p, -1.20, -.18, .20, .38, 12, 2)
    sweep(p, .20, 1.05, .22, .36, 10, 3)
    for k, x in enumerate((-.85, .60)):
        p.ink([(x, .0, .28), (x + .05, .16, .28), (x + .17, .32, .28)], (0, .5, .8), .034, 50 + k, dry=3)
    p.grass(-1.2, 1.0, .32, 15, .20, PALE, 9, .75, .032, .05)
    return p.done()


def sheaf(p, high, band, seed):
    """A sheaf of wheat standing on its cut ends: straight stalks, bound a little above the middle, the ears in one full brush on top. Stands at the origin."""
    r = np.random.RandomState(seed)
    H = high * .70
    streak = lambda v: .22 * np.sin(np.arctan2(v[:, 2], v[:, 0]) * 5 + seed) + .10 * np.sin(np.arctan2(v[:, 2], v[:, 0]) * 11)
    p.loft([(0, 0, 0, .150, .135), (0, H * .28, 0, .112, .100), (0, H * .60, 0, .072, .066), (0, H * .80, 0, .092, .084), (0, H, 0, .128, .115)], 12, lambda v, n: ramp(PALE, .36 + .34 * p.light(n) + streak(v) + .20 * (v[:, 1] / H - .4)), .05, 6, seed)
    for k, a in enumerate((.55, 1.25, 1.9, 2.6)):          # dark gaps between the stalks
        q = [(np.cos(a + d) * rr, y * H, np.sin(a + d) * rr * .9) for rr, y, d in ((.158, .02, .04), (.120, .28, .02), (.080, .56, 0))]
        p.ink(q, (np.cos(a), .1, np.sin(a)), .022, seed * 10 + k, PALE[0], dry=1, steps=4)
    for k in range(25):          # the ears: upright in the middle, a little outward at the rim, all nodding with the wind
        u = (k + .5) / 25
        a, q = k * 2.4, np.sqrt(u)
        o = np.array([np.cos(a) * q * .118, H * (1.0 - .06 * q), np.sin(a) * q * .106])
        d = unit(np.array([np.cos(a) * .62 * q + .10, 1., np.sin(a) * .55 * q]))
        L = high * r.uniform(.24, .30)
        c = np.array([o, o + d * L * .40, o + d * L * .78 + [.012, 0, 0], o + d * L + [.034, -.010, .004]])
        s = unit(np.cross(unit(np.gradient(c, axis=0)), [0, .78, .626])) * np.array([[.5], [1.], [.75], [0]]) * .0155
        lev = r.uniform(-.14, .04) - .10 * (np.sin(a) < 0)
        p.add([c[0] - s[0], c[0] + s[0], c[1] - s[1], c[1] + s[1], c[2] - s[2], c[2] + s[2], c[3]], unit(np.array([np.cos(a) * q - .3, .8, np.sin(a) * q + .3])), ramp(PALE, np.array([.34, .40, .66, .86, .80, .98, 1.]) + lev), [(0, 3, 1), (0, 2, 3), (2, 5, 3), (2, 4, 5), (4, 6, 5)])
    t = np.arange(8) * 2 * np.pi / 7
    p.rope(np.column_stack([np.cos(t) * .080, np.full(8, H * .60) + .006 * np.sin(t), np.sin(t) * .074]), .015, band, 4, .09, caps=False)
    p.ink([(.03, H * .60, .080), (.050, H * .50, .100), (.054, H * .34, .118)], (0, .2, 1), .022, seed * 10 + 9, band[2], band[1], 2, steps=4)


def sheaves():
    """Three sheaves leaning together on a cut field and one that has fallen. The band of one is red."""
    p = Piece('sentenced', 'SentencedSheaves', 55, sides=EVE)
    for i, (z, a, b) in enumerate(((-.42, -1.5, 1.2), (.24, -1.3, 1.55), (.56, -1.5, 1.3))):
        stubble(p, a, b, z, 13, 10 + i)
    twine = S_('3A2E20 6B5838 9A8450 C6AE78')
    for i, (x, z, yaw, pitch, roll) in enumerate(((-.74, -.10, 0, -5, -12), (-.40, -.20, 60, -8, 0), (-.08, -.04, 0, -4, 11))):
        m = p.mark()
        sheaf(p, .59, RED if i == 2 else twine, i + 1)
        p.move(m, turn=(yaw, 0, 0)).move(m, (x, -.01, z), (0, pitch, roll))
    m = p.mark()
    sheaf(p, .64, twine, 5)
    p.move(m, turn=(0, 0, -86)).move(m, (.66, .120, .12), (-20, 0, 0))
    return p.done()


def tracks():
    """Two deep cart ruts in soft earth with footprints between them and standing water in one. A low stone with four worn strokes marks the side. Some ears have dropped."""
    p = Piece('sentenced', 'SentencedTracks', 56, sides=EVE)
    way = lambda x: .16 * np.sin(x * .75 + .4)
    xs = np.linspace(-2.35, 2.35, 9)
    for k, (dz, w, c, d) in enumerate(((.0, .62, '54443A', '65534A'), (-.32, .17, '30251A', '4A3B2A'), (.32, .17, '30251A', '4A3B2A'))):
        q = xs[::-1] if k == 2 else xs
        p.ink([(x, .010 + .003 * k, way(x) + dz) for x in q], (0, 1, 0), w, k, c, d, 5 if k else 0, 0., 14, .08, .3, True)
    for k, (dz, side) in enumerate(((-.32, -1), (-.32, 1), (.32, -1), (.32, 1))):          # earth pressed up beside the ruts
        x = np.linspace(-2.0 + .3 * (k % 2), 1.9 - .3 * (k // 2), 8)
        q = np.column_stack([x, .018 + .009 * np.abs(np.sin(x * 2.3 + k)), way(x) + dz + side * .115])
        p.ink(q, (0, 1, -.5 * side), .062, 10 + k, EARTH[3], EARTH[2], 4, .0, 12)
    q = np.array([(x, way(x) + .32 + s * w) for s, seq in ((1, 1), (-1, -1)) for x, w in ((.30, .020), (.50, .062), (.80, .074), (1.10, .066), (1.36, .020))[::seq]])
    p.shape(q, '8C82A6', .022, edge='5E566E')          # water with the evening sky in it
    p.ink([(.56, .025, way(.56) + .305), (.84, .025, way(.84) + .30), (1.10, .025, way(1.1) + .305)], (0, 1, 0), .022, 20, 'CDC3DE', dry=2)
    for k in range(11):
        x = -1.9 + k * .37
        p.foot(x, way(x) + (.075 if k % 2 else -.075), -np.degrees(np.arctan(.12 * np.cos(x * .75 + .4))), '3A2E20' if k % 2 else '42351F', .25, .021, k % 2 == 0)
    r = np.random.RandomState(3)
    for k in range(9):          # dropped ears
        x = -1.5 + k * .38 + r.uniform(-.1, .1)
        o, a = np.array([x, .024, way(x) + r.choice([-.18, .15, .50, -.52])]), r.uniform(-.6, .6)
        d, e = np.array([np.cos(a), 0, np.sin(a)]), np.array([-np.sin(a), 0, np.cos(a)])
        p.stroke(np.array([o - d * .13, o - d * .04, o + d * .02]), (0, 1, 0), .010, PALE[2])
        p.add([o, o + d * .055 - e * .018, o + d * .055 + e * .018, o + d * .16], (0, 1, .1), ramp(PALE, np.array([.6, .8, 1., 1.])), [(0, 2, 1), (1, 2, 3)])
    m, w, h = p.mark(), .13, .52          # the stone
    p.slab(lancet(w, h, .74), .12, lambda v, n: p.wash(STONE, v, n, .30, h, .44, .62), .018)
    for k in range(4):
        x = (k - 1.5) * .046
        p.stroke(np.array([(x + .003, .36, .061), (x + .003, .29, .061), (x + .003, .22, .061)]), (0, 0, 1), .017, STONE[0], .002, .004, .35)
    p.crack((.09, .02, .061), (.05, .20, .061), (0, 0, 1), .030, 30)
    p.ink([(.105, .40, .061), (.110, .24, .061), (.105, .06, .061)], (0, 0, 1), .020, 31, dry=2)
    p.move(m, (-.92, -.01, -.66), (6, -4, 4))
    p.grass(-1.20, -.62, -.56, 9, .24, DRY, 1, .8, .030, .04)
    p.grass(-1.25, -.60, -.76, 8, .34, DRY, 2, .8, .032, .05)
    p.grass(.9, 1.8, -.66, 9, .26, DRY, 3, .8, .030, .06)
    return p.done()


def sticks():
    """Notched sticks standing in two rows in a heavy beam. Every one is cut to a different number; some have been split and lie in front. One is tied with red thread."""
    p = Piece('sentenced', 'SentencedSticks', 57, sides=EVE)
    p.drag((-1.2, .46), (1.2, .52), .26, '54443A', '65534A', 1)
    for k in range(4):          # where someone stood
        p.foot((-.42, -.24, .30, .47)[k], .50 + .02 * (k % 2), -90, '3A2E20', .25, .020, k % 2 == 0)
    r = np.random.RandomState(5)
    pale = S_('3A2C1F 7C6444 B89A6C E3CB9E')
    for row, z in enumerate((-.07, .06)):
        for k in range(12):
            if (row, k) in ((1, 3), (1, 8), (1, 9), (0, 5)):
                if row:          # an empty hole
                    x = -.86 + k * .152 + .06 * row
                    p.pool(x, z, .026, .018, WOOD[0], WOOD[0], .205, 7, .0, k, rings=1)
                continue
            x, h = -.86 + k * .152 + .06 * row + r.uniform(-.012, .012), r.uniform(.30, .385) if not row else r.uniform(.22, .31)
            roll, pitch = r.uniform(-5, 5), r.uniform(-4, 3)
            m = p.mark()
            p.plank((0, h / 2, 0), (.024, h / 2 + .01, .011), None, pale * r.uniform(.80, 1.08), .005, .12, '-y -z', 0)
            n = r.randint(3, 8)
            for j in range(n):          # the notches, on its face near the top
                y = h - .035 - j * .026
                s = 1 if j % 2 or n < 5 else 1
                p.stroke(np.array([(-.022, y, .013), (0, y - .001, .013), (.020 * s, y, .013)]), (0, 0, 1), .011, WOOD[0], .002, .02, .3)
            if (row, k) == (1, 6):
                p.rope([(-.028, h * .46, .013), (0, h * .47, .020), (.028, h * .46, .013)], .010, RED, 4, .03)
                p.ink([(.01, h * .46, .024), (.03, h * .28, .030), (.05, h * .16, .034)], (0, 0, 1), .014, 90, RED[2], dry=2)
            p.move(m, (x, .195, z), (r.uniform(-14, 14), pitch, roll))
    p.plank((0, .10, 0), (1.05, .105, .155), None, WOOD, .018, .15, '-y', 0)
    p.ink([(-1.0, .155, .157), (-.2, .150, .157), (.9, .156, .157)], (0, 0, 1), .030, 3, dry=4)
    p.ink([(1.0, .060, .157), (.3, .055, .157), (-.6, .062, .157)], (0, 0, 1), .022, 4, dry=4)
    p.crack((1.05, .15, .157), (.74, .11, .157), (0, 0, 1), .030, 5)
    for x in (-.80, .80):          # iron bands
        p.plank((x, .105, .0), (.030, .110, .162), None, IRON, .006, .08, '-y', 0)
    for k, (x, z, a, L) in enumerate(((-.70, .40, 12, .16), (-.30, .32, -28, .11), (.72, .36, -9, .17), (.86, .48, 22, .10))):          # split ones on the ground
        m = p.mark()
        p.plank((0, .012, 0), (L, .009, .020), None, pale, .004, .15, '-y', 0)
        for j in range(int(L * 30)):
            p.stroke(np.array([(-L * .8 + j * .034, .023, -.018), (-L * .8 + j * .034, .023, 0), (-L * .8 + j * .034, .023, .018)]), (0, 1, 0), .010, WOOD[0], .001, .02, .3)
        p.move(m, (x, 0, z), (a, 0, 0))
    p.grass(-1.25, -.85, .18, 7, .22, DRY, 1, .8, .028, .05)
    p.grass(.90, 1.35, .14, 7, .22, DRY, 2, .8, .028, .05)
    return p.done()


def plough():
    """A wooden plough left standing in its furrow, its two handles worn pale. The turned earth ends where it stopped; a strap lies in front."""
    p = Piece('sentenced', 'SentencedPlough', 58, sides=EVE)
    p.drag((.05, .06), (2.05, .10), .26, '2C2218', '3C2F20', 1, .012, 5)
    p.drag((-1.7, .40), (.2, .44), .16, '66563A', '75633F', 2, .011)
    r = np.random.RandomState(6)
    soil = lambda v, n: ramp(EARTH, .46 + .44 * p.light(n) + 1.2 * (v[:, 1] - .05) + .12 * noise(v, 4, 4.5, 2))
    p.mound([(.45 + k * .27, .33 + r.uniform(-.03, .03), r.uniform(.20, .26), r.uniform(.17, .22), r.uniform(.07, .10)) for k in range(6)], 150, soil, .045, .05, (.016, 5., 8))
    p.mound([(.70 + k * .34, -.20 + r.uniform(-.03, .03), .26, .13, r.uniform(.035, .05)) for k in range(4)], 60, soil, .045, .05, (.012, 5., 9))
    for z, a, b in ((-.52, -1.5, 1.6), (.66, -1.3, 1.0)):
        stubble(p, a, b, z, 13, int(z * 10) + 30)
    beam = [(-1.32, .27, .0, .030), (-.80, .36, .0, .036), (-.20, .38, .0, .042), (.22, .24, .0, .044), (.34, .10, .0, .036)]
    p.rope(beam, .04, WOOD, 7, .2, twist=False)
    p.ink([(-1.25, .262, .034), (-.72, .345, .040), (-.18, .362, .044), (.16, .27, .046)], (0, .1, 1), .036, 3, dry=4)
    p.plank((-.06, .20, .0), (.030, .19, .020), (0, 0, 8), WOOD, .006, .1, '-y', 0)          # the post that holds the sole
    for k in range(13):          # clods along the crest
        x, z, q = .50 + k * .125 + r.uniform(-.04, .04), .32 + r.uniform(-.10, .10), r.uniform(.045, .080)
        c = Clay(.024, .012)
        c.block((x, .085 - .2 * abs(z - .32), z), (q, q * .7, q * .8), q * .3, (r.uniform(0, 90), r.uniform(-25, 25), r.uniform(-25, 25)))
        p.clay(c, 16, soil)
    p.plank((.10, .045, .0), (.36, .036, .040), None, WOOD, .010, .12, '-y', 0)
    handles = []
    for s in (-1, 1):
        q = [(.16, .12, s * .045, .026), (.52, .30, s * .13, .024), (.90, .50, s * .20, .021), (1.14, .575, s * .225, .021)]
        p.rope(q, .022, WOOD, 6, .2, twist=False)
        p.ink([(.94, .537, s * .205 + .004), (1.04, .568, s * .216 + .004), (1.13, .597, s * .225 + .004)], (0, 1, .2), .030, 10 + s, 'A08A64', WOOD[4], 2, start=.6)          # worn by hands
        handles.append(q)
    p.rope([(.60, .335, -.142, .016), (.60, .335, .142, .016)], .016, WOOD, 5, .3, twist=False)
    # share and mouldboard
    tip = np.array([-.42, .005, .03])
    a, b, c = np.array([-.02, .015, .15]), np.array([-.04, .12, .0]), np.array([-.02, .015, -.06])
    for t, n in (((tip, a, b), (-.2, .8, .6)), ((tip, b, c), (-.2, .6, -.7))):
        p.add(np.array(t), n, ramp(S_('1D1A17 575048 8F8674 B3A993'), np.array([1., .78, .45])), [(0, 1, 2)])
    p.stroke(np.array([tip, (tip + a) / 2 + [0, .004, .004], a]), (0, 1, .3), .016, EDGE, .004, .1)
    board = lambda u, v: np.stack([-.04 + u * .50, .02 + v * (.20 + .05 * u), .10 - .085 * v + (.05 + .17 * v) * u ** 1.6], -1)
    p.sheet(board, 6, 4, lambda u, v, n: ramp(S_('1D1A17 3A342D 6B6355 A89E88'), .44 + .34 * p.light(n * np.sign(n[:, 2:3] + 1e-9)) + .26 * u * (1 - v) + .24 * (v > .9)))
    p.ink([board(np.array(.12), np.array(t)) + [0, 0, .006] for t in (.95, .5, .08)], (0, .3, 1), .036, 20, dry=3)
    p.rope([(-1.32, .270, 0, .010), (-1.42, .15, .05, .011), (-1.50, .020, .12, .011), (-1.40, .016, .26, .011), (-1.10, .016, .34, .011), (-.78, .016, .28, .010)], .011, S_('17120E 3A2C1F 6B5135 8F7350'), 4, .10)
    p.lathe([(.040, .245, IRON[1]), (.044, .27, IRON[3]), (.036, .295, IRON[2])], 8, (-1.29, 0, 0))
    return p.done()


def scale():
    """A plain beam laid over a stone, with a board at each end. Three full sacks lie on one side, a small iron weight on the other. The weight is heavier."""
    p = Piece('sentenced', 'SentencedScale', 59, sides=EVE)
    p.drag((-1.35, .34), (1.35, .40), .26, '3F3324', '54452F', 1)
    m = p.mark()
    p.slab(np.array([(-.24, 0), (.24, 0), (.15, .16), (.045, .205), (-.045, .205), (-.15, .16)]), .34, lambda v, n: p.wash(STONE, v, n, .30, .28, .40, .62), .020)
    for k in range(4):
        x = (k - 1.5) * .055
        p.stroke(np.array([(x, .15, .172), (x, .10, .172), (x, .05, .172)]), (0, 0, 1), .018, STONE[0], .002, .004, .35)
    p.move(m, turn=(0, 0, 0))
    m = p.mark()
    p.plank((0, .0, 0), (1.16, .026, .062), None, WOOD, .010, .25, '-y', 0)
    p.ink([(-.80, .028, .02), (-.1, .028, .025), (.62, .028, .02)], (0, 1, 0), .020, 3, dry=3)
    p.ink([(-.055, .029, .0), (.0, .031, .0), (.055, .029, .0)], (0, 1, 0), .13, 4, dry=0)
    for s in (-1, 1):
        for k in (-1, 0, 1):
            p.plank((s * .96 + k * .165, .045, 0), (.078, .018, .235), None, WOOD, .008, .3, '-y', 0)
    cloth = S_('2A2118 57472F 8C7750 BFA878')
    for i, (x, z, s, yaw) in enumerate(((-1.08, .06, 1., 10), (-.80, .05, .95, -14), (-.95, -.12, .92, 40))):          # the sacks
        q = p.mark()
        p.loft([(0, 0, 0, .110, .095), (0, .05, 0, .135, .115), (0, .115, 0, .118, .100), (0, .150, 0, .050, .044), (0, .166, 0, .036, .032), (.008, .190, 0, .066, .048)], 10, lambda v, n: ramp(cloth, .34 + .46 * p.light(n) + .05 * noise(v, i, 7., 1)), .06, 5, i, cap=True)
        p.rope(np.column_stack([np.cos(np.arange(7) * np.pi / 3) * .044, np.full(7, .160), np.sin(np.arange(7) * np.pi / 3) * .039]), .009, WOOD, 4, .06, caps=False)
        p.ink([(.02, .15, .055), (.045, .10, .108), (.040, .03, .110)], (.2, .2, 1), .022, 20 + i, cloth[0], cloth[1], 2)
        p.move(q, (x, .062, z), (yaw, 0, 0))
    iron = S_('0A0908 151312 26221F 5E564C')
    p.lathe([(.092, .062, iron[0]), (.100, .080, iron[1]), (.088, .165, iron[2]), (.078, .176, iron[3]), (.070, .178, iron[1]), (0, .180, iron[1])], 8, (.96, 0, .02))
    t = np.linspace(0, np.pi, 6)
    p.rope(np.column_stack([.96 + np.cos(t) * .034, .172 + np.sin(t) * .042, np.full(6, .02)]), .009, iron, 4, .05, caps=False, twist=False)
    p.move(m, turn=(0, 0, -6.6)).move(m, (0, .226, 0))
    p.grass(-1.32, -.55, .30, 9, .16, DRY, 5, .8, .026, .04)
    for k, (x, z) in enumerate(((-.62, .34), (-.50, .30), (-.55, .40), (-.40, .36), (-.70, .42), (-.34, .29))):          # a few grains beside it
        p.stroke(np.array([(x - .020, .020, z), (x, .024, z + .004), (x + .020, .020, z + .006)]), (0, 1, 0), .022, PALE[3 + k % 2])
    return p.done()


def store():
    """The front of a narrow stone barn with a pointed doorway and a steep slate roof. The door stands open; inside, a swept floor, an empty bin and a few grains."""
    p = Piece('sentenced', 'SentencedStore', 60, True, EVE)
    f = .12
    quad = lambda x0, x1, y0, y1, z, c: p.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), c, [(0, 1, 2), (0, 2, 3)])
    E, R, B = 1.08, 2.16, 1.02          # eave, ridge, half width
    ink = INK['sentenced']
    quad(-.46, .46, 0, 1.26, -.86, ink)
    for q in ([(-B, 0), (-.46, 0), (-.46, 1.30), (-B, E)], [(.46, 0), (B, 0), (B, E), (.46, 1.30)], [(-.46, 1.24), (.46, 1.24), (.46, R - .46 * (R - E) / B), (0, R), (-.46, R - .46 * (R - E) / B)]):          # behind the stones
        p.add([(x, y, f - .035) for x, y in q], (0, 0, 1), ink, [(0, j, j + 1) for j in range(1, len(q) - 1)])
    p.add([(-.46, .014, f), (.46, .014, f), (.46, .014, -.86), (-.46, .014, -.86)], (0, 1, 0), ramp(STONE, np.array([.52, .52, .10, .10])), [(0, 1, 2), (0, 2, 3)])
    span = lambda y: (-B, B) if y < E else (-B * (R - y) / (R - E) - .02, B * (R - y) / (R - E) + .02)
    laid(p, lambda x, y, o: np.array([x, y, f + o]), span, (.26, .24, .24, .22, .22, .22, .22, .20, .16), STONE * 1.10, 1, [(-.40, .40, 0, .74), (-.36, .36, .74, .96), (-.22, .22, .96, 1.18), (-.075, .075, 1.40, 1.82)], (.30, .54), .032, .009, .50)
    quad(-.08, .08, 1.38, 1.80, f - .02, ink)
    a, b = lancet(.50, 1.46, .46), lancet(.36, 1.22, .50)          # the stones round the doorway
    n = len(a)
    order = list(range(2, n)) + [0]
    order = [1] + order          # from the right foot over the point to the left foot
    for k, l in zip(order, order[1:]):
        P = np.array([[*a[k], f + .055], [*a[l], f + .055], [*b[l], f + .055], [*b[k], f + .055]])
        lev = .52 + .10 * ((k * 5) % 3 - 1)
        p.add(P, (0, 0, 1), ramp(STONE, np.array([lev + .16, lev + .16, lev, lev])), [(0, 1, 2), (0, 2, 3)])
        p.add(np.array([[*b[k], f + .055], [*b[l], f + .055], [*b[l], -.20], [*b[k], -.20]]), unit(np.array([-(b[k] + b[l])[0], -.5, .4])), ramp(STONE, np.array([.34, .34, .02, .02])), [(0, 1, 2), (0, 2, 3)])
    for s in (-1, 1):          # a buttress at each corner
        p.plank((s * (B + .02), .30, f + .10), (.13, .32, .17), None, STONE, .022, .3, '-y -z', 0)
        p.plank((s * (B + .02), .66, f + .055), (.135, .035, .19), (0, 26, 0), STONE, .016, .2, '-y -z', 0)
        q = np.degrees(np.arctan2(R - E, B))
        for k in range(3):          # coping
            t = (k + .5) / 3
            p.plank((s * (B + .08) * (1 - t), E + .03 + (R - E) * t, f - .03), (np.hypot(B, R - E) / 6 - .006, .045, .12), (0, 0, -s * q), STONE, .016, .2, '-z', 0)
        z0, z1 = f - .10, -1.30
        shingles(p, (s * (B + .16), E - .10, z1 if s < 0 else z0), (s * (B + .16), E - .10, z0 if s < 0 else z1), (0, R - .02, z0 if s < 0 else z1), (0, R - .02, z1 if s < 0 else z0), 6, 4, SLATE, 5 + s, {(4, 2)} if s > 0 else ())
    p.rope([(0, R + .02, z1), (0, R + .02, f - .1)], .045, SLATE, 5, .9, twist=False)
    # the bin: four boards round nothing
    for x, z, w, d in ((0, -.30, .30, .016), (0, -.62, .30, .016), (-.29, -.46, .016, .16), (.29, -.46, .016, .16)):
        p.plank((x, .13, z), (w, .12, d), None, WOOD, .008, .2, '-y', 0)
    r = np.random.RandomState(3)
    for k in range(7):
        x, z = r.uniform(-.24, .26), r.uniform(-.12, .22)
        p.stroke(np.array([(x - .020, .026, z), (x, .030, z + .004), (x + .020, .026, z + .006)]), (0, 1, 0), .022, PALE[3 + k % 2])
    m = p.mark()          # the door, a pointed leaf of boards, folded back against the wall
    O = np.array([(0, 0), (.36, 0), (.36, .70), (.31, .88), (.20, 1.02), (.0, 1.13)])
    p.slab(O[:, :] * [1, 1], .035, lambda v, n: ramp(WOOD, .36 + .30 * p.light(n) + .10 * np.sin(v[:, 0] * 30)), .008)
    for y in (.22, .68):
        p.plank((.17, y, .026), (.165, .028, .010), None, S_('0F0D0C 24211F 45403C 857C70'), .006, .2, '-y -z', 0)
    for x in (.12, .24):
        p.ink([(x, .06, .020), (x + .004, .45, .020), (x, .86, .020)], (0, 0, 1), .018, 40 + int(x * 100), dry=2)
    p.move(m, turn=(0, 0, 0)).move(m, turn=(-28, 0, 0)).move(m, (.42, .015, f + .08))
    for k in range(2):          # empty sacks, folded, by the door
        p.plank((-.72, .030 + .045 * k, f + .30), (.17 - .01 * k, .022, .11), (12 - 9 * k, 0, 0), S_('2A2118 57472F 8C7750 BFA878'), .014, .5, '-y', 0)
    p.drag((-.42, .52), (.50, .56), .34, '4A3A2A', '54452F', 1)
    p.grass(-1.30, -.90, f + .36, 6, .22, DRY, 7, .8, .028, .05)
    p.grass(.90, 1.35, f + .34, 6, .20, DRY, 8, .8, .028, .05)
    return p.done()


PIECES = (rail, wheat, stones, coat, sheaves, tracks, sticks, plough, scale, store)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
