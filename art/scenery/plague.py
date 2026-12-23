"""Swamp scenery with pieces of a sunken town: a roof with a boat, a bed between roots, steps that go down into the water, a house of posts and clay on old stone,
a bedside table, blankets between roots, a plank walk, a door in its frame, three floors one over the other, chimney tops.

    python3 art/scenery/plague.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from built import laid, panel, reed, shingles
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
CYPRESS = np.stack([col('2A2018'), col('54412F'), col('85694A'), col('BBA078')])
SHINGLE = np.stack([col('29241D'), col('564B3C'), col('8A7B62'), col('C0AE8A')])
CLAY_P = np.stack([col('3A2B20'), col('7A5F45'), col('B39270'), col('DEC49C')])
REED = np.stack([col('241C11'), col('5D4C2F'), col('9F8A5F'), col('CBB688'), col('E6D7AE')])
WET = np.stack([col('1C2F28'), col('3C5646'), col('5F7D5E'), col('93A87C')])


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
    down = unit(np.array([0, -H, D]))
    reed(p, slope, up, down, -L, L, (0, .55, .98), REED, 1, 50, .11)
    for k, (s, t0, t1) in enumerate(((-.90, .42, .66), (-.55, .72, .95), (-.20, .40, .64), (.86, .72, .94), (1.00, .40, .62))):
        p.ink([slope(s, t0, .122), slope(s + .008, (t0 + t1) / 2, .125), slope(s, t1, .122)], up, .022, k, dry=3)
    edge = worn([(.12, .36), (.40, .30), (.62, .44), (.58, .70), (.32, .76), (.08, .60)], 1, .25)
    p.add([slope(.36, .53, .128), *[slope(*q, .128) for q in edge]], up, INK['plague'], [(0, 1 + (j + 1) % 12, 1 + j) for j in range(12)])
    for s in (.24, .42):
        p.ink([slope(s, .33, .136), slope(s, .73, .136)], up, .050, 80 + int(s * 10), CYPRESS[2], dry=0)
    p.add([slope(-L, 0), slope(L, 0), (L, 0, -D), (-L, 0, -D)], (0, D, -H), REED[1], [(0, 1, 2), (0, 2, 3)])
    a = np.linspace(-.35, np.pi * .62, 5)          # the ridge: a saddle of sedge held by rods
    cap = lambda s, a, out=0.: np.array([s, H + .02 + (.16 + out) * np.cos(a), (.20 + out) * np.sin(a) * 1.1])
    V = np.array([cap(s, i) for i in a for s in np.linspace(-L - .03, L + .03, 7)])
    N = np.array([(0, np.cos(i), np.sin(i)) for i in a for _ in range(7)])
    p.add(V, N, ramp(REED * .92, .34 + .40 * p.light(N) + .06 * np.tile([1, -1, .5, -.6, 1, -.2, .4], 5)), [q for i in range(4) for j in range(6) for k in [i * 7 + j] for q in ((k, k + 7, k + 8), (k, k + 8, k + 1))])
    for i in (.55, 1.35):
        p.ink([cap(-L, i, .012), cap(0, i + .03, .012), cap(L, i, .012)], (0, np.cos(i), np.sin(i)), .026, 95 + int(i * 10), dry=0)
    # gable of old boards, one small dark opening
    g = np.array([(L - .06, H - .03, 0), (L - .06, 0, D - .04), (L - .06, 0, -D + .04)])
    p.add(g, (1, .1, 0), np.stack([T(OAK)[1], T(OAK)[0], T(OAK)[0]]), [(0, 1, 2)])
    for z in (-.38, -.14, .12, .38):
        y1 = H * (1 - abs(z) / D) - .08
        p.ink([(L - .05, y1, z), (L - .05, y1 * .5, z + .004), (L - .05, .0, z)], (1, 0, .2), .034, 90 + int(z * 100), dry=2)
    p.add([(L - .045, .62, -.09), (L - .045, .62, .09), (L - .045, .34, .09), (L - .045, .34, -.09)], (1, 0, .2), INK['plague'], [(0, 1, 2), (0, 2, 3)])
    for s in (1, -1):
        p.plank((L + .01, H / 2 + .02, s * D / 2), (.022, .045, np.hypot(H, D) / 2 + .02), (0, s * np.degrees(np.arctan2(H, D)), 0), T(OAK), .006, .1, '', 0)
    # chimney, plumb
    p.plank((-.62, 1.12, .06), (.15, .34, .13), None, STONE, .026, .2, '-y', 0)
    p.plank((-.62, 1.485, .06), (.19, .035, .17), None, STONE, .024, .2, '', 0)
    p.ink([(-.52, 1.42, .194), (-.54, 1.15, .194), (-.51, .92, .194)], (0, 0, 1), .060, 100, dry=3)
    p.ink([(-.76, 1.28, .194), (-.62, 1.27, .194), (-.50, 1.28, .194)], (0, 0, 1), .018, 101, dry=2)
    moss_run(p, -1.15, 1.1, lambda x: slope(x, .20, .130), 6, .22, .13, 2, up)
    moss_run(p, -1.1, 1.1, lambda x: slope(x, .88, .135), 7, .16, .20, 3, up)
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
    eave = slope(.30, .86, .12) @ turned(-24, 0, 0).T + np.array([-.25, -.02, -.12])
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
    """The end of a house in deep water. Below, old stone with a doorway almost under; on it newer posts, clay, and a wide low roof of split boards."""
    p = Piece('plague', 'PlagueGable', 34, True, DIM)
    water(p, .0, .30, 1.95, .85, 2)
    f, dark = .10, col(INK['plague'])
    quad = lambda x0, x1, y0, y1, z, c: p.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), c, [(0, 1, 2), (0, 2, 3)])
    wood, beam = CYPRESS, CYPRESS * .86
    # the old stone, broad blocks, a square doorway with one stone over it
    laid(p, lambda x, y, o: np.array([x, y - .06, f + .06 + o]), (-1.12, 1.12), (.17, .17, .20), STONE, 1, [(.02, .52, 0, .28)], (.26, .46), .036, .008, .50, lambda x, y: (.35 if y < .2 else .0, WET))
    quad(.03, .51, -.02, .30, f + .052, dark)
    p.plank((.27, .335, f + .08), (.36, .065, .06), None, STONE, .018, .2, '-y', 0)
    p.plank((0, .505, .02), (1.18, .045, .20), None, STONE, .018, .2, '-y -z', 0)          # the top of the old wall
    # new posts and clay
    y0, y1, X = .55, 1.10, (-.98, -.40, .22, .98)
    for i, (a, b) in enumerate(zip(X, X[1:])):
        if i == 1:
            quad(a, b, y0, y1, f - .03, dark)
            quad(a + .07, b - .07, y0 + .02, y1 - .06, f - .02, dark)
        else:
            panel(p, a, b, y0, y1, f - .02, CLAY_P, i, [(.52, .30), (.80, .22), (.93, .45), (.82, .72), (.58, .66), (.47, .48)] if i == 2 else None)
    for k, x in enumerate((-.13, .12)):          # a half door of boards, the upper half open
        p.plank((x - .085, y0 + .16, f + .005), (.118, .155, .016), None, wood, .006, .1, '-y -z', 0)
    p.plank((-.09, y0 + .26, f + .028), (.235, .022, .012), None, beam, .004, .1, '-y -z', 0)
    for x in X:
        p.plank((x, (y0 + y1) / 2, f + .01), (.052, (y1 - y0) / 2 + .02, .052), None, wood, .010, .15, '-y -z', 0)
    p.plank((0, y1 + .035, f + .01), (1.12, .042, .058), None, wood, .010, .15, '-y -z', 0)
    p.plank((0, y0 + .01, f + .02), (1.10, .030, .070), None, beam, .010, .15, '-y -z', 0)
    # the triangle over them: upright boards
    R, E = 1.70, 1.04          # ridge and eave
    top = lambda x: R - .10 - abs(x) * (R - E) / 1.34
    for k in range(9):
        x = -.88 + k * .22
        h = top(abs(x) + .10) - (y1 + .07)
        if h > .03 and k != 4:
            q = [(x - .105, y1 + .07, f - .01), (x + .105, y1 + .07, f - .01), (x + .105, top(x + .105), f - .01), (x - .105, top(x - .105), f - .01)]
            lev = .36 + .12 * ((k * 7) % 5) / 4
            p.add(q, (0, 0, 1), ramp(wood, np.array([lev - .10, lev - .10, lev + .06, lev + .06])), [(0, 1, 2), (0, 2, 3)])
    quad(-.11, .11, y1 + .07, y1 + .36, f - .012, dark)
    # the roof
    z0, z1 = f + .20, -1.10
    for s, gone in ((-1, {(2, 3)}), (1, {(3, 2), (4, 2)})):
        shingles(p, (s * 1.36, E, z1 if s < 0 else z0), (s * 1.36, E, z0 if s < 0 else z1), (0, R, z0 if s < 0 else z1), (0, R, z1 if s < 0 else z0), 5, 5, SHINGLE, 5 + s, gone)
        ang = np.degrees(np.arctan2(R - E, 1.36))
        p.plank((s * .69, (R + E) / 2 - .02, z0 + .012), (np.hypot(1.36, R - E) / 2 + .02, .042, .020), (0, 0, -s * ang), wood, .006, .1, '', 0)
        moss_run(p, z1 + .2, z0 - .1, lambda z, s=s: (s * 1.30, E + .065, z), 5, .16, .13, 60 + s, unit(np.array([s * (R - E), 1.36, 0])))
    p.rope([(0, R + .03, z1), (0, R + .035, -.4), (0, R + .03, z0 + .03)], .042, wood[1:], 6, .5, twist=False)
    # a jar chimney: clay pots, one in the other
    for k in range(3):
        p.lathe([(.105, 1.28 + k * .17, CLAY_P[1]), (.125, 1.42 + k * .17, CLAY_P[2]), (.130, 1.45 + k * .17, CLAY_P[3])] + ([(.092, 1.45 + k * .17, CLAY_P[2]), (.088, 1.37 + k * .17, dark), (0, 1.37 + k * .17, dark)] if k == 2 else []), 9, (.62, 0, -.62))
    moss_run(p, -1.08, 1.05, lambda x: (x, .56, f + .13), 5, .22, .09, 6, (0, .6, .8))
    p.ink([(-1.15, .020, f + .16), (0, .022, f + .19), (1.15, .020, f + .16)], (0, 1, .2), .050, 60, '7FAAA0', '2F6F6C', 4)          # where the water touches it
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


def floors():
    """The corner of an old stone house, cut open: three floors, one laid over the other as the ground came up. The doorway behind is now low; a chair stands on the newest floor."""
    p = Piece('plague', 'PlagueFloors', 39, True, DIM)
    water(p, .05, .92, 1.75, .42, 2)
    zb, wood = -.86, CYPRESS
    face = lambda x0, x1, y0, y1, z, c: p.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), c, [(0, 1, 2), (0, 2, 3)])
    moor = [ramp(np.stack([col('1B1F1A'), col('2F342A'), col('474A38')]), np.array([k]))[0] for k in (.1, .1, .6, .6)]
    # the wall, only the part above the newest floor
    laid(p, lambda x, y, o: np.array([x, y + .60, zb + o]), lambda y: (-1.34, 1.34 - max(0, y - .35) * .9), (.20, .20, .20, .18, .16), STONE, 1, [(.02, .66, 0, .50)], (.40, .66), .040, .009, .52, lambda x, y: (.18, WET))
    face(.0, .68, .60, 1.12, zb - .03, INK['plague'])
    p.plank((.34, 1.155, zb + .03), (.46, .065, .07), None, STONE, .020, .2, '-z', 0)
    # floors from old to new: height, front edge, back edge
    for x, w in ((-.97, .35), (-.26, .35), (.45, .35), (1.05, .25)):          # the first: broad stone tiles, half under water
        p.plank((x, .030, .74), (w - .010, .032, .20), (0, 0, (x * 7) % 2 - 1), STONE, .012, .3, '-y -z', 0)
    face(-1.30, 1.30, .03, .32, .53, moor)          # what came up in between
    face(-1.30, 1.30, .30, .61, .07, moor)
    for i, (y, z0, z1, tone) in enumerate(((.305, .02, .56, wood * .84), (.600, zb - .02, .10, wood * 1.06))):
        n = 2 if i == 0 else 4
        for k in range(n):
            z = z1 - (z1 - z0) * (k + .5) / n
            a, b = -1.30 + .06 * ((k * 3) % 4) / 3, 1.28 - .10 * ((k * 5) % 3) / 2 - (.34 if i == 0 and k == 0 else 0)
            p.plank(((a + b) / 2, y + .024, z), ((b - a) / 2, .024, (z1 - z0) / n / 2 - .008), None, tone, .010, .3, '-y -z', 0)
        for x in (-.85, .80):          # beam ends under it
            p.plank((x, y - .045, z1 - .06), (.055, .045, .07), None, tone * .8, .012, .3, '-z +y', 0)
    for h, half, z, d in ((.82, .16, -.38, .50), (.47, .24, .34, .26), (.13, .13, .76, .20)):          # what is left of the side wall
        p.plank((-1.43, h - half, z), (.115, half, d), None, STONE * .94, .026, .4, '-y -z', 0)
    for y, z0, z1 in ((.604, zb - .04, .08), (.309, .0, .54)):          # the dark under the boards
        p.add([(-1.34, y, z0), (1.27, y, z0), (1.27, y, z1), (-1.34, y, z1)], (0, 1, 0), INK['plague'], [(0, 2, 1), (0, 3, 2)])
    p.ink([(-1.1, .632, -.10), (-.2, .632, -.10), (.4, .632, -.10)], (0, 1, 0), .022, 3, dry=3)
    # on the first floor a jar left behind, on the second a low stool on its side
    m = p.mark()
    p.lathe([(.060, 0, CLAY_P[1]), (.115, .10, CLAY_P[2]), (.120, .18, CLAY_P[2]), (.070, .27, CLAY_P[2]), (.078, .30, CLAY_P[3]), (.050, .30, CLAY_P[1]), (0, .26, INK['plague'])], 8)
    p.move(m, turn=(0, 0, 82)).move(m, (-.42, .165, .76), (24, 0, 0))
    m = p.mark()
    p.plank((0, .17, 0), (.15, .018, .11), None, wood, .008, .3, '', 0)
    for x in (-.11, .11):
        p.plank((x, .085, 0), (.018, .085, .09), None, wood * .85, .006, .2, '-y +y', 0)
    p.move(m, turn=(0, 90, 0)).move(m, (.74, .44, .22), (-16, 0, 0))
    # on the newest a chair with a folded blanket
    m = p.mark()
    for x in (-.15, .15):
        p.plank((x, .13, .13), (.020, .13, .020), None, wood, .006, .1, '-y -z', 0)
        p.plank((x, .30, -.14), (.020, .30, .020), (0, -5, 0), wood, .006, .1, '-y -z', 0)
    p.plank((0, .27, 0), (.18, .018, .165), None, wood * 1.08, .008, .2, '-y', 0)
    for y in (.44, .55):
        p.plank((0, y, -.155), (.15, .028, .012), None, wood * 1.08, .006, .2, '-y -z', 0)
    p.plank((.0, .315, .01), (.145, .030, .12), (4, 0, 0), QUILT['green'], .018, .5, '-y', 0)
    p.move(m, (-.72, .645, -.42), (22, 0, 0))
    moss_run(p, -1.3, .9, lambda x: (x, .335, .575), 6, .20, .10, 5)
    moss_run(p, -1.30, -.4, lambda x: (x, 1.555, zb + .03), 4, .26, .12, 7)
    return p.done()


def chimneys():
    """Three chimney tops in still water, each built in another way. A plank lies from one to the next; on one a bird has begun a nest."""
    p = Piece('plague', 'PlagueChimneys', 40, True, DIM)
    water(p, .0, .05, 1.75, .95, 4)
    dark = col(INK['plague'])
    hole = lambda x, z, w, d, y: p.add([(x - w, y, z - d), (x + w, y, z - d), (x + w, y, z + d), (x - w, y, z + d)], (0, 1, 0), dark, [(0, 2, 1), (0, 3, 2)])
    # laid stone, square
    x, z = -1.02, -.10
    for k, (h, w) in enumerate(((.20, .24), (.18, .235), (.17, .23))):
        y = (0, .20, .38)[k]
        p.plank((x - .115 * (-1) ** k, y + h / 2 - .02, z), (w / 2 + .012 * k, h / 2 - .004, .20), (0, 0, 0), STONE if k else WET, .018, .4, '-y', 0)
        p.plank((x + .120 * (-1) ** k, y + h / 2 - .02, z), (w / 2 - .012 * k, h / 2 - .004, .20), (0, 0, 0), STONE * (.93 + .05 * k), .018, .4, '-y', 0)
    for s in (-1, 1):
        p.plank((x + s * .20, .565, z), (.075, .035, .25), None, STONE, .018, .3, '-y', 0)
        p.plank((x, .565, z + s * .195), (.14, .035, .055), None, STONE, .018, .3, '-y', 0)
    hole(x, z, .13, .14, .56)
    # clay pots, one in the other, a little out of plumb
    m = p.mark()
    for k in range(4):
        y = -.03 + k * .20
        rows = [(.150, y, CLAY_P[1]), (.175, y + .16, CLAY_P[2]), (.188, y + .20, CLAY_P[3])]
        if k == 3:
            rows += [(.150, y + .20, CLAY_P[2]), (.140, y + .10, dark), (0, y + .10, dark)]
        p.lathe(rows, 11, (0, 0, 0))
    p.ink([(.05, .70, .182), (.08, .52, .175), (.05, .36, .178)], (.2, 0, 1), .034, 11, dry=2)
    p.move(m, turn=(0, 3, -6)).move(m, (.06, 0, -.46))
    # posts and clay, broad, with the plaster half gone
    x, z = 1.04, .12
    for a in (-1, 1):
        for b in (-1, 1):
            p.plank((x + a * .25, .27, z + b * .19), (.035, .30, .035), None, CYPRESS, .010, .3, '-y', 0)
    panel(p, x - .22, x + .22, -.02, .50, z + .20, CLAY_P, 3, [(.30, .40), (.62, .32), (.80, .58), (.60, .80), (.34, .72)])
    p.plank((x, .52, z), (.31, .030, .25), None, CLAY_P, .016, .4, '-y', 0)
    hole(x, z, .15, .11, .553)
    a = np.linspace(0, 2 * np.pi, 12)          # the nest on its rim
    for k in range(3):
        p.rope(np.column_stack([x - .10 + np.cos(a + k) * (.135 - .02 * k), np.full(12, .575 + .022 * k), z + .02 + np.sin(a + k) * (.115 - .02 * k)]), .018, CYPRESS * (.8 + .15 * k), 4, .12, .012, caps=False, twist=False)
    # the plank between them
    p.plank((-.02, .615, .02), (1.02, .020, .085), (-2, 0, -1), CYPRESS * 1.08, .010, .3, '-y', 0)
    p.ink([(-.85, .640, .0), (-.1, .637, .01), (.7, .633, .03)], (0, 1, 0), .020, 12, dry=3)
    moss_run(p, -1.27, -.78, lambda q: (q, .610, .155), 3, .26, .12, 8)
    moss_run(p, .80, 1.30, lambda q: (q, .10, .345), 3, .10, .12, 9)
    for k, (cx, cz, w) in enumerate(((-1.02, .14, .34), (.06, -.26, .26), (1.04, .36, .36))):
        p.ink([(cx - w, .019, cz), (cx, .019, cz + .035), (cx + w, .019, cz)], (0, 1, 0), .036, 20 + k, '7FAAA0', '2F6F6C', 3)
    return p.done()


PIECES = (roof, bed, steps, gable, table, blankets, walk, door, floors, chimneys)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
