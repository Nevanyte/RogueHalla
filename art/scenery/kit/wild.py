"""Things used in more than one region: a bare tree drawn like an ink stroke, a crow, a pair of boots."""
import numpy as np

from colours import INK
from shape import Clay, col, ramp, tint, turned, unit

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


def boots(p, at, yaw, tone, high=.24, size=1., apart=.075, triangles=56):
    """A pair of boots standing side by side, toes to +x."""
    for s in (-1, 1):
        m = p.mark()
        c = Clay(.016, .030)
        c.limb((-.045, .045, 0), (.085, .034, .008 * s), .044, .038).block((.02, .008, 0), (.115, .012, .042), .010, None, .008)
        c.limb((-.050, .05, 0), (-.055, high - .03, 0), .045, .050).cut((0, high, 0), (0, 1, 0), .004)
        c.build()
        p.clay(c, triangles, lambda v, n: ramp(tone, .40 + .46 * p.light(n) + .12 * c.crest(v)[0] - .3 * (v[:, 1] < .012)))
        a = np.arange(8) * np.pi / 4
        p.add(np.column_stack([-.055 + np.cos(a) * .036, np.full(8, high + .002), np.sin(a) * .036]), (0, 1, 0), INK[p.region], [(0, j + 1, j) for j in range(1, 7)])
        p.move(m, (0, 0, s * apart), (4 * s, 0, 0), size=size).move(m, at, (yaw, 0, 0))
    return p


def slippers(p, at, yaw, tone, inside='B9B18F', size=1., apart=.075):
    """A pair of felt slippers side by side, toes to +x: a flat sole and a closed toe."""
    for s in (-1, 1):
        m = p.mark()
        q = np.array([(.135, .0), (.120, .036), (.060, .050), (-.040, .036), (-.110, .040), (-.135, .014), (-.135, -.014), (-.110, -.036), (-.040, -.032), (.060, -.044), (.120, -.030)]) * [1, s]
        p.slab(q, .024, lambda v, n: ramp(tone, .62 + 0 * v[:, 0]), .006, lambda v, n: ramp(tone, .30 + 0 * v[:, 0]))
        p.move(m, turn=(0, -90, 0)).move(m, (0, .012, 0))
        p.shape(q[4:9] * [.94, .78], inside, .026)
        t, h = np.linspace(-1, 1, 7), np.array([(-.012, .040, .046), (.045, .046, .044), (.100, .037, .030), (.137, .010, .018)])
        V = np.array([(x, .022 + y * np.sqrt(max(0., 1 - a * a)), s * .003 + w * a) for x, w, y in h for a in t])
        N = np.array([(.25 * k, np.sqrt(max(0., 1 - a * a)) + .1, a) for k in range(4) for a in t])
        p.add(V, N, ramp(tone, .42 + .48 * p.light(N @ turned(yaw).T)), [f for i in range(3) for j in range(6) for f in ((i * 7 + j, i * 7 + j + 1, i * 7 + 8 + j), (i * 7 + j, i * 7 + 8 + j, i * 7 + 7 + j))])
        e = V[:7] + [.001, .001, 0]
        p.ink(e, N[:7], .012, 3, dry=0, start=.8)
        p.move(m, (0, 0, s * apart), (5 * s, 0, 0), size=size).move(m, at, (yaw, 0, 0))
    return p
