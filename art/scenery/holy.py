"""Desert and marble scenery: woven mats with sandals, water jars on a step, cloth on a line with a twig sun.

    python3 art/scenery/holy.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit

WARM = (1.24, 1.20, 1.10)
T = lambda c, **k: tones('holy', c, **k)
BONE_H, WINE, TURQ = THINGS['holy']
OCHRE = DUNE
SANDS = T(SAND, deep=.5, mid=.16, high=.5)
MARBLES = T(MARBLE, deep=.85, mid=.30, high=.9)
WOOD = T('9A7148')
CORD = np.stack([col(DUNE), col('F4DDAE')])


def sandal(p, x, z, yaw, size, sole, strap, y=.0, left=False, buried=0.):
    s = -1 if left else 1
    q = np.array([(0, .50), (.17, .43), (.21, .22), (.15, -.02), (.16, -.30), (.09, -.47), (-.08, -.47), (-.15, -.30), (-.13, -.02), (-.18, .22), (-.13, .43)]) * [s, -1] * size
    a = np.radians(yaw)
    M = np.array([[np.cos(a), -np.sin(a)], [np.sin(a), np.cos(a)]])
    q = q @ M + [x, z]
    n = len(q)
    top = np.column_stack([q[:, 0], np.full(n, y + .045 * size / .28), q[:, 1]])
    low = np.column_stack([q[:, 0], np.full(n, y + .002), q[:, 1]])
    out = np.column_stack([q[:, 0] - x, np.zeros(n), q[:, 1] - z])
    F = [(i, (i + 1) % n, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, n + i) for i in range(n)]
    p.add(np.vstack([low, top]), np.vstack([out, out]), np.tile(tint(sole, -.35), (2 * n, 1)), F)
    p.shape(top, tint(sole, .12), edge=tint(sole, .30))
    h = y + .045 * size / .28
    for zz, w, lift in ((-.16, .20, .085), (.20, .16, .10)):
        t = np.linspace(-1, 1, 5)
        c = np.column_stack([t * w * size, h - .01 + lift * size / .28 * np.sqrt(1 - t * t * .98), np.full(5, zz * size)])
        c2 = c + [0, 0, .11 * size]
        R = turned(np.degrees(-a))
        off = np.array([x, 0, z])
        V = np.vstack([c, c2])
        V[:, [0, 2]] = V[:, [0, 2]] @ M
        V = V + off
        N = np.vstack([np.column_stack([t, 1.2 - abs(t), 0 * t])] * 2)
        N[:, [0, 2]] = N[:, [0, 2]] @ M
        p.add(V, N, np.repeat(np.stack([tint(strap, .15), col(strap)]), 5, 0), [(i, i + 1, i + 6) for i in range(4)] + [(i, i + 6, i + 5) for i in range(4)])


def mats():
    """Three woven mats in a row. A short round shadow is woven into each; sandals wait at the foot."""
    p = Piece('holy', 'HolyMats', 21, sides=WARM)
    r = np.random.RandomState(8)
    looks = ((WINE, BONE_H, TURQ, '4E1D2A', -3), (BONE_H, WINE, SKY, 'A2937F', 2), (TURQ, BONE_H, WINE, '175F66', 7))
    for i, (ground, band, line, dark, yaw) in enumerate(looks):
        x0 = (i - 1) * 1.02
        z0 = (-.04, .03, -.02)[i]
        m = p.mark()
        W, L = .39, .66
        curl = (0, .0, .10)[i]
        top = lambda u, v: np.stack([(u - .5) * 2 * W + .010 * np.sin(v * 9 + i), .030 + .010 * np.sin(u * 5 + v * 7 + i) + curl * ease(.80, 1., u) * ease(.55, 1., v), (v - .5) * 2 * L + .012 * np.sin(u * 7 + i)], -1)
        worn = lambda u, v: np.exp(-(((np.abs(u - .5) - .19) / .10) ** 2 + ((v - .62) / .09) ** 2))      # two knees

        def paint(u, v, n):
            c = mix(np.repeat(col(ground)[None], len(u), 0), tint(ground, .6), .7 * worn(u, v))
            return c * (1 + .07 * (np.floor(v * 24) % 2 - .5) + .04 * r.uniform(-1, 1, len(u)))[:, None]
        p.sheet(top, 8, 11, paint, crisp=True)
        for inset, wide, c in ((.045, .075, band), (.150, .026, line)):      # woven borders
            a, b = W - inset, L - inset
            for q0, q1, side in (((-a, -b), (a, -b), (0, 1)), ((-a, b), (a, b), (0, -1)), ((-a, -b), (-a, b), (1, 0)), ((a, -b), (a, b), (-1, 0))):
                t = np.linspace(0, 1, 5)
                o = np.outer(1 - t, q0) + np.outer(t, q1)
                e = o + np.array(side) * wide
                pts = np.array([[(*x, *y) for x, y in zip(o, e)]])[0]
                V = []
                for x0_, z0_, x1_, z1_ in pts:
                    for x, z in ((x0_, z0_), (x1_, z1_)):
                        k = top(np.array(x / W / 2 + .5), np.array(z / L / 2 + .5))
                        V.append(k + [0, .008, 0])
                p.add(V, (0, 1, 0), np.array([col(c) * f for f in np.repeat(r.uniform(.93, 1.05, 5), 2)]).clip(0, 1), [(2 * j, 2 * j + 1, 2 * j + 3) for j in range(4)] + [(2 * j, 2 * j + 3, 2 * j + 2) for j in range(4)])
        # the thickness, seen at the front
        for z, nz in ((L, 1),):
            xs = np.linspace(-W, W, 5)
            p.add([(x, y, z) for y in (.0, .032) for x in xs], (0, .3, nz), tint(ground, -.4), [(k, k + 1, k + 6) for k in range(4)] + [(k, k + 6, k + 5) for k in range(4)])
        # the woven shadow: a standing figure drawn very short, as at noon
        q = np.array([(.120, .47), (.125, .33), (.165, .20), (.150, .09), (.095, .035), (.035, .01), (-.035, .01), (-.095, .035), (-.150, .09), (-.165, .20), (-.125, .33), (-.120, .47), (-.022, .47), (.0, .35), (.022, .47)])
        t = np.linspace(0, 2 * np.pi, 9, endpoint=False)
        p.shape(q, dark, .050).shape(np.column_stack([.078 * np.cos(t), .070 * np.sin(t) - .055]), dark, .050)
        # tassels at both ends
        for z, s in ((L, 1), (-L, -1)):
            for k in range(9):
                x = -W + .04 + k * (2 * W - .08) / 8
                q = np.array([(x - .016, .03, z), (x + .016, .03, z), (x + r.uniform(-.03, .03), .012, z + s * r.uniform(.07, .11))])
                p.add(q, (0, 1, .2 * s), tint(BONE_H, .2), [(0, 1, 2)])
        p.move(m, (x0, 0, z0), (yaw, 0, 0))
        # sandals, set down neatly
        a = np.radians(yaw)
        for s in (-1, 1):
            sx, sz = s * .085 + (.0, .02, -.05)[i], L + .33
            sandal(p, x0 + sx * np.cos(a) + sz * np.sin(a), z0 - sx * np.sin(a) + sz * np.cos(a), yaw + s * (3, 5, 2)[i] + 180, (.27, .30, .22)[i], ('9A6A44', '6E4630', 'B07C4E')[i], (BONE_H, WINE, TURQ)[i], left=s < 0)
    # sand has blown over one corner
    m = p.mark()
    p.mound(((-1.52, -.52, .52, .44, .055), (-1.12, -.76, .66, .22, .055), (-1.75, -.20, .40, .26, .03)), 90, lambda v, n: ramp(SANDS, .60 + 1.6 * v[:, 1]), .045)
    p.lay_flat(m, .55)
    return p.done()


def jar(p, x, z, high, wide, body, band, cover=True, tip=None, seed=0):
    m = p.mark()
    b = col(body)
    k = high / .5
    rows = [(.34, 0, tint(b, -.35)), (.62, .06, tint(b, -.18)), (.94, .20, b), (1., .29, tint(b, .10)), (1., .29, band), (.95, .345, tint(band, .15)), (.95, .345, tint(b, .14)), (.72, .43, tint(b, .22)), (.42, .475, tint(b, .18)), (.40, .50, tint(b, .1))]
    if cover:
        rows += [(.40, .50, tint(MARBLE, -.12)), (.60, .468, tint(MARBLE, -.10)), (.62, .478, MARBLE), (.40, .528, MARBLE), (.18, .545, 'FFFDF5'), (0, .546, 'FFFDF5')]
    else:
        rows += [(.52, .53, tint(b, .35)), (.44, .535, tint(b, .2)), (.36, .50, tint(b, -.6)), (0, .49, SHADOW)]
    p.lathe([(a * wide, y * k, c) for a, y, c in rows], 11, seam=.2)
    if cover:       # string round the cloth
        p.lathe([(.415 * wide, .488 * k, OCHRE), (.44 * wide, .494 * k, 'F4DDAE'), (.415 * wide, .502 * k, OCHRE)], 8)
    for s in (-1, 1):
        p.rope([(s * .40 * wide, .455 * k, 0, .022), (s * .80 * wide, .475 * k, 0, .024), (s * .98 * wide, .37 * k, 0, .022)], .02, np.stack([tint(b, -.3), tint(b, .3)]), 5, .10, caps=False, twist=False)
    if tip:
        p.move(m, (0, .0, 0), tip)
    p.move(m, (x, 0, z), (20 * seed, 0, 0))


def water():
    """Water jars beside a low marble step with a row of cups turned over to dry, and a wet patch in the sand."""
    p = Piece('holy', 'HolyWater', 22, sides=WARM)
    p.pool(.10, .36, 1.02, .42, 'AE8650', 'DDB772', .010, 36, .08, 2)
    p.pool(.34, .42, .34, .15, SKY, '9DB4C4', .017, 20, .10, 3)
    p.stroke(np.array([(.16, .022, .39), (.32, .022, .36), (.46, .022, .385)]), (0, 1, 0), .035, 'F3FAFF')
    stone = MARBLES
    p.plank((.38, .085, -.10), (.72, .085, .23), (2, 0, 0), stone, .03, .5, '-y', 0, fade=.06)
    p.plank((.36, .205, -.17), (.62, .04, .17), (1, 0, 0), stone, .025, .5, '-y', 0, fade=.06)
    for q in ([(-.2, .173, .07), (.05, .173, .02), (.12, .173, .09)], [(.80, .10, .135), (.86, .07, .135), (.83, .02, .135)]):
        p.stroke(np.array(q), (0, 1, .2) if q[0][1] > .15 else (0, 0, 1), .018, MARBLES[1], .004)
    clay = 'B9704A'
    for i in range(5):      # cups, mouth down; one is missing from the row and stands by the water
        if i == 3:
            continue
        x = -.06 + i * .21
        q = clay if i % 2 else 'D9A878'
        p.lathe([(.084, .245, tint(q, -.2)), (.080, .268, BONE_H), (.066, .330, q), (.054, .375, tint(q, .4)), (.0, .380, tint(q, .1))], 9, (x, 0, -.17))
    p.lathe([(.050, .0, tint(clay, -.2)), (.076, .10, tint(clay, .2)), (.066, .103, tint(clay, .45)), (.050, .065, SKY), (0, .065, '9DB4C4')], 10, (.80, .02, .42))
    jar(p, -.62, -.10, .56, .235, 'B9704A', BONE_H, True, None, 1)
    jar(p, -1.02, .16, .44, .20, BONE_H, WINE, True, None, 3)
    jar(p, -.56, .36, .34, .165, BONE_H, SKY, False, None, 2)
    # a gourd ladle across the small jar
    p.rope([(-.60, .36, .35, .014), (-.42, .40, .33, .014), (-.24, .43, .31, .012)], .014, WOOD[[1, 3]], 5, .12, twist=False)
    return p.done()


def cloths():
    """Two bent poles with a line of cloth strips that the wind lifts, and a sun made of twigs: an open fan, never a wheel."""
    p = Piece('holy', 'HolyCloths', 23, True, WARM)
    r = np.random.RandomState(3)
    for x, lean in ((-1.35, .10), (1.35, -.06)):
        p.rope([(x, 0, 0, .058), (x + lean * .4, .9, -.02, .048), (x + lean, 1.98, 0, .036)], .05, WOOD, 6, .5, twist=False)
        p.lathe([(.27, 0, MARBLES[0]), (.285, .02, MARBLES[1]), (.285, .10, MARBLES[2]), (.255, .14, MARBLES[3]), (.10, .145, MARBLES[2]), (.075, .13, MARBLES[0])], 8, (x, 0, 0), seam=.39 + x)
        for y in (1.72, 1.77):
            p.lathe([(.05, y - .02, OCHRE), (.056, y, 'F4DDAE'), (.05, y + .02, OCHRE)], 7, (x + lean * (y - .1) / 1.9, 0, 0))
    sag = lambda x: 1.76 - .22 * (1 - (x / 1.3) ** 2)
    xs = np.linspace(-1.26, 1.30, 9)
    p.rope(np.column_stack([xs, sag(xs), 0 * xs]), .016, CORD, 4, .16)
    strips = ((-1.04, .27, .92, WINE), (-.70, .27, .66, 'FFF9EC'), (.34, .28, .80, 'FFF9EC'), (.68, .26, 1.02, TURQ), (1.02, .25, .70, 'EBC98E'))
    for k, (x, w, L, c) in enumerate(strips):
        ph = k * 1.3

        def fn(u, v, x=x, w=w, L=L, ph=ph):
            blow = v ** 1.5
            return np.stack([x + (u - .5) * w * (1 - .15 * v) + .52 * blow * L + .05 * np.sin(v * 6 + ph) * v,
                             sag(x) - v * L * (1 - .44 * blow) + .03 * np.sin(u * 4 + ph) * v,
                             .02 + .52 * blow * L + .07 * np.sin(u * 5 + v * 5 + ph) * (.25 + v)], -1)

        def paint(u, v, n, c=c, ph=ph):
            fold = .5 + .5 * np.sin(u * 7 + v * 4 + ph)
            t = np.stack([tint(c, -.40), col(c), tint(c, .45)])
            q = ramp(t, .22 + .55 * fold + .15 * v)
            return mix(q, col(SKY if c == 'FFF9EC' else BONE_H), ((v > .70) & (v < .80)) * .9)
        p.sheet(fn, 4, 9, paint)
        # a frayed end
        for u in np.linspace(.04, .96, 7):
            a, b = fn(np.array(u - .035), np.array(1.)), fn(np.array(u + .035), np.array(1.))
            d = (a + b) / 2 - fn(np.array(u), np.array(.94))
            p.add([a, b, (a + b) / 2 + d * .8 + [0, -.015, 0]], (0, .3, 1), tint(c, .2), [(0, 1, 2)])
    # twig suns: rays tied together in the middle, hanging where a strip is missing
    for x, y, s in ((-.20, 1.16, 1.25), ):
        p.rope([(x, sag(x), 0), (x + .01, y + .05, .02)], .010, CORD, 4, .2)
        n = 13
        m = p.mark()
        for i in range(n):
            a = np.radians(-200 + i * 220 / (n - 1) + r.uniform(-4, 4))
            L = (.34 if i % 2 else .24) * s * r.uniform(.92, 1.08)
            d = np.array([np.cos(a), -np.sin(a), 0])
            q = np.array([x, y, .03])
            p.rope([tuple(q - d * .03) + (.022,), tuple(q + d * L * .55 + [0, 0, r.uniform(-.01, .02)]) + (.019,), tuple(q + d * L + [0, 0, .02]) + (.008,)], .014, 'D9A65A FFE9B0 FFFBE6', 4, .16, twist=False, caps=False)
        p.lathe([(.0, .03, 'FFF3D0'), (.055, .02, 'F4DDAE'), (.06, 0, OCHRE)], 8, (x, y, .05), (0, 90, 0))
        p.calm(m, .4)
    return p.done()


PIECES = (mats, water, cloths)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
