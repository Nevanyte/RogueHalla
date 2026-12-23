"""Desert and marble scenery: worn mats with sandals, tall water jars half in the sand, long cloths in the wind.

    python3 art/scenery/holy.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit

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
        y = np.r_[0, .08, .20, .34, .47, .58, .67, .75, .83, .90, .95, 1.]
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
        p.loft([(x, .245, -.20, .066, .066), (x, .275, -.20, .058, .058), (x, .300, -.20, .036, .036), (x, .306, -.20, .026, .026)], 9, lambda v, n, q=q: ramp(q, .46 + .44 * p.light(n)))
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


PIECES = (mats, water, cloths)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
