"""Straight, quiet building parts: cut stone, pointed arches, buttresses, slate planes, spires, and the ink lines on them.

Few large planes in soft paint. Edges that catch the sky get a thin pale line, edges in the shade a dark brush line of
changing width. Nothing here depends on where the sun stands, so a building can be turned.
"""
import numpy as np

from clay import BRUSH, GRAIN, WASH, X, Y, Z, bend, ease, noise, ramp, rgb, rot, unit

UP = 2.2                                                    # from here on everything belongs to the roof


def basis(n):
    n = unit(np.asarray(n, float))
    return np.column_stack((np.cross(Y, n), Y, n))


def strip(m, A, B, n, ca, cb, mat=WASH, glow=0., crease=30, uv=None):
    """A band between two lines of points. n: the side it faces."""
    A, B = np.asarray(A, float), np.asarray(B, float)
    k = len(A)
    v = np.vstack((A, B))
    f = np.array([t for i in range(k - 1) for t in ((i, i + 1, k + i + 1), (i, k + i + 1, k + i))])
    t = v[f]
    d = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    n = np.asarray(n, float)
    s = (d * (n if n.ndim == 1 else np.repeat(n, 2, 0))).sum(1)
    f[s < 0] = f[s < 0][:, ::-1]
    f = f[np.linalg.norm(d, axis=1) > 1e-7]
    col = lambda c: np.broadcast_to(rgb(c)[0] if isinstance(c, str) else c, (k, 3))
    m.add(v, f, np.vstack((col(ca), col(cb))), mat, uv, crease, glow)


def ink(m, pts, n, w, col, lift=.03, k=None, cell=None):
    """A brush line. w: its widths along the way."""
    pts = np.asarray(pts, float)
    L = np.linalg.norm(np.diff(pts, axis=0), axis=1).sum()
    m.stroke(pts, n, w, col, cell, lift, k or max(3, min(9, int(L / .8) + 2)))


def arch(a, h, k=1.15, n=6, f=0.):
    """A pointed arch round (0, 0): half width a, h down to the sill. f makes it larger by a frame."""
    R = 2 * a * k
    e = np.arccos((R - a) / (R + f))
    t = np.linspace(0, e, n)
    x, y = (a - R) + (R + f) * np.cos(t), (R + f) * np.sin(t)
    r = np.vstack(([(a + f, -h)], np.column_stack((x, y))))
    return np.vstack((r * [-1, 1], r[::-1][1:]))


def arch_y(x, a, k=1.15):
    """Height of the arch over its springing at x."""
    R = 2 * a * k
    return np.sqrt(np.maximum(0, R * R - (np.abs(x) + R - a) ** 2))


def lancet(m, c, n, a, h, stone, light, k=1.25, frame=.11, deep=.12, bar=True, glow=.8, cut=5):
    """A narrow pointed window: dim light, a clean stone frame, one bar."""
    P, Q = arch(a, h, k, cut), arch(a, h, k, cut, frame)
    Q[[0, -1], 1] -= frame
    to = lambda p, z: np.column_stack((p, np.full(len(p), z)))
    with m.at(c, basis(n)):
        mid = np.array([[0, -h * .25, .015]])
        v = np.vstack((mid, to(P, .015)))
        f = [(0, i + 1, i) for i in range(1, len(P))] + [(0, 1, len(P))]
        t = v[np.array(f)]
        f = np.array(f)
        f = f if np.cross(t[0, 1] - t[0, 0], t[0, 2] - t[0, 0])[2] > 0 else f[:, ::-1]
        lum = .35 + .45 * (1 - (v[:, 1] + h) / (np.ptp(v[:, 1]) + .01))
        lum[0] = 1.
        m.add(v, f, ramp(light, lum), WASH, glow=glow)
        out = np.column_stack((np.gradient(P[:, 1]), -np.gradient(P[:, 0]), 0 * P[:, 0]))[:-1]
        strip(m, to(P, .015), to(P, deep), out * 1., ramp(stone, .02), ramp(stone, .22))
        hi = (Q[:, 1] - Q[:, 1].min()) / np.ptp(Q[:, 1])
        strip(m, to(P, deep), to(Q, deep), Z, ramp(stone, .48 + .22 * hi), ramp(stone, .56 + .26 * hi))
        strip(m, to(Q, deep), to(Q, 0), -out, ramp(stone, .62 + .2 * hi), ramp(stone, .25))
        box(m, (-a - 1.4 * frame, -h - frame, 0), (a + 1.4 * frame, -h, deep * 1.55), stone, .12)
        if bar:
            m.beam((0, -h, .04), (0, P[:, 1].max() * .96, .04), .045, .05, stone, .0, 2, tone=-.15)


def box(m, lo, hi, col, tone=0., skip='d'):
    """A sharp block, darker at its foot."""
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    a, b = ramp(col, .30 + tone), ramp(col, .54 + tone)
    for n, p, q in ((Z, (x0, z1), (x1, z1)), (-Z, (x0, z0), (x1, z0)), (X, (x1, z0), (x1, z1)), (-X, (x0, z0), (x0, z1))):
        strip(m, [(p[0], y0, p[1]), (q[0], y0, q[1])], [(p[0], y1, p[1]), (q[0], y1, q[1])], n, a, b)
    strip(m, [(x0, y1, z0), (x1, y1, z0)], [(x0, y1, z1), (x1, y1, z1)], Y, ramp(col, .74 + tone), ramp(col, .70 + tone))
    if 'd' not in skip:
        strip(m, [(x0, y0, z0), (x1, y0, z0)], [(x0, y0, z1), (x1, y0, z1)], -Y, a * .5, a * .5)


def courses(m, n, at, x0, x1, y0, y1, inside, col, tone, height=.36, length=.80, lift=.014, seed=2, joint=.012, missing=.012):
    """Cut stones in level rows on an upright wall, each a little different in tone. inside(x, y): is there wall?"""
    r = np.random.RandomState(seed)
    rows = max(1, int(round((y1 - y0) / height)))
    v, c = [], []
    for j in range(rows):
        a, b = y0 + (y1 - y0) * j / rows, y0 + (y1 - y0) * (j + 1) / rows
        x = x0 - r.uniform(0, length)
        while x < x1:
            w = length * r.uniform(.62, 1.3)
            p, q = max(x, x0), min(x + w, x1)
            x += w
            for _ in range(3):                              # cut to fit under slopes and beside arches
                g = np.array([(p, a), (q, a), (q, b), (p, b), ((p + q) / 2, a), ((p + q) / 2, b)])
                ok = inside(g[:, 0], g[:, 1])
                if ok.all() or not ok.any():
                    break
                mid = (p + q) / 2
                l, h = inside(np.array([p, p]), np.array([a, b])).all(), inside(np.array([q, q]), np.array([a, b])).all()
                if l:
                    q = mid
                elif h:
                    p = mid
                else:
                    break
            if not ok.all() or q - p < .10:
                continue
            t = tone((p + q) / 2, (a + b) / 2) + r.normal() * .055
            z = lift
            if r.rand() < missing:
                t, z = t - .30, .004
            v.append([(p + joint, a + joint, z), (q - joint, a + joint, z), (q - joint, b - joint, z), (p + joint, b - joint, z)])
            c.append(ramp(col, np.array([-.04, -.02, .05, .03]) + t))
    if v:
        k = np.arange(len(v))[:, None] * 4
        with m.at(at, basis(n)):
            m.add(np.array(v).reshape(-1, 3), (k + np.array([[0, 1, 2, 0, 2, 3]])).reshape(-1, 3), np.array(c).reshape(-1, 3), WASH, crease=20)


def wedges(m, c, n, a, col, k=1.15, f=.0, w=.20, z=.05, count=7, legs=0., tone=0., hood=True):
    """An arch of wedge stones round an opening, with a plain moulding over it that keeps the rain off."""
    A, B = arch(a, legs, k, count + 1, f), arch(a, legs, k, count + 1, f + w)
    if not legs:
        A, B = A[1:-1], B[1:-1]
    to = lambda p, d: np.column_stack((p, np.full(len(p), d)))
    with m.at(c, basis(n)):
        out = np.column_stack((np.gradient(B[:, 1]) * -1, np.gradient(B[:, 0]), 0 * B[:, 0]))
        for i in range(len(A) - 1):
            e = .012 / max(.05, np.linalg.norm(B[i + 1] - B[i]))
            q = np.array([A[i] + (A[i + 1] - A[i]) * e, A[i + 1] - (A[i + 1] - A[i]) * e, B[i + 1] - (B[i + 1] - B[i]) * e, B[i] + (B[i + 1] - B[i]) * e])
            t = tone + m.u(.07) + .10 * (q[:, 1].mean() / (a * 2))
            f2 = np.array([(0, 1, 2), (0, 2, 3)])
            v = to(q, z)
            f2 = f2 if np.cross(v[1] - v[0], v[2] - v[0])[2] > 0 else f2[:, ::-1]
            m.add(v, f2, ramp(col, np.array([.36, .36, .52, .52]) + t), WASH, crease=20)
        strip(m, to(A, z), to(A, -.10), -out[:-1], ramp(col, .22 + tone), ramp(col, .04))
        if hood:
            C = arch(a, 0., k, count + 1, f + w + .075)[1:-1]
            D = arch(a, 0., k, count + 1, f + w)[1:-1]
            o = np.column_stack((-np.gradient(C[:, 1]), np.gradient(C[:, 0]), 0 * C[:, 0]))[:-1]
            strip(m, to(D, z + .07), to(C, z + .07), Z, ramp(col, .56 + tone), ramp(col, .70 + tone))
            strip(m, to(C, z + .07), to(C, 0.), o, ramp(col, .86 + tone), ramp(col, .62 + tone))
            strip(m, to(D, z + .07), to(D, z), -o, ramp(col, .10), ramp(col, .06))
        else:
            strip(m, to(B, z), to(B, 0.), out[:-1], ramp(col, .70 + tone), ramp(col, .40))


def brush(m, at, n, d, length, w, col, lift=.03, bend_=.0, cell=None, start=.30):
    """One heavy stroke of ink: a dark core that runs out dry. at: where it starts, d: which way it goes."""
    at, n = np.asarray(at, float), unit(np.asarray(n, float))
    d = unit(np.asarray(d, float) - n * (np.asarray(d, float) @ n))
    s = np.cross(n, d)
    t = np.linspace(0, 1, 5)
    q = at + np.outer(t * length, d) + np.outer(bend_ * np.sin(t * np.pi), s)
    m.stroke(q, n, np.array([1., .96, .74, .46, .20]) * w, col, cell, lift, 5, start=start)


def pier(m, c, n, w, y0, stages, col, tone=0., cap=True):
    """A buttress. stages: (height it goes to, how far it stands out); each step is a sloping stone."""
    pro = [(stages[0][1], y0)]
    for i, (y, d) in enumerate(stages):
        nxt = stages[i + 1][1] if i + 1 < len(stages) else 0.
        pro += [(d, y), (nxt, y + (d - nxt) * 1.25)]
    pro = np.array(pro)
    with m.at(c, basis(n)):
        for i in range(len(pro) - 1):
            (d0, a), (d1, b) = pro[i], pro[i + 1]
            slope = i % 2 == 1
            if b - a < 1e-6:
                continue
            q0, q1 = [(-w / 2, a, d0), (w / 2, a, d0)], [(-w / 2, b, d1), (w / 2, b, d1)]
            nn = np.array([0, d0 - d1 + .001, b - a])
            t0, t1 = (.72, .86) if slope else (.34 + tone, .56 + tone)
            strip(m, q0, q1, nn, ramp(col, t0), ramp(col, t1), crease=20)
            for s in (-1, 1):
                strip(m, [(s * w / 2, a, 0), (s * w / 2, a, d0)], [(s * w / 2, b, 0), (s * w / 2, b, d1)], X * s, ramp(col, .26 + tone), ramp(col, .46 + tone), crease=20)
            if slope:                                       # a lip under every sloping stone
                m.chunk((0, a - .03, d0 / 2 + .02), (w + .07, .07, d0 + .06), col, .015, .003, tone=.16)


def bud(m, c, s, col):
    """The closed bud on top of everything pointed."""
    m.lathe(c, [(s * .30, 0), (s * .62, s * .35), (s * .30, s * .75), (s * .85, s * 1.25), (s * .62, s * 1.8), (.004, s * 3.1)], col, 6, crease=40)


def spire(m, c, r, h, col, line, edge, n=8, flare=.16, turn=None, top=None, base=None):
    """A slender pyramid with a small kick at its foot. Dark lines run down its edges."""
    c = np.asarray(c, float)
    a = (np.arange(n) + .5) * 2 * np.pi / n if turn is None else np.arange(n) * 2 * np.pi / n + turn
    rows = [(r * (1 + flare), 0.), (r * .97, h * .07), (r * .52, h * .48), (r * .02 + .015, h)]
    ring = [c + np.column_stack((np.cos(a) * q, np.full(n, y), np.sin(a) * q)) for q, y in rows]
    lum = [.22, .34, .50, .74]
    for i in range(n):
        j = (i + 1) % n
        out = unit(np.array([np.cos(a[i]) + np.cos(a[j]), .3, np.sin(a[i]) + np.sin(a[j])]))
        A = np.array([q[i] for q in ring])
        B = np.array([q[j] for q in ring])
        g = m.u(.03)
        strip(m, A, B, out, ramp(col, np.array(lum) + g), ramp(col, np.array(lum) + g + .05), crease=20)
        d = unit(np.array([np.cos(a[i]), .22, np.sin(a[i])]))
        ink(m, A[[0, 1, 2, 3]], d, [.03, .16, .10, .02], line, .012, 6)
        if i % 2 == 0:
            ink(m, A[[1, 2, 3]] + [0, .02, 0], d, [.015, .045, .03], edge, .022, 5)
    low = c - [0, .02, 0]
    m.add(np.vstack((low, ring[0] - [0, .02, 0])), [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], ramp(col, .05), crease=20)
    bud(m, c + [0, h - .04, 0], max(.10, r * .13) if top is None else top, base or col)


def pinnacle(m, c, s, h, stone, dark, line, edge, full=True):
    """A square little tower on a buttress: a shaft, a moulding, a thin spire."""
    c = np.asarray(c, float)
    t = h * .34
    box(m, c - [s / 2, 0, s / 2], c + [s / 2, t, s / 2], stone)
    box(m, c + [-s * .64, t - .03, -s * .64], c + [s * .64, t + .05, s * .64], stone, .12, '')
    if full:
        for n in (X, -X, Z, -Z):
            with m.at(c + [0, t, 0], basis(n)):
                v = [(-s * .55, .05, s * .60), (s * .55, .05, s * .60), (0, s * 1.15, s * .60), (0, s * 1.0, 0)]
                m.add(v, [(0, 1, 2), (0, 2, 3), (2, 1, 3)], ramp(stone, np.array([.35, .35, .85, .6])), crease=20)
    top = c + [0, h, 0]
    a = np.pi / 4 + np.arange(4) * np.pi / 2
    R = lambda r, y: c + np.column_stack((np.cos(a) * r, np.full(4, y), np.sin(a) * r))
    A, B = R(s * .72, t + .05), R(s * .34, t + (h - t) * .50)
    for i in range(4):
        j = (i + 1) % 4
        out = A[i] + A[j] - 2 * c
        out[1] = .2
        strip(m, [A[i], A[j]], [B[i], B[j]], out, ramp(dark, .24), ramp(dark, .52), crease=20)
        strip(m, [B[i], B[j]], [top, top], out, ramp(dark, .52), ramp(dark, .84), crease=20)
    q = s * .20
    for i in range(4):                                      # a small stone bud
        j = (i + 1) % 4
        P0, P1 = top + [np.cos(a[i]) * q, -q * .2, np.sin(a[i]) * q], top + [np.cos(a[j]) * q, -q * .2, np.sin(a[j]) * q]
        for e, l in ((q * 2.2, .9), (-q * 1.6, .3)):
            o = (P0 + P1) / 2 - top + [0, .1 * np.sign(e), 0]
            strip(m, [P0, P1], [top + Y * e] * 2, o, ramp(stone, .6), ramp(stone, l), crease=20)


def wall(m, n, at, x, low, high, paint, thick=.30, rows=5, coping=None, lip=.10, soffit=None):
    """An upright wall with arches cut from below and any outline on top. x: where it is cut; low, high: its edges there."""
    x, low, high = (np.asarray(q, float) for q in (x, low, high))
    k = len(x)
    with m.at(at, basis(n)):
        for z, s in ((0., 1), (-thick, -1)):
            g = [np.column_stack((x, low + (high - low) * t, np.full(k, z))) for t in np.linspace(0, 1, rows + 1)]
            v = np.vstack(g)
            f = []
            for r in range(rows):
                for i in range(k - 1):
                    if x[i + 1] - x[i] < 1e-6:
                        continue
                    A, B, C, D = r * k + i, r * k + i + 1, (r + 1) * k + i + 1, (r + 1) * k + i
                    f += [(A, B, C), (A, C, D)]
            f = np.array(f)
            m.add(v, f if s > 0 else f[:, ::-1], paint(v), WASH, crease=30)
        und = np.column_stack((x, low, 0 * x))
        c = ramp(coping[0], .10) if soffit is None else rgb(soffit)[0]
        d = np.column_stack((np.gradient(low), -np.gradient(x) - 1e-4, 0 * x))[:-1]
        strip(m, und, und - [0, 0, thick], d, c, c * .8)
        for i in range(k - 1):                              # upright steps in the outline
            if x[i + 1] - x[i] < 1e-6 and abs(high[i + 1] - high[i]) > .02:
                s = np.sign(high[i] - high[i + 1])
                strip(m, [(x[i], high[i], 0), (x[i], high[i], -thick)], [(x[i], high[i + 1], 0), (x[i], high[i + 1], -thick)], X * s, ramp(coping[0], .6), ramp(coping[0], .3))
        for s in (0, k - 1):
            strip(m, [(x[s], low[s], 0), (x[s], low[s], -thick)], [(x[s], high[s], 0), (x[s], high[s], -thick)], X * (1 if s else -1), ramp(coping[0], .3), ramp(coping[0], .55))
        # the stones along the top: one clean band with a pale upper edge
        i = 0
        while i < k - 1:
            j = i
            while j < k - 1 and x[j + 1] - x[j] > 1e-6:
                j += 1
            if j > i:
                run = np.column_stack((x[i:j + 1], high[i:j + 1]))
                keep = [0] + [q for q in range(1, len(run) - 1) if abs((run[q + 1, 1] - run[q, 1]) / (run[q + 1, 0] - run[q, 0]) - (run[q, 1] - run[q - 1, 1]) / (run[q, 0] - run[q - 1, 0])) > 1e-3] + [len(run) - 1]
                for a, b in zip(run[keep][:-1], run[keep][1:]):
                    d = unit(b - a)
                    e = np.array([-d[1], d[0]]) if d[0] > 0 else np.array([d[1], -d[0]])
                    a3, b3, u3 = np.array([*(a - d * .03), -thick / 2]), np.array([*(b + d * .03), -thick / 2]), np.array([*e, 0])
                    m.beam(a3 + u3 * .02, b3 + u3 * .02, .17, thick + 2 * lip, coping[0], .0, 2, face=Z, mat=WASH, tone=.12)
                    m.stroke([a3 + u3 * .11 + Z * (thick / 2 + lip - .05), b3 + u3 * .11 + Z * (thick / 2 + lip - .05)], u3 + Z * .3, [.02, .07, .03], coping[1], None, .012, 5)
            i = max(j, i + 1)


def slates(m, S, n, col, line, rows=12, cols=15, seed=3, lo=.30, hi=.66, gone=3, strokes=10, heavy=.34, lift=.035):
    """A roof plane of thin slates in even rows, each a little different, with a few heavy strokes of ink over them.

    The strokes start dark under the ridge and along the edges and run out down the slope."""
    n = unit(np.asarray(n, float))
    r = np.random.RandomState(seed)
    P = lambda u, v: np.asarray(S(np.asarray(u, float), np.asarray(v, float)), float)
    v, c, f = [], [], []
    q0 = P([0, 1, 1, 0], [0, 0, 1, 1]) - n * .03
    g = np.array([(0, 1, 2), (0, 2, 3)])
    turned = np.cross(q0[1] - q0[0], q0[2] - q0[0]) @ n < 0
    m.add(q0, g[:, ::-1] if turned else g, m.gap * .6, WASH)
    W = np.linalg.norm(P(1., 0.) - P(0., 0.))
    lost = {(r.randint(2, rows - 1), r.randint(1, cols - 1)) for _ in range(gone)}
    for i in range(rows):
        x = (np.arange(cols + 1 + i % 2) - .5 * (i % 2)) / cols
        x = x.clip(0, 1)
        for j in range(len(x) - 1):
            if (i, j) in lost:
                continue
            e = .010 / W
            a, b = x[j] + e, x[j + 1] - e
            if b - a < .02 / W:
                continue
            v0, v1 = i / rows, min(1., (i + 1.12) / rows)
            p = P([a, b, b, a], [v0, v0, v1, v1])
            p[:2] += n * lift * r.uniform(.85, 1.2)
            h = p[:2] - n * lift * 1.1
            t = lo + (hi - lo) * (i + .5) / rows + .16 * (noise(p[:1], seed, .5, 2)[0] - .5) + r.normal() * .035
            k = len(v) * 1
            v += [*p, *h]
            c += [*ramp(col, np.array([.05, .05, -.03, -.03]) + t), *ramp(col, np.array([.0, .0]))]
            q = np.array([(0, 1, 2), (0, 2, 3), (4, 5, 1), (4, 1, 0)]) + k
            f += list(q[:, ::-1] if turned else q)
    m.add(np.array(v), np.array(f), np.array(c), WASH, crease=20)
    H = np.linalg.norm(P(0., 1.) - P(0., 0.))
    down = unit(P(.5, .4) - P(.5, .6))
    side = unit(P(.6, .5) - P(.4, .5))
    for i in range(strokes):                                # from the ridge down, close together at both ends
        u = (i + r.uniform(.2, .8)) / strokes
        near = abs(2 * u - 1)
        L = H * r.uniform(.22, .46) * (1. + .5 * near)
        brush(m, P(u, 1.0), n, down + side * r.uniform(-.05, .05), min(L, H * .8), heavy * r.uniform(.65, 1.1), line, lift + .02)
    for i in range(max(2, strokes // 2)):                   # along the rows, low on the slope
        u0, w = r.uniform(0, .6), r.uniform(.25, .4)
        vv = r.randint(1, max(2, rows // 2)) / rows
        s = 1 if r.rand() < .5 else -1
        brush(m, P(u0 if s > 0 else u0 + w, vv), n, side * s, w * W, heavy * r.uniform(.45, .7), line, lift + .02, start=.06)


def ridge(m, a, b, col, edge, w=.20):
    """A plain roll of lead along the ridge, bright on top."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    m.tube([a, (a + b) / 2, b], w / 2, col, 6, 3, mat=WASH, wob=.0, tone=.12)
    ink(m, [a + Y * w * .45, b + Y * w * .45], Y, [.02, .08, .05, .02], edge, .02, 6)


def ashlar(m, face, y, col, inset=.05, height=.36, length=.84, tone=.0, y0=0., seed=None):
    """Cut stones in level rows on one wall face, up to height y."""
    a, b, t, n = along(face, inset)
    strip(m, [a + Y * y0, b + Y * y0], [a + Y * y, b + Y * y], n, ramp(col, .02), ramp(col, .10))
    B = basis(n)
    o = np.minimum(a @ B[:, 0], b @ B[:, 0])
    L = np.linalg.norm(b - a)
    at = B[:, 0] * o + n * (a @ n)
    courses(m, n, at, 0, L, y0, y, lambda u, v: np.ones(np.shape(u), bool), col, lambda u, v: .44 + tone + .10 * (v / y - .5) + .16 * (noise(np.array([[u + at[0], v, at[2]]]), 8, .7, 2)[0] - .5), height, length, .012, m.r.randint(9999) if seed is None else seed)


def along(face, k):
    """The straight line of a wall face, k behind its edge."""
    a, b, n, ca, cb, kind = face
    t = unit(b - a)
    return a + t * ca * k - n * k, b - t * cb * k - n * k, t, n


def foot(m, face, stone, k=.05, back=.26, h=.26):
    """A plinth with a sloping top."""
    a, b, t, n = along(face, k)
    c, d, _, _ = along(face, back)
    strip(m, [a, b], [a + Y * h, b + Y * h], n, ramp(stone, .10), ramp(stone, .40), crease=20)
    strip(m, [a + Y * h, b + Y * h], [c + Y * (h + .18), d + Y * (h + .18)], n + Y, ramp(stone, .78), ramp(stone, .66), crease=20)


def mist(m, plan, col, count=24, y=.12):
    """Broad pale strokes low on the stones, where the ground mist lies."""
    for f in plan.faces():
        if f[5] != 'out':
            continue
        a, b, t, n = along(f, .03)
        L = np.linalg.norm(b - a)
        for _ in range(max(1, int(round(L * count / 26)))):
            w = min(L, m.r.uniform(.9, 1.9))
            s = m.r.uniform(0, L - w)
            m.stroke([a + t * s + Y * y, a + t * (s + w / 2) + Y * (y + .02), a + t * (s + w) + Y * y], n, [.06, .24, .05], col, None, .03, 4)


# ---- parts that every region builds with its own materials --------------------------------------------------------
class Look:
    """The materials of one region: five-step ramps for stone, roof, wood, iron and light, and the two line colours."""

    def __init__(self, stone, roof, oak, iron, light, ink, edge):
        self.stone, self.roof, self.oak, self.iron, self.light, self.ink, self.edge = stone, roof, oak, iron, light, ink, edge


def openings(x, spans, spring=UP, k=1.15):
    """The lower edge of a wall with arches: (middle, half width, extra height of the springing)."""
    y = np.full(len(x), UP)
    for c, a, e in spans:
        i = np.abs(x - c) <= a + 1e-9
        y[i] = spring + e + arch_y(x[i] - c, a, k)
    return y


def cuts(x0, x1, spans, extra=()):
    """Where to cut a wall so that arches and outline come out clean."""
    q = [x0, x1, *extra]
    for c, a, _ in spans:
        q += list(c + np.linspace(-a, a, 9))
    q = np.unique(np.round(q, 6))
    gap = [np.linspace(a, b, int((b - a) / .7) + 2)[1:-1] for a, b in zip(q[:-1], q[1:]) if b - a > .8]
    return np.unique(np.round(np.concatenate([q] + gap), 6))


def facade(m, L, n, at, x0, x1, high, spans=(), holes=(), cut=(), k=1.15, seed=1, size=(.36, .82), lo=.32, hi=.56, thick=.34, lip=.10, rows=5, tone=.0, trim=.14):
    """An upright wall over head height with everything that belongs to it: arches cut from below, any outline on top,
    coping and cut stone. high(x): its upper edge. holes: (x0, x1, y0, y1), left free of stones for windows."""
    spans = list(spans)
    x = cuts(x0, x1, spans, cut)
    top = high(x)
    big = top.max()
    paint = lambda v: ramp(L.stone, lo + (hi - lo) * ((v[:, 1] - UP) / max(.5, big - UP)).clip(0, 1) + .20 * (noise(v, seed, .8, 2) - .5))
    wall(m, n, at, x, np.minimum(openings(x, spans, k=k), top - .05), top, paint, thick, rows, (L.stone, L.edge), lip)

    def inside(u, v):
        hole = v < UP + .02
        for c, h, e in spans:
            hole |= (np.abs(u - c) < h + .10) & (v < UP + e + arch_y(np.minimum(np.abs(u - c), h + .09), h + .10, k) + .03)
        for a, b, c, d in holes:
            hole |= (u > a) & (u < b) & (v > c) & (v < d)
        return (v < high(u) - trim) & ~hole
    s = np.asarray(at, float) + seed
    courses(m, n, at, x0, x1, UP, big, inside, L.stone, lambda u, v: lo + .20 + tone + .30 * (hi - lo) * (v - UP) / max(1., big - UP) + .20 * (noise(np.array([[u + s[0], v, s[2]]]), 5, .8, 2)[0] - .5), *size, seed=seed)


def porch(m, L, x, z, a=1.0, spring=UP, high=4.9, wide=.46, lo=.36, hi=.60):
    """The door: a deep pointed arch in two rows of wedge stones, under a steep gable of its own."""
    b = a + wide
    k = (high - spring - .16) / b                           # the gable ends a little over head height
    tri = lambda q: high - np.abs(q) * k
    at = (x, 0, z + .26)
    facade(m, L, Z, at, -b, b, lambda q: tri(np.asarray(q, float)), [(0, a + .20, 0)], cut=(0,), k=1.1, seed=7, size=(.30, .55), lo=lo, hi=hi, thick=.26, lip=.07, rows=3, trim=.16)
    wedges(m, (x, spring, z + .26), Z, a + .20, L.stone, 1.1, 0., .20, .03, 9, tone=.10)
    wedges(m, (x, spring, z + .10), Z, a, L.stone, 1.15, 0., .22, .03, 9, tone=-.06, hood=False)
    bud(m, (x, high + .08, z + .16), .13, L.stone)
    for s in (-1, 1):                                       # ink gathers under the gable
        brush(m, (x + s * .10, high - .34, z + .30), Z, (s * b, -(high - spring), 0), 1.6, .20, L.ink, .03)


def pitched(m, L, c, half, eave, top, z0, z1, rows=11, cols=12, seed=1, lo=.32, hi=.76, gone=2, strokes=6, heavy=.48, over=.26, sides=(-1, 1), rim=True):
    """A straight steep roof with its ridge from back to front over x = c."""
    k = (top - eave) / half
    for s in sides:
        a, b = np.array([c + s * (half + over), eave - over * k, 0.]), np.array([c, top, 0.])
        n = unit(np.array([s * (b[1] - a[1]), abs(a[0] - b[0]), 0]))
        S = lambda u, v, a=a, b=b: a + np.multiply.outer(np.asarray(v, float), b - a) + np.multiply.outer(z0 + (z1 - z0) * np.asarray(u, float), Z)
        slates(m, S, n, L.roof, L.ink, rows, cols, seed + s, lo, hi, gone, strokes, heavy)
        if rim:                                             # the eave catches the sky
            q = [a + (b - a) * .015 + Z * z + n * .055 for z in (z0 + .05, (z0 + z1) / 2, z1 - .05)]
            ink(m, q, unit(n + X * s * .5), [.03, .075, .03], L.edge, .012, 7)


def lean(m, L, a, b, z0, z1, n, rows=5, cols=12, seed=1, lo=.30, hi=.60, gone=1, strokes=4, heavy=.36):
    """A plain roof slope from its eave a to its upper edge b (x, y), running from back to front."""
    a, b = np.array([*a, 0.]), np.array([*b, 0.])
    n = unit(np.asarray(n, float))
    S = lambda u, v: a + np.multiply.outer(np.asarray(v, float), b - a) + np.multiply.outer(z0 + (z1 - z0) * np.asarray(u, float), Z)
    slates(m, S, n, L.roof, L.ink, rows, cols, seed, lo, hi, gone, strokes, heavy)
    q = [a + (b - a) * .015 + Z * z + n * .055 for z in (z0 + .05, (z0 + z1) / 2, z1 - .05)]
    ink(m, q, unit(n + [np.sign(n[0]) * .5, 0, 0]), [.03, .075, .03], L.edge, .012, 7)


def shaft(m, L, c, stages, seed=1, size=(.40, .80), tone=.0, faces=(Z, -Z, X, -X)):
    """A square stack or tower in stages: (from, to, half width, half depth). Every step back is a sloping stone."""
    c = np.asarray(c, float)
    for i, (y0, y1, wx, wz) in enumerate(stages):
        for n in faces:
            w, d = (wx, wz) if abs(n[2]) else (wz, wx)
            at = c + n * d
            with m.at(at, basis(n)):
                g = [np.array([(-w, y, 0), (0, y, 0), (w, y, 0)]) for y in np.linspace(y0, y1, 4)]
                for a, b in zip(g[:-1], g[1:]):
                    lum = lambda y: .30 + tone + .22 * (y - stages[0][0]) / (stages[-1][1] - stages[0][0])
                    strip(m, a, b, Z, ramp(L.stone, lum(a[0, 1])), ramp(L.stone, lum(b[0, 1])), crease=20)
                if i + 1 < len(stages):
                    nx, nz = stages[i + 1][2:]
                    w2, d2 = (nx, nz) if abs(n[2]) else (nz, nx)
                    h = max(d - d2, w - w2) * 1.3
                    strip(m, [(-w - .05, y1, .05), (w + .05, y1, .05)], [(-w2, y1 + h, d2 - d), (w2, y1 + h, d2 - d)], [0, .6, 1], ramp(L.stone, .44 + tone), ramp(L.stone, .60 + tone), crease=20)
                    strip(m, [(-w - .05, y1 - .10, .05), (w + .05, y1 - .10, .05)], [(-w - .05, y1, .05), (w + .05, y1, .05)], Z, ramp(L.stone, .40 + tone), ramp(L.stone, .66 + tone), crease=20)
            courses(m, n, at, -w, w, y0, y1 - .1, lambda u, v: np.ones(np.shape(u), bool), L.stone, lambda u, v: .46 + tone + .24 * (v - stages[0][0]) / (stages[-1][1] - stages[0][0]), *size, seed=seed * 10 + i * 4 + int(n[0] + 2 * n[2]) + 3)


def base(m, plan, L, joint, floor, top=1.45, tone=.0, skip=lambda r, c: False):
    """Everything low that all buildings share: cut walls, plinth, coping, mist at the foot and a quiet floor."""
    from bits import flags
    for f in plan.faces():
        out = f[5] == 'out'
        ashlar(m, f, top, L.stone, .26 if out else .05, tone=(.02 if out else .08) + tone)
        if out:
            foot(m, f, L.stone)
    m.caps(plan, lambda q: np.full(len(np.atleast_2d(q)), top + .06), L.stone, .16, 2.2, 0., .004, batter=.10, bevel=.03, tone=lambda q: .10 + tone, skip=skip)
    flags(m, plan, floor, joint, wob=.01, tone=lambda q: .04)


def posts(m, L, spots, tone=.08):
    """Piers below head height, on the wall tiles: (x, z, wide, deep)."""
    for x, z, w, d in spots:
        m.chunk((x, UP / 2, z), (w, UP, d), L.stone, .03, .004, skip='d', tone=tone)


def doors(m, L, x, a, z0, z1):
    """Oak door leaves with iron straps, folded back against the jambs."""
    k = max(2, int(round((z1 - z0) / .27)))
    for s in (-1, 1):
        for i in range(k):
            z = z0 + (z1 - z0) * i / k
            box(m, (x + s * (a - .045) - .035, .04, z), (x + s * (a - .045) + .035, 2.10, z + (z1 - z0) / k - .02), L.oak, .04 * (i % 2))
        for y in (.45, 1.65):
            box(m, (x + s * (a - .08) - .02, y, z0 + .02), (x + s * (a - .08) + .02, y + .09, z1 - .05), L.iron, .25, '')
