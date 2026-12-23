"""Swamp scenery with pieces of a sunken town: a roof with a boat, a bed between roots, steps that go down into the water, a gable front,
a bedside table, blankets between roots, a plank walk, a door in its frame.

    python3 art/scenery/plague.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, mix, noise, ramp, turned, unit, worn
from wild import slippers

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
        for k in range(4):          # the joints between tiles, only some of them
            x = -L + .16 + (k + .5 * (i % 2) + r.uniform(-.1, .1)) * .44
            p.ink([slope(x, t0 + .02, .012), slope(x + .004, (t0 + t1) / 2, .022), slope(x, t1 - .01, .034)], up, .022 + .014 * (k % 2), i * 10 + k, dry=2 if k % 2 else 0, steps=4)
    edge = worn([(.12, .36), (.40, .30), (.62, .44), (.58, .70), (.32, .76), (.08, .60)], 1, .25)
    p.add([slope(.36, .53, .040), *[slope(*q, .040) for q in edge]], up, INK['plague'], [(0, 1 + (j + 1) % 12, 1 + j) for j in range(12)])
    for s in (.24, .42):
        p.ink([slope(s, .34, .05), slope(s, .72, .05)], up, .050, 80 + int(s * 10), T(OAK)[2], dry=0)
    p.add([slope(-L, 0), slope(L, 0), (L, 0, -D), (-L, 0, -D)], (0, D, -H), TILE[1], [(0, 1, 2), (0, 2, 3)])
    p.rope([(-L - .02, H + .02, .0, .045), (0, H + .02, .0, .045), (L + .02, H + .02, 0, .045)], .045, TILE[1:], 5, .9, twist=False)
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
    p.ink([(-.62, .10, .125), (-.05, .085, .185), (.55, .10, .140)], (0, .2, 1), .040, 1, dry=2)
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
        p.rope(q, .1, bark, 6, .34, caps=False, twist=False)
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
    p.sheet(cover, 8, 6, lambda u, v, n: mix(ramp(wool, .50 + .36 * p.light(n) + .08 * noise(np.stack([u * 3, 0 * u, v * 2], -1), 4, 1.3, 2)), ramp(LINEN, .60 + .3 * p.light(n)), ((u < .11)).astype(float)))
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


FELT = np.stack([col('241E1A'), col('4A3D32'), col('75624D'), col('AD9A76')])
QUILT = dict(green=np.stack([col('16261F'), col('2F4A3E'), col('4C6B59'), col('8FA585')]), rust=np.stack([col('2A211B'), col('55402F'), col('80644A'), col('B79E74')]),
             pale=np.stack([col('3F4C47'), col('6E8075'), col('9DAE9A'), col('D0D6B4')]))


def slip(p, at, yaw, size=.055, tilt=0.):
    """A small paper slip with nothing on it."""
    R = turned(yaw, tilt)
    q = np.array([(-size, 0, -size * .62), (size, 0, -size * .62), (size, .004, size * .62), (-size, .002, size * .62)]) @ R.T + at
    m = p.mark()
    p.add(q, R @ [0, 1., 0], np.stack([LINEN[2], LINEN[3], LINEN[3], LINEN[2]]), [(0, 2, 1), (0, 3, 2)])
    p.calm(m, .4)


def gable():
    """The upper front of a narrow house, sunk to its windows and tipped a little. One shutter is closed, one hangs open; the sign over them is blank."""
    p = Piece('plague', 'PlagueGable', 34, True, DIM)
    water(p, .0, .46, 1.75, .62, 2)
    m = p.mark()
    f = .105
    wall = np.stack([col('3B4439'), col('6F7561'), col('9A9B7F'), col('CFC9A2')])
    face = lambda v, n: p.wash(col('A9A98C'), v, n, .24, 1.7, .40, .58)
    p.slab([(-1.02, -.15), (1.02, -.15), (1.02, .92), (.20, 1.74), (.16, 1.90), (-.16, 1.90), (-.20, 1.74), (-1.02, .92)], .20, face, .022, lambda v, n: ramp(STONE, .44 + .44 * p.light(n)))
    for s in (-1, 1):          # coping stones up both slopes
        a, b = np.array([s * 1.07, .90]), np.array([s * .20, 1.77])
        for k in range(3):
            c = a + (b - a) * (k + .5) / 3
            ang = np.degrees(np.arctan2(b[1] - a[1], b[0] - a[0]))
            p.plank((c[0], c[1], .0), (np.hypot(*(b - a)) / 6 - .006, .042, .15), (0, 0, ang if s < 0 else ang - 180), STONE, .018, .2, '-y', 0)
    p.plank((0, 1.93, 0), (.21, .045, .15), None, STONE, .018, .2, '-y', 0)
    dark = col(INK['plague'])
    quad = lambda x0, x1, y0, y1, z, c: p.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), c, [(0, 1, 2), (0, 2, 3)])
    wood = T(OAK)
    paintwork = np.stack([col('1F2F2A'), col('3A544A'), col('5D7C6B'), col('9DB08E')])
    for x in (-.48, .48):          # two windows
        quad(x - .19, x + .19, .30, .80, f + .004, dark)
        p.plank((x, .27, f + .03), (.25, .028, .05), None, STONE, .010, .15, '-y', 0)
        p.plank((x, .825, f + .012), (.23, .026, .020), None, wood, .006, .1, '-y', 0)
    quad(-.10, .10, 1.24, 1.50, f + .004, dark)          # the attic
    p.plank((0, 1.21, f + .025), (.15, .022, .040), None, STONE, .010, .15, '-y', 0)
    for x in (.385, .575):          # the closed shutter
        p.plank((x, .55, f + .024), (.090, .245, .012), None, paintwork, .006, .08, '-y -z', 0)
        for y in (.40, .55, .70):
            p.ink([(x - .070, y, f + .038), (x + .070, y + .004, f + .038)], (0, 0, 1), .016, int(x * 100 + y * 10), dry=2)
    for x, yaw in ((-.72, 62), (-.24, -46)):          # the open one, its leaves folded back
        q = p.mark()
        p.plank((0, 0, 0), (.090, .245, .012), None, paintwork, .006, .08, '-y -z', 0)
        p.ink([(-.05, .20, .014), (-.052, -.02, .014), (-.048, -.22, .014)], (0, 0, 1), .024, int(yaw) + 100, dry=2)
        p.move(q, turn=(-yaw, 0, 0)).move(q, (x, .55, f + .075))
    p.plank((0, 1.02, f + .02), (.40, .075, .016), None, wood, .008, .1, '-y -z', 0)          # a sign with nothing on it
    p.ink([(-.36, 1.05, f + .038), (0, 1.045, f + .038), (.33, 1.05, f + .038)], (0, 0, 1), .016, 40, dry=3)
    p.crack((.86, .90, f), (.70, .30, f), (0, 0, 1), .060, 41)
    p.crack((-.22, 1.70, f), (-.34, 1.18, f), (0, 0, 1), .050, 42)
    p.crack((-.96, .10, f), (-.80, .42, f), (0, 0, 1), .046, 43, fork=False)
    p.ink([(.96, .84, f + .003), (.975, .45, f + .003), (.96, .02, f + .003)], (0, 0, 1), .060, 44, dry=4)
    for k, (x, y, w) in enumerate(((.02, .62, .13), (.10, .50, .10), (-.05, .40, .12), (-.88, .74, .09), (-.90, .62, .08))):          # bricks where the plaster is gone
        p.plank((x, y, f - .002), (w * .8, .040, .010), None, np.stack([col('3A3027'), col('6A5240'), col('8E6F54'), col('B9A07A')]), .010, .3, '-y -z', 0)
    for k, x in enumerate((-.62, -.36, .70)):          # water stains under the sills
        p.ink([(x, .24, f + .002), (x + .01, .10, f + .002), (x, -.05, f + .002)], (0, 0, 1), .050, 50 + k, wall[1], wall[2], 3)
    moss_run(p, -1.0, -.24, lambda x: (x, 1.90 + (x + .16) * 1.0, .155), 5, .16, .10, 4, (0, .6, .8))
    moss_run(p, .55, 1.04, lambda x: (x, 1.90 - (x - .16) * 1.0, .155), 4, .22, .10, 5, (0, .6, .8))
    moss_run(p, -.72, -.24, lambda x: (x, .29, f + .085), 4, .22, .10, 6, (0, .4, 1))
    p.move(m, turn=(0, -5, -3)).move(m, (.0, -.02, -.05))
    p.ink([(-1.0, .020, .11), (0, .022, .13), (1.02, .020, .11)], (0, 1, .2), .050, 60, '7FAAA0', '2F6F6C', 4)          # where the water touches it
    for k, (x0, x1, z) in enumerate(((-1.9, -1.0, .95), (.7, 1.9, 1.02))):
        p.drag((x0, z), (x1, z + .02), .14, '35583C', '557A4C', 70 + k, .018)
    return p.done()


def table():
    """A small round bedside table in the moss with a burnt-down candle, a cup and a closed book. A pair of slippers stands beside it."""
    p = Piece('plague', 'PlagueTable', 35, sides=DIM)
    for k, (x0, x1, z, w) in enumerate(((-1.0, .5, .30, .20), (-.5, 1.1, .46, .16), (-.9, .2, -.30, .14))):
        p.drag((x0, z), (x1, z + .02), w, '2F5138', '4E7247', 70 + k, .011 + .002 * k)
    wood, x = T(OAK), -.20
    for a in (.5, 2.6, 4.7):          # three legs from one post
        c, s = np.cos(a), np.sin(a)
        p.rope([(x + c * .03, .16, s * .03, .026), (x + c * .15, .11, s * .15, .024), (x + c * .25, .0, s * .25, .018)], .02, wood, 5, .14, caps=False, twist=False)
    p.loft([(x, .10, 0, .034, .034), (x, .20, 0, .046, .046), (x, .30, 0, .030, .030), (x, .42, 0, .050, .050)], 8, lambda v, n: ramp(wood, .38 + .46 * p.light(n)), cap=False)
    top = lambda v, n: ramp(wood, .46 + .34 * p.light(n) + .10 * noise(v * [1, 1, 4], 3, 2.2, 2))
    p.loft([(x, .415, 0, .345, .345), (x, .425, 0, .360, .360), (x, .447, 0, .360, .360), (x, .455, 0, .350, .350)], 20, top, cap=False)
    a = np.arange(20) * np.pi / 10
    V = np.vstack([[x, .455, 0], np.column_stack([x + np.cos(a) * .35, np.full(20, .455), np.sin(a) * .35])])
    p.add(V, (0, 1, 0), top(V, np.tile([0, 1., 0], (21, 1))), [(0, 1 + (j + 1) % 20, 1 + j) for j in range(20)])
    for k, z in enumerate((-.13, .02, .17)):
        w = np.sqrt(.33 ** 2 - z * z)
        p.ink([(x - w, .456, z), (x, .456, z + .006), (x + w * .9, .456, z)][::(-1) ** k], (0, 1, 0), .014, 10 + k, dry=3)
    wax = lambda v, n: ramp(LINEN, .50 + .42 * p.light(n))          # the candle, burnt down on a saucer
    cx, cz = x - .15, -.10
    p.loft([(cx, .457, cz, .060, .060), (cx, .466, cz, .095, .095), (cx, .474, cz, .092, .092)], 11, lambda v, n: ramp(STONE, .46 + .42 * p.light(n)))
    p.loft([(cx, .474, cz, .052, .048), (cx, .490, cz, .040, .040), (cx + .004, .540, cz, .036, .036), (cx + .006, .552, cz, .022, .022)], 8, wax, .10, 3)
    p.stroke(np.array([(cx + .005, .552, cz), (cx + .008, .568, cz), (cx + .018, .584, cz)]), (0, .3, 1), .011, INK['plague'])
    p.ink([(cx + .034, .530, cz + .020), (cx + .044, .500, cz + .026), (cx + .050, .478, cz + .030)], (.6, .2, .8), .018, 20, LINEN[3], dry=0)
    p.lathe([(.034, .457, STONE[1]), (.050, .475, STONE[2]), (.054, .530, STONE[2]), (.057, .536, STONE[3]), (.047, .536, STONE[2]), (.044, .500, col('1E2A24')), (.044, .500, col('1E2A24')), (0, .500, col('24342C'))], 11, (x + .16, 0, -.13))
    p.rope([(x + .212, .522, -.12), (x + .245, .512, -.11), (x + .240, .480, -.11), (x + .206, .474, -.12)], .009, STONE, 4, .04, caps=False, twist=False)
    m = p.mark()          # the book, a blank slip between its pages
    cover = np.stack([col('1B2B2A'), col('2F4A47'), col('4C6C66'), col('8BA392')])
    p.plank((0, .030, 0), (.108, .022, .076), None, LINEN, .003, .1, '-y', 0)
    p.plank((0, .006, 0), (.116, .006, .084), None, cover, .003, .1, '-y', 0)
    p.plank((0, .058, 0), (.116, .007, .084), None, cover, .003, .1, '-y', 0)
    p.plank((-.116, .032, 0), (.007, .031, .084), None, cover, .003, .1, '-y', 0)
    p.add([(.03, .036, .080), (.066, .036, .080), (.068, .022, .150), (.032, .022, .150)], (0, .8, .5), LINEN[3], [(0, 2, 1), (0, 3, 2)])
    p.move(m, (x + .03, .457, .13), (-17, 0, 0))
    slippers(p, (.46, .014, .17), -62, FELT, size=1.25, apart=.078)
    # moss climbs one leg and lies on the edge of the top
    moss_run(p, x - .34, x - .10, lambda q: (q, .462, .02 + .30 * np.sqrt(max(0., 1 - ((q - x) / .36) ** 2))), 5, .22, .11, 3, (0, .5, .87))
    p.ink([(x - .06, .02, .30), (x - .05, .16, .20), (x - .04, .32, .08)], (0, .2, 1), .070, 30, MOSS[1], MOSS[2], 4, .02)
    p.ink([(x + .24, .012, .24), (x + .60, .012, .30), (x + .95, .012, .28)], (0, 1, 0), .10, 31, MOSS[1], MOSS[2], 5, .006)
    return p.done()


def blankets():
    """Three sleeping places side by side under a low root: a mattress, a pillow, a blanket drawn straight. Moss has begun at the foot of the second and reaches the pillow of the third."""
    p = Piece('plague', 'PlagueBlankets', 36, sides=DIM)
    bark = np.stack([col(INK['plague']), col('2E3329'), col('57523F'), col('93886A')])
    q = ((-1.90, -.03, .52, .05), (-1.80, .10, .10, .09), (-1.62, .19, -.42, .115), (-1.10, .22, -.86, .125), (-.20, .17, -1.0, .115), (.70, .12, -1.04, .095), (1.45, .06, -.92, .075), (1.95, -.03, -.62, .05))
    p.rope(q, .1, bark, 6, .36, caps=False, twist=False)
    Q = np.array(q)
    for k, (i0, i1, off, w) in enumerate(((1, 5, (.1, .30, .95), .075), (2, 6, (.0, .75, .66), .045), (4, 8, (.0, .35, .94), .060))):
        o = unit(np.array(off))
        p.ink(Q[i0:i1, :3] + o * Q[i0:i1, 3:] * .99, np.tile(o, (i1 - i0, 1)), w, k, dry=4, lift=.012)
    for i, (x, tone, yaw) in enumerate(((-1.00, 'rust', 3), (.02, 'pale', -2), (1.04, 'green', 1.5))):
        m, w, q = p.mark(), .33, QUILT[tone]
        p.plank((0, .040, .20), (w + .015, .042, .66), None, LINEN * .86, .022, .15, '-y', 0)

        def cover(u, v):
            d = np.maximum(np.abs(2 * u - 1) - .90, 0) / .10
            y = .100 + .016 * np.sin(np.pi * u) + .006 * np.sin(v * 8 + u * 3 + i) - .055 * d - .05 * np.maximum(v - .95, 0) / .05
            return np.stack([(2 * u - 1) * (w + .030), y, -.20 + v * 1.09], -1)
        p.sheet(cover, 5, 6, lambda u, v, n: mix(ramp(q, .54 + .36 * p.light(n) + .08 * noise(np.stack([u * 2, 0 * u, v * 3], -1), i, 1.4, 2)), ramp(LINEN, .66 + .3 * p.light(n)), (v < .14).astype(float)))
        k = Clay(.026, .05)
        k.block((0, .120, -.345), (.255, .042, .120), .042).ball((0, .135, -.345), (.18, .045, .085), .06)
        p.clay(k, 36, lambda v, n: ramp(LINEN, .66 + .30 * p.light(n)))
        p.ink_on(k, [(-.19, .15, -.29), (-.10, .16, -.31)], .016, 60 + i, dry=2).ink_on(k, [(.20, .15, -.40), (.11, .16, -.37)], .016, 63 + i, dry=2)
        f = lambda u, v: cover(np.array(u), np.array(v)) + [0, .008, .004]
        p.ink([f(.08, .155), f(.5, .158), f(.93, .155)], (0, 1, 0), .022, 10 * i, dry=3)
        p.ink([f(.66, .26), f(.62, .52), f(.64, .78)], (0, 1, 0), .030, 10 * i + 1, dry=4)
        p.ink([f(.30, .90), f(.34, .66), f(.32, .44)], (0, 1, 0), .022, 10 * i + 2, dry=3)
        for j, (dx, L) in enumerate((((), ((-.26, .30), (-.09, .46), (.10, .34), (.26, .42)), ((-.27, .86), (-.12, .72), (.05, .90), (.19, .78), (.30, .94))))[i]):          # moss creeps up from the foot
            c = ramp(MOSS, np.array([.40 + .12 * (j % 3)]))[0]
            p.ink([(dx, .118, .885), (dx + .015, .134, .885 - L * .5), (dx - .01, .130, .885 - L)], (0, 1, 0), .20, 40 + 10 * i + j, c, ramp(MOSS, np.array([.80]))[0], 4, .006 + .003 * j, 5, start=.9)
        p.move(m, (x, 0, .0), (yaw, 0, 0))
        if i:
            moss_run(p, x - .34, x + .36, lambda q: (q, .085, .90), 4, .14, .13, 50 + i, (0, .4, 1))
    slippers(p, (-1.02, .014, 1.10), -92, FELT, size=1.15, apart=.075)
    slip(p, (.06, .180, -.34), 12, .050)
    slip(p, (1.06, .180, -.34), -9, .050)
    moss_run(p, -1.5, .9, lambda t: (t, .34 - .07 * (t + .9) ** 2 / 1.6, -.86 - .10 * np.exp(-(t - .4) ** 2)), 7, .12, .12, 60, (0, .8, .6))
    for k, (x0, x1, z) in enumerate(((-1.8, -.2, 1.04), (.1, 1.7, 1.02))):
        p.drag((x0, z), (x1, z + .02), .13, '2F5138', '4E7247', 70 + k)
    return p.done()


def walk():
    """A narrow walk of planks over wet ground. One plank is gone, one has slipped into the water; moss lies along the edges."""
    p = Piece('plague', 'PlagueWalk', 37, sides=DIM)
    water(p, .1, .05, 1.75, .74, 4)
    wood = T(OAK)
    bend = lambda x: .10 * np.sin(x * .9)
    for s in (-1, 1):
        xs = np.linspace(-1.95, 1.95, 7)
        p.rope(np.column_stack([xs, np.full(7, .065), bend(xs) + s * .26]), .040, wood, 5, .4, twist=False)
    r = np.random.RandomState(6)
    for k in range(15):
        x = -1.86 + k * .266
        if k == 9:
            continue
        yaw = np.degrees(np.arctan(.09 * np.cos(x * .9))) * -1 + r.uniform(-3, 3)
        if k == 5:
            p.plank((x + .02, .045, bend(x) + .22), (.105, .016, .40), (yaw - 12, 16, 6), wood * .92, .008, .15, '-y', 0)
            continue
        p.plank((x, .118 + r.uniform(-.006, .006), bend(x) + r.uniform(-.03, .03)), (.108 + r.uniform(-.012, .008), .017, .42 + r.uniform(-.03, .03)), (yaw, 0, r.uniform(-1.5, 1.5)), wood * r.uniform(.90, 1.06), .008, .15, '-y', 0)
        if k % 2 == 0:
            p.ink([(x + r.uniform(-.05, .05), .137, bend(x) - .34), (x + .01, .137, bend(x)), (x + r.uniform(-.03, .03), .137, bend(x) + .33)][::(-1) ** (k // 2)], (0, 1, 0), .020, 10 + k, dry=2)
    for k, x in enumerate((-1.50, -.40, 1.20)):          # worn pale by feet
        p.ink([(x - .26, .139, bend(x) + .02), (x, .139, bend(x) + .03), (x + .26, .139, bend(x + .2) + .02)], (0, 1, 0), .17, 40 + k, wood[2], wood[2] * .5 + wood[3] * .5, 5, .003, soft_in=True)
    moss_run(p, -1.95, -.8, lambda x: (x, .130, bend(x) + .40), 6, .18, .13, 2, (0, .7, .7))
    moss_run(p, .75, 1.95, lambda x: (x, .130, bend(x) + .40), 6, .18, .13, 3, (0, .7, .7))
    moss_run(p, -1.2, .4, lambda x: (x, .140, bend(x) - .38), 6, .10, .12, 4, (0, 1, .1))
    slip(p, (.52, .142, .10), 24)
    slip(p, (1.02, .022, .66), -30, .05)
    for k, (x0, x1, z) in enumerate(((-2.3, -1.2, .74), (1.1, 2.3, .70), (-2.3, -1.4, -.55), (1.3, 2.3, -.52))):
        p.drag((x0, z), (x1, z + .02), .15, '35583C', '557A4C', 70 + k, .016)
    return p.done()


def door():
    """A front door standing in its frame with no house around it, a hand's breadth open. Blank slips stick out of the letter slot and lie on the step."""
    p = Piece('plague', 'PlagueDoor', 38, True, DIM)
    for k, (x0, x1, z) in enumerate(((-1.2, .5, .56), (-.5, 1.3, .68), (-1.3, -.5, .06), (.5, 1.3, .02))):
        p.drag((x0, z), (x1, z + .02), .16, '2F5138', '4E7247', 70 + k)
    wood = T(OAK)
    p.plank((0, .055, .12), (.66, .060, .30), None, STONE, .026, .2, '-y', 0)
    p.crack((-.44, .117, .42), (-.30, .117, -.06), (0, 1, 0), .034, 1)
    p.ink([(-.60, .100, .422), (0, .096, .422), (.60, .101, .422)], (0, .2, 1), .020, 2, dry=4)
    for s in (-1, 1):
        p.plank((s * .50, 1.00, -.04), (.072, .96, .085), None, wood, .014, .12, '-y', 0)
        p.ink([(s * .50 + .045, 1.88, .047), (s * .50 + .040, 1.0, .048), (s * .50 + .046, .16, .047)], (0, 0, 1), .044, 10 + s, dry=4)
    p.plank((0, 2.00, -.04), (.62, .075, .10), None, wood, .014, .12, '-y', 0)
    p.plank((0, 2.09, -.03), (.66, .020, .10), None, STONE, .010, .12, '-y', 0)
    p.ink([(-.58, 1.955, .062), (0, 1.95, .062), (.58, 1.957, .062)], (0, 0, 1), .026, 13, dry=4)
    p.add([(-.43, .115, -.30), (.43, .115, -.30), (.43, 1.70, -.30), (-.43, 1.70, -.30)], (0, 0, 1), INK['plague'], [(0, 1, 2), (0, 2, 3)])
    # the leaf, hinged on the left, faded paint
    m = p.mark()
    leaf = np.stack([col('27403A'), col('4C6E61'), col('7B9F8B'), col('BCD0A8')])
    p.plank((.415, .90, 0), (.415, .895, .022), None, leaf, .010, .08, '-y -z', 0)
    for y0, y1 in ((.14, .70), (1.00, 1.66)):          # its panels
        for x in (.225, .605):
            p.plank((x, (y0 + y1) / 2, .024), (.135, (y1 - y0) / 2, .010), None, leaf * .90, .012, .05, '-y -z', 0)
            p.ink([(x + .118, y1 - .02, .036), (x + .116, (y0 + y1) / 2, .036), (x + .118, y0 + .03, .036)], (0, 0, 1), .026, int(x * 50 + y0 * 10), dry=2)
    p.plank((.415, .85, .026), (.130, .030, .008), None, np.stack([col('2A2620'), col('5C5140'), col('8F8060'), col('CFC08C')]), .005, .05, '-y -z', 0)
    p.lathe([(.034, 0, '4A4232'), (.034, .012, '8F8060'), (.014, .020, '6B5F48'), (.030, .045, 'B5A677'), (.018, .062, 'D8CB98'), (0, .064, 'D8CB98')], 9, (.745, .84, .024), (0, 90, 0))
    lock = p.mark()
    for k, (x, dy, L) in enumerate(((.345, .004, .050), (.425, -.003, .075), (.49, .005, .042))):          # slips in the slot
        p.add([(x - .026, .852 + dy, .034), (x + .026, .852 + dy, .034), (x + .028, .838 + dy - L * .5, .034 + L), (x - .024, .838 + dy - L * .5, .034 + L)], (0, .8, .6), np.stack([LINEN[2], LINEN[2], LINEN[3], LINEN[3]]), [(0, 2, 1), (0, 3, 2)])
    p.calm(lock, .35)
    p.move(m, (-.42, .118, .02), (15, 0, 0))
    # a plate for a number, with none on it
    p.plank((.50, 1.42, .050), (.046, .058, .008), None, LINEN, .008, .1, '-y -z', 0)
    r = np.random.RandomState(4)
    for k in range(13):
        slip(p, (r.uniform(-.42, .50), .121 + .003 * k, r.uniform(.20, .38)) if k < 8 else (r.uniform(-.55, .75), .020 + .002 * k, r.uniform(.50, .74)), r.uniform(-60, 60), .054)
    moss_run(p, -.66, .30, lambda x: (x, 2.112, .06), 6, .26, .12, 2, (0, .5, .87))
    moss_run(p, -.70, -.30, lambda x: (x, .12, .41), 4, .12, .12, 3, (0, .6, .8))
    p.ink([(-.50, .10, .052), (-.52, .45, .052), (-.49, .85, .052)], (0, 0, 1), .10, 50, MOSS[1], MOSS[2], 4, .010)
    p.ink([(.54, .08, .052), (.52, .30, .052), (.54, .55, .052)], (0, 0, 1), .080, 51, MOSS[1], MOSS[2], 4, .010)
    return p.done()


PIECES = (roof, bed, steps, gable, table, blankets, walk, door)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
