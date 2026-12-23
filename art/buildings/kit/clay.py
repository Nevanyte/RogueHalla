"""Clay: hand-built shapes for the small buildings, their paint, and the GLB writer.

Y is up, +Z is the front (the bottom row of a floor plan), 1 unit = 1 tile, the origin is the middle of the plan.
Everything is a little crooked on purpose and the same on every run. Colours are sRGB until they are written.
"""
import json
import math
import re
import struct
import sys
from contextlib import contextmanager
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / 'art/bog-tree/kit'))

import numba as nb
import numpy as np
from scipy import ndimage

from paint import SIZE, brush_atlas, bark_texture, linear, mix, png, ramp, rgb
from wood import decimate, ease, noise, unit

GRAIN, WASH, BRUSH = 0, 1, 2
HEAD = 2.2                      # roof parts start here
DARK = '17171D'
GOLD = 'F2B92E'
BONE = 'E9DFC9'
X, Y, Z = np.eye(3)


# ---- floor plans -------------------------------------------------------------------------------------------------
RECIPES = ROOT / 'crates/rh-sim/src/mapgen/landmarks/recipes'
SOURCE = dict(forge='search_family/scorch.rs', guardhouse='search_family/gallows.rs', burrow='direct_family/warren.rs',
              watchtower='direct_family/rime.rs', shrine='direct_family/sanctum.rs')


def plan(name):
    """The rows of a building's floor plan, read from the map generator itself."""
    text = (RECIPES / SOURCE[name]).read_text()
    return re.findall(r'"([#dcl._]+)"', re.search(r'rows:\s*&\[(.*?)\]', text, re.S).group(1))


class Plan:
    def __init__(self, name):
        self.rows = plan(name)
        self.h, self.w = len(self.rows), len(self.rows[0])
        self.wall = np.array([[c == '#' for c in r] for r in self.rows])
        self.floor = np.array([[c in 'dcl.' for c in r] for r in self.rows])
        self.door = np.array([[c == 'd' for c in r] for r in self.rows])

    def tile(self, r, c):
        return self.rows[r][c] if 0 <= r < self.h and 0 <= c < self.w else '_'

    def xz(self, r, c):
        return c - self.w / 2, r - self.h / 2

    def faces(self):
        """Straight wall faces: (a, b, out, corner at a, corner at b, what is in front). A corner is 1 convex, -1 inner."""
        out = []
        for (dr, dc), along in (((1, 0), (0, 1)), ((-1, 0), (0, -1)), ((0, 1), (-1, 0)), ((0, -1), (1, 0))):
            seen = set()
            front = lambda r, c: 'x' if self.tile(r, c) != '#' or self.tile(r + dr, c + dc) == '#' else \
                {'_': 'out', 'd': 'door'}.get(self.tile(r + dr, c + dc), 'in')
            for i in range(self.h):
                for j in range(self.w):
                    r, c = i, j
                    kind = front(r, c)
                    if kind == 'x' or (r, c) in seen:
                        continue
                    while front(r - along[0], c - along[1]) == kind:
                        r, c = r - along[0], c - along[1]
                    first = r, c
                    while front(r, c) == kind:
                        seen.add((r, c))
                        r, c = r + along[0], c + along[1]
                    last = r - along[0], c - along[1]
                    n = np.array([dc, 0, dr], float)
                    t = np.array([along[1], 0, along[0]], float)
                    mid = lambda q: np.array([q[1] + .5 - self.w / 2, 0, q[0] + .5 - self.h / 2])
                    a, b = mid(first) + n / 2 - t / 2, mid(last) + n / 2 + t / 2
                    ends = []
                    for q, s in ((first, -1), (last, 1)):
                        side = self.tile(q[0] + s * along[0], q[1] + s * along[1])
                        diag = self.tile(q[0] + s * along[0] + dr, q[1] + s * along[1] + dc)
                        ends.append(-1 if diag == '#' else 0 if side == '#' else 1)
                    out.append((a, b, n, ends[0], ends[1], kind))
        return out


# ---- small maths -------------------------------------------------------------------------------------------------
def rot(axis, a):
    """Turn round x, y or z by a degrees."""
    a = math.radians(a)
    c, s = math.cos(a), math.sin(a)
    return np.array({'x': [[1, 0, 0], [0, c, -s], [0, s, c]], 'y': [[c, 0, s], [0, 1, 0], [-s, 0, c]], 'z': [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])


def frame(y, z=Z):
    """Axes (columns) with y along the first vector and z near the second."""
    y = unit(np.asarray(y, float))
    z = np.asarray(z, float)
    if abs(z @ y) > .98:
        z = X if abs(y[0]) < .9 else Y
    x = unit(np.cross(y, z))
    return np.array([x, y, np.cross(x, y)]).T


def bend(pts, n):
    """n even points on a soft curve through pts (any number of columns)."""
    p = np.asarray(pts, float)
    if len(p) == 2:
        return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.vstack((2 * p[0] - p[1], p, 2 * p[-1] - p[-2]))
    t = np.linspace(0, len(p) - 1 - 1e-9, n)
    i = t.astype(int)
    t = (t - i)[:, None]
    a, b, c, d = q[i], q[i + 1], q[i + 2], q[i + 3]
    return .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)


def wash_texture(seed):
    """512 px, tiles both ways: soft washes of a wet brush with a little dry hair, no direction to speak of."""
    r = np.random.RandomState(seed)

    def cloud(a, b, turn=0):
        g = ndimage.gaussian_filter(r.normal(size=(SIZE, SIZE)), (a, b), mode='wrap')
        return g / g.std()
    big, mid, hair, grit = cloud(34, 46), cloud(11, 20), cloud(1.3, 13), cloud(1.1, 1.1)
    edge = np.exp(-(cloud(13, 17)) ** 2 / .006) * ease(-.1, 1.2, cloud(24, 24))      # where a wash dried it leaves a thin line
    v = .915 + .034 * big + .036 * mid + .034 * hair * ease(-.6, 1.2, cloud(20, 30)) + .010 * grit - .045 * edge
    v = v.clip(.70, 1.)
    img = np.stack([v, v * .992 + .004, v * .98 + .014, np.ones_like(v)], -1)
    return np.round(img.clip(0, 1) * 255).astype('u1')


@nb.njit(cache=True)
def _normals(v, f, cos):
    """One normal per corner: the faces round a point are averaged when they meet softer than the crease."""
    m = len(f)
    fn = np.empty((m, 3))
    for i in range(m):
        a, b, c = v[f[i, 0]], v[f[i, 1]], v[f[i, 2]]
        fn[i] = np.cross(b - a, c - a)
    ln = np.sqrt((fn ** 2).sum(1)) + 1e-12
    start = np.zeros(len(v) + 1, np.int64)
    for i in range(m):
        for k in range(3):
            start[f[i, k] + 1] += 1
    start = np.cumsum(start)
    fill, at = start.copy(), np.empty(3 * m, np.int64)
    for i in range(m):
        for k in range(3):
            at[fill[f[i, k]]] = i
            fill[f[i, k]] += 1
    out = np.empty((m, 3, 3))
    for i in range(m):
        for k in range(3):
            s = np.zeros(3)
            for j in at[start[f[i, k]]:start[f[i, k] + 1]]:
                if (fn[i] * fn[j]).sum() >= cos[i] * ln[i] * ln[j]:
                    s += fn[j]
            out[i, k] = s / (np.sqrt((s ** 2).sum()) + 1e-12)
    return out


# ---- the model ---------------------------------------------------------------------------------------------------
class Model:
    def __init__(self, name, seed, region, dab='round'):
        self.name, self.seed, self.dab = name, seed, dab
        self.r = np.random.RandomState(seed)
        self.region = region
        self.shade = rgb(region['shade'])[0]        # the hue that corners and creases sink into
        self.gap = self.shade * .42                 # what shows between stones and under shingles
        self.items, self.part = [], 'Walls'
        self.o, self.B = np.zeros(3), np.eye(3)
        self.lamps = []

    @contextmanager
    def at(self, pos=(0, 0, 0), basis=None):
        o, B = self.o, self.B
        self.o = o + B @ np.asarray(pos, float)
        self.B = B if basis is None else B @ basis
        try:
            yield self
        finally:
            self.o, self.B = o, B

    @contextmanager
    def on(self, part):
        old, self.part = self.part, part
        try:
            yield self
        finally:
            self.part = old

    def u(self, a, b=None):
        return self.r.uniform(-a, a) if b is None else self.r.uniform(a, b)

    def add(self, v, f, c, mat=WASH, uv=None, crease=52, glow=0., scale=.30, n=None, bake=True):
        """v points, f triangles, c one colour, a colour for each point or for each corner. uv the same way, or laid on flat."""
        v = np.asarray(v, float)
        f = np.asarray(f, int).reshape(-1, 3)
        c = np.asarray(c, float)
        if c.ndim == 1:
            c = np.broadcast_to(c, (len(v), 3))
        if c.ndim == 2:
            c = c[f]
        if uv is None:                      # planar, on the side each face looks at, somewhere else for every shape
            t = v[f]
            m = np.abs(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))
            k = m.argmax(1)
            pick = np.array([[2, 1], [0, 2], [0, 1]])[k]
            uv = np.take_along_axis(t, pick[:, None, :].repeat(3, 1), 2) * scale + self.r.rand(2)
        else:
            uv = np.asarray(uv, float)
            if uv.ndim == 2:
                uv = uv[f]
        if n is not None:
            n = np.asarray(n, float) @ self.B.T
            n = n[f] if n.ndim == 2 else n
        w = v @ self.B.T + self.o
        if np.linalg.det(self.B) < 0:
            f, c, uv = f[:, ::-1], c[:, ::-1], uv[:, ::-1]
            n = None if n is None else n[:, ::-1]
        g = np.broadcast_to(np.asarray(glow, float), (len(v),))[f]
        self.items.append((self.part, mat, w, f, np.array(c), np.array(uv), g, math.cos(math.radians(crease)), n, bake))

    # ---- solid shapes --------------------------------------------------------------------------------------------
    def chunk(self, c, size, col, bevel=.09, wob=.05, basis=None, skip='', mat=WASH, tone=0., taper=0., glow=0., lit=None):
        """A block with soft edges, no corner where it should be. taper narrows the top."""
        h = np.asarray(size, float) / 2
        b = np.minimum(bevel, h * .75)
        S = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)], float)
        push = self.r.uniform(-wob, wob, (8, 3))
        push[:, [0, 2]] -= S[:, [0, 2]] * h[[0, 2]] * taper * (S[:, 1:2] + 1) / 2
        v, col3 = [], []
        cols = rgb(col) if isinstance(col, str) else col
        t0 = tone + self.u(.07)
        for i, s in enumerate(S):
            for a in range(3):
                p = s * h
                for k in range(3):
                    if k != a:
                        p[k] -= s[k] * b[k] if np.ndim(b) else s[k] * b
                v.append(p + push[i])
                up = s[1] * (a == 1)
                col3.append(ramp(cols, .42 + .30 * up + .16 * s[1] + t0 - .05 * (a == 0)))
        ix = {tuple(s.astype(int)): i for i, s in enumerate(S)}
        f = []
        quad = lambda a, b, c, d: f.extend(((a, b, c), (a, c, d)))
        name = 'lr', 'db', 'kf'             # left right, down up(b), back front
        for a in range(3):
            for s in (-1, 1):
                if name[a][(s + 1) // 2] in skip:
                    continue
                k, l = (a + 1) % 3, (a + 2) % 3
                q = []
                for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    e = [0, 0, 0]
                    e[a], e[k], e[l] = s, x, y
                    q.append(ix[tuple(e)] * 3 + a)
                quad(*(q if s > 0 else q[::-1]))
        for a in range(3):                  # the edge that runs along a, between the faces k and l
            k, l = (a + 1) % 3, (a + 2) % 3
            for sk in (-1, 1):
                for sl in (-1, 1):
                    if name[k][(sk + 1) // 2] in skip and name[l][(sl + 1) // 2] in skip or ('d' in skip and ((k == 1 and sk < 0) or (l == 1 and sl < 0))):
                        continue
                    e0, e1 = [0, 0, 0], [0, 0, 0]
                    e0[a], e1[a] = -1, 1
                    e0[k] = e1[k] = sk
                    e0[l] = e1[l] = sl
                    i, j = ix[tuple(e0)] * 3, ix[tuple(e1)] * 3
                    q = [i + k, j + k, j + l, i + l]
                    quad(*(q if sk * sl < 0 else q[::-1]))
        for i, s in enumerate(S):
            if 'd' in skip and s[1] < 0:
                continue
            q = [i * 3, i * 3 + 1, i * 3 + 2]
            f.append(q if s.prod() > 0 else q[::-1])
        with self.at(c, basis):
            self.add(v, f, np.array(col3).reshape(-1, 3) if lit is None else lit(np.array(v), np.array(col3).reshape(-1, 3)), mat, glow=glow, crease=70)

    def pillow(self, poly, depth, bevel, col, tone=0., lift=0., mat=WASH, glow=0., crease=70):
        """A stone in a wall: a crooked outline in x and y, its face pushed out along z."""
        p = np.asarray(poly, float)
        k = len(p)
        mid = p.mean(0)
        d = p - mid
        inner = mid + d * np.maximum(.35, 1 - bevel / np.maximum(.05, np.abs(d)))
        z = depth * (1 + self.r.uniform(-.25, .25, k))
        v = np.vstack((np.column_stack((p, np.full(k, lift))), np.column_stack((inner, lift + z))))
        f = [(i, (i + 1) % k, k + (i + 1) % k) for i in range(k)] + [(i, k + (i + 1) % k, k + i) for i in range(k)] + [(k, k + i, k + i + 1) for i in range(1, k - 1)]
        hi = (p[:, 1] - p[:, 1].min()) / max(.05, np.ptp(p[:, 1]))
        t = tone + self.u(.07)
        c = np.vstack((ramp(col, .22 + .42 * hi + t), ramp(col, .46 + .20 * hi + t)))
        self.add(v, f, c, mat, crease=crease, glow=glow)

    def tube(self, pts, radii, col, n=6, m=None, mat=GRAIN, squash=1., wob=.06, cap=True, tone=0., end=None, glow=0., paint=None, crease=80, face=Z):
        """A log, a rope, a pipe: rings along a soft curve. end: colour of the cut faces."""
        p = np.asarray(pts, float)
        rr = np.broadcast_to(np.asarray(radii, float), (len(p),))
        q = bend(np.column_stack((p, rr)), m or max(2, len(p) if len(p) > 2 else 3))
        m = len(q)
        T = unit(np.gradient(q[:, :3], axis=0))
        x = frame(T[0], face)[:, 0]
        a = np.arange(n) * 2 * np.pi / n + self.u(.4)
        hew = 1 + self.r.uniform(-wob, wob, n)
        v, c, uv = [], [], []
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q[:, :3], axis=0), axis=1))]
        t0, g0 = tone + self.u(.06), self.r.rand(2)
        reps = max(1, round(2 * np.pi * rr.mean() * 1.1))
        for i in range(m):
            x = unit(x - T[i] * (x @ T[i]))
            z = np.cross(x, T[i])
            o = np.cos(a)[:, None] * x + np.sin(a)[:, None] * z * squash
            v.append(q[i, :3] + o * q[i, 3] * hew[:, None] * (1 + self.u(wob)))
            c.append(ramp(col, .45 + .30 * (o @ self.B.T)[:, 1] + t0 + self.r.uniform(-.05, .05, n)))
            uv.append(np.column_stack((np.arange(n) / n * reps * .25 + g0[0], np.full(n, s[i] * .28 + g0[1]))))
        v, c, uv = np.vstack(v), np.vstack(c), np.vstack(uv)
        f = []
        for i in range(m - 1):
            for j in range(n):
                k = (j + 1) % n
                A, B, C, D = i * n + j, i * n + k, (i + 1) * n + k, (i + 1) * n + j
                f += [(A, D, C), (A, C, B)]
        F = np.array(f)
        UV = uv[F]
        last = (F % n == 0) & ((F % n == n - 1).any(1)[:, None])        # close the seam round the log
        UV[..., 0] += np.where(last, reps * .25, 0)
        if paint is not None:
            c = paint(v, c)
        self.add(v, F, c, mat, UV, crease, glow)
        if cap:
            for i, sgn in ((0, -1), (m - 1, 1)):
                ring = v[i * n:(i + 1) * n]
                e = ramp(col, .72) if end is None else rgb(end)[0]
                w = np.vstack((ring.mean(0) + T[i] * sgn * .02, ring))
                g = [(0, 1 + j, 1 + (j + 1) % n) if sgn < 0 else (0, 1 + (j + 1) % n, 1 + j) for j in range(n)]
                self.add(w, g, np.vstack((e * .72, np.repeat(e[None] * (1 + self.u(.05)), n, 0))).clip(0, 1), WASH, crease=30, glow=glow)

    def beam(self, a, b, w, d, col, wob=.05, m=3, face=Z, end=None, tone=0., bow=0., mat=GRAIN):
        """A hewn beam from a to b, w wide and d deep, with cut corners and a small bow."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        F = frame(b - a, face)
        L = np.linalg.norm(b - a)
        k = .22
        ring = np.array([(.5, .5 - k), (.5 - k, .5), (-.5 + k, .5), (-.5, .5 - k), (-.5, -.5 + k), (-.5 + k, -.5), (.5 - k, -.5), (.5, -.5 + k)]) if min(w, d) > .16 else \
            np.array([(.5, .5), (-.5, .5), (-.5, -.5), (.5, -.5)])
        n = len(ring)
        v, c, uv = [], [], []
        t0, g0 = tone + self.u(.06), self.r.rand(2)
        side = self.r.uniform(-1, 1, 2)
        for i in range(m):
            t = i / (m - 1)
            off = bow * math.sin(math.pi * t) * side
            sz = 1 + self.r.uniform(-wob, wob, (n, 2)) * 1.4
            q = np.column_stack((ring[:, 0] * w * sz[:, 0] + off[0], np.full(n, t * L), ring[:, 1] * d * sz[:, 1] + off[1]))
            o = np.column_stack((ring[:, 0], np.zeros(n), ring[:, 1])) @ F.T @ self.B.T
            v.append(a + q @ F.T)
            c.append(ramp(col, .46 + .42 * o[:, 1] + t0 + self.r.uniform(-.05, .05, n)))
            uv.append(np.column_stack((np.arange(n) / n * .5 + g0[0], np.full(n, t * L * .3 + g0[1]))))
        v, c, uv = np.vstack(v), np.vstack(c), np.vstack(uv)
        f = []
        for i in range(m - 1):
            for j in range(n):
                k2 = (j + 1) % n
                A, B, C, D = i * n + j, i * n + k2, (i + 1) * n + k2, (i + 1) * n + j
                f += [(A, C, D), (A, B, C)]
        F2 = np.array(f)
        UV = uv[F2]
        UV[..., 0] += np.where((F2 % n == 0) & ((F2 % n == n - 1).any(1)[:, None]), .5, 0)
        t = v[F2]
        out = (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * (t.mean(1) - (a + b) / 2 - ((t.mean(1) - a) @ F[:, 1])[:, None] * F[:, 1] + L / 2 * F[:, 1])).sum(1)
        if out.sum() < 0:
            F2, UV = F2[:, ::-1], UV[:, ::-1]
        self.add(v, F2, c, mat, UV, 60)
        for i, sgn in ((0, -1), (m - 1, 1)):
            q = v[i * n:(i + 1) * n]
            e = (ramp(col, .8) if end is None else rgb(end)[0]) * (1 + self.u(.05))
            g = np.array([(0, j, j + 1) for j in range(1, n - 1)])
            nn = np.cross(q[1] - q[0], q[2] - q[0])
            if (nn @ (F[:, 1] * sgn)) < 0:
                g = g[:, ::-1]
            self.add(q, g, e.clip(0, 1), WASH, crease=30)

    def sheet(self, S, nu, nv, col, mat=WASH, under=None, scale=.3, crease=80, glow=0., flip=False, uv=None, hard=False):
        """A soft surface S(u, v), u and v from 0 to 1. col(u, v, points) or a colour. under: colour of the back, if it has one."""
        U, V = np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1))
        U, V = U.ravel(), V.ravel()
        p = np.asarray(S(U, V), float)
        c = np.asarray(col(U, V, p) if callable(col) else np.broadcast_to(rgb(col)[0] if isinstance(col, str) else col, p.shape))
        i = (np.arange(nv)[:, None] * (nu + 1) + np.arange(nu)).ravel()
        q = np.stack((i, i + 1, i + nu + 2, i + nu + 1), 1)
        a, b = p[q[:, 0]] - p[q[:, 2]], p[q[:, 1]] - p[q[:, 3]]
        long = np.linalg.norm(a, axis=1) > np.linalg.norm(b, axis=1)
        f = np.where(long[:, None], q[:, [0, 1, 3, 1, 2, 3]], q[:, [0, 1, 2, 0, 2, 3]]).reshape(-1, 3)
        if hard:                            # colours stop at the lines of the mesh instead of running into each other
            mid = np.repeat((U[q[:, 0]] + U[q[:, 1]]) / 2, 2)[:, None].repeat(3, 1)
            paint = lambda g, k: np.asarray(g(mid.ravel(), V[k].ravel(), p[k].reshape(-1, 3))).reshape(-1, 3, 3)
            c = paint(col, f)
        if flip:
            f = f[:, ::-1]
            c = c[:, ::-1] if hard else c
        if uv is None:
            uv = np.column_stack((U * np.linalg.norm(p[nu] - p[0]), V * np.linalg.norm(p[-1] - p[nu]))) * scale + self.r.rand(2)
        self.add(p, f, c, mat, uv, crease, glow)
        if under is not None:
            k = np.asarray(under(U, V, p) if callable(under) else np.broadcast_to(rgb(under)[0], p.shape))
            if hard and callable(under):
                k = paint(under, f)[:, ::-1]
            t = p[f]
            g = np.zeros_like(p)
            for j in range(3):
                np.add.at(g, f[:, j], np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))
            self.add(p - unit(g) * .03, f[:, ::-1], k, mat, uv, crease, glow)

    def lathe(self, pos, rows, col, n=12, mat=WASH, cap=True, paint=None, wob=.0, glow=0., crease=60, basis=None):
        """Rings of (radius, height), bottom first. col: ramp along the height."""
        rows = np.asarray(rows, float)
        a = np.arange(n) * 2 * np.pi / n + self.u(.3)
        hew = 1 + self.r.uniform(-wob, wob, (len(rows), n))
        v = np.vstack([np.column_stack((np.cos(a) * r * hew[i], np.full(n, y), np.sin(a) * r * hew[i])) for i, (r, y) in enumerate(rows)])
        c = np.repeat(ramp(col, np.linspace(0, 1, len(rows))), n, 0) if isinstance(col, str) else np.repeat(col, n, 0)
        f = []
        for i in range(len(rows) - 1):
            for j in range(n):
                k = (j + 1) % n
                A, B, C, D = i * n + j, i * n + k, (i + 1) * n + k, (i + 1) * n + j
                f += [(A, D, C), (A, C, B)]
        if cap:
            i = (len(rows) - 1) * n
            f += [(i, i + j + 1, i + j) for j in range(1, n - 1)]
        if paint is not None:
            c = paint(v, c)
        with self.at(pos, basis):
            self.add(v, f, c, mat, glow=glow, crease=crease)

    def blob(self, field, lo, hi, step, triangles, paint, crease=180, mat=WASH, scale=.22):
        """A soft body: the zero surface of field(points), negative inside, thinned to so many triangles."""
        from skimage import measure
        lo, hi = np.asarray(lo, float), np.asarray(hi, float)
        dim = np.ceil((hi - lo) / step).astype(int) + 1
        g = np.stack(np.meshgrid(*[np.arange(d) * step + l for d, l in zip(dim, lo)], indexing='ij'), -1)
        F = field(g.reshape(-1, 3)).reshape(dim)
        v, f, _, _ = measure.marching_cubes(F, 0.)
        v = v * step + lo
        grad = lambda p: unit(np.stack([field(p + d) - field(p - d) for d in np.eye(3) * step * .7], -1))
        t = v[f]
        if (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * grad(t.mean(1))).sum() < 0:
            f = f[:, ::-1]
        v, f = decimate(v, f, triangles)
        n = grad(v)
        self.add(v, f, paint(v, n), mat, crease=crease, scale=scale, n=n)
        return v, f, n

    # ---- brush work ----------------------------------------------------------------------------------------------
    def stroke(self, pts, nrm, width, col, cell=None, lift=.02, m=None, taper=True, glow=0., start=None):
        """One loaded brush stroke that lies on a surface."""
        p = np.asarray(pts, float)
        p = bend(p, m or max(2, len(p)))
        m = len(p)
        nn = unit(np.broadcast_to(np.asarray(nrm, float), p.shape))
        T = unit(np.gradient(p, axis=0))
        width = np.interp(np.linspace(0, 1, m), np.linspace(0, 1, np.size(width)), np.atleast_1d(width))[:, None]
        side = unit(np.cross(nn, T)) * width / 2
        p = p + nn * lift
        k = self.r.randint(4) if cell is None else cell
        e = 1.5 / SIZE
        u = np.linspace((k % 2) * 240 / SIZE + e, (k % 2 + 1) * 240 / SIZE - e, m)
        if start is not None:               # begins with the full brush instead of a dry edge
            u = u[0] + (u[-1] - u[0]) * (start + (1 - start) * np.linspace(0, 1, m))
        else:
            u = u[::-1] if self.r.rand() < .5 else u
        v0, v1 = .5 + (k // 2) * .125 + e, .5 + (k // 2 + 1) * .125 - e
        v = np.stack((p - side, p + side), 1).reshape(-1, 3)
        uv = np.stack((np.stack((u, np.full(m, v0)), -1), np.stack((u, np.full(m, v1)), -1)), 1).reshape(-1, 2)
        i = np.arange(m - 1)[:, None] * 2
        f = (i + np.array([[0, 2, 3, 0, 3, 1]])).reshape(-1, 3)
        c = rgb(col)[0] if isinstance(col, str) else np.asarray(col)
        self.add(v, f, np.repeat(c, 2, 0) if c.ndim == 2 else c, BRUSH, uv, n=np.repeat(nn, 2, 0), glow=glow)

    def dabs(self, p, n, size, col, row=None, tilt=.35, lift=.03, down=None, glow=0., long=1.):
        """Clusters of small brush dabs, one flat card each. down: which way the dabs run, else any way."""
        p, n = np.asarray(p, float), unit(np.asarray(n, float))
        N = len(p)
        if not N:
            return
        nn = unit(n + self.r.normal(size=(N, 3)) * tilt)
        d = self.r.normal(size=(N, 3)) if down is None else np.broadcast_to(np.asarray(down, float), (N, 3)) + self.r.normal(size=(N, 3)) * .25
        d = unit(d - nn * (d * nn).sum(1, keepdims=True))
        a = np.cross(d, nn)
        w = (np.broadcast_to(size, N) * self.r.uniform(.75, 1.25, N))[:, None] / 2
        i = self.r.randint(0, 4, N) + 4 * (self.r.randint(0, 2, N) if row is None else row)
        e = 1.5 / SIZE
        u0, v0 = (i % 4) * .25 + e, (i // 4) * .25 + e
        u1, v1 = u0 + .25 - 2 * e, v0 + .25 - 2 * e
        q = p + n * lift
        v = np.stack((q - a * w - d * w * long, q + a * w - d * w * long, q + a * w + d * w * long, q - a * w + d * w * long), 1).reshape(-1, 3)
        uv = np.stack((np.stack((u0, v0), -1), np.stack((u1, v0), -1), np.stack((u1, v1), -1), np.stack((u0, v1), -1)), 1).reshape(-1, 2)
        f = (np.arange(N)[:, None] * 4 + np.array([[0, 2, 1, 0, 3, 2]])).reshape(-1, 3)
        c = np.broadcast_to(np.asarray(rgb(col)[0] if isinstance(col, str) else col), (N, 3))
        self.add(v, f, np.repeat(c, 4, 0), BRUSH, uv, n=np.repeat(unit(n + .25 * nn), 4, 0), glow=glow)

    def lock(self, top, out, w, h, col, tip):
        """Hanging threads of moss or straw: one card that falls straight down."""
        top, out = np.asarray(top, float), unit(np.asarray(out, float))
        a = np.cross(Y, out)
        k = self.r.randint(4)
        e = 1.5 / SIZE
        u0, u1, v0, v1 = k * 120 / SIZE + e, (k + 1) * 120 / SIZE - e, .75 + e, 1 - e
        v = [top - a * w / 2, top + a * w / 2, top + a * w / 2 - Y * h + out * .04, top - a * w / 2 - Y * h + out * .04]
        c = np.vstack((np.repeat(rgb(col), 2, 0), np.repeat(rgb(tip), 2, 0)))
        self.add(v, [(0, 2, 1), (0, 3, 2)], c, BRUSH, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], n=np.tile(unit(out + .6 * Y), (4, 1)))

    # ---- walls and roofs ------------------------------------------------------------------------------------------
    def coursed(self, face, top, col, height=.5, length=.9, batter=.10, joint=.035, depth=.09, bevel=.10, skew=.10, tone=None, cut=.35, core=None, low=0., inset=.10, glow=0.):
        """Stones on one wall face. top(points) gives the crooked upper edge. Stones never leave the wall tiles."""
        a, b, n, ca, cb, kind = face
        if kind == 'in':                    # inside the stones are larger and quieter
            height, length = height * 1.25, length * 1.35
        L = np.linalg.norm(b - a)
        t = (b - a) / L

        def place(s, y):
            """s along the face from 0 to 1, y height -> point on the leaning face."""
            k = batter * np.asarray(y) / HEAD + inset
            x0, x1 = ca * k, L - cb * k
            x = x0 + (x1 - x0) * np.asarray(s)
            return a + np.multiply.outer(x, t) + np.multiply.outer(np.asarray(y), Y) - np.multiply.outer(k, n)
        H = lambda s: top(place(np.asarray(s, float), np.full(np.shape(s), 1.5)))
        # what shows in the joints
        s = np.linspace(0, 1, max(2, int(L / 1.2) + 1))
        lo, hi = place(s, np.full(len(s), low)), place(s, H(s))
        m = len(s)
        f = [q for i in range(m - 1) for q in ((i, m + i, m + i + 1), (i, m + i + 1, i + 1))]
        P = np.vstack((lo, hi))
        k = np.cross(P[f[0][1]] - P[f[0][0]], P[f[0][2]] - P[f[0][0]])
        self.add(P, f if k @ n > 0 else np.array(f)[:, ::-1], self.gap if core is None else rgb(core)[0], WASH, glow=glow)
        rows = max(1, int(round((float(np.mean(H(s))) - low) / height)))
        edge = np.r_[0, np.cumsum(self.r.uniform(.75, 1.25, rows))]
        edge /= edge[-1]
        wave = [(self.u(.5), self.u(2., 4.), self.u(6.3)) for _ in edge]
        level = lambda i, s: low + (H(s) - low) * np.clip(edge[i] + (0 if i in (0, rows) else skew / max(1, rows) * (wave[i][0] + np.sin(s * wave[i][1] + wave[i][2]))), 0, 1)
        B = frame(Y, n)
        for i in range(rows):
            count = max(1, int(round(L / (length * self.u(.85, 1.15)))))
            x = np.r_[0, np.cumsum(self.r.uniform(.6, 1.4, count))]
            x /= x[-1]
            if count > 1 and i % 2:
                x[1:-1] = (x[1:-1] + self.u(.3) / count).clip(.08, .92)
            lean = self.r.uniform(-.05, .05, count + 1) / L
            lean[[0, -1]] = 0
            for j in range(count):
                g = joint / L
                q = np.array([(x[j] + lean[j] + g, 0), (x[j + 1] + lean[j + 1] - g, 0), (x[j + 1] - lean[j + 1] - g, 1), (x[j] - lean[j] + g, 1)])
                y = np.array([float(np.squeeze(level(i + int(e), s))) for s, e in q]) + np.array([joint, joint, -joint, -joint])
                p = place(q[:, 0], y)
                xy = np.column_stack(((p - a) @ t, p[:, 1]))
                if self.r.rand() < cut:             # knock one corner off
                    k = self.r.randint(4)
                    e = xy[k] + (xy[[k - 1, (k + 1) % 4]] - xy[k]) * self.r.uniform(.18, .35, (2, 1))
                    xy = np.vstack((xy[:k], e, xy[k + 1:]))
                    p = a + np.multiply.outer(xy[:, 0], t) + np.multiply.outer(xy[:, 1], Y) - np.multiply.outer(batter * xy[:, 1] / HEAD + inset, n)
                self._stone(p, n, depth, bevel, col, (0 if tone is None else tone(p.mean(0))))

    def _stone(self, p, n, depth, bevel, col, tone):
        k = len(p)
        mid = p.mean(0)
        d = p - mid
        size = np.linalg.norm(d, axis=1, keepdims=True)
        inner = mid + d * np.maximum(.45, 1 - bevel * 1.3 / size) + n * depth * self.r.uniform(.65, 1., (k, 1))
        v = np.vstack((p, inner))
        f = [q for i in range(k) for q in ((i, (i + 1) % k, k + (i + 1) % k), (i, k + (i + 1) % k, k + i))] + [(k, k + i, k + i + 1) for i in range(1, k - 1)]
        f = np.array(f)
        if np.cross(v[k + 1] - v[k], v[k + 2] - v[k]) @ n < 0:
            f = f[:, ::-1]
        hi = (p[:, 1] - p[:, 1].min()) / max(.05, np.ptp(p[:, 1]))
        t = tone + self.u(.09)
        self.add(v, f, np.vstack((ramp(col, .15 + .50 * hi + t), ramp(col, .40 + .24 * hi + t))), WASH, crease=70)

    def caps(self, plan, top, col, thick=.22, length=1.0, over=.0, wob=.05, batter=.10, tone=None, bevel=.09, skip=lambda r, c: False):
        """Flat stones along the top of the wall, laid along each run of wall tiles."""
        W = plan.wall
        done = np.zeros_like(W)
        runs = []
        for r in range(plan.h):
            c = 0
            while c < plan.w:
                e = c
                while e < plan.w and W[r, e]:
                    e += 1
                if e - c >= 2:
                    runs.append((r, c, e, 0))
                    done[r, c:e] = True
                c = max(e, c + 1)
        for c in range(plan.w):
            r = 0
            while r < plan.h:
                e = r
                while e < plan.h and W[e, c] and not done[e, c]:
                    e += 1
                if e > r:
                    runs.append((c, r, e, 1))
                r = max(e, r + 1)
        for line, i, j, down in runs:
            n = max(1, int(round((j - i) / length)))
            x = np.r_[0, np.cumsum(self.r.uniform(.75, 1.25, n))]
            x = i + (j - i) * x / x[-1]
            for q0, q1 in zip(x[:-1], x[1:]):
                mid, L = (q0 + q1) / 2, q1 - q0
                r, c = (mid, line + .5) if down else (line + .5, mid)
                if skip(int(r), int(c)):
                    continue
                p = np.array([c - plan.w / 2, 0, r - plan.h / 2])
                h = float(top(p[None])[0])
                k = 1 - 2 * batter * .8 + over
                # stay on the wall tiles at the open ends of a run
                e0, e1 = (batter * .8 if q0 == i else 0), (batter * .8 if q1 == j else 0)
                shift = (e0 - e1) / 2
                L -= e0 + e1 + .03
                p = p + (np.array([0, 0, shift]) if down else np.array([shift, 0, 0]))
                size = (k, thick, L) if down else (L, thick, k)
                self.chunk((p[0], h - thick / 2 + self.u(.03), p[2]), size, col, bevel, wob, rot('y', self.u(1.5)) @ rot('x', self.u(1.5)) @ rot('z', self.u(1.5)), 'd', tone=0 if tone is None else tone(p))

    def shingles(self, S, rows, cols, col, shape='round', thick=.045, over=1.45, gap=.02, tone=None, jitter=1., miss=0., base=None, width=1., edge=.16, lift=.0, start=0, glow=None, fold=0., fine=.34, sink=0.):
        """A roof skin on S(u, v): v 0 at the eave, 1 at the ridge. Every shingle is its own small slab."""
        self.sheet(lambda u, v: np.asarray(S(u, v)) - [0, .05 + sink, 0], max(4, int(cols * fine)), max(3, rows // 2), self.gap if base is None else base, WASH, flip=self._turned(S))
        k = {'round': [(-.5, 1), (-.5, .30), (-.28, .06), (0, 0), (.28, .06), (.5, .30), (.5, 1)],
             'spade': [(-.36, 1), (-.5, .62), (-.44, .28), (0, -.10), (.44, .28), (.5, .62), (.36, 1)],
             'slab': [(-.5, 1), (-.5, .04), (.5, 0), (.5, 1)],
             'cut': [(-.5, 1), (-.5, .16), (-.34, 0), (.34, 0), (.5, .16), (.5, 1)]}[shape]
        k = np.array(k, float)
        e = 1e-3
        for i in range(start, rows):
            v0, v1 = i / rows, (i + over) / rows
            m = cols + (i % 2)
            x = np.r_[0, np.cumsum(self.r.uniform(.84, 1.16, m))]
            x /= x[-1]
            for j in range(m):
                if self.r.rand() < miss:
                    continue
                w = (x[j + 1] - x[j]) - gap / cols
                uc = (x[j] + x[j + 1]) / 2
                drop = self.u(.13) * jitter
                slant = self.u(.10) * jitter
                uu = np.clip(uc + k[:, 0] * w * width, 0, 1)
                vv = v0 + (v1 - v0) * (k[:, 1] + drop / over + slant * k[:, 0])
                vv = np.clip(vv, -.04, 1)
                p = np.asarray(S(uu, vv), float)
                c0 = np.array([[uc, (v0 + v1) / 2]])
                a, b, c = (np.asarray(S(np.array([q[0]]), np.array([q[1]])), float)[0] for q in ((uc, v0 + .3 / rows), (min(1, uc + e), v0 + .3 / rows), (uc, v0 + .3 / rows + e)))
                n = unit(np.cross(b - a, c - a))
                n = n if n[1] > 0 else -n
                rise = thick * (1.9 - 1.3 * np.clip(k[:, 1], 0, 1))[:, None] * (1 + self.u(.35) * jitter)
                topp = p + n * (rise + lift)
                low = p + n * lift * .5
                q = len(k)
                V = np.vstack((topp, low[1:-1], topp[1:-1]))
                f = [(0, g, g + 1) for g in range(1, q - 1)]
                if fold:                    # beaten along the middle, like a blade
                    V = np.vstack((V, (topp[0] + topp[-1]) / 2 + n * fold))
                    V[q // 2] += n * fold * .6
                    f = [(len(V) - 1, g, g + 1) for g in range(q - 1)]
                r0, r1 = q, q + (q - 2)
                f2 = [t for g in range(q - 3) for t in ((r1 + g, r0 + g, r0 + g + 1), (r1 + g, r0 + g + 1, r1 + g + 1))]
                f = np.array(f + f2)
                if np.cross(topp[2] - topp[0], topp[4 if q > 4 else 3] - topp[0]) @ n < 0:
                    f = f[:, ::-1]
                t0 = (0 if tone is None else tone(p.mean(0))) + self.r.normal() * .085
                g = np.clip(k[:, 1], 0, 1)
                c1 = ramp(col, .60 - .34 * g + t0)
                rim = ramp(col, np.full(q - 2, .60 + edge + t0))
                C = np.vstack((c1, ramp(col, np.full(q - 2, .12 + t0)), rim))
                if fold:
                    C = np.vstack((C, ramp(col, [.30 + t0])))
                    C = C[f]
                    C[:q // 2] = (C[:q // 2] * 1.10 + .035).clip(0, 1)
                    C[q // 2:q - 1] *= .80
                self.add(V, f, C, WASH, crease=40 if not fold else 12,
                         glow=0. if glow is None else glow(p.mean(0)))

    @staticmethod
    def _turned(S):
        a, b, c = (np.asarray(S(np.array([u]), np.array([v])), float)[0] for u, v in ((.5, .4), (.6, .4), (.5, .5)))
        return np.cross(b - a, c - a)[1] < 0

    def lamp(self, pos, col, reach):
        """A light for the game to place: where it sits, its colour, how far it reaches."""
        self.lamps.append((self.o + self.B @ np.asarray(pos, float), rgb(col)[0], reach))

    # ---- finishing -------------------------------------------------------------------------------------------------
    def count(self):
        n = {}
        for it in self.items:
            n[it[0]] = n.get(it[0], 0) + len(it[3])
        return n

    def finish(self, path, wash=.055, foot=.35, ao=.80):
        """Bakes soft shade into the paint and writes the GLB."""
        import bpy                                      # noqa: F401  (brings mathutils)
        from mathutils.bvhtree import BVHTree
        parts = [p for p in ('Walls', 'Roof', 'Floor') if any(i[0] == p for i in self.items)]
        soup = {}
        for p in parts:
            tri = np.concatenate([i[2][i[3]] for i in self.items if i[0] == p and i[1] != BRUSH and i[9]])
            soup[p] = tri
        ground = np.array([[[-20, 0, -20], [20, 0, 20], [20, 0, -20]], [[-20, 0, -20], [-20, 0, 20], [20, 0, 20]]], float) - [0, .01, 0]

        def tree(names):
            t = np.concatenate([soup[n] for n in names if n in soup] + [ground])
            return BVHTree.FromPolygons(t.reshape(-1, 3).tolist(), np.arange(3 * len(t)).reshape(-1, 3).tolist())
        low = [p for p in ('Walls', 'Floor') if p in soup]
        trees = dict(Walls=tree(low), Floor=tree(low), Roof=tree(['Roof', 'Walls']))
        g = np.random.RandomState(3)
        k = np.arange(20) + .5                          # even directions over a half dome
        ph, ct = np.pi * (1 + 5 ** .5) * k, np.sqrt(1 - k / 20 * .96)
        dome = np.column_stack((np.cos(ph) * np.sqrt(1 - ct ** 2), ct, np.sin(ph) * np.sqrt(1 - ct ** 2)))
        out = []
        for p in parts:
            prims = []
            for mat in (GRAIN, WASH, BRUSH):
                it = [i for i in self.items if i[0] == p and i[1] == mat]
                if not it:
                    continue
                off = np.cumsum([0] + [len(i[2]) for i in it])
                v = np.concatenate([i[2] for i in it])
                f = np.concatenate([i[3] + o for i, o in zip(it, off)])
                c = np.concatenate([i[4] for i in it])
                uv = np.concatenate([i[5] for i in it])
                gl = np.concatenate([i[6] for i in it])
                cos = np.concatenate([np.full(len(i[3]), i[7]) for i in it])
                n = _normals(v, f, cos)
                at = 0
                for i in it:
                    if i[8] is not None:
                        n[at:at + len(i[3])] = i[8]
                    at += len(i[3])
                area = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1)
                keep = area > 1e-7
                f, c, uv, gl, n = f[keep], c[keep], uv[keep], gl[keep], n[keep]
                row = np.column_stack((v[f].reshape(-1, 3), n.reshape(-1, 3), uv.reshape(-1, 2), c.reshape(-1, 3), gl.reshape(-1)))
                row, ix = np.unique(np.round(row, 4), axis=0, return_inverse=True)
                q, m = row[:, :3], unit(row[:, 3:6])
                cc, glow = row[:, 8:11], row[:, 11:12]
                # soft shade: how much sky a point sees, near things count most
                key, first, back = np.unique(np.round(np.column_stack((q, m)), 2), axis=0, return_index=True, return_inverse=True)
                sky = np.empty(len(first))
                bvh = trees[p]
                for j, i0 in enumerate(first):
                    B = frame(m[i0])
                    o = q[i0] + m[i0] * .035
                    s = 0.
                    for d in dome @ B.T:
                        hit = bvh.ray_cast(o.tolist(), d.tolist(), 1.7)[3]
                        s += 1 if hit is None else min(1, hit / 1.7) ** .8
                    sky[j] = s / len(dome)
                sky = sky[back.reshape(-1)]
                if mat == BRUSH:
                    sky = .5 + .5 * sky
                dim = ease(.95, .12, sky)[:, None] * ao
                big = noise(q, self.seed + 1, .7, 2)[:, None]
                cc = cc * (1 + wash * big + wash * .5 * noise(q, self.seed + 2, 2.1, 2)[:, None])
                drift = (cc.max(1) / .35).clip(0, 1)[:, None]                                             # near black it would read as blue
                cc = cc + np.array([.018, .0, -.022]) * drift * noise(q, self.seed + 3, .5, 2)[:, None]  # warm here, cool there
                if p == 'Walls':
                    dim = np.maximum(dim, foot * ease(.55, .0, q[:, 1:2]))
                deep = cc * .42 + self.shade * .20
                cc = np.where(glow > .5, row[:, 8:11], cc * (1 - dim) + deep * dim)
                prims.append(((q, m, row[:, 6:8], cc.clip(0, 1), ix.reshape(-1, 3), 1 - glow[:, 0]), mat))
            out.append((p, prims))
        used = sorted({m for _, pr in out for _, m in pr})
        images = {GRAIN: ('Grain', lambda: bark_texture(self.seed), False), WASH: ('Wash', lambda: wash_texture(self.seed), False),
                  BRUSH: ('Brush', lambda: brush_atlas(self.dab, self.seed), True)}
        write_glb(Path(path), self.name, [(p, [(a, used.index(m)) for a, m in pr]) for p, pr in out], [(images[m][0], images[m][1](), images[m][2]) for m in used], self.lamps)
        n = {p: sum(len(a[4]) for a, _ in pr) for p, pr in out}
        print(f'{Path(path).name}: {sum(n.values())} triangles', n, f'{Path(path).stat().st_size / 1e6:.1f} MB')


def write_glb(path, name, meshes, materials, lamps=()):
    """Like the tree kit's writer, with two additions: COLOR_0 alpha 0 means the paint shines by itself, and lamps are empty nodes."""
    blob, views, acc = bytearray(), [], []

    def view(b, target=None):
        while len(blob) % 4:
            blob.append(0)
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=len(b), **({'target': target} if target else {})))
        blob.extend(b)
        return len(views) - 1

    def accessor(a, kind, comp, target=34962, **kw):
        acc.append(dict(bufferView=view(a.tobytes(), target), componentType=comp, count=len(a), type=kind, **kw))
        return len(acc) - 1
    nodes, gm = [], []
    for mname, prims in meshes:
        out = []
        for (v, n, uv, c, f, a), mat in prims:
            col = np.round(np.column_stack([linear(c), a]) * 65535).astype('<u2')
            v = v.astype('<f4')
            out.append(dict(attributes=dict(POSITION=accessor(v, 'VEC3', 5126, min=v.min(0).astype(float).tolist(), max=v.max(0).astype(float).tolist()),
                                            NORMAL=accessor(n.astype('<f4'), 'VEC3', 5126), TEXCOORD_0=accessor(uv.astype('<f4'), 'VEC2', 5126),
                                            COLOR_0=accessor(col, 'VEC4', 5123, normalized=True)),
                            indices=accessor(f.astype('<u4').ravel(), 'SCALAR', 5125, 34963), material=mat))
        gm.append(dict(name=mname, primitives=out))
        nodes.append(dict(name=mname, mesh=len(gm) - 1))
    for i, (p, c, reach) in enumerate(lamps):
        nodes.append(dict(name=f'Lamp{i + 1}', translation=[round(float(x), 3) for x in p], extras=dict(colour=[round(float(x), 3) for x in c], reach=reach)))
    images, textures, mats = [], [], []
    for mname, img, clip in materials:
        images.append(dict(name=mname, mimeType='image/png', bufferView=view(png(img if clip else img[..., :3]))))
        textures.append(dict(source=len(images) - 1, sampler=0))
        m = dict(name=mname, pbrMetallicRoughness=dict(baseColorTexture=dict(index=len(textures) - 1), metallicFactor=0., roughnessFactor=1.),
                 doubleSided=clip, extensions=dict(KHR_materials_unlit={}))
        if clip:
            m.update(alphaMode='MASK', alphaCutoff=.5)
        mats.append(m)
    nodes.append(dict(name=name, children=list(range(len(nodes)))))
    while len(blob) % 4:
        blob.append(0)
    doc = dict(asset=dict(version='2.0', generator='RogueHalla art/buildings'), extensionsUsed=['KHR_materials_unlit'], scene=0,
               scenes=[dict(nodes=[len(nodes) - 1])], nodes=nodes, meshes=gm, materials=mats, images=images, textures=textures,
               samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)], accessors=acc, bufferViews=views, buffers=[dict(byteLength=len(blob))])
    js = json.dumps(doc, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    total = 12 + 8 + len(js) + 8 + len(blob)
    path.write_bytes(struct.pack('<4sII', b'glTF', 2, total) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(blob), b'BIN\0') + bytes(blob))
