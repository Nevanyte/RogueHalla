"""Parts of real houses: split shingles on a slope, walls of stones laid without mortar, clay between posts."""
import numpy as np

from colours import INK
from shape import col, ramp, unit


def shingles(p, a, b, c, d, rows, boards, tone, seed=0, gone=(), thick=.030):
    """A slope of split boards. a, b: left and right end of the eave; c, d: right and left end of the ridge. gone: (row, board) that are missing."""
    a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d))
    up = unit(np.cross(b - a, d - a))
    up = up * np.sign(up[1])
    r = np.random.RandomState(p.seed * 7 + seed)
    down = unit((a + b - c - d) / 2)
    light = float(p.light(up))

    def at(s, t, out):
        top, foot = d + (c - d) * s, a + (b - a) * s
        return top + (foot - top) * t + up * out
    wide = np.linalg.norm(b - a)
    p.add([at(0, 0, -.004), at(1, 0, -.004), at(1, 1, -.004), at(0, 1, -.004)], up, ramp(tone, np.array([.03]))[0], [(0, 1, 2), (0, 2, 3)])          # the dark under them
    for i in range(rows):
        t0, t1 = i / rows, (i + 1) / rows + .035
        n = max(2, int(round(boards * np.linalg.norm(at(1, t1, 0) - at(0, t1, 0)) / wide)))
        s = (np.arange(n + 1) + .5 * (i % 2) * (np.arange(n + 1) % n > 0)) / n
        s[1:-1] = np.minimum(s[1:-1] + r.uniform(-.16, .16, n - 1) / n, 1 - .2 / n)
        for j in range(n):
            q = [at(s[j], t0, .002), at(s[j + 1], t0, .002)]
            if (i, j) in gone:
                p.add([*q, at(s[j + 1], t1 - .03, .003), at(s[j], t1 - .03, .003)], up, INK[p.region], [(0, 1, 2), (0, 2, 3)])
                continue
            e, g = t1 + r.uniform(-.022, .010), .05 / n
            lo = [at(s[j + 1] - g, e, thick), at(s[j] + g, e + r.uniform(-.008, .008), thick)]
            lev = .34 + .46 * light + r.uniform(-.13, .10)
            p.add([*q, *lo], up, ramp(tone, np.array([lev - .12, lev - .12, lev + .08, lev + .08])), [(0, 1, 2), (0, 2, 3)])
            p.add([lo[1], lo[0], lo[0] - up * thick, lo[1] - up * thick], down, ramp(tone, np.array([lev - .20, lev - .20, .02, .02])), [(0, 1, 2), (0, 2, 3)])


def parts(span, free, y0, y1):
    """What is left of a span (x0, x1) between two heights once the openings are taken out."""
    out = [span]
    for a, b, lo, hi in free or ():
        if lo < y1 - .01 and hi > y0 + .01:
            out = [q for l, m in out for q in ((l, min(m, a)), (max(l, b), m)) if q[1] - q[0] > .04]
    return out


def laid(p, at, wide, courses, tone, seed=0, free=None, size=(.17, .34), out=.030, gap=.010, level=.46, moss=None):
    """A wall face of stones laid without mortar. at(x, y, out): the point of the wall. wide: (left, right) or a function of the height.
    courses: heights from the foot up. free: openings (x0, x1, y0, y1); stones end at their edges. moss(x, y): how much another tone (the last argument of it) covers."""
    r = np.random.RandomState(p.seed * 13 + seed)
    ink = col(INK[p.region])
    y = 0.
    for h in courses:
        spans = parts(wide(y + h / 2) if callable(wide) else wide, free, y, y + h)
        pairs = []
        for x0, x1 in spans:
            cuts = [x0]
            while cuts[-1] < x1 - .001:
                w = r.uniform(*size) * (.8 if len(cuts) == 1 and r.rand() < .5 else 1)
                cuts.append(x1 if x1 - cuts[-1] - w < size[0] * .6 else cuts[-1] + w)
            pairs += zip(cuts, cuts[1:])
            p.add([at(x0 + .03, y, -.002), at(x1 - .03, y, -.002), at(x1 - .03, y + h, -.002), at(x0 + .03, y + h, -.002)], at(0, 0, 1) - at(0, 0, 0), ink, [(0, 1, 2), (0, 2, 3)])          # the dark between them
        for l, m in pairs:
            w, g = m - l, gap
            c = min(w, h) * r.uniform(.20, .34, 2)
            L, R, B, T = l + g, m - g, y + g, y + h - g
            q = np.array([(L + c[0], B), (R, B), (R, T - c[1]), (R - c[1], T), (L, T), (L, B + c[0])] if r.rand() < .5 else [(L, B), (R - c[0], B), (R, B + c[0]), (R, T), (L + c[1], T), (L, T - c[1])])
            q = q + r.uniform(-.006, .006, q.shape)
            mid = q.mean(0)
            d = out * r.uniform(.55, 1.25)
            face = np.array([at(*(mid + (k - mid) * .86), d) for k in q])
            rim = np.array([at(*k, .0) for k in q])
            n = unit(np.cross(face[2] - face[0], face[4] - face[0]))
            n = n * np.sign(n @ (at(*mid, 1.) - at(*mid, 0.)))
            lev = level + .40 * p.light(n) + r.uniform(-.13, .13)
            upper = (q[:, 1] - y) / h
            k = tone if moss is None or r.rand() > moss(*mid)[0] else moss(*mid)[1]
            p.add(face, n, ramp(k, lev - .05 + .12 * upper), [(0, j, j + 1) for j in range(1, 5)])
            side = unit(q - mid)
            ex = unit(at(1., 0., 0.) - at(0., 0., 0.))
            ey = unit(at(0., 1., 0.) - at(0., 0., 0.))
            N = unit(side[:, :1] * ex + side[:, 1:] * ey + n * .5)
            edge = np.clip(level + .06 + .44 * np.array([p.light(i) for i in N]), .02, 1)
            p.add(np.vstack([face, rim]), np.vstack([N, N]), np.vstack([ramp(k, edge), ramp(k, edge * .25)]), [f for j in range(6) for e in [(j + 1) % 6] for f in ((j, j + 6, e + 6), (j, e + 6, e))])
        y += h


def panel(p, x0, x1, y0, y1, z, tone, seed=0, broken=None):
    """Clay between two posts. broken: an outline (0..1, 0..1) where it has fallen and the sticks inside show."""
    r = np.random.RandomState(p.seed * 11 + seed)
    q = lambda u, v, out=0.: np.array([x0 + (x1 - x0) * u, y0 + (y1 - y0) * v, z + out])
    n, m = 2, 2
    V = np.array([q(i / n, j / m, r.uniform(-.006, .006)) for j in range(m + 1) for i in range(n + 1)])
    lev = .30 + .30 * p.light(np.array([0, 0, 1.])) + .26 * (V[:, 1] - y0) / (y1 - y0) + r.uniform(-.05, .05, len(V))
    p.add(V, (0, .1, 1), ramp(tone, lev), [f for j in range(m) for i in range(n) for k in [j * (n + 1) + i] for f in ((k, k + 1, k + n + 2), (k, k + n + 2, k + n + 1))])
    if broken is not None:
        B = np.array([q(u, v, .009) for u, v in broken])
        p.shape(B, INK[p.region], normal=(0, 0, 1), edge=ramp(tone, np.array([.12]))[0])
        lo, hi = B.min(0), B.max(0)
        for k in range(3):          # the sticks
            y = lo[1] + (hi[1] - lo[1]) * (k + .7) / 3.4
            p.stroke(np.array([(lo[0] + .02, y, z + .016), ((lo[0] + hi[0]) / 2, y + .008, z + .018), (hi[0] - .02, y - .004, z + .016)]), (0, .3, 1), .022, col(ramp(tone, np.array([.46]))[0]), .003, .6)


def reed(p, at, up, down, s0, s1, courses, tone, seed=0, stalks=48, thick=.10):
    """A slope of cut reed. at(s, t, out): s along the ridge, t from ridge (0) to eave (1). Fine stripes, one tone drifting into the next; each course ends in a cut edge."""
    r = np.random.RandomState(p.seed * 17 + seed)
    light = float(p.light(up))
    n = len(courses) - 1
    p.add([at(s0, courses[0], thick - .035), at(s1, courses[0], thick - .035), at(s1, courses[-1] - .02, thick - .035), at(s0, courses[-1] - .02, thick - .035)], up, ramp(tone, np.array([.08]))[0], [(0, 1, 2), (0, 2, 3)])
    x = np.linspace(s0, s1, stalks + 1)
    x[1:-1] += r.uniform(-.25, .25, stalks - 1) * (s1 - s0) / stalks
    broad = np.sin(x * 2.3 + seed) * .06 + np.sin(x * 5.1 + 2 * seed) * .03
    for i in range(n):
        t0, t1 = courses[i], courses[i + 1]
        end = t1 + r.uniform(-.006, .006, stalks + 1)
        o0, o1 = thick - (.020 if i else 0.), thick
        fine = r.uniform(-.065, .065, stalks)
        top, foot = np.array([at(k, t0, o0) for k in x]), np.array([at(k, e, o1) for k, e in zip(x, end)])
        j = np.arange(stalks)
        V = np.stack([top[j], top[j + 1], foot[j + 1], foot[j]], 1).reshape(-1, 3)
        lev = .37 + .42 * light + np.repeat(fine, 4) + broad[np.stack([j, j + 1, j + 1, j], 1).ravel()] + np.tile([-.03, -.03, .07, .07], stalks)
        p.add(V, up, ramp(tone, lev), [q for k in 4 * j for q in ((k, k + 1, k + 2), (k, k + 2, k + 3))])
        m = np.arange(0, stalks + 1, 2)          # the cut ends
        deep = .022 if i < n - 1 else thick + .02
        q = len(m)
        p.add(np.vstack([foot[m], foot[m] - up * deep]), down, ramp(tone, np.r_[np.full(q, .46) + r.uniform(-.06, .06, q), np.full(q, .04)]), [f for k in range(q - 1) for f in ((k, k + 1, k + q + 1), (k, k + q + 1, k + q))])
