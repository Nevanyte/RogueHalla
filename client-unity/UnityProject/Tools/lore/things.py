#!/usr/bin/env python3
"""The quest objects as real, used things.   things.py [NAME...] writes Resources/QuestArt/NAME.bytes, all of them without a name.

Every builder returns the resting part, the moving part and the pivot of the moving part.
"""
import sys
from leftovers import *
import fieldform
import light

# ---------------------------------------------------------------- Frost: dark blue wool, brown fur, pale rime
SNOW, SNOW_LOW, NAVY, NAVY_LOW, NAVY_HIGH, FUR, FUR_LOW, GREY_WOOD, DEEP, DEEP_LOW = "DCE7EC", "33506E", "2E4A70", "141F33", "4F78A6", "5F4736", "281A12", "6A625A", "2B466E", "15223C"


def snow(seed=1, rx=.50, rz=.27):
    return ground(rx, rz, SNOW, "24405E", "F2F6F6", seed, .085)


def cap(at, rx, rz, h=.05, seed=1):
    """Snow that has settled on something."""
    s = blob((0, 0, 0), (rx, h, rz), SNOW, 7, 14, bump=.12, seed=seed)
    return Shape(s.V, s.T, mix(SNOW, "8FAEC6", smooth(.3, -.8, s.V[:, 1] / h))).move(None, at)


def rime_hunt():
    """A stool with a number tag and a quiver against it."""
    s, t = Thing(), Thing()
    s.add(snow(3))
    top = .50
    for k, a in enumerate((25, 150, 270)):
        a = np.radians(a)
        s.add(pole([(-.12 + .27 * np.sin(a), .03, .19 * np.cos(a)), (-.12 + .15 * np.sin(a), top, .10 * np.cos(a))], (.036, .030), GREY_WOOD, seed=k + 1, sides=7, marks=((-15, .1, .8, .034),)))
    s.add(pole([(-.32, .22, .05), (.05, .25, .07)], .018, GREY_WOOD, sides=6, marks=(), seed=4))
    seat = lathe([(0, top - .02), (.24, top - .02), (.265, top), (.27, top + .035), (.245, top + .055), (0, top + .06)], GREY_WOOD, 18)
    s.add(worn(Shape(seat.V * [1, 1, .80], seat.T, seat.C), WOOD_LOW, 2, .5, .4).move(euler(0, 0, -2), (-.12, 0, 0)))
    s.add(cap((-.14, top + .065, -.01), .205, .15, .055, 2))
    # the quiver
    a, b = V3(.33, .05, .12), V3(.22, .66, -.02)
    q = tube(curve([a, (a + b) / 2 + V3(.02, 0, 0), b], 9), np.interp(np.linspace(0, 1, 9), [0, .1, 1], [.060, .078, .092]), LEATHER, 12)
    s.add(worn(q, LEATHER_LOW, 3, .5, .5))
    qp = np.linspace(a, b, 9)
    s.add(along(qp, (.070, .080, .094), -28, .95, .30, .055, LEATHER_LOW, 2), along(qp, (.070, .080, .094), 30, .05, .60, .045, INK, 5), crease=80)
    for k in (.18, .55):
        p = a + (b - a) * k
        s.add(tube([p + .088 * (.86 + .16 * k) * (np.cos(x) * V3(.98, .17, 0) + np.sin(x) * V3(0, .2, .98)) for x in np.linspace(0, 2 * np.pi, 13)[:-1]], .014, LEATHER_LOW, 6, closed=True))
    d = unit(b - a)
    s.add(tube([b + .092 * (np.cos(x) * V3(.98, .17, 0) + np.sin(x) * V3(0, .2, .98)) for x in np.linspace(0, 2 * np.pi, 15)[:-1]], .032, FUR, 8, closed=True))
    for k, (x, z, h) in enumerate(((-.045, .02, .36), (.0, -.03, .41), (.045, .03, .33), (.01, .045, .28))):
        f = b + V3(x, 0, z)
        tip = f + d * h + V3(x * .8, 0, 0)
        s.add(tube([f, tip], .012, "B9A67E", 6))
        for sx in (-1, 1):
            q0, q1 = f + (tip - f) * .38, f + (tip - f) * .97
            out = V3(sx * .050, .0, .02)
            s.add(grid(np.stack([[q0, q0 + out * .9 + d * .03], [(q0 + q1) / 2, (q0 + q1) / 2 + out * 1.1 + d * .03], [q1, q1 + out * .85]]) + [0, 0, .004], NAVY if k % 2 else NAVY_HIGH), crease=80)
    # its number
    t.add(twine([(-.01, .0, -.02), (0, -.02, .0), (.0, -.10, .012)], .010))
    sh, card = tag(.21, .29, seed=2)
    t.add(card.move(None, (0, -.05, 0)))
    n = figures("3", sh, .36, .30, .48, .38, thick=.17)
    t.add(n.move(None, (0, -.05, 0)), crease=80)
    return s, t, (-.13, .515, .232)


def watchtowers():
    """A spyglass in a wooden fork."""
    s, t = Thing(), Thing()
    s.add(snow(5))
    s.add(pole([(.02, .02, 0), (.0, .36, 0), (.01, .56, 0)], (.055, .046, .044), GREY_WOOD, seed=2, marks=((-25, .02, .75, .050), (30, .95, .4, .040))))
    for x in (-1, 1):
        s.add(pole([(.01, .50, 0), (x * .10, .60, 0), (x * .125, .73, .01)], (.040, .034, .026), GREY_WOOD, seed=3 + x, sides=8, marks=()))
    for at, r, k in (((-.22, .10, .06), (.17, .10, .12), 2), ((.24, .09, .02), (.15, .09, .11), 5), ((-.03, .08, .15), (.12, .07, .08), 8), ((.12, .20, -.05), (.12, .08, .09), 9)):
        s.add(stone(at, r, "6F7D8B", "1E2A3A", "93A3B0", k))
    s.add(cap((-.22, .19, .05), .14, .09, .04, 4), cap((.24, .165, .01), .12, .08, .035, 6))
    # the glass: three drawn tubes, the thick one in worn leather
    d = unit(V3(-.96, .27, .06))
    at = lambda q: d * q + V3(0, .05, 0)
    def part(a, b, r0, r1, c, low, k):
        q = tube(np.linspace(at(a), at(b), 6), np.linspace(r0, r1, 6), c, 14)
        q = Shape(q.V, q.T, mix(c, low, np.clip(.75 * smooth(.02, -.06, q.V[:, 1] - at((a + b) / 2)[1] - (q.V[:, 0] - at((a + b) / 2)[0]) * d[1] / d[0]) + .25 * waves(q.V, k, 14), 0, 1)))
        t.add(q)
        t.add(along(np.linspace(at(a), at(b), 6), (r0, r1), -30, .06, .95, .046, mix(low, INK, .6), k), along(np.linspace(at(a), at(b), 6), (r0, r1), 34, .9, .3, .026, low, k + 3), crease=80)
    part(-.42, -.10, .058, .062, BRONZE, BRONZE_LOW, 1)
    part(-.12, .16, .074, .078, NAVY, NAVY_LOW, 2)
    part(.14, .44, .090, .098, LEATHER, LEATHER_LOW, 3)
    for q, r in ((-.42, .066), (-.11, .084), (.15, .100), (.43, .112)):
        t.add(tube(np.linspace(at(q - .022), at(q + .022), 4), [r * .94, r, r, r * .94], BRONZE, 14))
    lens = tube(np.linspace(at(.452), at(.458), 2), .088, "8FC6DD", 14)
    t.add(lens, glow=.25)
    return s, t, (.005, .66, .03)


def whispers_in_the_brush():
    """A number tag in a frozen bush."""
    s, t = Thing(), Thing()
    s.add(snow(7, .50, .28))
    r = np.random.default_rng(4)
    spread = np.r_[np.linspace(-1.15, -.25, 6), np.linspace(.12, 1.15, 6)]
    for k, a in enumerate(spread):
        z, L = r.uniform(-.9, .1), r.uniform(.78, 1.02) * (1 - .20 * abs(a))
        foot, tip = V3(.14 * a, .05, .06 * z), V3(np.sin(a) * L * .58, np.cos(a * .85) * L, z * .20)
        mid = (foot + tip) / 2 + V3(-.09 * np.sign(a) * (abs(a) + .3), .04, .02)
        stem = curve([foot, mid, tip], 12)
        s.add(pole([foot, mid, tip], (.034, .024, .012), "4B3A30", "150F12", "7A6658", k, 6, marks=(), rough=.12))
        for q, up in ((6, .17), (9, .12)):
            p, o = stem[q], np.sign(a) * (1 if k % 2 else -1)
            s.add(pole([p, p + V3(o * .05, up * .5, .02), p + V3(o * .065, up, .02)], (.015, .011, .006), "4B3A30", "150F12", "7A6658", k + 20, 5, marks=(), rough=.1, n=5))
        if k % 2:                                      # rime lies along the upper side of a branch
            q = stem[5:11] + [0, .020, .010]
            s.add(tube(q, [.012, .034, .040, .036, .026, .008], mix(SNOW, "9DB9CD", .15 + .3 * r.random()), 8, flat=.8))
    s.add(cap((-.20, .09, .10), .17, .10, .07, 5), cap((.22, .09, .06), .15, .10, .06, 8))
    t.add(twine([(-.03, .04, -.03), (.0, .015, .0), (.02, -.04, .01), (.0, -.12, .012)], .011))
    sh, card = tag(.31, .44, seed=4)
    t.add(card.move(None, (0, -.05, .0)))
    t.add(figures("47", sh, .36, .15, .46, .28, thick=.15).move(None, (0, -.05, 0)), crease=80)
    return s, t, (-.02, .72, .17)


def standing_coat(add, colour="2F4569", low="0E1526", light="5B7398", fur="6B4C36", fur_low="21160F"):
    """A long winter coat on a wooden stand, buttoned up, its sleeves hanging. add: gets the finished shapes."""
    from ink import fluff, surface
    rows = refine([(.19, .330, .205), (.34, .300, .190), (.60, .232, .150), (.76, .238, .150), (.92, .262, .148), (1.00, .240, .132), (1.055, .150, .105), (1.085, .105, .090)], 22)
    n = 60
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    t = np.linspace(1, 0, 22)[:, None]
    k = 1 + .085 * t ** 1.5 * (np.sin(7 * a + 1.1 * np.sin(2 * a)) + .3 * np.sin(15 * a + 2)) + .012 * np.sin(4 * a + 9 * t)
    G = np.stack([rows[:, [1]] * np.sin(a) * k, rows[:, [0]] + .018 * noise(n, 5, 4) * t ** 3, rows[:, [2]] * np.cos(a) * k], -1)
    f = np.sin(7 * a + 1.1 * np.sin(2 * a))
    C = mix(colour, light, np.clip(.42 * np.clip(f, 0, 1) * t + .30 * smooth(.86, 1.02, G[..., 1]), 0, 1))
    C = mix(C, low, np.clip(.70 * np.clip(-f, 0, 1) * t + .55 * smooth(.30, .17, G[..., 1]) + .35 * np.exp(-((G[..., 1] - .62) / .05) ** 2) * (.5 + .5 * np.sin(9 * a)), 0, .92))
    add(grid(G, C, closed=True), grid((G * [.95, 1, .95])[:, ::-1], low, closed=True), crease=80)
    at, r, c, _ = surface(G)
    col = lambda d: d / 360 * c                         # degrees round the coat, 0 in front
    row = lambda y: np.interp(y, G[:, 0, 1], np.arange(r))
    def line(ys, ds, w, tone, seed, dry=.35):
        P, N = at(row(np.asarray(ys, float)), col(np.asarray(ds, float)))
        add(stroke(P, N, w, tone, seed, dry), crease=80)
    q = np.linspace(0, 1, 20)
    line(1.03 - .83 * q, 7 + 5 * q, .034, INK, 3, .12)      # where it closes
    for d, y0, y1, w, seed in ((-34, .60, .22, .055, 4), (36, .56, .22, .050, 6), (-62, .52, .24, .045, 7), (64, .54, .25, .045, 9)):
        line(y0 + (y1 - y0) * q, d + 4 * q, w, mix(low, INK, .4), seed)
    for y in (.93, .80, .67, .54):
        P, N = at(row(np.array([y])), col(np.array([-6.])))
        add(disc(P[0] + N[0] * .008, .024, "D9CBA6", N[0], .014))
    for s in (1, -1):                                   # pocket flaps
        line(np.full(7, .50) - .012 * np.linspace(0, 1, 7), s * np.linspace(24, 50, 7), .030, INK, 11 + s, .1)
    B = np.array([at(row(np.full(41, .625)), col(np.linspace(0, 360, 41)))[0] + at(row(np.full(41, .625)), col(np.linspace(0, 360, 41)))[1] * .008])[0]
    add(tube(B[:-1], .017, mix(fur_low, "4A3222", .7), 6, closed=True))       # a belt that gives it a waist
    for s in (1, -1):                                   # sleeves, away from the body
        p = curve([(s * .175, .985, .0), (s * .268, .930, .01), (s * .345, .770, .03), (s * .385, .590, .06), (s * .392, .470, .085)], 14)
        T = tube(p, np.interp(np.linspace(0, 1, 14), [0, .2, .6, 1], [.075, .092, .080, .078]), "FFFFFF", 16, caps=False).V.reshape(14, 16, 3)
        o = unit(T - p[:, None])
        w = np.sin(3 * np.linspace(0, 2 * np.pi, 16, endpoint=False) + 7 * np.linspace(0, 1, 14)[:, None])
        T = T + o * (.006 * w)[..., None]
        D = mix(mix(colour, light, np.clip(.45 * np.clip(o[..., 1], 0, 1) + .2 * np.clip(w, 0, 1), 0, 1)), low, np.clip(.55 * np.clip(-o[..., 0] * s, 0, 1) + .25 * np.clip(-w, 0, 1), 0, 1))
        add(grid(T, D, closed=True), crease=80)
        add(along(p, .083, 28 * s, .30, .92, .045, mix(low, INK, .4), 20 + s), crease=80)
        way = unit(p[-1] - p[-2])
        e = np.linspace(0, 2 * np.pi, 16, endpoint=False)
        u = unit(np.cross(way, [0, 0, 1]))
        add(fluff(p[-1] + .072 * (np.cos(e)[:, None] * u + np.sin(e)[:, None] * np.cross(way, u)), .034, fur, fur_low, seed=30 + s, sides=8), crease=85)
        add(fan(p[-1] + .070 * (np.cos(e)[:, None] * u + np.sin(e)[:, None] * np.cross(way, u)) + way * .004, INK), fan((p[-1] + .070 * (np.cos(e)[:, None] * u + np.sin(e)[:, None] * np.cross(way, u)) + way * .004)[::-1], INK))
    e = np.linspace(0, 2 * np.pi, 24, endpoint=False)
    add(fan(np.stack([.135 * np.sin(e), 0 * e + 1.075, .108 * np.cos(e)], -1), low), fan(np.stack([.135 * np.sin(e), 0 * e + 1.075, .108 * np.cos(e)], -1)[::-1], low))
    e = np.linspace(0, 2 * np.pi, 30, endpoint=False)      # a thick fur collar, open in front
    add(fluff(np.stack([.150 * np.sin(e), 1.085 - .055 * np.clip(np.cos(e), 0, 1) ** 2 + .020 * np.clip(-np.cos(e), 0, 1), .122 * np.cos(e)], -1), .060, fur, fur_low, seed=34, sides=10), crease=85)


def even_skeletons_get_cold():
    """A winter coat on a stand, ready for somebody. Its label is the moving part."""
    s, t = Thing(), Thing()
    s.add(snow(9, .50, .30))
    s.add(pole([(0, .06, -.01), (0, .60, -.01), (0, 1.02, -.01)], (.034, .030, .027), GREY_WOOD, seed=3, sides=9, marks=(), n=6), crease=60)
    for x, z in ((-.27, .15), (.27, .15), (.0, -.24)):
        s.add(pole([(0, .165, -.01), (x * .55, .115, z * .55), (x, .055, z)], (.032, .030, .028), GREY_WOOD, seed=4, sides=8, marks=(), n=5), crease=60)
    standing_coat(s.add)
    t.add(twine([(-.02, .05, -.02), (.0, .0, .006), (.0, -.08, .012)], .009))
    sh, card = tag(.15, .21, seed=6)
    t.add(card.move(None, (0, -.03, 0)))
    for k, (a_, b_) in enumerate(((.38, .80), (.58, .72), (.78, .60))):
        t.add(sh.ink([(a_, .20), (a_ + .02, b_)], .020, INK, k, .5).move(None, (0, -.03, 0)), crease=80)
    return s, t, (-.105, .660, .185)


def lost_brother():
    """One mitten on a stake."""
    s, t = Thing(), Thing()
    s.add(snow(11, .46, .27))
    s.add(pole([(.02, .02, 0), (-.01, .3, 0), (.0, .56, 0)], (.062, .052, .046), GREY_WOOD, seed=5, marks=((-22, .02, .8, .052), (30, .95, .3, .040))))
    s.add(pole([(-.42, .04, -.06), (-.38, .34, -.06)], (.050, .040), GREY_WOOD, seed=8, sides=8, marks=((-10, .1, .8, .04),)))
    s.add(cap((-.38, .355, -.06), .060, .055, .035, 3))
    s.add(pole([(-.50, .24, -.02), (-.15, .27, .01), (.02, .24, .065), (.40, .10, .10)], (.026, .030, .030, .022), GREY_WOOD, seed=9, sides=7, marks=((5, .1, .6, .03),)))
    s.add(cap((-.20, .30, .0), .13, .035, .028, 6))
    # the mitten, thumb and all
    n = 13
    y = np.linspace(0, 1, n)
    wide = np.interp(y, [0, .12, .22, .32, .55, .78, .92, 1], [.115, .118, .098, .128, .155, .142, .095, .02])
    P = np.stack([.012 * np.sin(3 * y), -.02 + .50 * y, 0 * y], -1)
    g = tube(P, wide, "FFFFFF", 18, caps=False).V.reshape(n, 18, 3)
    g = P[:, None] + (g - P[:, None]) * [1, 1, .52]
    C = np.empty_like(g)
    a = np.linspace(0, 2 * np.pi, 18, endpoint=False)
    C[:] = mix(DEEP, DEEP_LOW, np.clip(.35 * waves(g.reshape(-1, 3), 2, 12).reshape(n, 18), 0, 1))
    C[:3] = mix(FUR, FUR_LOW, np.clip(.5 + .5 * np.sin(6 * a), 0, 1))
    body = grid(g, C, closed=True)
    t.add(body, crease=80)
    G = dyed(g, C)
    for u0 in (.44, .60):                              # the knitted pattern, almost washed out
        at_ = lambda u, v: None
        v = np.linspace(-.23, .23, 13)
        x = np.interp(u0, y, wide) * np.sin(v * 2 * np.pi)
        z = np.interp(u0, y, wide) * .52 * np.cos(v * 2 * np.pi)
        zig = .018 * np.where(np.arange(13) % 2, 1, -1)
        Q = np.stack([x + np.interp(u0, y, P[:, 0]), -.02 + .50 * u0 + zig, z], -1)
        t.add(stroke(Q, unit(Q * [1, 0, 3.6]), .022, "A9BFD2", 2, 0), crease=80)
    th = curve([(.05, .10, .015), (.165, .165, .03), (.225, .26, .035), (.225, .325, .035)], 9)
    tb = tube(th, np.interp(np.linspace(0, 1, 9), [0, .3, .75, 1], [.055, .064, .058, .018]), DEEP, 11)
    t.add(worn(Shape((tb.V - [0, 0, .02]) * [1, 1, .8] + [0, 0, .02], tb.T, tb.C), DEEP_LOW, 4, .5, .4), crease=80)
    c = tube(curve([(0, -.045, 0), (0, .055, 0)], 6), [.095, .125, .128, .128, .122, .10], FUR, 16)
    t.add(worn(Shape(c.V * [1, 1, .60], c.T, c.C), FUR_LOW, 7, .6, .6, scale=30))
    t.add(brush(G, [(.24, .55, .92, .035, .8), (.62, .92, .10, .035, -.6)], DEEP_LOW, 6, lift=.004), crease=80)
    return s, t, (.0, .56, .0)


# ---------------------------------------------------------------- Sentenced: greyed bone, black, worn red
SLATE, SLATE_LOW, SLATE_HIGH = "75654F", "2A2119", "A4926F"
OLD, OLD_LOW, OLD_HIGH, BLACK_IRON, IRON_HIGH = "4F3B2B", "1D140F", "8E7658", "2B2829", "7E766C"
RED, RED_LOW, RED_HIGH, ASHEN, ASHEN_LOW = "8A1D1F", "430F12", "9A4438", "D8CBAE", "8E7F64"


# for what has to stand out from pale AND dark soil: nothing of a middle brightness
PALE, PALE_LOW, WORN, BASALT, BASALT_LOW, PENNANT, PENNANT_LOW = "F4E9CC", "DCCBA2", "C9B78E", "3B2E24", "120D0A", "780B14", "2A0709"


def capped(s, dark=BASALT, low=BASALT_LOW, pale=WORN, seed=1, edge=.50, scale=7):
    """Dark stone, worn to the colour of old bone where it looks up. The border is ragged like a dry brush, not a slow fade."""
    N = np.zeros_like(s.V)
    f = np.cross(s.V[s.T[:, 1]] - s.V[s.T[:, 0]], s.V[s.T[:, 2]] - s.V[s.T[:, 0]])
    for k in range(3):
        np.add.at(N, s.T[:, k], f)
    up = unit(N)[:, 1]
    C = mix(dark, low, np.clip(.55 * waves(s.V, seed, scale) + .5 * smooth(.35, -.2, up) * smooth(s.V[:, 1].min() + .07, s.V[:, 1].min(), s.V[:, 1]), 0, .85))
    k = smooth(edge, edge + .16, up + .22 * waves(s.V, seed + 2, 2.6 * scale) + .12 * waves(s.V, seed + 5, 7 * scale))
    return Shape(s.V, s.T, mix(C, mix(pale, "8B7650", .55 * np.clip(waves(s.V, seed + 7, 2 * scale), 0, 1)), k))


def finer(s, h):
    """The same shape in smaller triangles, so that colour can change across a plane."""
    from light import split
    V, T, C = np.asarray(s.V, float), s.T, np.asarray(s.C, float)
    n = np.zeros((len(V), 3))
    V, _, _, C, _, T = split(V, n, n + [0, 0, 1], C, n, T, h)
    return Shape(V, T, C)


def earth(seed=1, rx=.50, rz=.27, dry=True):
    g = ground(rx, rz, "54422F", "35281C", "6B573E", seed, .075)
    if not dry:
        return g
    r = np.random.default_rng(seed)
    spots = [(sx * rx * r.uniform(.70, .86), .05, rz * r.uniform(-.35, .35)) for sx in (-1, 1)] + [(rx * r.uniform(-.3, .3), .05, -rz * .7)]
    return join(g, blades(spots, "D8BC7C", "3A2C1C", (.10, .19), .022, seed, .7, 5))


def key(L=.36, colour=BLACK_IRON, bit=1, seed=1):
    """An old key that hangs from the origin."""
    out = [ring((0, -.045, 0), .046, .011, colour, (0, 0, 1), 12), pole([(0, -.09, 0), (0, -L, 0)], (.015, .014), colour, INK, IRON_HIGH, seed, 8, marks=(), rough=.02)]
    for k, y in enumerate((-L + .025, -L + .085)):
        out.append(box((.075 - .02 * k, .026, .018), colour, bevel=.008, at=(bit * .045, y, 0)))
    out.append(turned([(.0, -.012), (.034, -.012), (.036, .0), (.034, .012), (0, .012)], colour, 10, (0, -.105, 0)))
    return join(*out)


def the_warden():
    """A ring of keys on a nail in a fence post."""
    s, t = Thing(), Thing()
    s.add(earth(2))
    s.add(pole([(-.02, .02, 0), (.01, .5, 0), (-.01, 1.04, 0)], (.108, .098, .092), OLD, OLD_LOW, OLD_HIGH, 4, 8, ((-30, .02, .55, .065), (28, .98, .45, .055), (-5, .30, .02, .04))))
    s.add(pole([(.02, .60, -.05), (.30, .58, -.06), (.50, .53, -.05)], (.056, .052, .036), OLD, OLD_LOW, OLD_HIGH, 6, 7, ((0, .1, .8, .045),)))
    s.add(pole([(-.03, .27, -.05), (-.34, .22, -.06), (-.50, .20, -.02)], (.054, .050, .032), OLD, OLD_LOW, OLD_HIGH, 7, 7, ((0, .1, .8, .045),)))
    s.add(ring((0, .93, 0), .104, .024, BLACK_IRON, (0, 1, 0), 14))
    s.add(tube(curve([(0, .80, .05), (0, .80, .16), (.0, .835, .19)], 7), [.024, .022, .022, .02, .02, .02, .016], BLACK_IRON, 8))
    t.add(ring((0, -.125, .0), .125, .013, "A29B90", (.1, 0, 1), 18))
    for x, a, L, c, b in ((-.055, -22, .37, "C2BBAE", -1), (.050, 15, .33, "D8AE62", 1), (.0, -2, .43, "A29B90", 1)):
        t.add(key(L, c, b).move(euler(0, 0, a), (x, -.215, .02 + .02 * (b > 0))))
    return s, t, (0, .815, .165)


def palisade():
    """Three stakes of a fence, with a rag someone tied to it."""
    s, t = Thing(), Thing()
    s.add(earth(5, .52))
    for k, (x, h, a) in enumerate(((-.31, .80, 4), (.02, .98, -2), (.33, .74, -6))):
        p = np.array([(0, .02, 0), (0, h * .55, 0), (0, h * .80, 0), (0, h, 0)]) @ euler(0, 0, a).T + [x, 0, 0]
        s.add(pole(p, (.098, .092, .090, .012), OLD, OLD_LOW, OLD_HIGH, 3 + k, 8, ((-28, .03, .5, .06), (26, .70, .30, .05)), cut=False, tip="A08763"))
    s.add(pole([(-.52, .40, .10), (.0, .44, .115), (.53, .41, .10)], (.045, .052, .044), OLD, OLD_LOW, OLD_HIGH, 9, 7, ((5, .05, .5, .045), (20, .95, .6, .035))))
    s.add(ring((.02, .43, .02), .118, .018, TWINE, (0, 1, .15), 14))
    t.add(knot((0, 0, .02), RED, RED_LOW, ((-.10, -.36), (.09, -.26)), .13, .046, 3))
    return s, t, (.02, .465, .165)


def flag(w=.62, h=.42, colour=RED, low=RED_LOW, bars=(), seed=1, torn=.16, thick=.018, wave=.055):
    """A worn banner that flies to the right of the origin. bars: (height, width, colour) painted across it."""
    rows, cols = 9, 12
    u, v = np.meshgrid(np.linspace(0, 1, rows), np.linspace(0, 1, cols), indexing="ij")
    fringe = 1 - torn * (np.abs(noise(rows, 2, seed, False)) + .5 * (np.arange(rows) % 2))
    x = v * w * (1 + (fringe[:, None] - 1) * v ** 2)
    y = .10 - u * h * (1 - .10 * v) - .10 * v ** 1.6 + .018 * np.sin(5 * v + seed)
    z = wave * np.sin(6.2 * v + .9 * u + seed) * v ** .6
    G = np.stack([x, y, z], -1)
    fold = np.cos(6.2 * v + .9 * u + seed)
    C = mix(colour, low, np.clip(.45 * np.clip(-fold, 0, 1) + .28 * waves(G.reshape(-1, 3), seed, 8).reshape(rows, cols) + .40 * smooth(.75, 1, u) + .5 * smooth(.12, 0, v), 0, 1))
    s = Sheet(G, C, thick)
    out = [s.shape]
    for k, (y0, width, c) in enumerate(bars):
        out.append(s.ink([(y0 + .02, .10), (y0 - .02, .5), (y0 + .03, .90)], width, c, seed + k, .5, 14))
    out.append(s.ink([(.06, .16), (.45, .19), (.92, .15)], .040, mix(low, INK, .4), seed + 9, .5))
    out.append(s.ink([(.10, .66), (.5, .70), (.88, .66)], .045, mix(low, INK, .2), seed + 11, .6))
    return s, join(*out)


def wall_piece(add, x=0, seed=1):
    """What is left of a low wall: three courses of squared stone, dark, with pale worn tops."""
    r = np.random.default_rng(seed)
    for y, xs in ((.05, (-.26, .02, .29)), (.21, (-.17, .13)), (.36, (-.22,))):
        for q in xs:
            w = r.uniform(.24, .29)
            add(capped(finer(box((w, .155, r.uniform(.24, .29)), BASALT, euler(0, r.uniform(-7, 7), r.uniform(-3, 3)), (x + q, y + .075, r.uniform(-.02, .02)), .034), .05), seed=int(100 * abs(q)) + seed))


def hold_the_fort():
    """A guard's pennant on a piece of old wall. It climbs its pole while the guard is held."""
    s, t = Thing(), Thing()
    s.add(earth(4, .50))
    wall_piece(s.add, .05, 3)
    s.add(pole([(-.23, .02, -.17), (-.205, .6, -.06), (-.20, 1.14, 0)], (.036, .032, .028), OLD, OLD_LOW, OLD_HIGH, 3, 8, ((-20, .3, .8, .03),)))
    s.add(turned([(0, -.03), (.040, -.03), (.046, 0), (.036, .035), (0, .055)], BLACK_IRON, 10, (-.20, 1.15, 0)))
    t.add(flag(.58, .40, PENNANT, PENNANT_LOW, ((.46, .150, PALE),), 2, wave=.035)[1].move(None, (.02, .04, 0)), sheer=.65)
    for y in (.10, -.20):
        t.add(ring((0, y, 0), .040, .013, TWINE, (0, 1, 0), 10))
    return s, t, (-.20, .90, .0)


def bounty_hunter():
    """A notice on a board: a hooded head drawn with a wet brush, no name."""
    s, t = Thing(), Thing()
    s.add(earth(8, .46))
    s.add(pole([(.0, .02, -.03), (-.01, .5, -.03), (.0, 1.10, -.03)], (.068, .060, .054), OLD, OLD_LOW, OLD_HIGH, 2, 8, ((-24, .02, .4, .05), (24, .30, .05, .04))))
    for k, (y, a, w) in enumerate(((.89, 2.0, .74), (.70, -1.5, .70), (.52, 1.0, .72))):
        b = worn(box((w, .175, .042), OLD, euler(0, 0, a), (.01, y, .040), .014), OLD_LOW, k + 2, .6, .35, scale=7)
        s.add(Shape(b.V, b.T, mix(b.C, OLD_HIGH, .30 * np.clip(waves(b.V * [.3, 3, 1], k, 12), 0, 1))))
    for x, y, a in ((-.29, .93, 8), (.31, .60, -12), (.29, .93, -5)):       # what is left of older ones
        s.add(Sheet(cloth_grid(.11, .10, 4, 4, .006, 1, 3, .3) @ euler(0, 0, a).T + [x - .05, y + .04, .072], ASHEN_LOW, .008).shape)
        s.add(disc((x, y + .02, .080), .014, BLACK_IRON, h=.014, n=8))
    r, c = 11, 9
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    G = np.stack([.205 * v * (1 + .02 * np.sin(7 * u)), .045 - .56 * u - .015 * np.sin(3 * v + 1) * u, .010 + .085 * np.clip(u - .72, 0, 1) ** 1.3 * (1 + .6 * v) + .012 * v ** 2], -1)
    C = mix(PAPER, PAPER_LOW, np.clip(.30 * waves(G.reshape(-1, 3), 4, 10).reshape(r, c) + .5 * smooth(.8, 1, np.abs(v)) + .5 * smooth(.86, 1, u) + .3 * smooth(.1, 0, u), 0, 1))
    p = Sheet(G, C, .012)
    t.add(p.shape)
    a = np.linspace(0, 2 * np.pi, 20, endpoint=False)
    hood = curve([(.165, .52), (.21, .36), (.31, .315), (.395, .36), (.42, .37), (.445, .22), (.49, .13), (.60, .10), (.60, .5), (.60, .90), (.49, .87), (.445, .78), (.42, .64), (.395, .65), (.31, .69), (.21, .66), (.165, .52)], 48)
    P, N = p.at(*hood[:-1].T)                          # a hood and shoulders, laid down wet
    c, nc = p.at(.40, .50)
    q = fan(P + N * .005, INK, c + nc * .005)
    t.add(q if np.cross(q.V[q.T[5, 1]] - q.V[q.T[5, 0]], q.V[q.T[5, 2]] - q.V[q.T[5, 0]]) @ nc > 0 else Shape(q.V, q.T[:, ::-1], q.C))
    void = [(.318 - .078 * np.cos(x), .490 - .115 * np.sin(x)) for x in a]      # the opening of the hood
    P, N = p.at(*np.array(void).T)
    c, nc = p.at(.318, .490)
    q = fan(P + N * .009, mix(PAPER, PAPER_LOW, .35), c + nc * .009)
    t.add(q if np.cross(q.V[q.T[5, 1]] - q.V[q.T[5, 0]], q.V[q.T[5, 2]] - q.V[q.T[5, 0]]) @ nc > 0 else Shape(q.V, q.T[:, ::-1], q.C))
    t.add(p.ink([(.70, .14), (.69, .5), (.71, .84)], .028, INK, 3, .4), p.ink([(.79, .14), (.78, .62)], .026, INK, 4, .5), crease=80)
    P, N = p.at(.86, .74)
    t.add(worn(disc(P + N * .012, .052, RED, N, .026, 14), RED_LOW, 2, .6, .4))
    P, N = p.at(.055, .5)
    t.add(tube([P, P + N * .04], [.016, .012], BLACK_IRON, 8), disc(P + N * .045, .027, BLACK_IRON, N, .018, 10))
    return s, t, (.02, .93, .072)


def parcel(size=(.62, .36, .38), colour="A5834F", low="5A4227", string=TWINE, seed=1, at=(0, 0, 0), turn=0, cord=True):
    """Something wrapped in brown paper and tied with string."""
    w, h, d = size
    b = box((1, 1, 1), colour, bevel=.10)
    V = b.V.copy()
    full = 1 + .055 * np.cos(np.pi * V[:, [1]]) * np.cos(np.pi * V[:, [2]] * .8)
    V = V * [w, h, d] * np.c_[full, 1 + .04 * np.cos(np.pi * V[:, [0]]), full]
    V = V + .010 * np.stack([waves(b.V, seed + k, 5) for k in range(3)], -1)
    s = Shape(V, b.T, mix(b.C, low, np.clip(.45 * np.clip(waves(b.V, seed, 6), 0, 1) + .5 * smooth(-.1, -.5, b.V[:, 1]), 0, .9)))
    out = [s.move(None, (0, h / 2, 0))]
    if cord:
        q = np.linspace(0, 2 * np.pi, 25)[:-1]
        sq = lambda x: np.sign(x) * np.abs(x) ** .22
        out.append(tube(np.stack([0 * q + .09, h / 2 + (h / 2 + .020) * sq(np.sin(q)), (d / 2 + .016) * sq(np.cos(q))], -1), .015, string, 6, closed=True))
        out.append(tube(np.stack([(w / 2 + .006) * sq(np.sin(q)), 0 * q + h / 2 + .02, (d / 2 + .016) * sq(np.cos(q))], -1), .015, string, 6, closed=True))
    return join(*out).move(euler(0, turn, 0), at)


def smugglers_run():
    """The parcel that is carried (parcel.py), larger and with its label hanging in front. The label says nothing."""
    from parcel import SIZE as own, shapes
    s, t, k = Thing(), Thing(), 2.05
    s.add(earth(6, .54, .32))
    for q, crease in shapes(card=False):
        s.add(Shape(q.V * k, q.T, q.C).move(euler(0, -7, 0), (0, own[1] * k / 2 + .055, 0)), crease=crease)
    t.add(twine([(-.02, .05, -.05), (0, .012, .0), (.0, -.09, .014)], .012))
    sh, card = tag(.21, .28, "EBDDB8", "9C8558", seed=5)
    t.add(card.move(None, (0, -.040, 0)))
    for a_, b_, w, tone, seed in ((.46, .82, .040, INK, 4), (.72, .66, .040, RED, 7)):
        t.add(sh.ink([(a_, .20), (a_ - .03, .45), (a_ + .02, b_)], w, tone, seed, .4).move(None, (0, -.040, 0)), crease=80)
    return s, t, (.150, .430, .335)


def banner(cloth, bars, low, seed, dark=False):
    s, t = Thing(), Thing()
    s.add(earth(seed, .46, .27))
    for k, (x, z, q) in enumerate(((-.30, .03, .13), (-.02, .12, .12), (.04, -.09, .13), (-.17, -.12, .11))):
        b = stone((x, .10, z), (q * 1.15, q * .8, q), SLATE, SLATE_LOW, SLATE_HIGH, seed + k, .12)
        s.add(capped(b, seed=seed + k, edge=.62) if dark else b)
    s.add(pole([(-.16, .04, -.02), (-.125, .6, -.01), (-.11, 1.12, 0)], (.044, .038, .032), OLD, OLD_LOW, OLD_HIGH, seed, 8, ((-22, .15, .6, .035), (20, .9, .4, .03)), tip="93795A"))
    t.add(flag(.66, .50, cloth, low, bars, seed, wave=.030 if dark else .055)[1].move(None, (.02, .10, 0)), sheer=.75 if dark else 0)
    for y in (.16, -.24):
        t.add(ring((0, y, 0), .044, .014, TWINE, (0, 1, 0), 10))
    return s, t


def gallows_standard():
    """The red banner."""
    return *banner(RED, ((.50, .150, ASHEN),), RED_LOW, 3), (-.115, .90, .0)


def rival_standard():
    """The pale banner."""
    return *banner(PALE, ((.34, .115, INK), (.68, .115, INK)), PALE_LOW, 5, dark=True), (-.115, .90, .0)


def two_banners():
    """The red one flies, the pale one leans behind it."""
    s, t = banner(RED, ((.50, .150, ASHEN),), RED_LOW, 3)
    s.add(pole([(.06, .06, -.12), (-.12, .5, -.15), (-.27, .96, -.17)], (.036, .032, .026), OLD, OLD_LOW, OLD_HIGH, 8, 7, ((0, .2, .7, .03),)))
    pale = flag(.36, .46, ASHEN, ASHEN_LOW, ((.36, .062, INK), (.66, .062, INK)), 6, .10)[1]
    m = Shape(pale.V * [-1, 1, 1], pale.T[:, ::-1], pale.C).move(euler(0, 0, 17), (-.265, .84, -.15))
    s.add(m)
    return s, t, (-.115, .90, .0)


# ---------------------------------------------------------------- Fire: bone, black, leather; orange only where it burns
def crust(seed=1, rx=.50, rz=.27, cracks=0):
    g = ground(rx, rz, "7D746F", "3F3A40", "9A908A", seed, .085)
    return g


def crack(points, width=.030, y=.092):
    """A gap in the crust that still glows."""
    p = curve(np.array([(x, y, z) for x, z in points]), 4 * len(points))
    n = np.tile([0, 1, .001], (len(p), 1))
    return stroke(p, n, width * 1.9, INK, 1, 0, .002), stroke(p, n, width, FLAME, 2, 0, .006)


def ember_walk():
    """A tally board on hot ground, one corner burning."""
    s, t = Thing(), Thing()
    s.add(crust(3, .50, .30))
    for q in (((-.36, .06), (-.20, .13), (-.05, .19), (.10, .17)), ((.10, .17), (.26, .10), (.40, .05)), ((-.05, .19), (-.02, .25))):
        a, b = crack(q, .028)
        s.add(a, crease=80); s.add(b, glow=.9, crease=80)
    r, c = 9, 7
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    wide = .245 * np.interp(u, [0, .08, .2, 1], [.80, .97, 1, .94])
    G = np.stack([v * wide, .80 - .78 * u + .02 * np.cos(2 * v) * (u < .1), .012 * np.sin(4 * u + v)], -1)
    G[0, -2:, 1] -= [.05, .13]; G[1, -1, 1] -= .05; G[0, -1, 0] -= .05
    C = mix("D0AE7C", "6A4C30", np.clip(.45 * waves(G.reshape(-1, 3) * [2.4, .4, 1], 3, 9).reshape(r, c) + .35 * smooth(.75, 1, u), 0, 1))
    burnt = smooth(.36, .10, np.hypot(G[..., 0] - .24, G[..., 1] - .78))
    C = mix(C, "120D0F", burnt)
    b = Sheet(G, C, .055)
    R, at = euler(-10, -6, 7), V3(-.03, .035, .03)
    lay = lambda x, **k: s.add(x.move(R, at), **k)
    lay(b.shape)
    lay(figures("tally", b, .26, .17, .26, .62, "2A1A12", 2, .13), crease=80)
    lay(figures("tally3", b, .60, .17, .24, .62, "2A1A12", 5, .13), crease=80)
    P, N = b.at(.075, .20)
    lay(disc(P + N * .003, .026, INK, N, .006, 10))
    for q, w in (((.02, .60), .016), ((.20, .78), .014)):
        P, N = b.at(*q)
        lay(stone(P + N * .012, (w, w, w), FLAME, "8A2A12", seed=2, rows=5, sides=7), glow=.8)
    for x, z, k in ((.32, .02, 3), (-.34, -.05, 6)):
        s.add(stone((x, .11, z), (.12, .075, .10), "221D22", "0C0A0F", "9A8F8A", k, .14))
    for q, g in flame(.34, .085, 2, .05) + [(x.move(None, (-.075, -.02, -.01)), g) for x, g in flame(.20, .055, 5, -.03, False)]:
        t.add(q, glow=g, crease=80)
    return s, t, (.185, .755, .06)


def crown_ring(add, at, r=.36, h=.15, squash=.80, tips=7, scale=1.):
    """A beaten iron crown: a band and pick points."""
    at = np.asarray(at, float)
    a = np.linspace(0, 2 * np.pi, 28, endpoint=False)
    band = lambda q, y, k: np.stack([r * q * np.sin(a) * (1 + .012 * np.sin(5 * a + k)), np.full(28, y) + .010 * np.sin(3 * a + 1), r * q * squash * np.cos(a)], -1)
    G = np.array([band(.93, .0, 0), band(.97, .0, 0), band(1.0, .03, 0), band(1.0, h * .8, 1), band(.98, h, 1), band(.92, h, 1), band(.90, h * .3, 1)])
    C = mix("4A4042", "141014", np.clip(.5 * waves(G.reshape(-1, 3), 4, 9).reshape(7, 28) + np.array([.6, .5, .3, .0, 0, .3, 1.])[:, None], 0, 1))
    add(grid(G * scale, C, closed=True).move(None, at))
    for y in (.030, h * .86):
        add(ring(at + V3(0, y * scale, 0), r * 1.005 * scale, .017 * scale, BRONZE, (0, 1, 0), 26, squash))
    for k in range(tips):
        b = 2 * np.pi * k / tips
        o = V3(np.sin(b), 0, squash * np.cos(b))
        H = (.36 if k == 0 else .25 + .05 * (k % 2)) * 1.0
        p = curve([o * r * .985 + V3(0, .02, 0), o * r * 1.03 + V3(0, h, 0), o * r * 1.02 + V3(0, h + H * .55, 0), o * r * .90 + V3(0, h + H, 0)], 9)
        rad = np.interp(np.linspace(0, 1, 9), [0, .25, .6, 1], [.036, .046, .036, .004])
        q = tube(p * scale, rad * scale, "8A7C6E", 8, flat=.8)
        add(Shape(q.V, q.T, mix("C9BAA2", "2B2326", np.clip(smooth(h * .9, .0, q.V[:, 1] / scale) * .7 + .4 * waves(q.V / scale, k, 12), 0, 1))).move(None, at))
        add(along(p * scale + at, rad * scale, -20, .25, .9, .026 * scale, "2B2326", k), crease=80)
        add(turned([(0, -.012), (.022, -.010), (.026, .004), (.014, .016), (0, .018)], BRONZE, 9, R=euler(90, 0, 0)).move(euler(0, np.degrees(np.arctan2(o[0], o[2] / squash)), 0) * scale, at + (o * r * 1.045 + V3(0, h * .5, 0)) * scale))


def the_burning_crown():
    """An iron crown full of embers."""
    s, t = Thing(), Thing()
    s.add(crust(6, .52, .31))
    b = box((.80, .26, .50), "6A6062", euler(0, 8, 0), (0, .175, -.02), .06)
    s.add(worn(Shape(b.V, b.T, mix(b.C, "C6BAAF", .8 * smooth(.26, .30, b.V[:, 1]))), "17131A", 4, .6, .6, scale=6))
    crown_ring(s.add, (0, .305, .0))
    r = np.random.default_rng(3)
    s.add(disc((0, .36, 0), .30, "1A1214", (0, 1, 0), .03, 18, .80))
    for k in range(11):
        a, q = r.uniform(0, 2 * np.pi), r.uniform(.05, .24)
        c = FLAME if k % 3 else "2A1C1C"
        s.add(stone((q * np.sin(a), .395 + r.uniform(-.01, .02), .75 * q * np.cos(a)), (.062, .045, .055), c, "7A2412" if k % 3 else INK, seed=k, rows=6, sides=8), glow=.8 if k % 3 else 0)
    for (x, z, h, w, k) in ((.02, .04, .44, .095, 1), (-.13, .0, .30, .075, 4), (.15, -.03, .33, .080, 7), (.0, -.12, .36, .08, 9)):
        for q, g in flame(h, w, k, .05, k < 8):
            t.add(q.move(None, (x, -.04, z)), glow=g, crease=80)
    return s, t, (.0, .43, .0)


TIN, TIN_LOW = "D6C9AA", "4C4038"


def tin_bowl(add, at, r=.30, h=.20, fill="7B4A26"):
    at = np.asarray(at, float)
    add(turned([(0, 0), (r * .55, 0), (r * .62, .02), (r * .86, h * .5), (r, h * .94), (r * 1.06, h), (r * 1.02, h * 1.05), (r * .95, h * .98), (r * .88, h * .78)], TIN, 22, at, .88, TIN_LOW, 4, .55, .75))
    a = np.linspace(-1.15, 1.0, 14)
    P = np.stack([r * .93 * np.sin(a), 0 * a + h * .60, r * .93 * .88 * np.cos(a)], -1) + at
    add(stroke(P, unit((P - at) * [1, 0, 1.1] + [0, .05, 0]), .055, TIN_LOW, 3, .5), crease=80)
    add(ring(at + V3(0, h * 1.0, 0), r * 1.05, .016, "3A3030", (0, 1, 0), 22, .88))
    if fill:
        q = disc(at + V3(0, h * .80, 0), r * .91, fill, (0, 1, 0), .03, 18, .88)
        add(worn(q, "3E2212", 3, .5, 0))


RIPE = "8E2320"


def apple_(r=.2, seed=1):
    """A bruised apple, its foot in the origin."""
    p = [(0, .10), (.30, .02), (.62, .10), (.90, .45), (1.0, .85), (.94, 1.22), (.66, 1.52), (.34, 1.56), (.10, 1.44), (0, 1.40)]
    s = lathe([(q * r, y * r) for q, y in refine(p, 14)], RIPE, 20)
    a = np.arctan2(s.V[:, 0], s.V[:, 2])
    C = mix(RIPE, "B9782E", .60 * smooth(.35, 1, np.sin(a + 2.2)) * smooth(1.6 * r, .8 * r, np.abs(s.V[:, 1] - .3 * r)))
    C = mix(C, "430D0E", np.clip(.60 * smooth(.6 * r, 0, s.V[:, 1]) + .40 * waves(s.V / r, seed, 2.5), 0, 1))
    C = mix(C, "4A2A18", .9 * smooth(.42, .22, np.linalg.norm(s.V / r - V3(-.52, .80, .80), axis=1)))        # the bruise
    s = Shape(s.V, s.T, C)
    path = np.stack([0 * np.linspace(0, 1, 9), np.linspace(.15, 1.5, 9) * r, 0 * np.linspace(0, 1, 9)], -1)
    rad = np.interp(np.linspace(.15, 1.5, 9), [q[1] for q in p[1:8]], [q[0] for q in p[1:8]]) * r
    return join(s, along(path, rad, -44, .10, .60, .20 * r, "430D0E", seed + 3, .6),
                pole([(0, 1.38 * r, 0), (.05 * r, 1.7 * r, 0), (.22 * r, 1.95 * r, 0)], (.055 * r, .045 * r, .065 * r), "4A3524", INK, "7A5C3E", 2, 7, marks=()),
                leaf((.10 * r, 1.72 * r, 0), (.95 * r, 1.98 * r, .15 * r), .42 * r, "6F7A35", "2C3214", .1 * r))


def berries_(seed=1, n=10, k=1.):
    """A sprig of dark berries, its cut end in the origin."""
    r = np.random.default_rng(seed)
    out = [pole([(0, 0, 0), (-.02, .20, .02), (-.10, .40, .04)], (.018, .014, .008), "5A4630", INK, "7A6448", 2, 6, marks=()), pole([(-.01, .14, .01), (.10, .27, .05), (.20, .33, .06)], (.012, .010, .007), "5A4630", INK, "7A6448", 3, 6, marks=())]
    spots = [(-.10, .43), (-.17, .36), (-.05, .35), (-.13, .27), (-.02, .26), (.20, .36), (.25, .27), (.14, .25), (.19, .17), (-.08, .17), (.07, .15)][:n]
    for i, (x, y) in enumerate(spots):
        b = blob((x, y, .06 + .03 * np.sin(3 * i)), (.046, .045, .045), "3A2433", 7, 10)
        out.append(Shape(b.V, b.T, mix("7C5468", "2C1A28", smooth(y + .03, y - .05, b.V[:, 1]))))
        out.append(disc((x - .014, y + .019, .103 + .03 * np.sin(3 * i)), .006, "C9B9B6", (-.3, .4, 1), .004, 6))
    out += [leaf((-.02, .22, .0), (-.28, .22, .06), .12, "6F7A35", "2C3214"), leaf((-.03, .30, -.01), (.10, .50, -.02), .12, "7F8A42", "2C3214"), leaf((-.10, .40, 0), (-.27, .52, .02), .10, "7F8A42", "2C3214")]
    return join(*out).move(np.eye(3) * k)


def ladle(L=.62, seed=1):
    return join(pole([(0, 0, 0), (.10, .26, 0), (.21, .52, -.01), (.255, .60, -.01)], (.026, .023, .030, .036), "8B6642", "33211A", "B48F62", seed, 8, ((-15, .1, .8, .026),), rough=.05))


def let_him_cook():
    """A dented mess bowl, an apple and berries."""
    s, t = Thing(), Thing()
    s.add(crust(4, .54, .32))
    for k, z in enumerate((-.13, .05, .22)):
        b = box((1.0 - .05 * k, .05, .165), "C09A6C", euler(0, 2 - 2 * k, 0), (0, .10, z - .03), .015)
        s.add(worn(b, "33241A", k + 5, .6, .3, scale=7))
    tin_bowl(s.add, (.06, .125, -.02), .30, .23)
    for k, (x, z, q, c) in enumerate(((-.05, .06, .055, "A9762F"), (.17, .02, .05, "8A3A22"), (.07, -.10, .05, "A9762F"))):
        s.add(stone((.06 + x, .315, z), (q, .03, q), c, "4A2A14", seed=k, rows=6, sides=8))
    s.add(apple_(.125, seed=2).move(euler(0, 0, 10), (-.36, .12, .13)))
    s.add(berries_(1, 9, .72).move(euler(0, 0, -78), (.26, .165, .21)))
    t.add(ladle().move(None, (0, 0, 0)))
    return s, t, (.14, .30, -.03)


def cloth_square(add, at, w=.86, d=.50, colour=LINEN, low=LINEN_LOW, stripe=None, seed=1):
    """A square of cloth laid on the ground."""
    r, c = 9, 11
    u, v = np.meshgrid(np.linspace(-1, 1, r), np.linspace(-1, 1, c), indexing="ij")
    x = w / 2 * (v + .10 * u + .03 * np.sin(5 * u + seed))
    z = d / 2 * (u - .10 * v + .04 * np.sin(4 * v + seed))
    y = .012 * np.sin(5 * v + 2 * u) + .012 * np.sin(4 * u + seed) - .05 * np.maximum(np.abs(u), np.abs(v)) ** 6
    G = np.stack([x, y, z], -1)
    C = mix(colour, low, np.clip(.4 * waves(G.reshape(-1, 3), seed, 9).reshape(r, c) + .55 * smooth(.8, 1, np.maximum(np.abs(u), np.abs(v))), 0, 1))
    s = Sheet(G, C, .022)
    add(s.shape.move(None, at))
    if stripe:
        for q in (.10, .90):
            add(s.ink([(q, .08), (q, .5), (q, .92)], .030, stripe, seed, .2, 14).move(None, at), s.ink([(.08, q), (.5, q), (.92, q)], .030, stripe, seed + 2, .2, 12).move(None, at), crease=80)


def apple():
    """An apple on a handkerchief."""
    s, t = Thing(), Thing()
    s.add(crust(7, .50, .30))
    cloth_square(s.add, (0, .115, .02), .84, .50, LINEN, LINEN_LOW, "7A3A2A", 3)
    s.add(stone((0, .115, .0), (.20, .03, .16), LINEN, LINEN_LOW, seed=2, rows=6))
    t.add(apple_(.34, seed=1))
    return s, t, (.0, .125, .0)


def berries():
    """Wild berries in a chipped cup."""
    s, t = Thing(), Thing()
    s.add(crust(8, .46, .28))
    p = [(0, 0), (.17, 0), (.185, .02), (.20, .18), (.225, .34), (.235, .36), (.215, .36), (.19, .24), (0, .22)]
    s.add(turned(p, "E0D0AA", 20, (0, .08, 0), .95, "5F4C38", 5, .5, .6))
    s.add(ring((0, .438, 0), .228, .015, "2A2628", (0, 1, 0), 20, .95), ring((.265, .28, .0), .085, .024, "CDBB95", (0, 0, 1), 12))
    path = np.array([(0, .08 + y, 0) for y in np.linspace(0, .36, 7)])
    s.add(along(path, (.185, .20, .228), -30, .05, .85, .060, "7A654A", 3), along(path, (.185, .20, .228), 24, .95, .45, .045, "3A2E28", 6), crease=80)
    P = along(path, (.186, .20, .229), -2, .97, .74, .075, "2A2628", 2, .7)
    s.add(P, crease=80)
    s.add(berries_(5, 6, .62).move(euler(0, 0, 82), (-.20, .125, .20)))
    t.add(berries_(1, 11, 1.12).move(euler(0, 0, 3), (.0, 0, 0)), berries_(3, 6, .85).move(euler(0, -40, -26), (.04, .02, -.04)))
    return s, t, (.0, .40, .02)


def stew():
    """A turtle stew on three stones. Its lid does not want to stay down."""
    s, t = Thing(), Thing()
    s.add(crust(2, .52, .31))
    for k, (x, z) in enumerate(((-.27, .10), (.27, .09), (.0, -.16))):
        s.add(stone((x, .13, z), (.12, .10, .11), "7C736D", "2A2428", "A0968F", k + 3, .12))
    for k, (x, z) in enumerate(((-.08, .17), (.06, .20), (.0, .10), (.14, .12))):
        s.add(stone((x, .11, z), (.062, .04, .055), FLAME, "7A2412", seed=k, rows=6, sides=8), glow=.85)
    p = [(0, .0), (.22, .02), (.34, .12), (.385, .26), (.36, .38), (.33, .42), (.36, .455), (.34, .47), (.30, .44), (.29, .38)]
    s.add(turned(p, "26222A", 22, (0, .17, 0), .84, "100D12", 6, .6, .6))
    path = np.array([(0, .17 + y, 0) for y in np.linspace(.04, .42, 8)])
    s.add(along(path * [1, 1, 1], (.24, .33, .378, .365, .33), -34, .9, .15, .075, "100D12", 3), along(path, (.24, .33, .378, .365, .33), 30, .15, .8, .055, "A79C98", 5), crease=80)
    for x in (-1, 1):
        s.add(ring((x * .385, .50, 0), .065, .020, "3A3438", (0, 0, 1), 12))
    s.add(disc((0, .60, 0), .30, "8A4A1E", (0, 1, 0), .02, 18, .84))
    d = [(0, -.0), (.33, .0), (.345, .02), (.30, .075), (.20, .125), (.10, .150), (0, .155)]
    t.add(turned(d, "756B45", 22, (0, 0, 0), .84, "332C14", 3, .35, .3))
    top = lambda x, z: np.interp(np.hypot(x, z), [0, .10, .20, .30, .345], [.155, .150, .125, .075, .02])
    def seam(P2):
        q = curve(np.array(P2, float), 7)
        t.add(tube([(x, top(x, z) + .002, .84 * z) for x, z in q], .012, "221C0E", 5))
    six = [(.125 * np.sin(a), .125 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 7)[:-1] + .3]
    for k in range(6):
        seam([six[k], six[(k + 1) % 6]])
        seam([six[k], (six[k][0] * 2.35, six[k][1] * 2.35)])
    t.add(turned([(0, .14), (.03, .15), (.028, .18), (.050, .205), (.045, .235), (0, .245)], "8B6642", 12, low="33211A"))
    return s, t, (.0, .625, .0)


def elite_slayer():
    """A shield with three claw marks through it, a broken spear, and a tooth."""
    s, t = Thing(), Thing()
    s.add(crust(9, .52, .30))
    s.add(pole([(-.24, .05, -.17), (.10, .55, -.13), (.40, .99, -.05)], (.036, .032, .030), "C09A68", "33241A", "DCC090", 4, 8, ((0, .1, .5, .03), (10, .95, .7, .028))))
    for k, a in enumerate((-14, 4, 20)):               # where it snapped
        d = euler(0, 0, a) @ unit(V3(.30, .44, .05))
        s.add(tube([V3(.40, .99, -.05) - d * .03, V3(.40, .99, -.05) + d * (.08 + .03 * (k == 1))], [.018, .002], "C2A57A", 5))
    R, at = euler(-16, -10, -8), V3(-.15, .385, .06)
    r = np.linspace(0, 1, 7)
    a = np.linspace(0, 2 * np.pi, 32, endpoint=False)
    G = np.stack([.365 * r[:, None] * np.sin(a), .365 * r[:, None] * np.cos(a), (.085 * (1 - r ** 2))[:, None] * np.ones(32)], -1)
    x = G[..., 0]
    C = mix("C89A60", "5A3C24", np.clip(.5 * np.sin(18 * x + 1) ** 8 + .4 * waves(G.reshape(-1, 3) * [2, .5, 1], 3, 7).reshape(7, 32), 0, 1))
    C = mix(C, "140F12", np.clip(1.1 * smooth(.62, 1.15, r[:, None] + .28 * np.cos(a - 2.4)), 0, 1))         # charred on one side
    front = grid(G[::-1], C[::-1], closed=True)
    front = front if np.cross(front.V[front.T[40, 1]] - front.V[front.T[40, 0]], front.V[front.T[40, 2]] - front.V[front.T[40, 0]])[2] > 0 else Shape(front.V, front.T[:, ::-1], front.C)
    back = grid(G * [1, 1, 0] - [0, 0, .02], "33241A", closed=True)
    for q in (front, back, tube([(.365 * np.sin(b), .365 * np.cos(b), .0) for b in a], .030, "3A3438", 8, closed=True)):
        s.add(q.move(R, at))
    s.add(turned([(.0, .0), (.105, .0), (.10, .03), (.065, .062), (0, .078)], "5A5254", 14, low=INK, foot=.6).move(R @ euler(90, 0, 0), at + R @ V3(0, 0, .072)))
    for k, x0 in enumerate((-.17, -.02, .13)):         # three claws, right through the planks
        y = np.linspace(.27 - .02 * k, -.25 + .03 * k, 11)
        x = x0 + .10 * (y + .1) + .02 * np.sin(4 * y)
        P = np.stack([x, y, .085 * (1 - (x ** 2 + y ** 2) / .133) + (.05 if abs(x0) < .1 else .0) * np.exp(-(x ** 2 + y ** 2) / .008) * 1.45 + .006], -1)
        N = unit(P * [1, 1, 0] * 1.1 + [0, 0, .4])
        for w, c, up in ((.082, "D8BE90", .000), (.052, INK, .006)):
            half = w / 2 * np.interp(np.linspace(0, 1, 11), [0, .25, .7, 1], [.10, 1, .8, .05])
            g = grid(np.stack([P - [1, 0, 0] * half[:, None] + N * up, P + [1, 0, 0] * half[:, None] + N * up], 1), c)
            s.add(Shape(g.V, g.T[:, ::-1] if np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])[2] < 0 else g.T, g.C).move(R, at), crease=80)
    t.add(twine([(-.03, .02, -.05), (.0, .035, .0), (.02, .0, .04), (.0, -.10, .02)], .013, "4A3022"))
    p = curve([(0, -.09, .02), (.040, -.22, .03), (.035, -.36, .035), (-.055, -.50, .03)], 11)
    q = tube(p, np.interp(np.linspace(0, 1, 11), [0, .12, .5, 1], [.058, .080, .062, .003]), BONE_HIGH, 11)
    t.add(Shape(q.V, q.T, mix("DCCBA2", "7A6444", np.clip(smooth(-.16, -.07, q.V[:, 1]) + .3 * waves(q.V, 3, 12), 0, 1))))
    t.add(along(p, .055, 25, .1, .8, .026, "7A6444", 2), crease=80)
    t.add(ring((0, -.115, .022), .072, .018, "4A3022", (0, 1, 0), 12))
    return s, t, (.375, .945, .0)


def tuber_eats():
    """A sprouting potato in a small crate with a label."""
    s, t = Thing(), Thing()
    s.add(crust(5, .54, .32))
    W = "C8A26C"
    s.add(box((.80, .30, .44), "1C1514", at=(0, .235, 0), bevel=.02))
    for z in (-.225, .225):
        for k, y in enumerate((.15, .305)):
            s.add(worn(box((.88, .125, .032), W, euler(0, 0, 1.2 - 2 * k), (0, y, z), .012), "3A281C", k + 3 + int(z * 9), .6, .3, scale=7))
    for x in (-.425, .425):
        s.add(worn(box((.032, .28, .44), W, at=(x, .23, 0), bevel=.010), "3A281C", 5, .6, .3, scale=7))
        for z in (-.23, .23):
            s.add(box((.055, .34, .055), "7A5C3C", at=(x * .97, .245, z * 1.02), bevel=.012))
    r = np.random.default_rng(6)
    for k in range(20):                                # straw
        x, z = r.uniform(-.38, .38), r.uniform(-.16, .20)
        q = V3(r.uniform(-.14, .14), r.uniform(-.02, .07), .05)
        s.add(ribbon(curve([V3(x, .365, z) - q, V3(x, .40, z), V3(x, .375, z) + q], 5), (0, .5, 1), .024, mix("C2A45E", "7A5C2C", r.random()), .010), crease=80)
    p = blob((0, 0, 0), (.30, .215, .20), "9C7440", 12, 18, bump=.20, seed=8)
    C = mix("C89A5C", "6A4626", np.clip(.4 * waves(p.V, 4, 9) + .5 * smooth(-.02, -.18, p.V[:, 1]), 0, 1))
    for q, rad in (((-.12, .02, .18), .085), ((.15, .08, .14), .065), ((.02, -.08, .19), .06)):                  # the bad places
        C = mix(C, "231A16", .92 * smooth(1.25, .75, np.linalg.norm(p.V - q, axis=1) / rad))
    pot = Shape(p.V, p.T, C).move(euler(0, 0, 9), (0, .52, .02))
    s.add(pot)
    for (x, y, z), way in (((.13, .68, .04), [(.03, .10, .02), (.12, .17, .03), (.15, .29, .02)]), ((.17, .665, .0), [(.07, .06, .0), (.17, .08, .0), (.235, .15, .0)]),
                           ((.08, .70, .07), [(-.01, .07, .03), (.03, .14, .05), (.02, .20, .04)]), ((-.17, .655, .04), [(-.05, .04, .02), (-.10, .10, .03)])):
        q = curve([V3(x, y - .03, z)] + [V3(x, y, z) + w for w in way], 10)
        s.add(tube(q, np.interp(np.linspace(0, 1, 10), [0, .25, .75, 1], [.030, .020, .015, .003]), mix("D8CBA0", "93A05A", smooth(.35, 1, np.linspace(0, 1, 10))), 8))
    t.add(twine([(-.0, .03, -.05), (.0, .01, .0), (.0, -.09, .014)], .011))
    sh, card = tag(.25, .30, PAPER, PAPER_LOW, seed=3)
    t.add(card.move(None, (0, -.04, 0)))
    for k, (a_, b_) in enumerate(((.36, .84), (.56, .84), (.76, .58))):
        t.add(sh.ink([(a_, .16), (a_ + .02, b_)], .028, INK, k + 2, .4).move(None, (0, -.04, 0)), crease=80)
    return s, t, (-.19, .375, .255)


# ---------------------------------------------------------------- Plague: linen, peat brown, honey; mint only as a ribbon or steam
MOSS, MOSS_LOW, PEAT, PEAT_LOW, HONEY, HONEY_LOW, MINT, MINT_LOW = "66703A", "1A1E10", "523C2A", "1F1610", "D09A3C", "7A4E1A", "A9D9C2", "4F8A78"


def moss(seed=1, rx=.50, rz=.28, tufts=3):
    g = ground(rx, rz, "4A5428", "2A3118", "67723A", seed, .085)
    r = np.random.default_rng(seed)
    spots = [((-1) ** k * rx * r.uniform(.62, .84), .055, rz * r.uniform(-.5, .4)) for k in range(tufts)]
    return join(g, blades(spots, "C3C46A", "2A3414", (.10, .20), .024, seed, .6, 5)) if tufts else g


def shoe(at, turn=0, k=1., seed=1, tilt=0):
    """A worn shoe, toe towards the player, its opening dark."""
    n, m = 9, 14
    a = np.linspace(0, 2 * np.pi, m, endpoint=False)
    t = np.linspace(0, 1, n)
    wide, high = np.interp(t, [0, .10, .3, .6, .85, 1], [.02, .058, .076, .060, .062, .045]), np.interp(t, [0, .10, .3, .55, .75, 1], [.03, .062, .085, .125, .150, .14])
    z = .22 - .44 * t
    G = np.array([np.stack([wide[i] * np.sign(np.sin(a)) * np.abs(np.sin(a)) ** .8, high[i] * np.clip(.5 + .62 * np.cos(a), 0, 1), np.full(m, z[i])], -1) for i in range(n)])
    C = mix("7A5638", "2A1A12", np.clip(.45 * waves(G.reshape(-1, 3), seed, 14).reshape(n, m) + .5 * smooth(.35, 0, .5 + .5 * np.cos(a)), 0, 1))
    q = grid(G, C, closed=True)
    f = np.cross(q.V[q.T[40, 1]] - q.V[q.T[40, 0]], q.V[q.T[40, 2]] - q.V[q.T[40, 0]])
    if f @ (q.V[q.T[40]].mean(0) - V3(0, .06, z[n // 2])) < 0:
        q = Shape(q.V, q.T[:, ::-1], q.C)
    collar = turned([(.066, -.05), (.070, .0), (.074, .05), (.066, .055), (.055, .02)], "8A6644", 14, (0, .135, -.115), 1.25, "2A1A12", seed, .5, .3)
    sole = box((1, 1, 1), "2A1C15", bevel=.25)
    V = sole.V * [.18, .034, .46]
    V[:, 0] *= .86 * np.interp(V[:, 2], [-.23, -.05, .08, .23], [.78, .80, 1.05, .62])
    sole = Shape(V, sole.T, sole.C).move(None, (0, .012, 0))
    hole = disc((0, .158, -.115), .058, INK, (0, 1, .1), .01, 12, 1.2)
    laces = [stroke(np.array([(x0 * .045, y + .012, zz), (0, y + .024, zz + .004), (-x0 * .045, y + .012, zz)]), np.tile(unit(V3(0, 1, .5)), (3, 1)), .017, LINEN, 1, 0) for x0, y, zz in ((1, .108, .02), (1, .126, -.02))]
    tongue = join(*laces)
    return join(q, collar, sole, hole, tongue).move(euler(tilt, turn, 0) * k, at)


def barrow_run():
    """A walking stick and a pair of shoes."""
    s, t = Thing(), Thing()
    s.add(moss(3, .52, .31))
    s.add(pole([(.27, .04, -.10), (.235, .4, -.08), (.20, .80, -.05), (.16, 1.02, -.03), (.06, 1.10, -.02), (-.03, 1.03, -.01)], (.034, .036, .038, .040, .040, .034), PEAT, PEAT_LOW, "93734E", 4, 9, ((-18, .05, .5, .035), (22, .72, .35, .03)), n=22))
    s.add(shoe((-.25, .085, .05), 14, 1.55, 2), shoe((.045, .085, .10), -8, 1.55, 5))
    t.add(ring((0, .0, -.035), .046, .020, MINT, (0, 1, 0), 10))
    t.add(knot((0, 0, .02), MINT, MINT_LOW, ((-.10, -.30), (.13, -.24)), .095, .034, 2))
    return s, t, (.212, .76, -.02)


def tunnel():
    """A timbered hole in a mound, with a lamp."""
    s, t = Thing(), Thing()
    s.add(moss(8, .56, .33, 2))
    h = blob((0, 0, 0), (1, 1, 1), "5B6433", 12, 26, bump=.10, seed=4)
    V = h.V * [.54, .86, .30]
    V[:, 1] = np.maximum(V[:, 1], 0)
    C = mix("5B6433", PEAT, np.clip(smooth(.55, .15, V[:, 1]) + .3 * waves(V, 3, 6), 0, 1))
    C = mix(C, MOSS_LOW, .55 * np.clip(waves(V, 7, 9), 0, 1))
    s.add(Shape(V, h.T, C).move(None, (0, .06, -.10)))
    s.add(fan([(x * .27, y, .165) for x, y in ((-1, .07), (1, .07), (1, .50), (.72, .66), (0, .72), (-.72, .66), (-1, .50))], "221A14"))
    s.add(pole([(-.30, .05, .20), (-.285, .36, .19), (-.27, .66, .17)], (.060, .054, .052), "7A6044", PEAT_LOW, "A98B62", 2, 8, ((-20, .05, .7, .045), (25, .95, .5, .035))))
    s.add(pole([(.30, .05, .20), (.285, .36, .19), (.27, .66, .17)], (.062, .054, .050), "7A6044", PEAT_LOW, "A98B62", 5, 8, ((-20, .95, .3, .045), (25, .05, .5, .035))))
    s.add(pole([(-.42, .69, .19), (0, .735, .20), (.42, .68, .19)], (.056, .064, .054), "7A6044", PEAT_LOW, "A98B62", 7, 8, ((0, .05, .5, .045), (25, .95, .6, .04))))
    s.add(blades([(-.30, .80, .02), (.05, .90, -.02), (.32, .76, .02)], "9AA050", MOSS_LOW, (.10, .18), .024, 5, .7, 5))
    t.add(twine([(0, .04, -.03), (.0, .0, .01), (0, -.10, .0)], .011, "6E5C40"))
    t.add(ring((0, -.125, 0), .034, .010, "7A6A50", (0, 0, 1), 10))
    t.add(turned([(0, -.13), (.03, -.14), (.085, -.175), (.092, -.19), (0, -.195)], "8A744E", 12, low=INK))
    t.add(turned([(0, -.40), (.095, -.40), (.10, -.38), (.085, -.365), (0, -.36)], "8A744E", 12, low=INK))
    for a in np.radians((20, 92, 164, 236, 308)):
        t.add(tube([(.080 * np.sin(a), -.185, .080 * np.cos(a)), (.082 * np.sin(a), -.37, .082 * np.cos(a))], .010, "7A6A50", 5))
    t.add(turned([(0, -.36), (.055, -.36), (.066, -.32), (.066, -.24), (.05, -.20), (0, -.195)], LIGHT, 12), glow=.95)
    t.add(blob((0, -.29, .035), (.030, .055, .030), "FFF0BE", 8, 8), glow=1.)
    return s, t, (.02, .70, .235)


def the_bargain():
    """A pair of scales on a branch: a ring in one pan, a little honey in the other."""
    s, t = Thing(), Thing()
    s.add(moss(5, .48, .28))
    s.add(turned([(.27, 0), (.235, .06), (.215, .15), (.225, .22), (.20, .235), (0, .24)], PEAT, 14, (.0, .05, -.02), .85, PEAT_LOW, 3, .7, .5))
    s.add(disc((.0, .292, -.02), .195, "A98B62", (0, 1, 0), .02, 14, .85), ring((0, .305, -.02), .11, .009, "6A4E32", (0, 1, 0), 12, .85))
    s.add(pole([(-.02, .26, -.05), (-.05, .55, -.06), (.02, .84, -.05), (.03, 1.0, -.01), (.0, 1.05, .05), (.0, 1.0, .09)], (.050, .042, .036, .030, .024, .016), PEAT, PEAT_LOW, "93734E", 6, 8, ((-20, .05, .55, .035), (20, .7, .3, .03)), n=20))
    s.add(pole([(-.045, .60, -.06), (-.15, .70, -.06), (-.17, .79, -.05)], (.022, .015, .008), PEAT, PEAT_LOW, "93734E", 8, 6, marks=()))
    t.add(ring((0, .015, 0), .030, .010, BRONZE, (0, 0, 1), 10))
    t.add(pole([(-.45, -.035, 0), (-.2, -.005, 0), (0, -.025, 0), (.2, -.005, 0), (.45, -.035, 0)], (.018, .026, .034, .026, .018), "8A6E40", BRONZE_LOW, "B89A5E", 2, 8, ((0, .1, .45, .022),), n=16, rough=.03))
    for sx in (-1, 1):
        x = sx * .43
        for a in np.radians((30, 150, 270)):
            t.add(tube([(x, -.045, 0), (x + .140 * np.sin(a), -.37, .115 * np.cos(a))], .0075, TWINE, 5))
        t.add(turned([(0, -.435), (.07, -.43), (.135, -.39), (.158, -.365), (.150, -.358), (.12, -.375), (0, -.395)], "8A6E40", 16, (x, 0, 0), .85, BRONZE_LOW, 3, .5, .6))
    t.add(ring((-.43, -.335, .03), .058, .018, "C9B27A", (.2, .9, .5), 14))
    t.add(turned([(0, 0), (.062, 0), (.080, .04), (.075, .10), (.05, .125), (.056, .14), (0, .14)], "C48A34", 12, (.43, -.39, 0), low=HONEY_LOW, foot=.7), disc((.43, -.245, 0), .05, LINEN, (0, 1, 0), .02, 10))
    return s, t, (.0, .975, .09)


def a_cruel_joke():
    """A mask of sacking and twigs on a stick."""
    s, t = Thing(), Thing()
    s.add(moss(7, .46, .28))
    s.add(pole([(.02, .03, -.03), (-.01, .28, -.03), (.0, .54, -.02)], (.036, .034, .034), PEAT, PEAT_LOW, "93734E", 3, 8, ((-15, .1, .9, .03),)))
    s.add(stone((.25, .09, -.06), (.085, .05, .07), "7C7A66", MOSS_LOW, "A5A287", 7, .12))
    n, m = 14, 22
    y = np.linspace(0, 1, n)
    wide, deep = np.interp(y, [0, .04, .12, .35, .60, .82, .94, 1], [.10, .150, .180, .205, .222, .205, .130, .03]), np.interp(y, [0, .3, .6, 1], [.07, .12, .13, .04])
    a = np.linspace(0, 2 * np.pi, m, endpoint=False)
    G = np.array([np.stack([wide[i] * np.sin(a), np.full(m, -.17 + .70 * y[i]), deep[i] * np.cos(a)], -1) for i in range(n)])
    G[..., 2] += .050 * np.exp(-(G[..., 0] / .035) ** 2 - ((G[..., 1] - .13) / .13) ** 2) * (np.cos(a) > 0)      # a ridge for the nose
    C = mix("C3B08A", "4E3C28", np.clip(.45 * waves(G.reshape(-1, 3), 5, 12).reshape(n, m) + .55 * smooth(.40, 0, y)[:, None] + .4 * smooth(.2, -.6, np.cos(a)), 0, 1))
    t.add(grid(G, C, closed=True), fan(G[-1], C[-1].mean(0)), fan(G[0][::-1], C[0].mean(0)), crease=80)
    shape = lambda yy: (np.interp((yy + .17) / .70, y, wide), np.interp((yy + .17) / .70, y, deep))
    def front(x, yy, up=.008):
        w, d = shape(yy)
        return V3(x, yy, d * np.sqrt(max(0, 1 - (x / w) ** 2)) + up + .050 * np.exp(-(x / .035) ** 2 - ((yy - .13) / .13) ** 2))
    for sx in (-1, 1):                                 # two narrow holes, long since worn out
        q = [front(sx * (.088 + .050 * np.sin(b)), .235 + .030 * np.cos(b) * (1.3 if np.cos(b) < 0 else .8) - .28 * .050 * np.sin(b)) for b in np.linspace(0, 2 * np.pi, 15)[:-1]]
        t.add(fan(q[::-1] if np.cross(q[1] - q[0], q[2] - q[0])[2] < 0 else q, "0D0A0C", front(sx * .088, .232)))
        lid = np.array([front(sx * x, yy, .010) for x, yy in ((.030, .262), (.085, .272), (.150, .238))])
        t.add(stroke(lid, np.tile(unit(V3(sx * .3, .2, 1)), (3, 1)), .036, INK, 3, .2), crease=80)
        fold = np.array([front(sx * x, yy, .008) for x, yy in ((.055, .16), (.095, .06), (.085, -.06))])
        t.add(stroke(fold, np.tile(unit(V3(sx * .3, 0, 1)), (3, 1)), .036, "4E3A24", 5, .6), crease=80)
        for (x0, y0), path in (((.10, .47), [(0, 0, 0), (.08, .13, 0), (.07, .27, .01), (.13, .39, .0)]), ((.172, .60), [(0, 0, 0), (.07, .04, .01), (.12, .12, .0)]), ((.155, .72), [(.02, 0, 0), (-.05, .06, .01), (-.07, .13, .0)])):
            p = np.array(path) * [sx, 1, 1] + [sx * x0, y0 - .02 - (.03 if sx > 0 else 0), .0]
            t.add(pole(p, (.028, .021, .008) if len(path) == 4 else (.016, .012, .005), PEAT, PEAT_LOW, "93734E", 2, 7, marks=() if len(path) < 4 else ((-10, .1, .7, .022),), n=8))
    for y0 in (.40,):                                  # tied round with cord, its twigs held under it
        w, d = shape(y0)
        t.add(tube([(w * 1.03 * np.sin(b), y0 + .010 * np.cos(2 * b), d * 1.05 * np.cos(b)) for b in np.linspace(0, 2 * np.pi, 21)[:-1]], .014, "5C4430", 6, closed=True))
    beard = blades([(x, .06 + .3 * abs(x), .055) for x in np.linspace(-.145, .145, 8)], "B79A5A", "5A4222", (.12, .19), .036, 3, .35, 3)
    t.add(Shape(beard.V * [1, -1, 1] + [0, -.07, 0], beard.T[:, ::-1], beard.C), crease=80)
    return s, t, (.0, .56, .03)


def a_bone_to_pick():
    """A bow against a barrow stone with scratched lines."""
    s, t = Thing(), Thing()
    s.add(moss(4, .54, .30))
    n, m = 19, 17
    u, v = np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, m), indexing="ij")
    wide = np.interp(u, [0, .05, .12, .22, .38, 1], [.10, .165, .212, .238, .255, .272]) * (1 + .035 * noise(n, 5, 8, False)[:, None])
    G = np.stack([v * wide * (1 + .03 * np.sin(6 * u)), .80 - .78 * u - .05 * (np.abs(v) ** 2.2) * (u < .15), .05 * np.cos(1.5 * v) + .012 * np.sin(5 * u + 3 * v) + .010 * waves(np.stack([v, 2 * u, 0 * u], -1).reshape(-1, 3), 4, 6).reshape(n, m)], -1)
    q = G.reshape(-1, 3)
    grain = lambda seed, scale: waves(q, seed, scale).reshape(n, m)
    C = mix("443F31", "16150F", np.clip(.60 * grain(3, 7) + .55 * smooth(.45, 1, u), 0, .9))
    brink = np.maximum(np.maximum(-v, smooth(.10, .0, u) * 1.0), .86 * v)
    C = mix(C, WORN, .85 * smooth(.86, 1., brink + .16 * grain(6, 22)) * smooth(.75, .35, u))       # chipped along the edge
    C = mix(C, "3F5220", .85 * smooth(.70, .92, u + .10 * v + .12 * grain(9, 14)))
    slab = Sheet(G, C, .15)
    R, at = euler(-7, 8, 5), V3(-.17, .05, -.02)
    s.add(slab.shape.move(R, at))
    for k, (a_, b0, b1) in enumerate(((.26, .22, .80), (.38, .20, .66), (.50, .24, .78))):
        s.add(slab.ink([(a_ + .055, b0), (a_ + .062, (b0 + b1) / 2), (a_ + .050, b1)], .026, PALE, k, .30).move(R, at), crease=80)
        for i, x in enumerate(np.linspace(b0 + .02, b1 - .02, 5 + k % 2)):         # letters, almost
            s.add(slab.ink([(a_ - .050, x + .02 * (-1) ** i), (a_ + .045 - .035 * (i * 7 % 3 == 1), x)], .026, PALE, int(90 * x), .15, 5).move(R, at), crease=80)
    # the bow
    p = curve([(.20, .06, .16), (.36, .28, .14), (.41, .55, .10), (.37, .82, .06), (.23, 1.04, .02)], 21)
    s.add(pole(p, (.020, .036, .042, .036, .018), "2C1910", "110906", "55331F", 3, 8, ((10, .08, .42, .03), (10, .92, .60, .03)), n=21, rough=.04))
    s.add(tube(p[8:13], [.048, .052, .053, .052, .048], "4A2A1A", 9), tube([p[0], (p[0] + p[-1]) / 2 + V3(-.015, 0, .01), p[-1]], .010, PALE, 5))
    a, b = V3(.02, .06, .24), V3(.09, .74, .12)           # an arrow left in the ground
    s.add(tube([a, b], .015, "E3D5AC", 6))
    d = unit(b - a)
    for sx in (-1, 1):
        q0, q1 = a + (b - a) * .66, a + (b - a) * .97
        o = V3(sx * .055, 0, .015)
        s.add(grid(np.stack([[q0, q0 + o * .8 + d * .03], [(q0 + q1) / 2, (q0 + q1) / 2 + o + d * .04], [q1, q1 + o * .9 + d * .02]]) + [0, 0, .004], "E9AC45"), crease=80)
    t.add(ring((0, .0, -.03), .030, .018, PALE, (-.4, 1, 0), 10))
    t.add(knot((0, 0, .015), PALE, PALE_LOW, ((.08, -.30), (.17, -.22)), .080, .032, 4))
    return s, t, (.335, .885, .065)


def trough(add, at=(0, .10, .0), w=.86):
    """Half a log, hollowed out by hand."""
    at = np.asarray(at, float)
    a = np.linspace(-np.pi / 2, np.pi / 2, 11)
    x = np.linspace(-w / 2, w / 2, 9)
    r = .20 * (1 + .05 * noise(9, 2, 4, False))
    out = np.array([np.stack([np.full(11, q), .21 - k * 1.0 * np.cos(a), k * 1.12 * np.sin(a)], -1) for q, k in zip(x, r)])
    C = mix(PEAT, PEAT_LOW, np.clip(.5 * waves(out.reshape(-1, 3) * [.4, 1.5, 1.5], 3, 9).reshape(9, 11) + .4, 0, 1))
    C = mix(C, "8A6C48", .5 * smooth(.10, .21, out[..., 1]))
    g = grid(out, C)
    c = V3(0, .21, 0)
    q = g.V[g.T[60]]
    if np.cross(q[1] - q[0], q[2] - q[0]) @ (q.mean(0) - c) < 0:
        g = Shape(g.V, g.T[:, ::-1], g.C)
    add(g.move(None, at))
    for sx, row in ((-1, out[0]), (1, out[-1])):
        ringed = np.vstack([row, [[row[0, 0], .21, 0]]])
        f = fan(ringed, "A98B62", (row[0, 0], .13, 0))
        q = f.V[f.T[3]]
        add((f if np.cross(q[1] - q[0], q[2] - q[0])[0] * sx > 0 else Shape(f.V, f.T[:, ::-1], f.C)).move(None, at))
    add(box((w - .02, .02, .36), "2A1C15", at=at + [0, .19, 0], bevel=.008))
    for z in (-1, 1):
        e = np.array([(q, .215, z * k * 1.10) for q, k in zip(x, r)]) + at
        add(tube(e, .024, "A98B62", 7))
    path = np.array([(q, .10, .0) for q in x]) + at
    add(along(path, .205, -32, .06, .55, .050, PEAT_LOW, 2), along(path, .205, -5, .96, .55, .045, PEAT_LOW, 5), crease=80)
    add(box((.09, .10, .30), PEAT, at=at + [-.27, .0, 0], bevel=.02), box((.09, .10, .30), PEAT, at=at + [.27, .0, 0], bevel=.02))


def turnip(r=.13, seed=1):
    """A root with honey-coloured shoulders; its crown in the origin."""
    p = [(.0, -1.95), (.05, -1.8), (.16, -1.55), (.62, -1.2), (.98, -.75), (.95, -.35), (.62, -.05), (.2, .02), (0, .02)]
    s = lathe([(a * r, b * r) for a, b in p], "D9CBA4", 14)
    y = s.V[:, 1] / r
    return Shape(s.V, s.T, mix(mix("D9CBA4", "8A744A", np.clip(.5 * smooth(-1.0, -1.7, y) + .3 * waves(s.V / r, seed, 2.5), 0, 1)), HONEY, .9 * smooth(-.75, -.25, y)))


def greens(k=1., seed=1, n=5, colour="7F9042", low="2C3818"):
    out = []
    for i, a in enumerate(np.linspace(-62, 62, n)):
        a = np.radians(a + 6 * np.sin(5 * i + seed))
        L = (.40 - .10 * abs(np.sin(a))) * k
        tip = V3(np.sin(a) * L, np.cos(a) * L, .10 * k * np.cos(2.1 * i + seed))
        out += [tube([V3(0, 0, 0), tip * .45], [.014 * k, .010 * k], "A9A860", 6), leaf(tip * .30, tip, .15 * k, colour, low, .05 * k, seed=i)]
    return join(*out)


def feed_or_hunt():
    """A feeding trough with three roots in it, the leaves still on."""
    s, t = Thing(), Thing()
    s.add(moss(9, .54, .31))
    trough(s.add)
    for x, z, a, r, k in ((-.24, .03, -62, .145, 2), (.26, .02, 58, .145, 5), (.0, .06, 8, .175, 7)):
        s.add(turnip(r, k).move(euler(12, 0, a), (x, .40 if k < 7 else .53, z)))
    s.add(greens(.62, 3, 4).move(euler(0, 0, 60), (-.27, .43, .02)), greens(.62, 6, 4).move(euler(0, 0, -60), (.29, .43, .02)))
    t.add(greens(1.12, 1, 5))
    return s, t, (-.0, .525, .06)


def forager():
    """The same trough, nearly emptied: a bitten root and some clover."""
    s, t = Thing(), Thing()
    s.add(moss(6, .54, .31))
    trough(s.add)
    s.add(turnip(.155, 4).move(euler(10, 0, -72), (-.13, .395, .06)))
    s.add(stone((-.155, .43, .145), (.055, .050, .045), "F0E6C6", "A9925E", seed=3, rows=6, sides=9))
    for x, z in ((.10, .10), (.33, .0), (-.34, .08)):
        s.add(leaf((x, .325, z), (x + .13, .345, z + .05), .09, "7F9042", "2C3818", .02, (0, 1, .4)))
    stems = ((-.13, .30, "leaf"), (.02, .42, "head"), (.15, .33, "head"), (-.05, .22, "leaf"), (.21, .20, "leaf"))
    for k, (x, y, what) in enumerate(stems):
        tip = V3(x, y, .03 * (-1) ** k)
        t.add(tube(curve([V3(.03 * x, 0, 0), tip * .5 + V3(.02, 0, .01), tip], 6), [.013] * 6, "8E9A4E", 6))
        if what == "head":
            q = blob(tip + [0, .03, 0], (.062, .060, .058), HONEY, 9, 12, bump=.18, seed=k)
            t.add(worn(q, HONEY_LOW, k, .5, .6, scale=40))
        else:
            for a in np.radians((-75, 0, 75)):
                t.add(leaf(tip, tip + V3(np.sin(a), np.cos(a), .15) * .115, .105, "7F9042", "2C3818", .015, seed=k))
    return s, t, (.14, .33, .02)


def waystone():
    """A few flat stones piled up, with a strip of linen."""
    s, t = Thing(), Thing()
    s.add(ground(.44, .26, "4A5428", "2A3118", "67723A", 4, .07))
    y = .06
    for k, (r, h, x) in enumerate(((.31, .105, .0), (.25, .095, .03), (.19, .085, -.02), (.125, .075, .015))):
        s.add(stone((x, y + h * .85, 0), (r, h, r * .78), ("A09678", "AEA384", "948A6C", "B9AE8E")[k], "1E1C1A", "B5AF95", k + 2, .08, rows=9, sides=14, flat=.12))
        y += h * 1.62
    P = np.array([(-.02 + .20 * np.sin(b), .455, .155 * np.cos(b)) for b in np.linspace(-1.2, 1.2, 9)])
    s.add(ring((-.02, .455, 0), .196, .017, LINEN, (.05, 1, 0), 20, .80))
    t.add(knot((0, 0, .01), LINEN, LINEN_LOW, ((-.09, -.27), (.08, -.21)), .085, .034, 2))
    return s, t, (.03, .455, .165)


# ---------------------------------------------------------------- Holy: ivory, wine red lining, teal
IVORY, IVORY_LOW, SAND_STONE, TEAL, TEAL_LOW, WAX = "DDCDA6", "7A5C38", "8A6A44", "1C6F6E", "0B3034", "EFE3C4"


def flagstone(seed=1, rx=.52, rz=.29):
    return ground(rx, rz, SAND_STONE, "5C452C", "B99B6C", seed, .080, rough=.07)


def pilgrims_path():
    """Candle ends on a worn step, one still alight."""
    s, t = Thing(), Thing()
    s.add(flagstone(3))
    for k, (w, h, d, y, z) in enumerate(((.86, .13, .46, .125, -.01), (.62, .12, .32, .25, -.05))):
        b = box((w, h, d), IVORY, euler(0, 2 - 4 * k, 0), (0, y, z), .035)
        s.add(worn(Shape(b.V, b.T, mix(b.C, "F0E4C4", .5 * smooth(y, y + h / 2, b.V[:, 1]))), IVORY_LOW, k + 3, .5, .5, scale=7))
    r, c = 12, 7
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    path = curve([(0, .322, -.16), (0, .322, .05), (0, .300, .125), (0, .215, .135), (0, .200, .16), (0, .195, .215), (0, .09, .235)], r)     # a runner laid over both steps
    G = np.stack([.135 * v + .02, path[:, None, 1] + .004 * np.cos(4 * v) - .02 * (u > .95) * np.abs(np.sin(4 * v)), path[:, None, 2] + 0 * v], -1)
    s.add(Sheet(G, mix(WINE, WINE_LOW, np.clip(.4 * waves(G.reshape(-1, 3), 2, 14).reshape(r, c) + .5 * smooth(.7, 1, np.abs(v)), 0, 1)), .016).shape)
    for k, (x, y, z, rad, h, lit) in enumerate(((.02, .335, -.03, .070, .34, 1), (-.20, .31, -.05, .062, .20, 0), (.215, .31, -.04, .058, .25, 1), (-.33, .19, .10, .060, .13, 0), (.33, .19, .11, .052, .09, 0), (-.11, .19, .165, .050, .16, 1))):
        p = [(0, 0), (rad * 1.6, 0), (rad * 1.5, .014), (rad * 1.05, .03), (rad, .06), (rad * .97, h * .9), (rad * 1.02, h), (rad * .7, h - .015), (0, h - .02)]
        s.add(turned([(q, max(yy, 0)) for q, yy in p], WAX, 13, (x, y, z), low="A98E5E", seed=k, amount=.3, foot=.5))
        s.add(tube([(x, y + h - .03, z), (x + .006, y + h + .035, z)], .009, INK, 6))
        for a in (-.6, .5):                            # wax that ran down
            q = np.array([(x + rad * 1.0 * np.sin(a), y + h - .01 - k_ * h * .5, z + rad * 1.0 * np.cos(a)) for k_ in np.linspace(0, 1, 5)])
            s.add(tube(q, [.012, .014, .014, .018, .008], "FBF1D6", 6))
        if lit and k:
            for q, g in flame(.17, .040, k, .02):
                s.add(q.move(None, (x + .005, y + h + .01, z)), glow=g, crease=80)
    for q, g in flame(.24, .056, 1, .02):
        t.add(q, glow=g, crease=80)
    return s, t, (.026, .690, -.03)


def light_bay():
    """A small open arch full of light, with a bowl in front."""
    s, t = Thing(), Thing()
    s.add(flagstone(5))
    b = box((.84, .11, .40), IVORY, at=(0, .12, -.02), bevel=.03)
    s.add(worn(b, IVORY_LOW, 3, .5, .5, scale=7))
    q = np.linspace(-1, 1, 21)
    path = np.array([(-.29, .16, -.05)] + [(-.29, y, -.05) for y in (.34, .52)] + [(.29 * np.sin(a), .60 + .36 * np.cos(a), -.05) for a in np.linspace(-np.pi / 2, np.pi / 2, 13)] + [(.29, y, -.05) for y in (.52, .34)] + [(.29, .16, -.05)])
    g = tube(path, .062, IVORY, 10)
    s.add(Shape(g.V, g.T, mix(IVORY, IVORY_LOW, np.clip(.45 * waves(g.V, 4, 9) + .5 * smooth(.45, .15, g.V[:, 1]), 0, 1))))
    s.add(along(path, .063, -20, .03, .26, .040, IVORY_LOW, 2), along(path, .063, 10, .62, .42, .036, IVORY_LOW, 6), along(path, .063, 30, .97, .78, .036, "5F4A2E", 3), crease=80)
    for x in (-.29, .29):
        s.add(worn(box((.17, .075, .17), IVORY, at=(x, .205, -.05), bevel=.02), IVORY_LOW, 4, .4, .5), worn(box((.155, .05, .155), IVORY, at=(x, .56, -.05), bevel=.015), IVORY_LOW, 5, .4, .4))
    s.add(turned([(0, 0), (.09, 0), (.13, .03), (.165, .09), (.155, .10), (.11, .06), (0, .05)], TEAL, 16, (-.02, .175, .13), .8, TEAL_LOW, 2, .4, .5))     # a bowl for small gifts
    for x, z, c in ((-.06, .12, BRONZE), (.02, .15, "C9B27A"), (.03, .10, "8A3A3A")):
        s.add(stone((x, .255, z), (.040, .026, .035), c, BRONZE_LOW, seed=3, rows=6, sides=8))
    s.add(knot((.245, .60, .03), WINE, WINE_LOW, ((-.04, -.24), (.06, -.20)), .06, .028, 3))
    a = np.linspace(-np.pi / 2, np.pi / 2, 13)
    ring_ = np.array([(.20 * np.sin(x), .13 + .27 * np.cos(x), 0) for x in a] + [(.20, -.10, 0), (.19, -.26, 0), (.0, -.265, 0), (-.19, -.26, 0), (-.20, -.10, 0)])
    front, back = ring_ + [0, 0, .018], ring_ - [0, 0, .018]
    f = fan(front[::-1], LIGHT, (0, .06, .030))
    f.C = mix("FFF1BE", LIGHT, smooth(.05, .30, np.linalg.norm(f.V * [1, .7, 0] - [0, .06, 0], axis=1)))
    f = f if np.cross(f.V[f.T[0, 1]] - f.V[f.T[0, 0]], f.V[f.T[0, 2]] - f.V[f.T[0, 0]])[2] > 0 else Shape(f.V, f.T[:, ::-1], f.C)
    t.add(f, Shape(f.V * [1, 1, -1], f.T[:, ::-1], f.C), glow=.9)
    e = grid(np.stack([back, front]), LIGHT, closed=True)
    t.add(e, glow=.9)
    return s, t, (.0, .545, -.05)


def gatecrasher():
    """A fighter's helmet on a stone. Its visor is pushed up a step for each blow that lands."""
    s, t, helm = Thing(), Thing(), Thing()
    s.add(flagstone(7))
    b = box((.66, .20, .44), IVORY, euler(0, -6, 0), (0, .17, -.02), .045)
    s.add(worn(Shape(b.V, b.T, mix(b.C, "F0E4C4", .5 * smooth(.2, .27, b.V[:, 1]))), IVORY_LOW, 4, .55, .5, scale=7))
    M, ML, MH, EDGE = "77694F", "1E1713", "B7A67E", "4A3A26"
    y0 = .275
    p = [(.300, 0), (.292, .020), (.250, .085), (.246, .15), (.264, .26), (.268, .36), (.246, .46), (.180, .545), (.090, .588), (0, .60)]
    h = lathe(refine(p, 26), M, 34)                     # a round skull, drawn in at the neck, flared at the rim
    a = np.arctan2(h.V[:, 0], h.V[:, 2])
    C = mix(M, ML, np.clip(.45 * np.clip(waves(h.V, 5, 7), 0, 1) + .5 * np.exp(-((h.V[:, 1] - .10) / .04) ** 2), 0, .9))
    C = mix(C, MH, .55 * smooth(.40, .56, h.V[:, 1]))
    V = h.V * [1, 1, 1.10] - .035 * np.exp(-((a - .95) / .28) ** 2 - ((h.V[:, 1] - .44) / .06) ** 2)[:, None] * unit(h.V * [1, .4, 1])        # a dent
    helm.add(Shape(V, h.T, C).move(None, (0, y0, 0)))
    deg = lambda q, y, r, dz=0.: np.stack([r * np.sin(np.radians(q)), np.broadcast_to(y, np.shape(q)) * 1., 1.10 * r * np.cos(np.radians(q)) + dz], -1)
    q, y = np.meshgrid(np.linspace(-56, 56, 15), np.linspace(.12, .40, 7))
    helm.add(grid(deg(q, y0 + y, .272), "0B090B"))       # the dark inside the opening
    ring_ = np.concatenate([deg(q, y0 + y, .274)[0, :-1], deg(q, y0 + y, .274)[:-1, -1], deg(q, y0 + y, .274)[-1, :0:-1], deg(q, y0 + y, .274)[:0:-1, 0]])
    helm.add(tube(ring_, .012, EDGE, 6, closed=True))
    e = np.linspace(0, 360, 30, endpoint=False)
    helm.add(tube(deg(e, y0 + .012, .298), .015, EDGE, 6, closed=True))
    for sx in (-1, 1):                                  # the pins the visor turns on
        helm.add(disc(deg(np.array(sx * 74.), y0 + .335, .276), .036, MH, unit(V3(sx, 0, .3)), .030))
    k = np.linspace(-1.60, .80, 17)[::-1]                # the crest, from the brow to the neck
    base = np.array([(0, y0 + .20 + .405 * np.cos(x), .290 * np.sin(x)) for x in k])
    out = unit(np.array([(0, np.cos(x) * .8, .6 * np.sin(x)) for x in k]))
    H = .200 * np.interp(np.linspace(0, 1, 17), [0, .15, .6, 1], [.40, .95, 1.05, .75]) * (1 + .10 * noise(17, 6, 2, False))
    G = np.stack([base - out * .02, base + out * H[:, None] * .55, base + out * H[:, None]], 0)[:, ::-1]
    cr = np.zeros(G.shape); cr[0], cr[1], cr[2] = lin(WINE_LOW), lin(WINE), mix(WINE, "9A4438", .5)
    for sx in (-1, 1):
        g = grid(G + [sx * .036, 0, 0] * np.array([1, .9, .25])[:, None, None], cr)
        f = np.cross(g.V[g.T[9, 1]] - g.V[g.T[9, 0]], g.V[g.T[9, 2]] - g.V[g.T[9, 0]])
        helm.add(g if f[0] * sx > 0 else Shape(g.V, g.T[:, ::-1], g.C), crease=80)
        for j in (3, 7, 11, 14):                        # single brushed strands
            P = np.linspace(G[0, j], G[2, j], 5) + [sx * .040, 0, 0] * np.linspace(1, .3, 5)[:, None]
            helm.add(stroke(P, np.broadcast_to(V3(sx, 0, 0), P.shape).copy(), .028, WINE_LOW, j, .5), crease=80)
    helm.add(tube(G[2][::-1], .012, mix(WINE, "9A4438", .5), 6), tube(base - out * .01, .024, EDGE, 7))
    turn = euler(0, -30, 0)
    s.parts += [(q_.move(turn, (.02, 0, -.02)), *how) for q_, *how in helm.parts]
    # the visor: one bent plate with a ridge, two slits to look through and holes to breathe
    middle = turn @ V3(0, 0, .30)
    plate = lambda q, y: deg(q, y, .290 + .060 * np.exp(-(np.asarray(q) / 20.) ** 2) * np.interp(y, [-.16, -.02, .13], [.35, 1, .30]) - .030 * smooth(-.04, -.17, np.asarray(y, float)))
    q, v = np.meshgrid(np.linspace(-66, 66, 25), np.linspace(1, 0, 10))
    low_edge = -.165 + .075 * np.abs(q / 66) ** 1.6
    y = low_edge + (.135 - .02 * (q / 66) ** 2 - low_edge) * v
    C = mix("9A8862", "4A3B28", np.clip(.45 * np.clip(waves(plate(q, y).reshape(-1, 3), 8, 8).reshape(q.shape), 0, 1) + .55 * smooth(.35, 0, v), 0, .9))
    C = mix(C, "CDBE96", .6 * np.exp(-(q / 7) ** 2) + .35 * smooth(.85, 1, v))
    front = Sheet(plate(q, y), C, .014)
    t.add(front.shape.move(turn, -middle), crease=60)
    def mark(qs, ys, w, tone, lift=.012):
        qs, ys = np.asarray(qs, float), np.asarray(ys, float)
        P = plate(qs, ys); N = unit(P * [1, 0, 1])
        t.add(stroke(P + N * lift, N, w, tone, 1, 0).move(turn, -middle), crease=80)
    for sx in (-1, 1):
        x = sx * np.linspace(9, 54, 10)
        mark(x, .050 - .008 * np.abs(x / 54), .060, "0B090B"); mark(x, .018 - .008 * np.abs(x / 54), .014, "D9CBA6")
        for d, y_ in ((14, -.060), (24, -.055), (34, -.048)):
            mark(np.full(4, sx * d), np.linspace(y_ + .022, y_ - .030, 4), .026, "0B090B")
    return s, t, tuple(V3(.02, y0 + .235, -.02) + middle)


def envelope(w=.44, h=.30, seed=1, seal=True, thick=.030):
    """A letter, seen from its closed side."""
    r, c = 7, 9
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    G = np.stack([w / 2 * v, h / 2 - h * u, .012 * np.cos(2 * v) * np.sin(np.pi * u) + .004 * np.sin(5 * v + seed)], -1)
    C = mix("E9DCB9", "A98E60", np.clip(.35 * waves(G.reshape(-1, 3), seed, 9).reshape(r, c) + .5 * smooth(.85, 1, np.maximum(np.abs(v), np.abs(2 * u - 1))), 0, 1))
    s = Sheet(G, C, thick)
    out = [s.shape, s.ink([(.02, .03), (.56, .47)], .022, "5A4228", seed, .1), s.ink([(.02, .97), (.56, .53)], .022, "5A4228", seed + 1, .1), s.ink([(.97, .04), (.50, .34)], .014, "8A6E48", seed + 2, .2), s.ink([(.97, .96), (.50, .66)], .014, "8A6E48", seed + 3, .2)]
    if seal:
        P, N = s.at(.58, .5)
        out.append(worn(stone(P + N * .010, (w * .115, w * .11, .022), WINE, WINE_LOW, "9A4438", seed=4, rows=8, sides=12), WINE_LOW, 3, .4, .3, scale=30))
        out.append(stroke(np.array([P + V3(-.022, .0, .034), P + V3(0, .004, .036), P + V3(.022, .0, .034)]), np.tile([0, 0, 1.], (3, 1)), .014, WINE_LOW, 1, 0))
    return join(*out)


def letters():
    """A messenger's bag, one letter half out of it."""
    s, t = Thing(), Thing()
    s.add(flagstone(4, .54, .30))
    L, LL, LH = "7A4E30", "2A160E", "A9774A"
    b = box((1, 1, 1), L, bevel=.16)
    V = b.V.copy()
    V = V * [.80, .46, .24]
    V[:, 0] *= 1 + .10 * smooth(.23, -.23, V[:, 1])
    V[:, 2] *= 1 + .5 * smooth(.1, -.2, V[:, 1]) * (np.abs(V[:, 0]) < .39)
    body = Shape(V, b.T, mix(L, LL, np.clip(.55 * np.clip(waves(V, 4, 7), 0, 1) + .45 * smooth(-.02, -.23, V[:, 1]), 0, 1))).move(None, (0, .30, 0))
    s.add(body)
    s.add(box((.70, .02, .16), "120B0A", at=(0, .535, .0), bevel=.008))
    face = Sheet(np.stack(np.broadcast_arrays(np.linspace(-.38, .38, 9)[None, :], np.linspace(.50, .10, 7)[:, None], np.interp(np.linspace(.50, .10, 7), [.1, .3, .5], [.170, .160, .124])[:, None]), -1), L, .004)
    s.add(face.ink([(.10, .05), (.5, .09), (.95, .04)], .055, LL, 2, .4), face.ink([(.95, .28), (.98, .55), (.90, .80)], .055, LL, 6, .5), face.ink([(.12, .94), (.5, .91), (.9, .95)], .050, LL, 4, .4), crease=80)
    for x in (-.22, .22):                              # two straps with buckles
        s.add(ribbon(curve([(x, .53, .125), (x, .40, .165), (x, .27, .185)], 6), (0, .1, 1), .070, LL, .018), ring((x, .34, .190), .036, .011, BRONZE, (0, .1, 1), 10))
    r, c = 8, 9                                        # the flap, thrown back
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    G = np.stack([.385 * v * np.interp(u, [0, .25, 1], [.70, .95, 1]), .86 - .34 * u - .05 * v ** 2 * (1 - u), -.20 + .10 * u + .02 * np.cos(3 * v)], -1)
    flap = Sheet(G, mix(L, LL, np.clip(.45 + .4 * waves(G.reshape(-1, 3), 2, 8).reshape(r, c), 0, 1)), .030)
    s.add(flap.shape, flap.ink([(.12, .22), (.06, .5), (.12, .78)], .022, LH, 3, .1))
    for x, y, z, a, k in ((-.20, .60, -.065, 11, 3), (.21, .585, -.045, -9, 5), (.02, .64, -.035, 3, 8)):
        s.add(envelope(.40, .27, k, False, .018).move(euler(-6, 0, a), (x, y, z)))
    p = curve([(-.39, .50, .0), (-.53, .40, .10), (-.50, .14, .19), (-.28, .10, .27), (-.05, .105, .285)], 18)
    s.add(tube(p, .030, LL, 8, flat=.45))
    t.add(envelope(.52, .34, 1).move(euler(-4, 0, -5), (0, .19, 0)))
    return s, t, (.03, .47, .065)


def cushion(add, at, w=.92, d=.50, h=.17, colour=TEAL, low=TEAL_LOW, pipe=WINE, seed=1, dent=.05):
    at = np.asarray(at, float)
    n, m = 9, 30
    v = np.linspace(-1.5, 1.5, n)
    a = np.linspace(0, 2 * np.pi, m, endpoint=False)
    sq = lambda q, e: np.sign(q) * np.abs(q) ** e
    G = np.array([np.stack([w / 2 * np.cos(x) ** .45 * sq(np.sin(a), .62), h / 2 * np.sin(x) * np.ones(m), d / 2 * np.cos(x) ** .45 * sq(np.cos(a), .62)], -1) for x in v])
    e = (np.hypot(G[..., 0] / w * 2, G[..., 2] / d * 2))
    G[..., 1] = G[..., 1] * (1 - .25 * smooth(.8, 1.35, e)) - dent * np.exp(-(e / .55) ** 2) * (np.sin(v) > 0)[:, None]
    C = mix(colour, low, np.clip(.4 * waves(G.reshape(-1, 3), seed, 8).reshape(n, m) + .6 * smooth(0, -h / 2, G[..., 1]), 0, 1))
    s = grid(G, C, closed=True) + fan(G[-1], C[-1, 0], (0, h / 2 - dent, 0))
    add(s.move(None, at + [0, h / 2, 0]))
    if pipe:
        add(tube(G[n // 2] * [1.01, 1, 1.01] + at + [0, h / 2, 0], .017, pipe, 6, closed=True))
    return G + at + [0, h / 2, 0]


def stay_a_while():
    """A dented cushion and a steaming bowl of tea."""
    s, t = Thing(), Thing()
    s.add(flagstone(6, .54, .32))
    cushion(s.add, (0, .075, -.03), .98, .52, .19, WINE, WINE_LOW, "C9B27A", 3, .0)
    G = cushion(s.add, (.01, .215, -.04), .88, .46, .19, TEAL, TEAL_LOW, "C9B27A", 5, .055)
    for x in (-1, 1):
        for z in (-1, 1):
            c = V3(.01 + x * .415, .31, -.04 + z * .20)
            s.add(turned([(0, .03), (.022, .02), (.018, -.005), (.034, -.06), (.026, -.075), (0, -.075)], "C9B27A", 9, c, low=BRONZE_LOW))
    path = np.array([(x, .30, -.04) for x in np.linspace(-.40, .42, 9)])
    s.add(along(path, .20, -40, .08, .50, .050, TEAL_LOW, 2), along(path, .205, -28, .95, .58, .045, TEAL_LOW, 5), crease=80)
    p = [(0, 0), (.085, 0), (.080, .018), (.13, .055), (.175, .12), (.188, .175), (.178, .178), (.16, .13), (0, .12)]
    s.add(turned(p, IVORY, 20, (.0, .345, .02), .95, "5F4A2E", 4, .45, .6))
    s.add(ring((0, .52, .02), .184, .010, "3A2A20", (0, 1, 0), 20, .95), disc((0, .486, .02), .160, "7A4A1E", (0, 1, 0), .014, 16, .95))
    bowl = np.array([(0, .345 + y, .02) for y in np.linspace(.03, .17, 5)])
    s.add(along(bowl, (.10, .145, .172, .186), -24, .9, .1, .055, "8A6E48", 3), crease=80)
    q = steam(.46, .062, "F4F1E6", "B9B3A4", 1, .065)
    t.add(q, steam(.30, .042, "F4F1E6", "B9B3A4", 4, .05).move(None, (.085, .01, .02)))
    return s, t, (-.02, .50, .02)


def watch(add, r=.15):
    """A pocket watch that hangs from the origin, stopped."""
    at = V3(0, -.10 - r, 0)
    add(ring((0, -.052, 0), .034, .010, BRONZE, (0, 0, 1), 10), turned([(0, -.02), (.022, -.018), (.020, .012), (.028, .022), (0, .03)], BRONZE, 9, at + [0, r + .012, 0]))
    add(worn(disc(at, r, "8E7038", h=.085, n=22), BRONZE_LOW, 3, .5, .5))
    add(disc(at + [0, 0, .040], r * .80, "EADDBB", h=.016, n=20), ring(at + [0, 0, .044], r * .84, .015, "B89A5E", (0, 0, 1), 20))
    for k in range(12):
        d = V3(np.sin(k * np.pi / 6), np.cos(k * np.pi / 6), 0)
        add(stroke(np.array([at + d * r * .60, at + d * r * .72]) + [0, 0, .049], np.tile([0, 0, 1.], (2, 1)), .012, INK, 1, 0, n=2) if False else ribbon(np.array([at + d * r * .58, at + d * r * .73]) + [0, 0, .050], (0, 0, 1), .014, INK, .003), crease=80)
    for a, L, w in ((205, .40, .024), (215, .62, .018)):
        d = V3(np.sin(np.radians(a)), np.cos(np.radians(a)), 0)
        add(ribbon(np.array([at - d * r * .08, at + d * r * L]) + [0, 0, .054], (0, 0, 1), w, INK, .004), crease=80)
    add(disc(at + [0, 0, .056], .013, INK, h=.008, n=8))


def trade_up():
    """A tray with a comb, a parcel, a cup and a watch on its hook."""
    s, t = Thing(), Thing()
    s.add(flagstone(8, .56, .32))
    W = "6A4428"
    s.add(worn(box((1.02, .045, .46), W, at=(0, .115, 0), bevel=.018), "24140C", 3, .6, .2, scale=7))
    for z in (-.22, .22):
        s.add(worn(box((1.06, .085, .036), W, at=(0, .15, z), bevel=.014), "24140C", 5, .5, .3))
    for x in (-.51, .51):
        s.add(worn(box((.036, .085, .46), W, at=(x, .15, 0), bevel=.014), "24140C", 6, .5, .3))
    R, at = euler(-24, 14, 6), V3(-.355, .24, .05)       # a comb of bone
    r, c = 5, 9
    u, v = np.meshgrid(np.linspace(0, 1, r), np.linspace(-1, 1, c), indexing="ij")
    G = np.stack([.125 * v, .115 - .23 * u - .035 * v ** 2 * (1 - u), 0 * u], -1)
    comb = Sheet(G, mix("DDCFA8", "7F6A44", np.clip(.4 * waves(G.reshape(-1, 3), 2, 14).reshape(r, c) + .3 * u, 0, 1)), .026)
    s.add(comb.shape.move(R, at))
    for x in np.linspace(.12, .88, 6):
        s.add(comb.ink([(.44, x), (1, x)], .016, INK, 2, 0, 4).move(R, at), crease=80)
    s.add(comb.ink([(.30, .10), (.27, .5), (.31, .90)], .014, "7F6A44", 3, .2).move(R, at), crease=80)
    s.add(parcel((.27, .19, .24), "BFA06A", "6A4C2C", WINE, 4, (-.08, .14, .02), 12, False))
    q = np.linspace(0, 2 * np.pi, 21)[:-1]
    sq = lambda x: np.sign(x) * np.abs(x) ** .22
    R = euler(0, 12, 0)
    s.add(tube((np.stack([0 * q, .095 + .108 * sq(np.sin(q)), .134 * sq(np.cos(q))], -1)) @ R.T + [-.08, .14, .02], .020, WINE, 6, closed=True, flat=.6), knot((-.08, .355, .04), WINE, WINE_LOW, ((-.10, -.045), (.10, -.05)), .055, .030, 2))
    s.add(turned([(0, 0), (.055, 0), (.05, .015), (.018, .035), (.018, .10), (.06, .13), (.088, .19), (.092, .25), (.082, .25), (.07, .19), (0, .16)], TEAL, 14, (.14, .135, .10), low=TEAL_LOW, foot=.4))
    s.add(ring((.14, .385, .10), .088, .009, "C9B27A", (0, 1, 0), 14))
    s.add(turned([(0, 0), (.10, 0), (.10, .025), (.04, .045), (0, .05)], BRONZE, 14, (.36, .135, -.06), low=BRONZE_LOW))
    s.add(pole([(.37, .16, -.06), (.41, .48, -.06), (.40, .80, -.05), (.32, .91, -.02), (.255, .87, .02), (.25, .82, .03)], (.022, .020, .018, .016, .014, .010), BRONZE, BRONZE_LOW, "B89A5E", 2, 8, ((-15, .1, .55, .02),), n=18, rough=.03))
    watch(t.add, .165)
    return s, t, (.25, .875, .03)



# ---------------------------------------------------------------- the reward pieces, shown beside the player for a moment
def award_crown():
    s = Thing()
    crown_ring(s.add, (0, 0, 0))
    s.add(disc((0, .06, 0), .30, "1A1214", (0, 1, 0), .03, 18, .80))
    for x, z, h, w, k in ((.02, .04, .46, .10, 1), (-.13, .0, .33, .08, 4), (.15, -.03, .36, .085, 7)):
        for q, g in flame(h, w, k):
            s.add(q.move(None, (x, .06, z)), glow=g, crease=80)
    return s


def award_bargain():
    """A small tied bundle and a ring."""
    s = Thing()
    p = [(0, 0), (.20, .01), (.285, .09), (.29, .20), (.22, .32), (.10, .40), (.075, .43), (.12, .50), (.17, .545), (.10, .52), (0, .50)]
    b = lathe(refine(p, 18), LINEN, 22)
    a = np.arctan2(b.V[:, 0], b.V[:, 2])
    V = b.V * np.c_[1 + .05 * np.sin(7 * a), np.ones(len(a)), .9 + .05 * np.sin(7 * a)]
    s.add(Shape(V, b.T, mix(LINEN, LINEN_LOW, np.clip(.45 * np.clip(-np.sin(7 * a), 0, 1) + .5 * smooth(.16, 0, V[:, 1]) + .25 * waves(V, 3, 8), 0, 1))))
    s.add(ring((0, .425, 0), .088, .020, WINE, (0, 1, 0), 14, .95), knot((.02, .42, .095), WINE, WINE_LOW, ((-.07, -.17), (.09, -.14)), .05, .030, 2))
    path = np.array([(0, y, 0) for y in np.linspace(.05, .36, 7)])
    s.add(along(path, (.25, .285, .295, .27, .20, .13), -34, .9, .15, .060, LINEN_LOW, 3), along(path, (.25, .285, .295, .27, .20, .13), 26, .85, .3, .045, LINEN_LOW, 6), crease=80)
    s.add(ring((.27, .075, .17), .085, .024, "B89A5E", (-.3, .8, .7), 16))
    return s


def award_watch():
    s = Thing()
    watch(s.add, .24)
    s.add(tube(curve([(0, -.03, 0), (.13, .03, .0), (.26, -.05, .02), (.31, -.22, .03), (.29, -.40, .05), (.20, -.53, .06)], 22), .015, BRONZE, 6))
    return s


def award_meal():
    s = Thing()
    tin_bowl(s.add, (0, 0, 0), .32, .24)
    for k, (x, z, c) in enumerate(((-.12, .08, "A9762F"), (.10, .10, "8A3A22"), (.0, -.10, "A9762F"))):
        s.add(stone((x, .20, z), (.055, .03, .05), c, "4A2A14", seed=k, rows=6, sides=8))
    s.add(ladle().move(None, (.06, .17, -.04)))
    s.add(leaf((-.06, .205, .02), (-.20, .25, .06), .09, "7F8A42", "2C3214"))
    return s


def award_roots():
    s = Thing()
    s.add(turnip(.21, 7))
    s.add(greens(1.0, 1, 5))
    s.add(ring((0, .035, 0), .042, .016, MINT, (0, 1, 0), 10), knot((.01, .03, .045), MINT, MINT_LOW, ((-.09, -.17), (.08, -.14)), .055, .026, 2))
    return s


def award_coat():
    s = Thing()
    standing_coat(s.add)
    return s


def award_helm():
    """A digger's cap of leather and iron with a candle end stuck to its front."""
    s = Thing()
    p = refine([(.27, .0), (.275, .06), (.262, .16), (.215, .25), (.12, .305), (0, .32)], 12)
    c = lathe(p, "6E4A32", 24)
    s.add(Shape(c.V * [1, 1, 1.1], c.T, mix("6E4A32", "24140C", np.clip(.5 * waves(c.V, 4, 8) + .4 * smooth(.08, 0, c.V[:, 1]), 0, 1))))
    s.add(turned([(.26, .02), (.345, -.005), (.36, .008), (.345, .022), (.26, .055)], "6E4A32", 24, (0, 0, 0), 1.18, "24140C", 3, .5, .2))
    s.add(ring((0, .055, 0), .280, .024, "5A5254", (0, 1, 0), 24, 1.1))
    for z in (0, 90):
        q = np.linspace(-1.45, 1.45, 13)
        P = np.array([(.0, .06 + .275 * np.cos(x), .295 * np.sin(x)) for x in q]) @ euler(0, z, 0).T * ([1, 1, 1] if z == 0 else [.93, 1, 1])
        s.add(ribbon(P, unit(P - [0, .06, 0]), .062, "5A5254", .026))
    for a in range(0, 360, 60):
        d = V3(np.sin(np.radians(a + 30)), 0, 1.1 * np.cos(np.radians(a + 30)))
        s.add(stone(d * .30 + V3(0, .055, 0), (.018, .018, .018), BRONZE, BRONZE_LOW, seed=2, rows=5, sides=7))
    path = np.array([(0, y, 0) for y in np.linspace(.03, .27, 6)])
    s.add(along(path, (.285, .283, .27, .23, .16), 40, .1, .8, .050, "24140C", 3), along(path, (.285, .283, .27, .23, .16), -48, .8, .1, .045, "24140C", 5), crease=80)
    at = V3(0, .115, .315)
    s.add(disc(at, .062, BRONZE, (0, 1, 0), .02, 14), turned([(.05, 0), (.042, .02), (.040, .12), (.03, .115), (0, .11)], WAX, 12, at, low="A98E5E"), tube([at + [0, .10, 0], at + [0, .145, 0]], .007, INK, 5))
    for q, g in flame(.17, .040, 2, .02):
        s.add(q.move(None, at + [.0, .13, 0]), glow=g, crease=80)
    return s


AWARD = dict(award01=("Crown Power", award_crown), award10=("The Bargain", award_bargain), award11=("Trade Up", award_watch), award14=("Chef's Kiss", award_meal),
             award23=("Feed or Hunt", award_roots), award24=("Warm Coat", award_coat), award25=("Breaker's Helm", award_helm))


def award(name):
    """Fitted into the hand: centred, its longer side as long as before."""
    f = AWARD[name][1]().form()
    lo, hi = f.P.min(0), f.P.max(0)
    k = min(.645 / (hi - lo)[:2].max(), 1.04 / np.linalg.norm(hi - lo))
    f.P = f.P - (lo + hi) / 2
    f = light.finish(f, R=fieldform.READING @ euler(14, 0, 0), sheen=1.17)
    f.P = f.P * k
    return f


# how the moving part moves: QuestCarving.Enamel.cs has the same table
MOTION = dict(the_warden="Rock", palisade="Bell", hold_the_fort="Wave", bounty_hunter="Rock", smugglers_run="Bell", two_banners="Wave", gallows_standard="Wave", rival_standard="Wave",
              ember_walk="Flame", the_burning_crown="Flame", let_him_cook="Rock", apple="Rock", berries="Rock", stew="Breathe", elite_slayer="Rock", tuber_eats="Rock",
              barrow_run="Wave", tunnel="Bell", the_bargain="Balance", a_cruel_joke="Rock", a_bone_to_pick="Wave", feed_or_hunt="Rock", forager="Rock", waystone="Wave",
              rime_hunt="Rock", watchtowers="Rock", whispers_in_the_brush="Rock", even_skeletons_get_cold="Rock", lost_brother="Rock",
              pilgrims_path="Flame", light_bay="Breathe", gatecrasher="Gate", letters="Rock", stay_a_while="Breathe", trade_up="Rock")
BUILD = {k: v for k, v in list(globals().items()) if callable(v) and v.__module__ == __name__ and k in MOTION}


GROUND = dict(Sentenced="the_warden palisade hold_the_fort bounty_hunter smugglers_run gallows_standard rival_standard two_banners",
              Fire="ember_walk the_burning_crown let_him_cook apple berries stew elite_slayer tuber_eats",
              Plague="barrow_run tunnel the_bargain a_cruel_joke a_bone_to_pick feed_or_hunt forager waystone",
              Frost="rime_hunt watchtowers whispers_in_the_brush even_skeletons_get_cold lost_brother",
              Holy="pilgrims_path light_bay gatecrasher letters stay_a_while trade_up")
SOIL = dict(Sentenced="92794F", Fire="44546A", Plague="7F7552", Frost="BCDAEE", Holy="EBD3A6")     # between the two tones of each ground
BOARD = """the_warden hold_the_fort bounty_hunter smugglers_run two_banners ember_walk the_burning_crown let_him_cook elite_slayer tuber_eats
barrow_run the_bargain a_cruel_joke a_bone_to_pick feed_or_hunt rime_hunt watchtowers whispers_in_the_brush even_skeletons_get_cold lost_brother
pilgrims_path gatecrasher letters stay_a_while trade_up""".split()         # the order of QuestEnamel.Illustration, then the awards


def build(name):
    s, t, pivot = BUILD[name]()
    region = next(r for r, names in GROUND.items() if name in names.split())
    gain, edge = light.REGIONS[region]
    return light.finish(s.form(ground=SOIL[region]), t.form(pivot), gain=gain, edge=edge)


def pack(name):
    if name in AWARD:
        return fieldform.write({"Quest award " + AWARD[name][0]: award(name)})
    s, t = build(name)
    return fieldform.write({"Quest stand " + name: s, "Quest token " + name: t})


def icons():
    """The sheet of small marks for the offer and the journal: the same objects, 64 pixels each."""
    jobs = []
    for n in BOARD + list(AWARD):
        made = fieldform.read((fieldform.ART / (n + ".bytes")).read_bytes()).values()
        parts = fieldform.placed(*made) if n in AWARD else fieldform.placed(*made, MOTION[n], .12)
        jobs.append(fieldform.job(parts, w=64, h=64, clear=True, line=1.5, ss=6))
    sheet = fieldform.Image.new("RGBA", (512, 256))
    for i, im in enumerate(fieldform.shots(jobs)):
        sheet.paste(im, (i % 8 * 64, i // 8 * 64))
    return sheet


def save(name):
    (fieldform.ART / (name + ".bytes")).write_bytes(pack(name))


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor() as pool:
        list(pool.map(save, sys.argv[1:] or [*BUILD, *AWARD]))
    icons().save(fieldform.ART / "Illustrations.png", optimize=True)
