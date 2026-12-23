"""Swamp scenery with pieces of a sunken town: a roof with a boat, a bed between roots, steps that go down into the water.

    python3 art/scenery/plague.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, turned, unit, worn

DIM = (1.10, 1.08, 1.0)
T = lambda c, **k: tones('plague', c, **k)
BONE_P, DARK_P, MIST = THINGS['plague']
OAK = '6B5B4A'
TILE = np.stack([col('17251F'), col('30443C'), col('4E6558'), col('8C9A7A')])
MOSS = np.stack([col('1D3A2C'), col('3E6844'), col('66935C'), col('A6BE84')])
STONE = np.stack([col('39423C'), col('6A7368'), col('98A08E'), col('CDCDAF')])
LINEN = np.stack([col('555C50'), col('8D9280'), col('BCBDA2'), col('DEDABB')])
POOL = ('0B4448', '2F5F50')


def moss_run(p, x0, x1, at, count, long, width, seed, normal=(0, .5, .87), tone=MOSS):
    """Moss along an edge: overlapping strokes that run dry, some with a short tail over the edge. at(x) gives the edge."""
    r = np.random.RandomState(seed)
    m = p.mark()
    n = max(2, count // 2)
    for k in range(n):
        c = x0 + (x1 - x0) * (k + r.uniform(.25, .75)) / n
        L = min(.5 * (x1 - x0), r.uniform(.16, .34))
        ends = (max(x0, c - L), min(x1, c + L))[::1 if r.rand() < .5 else -1]
        q = np.array([np.asarray(at(x), float) + [0, .004 * k % .012, r.uniform(-.02, .02)] for x in np.linspace(*ends, 4)])
        lev = r.uniform(.42, .70)
        p.ink(q, normal, width * r.uniform(.55, 1.), seed * 50 + k, ramp(tone, np.array([lev]))[0], ramp(tone, np.array([lev + .22]))[0], 4, .010, 6, start=.45)
        if long > .15 and k % 2:
            e = np.asarray(at(c), float)
            p.ink([e, e + [.01, -long * .5, .02], e + [0, -long, .03]], normal, width * .7, seed * 50 + 30 + k, ramp(tone, np.array([lev]))[0], ramp(tone, np.array([lev + .1]))[0], 3, .012, 5, start=.6)
    p.calm(m, .5)


def water(p, x, z, rx, rz, seed):
    """Still dark water with a calm outline; dry strokes run over its edge."""
    a = np.arange(34) * 2 * np.pi / 34
    w = 1 + .05 * np.sin(2 * a + seed) + .045 * np.sin(3 * a + 2.1 * seed) + .02 * np.sin(5 * a)
    q = np.column_stack([x + np.cos(a) * w * rx, z + np.sin(a) * w * rz])
    p.shape(np.column_stack([q[:, 0], np.full(34, .010), q[:, 1]]), POOL[0], edge='16504F')
    for k, (dx, dz, w) in enumerate(((-.9, .70, .13), (-.55, .92, .11), (-1.05, -.45, .11), (-.4, -.90, .11))):
        p.drag((x + dx * rx, z + dz * rz), (x + dx * rx + rx * 1.35, z + dz * rz + .02), w * rz, '16504F', POOL[1], seed * 10 + k, .013, 4)
    for k, (dx, dz, L) in enumerate(((-.15, .62, .55), (.30, .80, .35), (.45, -.30, .30))):
        p.ink([(x + dx * rx, .016, z + dz * rz), (x + (dx + L) * rx, .016, z + dz * rz + .01)], (0, 1, 0), .026, seed * 10 + 5 + k, '5F938B', '2F6F6C', 2, 0.)


def roof():
    """The top of a tiled house in dark water: one slope broken open, a bare gable, a chimney, and a narrow boat made fast to the eaves."""
    p = Piece('plague', 'PlagueRoof', 31, True, DIM)
    water(p, .15, .20, 1.95, 1.35, 1)
    m = p.mark()
    H, D, L = 1.12, .82, 1.15
    slope = lambda s, t, out=0.: np.array([s, H * (1 - t) + .72 * out, D * t + .69 * out])         # s along the ridge, t from ridge to water
    up = unit(np.array([0, D, H]))
    r = np.random.RandomState(3)
    rows = 6
    for i in range(rows):
        t0, t1 = i / rows, (i + 1) / rows + .025
        xs = np.linspace(-L, L, 9)
        lift0, lift1 = .0, .030
        V = np.vstack([[slope(x, t0, lift0) for x in xs], [slope(x, t1, lift1) for x in xs], [slope(x, t1, -.01) for x in xs]])
        N = np.vstack([np.tile(up, (18, 1)), np.tile([0, -.3, 1.], (9, 1))])
        lev = .52 + .10 * noise(V, 5, 1.6, 2) + np.r_[np.full(9, .06), np.full(9, -.04), np.full(9, -.45)]
        p.add(V, N, ramp(TILE, lev), [q for k in (0, 9) for j in range(8) for q in ((k + j, k + 9 + j, k + 10 + j), (k + j, k + 10 + j, k + 1 + j))])
        for k in range(5):          # the joints between tiles, only some of them
            x = -L + .16 + (k + .5 * (i % 2) + r.uniform(-.1, .1)) * .44
            p.ink([slope(x, t0 + .02, .012), slope(x + .004, (t0 + t1) / 2, .022), slope(x, t1 - .01, .034)], up, .022 + .014 * (k % 2), i * 10 + k, dry=2 if k % 2 else 0, steps=4)
    edge = worn([(.12, .36), (.40, .30), (.62, .44), (.58, .70), (.32, .76), (.08, .60)], 1, .25)
    p.add([slope(.36, .53, .040), *[slope(*q, .040) for q in edge]], up, INK['plague'], [(0, 1 + (j + 1) % 12, 1 + j) for j in range(12)])
    for s in (.24, .42):
        p.ink([slope(s, .34, .05), slope(s, .72, .05)], up, .050, 80 + int(s * 10), T(OAK)[2], dry=0)
    p.add([slope(-L, 0), slope(L, 0), (L, 0, -D), (-L, 0, -D)], (0, D, -H), TILE[1], [(0, 1, 2), (0, 2, 3)])
    p.rope([(-L - .02, H + .02, .0, .045), (0, H + .02, .0, .045), (L + .02, H + .02, 0, .045)], .045, TILE[1:], 6, .5, twist=False)
    # gable of old boards, one small dark opening
    g = np.array([(L - .06, H - .03, 0), (L - .06, 0, D - .04), (L - .06, 0, -D + .04)])
    p.add(g, (1, .1, 0), np.stack([T(OAK)[1], T(OAK)[0], T(OAK)[0]]), [(0, 1, 2)])
    for z in (-.38, -.14, .12, .38):
        y1 = H * (1 - abs(z) / D) - .08
        p.ink([(L - .05, y1, z), (L - .05, y1 * .5, z + .004), (L - .05, .0, z)], (1, 0, .2), .034, 90 + int(z * 100), dry=2)
    p.add([(L - .045, .62, -.09), (L - .045, .62, .09), (L - .045, .34, .09), (L - .045, .34, -.09)], (1, 0, .2), INK['plague'], [(0, 1, 2), (0, 2, 3)])
    for s in (1, -1):
        p.plank((L, H / 2 - .02, s * D / 2), (.022, .030, np.hypot(H, D) / 2 + .02), (0, s * np.degrees(np.arctan2(H, D)), 0), T(OAK), .006, .1, '', 0)
    # chimney, plumb
    p.plank((-.62, 1.12, .06), (.15, .34, .13), None, STONE, .026, .2, '-y', 0)
    p.plank((-.62, 1.485, .06), (.19, .035, .17), None, STONE, .024, .2, '', 0)
    p.ink([(-.52, 1.42, .194), (-.54, 1.15, .194), (-.51, .92, .194)], (0, 0, 1), .060, 100, dry=3)
    p.ink([(-.76, 1.28, .194), (-.62, 1.27, .194), (-.50, 1.28, .194)], (0, 0, 1), .018, 101, dry=2)
    moss_run(p, -1.15, 1.1, lambda x: slope(x, .03, .065), 11, .42, .12, 2, up)
    moss_run(p, -1.1, 1.1, lambda x: slope(x, .80, .045), 11, .20, .26, 3, up)
    p.move(m, (-.25, -.02, -.12), (-24, 0, 0))
    # the boat: narrow, flat, dark
    m = p.mark()
    n = 9
    s = np.linspace(-1, 1, n)
    w, y = .20 * (1 - np.abs(s) ** 2.6), .17 + .07 * s ** 2
    wood = T(OAK)
    for d in (-1, 1):
        gun = np.column_stack([s * .86, y, d * w])
        low = np.column_stack([s * .74, np.full(n, .0), d * w * .72])
        inn = np.column_stack([s * .80, np.full(n, .05), d * w * .70])
        p.add(np.vstack([low, gun]), np.tile([0, .2, d], (2 * n, 1)), ramp(wood, np.r_[np.full(n, .10), np.full(n, .55)]), [q for j in range(n - 1) for q in ((j, j + 1, n + j + 1), (j, n + j + 1, n + j))])
        p.add(np.vstack([inn, gun]), np.tile([0, .5, -d], (2 * n, 1)), ramp(wood, np.r_[np.full(n, .05), np.full(n, .38)]), [q for j in range(n - 1) for q in ((j, j + 1, n + j + 1), (j, n + j + 1, n + j))])
        p.rope(np.column_stack([gun, np.full(n, .013)]), .013, wood[1:], 4, .3, caps=False, twist=False)
    inn = np.column_stack([s * .80, np.full(n, .05), w * .70])
    p.add(np.vstack([inn, inn * [1, 1, -1]]), (0, 1, 0), ramp(wood, np.full(2 * n, .12)), [q for j in range(n - 1) for q in ((j, j + 1, n + j + 1), (j, n + j + 1, n + j))])
    for x in (-.36, .34):
        p.plank((x, .135, 0), (.050, .010, .165), None, wood, .004, .1, '-y', 0)
    p.ink([(-.62, .10, .125), (-.05, .085, .185), (.55, .10, .140)], (0, .2, 1), .040, 1, dry=3)
    p.move(m, (1.02, -.015, .98), (12, 0, 0))
    eave = slope(.30, .80, .03) @ turned(-24, 0, 0).T + np.array([-.25, -.02, -.12])
    bow = np.array([-.80, .215, .0]) @ turned(12, 0, 0).T + np.array([1.02, -.015, .98])
    p.rope([(*bow, .012), (*((bow + eave) / 2 - [0, .02, 0]), .012), (*eave, .012)], .012, '3A3228 9A8A66', 4, .5, caps=False)
    return p.done()


def bed():
    """A plain wooden bed under a great root. The covers are still made; moss has taken the foot of it. Small blank paper slips are pinned along the root."""
    p = Piece('plague', 'PlagueBed', 32, sides=DIM)
    bark = np.stack([col(INK['plague']), col('2E3329'), col('57523F'), col('93886A')])
    roots = (((-1.62, -.03, .34, .06), (-1.30, .10, .06, .10), (-.92, .30, -.40, .13), (-.30, .42, -.58, .14), (.40, .40, -.60, .135), (1.00, .27, -.42, .12), (1.34, .10, .0, .09), (1.62, -.03, .42, .05)),
             ((-.75, .30, -.52, .09), (-1.15, .16, -.62, .08), (-1.65, -.02, -.52, .05)), ((.80, .30, -.52, .08), (1.20, .16, -.66, .075), (1.62, -.02, -.70, .045)))
    for q in roots:
        p.rope(q, .1, bark, 7, .24, caps=False, twist=False)
    P = np.array(roots[0])[:, :3]
    for k, (i0, i1, off, w) in enumerate(((0, 4, (.0, .25, .97), .075), (2, 6, (.0, .62, .78), .050), (3, 8, (.1, .05, 1.), .085), (1, 3, (.3, .7, .65), .035))):          # ink along the grain
        o = unit(np.array(off))
        q = P[i0:i1] + o * np.array(roots[0])[i0:i1, 3:] * .99
        p.ink(q, np.tile(o, (len(q), 1)), w, k, dry=4, lift=.012, steps=7)
    # bed
    wood = T(OAK)
    for x, h in ((-.86, .29), (.86, .20)):
        for z in (-.36, .36):
            p.plank((x, h, z), (.028, h, .028), None, wood, .006, .1, '-y', 0)
        p.plank((x, h + .06, 0), (.016, h - .12, .34), None, wood, .006, .1, '-y', 0)
        p.ink([(x + .017, h * 1.75, -.25), (x + .018, h * 1.72, .05), (x + .017, h * 1.75, .32)], (1, .2, .2), .030, 20 + int(x * 9), dry=3)
    p.plank((0, .155, .372), (.84, .050, .014), None, wood, .005, .1, '-y -z', 0)
    p.ink([(-.80, .150, .387), (-.1, .146, .387), (.72, .152, .387)], (0, 0, 1), .030, 24, dry=4)
    p.plank((0, .20, 0), (.83, .070, .345), None, LINEN, .03, .15, '-y -x +x', 0)
    k = Clay(.026, .05)          # the pillow, still pressed in
    k.block((-.63, .300, .0), (.135, .042, .235), .04).ball((-.625, .385, .0), (.085, .062, .115), .05, sign=-1)
    p.clay(k, 64, lambda v, n: ramp(LINEN, .62 + .34 * p.light(n) + .10 * k.crest(v)[0]))
    p.ink_on(k, [(-.74, .35, .19), (-.68, .33, .10)], .016, 30, dry=2)
    p.ink_on(k, [(-.52, .35, -.19), (-.57, .33, -.09)], .016, 29, dry=2)
    wool = np.stack([col('16261F'), col('2F4A3E'), col('4C6B59'), col('8FA585')])

    def cover(u, v):
        x, z = -.42 + u * 1.22, -.39 + v * .84
        d = np.maximum(np.abs(z) - .335, 0)
        y = .292 + .022 * np.sin(np.pi * np.clip(v, 0, 1)) - 1.7 * d - .012 * np.sin(u * 8 + v * 3) * (d <= 0)
        return np.stack([x, y, np.sign(z) * np.minimum(np.abs(z), .352 + d * .2)], -1)
    p.sheet(cover, 9, 7, lambda u, v, n: mix(ramp(wool, .50 + .36 * p.light(n) + .08 * noise(np.stack([u * 3, 0 * u, v * 2], -1), 4, 1.3, 2)), ramp(LINEN, .60 + .3 * p.light(n)), ((u < .11)).astype(float)))
    f = lambda u, v: cover(np.array(u), np.array(v)) + [0, .012, .004]
    p.ink([f(.13, .08), f(.125, .5), f(.13, .93)], (0, 1, 0), .028, 31, dry=3)
    p.ink([f(.18, .70), f(.40, .66), f(.62, .64)], (0, 1, 0), .030, 32, dry=4)
    p.ink([f(.17, .30), f(.36, .34), f(.52, .35)], (0, 1, 0), .022, 33, dry=3)
    p.ink([f(.24, .985), f(.52, .98), f(.80, .985)], (0, .4, 1), .034, 34, dry=4)
    # moss over the foot: strokes that creep up the cover
    for k, (z, L, w) in enumerate(((-.28, .62, .20), (-.12, .46, .18), (.04, .66, .20), (.19, .42, .17), (.31, .56, .15))):
        c = ramp(MOSS, np.array([.40 + .12 * (k % 3)]))[0]
        p.ink([(.83, .318, z), (.83 - L * .5, .334, z + .02), (.83 - L, .326, z - .01)], (0, 1, 0), w, 40 + k, c, ramp(MOSS, np.array([.80]))[0], 5, .010 + .003 * k, start=.9)
    moss_run(p, -.70, .86, lambda x: (x, .235, .372), 6, .20, .10, 4, (0, .2, 1))
    moss_run(p, -.95, 1.0, lambda x: (x, .50 - .14 * x * x, -.48 + .10 * x * x), 8, .26, .10, 5, (0, .4, 1))
    ridge = np.array(roots[0])[2:6]
    for k, (u0, u1, side, w) in enumerate(((.1, 1.5, .02, .11), (1.2, 2.7, -.03, .13), (.7, 1.9, .06, .08), (2.0, 2.95, .05, .09))):         # moss along its back
        u = np.linspace(u0, u1, 5)
        q = np.column_stack([np.interp(u, np.arange(4), ridge[:, a]) for a in range(4)])
        c = ramp(MOSS, np.array([.50 + .09 * (k % 3)]))[0]
        p.ink(q[:, :3] + np.column_stack([0 * u, q[:, 3] * 1.0, 0 * u + side]), (0, 1, .25), w, 90 + k, c, ramp(MOSS, np.array([.9]))[0], 4, .012, 7, start=.4)
    lock = p.mark()
    ridge = np.array(roots[0])
    for i, x in enumerate((-.74, -.52, -.24, .10, .36, .70)):          # slips pinned to the bark: small, all blank
        c = np.array([np.interp(x, ridge[:, 0], ridge[:, a]) for a in range(4)])
        n = unit(np.array([0, .62 + .1 * (i % 2), .78]))
        o, d = c[:3] + n * (c[3] + .016), unit(np.array([.06 * (-1) ** i, -.78, .62 + .1 * (i % 2)]))
        s = np.array([.036, 0, 0])
        q = np.array([o - s - d * .05, o + s - d * .05, o + s + d * .062, o - s + d * .062])
        p.add(q, (-.1, .8, .6), np.stack([LINEN[2], LINEN[2], LINEN[3], LINEN[3]]), [(0, 1, 2), (0, 2, 3)])
    p.calm(lock, .4)
    for k, (x0, x1, z) in enumerate(((-1.3, .6, .56), (-.5, 1.4, .66))):
        p.drag((x0, z), (x1, z + .02), .13, '2F5138', '4E7247', 70 + k)
    return p.done()


def steps():
    """Three broad stone steps going down into dark water, hollowed in the middle. Beside them a street lamp lies in the moss, unlit."""
    p = Piece('plague', 'PlagueSteps', 33, sides=DIM)
    water(p, -.10, .62, 1.25, .62, 1)
    for i, (y, z, w) in enumerate(((.36, -.46, .80), (.23, -.12, .84), (.10, .22, .88))):
        p.plank((-.10, y / 2, z), (w, y / 2, .19), None, STONE if i < 2 else STONE * [.80, .92, .90], .034, .2, '-y', 0)
        f = z + .191
        p.ink([(-.10 - w * .92, y - .025, f), (-.1, y - .030, f), (-.1 + w * .80, y - .024, f)], (0, .2, 1), .034, i, dry=4)
        p.ink([(-.62 + .1 * i, y + .001, z + .02), (-.12, y + .001, z + .03), (.40, y + .001, z + .02)], (0, 1, 0), .13, 10 + i, STONE[1] * .5 + STONE[2] * .5, STONE[2], 5, soft_in=True)          # worn by feet
    for i, (y, z, xs) in enumerate(((.36, -.46, (-.42, .22)), (.23, -.12, (-.16, .44)), (.10, .22, (-.52, .10)))):
        for k, x in enumerate(xs):
            p.ink([(x, y + .001, z - .16), (x + .004, y + .001, z + .02), (x, y + .001, z + .175)], (0, 1, 0), .022, 40 + 2 * i + k, dry=2)
            p.ink([(x, y - .012, z + .191), (x + .003, y - .12 + .04 * i, z + .191)], (0, 0, 1), .024, 50 + 2 * i + k, dry=2)
    p.crack((.46, .361, -.275), (.24, .361, -.62), (0, 1, 0), .040, 20)
    p.crack((.46, .345, -.268), (.42, .24, -.268), (0, 0, 1), .034, 21, fork=False)
    p.crack((-.66, .231, .065), (-.42, .231, -.20), (0, 1, 0), .034, 22)
    p.crack((-.66, .215, .072), (-.70, .11, .072), (0, 0, 1), .030, 23, fork=False)
    # what is left of the doorway: two short jambs
    for x in (-.96, .76):
        p.plank((x, .20, -.60), (.075, .24, .085), None, STONE, .028, .25, '-y', 0)
        p.ink([(x + .045, .42, -.514), (x + .040, .24, -.514), (x + .05, .04, -.514)], (0, 0, 1), .046, 30 + int(x * 5), dry=3)
    moss_run(p, -1.02, .84, lambda x: (x, .375, -.60), 9, .20, .22, 7, (0, 1, .3))
    moss_run(p, -.88, -.45, lambda x: (x, .365, -.275), 4, .22, .16, 8, (0, .3, 1))
    moss_run(p, .30, .74, lambda x: (x, .235, .065), 4, .20, .16, 9, (0, .3, 1))
    # the lamp: broken off and lying in the moss, so its whole outline shows; iron, four panes, a pointed lid
    iron = np.stack([col('0D1614'), col('1C2824'), col('34433D'), col('7C897A')])
    glass = np.stack([col('3E554B'), col('72897A'), col('A9B79C'), col('DCDFBF')])
    R, m, sq = turned(-20, 0, -90), p.mark(), np.pi / 4
    lit = lambda tone, base, k: lambda v, n: ramp(tone, base + k * p.light(n @ R.T))
    p.loft([(0, 0, 0, .030, .030), (0, .30, 0, .034, .034), (0, .50, 0, .036, .036), (0, .52, 0, .060, .060), (0, .56, 0, .060, .060), (0, .58, 0, .085, .085)], 8, lit(iron, .46, .46), start=True)
    k = p.mark()
    for a in range(4):          # each pane on its own, or the contact shade of its corners would fill it
        t = sq + np.array([a, a + 1]) * np.pi / 2
        q = np.array([(np.cos(u) * rr, y, np.sin(u) * rr) for rr, y in ((.105, .585), (.163, .855)) for u in t])
        w = t.mean()
        n = np.tile(unit(np.array([np.cos(w), -.15, np.sin(w)])), (4, 1))
        lev = .34 + .42 * p.light(n @ R.T) + np.array([-.06, .02, .06, .12])
        p.add(q, n, ramp(glass, lev), [(0, 2, 3), (0, 3, 1)])
    p.calm(k, .15)
    p.loft([(0, .86, 0, .195, .195), (0, .89, 0, .190, .190), (0, .97, 0, .085, .085), (0, .99, 0, .045, .045), (0, 1.03, 0, .040, .040), (0, 1.07, 0, .012, .012)], 4, lit(iron, .46, .46), seam=sq, start=True)
    for a in range(4):
        c, s = np.cos(sq + a * np.pi / 2), np.sin(sq + a * np.pi / 2)
        p.rope([(c * .107, .575, s * .107, .012), (c * .167, .865, s * .167, .012)], .012, iron, 4, .5, caps=False, twist=False)
    p.move(m, turn=(0, 0, -90)).move(m, turn=(-20, 0, 0)).move(m, (.98, .105, .02))
    d = R @ [0, 1., 0]
    base = np.array([.98, .105, .02])
    for t0, t1, off in ((.62, .84, .02), (.10, .46, .0)):
        q = np.array([base + d * t + [0, (.13 if t0 > .5 else .034), .02 + off] for t in np.linspace(t0, t1, 3)])
        p.ink(q, (0, 1, .3), .026, 40 + int(t0 * 10), dry=3)
    for k, (x0, x1, z) in enumerate(((1.00, 1.70, .16), (1.25, 2.05, .34), (-1.6, -.9, -.45), (-1.7, -1.0, -.25), (.95, 1.6, -.42))):
        p.drag((x0, z), (x1, z + .02), .15, '35583C', '557A4C', 70 + k, .016 + .002 * k)
    return p.done()


PIECES = (roof, bed, steps)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
