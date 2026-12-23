"""Desert and marble scenery: worn mats with sandals, tall water jars half in the sand, long cloths in the wind, a sun of twigs,
sandals in a row, a noon line, a well curb, walking staffs at a low wall, a floor of small stones, a gate of two piers.

    python3 art/scenery/holy.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Piece, col, mix, noise, ramp, turned, unit, worn

WARM = (1.10, 1.07, 1.0)
T = lambda c, **k: tones('holy', c, **k)
BONE_H, WINE, TURQ = THINGS['holy']
OAK = '6E5A48'
CLOTHS = dict(wine=np.stack([col('2A1518'), col('4A262A'), col('6B363A'), col('A2705F')]),
              deep=np.stack([col('12292C'), col('24403F'), col('3A605D'), col('86998A')]),
              bone=np.stack([col('5C5148'), col('958875'), col('CBBEA4'), col('EFE3C8')]),
              dark=np.stack([col('1D1917'), col('37302C'), col('574D45'), col('9A8870')]))
CLAY_H = np.stack([col('2E1D17'), col('63402E'), col('96644A'), col('D09D74')])
MARBLES = np.stack([col('6F665C'), col('A89D8D'), col('D6CCBA'), col('F1E8D6')])
SAND_LOW = ('CDA468', 'E0B977')


def blown(p, strokes, y=.014):
    """Sand the wind has laid over a thing: pale dry strokes (x0, x1, z, width, height)."""
    for k, (x0, x1, z, w, h) in enumerate(strokes):
        p.drag((x0, z), (x1, z + .03), w, 'E9CB92', 'DDB473', 200 + k, max(y + .002 * k, h), 5)


def sandal(p, x, z, yaw, size=.27):
    """A flat leather sole with one strap."""
    q = np.array([(.0, .50), (.15, .42), (.20, .22), (.14, -.05), (.15, -.32), (.07, -.48), (-.07, -.48), (-.14, -.32), (-.12, -.05), (-.17, .22), (-.12, .42)]) * size
    m = p.mark()
    p.slab(q, .026, lambda v, n: ramp(T('6E5240'), .55 + .8 * v[:, 1]), .006)
    p.move(m, turn=(0, -90, 0)).move(m, (0, .013, 0))
    for zz, h in ((-.20, .040), (.16, .030)):
        t = np.linspace(-1, 1, 5)
        p.ink(np.column_stack([t * .17 * size, .020 + h * np.sqrt(1 - .96 * t * t), np.full(5, zz * size)]), np.column_stack([t * .8, 1 - .4 * abs(t), 0 * t + .3]), .030, int(abs(zz) * 100), dry=0, lift=.004)
    p.move(m, (x, 0, z), (yaw, 0, 0))


def mats():
    """Three worn mats side by side, two in use and one rolled up. A short robed shadow is woven into each. Sand has crept over a corner."""
    p = Piece('holy', 'HolyMats', 21, sides=WARM)
    r = np.random.RandomState(8)
    for i, (x0, yaw, ground, band) in enumerate(((-.62, -2, 'wine', 'bone'), (.38, 1.5, 'deep', 'bone'))):
        g, b = CLOTHS[ground], CLOTHS[band]
        m = p.mark()
        W, L = .36, .64
        top = lambda u, v: np.stack([(u - .5) * 2 * W, .020 + .006 * np.sin(u * 5 + v * 9 + i * 2), (v - .5) * 2 * L], -1)

        def paint(u, v, n):
            row = np.minimum(np.floor(v * 15), 14 - np.floor(v * 15))
            c = ramp(g, .56 + .10 * np.sin(v * 5 + i) + .10 * noise(np.stack([u * 2, 0 * u, v * 3], -1), i, 1.6, 2))
            c = mix(c, ramp(b, .50 + .12 * noise(np.stack([u * 3, 0 * u, v * 5], -1), i + 5, 1.6, 2)), (row == 1).astype(float))          # one band across each end, no frame
            c = mix(c, ramp(b, .34 + 0 * u), (row == 3).astype(float) * .55)
            return c
        p.sheet(top, 9, 15, paint, crisp=True)
        # the woven shadow: short, broad, falling from the near edge a little to one side
        lean = lambda x, z: (x + (.54 - z) * .20, z)
        half = ((.165, .54), (.140, .36), (.112, .18), (.094, .08), (.070, .030), (.036, .008), (.044, -.030), (.040, -.070), (.022, -.098))
        q = np.array([lean(*xz) for xz in (*half, *((-x, z) for x, z in half[::-1]))])
        p.shape(q, mix(col(INK['holy']), g[0], .35), .034)
        # frayed ends, worn folds
        for s in (-1, 1):
            for k in range(17):
                x = -W + .015 + k * (2 * W - .03) / 16
                p.add([(x - .008, .020, s * L), (x + .008, .020, s * L), (x + r.uniform(-.012, .016), .008, s * (L + r.uniform(.05, .10)))], (0, 1, 0), b[1] if k % 3 else b[2], [(0, 1, 2)])
        p.ink([(-W + .01, .032, L - .13 + .02 * i), (-.12, .034, L - .10), (.10, .032, L - .09)], (0, 1, 0), .024, i, dry=4)
        p.ink([(W - .02, .030, -L + .05), (W - .012, .030, 0), (W - .02, .030, L - .1)], (0, 1, 0), .030, 5 + i, dry=3)
        p.move(m, (x0, 0, 0), (yaw, 0, 0))
        for s in (-1, 1):
            sandal(p, x0 + s * .075 + .01, L + .28 + .015 * s, yaw + 2 * s)
    # the third, rolled
    m = p.mark()
    bone = CLOTHS['bone']
    p.loft([(0, 0, 0, .088, .088), (0, .30, 0, .092, .090), (0, .72, 0, .088, .088)], 11, lambda v, n: ramp(bone, .46 + .40 * p.light(n @ turned(0, 0, 90).T)), cap=True, start=True)
    p.move(m, turn=(0, 0, 90))
    p.move(m, (1.62, .086, -.05), (76, 0, 0))
    a = np.radians(76)
    c0, d = np.array([1.62, .086, -.05]), np.array([-np.cos(a), 0, np.sin(a)])
    for k, t in enumerate((.16, .54)):
        th = np.linspace(-.5, 2.0, 7)
        n = np.array([np.sin(a), 0, np.cos(a)])[None] * np.cos(th)[:, None] + np.array([0, 1., 0])[None] * np.sin(th)[:, None]
        p.ink(c0 + d * t + n * .092, n, .032, 30 + k, colour=col('54222A'), dry=0, lift=.003)
    blown(p, ((-1.7, -.52, -.52, .26, .046), (-1.6, -.30, -.66, .20, .050), (-1.5, -.74, -.34, .16, .044), (.55, 1.9, .30, .12, 0)))
    p.drag((-1.5, .56), (-.2, .60), .14, *SAND_LOW, 3)
    return p.done()


def jar(p, high, wide, seed, tone=CLAY_H, broken=False):
    """A tall storage jar with a narrow foot and a plain neck, standing at the origin."""
    prof = np.array([(.26, 0), (.44, .10), (.80, .34), (1., .58), (.94, .74), (.62, .87), (.40, .92), (.40, .965), (.50, 1.)])
    if broken:
        prof = prof[:6]
    else:          # one calm curve from foot to shoulder
        from scipy.interpolate import PchipInterpolator
        y = np.r_[0, .08, .20, .34, .47, .58, .68, .78, .87, .94, 1.]
        prof = np.column_stack([PchipInterpolator(prof[:, 1], prof[:, 0])(y), y])
    rings = [(0, y * high, 0, q * wide, q * wide) for q, y in prof]
    at = p.loft(rings, 12, lambda v, n: ramp(tone, .42 + .44 * p.light(n) + .08 * noise(v, seed, 3., 1)), cap=False)
    if not broken:
        p.lathe([(.50 * wide, high, tone[3]), (.36 * wide, high * .995, tone[1]), (.30 * wide, high * .93, col(INK['holy'])), (0, high * .93, col(INK['holy']))], 12)
    A = np.radians
    for k, (a0, t0, t1, w) in enumerate(((60, *((7.6, 2.) if not broken else (5.2, 1.2)), .070), (98, *((6.8, 3.) if not broken else (4.6, 2.)), .036), (30, *((6.2, 1.2) if not broken else (4.2, .6)), .050))):
        t = np.linspace(t0, t1, 5) if not broken else np.linspace(min(t0, 4.6), t1, 5)
        o = at(t, np.full(5, A(a0)), .008)
        p.ink(o[0], o[1], w * wide / .2, seed * 9 + k, dry=3)


def water():
    """Tall clay jars half sunk in the sand beside a worn marble step with four small bowls turned over on it. One jar lies broken."""
    p = Piece('holy', 'HolyWater', 22, sides=WARM)
    for x, z, h, w, yaw, sink, tone in ((-.74, -.10, .66, .185, 0, .05, CLAY_H), (-.34, -.16, .60, .165, 60, .06, np.stack([col('26211E'), col('4C443E'), col('786C60'), col('BCA98C')]))):
        m = p.mark()
        jar(p, h, w, int(h * 100), tone)
        p.move(m, (x, -sink, z))
    m = p.mark()
    jar(p, .56, .165, 7, CLAY_H, True)
    p.move(m, turn=(0, 0, -82)).move(m, (-1.02, .10, .34), (-24, 0, 0))
    # the step
    p.plank((.52, .07, -.10), (.62, .09, .26), None, MARBLES, .030, .25, '-y', 0)
    p.plank((.60, .20, -.20), (.50, .045, .16), None, MARBLES, .024, .25, '-y', 0)
    f = .162
    p.crack((.90, .155, f), (.83, -.01, f), (0, 0, 1), .036, 1)
    p.crack((.02, .155, f), (.08, .0, f), (0, 0, 1), .030, 2, fork=False)
    p.crack((.90, .161, .155), (1.02, .161, -.03), (0, 1, 0), .030, 6)
    p.ink([(-.06, .150, f), (.30, .147, f), (.70, .150, f)], (0, .3, 1), .016, 3, dry=3)
    p.crack((.76, .246, -.045), (.84, .246, -.34), (0, 1, 0), .028, 4)
    p.ink([(.12, .185, -.036), (.45, .178, -.036), (.98, .186, -.036)], (0, 0, 1), .024, 5, dry=3)
    for i, x in enumerate((.26, .44, .62, .96)):
        q = CLAY_H if i % 2 else CLOTHS['bone']
        p.loft([(x, .245, -.20, .066, .066), (x, .275, -.20, .058, .058), (x, .300, -.20, .036, .036), (x, .306, -.20, .026, .026)], 7, lambda v, n, q=q: ramp(q, .46 + .44 * p.light(n)))
        p.ink([(x + .034, .296, -.170), (x + .046, .272, -.155), (x + .050, .248, -.150)], (.6, .2, .8), .018, 20 + i, dry=0)
    p.drag((.10, .34), (1.15, .38), .22, '9E7C50', SAND_LOW[1], 6)          # where water ran
    p.drag((.35, .30), (1.0, .32), .10, '7E6446', '9E7C50', 7, .014)
    blown(p, ((-1.35, -.05, .02, .24, 0), (-1.75, -.45, .42, .18, 0), (-.95, .30, -.02, .16, .05), (.85, 1.6, .17, .14, .03)))
    return p.done()


def cloths():
    """Four long cloths on a line between two straight poles; the wind holds them out flat and has worn their ends to threads."""
    p = Piece('holy', 'HolyCloths', 23, True, WARM)
    wood = T(OAK)
    for i, x in enumerate((-1.50, 1.50)):
        p.rope([(x, -.02, 0, .046), (x, 1.0, 0, .040), (x, 2.04, 0, .034)], .04, wood, 6, .5, twist=False)
        p.ink([(x + .034, 1.9, .034), (x + .038, 1.1, .036), (x + .042, .2, .038)], (.7, 0, .7), .040, i, dry=3)
        p.plank((x, .05, 0), (.20, .07, .17), (5, 0, 0), MARBLES, .034, .3, '-y', 0)
        p.crack((x - .06, .122, .172), (x - .02, .0, .176), (0, 0, 1), .030, 4 + i, fork=False)
    sag = lambda x: 1.94 - .12 * (1 - (x / 1.5) ** 2)
    xs = np.linspace(-1.5, 1.5, 7)
    p.rope(np.column_stack([xs, sag(xs), 0 * xs]), .012, '2B2421 7A6650', 4, .5, twist=False)
    for k, (x, w, L, name) in enumerate(((-1.30, .34, 1.00, 'wine'), (-.62, .32, .80, 'bone'), (.10, .34, 1.12, 'deep'), (.82, .30, .74, 'bone'))):
        tone, ph = CLOTHS[name], k * 1.7

        def fn(u, v, x=x, w=w, L=L, ph=ph):
            b = v ** 1.25
            sway = np.sin(v * 5.2 + ph + u * .8)
            return np.stack([x + u * w * (1 - .10 * v) + .62 * L * b,
                             sag(x + u * w) - L * v * (.95 - .42 * b) + .045 * sway * v,
                             .02 + .30 * L * b + .075 * np.sin(u * 5.5 + v * 3.2 + ph) * (.2 + v)], -1)
        p.sheet(fn, 6, 9, lambda u, v, n, tone=tone, ph=ph: ramp(tone, .60 + .34 * p.light(n * np.sign(n[:, 2:3] + 1e-9)) + .12 * np.sin(u * 5.5 + v * 3.2 + ph)))
        f = lambda u, v: fn(np.array(u), np.array(v))
        for j, (u, v0, v1, wd) in enumerate(((.90, .04, .97, .052), (.42, .30, 1., .034), (.12, .02, .50, .024))):
            v = np.linspace(v0, v1, 5)
            q = np.array([f(u - .06 * np.sin(vv * 3), vv) for vv in v])
            p.ink(q + [0, .006, .012], (0, .45, .9), wd, 10 * k + j, dry=4)
        for j in range(17):          # the end, worn to threads
            u = (j + .5) / 17
            a, b, d = f(u - .020, .995), f(u + .020, .995), f(u, 1.) - f(u, .92)
            p.add([a, b, (a + b) / 2 + d * (.45 + .9 * ((j * .618) % 1)) + [0, -.012, 0]], (0, .4, 1), tone[1 + j % 2], [(0, 1, 2)])
        # its hem, sewn round the line
        hx = np.linspace(x - .01, x + w + .01, 3)
        p.rope(np.column_stack([hx, sag(hx), 0 * hx]), .024, tone[1:], 6, .5, twist=False)
    p.drag((-1.5, .34), (.9, .40), .16, *SAND_LOW, 60)
    return p.done()


STRAW = np.stack([col('5A4330'), col('937148'), col('CBA468'), col('F0D9A0')])


def straw_sun(p, seed, radius=.36, count=40, broken=()):
    """A flat round of coiled straw with straight twigs standing out all round. Lies at the origin, face up."""
    r = np.random.RandomState(seed)
    for k in range(count):          # twigs, tucked under the coil; blunt, of nearly one length
        if k in broken:
            continue
        a = 2 * np.pi * k / count + r.uniform(-.04, .04)
        d, e = np.array([np.cos(a), 0, np.sin(a)]), np.array([-np.sin(a), 0, np.cos(a)])
        L, b = radius * (1.50 if k % 3 else 1.36) * r.uniform(.95, 1.05), r.uniform(-.018, .018)
        w = e * r.uniform(.0085, .0125)
        q = [d * radius * .80 + [0, .022, 0], d * (radius + L) / 2 + e * b * .6 + [0, .020, 0], d * L + e * b + [0, .012, 0]]
        p.add([q[0] - w, q[0] + w, q[1] - w, q[1] + w, q[2] - w, q[2] + w], (0, 1, 0), ramp(STRAW, np.array([.34, .34, .60, .60, .84, .84]) + r.uniform(-.12, .10)), [(0, 3, 1), (0, 2, 3), (2, 5, 3), (2, 4, 5)])
    n = 24
    a = np.arange(n) * 2 * np.pi / n
    rows = [(1., .008, .20), (1., .034, .44), (.90, .050, .80), (.80, .040, .34), (.70, .056, .84), (.58, .046, .38), (.47, .062, .90), (.34, .052, .42), (.22, .068, .96), (0, .062, .62)]
    V = np.vstack([np.column_stack([np.cos(a) * q * radius, np.full(n, y), np.sin(a) * q * radius]) for q, y, _ in rows])
    C = np.vstack([ramp(STRAW, np.full(n, t) + .05 * np.sin(a * 6 + i * 2)) for i, (_, _, t) in enumerate(rows)])
    p.add(V, (0, 1, 0), C, [f for i in range(len(rows) - 1) for j in range(n) for f in ((i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n))])
    for k, (a0, rr, w) in enumerate(((.5, .85, .020), (3.4, .64, .018), (5.0, .40, .016))):          # where the coil is worn open
        t = np.linspace(a0, a0 + 1.1, 5)
        p.ink(np.column_stack([np.cos(t) * rr * radius, np.full(5, .052), np.sin(t) * rr * radius]), (0, 1, 0), w, seed * 10 + k, dry=2)


def sun():
    """A round of coiled straw with twigs standing out like the rays of a sun, leaning on a marble block. An older one lies in the sand, some of its rays gone."""
    p = Piece('holy', 'HolySun', 24, sides=WARM)
    p.drag((-1.5, .44), (.3, .48), .22, *SAND_LOW, 1)
    x = -.55
    p.plank((x, .15, -.36), (.40, .165, .17), (3, 0, 0), MARBLES, .032, .25, '-y', 0)
    p.crack((x + .30, .30, -.185), (x + .24, .02, -.185), (0, 0, 1), .036, 2)
    m = p.mark()
    straw_sun(p, 1, .34)
    p.move(m, turn=(0, 35, 0)).move(m, (x - .04, .300, .02))
    c = np.array([x + .235, .165, .235])          # two strips of cloth tied to it
    for k, (dx, dz) in enumerate(((.24, .10), (.16, .20))):
        p.ink([c, c + [dx * .5, -.09, dz * .5], c + [dx, -.150, dz]], (0, .8, .6), .060, 10 + k, CLOTHS['deep'][1 + k], CLOTHS['deep'][2], 3, .01, start=.6)
    m = p.mark()
    straw_sun(p, 2, .33, 34, (5, 6, 7, 8, 17, 18, 25, 26, 27))
    p.move(m, (.98, .006, .16), (24, -3, 0))
    p.calm(m, .6)
    blown(p, ((1.05, 1.95, -.02, .22, .078), (1.12, 1.80, .16, .15, .074), (.45, 1.2, .52, .12, 0), (-1.5, -1.0, .10, .18, 0), (-.02, .50, -.34, .14, 0)))
    return p.done()


def row():
    """A marble kerb with pairs of sandals in front of it, large and small, all turned the same way. One place is empty; the last pair is full of sand."""
    p = Piece('holy', 'HolyRow', 25, sides=WARM)
    p.drag((-1.7, .34), (1.5, .38), .34, *SAND_LOW, 1)
    for x, w in ((-.86, .84), (.84, .82)):
        p.plank((x, .070, -.36), (w, .085, .19), None, MARBLES, .030, .25, '-y', 0)
    p.crack((-.30, .156, -.19), (-.42, .156, -.52), (0, 1, 0), .034, 2)
    p.crack((-.30, .145, -.168), (-.27, .0, -.168), (0, 0, 1), .030, 3, fork=False)
    p.crack((1.22, .145, -.168), (1.30, .02, -.168), (0, 0, 1), .034, 4)
    for x0, x1 in ((-1.62, -.12), (.10, 1.58)):
        p.ink([(x0, .142, -.166), ((x0 + x1) / 2, .138, -.166), (x1, .143, -.166)], (0, .3, 1), .016, int(x1 * 10), dry=4)
    p.ink([(-1.3, .157, -.34), (-.9, .157, -.33), (-.5, .157, -.34)], (0, 1, 0), .16, 8, MARBLES[1] * .4 + MARBLES[2] * .6, MARBLES[2], 5, soft_in=True)          # hollowed by sitting
    p.ink([(.4, .157, -.33), (.8, .157, -.32), (1.3, .157, -.33)], (0, 1, 0), .16, 9, MARBLES[1] * .4 + MARBLES[2] * .6, MARBLES[2], 5, soft_in=True)
    r = np.random.RandomState(5)
    for i in range(8):
        x, z = -1.47 + i * .42, .06 + r.uniform(-.02, .03)
        if i == 5:          # only the prints
            for s in (-1, 1):
                p.foot(x + s * .075, z + .02, -90, 'B98F54', .27, .020, s < 0)
            continue
        size = (.29, .27, .20, .28, .30, 0, .25, .28)[i]
        for s in (-1, 1):
            sandal(p, x + s * size * .28, z + s * .008, r.uniform(-4, 4) + 2 * s, size)
    blown(p, ((1.22, 1.80, .02, .20, .046), (1.02, 1.70, .20, .14, .040), (-1.9, -1.2, .22, .16, 0), (.2, 1.1, .26, .12, 0), (-1.95, -1.5, -.30, .18, 0)))
    return p.done()


def noon():
    """A square of marble in the sand with one straight blue line across it and a short stone post. The post's shadow is cut into the marble and lies on the line. Pebbles are laid beside it."""
    p = Piece('holy', 'HolyNoon', 26, sides=WARM)
    p.drag((-1.1, .66), (1.1, .70), .20, *SAND_LOW, 1)
    y = .085
    p.plank((0, .03, 0), (.80, .055, .56), (0, 0, 0), MARBLES, .034, .2, '-y', 0)
    p.crack((.80, y + .001, .30), (.42, y + .001, -.10), (0, 1, 0), .036, 2)
    p.crack((-.60, y + .001, -.56), (-.52, y + .001, -.22), (0, 1, 0), .028, 3, fork=False)
    p.ink([(-.74, .068, .562), (0, .064, .562), (.74, .068, .562)], (0, .3, 1), .018, 4, dry=4)
    blue = col('3E6FA8')
    for a, b in ((-.50, .0), (.0, .51)):          # the inlaid line
        p.add([(-.017, y + .003, a), (.017, y + .003, a), (.017, y + .003, b), (-.017, y + .003, b)], (0, 1, 0), [blue * .92, blue * .92, blue, blue], [(0, 2, 1), (0, 3, 2)])
    zp = -.22
    q = [(-.060, zp + .05), (.060, zp + .05), (.040, zp + .42), (-.040, zp + .42)]
    p.shape(np.array(q), mix(col('6B5D50'), MARBLES[1], .15), y + .006)
    tall = lambda v, n: ramp(MARBLES, .50 + .40 * p.light(n) + .25 * (v[:, 1] - y))
    p.loft([(0, y, zp, .125, .125), (0, y + .030, zp, .125, .125), (0, y + .034, zp, .095, .095), (0, y + .300, zp, .062, .062), (0, y + .335, zp, .036, .036)], 4, tall, seam=np.pi / 4)
    p.ink([(.042, y + .28, zp + .048), (.050, y + .15, zp + .056), (.058, y + .05, zp + .064)], (.2, 0, 1), .022, 30, dry=2)
    r = np.random.RandomState(2)
    for k in range(7):          # pebbles, one after another, with one gap
        if k == 4:
            continue
        s, x, z = r.uniform(.034, .046), -.30 + r.uniform(-.01, .01), -.40 + k * .135
        tone = (MARBLES, CLAY_H, CLOTHS['bone'], CLOTHS['dark'])[k % 4]
        p.loft([(x, y, z, s, s * .9), (x, y + s * .6, z, s * 1.05, s * .95), (x, y + s * 1.1, z, s * .6, s * .5)], 7, lambda v, n, tone=tone: ramp(tone, .5 + .42 * p.light(n)), .06, 2, k)
    x, z = .46, .24          # a shallow bowl of water
    p.lathe([(.060, y, CLAY_H[0]), (.115, y + .034, CLAY_H[1]), (.140, y + .070, CLAY_H[2]), (.144, y + .078, CLAY_H[3]), (.128, y + .078, CLAY_H[2]), (.120, y + .060, col('1D6E70')), (.120, y + .060, col('1D6E70')), (0, y + .060, TURQ)], 13, (x, 0, z))
    p.ink([(x - .07, y + .064, z - .02), (x + .05, y + .064, z - .03)], (0, 1, 0), .020, 20, 'BFE3DC', dry=0)
    blown(p, ((-1.15, -.45, .44, .22, .100), (-1.2, -.60, .26, .16, .096), (.50, 1.25, -.46, .20, .098), (-.9, .1, -.62, .14, 0)))
    return p.done()


def well():
    """A square well curb of four marble slabs. Ropes have worn deep grooves into its front edge. Dark water stands inside; a clay bucket and a coil of rope lie by it."""
    p = Piece('holy', 'HolyWell', 27, sides=WARM)
    p.pool(.10, .62, .78, .26, 'A67F4C', 'D0A766', .012, 18, .12, 1, rings=2)          # wet sand
    W, D, h, t = .62, .52, .44, .095
    deep = col('0D3437')
    p.add([(-W, .20, -D), (W, .20, -D), (W, .20, D), (-W, .20, D)], (0, 1, 0), [deep, deep, col('1C6468'), col('17585C')], [(0, 2, 1), (0, 3, 2)])
    p.ink([(-.34, .206, -.02), (.02, .206, -.04), (.30, .206, -.02)], (0, 1, 0), .035, 2, '6FB9B4', '2B7F80', 3, .002)
    p.plank((0, h / 2, -D + .02), (W, h / 2, t), None, MARBLES, .030, .2, '-y', 0)
    for s in (-1, 1):
        p.plank((s * (W - .02), h / 2 - .01, 0), (t, h / 2 - .005, D - .10), None, MARBLES, .030, .2, '-y', 0)
    p.plank((0, h / 2, D - .02), (W + .02, h / 2, t), None, MARBLES, .034, .2, '-y', 0)
    zf = D - .02 + t
    for k, (x, w) in enumerate(((-.26, .050), (-.13, .062), (.02, .070), (.17, .046))):          # grooves, over the edge and down the front
        p.ink([(x, h - .030, D - .10), (x, h + .002, D - .03), (x + .003, h - .012, zf - .012), (x + .004, h - .10, zf + .002), (x + .006, h - .19 - .03 * (k % 2), zf + .002)], [(0, 1, 0), (0, 1, .1), (0, .7, .7), (0, 0, 1), (0, 0, 1)], w * .8, 10 + k, '6E6154', '8E8272', 3, .008, start=.8)
    p.crack((.42, h - .02, zf), (.50, .05, zf), (0, 0, 1), .044, 3)
    p.crack((-.56, .02, zf), (-.44, .22, zf), (0, 0, 1), .036, 4, fork=False)
    p.ink([(W - .02, h + .001, -.30), (W - .03, h + .001, .05), (W - .02, h + .001, .30)], (0, 1, 0), .034, 5, dry=3)
    # the bucket, lying where it was set down
    m = p.mark()
    q = lambda k: CLAY_H[k]
    p.lathe([(.080, 0, q(1)), (.105, .06, q(2)), (.118, .17, q(2)), (.126, .20, q(3)), (.108, .20, q(2)), (.100, .10, col(INK['holy'])), (0, .10, col(INK['holy']))], 12)
    p.ink([(.070, .18, .098), (.066, .10, .094), (.058, .02, .078)], (.5, 0, .85), .046, 21, dry=3)
    p.rope([(-.118, .195, 0), (-.10, .27, .05), (.0, .305, .075), (.10, .27, .05), (.118, .195, 0)], .010, '3A2A20 A98C66', 4, .07, caps=False)
    p.move(m, (-.92, 0, .30), (20, 0, 0))
    a = np.linspace(0, 4.6 * np.pi, 34)          # the coil, flat on the sand
    rr = .19 - .020 * a / np.pi
    p.rope(np.column_stack([.96 + np.cos(a) * rr * 1.1, .018 + .004 * a / np.pi, .30 + np.sin(a) * rr * .85]), .017, '5A4534 C2A67C', 4, .075, caps=True)
    p.rope([(.96 + .209, .018, .30), (1.13, .016, .46), (.90, .016, .60), (.60, .016, .66)], .016, '5A4534 C2A67C', 4, .10)
    blown(p, ((-1.35, -.55, -.10, .24, 0), (-.75, -.30, .60, .12, 0), (.62, 1.35, -.10, .20, 0)))
    return p.done()


def staffs():
    """Walking staffs leaning in a row on a low marble wall, each with something small tied to it. One place between them is empty. A straw hat lies on the wall."""
    p = Piece('holy', 'HolyStaffs', 28, True, WARM)
    p.drag((-1.2, .46), (1.2, .52), .22, *SAND_LOW, 1)
    p.plank((0, .36, -.16), (1.08, .40, .14), None, MARBLES * .97, .030, .2, '-y', 0)
    p.plank((0, .80, -.16), (1.16, .052, .19), None, MARBLES, .030, .25, '', 0)
    p.crack((-.40, .73, -.018), (-.54, .06, -.018), (0, 0, 1), .044, 2)
    p.crack((.66, .02, -.018), (.60, .40, -.018), (0, 0, 1), .036, 3)
    p.crack((.30, .853, .03), (.40, .853, -.30), (0, 1, 0), .032, 4, fork=False)
    p.ink([(-1.04, .742, -.018), (0, .738, -.018), (1.04, .743, -.018)], (0, 0, 1), .026, 5, dry=4)
    wood = T(OAK)
    for i, (x, L, kind) in enumerate(((-.84, 1.72, 'wine'), (-.52, 1.52, 'bone'), (-.20, 1.80, 'deep'), (.12, 0, ''), (.44, 1.60, 'dark'), (.76, 1.70, 'wine'))):
        if not L:
            p.pool(x, .36, .045, .035, '8A6A40', 'C49A5E', .016, 9, .05, i)          # the hole its foot has left
            continue
        lean = np.array([.012 * (-1) ** i, .905, -.42])
        lean = lean / np.linalg.norm(lean)
        o = np.array([x, .0, .385])
        at = lambda t: o + lean * t + [.010 * np.sin(t * 4 + i), 0, 0]
        p.rope([(*at(0), .017), (*at(L * .35), .020), (*at(L * .7), .021), (*at(L * .95), .025), (*at(L), .021)], .02, wood, 6, .3, twist=False)
        nf = np.array([.5, .3, .8])
        p.ink([at(L * .92) + unit(nf) * .022, at(L * .55) + unit(nf) * .021, at(L * .12) + unit(nf) * .019], nf, .020, 20 + i, dry=2)
        c, tone = at(L * .80), CLOTHS[kind]
        p.rope([(*(c - lean * .030), .030), (*c, .034), (*(c + lean * .030), .030)], .03, tone[1:], 7, .06, twist=False)          # a strip of cloth, tied tight
        for k, (dx, L2) in enumerate(((.10, .20), (.05, .26))):
            p.ink([c + [.02, 0, .026], c + [.02 + dx * .6, -L2 * .45, .050], c + [.02 + dx, -L2, .055]], (0, .3, 1), .050, 40 + 3 * i + k, tone[1 + k], tone[2 + k], 3, start=.6)
    hx = .40
    straw = lambda v, n: ramp(STRAW, .46 + .42 * p.light(n) + .10 * np.sin(np.hypot(v[:, 0] - hx, v[:, 2] + .17) * 150))
    p.loft([(hx, .858, -.17, .205, .175), (hx, .866, -.17, .200, .170), (hx, .878, -.17, .115, .098), (hx + .005, .930, -.17, .094, .082), (hx + .008, .952, -.17, .055, .048)], 16, straw, .02, 3)
    th = np.linspace(-.3, 3.4, 9)
    p.ink(np.column_stack([hx + np.cos(th) * .112, np.full(9, .890), -.17 + np.sin(th) * .097]), np.column_stack([np.cos(th), 0 * th + .4, np.sin(th)]), .020, 60, CLOTHS['wine'][1], dry=0, start=.7)
    blown(p, ((-1.45, -.70, .14, .24, 0), (.65, 1.45, .10, .22, 0), (-.5, .4, .30, .12, 0)))
    return p.done()


def floor():
    """A floor of small coloured stones, half under sand. Someone has begun to sweep it: a broom lies at the edge, with a little heap beside it."""
    p = Piece('holy', 'HolyFloor', 31, sides=WARM)
    W, D, s = 25, 15, .112
    p.shape(np.array([(-1.44, -.88), (.42, -.88), (.60, -.55), (.42, -.20), (.66, .10), (.80, .40), (.52, .66), (.60, .88), (-1.44, .88)]), '9C8767', .014)
    r = np.random.RandomState(5)
    pale, turq, wine, gold = col('E8DCC4'), col('2B8C88'), col('7A3B3C'), col(LIGHT)
    V, C, F = [], [], []
    for i in range(W):
        for j in range(D):
            x, z = (i - W // 2) * s, (j - D // 2) * s
            sand = .62 + .16 * np.sin(z * 4.2 + 1) + .10 * np.sin(z * 9)
            if x > sand or r.rand() < .035 or (x < -1.2 and z > .55 and r.rand() < .7):
                continue
            a, b = abs(i - W // 2), abs(j - D // 2)
            edge = min(W // 2 - a, D // 2 - b)
            c = wine if edge == 0 else turq if edge == 2 or (edge == 1 and (i + j) % 2) else pale
            if a + b < 5:
                c = gold if a + b < 4 else wine
            elif edge > 2 and a + b in (6, 7):
                c = turq * .5 + pale * .5
            c = c * r.uniform(.84, 1.06)
            h = s * .44
            k = len(V)
            V += [(x + u * h + r.uniform(-.005, .005), .020, z + v * h + r.uniform(-.005, .005)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            C += [c] * 4
            F += [(k, k + 2, k + 1), (k, k + 3, k + 2)]
    p.add(V, (0, 1, 0), np.clip(C, 0, 1), F)
    for k, (z, x) in enumerate(((-.74, .70), (-.40, .50), (-.05, .66), (.30, .82), (.66, .60))):          # sand that still lies on it
        p.drag((1.85, z), (x - .10, z + .04), .40, SAND_LOW[1], 'DDB473', 20 + k, .025 + .001 * k, 4)
    for k, z in enumerate((-.52, -.18, .20)):          # strokes of the broom
        p.ink([(1.20, .034, z - .10), (.98, .034, z + .04), (.72, .034, z + .06), (.52, .034, z - .02)], (0, 1, 0), .070, 30 + k, 'B98F55', 'D0A766', 5)
    p.mound([(1.12, .62, .24, .15, .12), (.96, .70, .16, .10, .07)], 60, lambda v, n: ramp(np.stack([col('A67F4C'), col('CDA468'), col('E6C88E'), col('F3DFB4')]), .30 + .55 * p.light(n)))
    m = p.mark()          # the broom
    wood = T(OAK)
    p.rope([(0, .045, 0, .016), (.5, .050, .005, .017), (1.02, .055, 0, .017)], .017, wood, 6, .4, twist=False)
    h = p.mark()
    p.loft([(0, 0, 0, .030, .035), (0, .06, 0, .034, .050), (0, .20, 0, .038, .105), (0, .34, 0, .034, .150)], 10, lambda v, n: ramp(STRAW, .44 + .30 * p.light(n) + .16 * np.sin(v[:, 2] * 90)), cap=True)
    p.move(h, turn=(0, 0, 90)).move(h, (.02, .045, 0))
    for k in range(3):
        p.ink([(-.04, .078, (k - 1) * .02), (-.18, .084, (k - 1) * .055), (-.31, .080, (k - 1) * .095)], (0, 1, 0), .020, 60 + k, dry=2)
    p.rope([(-.05, .050, -.052), (-.05, .092, .0), (-.05, .050, .052)], .010, '5A4534 C2A67C', 4, .05, caps=False)
    p.move(m, (.10, 0, .56), (-62, 0, 0))
    return p.done()


def gate():
    """Two square piers of pale marble with a beam across, open to the sky. The step between them is worn hollow, and one pier is rubbed smooth at the height of a hand."""
    p = Piece('holy', 'HolyGate', 32, True, WARM)
    p.drag((-.42, .98), (.50, 1.02), .30, SAND_LOW[0], 'D8B177', 1)
    for s in (-1, 1):
        p.plank((s * .98, .09, 0), (.31, .09, .30), None, MARBLES, .026, .2, '-y', 0)
        p.plank((s * .98, .62, 0), (.225, .450, .215), None, MARBLES, .028, .15, '-y +y', 0)          # each pier of two stones
        p.plank((s * .98, 1.46, 0), (.220, .465, .210), None, MARBLES * .985, .028, .15, '-y +y', 0)
        p.plank((s * .98, 1.945, 0), (.29, .045, .27), None, MARBLES, .022, .15, '', 0)
        p.ink([(s * .98 - .21, 1.068, .222), (s * .98, 1.066, .224), (s * .98 + .21, 1.068, .222)], (0, 0, 1), .026, 16 + s, dry=0)
        p.crack((s * .98 - .16, 1.86, .222), (s * .98 - .05, 1.30, .222), (0, 0, 1), .034, 3 + s, fork=s > 0)
        p.ink([(s * .98 + .18, 1.70, .222), (s * .98 + .185, 1.0, .226), (s * .98 + .18, .24, .226)], (0, 0, 1), .050, 6 + s, '8E8272', 'B8AC98', 3)
    p.plank((0, 2.14, 0), (1.36, .150, .25), None, MARBLES, .030, .12, '', 0)
    r = np.random.RandomState(2)
    turq, gold, wine = col('2B8C88'), col(LIGHT), col('7A3B3C')
    for i in range(24):          # a band of small stones on the beam, some lost
        for j in range(2):
            if r.rand() < .10 or (i > 19 and r.rand() < .5):
                continue
            x, y = -1.20 + i * .1045, 2.105 + j * .085
            c = (gold if i % 4 == 1 and j == 0 else wine if i % 4 == 3 and j == 0 else turq) * r.uniform(.80, 1.05)
            p.add([(x - .042, y - .036, .256), (x + .042, y - .036, .256), (x + .042, y + .036, .256), (x - .042, y + .036, .256)], (0, .2, 1), np.clip(c, 0, 1), [(0, 1, 2), (0, 2, 3)])
    dip = lambda x: .165 - .085 * np.exp(-(x / .24) ** 4)
    xs = np.linspace(-.70, .70, 13)          # the step
    top = np.array([[(x, dip(x), z) for z in (-.22, .06, .28)] for x in xs]).reshape(-1, 3)
    lev = np.array([[.58 + .36 * np.exp(-(x / .22) ** 2) - .30 * np.exp(-((abs(x) - .25) / .06) ** 2) * (x < 0) + .03 * np.sin(x * 9 + z * 3) for z in (-.22, .06, .28)] for x in xs]).ravel()
    p.add(top, (0, 1, 0), ramp(MARBLES, lev), [f for i in range(12) for j in range(2) for k in [i * 3 + j] for f in ((k, k + 1, k + 4), (k, k + 4, k + 3))])
    front = np.array([[(x, dip(x), .28), (x, 0, .30)] for x in xs]).reshape(-1, 3)
    p.add(front, (0, .1, 1), ramp(MARBLES, np.tile([.42, .16], 13)), [f for i in range(12) for k in [2 * i] for f in ((k, k + 1, k + 3), (k, k + 3, k + 2))])
    p.crack((-.56, .166, .27), (-.46, .166, -.20), (0, 1, 0), .034, 12, fork=False)
    # where hands have touched it
    q = worn([(-.12, -.10), (-.02, -.26), (.09, -.20), (.13, .04), (.05, .24), (-.08, .18)], 2, .22)
    p.add([(.98, .92, .2215), *[(.96 + u, .92 + v, .2215) for u, v in q]], (0, .3, 1), np.vstack([[col('FFF6E2')], np.repeat([col('A2968A')], len(q), 0)]), [(0, 1 + j, 1 + (j + 1) % len(q)) for j in range(len(q))])
    blown(p, ((-1.7, -.75, .44, .22, 0), (.70, 1.7, .42, .18, 0), (-1.5, -.8, -.36, .2, 0)))
    return p.done()


PIECES = (mats, water, cloths, sun, row, noon, well, staffs, floor, gate)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
