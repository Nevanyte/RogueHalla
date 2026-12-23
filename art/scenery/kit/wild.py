"""Things that grow or sit by themselves: a bare tree drawn like an ink stroke, a crow."""
import numpy as np

from colours import INK
from shape import col, ramp, tint, turned, unit

CAMERA = np.array([0, .78, .6258])


def bare_tree(p, at, high, seed=0, lean=.35, bark='4A4850'):
    """A trunk that swells and thins like a brush stroke, boughs carried to +x by the wind, twigs as single strokes."""
    r = np.random.RandomState(seed)
    ink = col(INK[p.region])
    tone = np.stack([ink, ink * .55 + col(bark) * .45, col(bark), tint(bark, .5)])
    dark = ink * .75 + col(bark) * .25
    at = np.asarray(at, float)

    def bough(o, d, L, w, depth, side0=1):
        pull = np.array([.60, .02, .05]) * (.25 + .25 * depth)
        q, pts = np.array(o, float), []
        n = 6 if depth == 0 else 5
        for i in range(n):
            pts.append((*q, w * (1 - (.62 if depth == 0 else .80) * i / (n - 1))))
            d = unit(d + pull / n + r.normal(size=3) * [.16, .08, .12] * (1 if i else .2))
            q = q + d * L / (n - 1)
        if depth < 2:
            p.rope(pts, w, tone, (6, 4)[depth], L / (7, 5)[depth], caps=False, twist=False)
            P = np.array(pts)
            if depth == 0:          # ink down the shaded side
                off = np.array([.62, .10, .74])
                p.ink(P[:4, :3] + off * P[:4, 3:] * .98, off, w * .75, seed, dry=3)
        else:
            p.twig(np.array(pts)[:, :3], w * 2.4, dark)
            return
        last = np.array(pts[-1][:3])
        for k in range((5, 5)[depth]):
            i = min(n - 1, (2, 3, 4, 5, 5)[k] if depth == 0 else k)
            b, c = np.array(pts[i][:3]), pts[i][3]
            s = side0 * (1 if k % 2 else -1)
            out = np.array([s * r.uniform(.55, .95), r.uniform(.55, .95), r.uniform(-.55, .15)])
            if i == n - 1 and k == 4:
                out = d + r.normal(size=3) * .15
            bough(b, unit(out), L * r.uniform(.42, .62) * (1 - .06 * k), max(.013, c * .74), depth + 1, s)
    x, _, z = at
    p.loft([(x - .015, -.03, z, .165, .145), (x - .01, .10, z, .135, .122), (x, .24, z, .114, .106), (x + .01, .42, z, .100, .095)], 9, lambda v, n: ramp(tone, .42 + .42 * p.light(n)), .07, 5, .6, cap=False)
    for a, L in ((.25, .30), (1.95, .17), (3.05, .34)):          # roots that run out into the ground
        c, s = np.cos(a), np.sin(a)
        p.rope([(x + c * .05, .17, z + s * .05, .085), (x + c * (.10 + L * .30), .050, z + s * (.09 + L * .25), .062), (x + c * (.10 + L), -.025, z + s * (.10 + L * .7), .026)], .05, tone, 5, .24, caps=False, twist=False)
    bough(at + [.01, .38, 0], unit(np.array([lean, 1., -.05])), high * .60, .099, 0)
    return p


def crow(p, at, yaw=0., size=1.):
    """A crow at rest, wings folded: one dark shape and three edges of light."""
    m = p.mark()
    d, k = col('15161D'), col('2A2D3A')
    paint = lambda v, n: d + (k - d) * np.clip(p.light(n), 0, 1)[:, None]
    p.loft([(-.10, .045, 0, .014, .022), (-.065, .085, 0, .045, .046), (-.01, .130, 0, .060, .056), (.045, .180, 0, .048, .044), (.075, .222, 0, .032, .028), (.092, .250, 0, .030, .028), (.098, .272, 0, .016, .016)], 7, paint)
    p.add([(-.06, .090, -.030), (-.06, .090, .030), (-.215, -.010, .022), (-.215, -.010, -.022)], (-.3, 1, .2), d, [(0, 1, 2), (0, 2, 3)])          # tail
    p.add([(.108, .264, -.013), (.108, .264, .013), (.106, .240, 0), (.182, .236, 0)], (0, 1, .3), '24262E', [(0, 1, 3), (1, 2, 3), (2, 0, 3)])       # beak
    for s in (-1, 1):
        p.add([(.040, .185, s * .044), (-.02, .100, s * .062), (-.165, .030, s * .018), (-.055, .140, s * .040)], (0, .6, s), k, [(0, 1, 2), (0, 2, 3)])
        p.stroke(np.array([(.0, .07, s * .024), (.004, .02, s * .024), (.035, .004, s * .026)]), (0, .4, 1), .014, d)
    p.move(m, size=size).move(m, at, (yaw, 0, 0))
    return p
