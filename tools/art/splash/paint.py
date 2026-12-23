#!/usr/bin/env python3
"""Paints the ink of the champion splash: brush strokes, splashes and the five names in brush lettering.

    python3 tools/art/splash/paint.py            writes client-unity/UnityProject/Assets/Resources/Splash/Ink.png
    python3 tools/art/splash/paint.py <folder>   writes there instead

Everything is drawn here from seeded noise; nothing is traced or copied. Needs numpy, scipy and Pillow.
Red is how much ink lies on the paper, green how thick it lies (0 thin and light, 1 a dark pool), blue is spare.
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "../../../client-unity/UnityProject/Assets/Resources/Splash")


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(rng, h, w, fy, fx):
    """Smooth noise in 0..1 with fy by fx cells over an h by w sheet, stretched to its full range."""
    g = rng.random((int(np.ceil(fy)) + 4, int(np.ceil(fx)) + 4))
    y = np.linspace(1, 1 + fy, h)[:, None] * np.ones((1, w))
    x = np.linspace(1, 1 + fx, w)[None, :] * np.ones((h, 1))
    n = nd.map_coordinates(g, [y, x], order=3, mode="nearest")
    return np.clip((n - n.min()) / (n.max() - n.min() + 1e-6), 0, 1)


def hairs(rng, h, w, along=5, across=110):
    """The marks of the bristles: long along the stroke, fine across it. Neighbouring hairs clump."""
    n = (.36 * noise(rng, h, w, across, along) + .24 * noise(rng, h, w, across * 2.3, along * 2.2)
         + .26 * noise(rng, h, w, across * .3, along * .8) + .14 * noise(rng, h, w, across * .09, along * 1.6))
    lo, hi = np.percentile(n, [1, 99])
    return np.clip((n - lo) / (hi - lo), 0, 1)


def ribbon(rng, h, w, width, dry, along=5, across=110, ragged=.05, drift=.0, teeth=34):
    """One straight stroke, start at the left. width(s) is the half width 0..1, dry(s, u) the dryness 0..1."""
    s = np.linspace(0, 1, w)[None, :] * np.ones((h, 1))
    v = np.linspace(-1, 1, h)[:, None] * np.ones((1, w))
    v = v - drift * (noise(rng, h, w, 1, 3)[:1] - .5) * 2
    lower = v > 0
    slow = np.where(lower, noise(rng, h, w, 1, 7)[:1], noise(rng, h, w, 1, 6)[:1])
    fast = np.where(lower, noise(rng, h, w, 1, teeth)[:1], noise(rng, h, w, 1, teeth * .8)[:1])
    half = width(s) * (1 - ragged * (1.6 * slow + .7 * fast))
    u = v / np.maximum(half, 1e-3)
    hair = hairs(rng, h, w, along, across)
    d = np.clip(dry(s, u), -.2, 1.3)
    # Ink runs out where hairs lift: the edge and the end first.
    left = hair - d - .5 * smooth(.86, 1.0, np.abs(u))
    cover = smooth(-.045, .045, left) * smooth(1.01, .97, np.abs(u))
    pool = np.clip(.55 + .6 * (hair - d) - .25 * np.abs(u) + .3 * (noise(rng, h, w, 5, 16) - .5), 0, 1)
    return cover, pool


def strokes(rng):
    """Four strokes, one above the other, each 2048 by 256 with a margin."""
    W, H, k = 2048, 256, 2
    rows = []
    # 0: a heavy sweep: it lands blunt and loaded, stays wide, and is torn into long hairs at the end.
    rows.append(ribbon(rng, H * k, W * k,
        lambda s: .97 * (.62 + .38 * smooth(-.01, .12, s)) * (1 - (1 - smooth(-.004, .018, s)) ** 2 * .75),
        lambda s, u: .02 + .16 * np.abs(u) ** 5 + .36 * smooth(.28, .8, s) * (.55 + .45 * u) + .85 * smooth(.60, 1.0, s) ** 1.3 + .3 * smooth(.02, 0, s), 4, 120, .10, .03))
    # 1: a written stroke: pressed in, thinned, pressed again and lifted to a point.
    rows.append(ribbon(rng, H * k, W * k,
        lambda s: (.92 * (.5 + .5 * smooth(-.004, .03, s)) * (1 - .62 * smooth(.06, .46, s)) + .30 * smooth(.5, .74, s)) * (1 - smooth(.76, 1, s) ** 1.2),
        lambda s, u: -.02 + .16 * np.abs(u) ** 4 + .46 * smooth(.3, .58, s) * smooth(.9, .6, s) * (.7 + .5 * u) + .55 * smooth(.82, 1, s) + .3 * smooth(.012, 0, s), 6, 80, .12, .10))
    # 2: a dry scrub: almost no ink left, mostly paper between the hairs.
    rows.append(ribbon(rng, H * k, W * k,
        lambda s: .95 * (.7 + .3 * smooth(-.01, .05, s)) * (1 - .1 * s),
        lambda s, u: .34 + .22 * np.abs(u) ** 3 + .5 * smooth(.25, 1, s) - .25 * smooth(.12, 0, s) + .4 * smooth(.02, 0, s), 3.5, 130, .10))
    # 3: a thin line drawn fast, with a knot where the brush rested.
    rows.append(ribbon(rng, H * k, W * k,
        lambda s: (.30 + .15 * np.exp(-((s - .02) / .014) ** 2) + .11 * np.exp(-((s - .52) / .008) ** 2)) * smooth(-.006, .006, s) * (1 - .8 * smooth(.6, 1, s)),
        lambda s, u: -.04 + .1 * np.abs(u) ** 3 + .42 * smooth(.2, .5, s) * smooth(.522, .515, s) + .55 * smooth(.66, 1, s), 7, 60, .12, .05))
    out = np.zeros((H * 4, W, 3), np.float32)
    for i, (c, p) in enumerate(rows):
        c, p = (x.reshape(H, k, W, k).mean((1, 3)) for x in (c, p))
        fade = np.minimum(1, np.minimum(np.arange(H), np.arange(H)[::-1]) / 5.)[:, None]
        ends = np.minimum(1, np.minimum(np.arange(W), np.arange(W)[::-1]) / 4.)[None, :]
        out[i * H:(i + 1) * H, :, 0] = c * fade * ends
        out[i * H:(i + 1) * H, :, 1] = p
    return out


def blob(rng, size, cy, cx, r, wobble=.16, stretch=1., angle=0.):
    """A drop: a circle pulled along its flight, with a wet uneven edge."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    dy, dx = y - cy, x - cx
    a, b = np.cos(angle), np.sin(angle)
    p, q = (dx * a + dy * b) / stretch, -dx * b + dy * a
    # The tail is behind, the head in front.
    q = q * (1 + .5 * np.clip(-p / (r * 1.5), 0, 1) * (stretch > 1.2))
    t = np.arctan2(q, p)
    e = sum(rng.normal() / (k + 1) * np.cos(k * t + rng.random() * 6.28) for k in range(2, 9))
    return smooth(1.2, -1.2, np.hypot(p, q) - r * (1 + wobble * e))


def shape(h, w, points, close=True, width=0.):
    """A closed outline through the points (0..1 of the width, y down from the middle), or an open line that thins to its end."""
    from scipy.interpolate import splprep, splev
    q = np.array(points, float)
    if close:
        q = np.vstack([q, q[:1]])
    tck, _ = splprep(q.T, s=0, per=close, k=min(3, len(q) - 1))
    x, y = splev(np.linspace(0, 1, 260), tck)
    image = Image.new("L", (w, h)); pen = ImageDraw.Draw(image)
    x, y = np.asarray(x) * w, np.asarray(y) * w + h / 2.
    if close:
        pen.polygon(list(zip(x, y)), fill=255)
    else:
        for i in range(260):
            r = max(1.2, width * w * (1 - .8 * i / 259.))
            pen.ellipse([x[i] - r, y[i] - r, x[i] + r, y[i] + r], fill=255)
    return nd.gaussian_filter(np.asarray(image, np.float32) / 255., 1.2)


def moth(rng, h, w):
    """Seen from above: two sickle wings, two round ones behind them, a thick body and feelers."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); y = (y - h / 2.) / w; x = x / w
    c, p = np.zeros((h, w), np.float32), np.full((h, w), .2, np.float32)
    for side in (-1, 1):
        rear = shape(h, w, [(.45, .05 * side), (.35, .20 * side), (.19, .30 * side), (.07, .27 * side), (.12, .18 * side), (.22, .07 * side)])
        fore = shape(h, w, [(.58, .05 * side), (.66, .20 * side), (.79, .37 * side), (.80, .47 * side), (.62, .455 * side), (.42, .36 * side), (.40, .22 * side), (.46, .07 * side)])
        for wing, ox, oy, eye, gap in ((rear, .40, .04, (.20, .21), 0), (fore, .54, .04, (.57, .30), 1)):
            # The hairs of the brush fan out from where the wing is hinged.
            turn, far = np.arctan2(y * side - oy, x - ox), np.hypot(y * side - oy, x - ox)
            fan = nd.map_coordinates(hairs(rng, 256, 256, 3, 26), [np.clip((turn + 3.2) / 6.4, 0, 1) * 255, np.clip(far * 2, 0, 1) * 255], order=1)
            torn = wing * smooth(-.06, .06, fan - .52 * smooth(.20, .46, far))
            rim = wing - nd.gaussian_filter(wing, w * .018)
            spot = np.hypot(x - eye[0], y - eye[1] * side)
            pool = np.clip(.08 + .35 * (1 - fan) + 2.2 * np.clip(rim, 0, 1) + .9 * smooth(.050, .042, spot) - 1.2 * smooth(.024, .018, spot), 0, 1)
            if gap:
                c *= 1 - nd.gaussian_filter(nd.grey_dilation(wing, int(w * .018)), 1)
            p = np.where(torn > .02, pool, p); c = np.maximum(c, torn)
    body = shape(h, w, [(.24, 0), (.36, -.040), (.52, -.052), (.64, -.045), (.71, 0), (.64, .045), (.52, .052), (.36, .040)])
    line = np.maximum(shape(h, w, [(.69, -.015), (.80, -.05), (.93, -.15)], False, .012), shape(h, w, [(.69, .015), (.80, .05), (.93, .15)], False, .012))
    c *= 1 - nd.gaussian_filter(nd.grey_dilation(body, int(w * .022)), 1)
    dark = np.maximum(body, line)
    return np.maximum(c, dark), np.where(dark > .05, 1, p)


def rat(rng, h, w, step):
    """One running rat: hunched back, long head, ear, legs at full stretch or gathered under it, and a whip of a tail."""
    body = shape(h, w, [(.36, .02), (.40, -.07), (.52, -.125), (.66, -.095), (.76, -.075), (.86, -.030), (.955, .025), (.93, .048), (.80, .052), (.68, .062), (.52, .075), (.40, .070)])
    parts = [body, shape(h, w, [(.735, -.07), (.715, -.135), (.765, -.150), (.795, -.075)]), shape(h, w, [(.39, .01), (.28, .055), (.16, .02), (.03, -.09)], False, .017)]
    legs = [[(.44, .04), (.35, .10), (.25, .125)], [(.50, .05), (.42, .12), (.33, .165)], [(.70, .04), (.80, .10), (.90, .115)], [(.66, .05), (.74, .125), (.83, .165)]] if step == 0 else \
           [[(.44, .04), (.47, .12), (.57, .150)], [(.50, .05), (.45, .13), (.51, .180)], [(.70, .04), (.67, .11), (.58, .130)], [(.66, .05), (.72, .12), (.67, .180)]]
    parts += [shape(h, w, leg, False, .021) for leg in legs]
    c = np.max(parts, 0)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); y = (y - h / 2.) / w; x = x / w
    hair = hairs(rng, h, w, 5, 26)
    # Light runs along the back, broken by dry hairs; the eye is one bright point.
    back = smooth(.075, .02, np.abs(y + .070 - .5 * np.abs(x - .56) ** 1.6)) * smooth(.36, .5, x) * smooth(.86, .7, x) * smooth(.35, .6, hair)
    eye = smooth(.014, .009, np.hypot(x - .845, y + .012))
    return c * (1 - .9 * smooth(.16, .0, hair) * smooth(.5, .3, x)), np.clip(1 - .75 * back - eye, 0, 1)


def splats(rng):
    """Four sheets of 512: a burst thrown to the right, scattered drops, a moth and two rats, eight dabs."""
    N, k = 512, 2
    S = N * k
    out = np.zeros((N * 2, N * 2, 3), np.float32)

    def put(cell, c, p=None):
        c = c.reshape(N, k, N, k).mean((1, 3))
        y, x = cell // 2 * N, cell % 2 * N
        m = np.minimum(np.arange(N), np.arange(N)[::-1]) / 6.
        c = c * np.minimum(1, m)[:, None] * np.minimum(1, m)[None, :]
        out[y:y + N, x:x + N, 0] = c
        pool = .45 + .5 * nd.gaussian_filter(c, 7) if p is None else p.reshape(N, k, N, k).mean((1, 3))
        out[y:y + N, x:x + N, 1] = np.clip(pool + .22 * (noise(rng, N, N, 9, 9) - .5), 0, 1)

    # Burst: ink flung to the right. Tongues with heavy heads that broke off, never a clean ray.
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    ox, oy = S * .10, S * .5
    warp = 26 * (noise(rng, S, S, 7, 7) - .5) + 10 * (noise(rng, S, S, 26, 26) - .5)
    c = np.zeros((S, S), np.float32)
    for i in range(19):
        a = np.clip(rng.normal(0, .34), -.95, .95); reach = S * (.14 + .56 * rng.random() ** 1.5) * np.exp(-a * a * 1.1); w = S * (.004 + .015 * rng.random() ** 2)
        bend = rng.normal(0, .16); n = 130; pulse = rng.random() * 6
        for j in range(n):
            t = j / (n - 1.); far = reach * t; th = a + bend * t
            r = w * (2.6 * (1 - t) ** 2.2 + .26 + .80 * smooth(.84, .97, t)) * (1 + .18 * np.sin(t * 17 + pulse))
            c = np.maximum(c, smooth(1.4, -1.4, np.hypot(x + warp * .5 - ox - np.cos(th) * far, y + warp - oy - np.sin(th) * far) - r))
        for _ in range(rng.integers(1, 4)):
            far = reach * rng.uniform(1.06, 1.5); th = a + bend * far / reach + rng.normal(0, .03)
            c = np.maximum(c, blob(rng, S, oy + np.sin(th) * far, ox + np.cos(th) * far, w * rng.uniform(.35, 1.1), .16, rng.uniform(1.2, 2.6), th))
    for _ in range(80):
        a = np.clip(rng.normal(0, .42), -1.2, 1.2); far = S * rng.uniform(.18, .84)
        c = np.maximum(c, blob(rng, S, oy + np.sin(a) * far, ox + np.cos(a) * far, 1.2 + 5 * rng.random() ** 3, .12, rng.uniform(1, 2.4), a))
    put(0, c)

    # Scattered drops, few large and many small.
    c = np.zeros((S, S), np.float32)
    for i in range(120):
        r = (2.2 + 24 * rng.random() ** 7) if i > 5 else rng.uniform(16, 34)
        a = rng.random() * 6.28; far = S * .43 * rng.random() ** .6
        c = np.maximum(c, blob(rng, S, S / 2 + np.sin(a) * far, S / 2 + np.cos(a) * far, r, .16, 1 + rng.random() * .5, rng.random() * 3))
    put(1, c)

    # The swarm: a moth (256 by 256) and two rats at a run (256 by 128 each), all heading to the right.
    c, p = np.zeros((S, S), np.float32), np.zeros((S, S), np.float32)
    for drawn, yy, xx, h, w in ((moth, 0, 0, 256, 256), (lambda r, h, w: rat(r, h, w, 0), 0, 256, 128, 256), (lambda r, h, w: rat(r, h, w, 1), 128, 256, 128, 256)):
        a, b = drawn(np.random.default_rng(411), h * k, w * k)
        c[yy * k:(yy + h) * k, xx * k:(xx + w) * k], p[yy * k:(yy + h) * k, xx * k:(xx + w) * k] = a, b
    put(2, c, p)

    # Dabs, eight of them, 256 by 128: the brush set down and lifted once. Leaves, splinters, embers.
    c, p = np.zeros((S, S), np.float32), np.zeros((S, S), np.float32)
    for i in range(8):
        h, w = 128 * k, 256 * k
        peak = rng.uniform(.2, .42)
        a, b = ribbon(rng, h, w, lambda s: rng_width(s, peak), lambda s, u: .0 + .2 * np.abs(u) ** 4 + .5 * smooth(.5, 1, s) * (.6 + .5 * u), 2.2, 30, .16, .22, 9)
        m = smooth(0, .05, np.linspace(0, 1, w)) * smooth(1, .97, np.linspace(0, 1, w))
        yy, xx = i // 2 * h, i % 2 * w
        c[yy:yy + h, xx:xx + w], p[yy:yy + h, xx:xx + w] = a * m, b
    put(3, c, p)
    return out


def rng_width(s, peak):
    return .72 * smooth(.02, peak, s) ** .8 * (1 - smooth(peak, .99, s)) ** .9 + 1e-3


# The names in brush capitals. Each letter is a few strokes: points through which the brush passes (x right, y down, both
# 0..1 of the letter), the pressure at each, and whether the brush lands loaded (1) or already drying (0).
LETTERS = {
    "E": (.62, [([(.12, .06), (.09, .50), (.13, .97)], [1.0, .8, 1.05], 1), ([(.02, .10), (.34, .06), (.64, .00)], [.75, .55, .9], 1),
                ([(.12, .50), (.34, .47), (.52, .43)], [.6, .5, .7], 0), ([(.06, .96), (.36, .97), (.74, .88)], [.8, .7, .35], 1)]),
    "L": (.60, [([(.16, .00), (.12, .45), (.10, .90)], [.95, .8, 1.0], 1), ([(.04, .94), (.36, .98), (.80, .86)], [1.0, .8, .25], 1)]),
    "D": (.74, [([(.14, .06), (.11, .50), (.14, .98)], [.95, .8, 1.0], 1),
                ([(.00, .10), (.36, .00), (.72, .26), (.70, .66), (.42, .96), (.06, .98)], [.55, .8, 1.15, 1.1, .75, .4], 1)]),
    "R": (.74, [([(.14, .06), (.12, .50), (.10, 1.04)], [.95, .8, .8], 1),
                ([(.00, .10), (.34, .00), (.62, .16), (.52, .42), (.16, .54)], [.5, .8, 1.05, .8, .4], 1),
                ([(.26, .50), (.48, .72), (.86, 1.06)], [.6, .95, .3], 0)]),
    "A": (.78, [([(.46, -.04), (.30, .44), (.00, 1.04)], [.7, .8, .3], 1), ([(.42, .00), (.58, .46), (.78, .99)], [.9, 1.05, 1.15], 1),
                ([(.14, .66), (.36, .62), (.66, .60)], [.4, .5, .6], 0)]),
    "V": (.76, [([(.00, .04), (.18, .50), (.36, .98)], [1.15, 1.0, .8], 1), ([(.78, -.06), (.58, .44), (.36, 1.02)], [.35, .75, .85], 1)]),
    "M": (1.0, [([(.14, .06), (.10, .55), (.02, 1.02)], [.85, .8, .4], 1), ([(.14, .04), (.32, .42), (.48, .78)], [.9, .95, .7], 1),
                ([(.86, -.02), (.66, .40), (.46, .80)], [.4, .7, .7], 0), ([(.84, .00), (.88, .52), (.97, 1.0)], [.95, 1.0, 1.15], 1)]),
    "O": (.86, [([(.56, .02), (.22, .10), (.04, .48), (.18, .90), (.52, .96), (.82, .62), (.74, .20), (.40, .03)],
                 [.6, 1.0, 1.2, 1.1, .95, .9, .7, .3], 1)]),
    "S": (.62, [([(.64, .10), (.38, -.01), (.08, .16), (.20, .42), (.52, .58), (.58, .84), (.30, 1.01), (-.02, .88)],
                 [.6, .85, 1.0, .95, 1.1, 1.05, .8, .35], 1)]),
    "T": (.74, [([(-.02, .14), (.34, .06), (.82, .00)], [1.0, .7, .95], 1), ([(.42, .06), (.40, .52), (.34, 1.06)], [.9, .85, .35], 1)]),
    "N": (.82, [([(.12, .08), (.10, .54), (.03, 1.02)], [.85, .8, .4], 1), ([(.10, .04), (.38, .48), (.72, .98)], [.95, 1.05, .9], 1),
                ([(.80, -.04), (.76, .44), (.73, .98)], [.5, .75, .85], 0)]),
    "I": (.26, [([(.14, .00), (.12, .50), (.08, 1.02)], [1.05, .85, .8], 1)]),
}


def spline(points, n):
    p = np.array(points, float)
    d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]
    from scipy.interpolate import make_interp_spline
    f = make_interp_spline(d, p, k=min(2, len(p) - 1) if len(p) < 4 else 3)
    t = np.linspace(0, d[-1], n)
    q = f(t)
    return q, d / d[-1]


def write(rng, sheet, pool, order, points, press, wet, ox, oy, size, first, last, nib):
    """One stroke of a letter, laid down hair by hair along its curve."""
    q, knots = spline(points, 1400)
    q = q * size + [ox, oy]
    g = np.gradient(q, axis=0)
    g /= np.hypot(*g.T)[:, None] + 1e-6
    s = np.linspace(0, 1, len(q))
    hw = nib * np.interp(s, knots, press) ** 2.3 * (.55 + .45 * smooth(0, .07, s)) * (.40 + .60 * smooth(1.0, .86, s))
    m = 420
    dryness = (.0 if wet else .14)
    length = np.hypot(*np.diff(q, axis=0).T).sum()
    cover, thick = ribbon(rng, m, len(q), lambda s_: np.ones_like(s_) * .97,
        lambda s_, u: dryness + .12 * np.abs(u) ** 5 + .34 * smooth(.45, .9, s_) * (.6 + .4 * u) + .42 * smooth(.88, 1, s_) ** 2, 1.0 + length / size * 1.3, 30, .07, 0, 2 + 5 * length / size)
    # A brush is held at a slant: the hairs lie across the stroke and lean to the lower right.
    nx, ny = -g[:, 1], g[:, 0]
    v = np.linspace(-1, 1, m)[:, None]
    lean = .45
    X = q[:, 0] + v * hw * nx - lean * hw * v * g[:, 0]
    Y = q[:, 1] + v * hw * ny - lean * hw * v * g[:, 1]
    H, W = sheet.shape
    ix, iy = np.clip(X.round().astype(int), 0, W - 1), np.clip(Y.round().astype(int), 0, H - 1)
    flat = (iy * W + ix).ravel()
    now = np.zeros(H * W, np.float32); np.maximum.at(now, flat, cover.ravel())
    p = np.zeros(H * W, np.float32); np.maximum.at(p, flat, (cover * thick).ravel())
    o = np.zeros(H * W, np.float32); np.maximum.at(o, flat, (np.ones_like(cover) * (first + (last - first) * s)).ravel())
    now, p, o = (nd.grey_closing(a.reshape(H, W), 3) for a in (now, p, o))
    # Where strokes cross the ink is thicker, and the later one lies on top.
    pool[:] = np.where(now > .3, np.clip(p + .25 * sheet, 0, 1), pool)
    order[:] = np.where((sheet < .4) & (now > .02), o, order)
    sheet[:] = np.maximum(sheet, now)


NAMES = ["ELDRA", "VARR", "MOSS", "TORVEN", "SOLVI"]


def names(rng):
    """The five names, one above the other in 1024 by 204. Blue is when each part is written, 0..1 along the name."""
    W, H, k = 1024, 204, 3
    out = np.zeros((W, W, 3), np.float32)
    for row, name in enumerate(NAMES):
        gap = .19
        wide = sum(LETTERS[c][0] for c in name) + gap * (len(name) - 1)
        size = min(H * k * .70, W * k * .93 / wide)
        x, base = (W * k - wide * size) / 2, (H * k - size) / 2
        sheet, pool, order = (np.zeros((H * k, W * k), np.float32) for _ in range(3))
        count = sum(len(LETTERS[c][1]) for c in name); done = 0
        for j, c in enumerate(name):
            adv, parts = LETTERS[c]
            rise = rng.normal(0, .03) * size; grow = 1 + rng.normal(0, .025)
            for points, press, wet in parts:
                wob = [(a + rng.normal(0, .008), b + rng.normal(0, .008)) for a, b in points]
                write(rng, sheet, pool, order, wob, press, wet, x, base + rise, size * grow, done / count, (done + 1.) / count, size * .142)
                done += 1
            x += (adv + gap) * size
        c = sheet.reshape(H, k, W, k).mean((1, 3))
        out[row * H:(row + 1) * H, :, 0] = c
        out[row * H:(row + 1) * H, :, 1] = pool.reshape(H, k, W, k).mean((1, 3))
        o = order.reshape(H, k, W, k).max((1, 3))
        out[row * H:(row + 1) * H, :, 2] = nd.grey_dilation(o, 5) * .98
    return out


def save(folder, name, a):
    path = os.path.join(folder, name + ".png")
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(path, optimize=True)
    print(name, a.shape[1], "x", a.shape[0], os.path.getsize(path) // 1024, "KB")


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 else OUT
    os.makedirs(folder, exist_ok=True)
    # One sheet: the strokes in the upper half, below them the splashes on the left and the names on the right.
    sheet = np.zeros((2048, 2048, 3), np.float32)
    sheet[:1024] = strokes(np.random.default_rng(1222))
    sheet[1024:, :1024] = splats(np.random.default_rng(707))
    sheet[1024:, 1024:] = names(np.random.default_rng(31))
    save(folder, "Ink", sheet)


if __name__ == "__main__":
    main()
