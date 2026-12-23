"""Things that several buildings share: floors, stone stacks, tally marks, lanterns, snow, planks."""
import math

import numpy as np

from clay import BRUSH, GOLD, GRAIN, WASH, Y, Z, bend, ease, frame, mix, noise, ramp, rgb, rot, unit


def crooked(base, amp, seed, corners=0., plan=None):
    """A wavy upper edge for the walls. corners lifts the outer corners of the plan."""
    def top(p):
        p = np.atleast_2d(p)
        h = base + amp * noise(p * [1, 0, 1], seed, .75, 2)
        if corners:
            h = h + corners * ease(1.9, .3, np.hypot(plan.w / 2 - .5 - np.abs(p[:, 0]), plan.h / 2 - .5 - np.abs(p[:, 2])))
        return h
    return top


def flags(m, plan, col, joint, y=.02, wob=.10, gap=.025, tone=None, big=.35, doors=True, start=0.):
    """A quiet floor: flat flagstones over the open tiles, some two tiles long."""
    ok = plan.floor
    r = m.r
    used = np.zeros_like(ok)
    push = r.uniform(-wob, wob, (plan.h + 1, plan.w + 1, 2))
    for i in range(plan.h + 1):
        for j in range(plan.w + 1):
            near = [0 <= a < plan.h and 0 <= b < plan.w and ok[a, b] for a in (i - 1, i) for b in (j - 1, j)]
            if not all(near):
                push[i, j] = 0
    with m.on('Floor'):
        for i in range(plan.h):
            for j in range(plan.w):
                if not ok[i, j]:
                    continue
                x, z = plan.xz(i, j)
                m.add([(x, y - .015, z), (x + 1, y - .015, z), (x + 1, y - .015, z + 1), (x, y - .015, z + 1)], [(0, 2, 1), (0, 3, 2)], rgb(joint)[0])
        for i in range(plan.h):
            for j in range(plan.w):
                if not ok[i, j] or used[i, j]:
                    continue
                e = (1, 1)
                k = r.rand()
                if k < big and j + 1 < plan.w and ok[i, j + 1] and not used[i, j + 1]:
                    e = (1, 2)
                elif k > 1 - big and i + 1 < plan.h and ok[i + 1, j]:
                    e = (2, 1)
                used[i:i + e[0], j:j + e[1]] = True
                q = np.array([np.array(plan.xz(a, b)) + push[a, b] for a, b in ((i, j), (i, j + e[1]), (i + e[0], j + e[1]), (i + e[0], j))])
                c = q.mean(0)
                q = c + (q - c) * (1 - gap * 2 / np.maximum(.5, np.abs(q - c)))
                v = np.column_stack((q[:, 0], np.full(4, y), q[:, 1]))
                t = .5 + m.u(.10) + (0 if tone is None else tone(v.mean(0)))
                m.add(v, [(0, 2, 1), (0, 3, 2)], ramp(col, t + r.uniform(-.05, .05, 4)))


def boards(m, plan, col, joint, y=.02, along='x', width=.5, gap=.018, tone=None):
    """A quiet plank floor."""
    ok = plan.floor
    with m.on('Floor'):
        lines = plan.h if along == 'x' else plan.w
        for i in range(lines):
            row = ok[i] if along == 'x' else ok[:, i]
            j = 0
            while j < len(row):
                e = j
                while e < len(row) and row[e]:
                    e += 1
                if e > j:
                    for k in range(int(round(1 / width))):
                        a, b = i + k * width + gap, i + (k + 1) * width - gap
                        cut = [j] + ([j + (e - j) * m.u(.3, .7)] if e - j > 3 else []) + [e]
                        for s0, s1 in zip(cut[:-1], cut[1:]):
                            q = np.array([(s0 + gap, a), (s1 - gap, a), (s1 - gap, b), (s0 + gap, b)])
                            q = q if along == 'x' else q[::-1, ::-1]
                            v = np.column_stack((q[:, 0] - plan.w / 2, np.full(4, y), q[:, 1] - plan.h / 2))
                            t = .5 + m.u(.12) + (0 if tone is None else tone(v.mean(0)))
                            L = s1 - s0
                            uv = np.array([(0, 0), (0, L * .3), (.25, L * .3), (.25, 0)]) if along == 'x' else np.array([(.25, L * .3), (0, L * .3), (0, 0), (.25, 0)])
                            f = [(0, 2, 1), (0, 3, 2)]
                            m.add(v, f, ramp(col, t + m.r.uniform(-.04, .04, 4)), GRAIN, uv + m.r.rand(2))
                j = max(e, j + 1)
        for i in range(plan.h):
            for j in range(plan.w):
                if ok[i, j]:
                    x, z = plan.xz(i, j)
                    m.add([(x, y - .015, z), (x + 1, y - .015, z), (x + 1, y - .015, z + 1), (x, y - .015, z + 1)], [(0, 2, 1), (0, 3, 2)], rgb(joint)[0])


def stack(m, rows, centre, n, col, square=0., squash=1., depth=.10, joint=.03, bevel=.09, core=None, tone=None, open_top=False, glow_core=0., wob=.04, skip=None):
    """A chimney or a round tower of stones. rows: (height, radius) from the bottom up; centre(y) gives x and z."""
    def rim(a, y, r):
        c, s = np.cos(a), np.sin(a)
        k = (np.abs(c) ** (2 + square) + np.abs(s) ** (2 + square)) ** (-1 / (2 + square)) if square else 1.
        x, z = centre(y)
        return np.stack((x + c * k * r, np.broadcast_to(y, np.shape(a)) * 1., z + s * k * r * squash), -1)
    rows = np.asarray(rows, float)
    a = np.linspace(0, 2 * np.pi, 13)[:-1]
    v = np.vstack([rim(a, y, r - .05) for y, r in rows])
    f = [q for i in range(len(rows) - 1) for j in range(12) for q in ((i * 12 + j, (i + 1) * 12 + j, (i + 1) * 12 + (j + 1) % 12), (i * 12 + j, (i + 1) * 12 + (j + 1) % 12, i * 12 + (j + 1) % 12))]
    m.add(v, f, m.gap if core is None else rgb(core)[0], WASH, glow=glow_core)
    for i in range(len(rows) - 1):
        (y0, r0), (y1, r1) = rows[i], rows[i + 1]
        cuts = np.cumsum(m.r.uniform(.7, 1.3, n))
        cuts = cuts / cuts[-1] * 2 * np.pi + m.r.rand() * 6.3
        for j in range(n):
            a0, a1 = cuts[j - 1] - (2 * np.pi if j == 0 else 0), cuts[j]
            if skip is not None and skip((a0 + a1) / 2, (y0 + y1) / 2):
                continue
            g = joint / max(.3, r0)
            ya, yb = y0 + joint, y1 - joint
            ang = np.array([a1 - g, a0 + g, a0 + g, a1 - g])
            yy = np.array([ya, ya, yb, yb]) + m.r.uniform(-wob, wob, 4)
            rr = np.array([r0, r0, r1, r1])
            p = np.stack([rim(q, y, r) for q, y, r in zip(ang, yy, rr)])
            nn = unit(np.cross(p[1] - p[0], p[3] - p[0]))
            c = np.array([centre((y0 + y1) / 2)[0], (y0 + y1) / 2, centre((y0 + y1) / 2)[1]])
            nn = nn if nn @ (p.mean(0) - c) > 0 else -nn
            m._stone(p, nn, depth, bevel, col, 0 if tone is None else tone(p.mean(0)))


def tally(m, at, right, up, groups, h=.22, step=.07, col='E9DFC9', width=.055, wob=.012):
    """Counting strokes, five to a bundle."""
    at, right, up = (np.asarray(q, float) for q in (at, right, up))
    n = np.cross(right, up)
    x = 0.
    for g in range(groups):
        k = 4 if g < groups - 1 else m.r.randint(2, 5)
        for i in range(k):
            o = at + right * (x + i * step + m.u(wob))
            m.stroke([o, o + up * h * m.u(.85, 1.1) + right * m.u(wob)], n, width, col, lift=.014)
        if g < groups - 1:
            m.stroke([at + right * (x - step * .6) + up * h * .2, at + right * (x + step * 3.7) + up * h * .8], n, width, col, lift=.016)
        x += step * 5.6


def lantern(m, at, size=.2, col=GOLD, frame_col='2b2a33 4a4a55', reach=2.6, hang=.25, light='FFC46A'):
    """A small light in a frame, hanging from its hook."""
    x, y, z = at
    s = size
    m.lathe((x, y - s * .8, z), [(s * .34, 0), (s * .52, s * .5), (s * .52, s * 1.1), (s * .34, s * 1.5)], 'FFD98A ' + col, 6, glow=1., crease=20)
    m.lathe((x, y - s * .95, z), [(s * .5, 0), (s * .5, s * .2)], frame_col, 6)
    m.lathe((x, y + s * .62, z), [(s * .66, 0), (s * .3, s * .42), (.02, s * .6)], frame_col, 6)
    if hang:
        m.tube([(x, y + s, z), (x, y + s + hang, z)], .018, frame_col, 3, 2, cap=False)
    if reach:
        m.lamp((x, y - s * .2, z), light, reach)


def snow_ridge(m, pts, radii, col='9fc0e4 e3f1f8 fffaf2', n=7, count=None, flat=.62, seed=0):
    """A roll of snow along a ridge or an eave."""
    p = np.asarray(pts, float)
    q = bend(np.column_stack((p, np.broadcast_to(radii, len(p)))), count or max(4, int(np.linalg.norm(np.diff(p, axis=0), axis=1).sum() / .45)))
    q[:, 3] *= 1 + .30 * noise(q[:, :3], m.seed + seed, 1.6, 2)
    q[[0, -1], 3] *= .45
    T = unit(np.gradient(q[:, :3], axis=0))
    v, c = [], []
    a = np.arange(n) * 2 * np.pi / n + .3
    for i in range(len(q)):
        x = unit(np.cross(Y, T[i]))
        o = np.cos(a)[:, None] * x + np.sin(a)[:, None] * np.cross(T[i], x) * flat
        v.append(q[i, :3] + o * q[i, 3])
        c.append(ramp(col, .52 + .5 * o[:, 1] / flat))
    v, c = np.vstack(v), np.vstack(c)
    f = []
    for i in range(len(q) - 1):
        for j in range(n):
            k = (j + 1) % n
            f += [(i * n + j, (i + 1) * n + k, (i + 1) * n + j), (i * n + j, i * n + k, (i + 1) * n + k)]
    f = np.array(f)
    t = v[f[:2 * n]]
    if (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * (t.mean(1) - q[:2, :3].mean(0))).sum() < 0:
        f = f[:, ::-1]
    m.add(v, f, c, WASH, crease=180)


def chain(m, a, b, sag=.3, link=.26, thick=.035, col='2b2d38 565a66 8d919c', width=.6, path=None, sides=4, k=6):
    """A chain of flat links that hangs between two points."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    L = np.linalg.norm(b - a)
    t = np.linspace(0, 1, 40)
    p = a + (b - a) * t[:, None] - Y * (sag * 4 * t * (1 - t))[:, None]
    if path is not None:
        p = bend(path, 80)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    n = max(2, int(round(s[-1] / (link * .74))))
    e = np.linspace(0, s[-1], n + 1)
    q = np.column_stack([np.interp(e, s, p[:, i]) for i in range(3)])
    ang = np.arange(k) * 2 * np.pi / k
    prof = [(np.cos(e) * thick, np.sin(e) * thick) for e in np.arange(sides) * 2 * np.pi / sides]
    for i in range(n):
        d = q[i + 1] - q[i]
        F = frame(d, Y if abs(unit(d)[1]) < .8 else [0, 0, 1.])
        F = F @ rot('y', 90 * (i % 2) + 20)
        c = (q[i] + q[i + 1]) / 2
        ring = np.stack((np.cos(ang) * link * width / 2, np.sin(ang) * link * .56, 0 * ang), -1)
        v, cc = [], []
        for j in range(k):
            o = unit(ring[j])
            for w, h in prof:
                x = ring[j] + o * w + np.array([0, 0, h])
                v.append(c + F @ x)
                cc.append(ramp(col, .5 + .45 * ((F @ (o * w + np.array([0, 0, h]))) / thick)[1]))
        f = []
        for j in range(k):
            for w in range(sides):
                A, B, C, D = j * sides + w, j * sides + (w + 1) % sides, ((j + 1) % k) * sides + (w + 1) % sides, ((j + 1) % k) * sides + w
                f += [(A, B, C), (A, C, D)]
        m.add(v, f, np.array(cc), WASH, crease=70)


def cloth(m, S, nu, nv, stripe, back, folds=.0, crease=180, **kw):
    """Cloth with a front and a back. stripe(u, v, p) gives its colours."""
    m.sheet(S, nu, nv, stripe, WASH, under=back, crease=crease, **kw)


def brick(m, c, size, col, basis=None, wob=.012, tone=0., mat=WASH, bottom=False):
    """A plain small thing with hard edges: books, boxes, plates."""
    h = np.asarray(size, float) / 2
    S = np.array([(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1), (-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1)], float)
    v = S * h + m.r.uniform(-wob, wob, (8, 3))
    f = np.array([(0, 1, 2), (0, 2, 3), (1, 5, 6), (1, 6, 2), (5, 4, 7), (5, 7, 6), (4, 0, 3), (4, 3, 7), (3, 2, 6), (3, 6, 7)] + ([(4, 5, 1), (4, 1, 0)] if bottom else []))
    lum = np.array([.40, .40, .34, .34, .30, .30, .34, .34, .72, .72, .1, .1])[:len(f)]
    t = tone + m.u(.05)
    c3 = np.stack([ramp(col, lum + t + .10 * (S[f[:, k], 1] > 0)) for k in range(3)], 1)
    with m.at(c, basis):
        m.add(v, f, c3, mat, crease=20)


def books(m, a, b, out, h=.42, cols=('2b2d3f 5C6070 9a9db0', '4f1420 9E1B2B c4605c', '5f5648 A8945C d4c69a', '24282F 44454F 7C7F86', '9a9187 E4DACA f0e6dc'), lean=.10, gap=.0, deep=.34):
    """A row of books that stand on a wall from a to b, spines toward out."""
    a, b, out = (np.asarray(q, float) for q in (a, b, out))
    L = np.linalg.norm(b - a)
    t = (b - a) / L
    B = np.column_stack((np.cross(Y, out), Y, out))
    x = 0.
    while x < L - .1:
        w = m.r.uniform(.09, .20)
        k = m.r.rand()
        if k < .06:
            x += .2
            continue
        hh = h * m.r.uniform(.72, 1.08)
        col = cols[m.r.choice(len(cols), p=np.array([.30, .20, .17, .20, .13]))]
        brick(m, a + t * (x + w / 2) + Y * hh / 2, (w * .94, hh, deep * m.r.uniform(.85, 1.)), col, B @ rot('z', m.u(3) + (12 if k > .93 else 0)), .008, tone=.05)
        if m.r.rand() < .4:
            c = a + t * (x + w / 2) + Y * hh * .7 + out * deep * .5
            m.stroke([c - Y * .07, c + Y * .07], out, w * .7, 'd9c99a', lift=.012)
        x += w + gap


def key(m, at, size=.6, out=Z, col='2a2620 6b5f45 A8945C d9caa0', tilt=0.):
    """A big old key that hangs by its ring."""
    out = np.asarray(out, float)
    B = np.column_stack((np.cross(Y, out), Y, out)) @ rot('z', tilt)
    s = size
    with m.at(at, B):
        a = np.linspace(0, 2 * np.pi, 8)
        m.tube(np.column_stack((np.cos(a) * s * .20, -s * .20 + np.sin(a) * s * .20, 0 * a)), s * .06, col, 3, 8, mat=WASH, cap=False)
        brick(m, (0, -s * .72, 0), (s * .10, s * .66, s * .09), col, tone=.15)
        for y, w in ((-.98, .24), (-.80, .18)):
            brick(m, (s * .5 * w + .02, s * y, 0), (s * w, s * .10, s * .08), col, tone=.15)



# ---- soft walls, thatch and moss ----------------------------------------------------------------------------------
class Mass:
    """The wall tiles as one soft distance field, positive inside. For banks of earth, clay and snow."""
    FINE, PAD = 16, 3

    def __init__(self, plan, soft=.32):
        from scipy import ndimage
        self.plan = plan
        k = np.pad(np.kron(plan.wall, np.ones((self.FINE,) * 2)), self.PAD * self.FINE)
        hard = (ndimage.distance_transform_edt(k) - ndimage.distance_transform_edt(1 - k)) / self.FINE
        r = ndimage.gaussian_filter(k.astype(float), soft * self.FINE) > .5
        round_ = (ndimage.distance_transform_edt(r) - ndimage.distance_transform_edt(~r)) / self.FINE
        self.D = np.minimum(hard - .03, round_)

    def inside(self, x, z):
        from scipy import ndimage
        q = [(np.asarray(z) + self.plan.h / 2 + self.PAD) * self.FINE - .5, (np.asarray(x) + self.plan.w / 2 + self.PAD) * self.FINE - .5]
        return ndimage.map_coordinates(self.D, q, order=1, mode='nearest')

    def field(self, top, inset=.05, batter=.16, soft=.16, bumps=.05, seed=5):
        def F(p):
            d = self.inside(p[:, 0], p[:, 2]) - inset - batter * np.maximum(0, p[:, 1]) + bumps * (noise(p, seed, 2.1, 2) - 1)
            a, b = -d, p[:, 1] - top(p)
            h = np.maximum(soft - np.abs(a - b), 0) / soft
            return np.maximum(a, b) + h * h * soft * .25
        return F

    def bank(self, m, top, triangles, paint, step=.13, floor=-.12, **kw):
        w, h = self.plan.w / 2 + .3, self.plan.h / 2 + .3
        return m.blob(self.field(top, **kw), (-w, floor, -h), (w, 2.3, h), step, triangles, paint)


def scatter(m, v, f, count, gap, keep=None):
    """Even points on a mesh, at least gap apart, with their normals."""
    a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    n = np.cross(b - a, c - a)
    area = np.linalg.norm(n, axis=1)
    i = m.r.choice(len(f), count * 6, p=area / area.sum())
    s, t = np.sqrt(m.r.rand(len(i))), m.r.rand(len(i))
    p = a[i] * (1 - s)[:, None] + b[i] * (s * (1 - t))[:, None] + c[i] * (s * t)[:, None]
    n = unit(n[i])
    if keep is not None:
        k = keep(p, n)
        p, n = p[k], n[k]
    from paint import thin_out
    return thin_out(p, n, gap, count)


def patchwork(m, S, nu, nv, cols, seed=1, sub=1, tone=0.):
    """A quilt: every patch its own cloth, with a light seam round it. S(u, v) gives points."""
    r = np.random.RandomState(seed)
    last = None
    turned = m._turned(S)
    for j in range(nv):
        for i in range(nu):
            k = r.randint(len(cols))
            k = (k + 1) % len(cols) if k == last else k
            last = k
            g = np.linspace(0, 1, sub + 1)
            U, V = np.meshgrid((i + g) / nu, (j + g) / nv)
            q = np.asarray(S(U.ravel(), V.ravel()), float)
            n = sub + 1
            f = np.array([t for b in range(sub) for a in range(sub) for t in ((b * n + a, b * n + a + 1, b * n + n + a + 1), (b * n + a, b * n + n + a + 1, b * n + n + a))])
            m.add(q, f[:, ::-1] if turned else f, (rgb(cols[k])[0] * (1 + tone + r.uniform(-.07, .07))).clip(0, 1), WASH, crease=60)
