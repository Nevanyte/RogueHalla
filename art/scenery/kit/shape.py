"""Shapes for small scenery: soft clay, planks, cloth, rope, jars, flat paint and brush strokes. All colour lives in the vertices.

Y is up, +Z is the front, 1 unit = 1 tile. Colours are sRGB from 0 to 1. The same numbers come out on every run.
Stands on the kit of art/bog-tree (noise, splines, tubes, mesh thinning).
"""
import math
import sys
from pathlib import Path

import numpy as np
from scipy import ndimage
from skimage import measure

sys.path[:0] = [str(Path(__file__).resolve().parents[2] / 'bog-tree' / 'kit'), str(Path(__file__).resolve().parent)]
from colours import ANSWER, INK, SUNWARD, toward
from paint import mix, ramp, rgb
from wood import decimate, ease, noise, spline, tube_mesh, unit

KNEE = .62
_region = ['frost']


def col(h):
    return rgb(h)[0] if isinstance(h, str) else np.asarray(h, float)


def tint(c, k):
    """k > 0 into the region's sun, k < 0 into its shade."""
    return toward(_region[0], c, k)


def tones4(region, base):
    """Shade to sun in four steps, for wash()."""
    return np.stack([toward(region, base, -.72), toward(region, base, -.30), col(base), toward(region, base, .5)])


def turned(yaw=0., pitch=0., roll=0.):
    """Degrees. Roll about z first, then pitch about x, then yaw about y. Columns are the new axes."""
    a, b, c = np.radians([yaw, pitch, roll])
    Y = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
    X = np.array([[1, 0, 0], [0, math.cos(b), -math.sin(b)], [0, math.sin(b), math.cos(b)]])
    Z = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return Y @ X @ Z


def smin(a, b, k):
    e = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - e * e * k * .25


# ---- clay: a distance field, fused and meshed -----------------------------------------------------------------------
class Clay:
    def __init__(self, h=.03, k=.06, rough=(0., 1., 0)):
        self.h, self.k, self.rough, self.ops, self.lo, self.hi = h, k, rough, [], np.full(3, 9.), np.full(3, -9.)

    def _op(self, fn, lo, hi, k, sign):
        self.ops.append((fn, max(1e-4, self.k if k is None else k), sign))
        if sign > 0:
            self.lo, self.hi = np.minimum(self.lo, lo), np.maximum(self.hi, hi)
        return self

    def ball(self, c, r, k=None, turn=None, sign=1):
        c, r = np.asarray(c, float), np.broadcast_to(np.asarray(r, float), 3)
        R = np.eye(3) if turn is None else turned(*turn)

        def fn(p):
            q = (p - c) @ R
            a, b = np.linalg.norm(q / r, axis=1), np.linalg.norm(q / r ** 2, axis=1)
            return np.where(b < 1e-6, -r.min(), a * (a - 1) / np.maximum(b, 1e-6))
        return self._op(fn, c - r.max(), c + r.max(), k, sign)

    def limb(self, a, b, ra, rb=None, k=None, sign=1, flat=None):
        """A tapered capsule. flat: squeezes it along z."""
        a, b, rb = np.asarray(a, float), np.asarray(b, float), ra if rb is None else rb
        d = b - a

        def fn(p):
            t = np.clip((p - a) @ d / max(1e-9, d @ d), 0, 1)
            q = p - a - t[:, None] * d
            if flat:
                q = q * [1, 1, 1 / flat]
            return (np.linalg.norm(q, axis=1) - ra - (rb - ra) * t) * (flat or 1)
        m = max(ra, rb)
        return self._op(fn, np.minimum(a, b) - m, np.maximum(a, b) + m, k, sign)

    def block(self, c, half, round=.03, turn=None, k=None, sign=1):
        c, half = np.asarray(c, float), np.asarray(half, float)
        R = np.eye(3) if turn is None else turned(*turn)

        def fn(p):
            q = np.abs((p - c) @ R) - (half - round)
            return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - round
        s = np.abs(R) @ half
        return self._op(fn, c - s, c + s, k, sign)

    def cut(self, point, normal, k=.02):
        """Takes away the side the normal points to."""
        n, p0 = unit(np.asarray(normal, float)), np.asarray(point, float)
        return self._op(lambda p: -((p - p0) @ n), None, None, k, -1)

    def build(self, low=-.04):
        lo = self.lo - 4 * self.h
        lo[1] = max(lo[1], low - 2 * self.h)
        dim = np.ceil((self.hi + 4 * self.h - lo) / self.h).astype(int) + 1
        ax = [lo[i] + self.h * np.arange(dim[i]) for i in range(3)]
        P = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
        F = None
        for fn, k, sign in self.ops:
            d = fn(P)
            F = d if F is None else (smin(F, d, k) if sign > 0 else -smin(-F, d, k))
        amp, freq, seed = self.rough
        if amp:
            F = F + amp * noise(P, seed, freq, 2)
        F = np.maximum(F, low - P[:, 1])
        self.F, self.o, self.low = F.reshape(dim).astype('f4'), lo, low
        self.near = ndimage.gaussian_filter(self.F, .05 / self.h, mode='nearest')
        self.far = ndimage.gaussian_filter(self.F, .14 / self.h, mode='nearest')
        v, f, _, _ = measure.marching_cubes(self.F, 0.)
        v = v * self.h + self.o
        c = v[f]
        if (np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]) * self.grad(c.mean(1))).sum() < 0:
            f = f[:, ::-1]
        keep = ~(v[f][:, :, 1] < low + .6 * self.h).all(1)
        self.full = v, f[keep]
        return self

    def at(self, G, p):
        return ndimage.map_coordinates(G, ((p - self.o) / self.h).T, order=1, mode='nearest')

    def grad(self, p, e=None):
        e = e or self.h * 1.2
        return unit(np.stack([self.at(self.F, p + d) - self.at(self.F, p - d) for d in np.eye(3) * e], -1))

    def crest(self, p):
        """1 on ridges and corners, -1 in creases."""
        return np.clip(self.at(self.near, p) / .05 * 1.8, -1, 1), np.clip(self.at(self.far, p) / .14 * 1.6, -1, 1)

    def tone(self, p, n, seed=0, base=.44, up=.24, ridge=.26, broad=.12, stain=.08, freq=3.):
        """How light the paint is, 0 to 1: pale on top and on ridges, dark in creases."""
        a, b = self.crest(p)
        return base + up * n[:, 1] + ridge * a + broad * b + stain * noise(p, seed + 5, freq, 2)


def clip(v, f, m):
    """The part of a mesh where m > 0, cut cleanly along m = 0."""
    v, m, out, extra, seen = np.asarray(v, float), np.asarray(m, float), [], [], {}

    def edge(a, b):
        key = (a, b) if a < b else (b, a)
        if key not in seen:
            t = m[a] / (m[a] - m[b])
            seen[key] = len(v) + len(extra)
            extra.append(v[a] + (v[b] - v[a]) * t)
        return seen[key]
    s = m > 0
    k = s[f].sum(1)
    out = f[k == 3].tolist()
    for t in f[k == 1]:
        i = int(np.argmax(s[t]))
        a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]
        out.append((a, edge(a, b), edge(a, c)))
    for t in f[k == 2]:
        i = int(np.argmin(s[t]))
        a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]
        p, q = edge(a, b), edge(a, c)
        out += [(p, b, c), (p, c, q)]
    V = np.vstack([v] + ([np.array(extra)] if extra else []))
    M = np.r_[m, np.zeros(len(extra))]
    f = np.array(out, int).reshape(-1, 3)
    used, inv = np.unique(f, return_inverse=True)
    return V[used], inv.reshape(-1, 3), M[used]


# ---- a piece: a bag of coloured triangles ---------------------------------------------------------------------------
class Piece:
    def __init__(self, region, name, seed=0, tall=False, sides=(1.22, 1.17, 1.10)):
        """sides: how much brighter upright faces are painted. The camera sees them from their shaded side, so they need it."""
        _region[0] = self.region = region
        self.name, self.seed, self.tall, self.sides, self.w = name, seed, tall, np.array(sides), {}
        self.v, self.n, self.c, self.f, self.count = [], [], [], [], 0
        self.r = np.random.RandomState(seed)

    def add(self, v, n, c, f):
        v = np.asarray(v, float)
        c = np.broadcast_to(col(c), v.shape)
        self.v.append(v); self.n.append(unit(np.broadcast_to(np.asarray(n, float), v.shape))); self.c.append(c)
        self.f.append(np.asarray(f, int).reshape(-1, 3) + self.count)
        self.count += len(v)
        return self

    def mark(self):
        return len(self.v)

    def calm(self, since, k=.3):
        """Less contact shade on everything added after mark(): for things that melt into the ground."""
        for i in range(since, len(self.v)):
            self.w[i] = k
        return self

    def move(self, since, by=(0, 0, 0), turn=None, about=(0, 0, 0), size=1.):
        """Turns and shifts everything added after mark()."""
        R = np.eye(3) if turn is None else turned(*turn)
        for i in range(since, len(self.v)):
            self.v[i] = (self.v[i] - about) @ R.T * size + about + np.asarray(by, float)
            self.n[i] = self.n[i] @ R.T
        return self

    # soft bodies
    def clay(self, clay, triangles, paint):
        """paint(p, n) gives the colour of each vertex."""
        if not hasattr(clay, 'F'):
            clay.build()
        v, f = decimate(*clay.full, triangles)
        n = clay.grad(v)
        return self.add(v, n, self.breathe(v, paint(v, n)), f)

    def breathe(self, v, c, amount=.035):
        """Warm and cool drift inside one colour, as a brush leaves it."""
        t = noise(v, self.seed + 21, 3.1, 2)[:, None]
        return c * (1 + amount * t * np.array([1., .1, -1.]))

    def skin(self, clay, where, triangles, paint, lift=.02, rim=.006):
        """A second, thick coat on the clay where where(p, n) > 0: snow, moss, a patch. Its edge is crisp."""
        v, f = clay.full
        v, f, m = clip(v, f, where(v, clay.grad(v)))
        if not len(f):
            return self
        n = clay.grad(v)
        v = v + n * (rim + (lift - rim) * ease(0, .22, m))[:, None]
        v, f = decimate(v, f, triangles)
        n = clay.grad(v)
        return self.add(v, n, paint(v, n), f)

    def line(self, clay, pts, width, colour, lift=.012, bow=.6, n=5):
        """A brush stroke that lies on the clay: pts are pulled onto its surface."""
        q = np.asarray(pts, float)
        t = np.linspace(0, len(q) - 1, n)
        q = np.column_stack([np.interp(t, np.arange(len(q)), q[:, a]) for a in range(3)])
        for _ in range(6):
            q = q - clay.grad(q) * clay.at(clay.F, q)[:, None] * .9
        return self.stroke(q, clay.grad(q), width, colour, lift, bow=bow)

    # hard bodies
    def plank(self, c, half, turn=None, tone='6b4c3e 9a7458 cfae8c', bevel=.02, jitter=.35, skip='-y', grain=1, seed=None, edge=.9, fade=.10, ink=None):
        """A hewn board with pale worn edges. skip: faces nobody sees ('-y' is the underside)."""
        r = np.random.RandomState(self.r.randint(1 << 30) if seed is None else seed)
        half = np.asarray(half, float)
        R = np.eye(3) if turn is None else turned(*turn)
        b = np.minimum(bevel, half * .45)
        signs = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float)
        wob = r.uniform(-1, 1, (8, 3)) * bevel * jitter
        P = np.empty((8, 3, 3))
        for a in range(3):
            q = signs * (half - b)
            q[:, a] = signs[:, a] * half[a]
            P[:, a] = q + wob
        idx = {tuple(s): i for i, s in enumerate(signs.astype(int).tolist())}
        axis = int(np.argmax(half))
        tones = rgb(tone) if isinstance(tone, str) else tone
        hide = {('xyz'.index(s[1]), -1 if s[0] == '-' else 1) for s in skip.split()}
        body = r.uniform(-.05, .05)
        V, N, C, F = [], [], [], []

        def poly(pts, ns, cs):
            i = len(V)
            V.extend(pts); N.extend(ns); C.extend(cs)
            F.extend([(i, i + j, i + j + 1) for j in range(1, len(pts) - 1)])
        world = lambda q: q @ R.T
        for a in range(3):
            for s in (-1, 1):
                if (a, s) in hide:
                    continue
                e = np.zeros(3); e[a] = s
                w = world(e)
                o = [x for x in range(3) if x != a]
                ring = []
                for u, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    q = [0, 0, 0]; q[a] = s; q[o[0]] = u; q[o[1]] = t
                    ring.append(idx[tuple(q)])
                lev = .42 + .30 * w[1] + .08 * w[0] * -1 + body - (.10 if a == axis else 0)
                cs = [ramp(tones, np.array([lev + r.uniform(-fade, fade)]))[0] for _ in ring]
                poly([P[i, a] for i in ring], [w] * 4, cs)
        for a in range(3):
            for b2 in range(a + 1, 3):
                k = 3 - a - b2
                for s in (-1, 1):
                    for t in (-1, 1):
                        if (a, s) in hide or (b2, t) in hide:
                            continue
                        q0 = [0, 0, 0]; q0[a] = s; q0[b2] = t
                        q1 = list(q0)
                        q0[k], q1[k] = -1, 1
                        i, j = idx[tuple(q0)], idx[tuple(q1)]
                        ea, eb = np.zeros(3), np.zeros(3)
                        ea[a], eb[b2] = s, t
                        wa, wb = world(ea), world(eb)
                        m = unit(wa + wb)
                        lev = .60 + .34 * m[1] + (edge - .9)
                        cs = [ramp(tones, np.array([lev + r.uniform(-.06, .10)]))[0] for _ in range(2)]
                        poly([P[i, a], P[j, a], P[j, b2], P[i, b2]], [wa, wa, wb, wb], [cs[0], cs[1], cs[1], cs[0]])
        for i, s in enumerate(signs.astype(int)):
            if any((a, s[a]) in hide for a in range(3)):
                continue
            poly([P[i, 0], P[i, 1], P[i, 2]], [world(np.eye(3)[a] * s[a]) for a in range(3)], [ramp(tones, np.array([.85]))[0]] * 3)
        self.add(np.array(V) @ R.T + c, np.array(N), np.array(C), F)
        # grain: a few dark strokes along the upper face
        if grain:
            nrm = [np.array([0, 1., 0]) @ R, np.array([0, 0, 1.]) @ R]
            for g in range(grain):
                local = nrm[0] if g % 3 != 2 else nrm[1]
                a = int(np.argmax(np.abs(local) - (np.arange(3) == axis) * 9))
                s = 1 if local[a] > 0 else -1
                o = 3 - a - axis
                L = half[axis] * r.uniform(.35, .75)
                mid = r.uniform(-1, 1) * (half[axis] - L) * .8
                off = r.uniform(-.6, .6) * (half[o] - b[o])
                t = np.linspace(-1, 1, 4)
                q = np.zeros((4, 3))
                q[:, axis] = mid + L * t
                q[:, o] = off + half[o] * .12 * np.sin(t * 2 + r.uniform(0, 6))
                q[:, a] = s * (half[a] + .004)
                e = np.zeros(3); e[a] = s
                self.stroke(q @ R.T + c, world(e), min(.022, half[o] * .35), tones[0] * .82 if ink is None else col(ink))
        return self

    def stroke(self, pts, normal, width, colour, lift=0., tip=.0, bow=.6):
        """One brush stroke: pointed at both ends, thick in the middle."""
        P = np.asarray(pts, float)
        n = unit(np.broadcast_to(np.asarray(normal, float), P.shape))
        T = unit(np.gradient(P, axis=0))
        side = unit(np.cross(n, T))
        t = np.linspace(0, 1, len(P))
        w = np.maximum(tip, np.sin(np.pi * t) ** bow)[:, None] * width / 2
        P = P + n * lift
        V, N, C, F, c = [P[0]], [n[0]], [], [], col(colour)
        for i in range(1, len(P) - 1):
            V += [P[i] - side[i] * w[i], P[i] + side[i] * w[i]]
            N += [n[i], n[i]]
        V.append(P[-1]); N.append(n[-1])
        m = len(P) - 2
        F.append((0, 1, 2))
        for i in range(m - 1):
            a = 1 + 2 * i
            F += [(a, a + 2, a + 3), (a, a + 3, a + 1)]
        F.append((2 * m - 1, 2 * m + 1, 2 * m))
        return self.add(V, N, np.broadcast_to(c, (len(V), 3)) if c.ndim == 1 else c, F)

    def rope(self, pts, thick, tone='6f5b4a b79f7e', sides=5, step=.09, wiggle=0., caps=True, twist=True):
        """A tube through (x, y, z) or (x, y, z, radius) rows; two tones wound round it."""
        p = np.asarray(pts, float)
        if p.shape[1] == 3:
            p = np.column_stack([p, np.full(len(p), thick)])
        P = spline(p, step)
        if wiggle:
            P[:, :3] += wiggle * np.stack([noise(P[:, :3], self.seed + i, 3., 1) for i in range(3)], -1)
        v, n, f, row, ang, _ = tube_mesh(P, sides)
        k = np.arange(len(v)) % sides
        t = .52 + .30 * n[:, 1] + (.20 * (((row + k) % 2) * 2 - 1) if twist else .08 * noise(v, self.seed + 3, 4., 1))
        self.add(v, n, ramp(tone, t), f)
        if caps:
            for e, s in ((0, -1), (len(P) - 1, 1)):
                ring = v[e * sides:(e + 1) * sides]
                d = unit((P[e] - P[e - s])[:3])
                F = [(0, i, i + 1) for i in range(1, sides - 1)]
                self.add(ring, d, ramp(tone, np.full(sides, .78)), F)
        return self

    def lathe(self, rows, sides=12, at=(0, 0, 0), turn=None, squash=1., seam=0., shade=.10):
        """rows: (radius, height, colour) from the foot up. Colours change crisply where two rows share a height and radius."""
        a = np.arange(sides) * 2 * np.pi / sides + seam
        ring = np.column_stack([np.cos(a), np.zeros(sides), np.sin(a) * squash])
        R = np.eye(3) if turn is None else turned(*turn)
        rad, y = np.array([[r[0], r[1]] for r in rows]).T
        V, N, C, F = [], [], [], []
        for i in range(len(rows)):
            lo, hi = max(0, i - 1), min(len(rows) - 1, i + 1)
            if i + 1 < len(rows) and rad[i] == rad[i + 1] and y[i] == y[i + 1]:
                hi = i
            if i and rad[i] == rad[i - 1] and y[i] == y[i - 1]:
                lo = i
            slope = np.array([y[hi] - y[lo], -(rad[hi] - rad[lo])])
            slope = slope / max(1e-9, np.linalg.norm(slope))
            V.append(ring * max(rad[i], 1e-4) + [0, y[i], 0])
            nn = ring * [1, 0, 1 / squash] * slope[0] + [0, slope[1], 0]
            N.append(nn)
            C.append(col(rows[i][2]) * (1 + shade * np.sin(a * 2 + i)[:, None] * .4) - shade * .25 * (ring[:, 0:1] * .5 + .5))
        for i in range(len(rows) - 1):
            if rad[i] == rad[i + 1] and y[i] == y[i + 1]:
                continue
            for j in range(sides):
                k = (j + 1) % sides
                p, q, s, t = i * sides + j, i * sides + k, (i + 1) * sides + j, (i + 1) * sides + k
                if rad[i] > 1e-3:
                    F.append((p, s, q))
                if rad[i + 1] > 1e-3:
                    F.append((q, s, t))
        return self.add(np.concatenate(V) @ R.T + at, np.concatenate(N) @ R.T, np.clip(np.concatenate(C), 0, 1), F)

    def sheet(self, fn, nu, nv, paint, flip=False, crisp=False):
        """Cloth: fn(u, v) gives the points, paint(u, v, n) the colours. crisp: every cell keeps one flat colour."""
        U, V = np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1), indexing='ij')
        P = np.asarray(fn(U, V), float)
        n = np.cross(np.gradient(P, axis=1), np.gradient(P, axis=0))
        n = unit(n) * (-1 if flip else 1)
        i = np.arange((nu + 1) * (nv + 1)).reshape(nu + 1, nv + 1)
        a, b, c, d = i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel()
        if crisp:
            q = np.stack([a, b, c, d], 1)
            Uc, Vc = (U[:-1, :-1] + .5 / nu).ravel(), (V[:-1, :-1] + .5 / nv).ravel()
            C = np.repeat(np.asarray(paint(Uc, Vc, n[:-1, :-1].reshape(-1, 3))), 4, 0)
            k = np.arange(len(q))[:, None] * 4
            return self.add(P.reshape(-1, 3)[q].reshape(-1, 3), n.reshape(-1, 3)[q].reshape(-1, 3), C, (k + [[0, 1, 2, 0, 2, 3]]).reshape(-1, 3))
        C = np.asarray(paint(U.ravel(), V.ravel(), n.reshape(-1, 3)))
        return self.add(P.reshape(-1, 3), n.reshape(-1, 3), C, np.stack([a, b, c, a, c, d], 1).reshape(-1, 3))

    # large plain planes
    def light(self, n):
        """-1 to 1: how far a face is turned to the sun of the region."""
        b, reach = SUNWARD[self.region]
        b = math.radians(b)
        return unit(np.asarray(n, float)) @ unit(np.array([-math.cos(b) * reach, 1., -math.sin(b) * reach]))

    def wash(self, base, v, n, foot=.22, high=None, contrast=.42, level=.52):
        """Calm paint for a large plane: lighter to the sun, darker to the ground, one slow drift."""
        t = tones4(self.region, base)
        y = v[:, 1] / max(1e-6, (high or max(v[:, 1].max(), 1e-3)))
        return ramp(t, level + contrast * self.light(n) - foot * (1 - np.clip(y, 0, 1)) ** 1.6 + .05 * noise(v, self.seed + 9, 1.3, 1))

    def loft(self, rings, sides, paint, fold=0., folds=5, phase=0., seam=0., cap=True, start=False):
        """A body through rings (x, y, z, rx, rz, fold weight). Returns at(t, a, out): a point of its surface and the way out."""
        R = np.asarray(rings, float)
        if R.shape[1] == 5:
            R = np.column_stack([R, np.linspace(1, 0, len(R))])

        def at(t, a, out=0.):
            t, a = np.broadcast_arrays(np.asarray(t, float), np.asarray(a, float))
            q = [np.interp(t, np.arange(len(R)), R[:, k]) for k in range(6)]
            f = 1 + fold * q[5] * np.cos(folds * a + phase)
            P = np.stack([q[0] + np.cos(a) * q[3] * f, q[1], q[2] + np.sin(a) * q[4] * f], -1)
            N = unit(np.stack([np.cos(a) / np.maximum(q[3], .01), 0 * a, np.sin(a) / np.maximum(q[4], .01)], -1))
            return P + N * out, N
        a = seam + np.arange(sides) * 2 * np.pi / sides
        T_, A = np.meshgrid(np.arange(len(R), dtype=float), a, indexing='ij')
        P, _ = at(T_, A)
        du = np.gradient(P, axis=0)
        dv = np.roll(P, -1, 1) - np.roll(P, 1, 1)
        N = unit(np.cross(du, dv))
        out = P - R[:, None, :3]
        N *= np.sign((N * out).sum(-1).sum() + 1e-9)
        n = len(R)
        F = []
        for i in range(n - 1):
            for j in range(sides):
                k = (j + 1) % sides
                F += [(i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k), (i * sides + j, (i + 1) * sides + k, i * sides + k)]
        v, nn = P.reshape(-1, 3), N.reshape(-1, 3)
        self.add(v, nn, paint(v, nn), F)
        for on, i, s in ((cap, n - 1, 1), (start, 0, -1)):
            if on:
                ring = P[i]
                ax = unit(R[i, :3] - R[i - s, :3])
                q = np.vstack([R[i, :3] + ax * .02, ring])
                nq = np.vstack([unit(ax + N[i].mean(0)), unit(ax * .25 + N[i])])
                self.add(q, nq, paint(q, nq), [(0, 1 + (j + 1) % sides, 1 + j) for j in range(sides)])
        return at

    def slab(self, outline, thick, paint, bevel=.015, side=None):
        """A flat stone or board: outline (x, y) seen from the front, standing at z = 0. The back is left out."""
        O = np.asarray(outline, float)
        n = len(O)
        if (O[:, 0] * np.roll(O[:, 1], -1) - np.roll(O[:, 0], -1) * O[:, 1]).sum() < 0:
            O = O[::-1]
        e = unit(np.column_stack([np.roll(O, -1, 0) - O, np.zeros(n)]))
        out = np.column_stack([e[:, 1], -e[:, 0]])
        o = unit(np.column_stack([out + np.roll(out, 1, 0), np.zeros(n)]))[:, :2]
        I = O - o * bevel
        mid = I.mean(0)
        z = thick / 2
        three = lambda q, zz: np.column_stack([q, np.full(len(q), zz)])
        F0 = np.vstack([[*mid, z], three(I, z)])
        n0 = np.tile([0, 0, 1.], (n + 1, 1))
        self.add(F0, n0, paint(F0, n0), [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)])
        o3 = np.column_stack([o, np.zeros(n)])
        for a, b, za, zb, na, nb in ((I, O, z, z - bevel, o3 * .4 + [0, 0, 1.], o3 + [0, 0, .5]), (O, O, z - bevel, -z, o3, o3)):
            V, N = np.vstack([three(a, za), three(b, zb)]), np.vstack([unit(na), unit(nb)])
            self.add(V, N, (side or paint)(V, N), [q for j in range(n) for q in ((j, n + j, n + (j + 1) % n), (j, n + (j + 1) % n, (j + 1) % n))])
        return self

    # ink
    def ink(self, pts, normal, width, seed=0, colour=None, into=None, dry=3, lift=.006, steps=6, swell=.16, start=.12, soft_in=False):
        """One loaded brush stroke: a quick swell, a dark core, then it runs dry and splits into hairs."""
        r = np.random.RandomState(self.seed * 131 + seed)
        P = np.asarray(pts, float)
        N = np.broadcast_to(np.asarray(normal, float), P.shape)
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        s = s / s[-1]
        t = np.linspace(0, 1, 25)
        if len(P) > 2:
            from scipy.interpolate import PchipInterpolator
            C = PchipInterpolator(s, P)(t)
        else:
            C = P[0] + (P[-1] - P[0]) * t[:, None]
        Nn = unit(np.column_stack([np.interp(t, s, N[:, k]) for k in range(3)]))
        T_ = unit(np.gradient(C, axis=0))
        S = unit(np.cross(Nn, T_))
        at = lambda x, off=0.: np.column_stack([np.interp(x, t, (C + Nn * lift)[:, k]) for k in range(3)]) + np.column_stack([np.interp(x, t, S[:, k]) for k in range(3)]) * np.reshape(off, (-1, 1))
        nn = lambda x: np.column_stack([np.interp(x, t, Nn[:, k]) for k in range(3)])
        w = lambda x: width / 2 * np.minimum(1, start + (1 - start) * (x / swell) ** .6) * (1 - .62 * x ** 1.4)
        core = col(INK[self.region] if colour is None else colour)
        pale = core if into is None else core + (col(into) - core) * .5
        end = r.uniform(.68, .80) if dry else 1.
        x = np.linspace(0, end, steps)
        jl, jr = 1 + r.uniform(-.16, .16, steps), 1 + r.uniform(-.16, .16, steps)
        taper = np.ones(steps) if dry else np.r_[np.ones(steps - 1), 0]
        L, R_ = at(x, -w(x) * jl * taper), at(x, w(x) * jr * taper)
        V = np.empty((2 * steps, 3)); V[0::2], V[1::2] = L, R_
        F = [q for i in range(steps - 1) for q in ((2 * i, 2 * i + 2, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 1))]
        c = np.repeat((core + (pale - core) * (np.clip(x - .5, 0, 1) * 1.2)[:, None]), 2, 0)
        if soft_in and into is not None:
            c[:2] = core + (col(into) - core) * .8
        self.add(V, np.repeat(nn(x), 2, 0), c, F)
        for j in range(dry):
            o = ((j + .5) / dry * 2 - 1) * .86
            a, b = end - r.uniform(.0, .10), min(1., end + r.uniform(.45, 1.) * (1 - end) + .02)
            q = np.array([a, (a * .55 + b * .45), b])
            h = w(np.array([end]))[0]
            wide = h / dry * r.uniform(.7, 1.15)
            A = at(q, np.full(3, o * h))
            B = at(q[1:2], [o * h + wide])[0]
            D = at(q[1:2], [o * h - wide])[0]
            self.add([A[0] - (B - D) * .4, A[0] + (B - D) * .4, D, B, A[2]], nn(q)[[0, 0, 1, 1, 2]], pale, [(0, 2, 3), (0, 3, 1), (2, 4, 3)])
        return self

    def crack(self, a, b, normal, width, seed=0, colour=None, fork=True, lift=.006):
        """A split in stone or board: a broken line, wide where it starts, a hair where it ends."""
        r = np.random.RandomState(self.seed * 173 + seed)
        a, b, n = np.asarray(a, float), np.asarray(b, float), unit(np.asarray(normal, float))
        L = np.linalg.norm(b - a)
        side = unit(np.cross(n, (b - a) / L))
        c = col(INK[self.region] if colour is None else colour)

        def run(a, b, w, k):
            t = np.linspace(0, 1, k + 1)
            t[1:-1] += r.uniform(-.25, .25, k - 1) / k
            off = np.r_[0, np.cumsum(r.uniform(-1, 1, k - 1)) * .5, r.uniform(-.6, .6)] * L * .045
            q = a + (b - a) * t[:, None] + side * off[:, None] + n * lift
            h = w / 2 * (1 - t) ** .8 * np.r_[1, r.uniform(.65, 1.25, k)]
            V = np.empty((2 * k + 1, 3))
            V[0::2], V[1::2] = q - side * h[:, None], (q + side * h[:, None])[:-1]
            F = [f for i in range(k - 1) for f in ((2 * i, 2 * i + 2, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 1))] + [(2 * k - 2, 2 * k, 2 * k - 1)]
            self.add(V, n, c, F)
            return q - n * lift
        q = run(a, b, width, 5)
        if fork:
            s = 1 if r.rand() < .5 else -1
            run(q[2], q[2] + (b - a) * .30 + side * s * L * .22, width * .5, 2)
        return self

    def fringe(self, x0, x1, at, long, seed, tone, step=.055, normal=(0, .5, .87), gaps=.25, back=.05, out=.03):
        """Moss that has grown over an edge: one ragged curtain, bright on top and dark at its tips. at(x) gives the edge."""
        r = np.random.RandomState(self.seed * 59 + seed)
        n = max(3, int((x1 - x0) / step))
        x = np.linspace(x0, x1, n + 1)
        x[1:-1] += r.uniform(-.42, .42, n - 1) * (x1 - x0) / n
        big = np.interp(x, np.linspace(x0, x1, max(4, n // 4)), r.uniform(-gaps, 1, max(4, n // 4)))
        L = long * np.clip(big, 0, 1) * r.choice([.35, .6, .85, 1.3], n + 1)
        e = np.array([at(u) for u in x], float)
        N = np.broadcast_to(np.asarray(normal, float), (n + 1, 3))
        lev = .62 + .16 * big + r.uniform(-.06, .06, n + 1)
        A = e + np.column_stack([np.zeros(n + 1), np.full(n + 1, .012), -back * r.uniform(.15, 1.1, n + 1)])
        B = e + [0, .010, out * .6]
        C = e + np.column_stack([r.uniform(-.3, .3, n + 1) * step, -L, np.full(n + 1, out)])
        V = np.vstack([A, B, C])
        col_ = np.vstack([ramp(tone, lev + .02), ramp(tone, lev + .10), ramp(tone, lev - .42)])
        F = []
        for j in range(n):
            if L[j] + L[j + 1] < long * .06:
                continue
            F += [(j, n + 1 + j, n + 2 + j), (j, n + 2 + j, j + 1)]
            if j % 2:
                F += [(n + 1 + j, 2 * n + 2 + j, n + 2 + j)]
            else:
                F += [(n + 1 + j, 2 * n + 3 + j, n + 2 + j)]
        if F:
            m = self.mark()
            self.add(V, np.vstack([N * [1, 1, .4], N, N]), col_, F)
            self.calm(m, .5)
        return self

    def ink_on(self, clay, pts, width, seed=0, **k):
        """An ink stroke pulled onto a clay."""
        q = np.asarray(pts, float)
        u = np.linspace(0, len(q) - 1, 9)
        q = np.column_stack([np.interp(u, np.arange(len(q)), q[:, a]) for a in range(3)])
        for _ in range(6):
            q = q - clay.grad(q) * clay.at(clay.F, q)[:, None] * .9
        return self.ink(q, clay.grad(q), width, seed, **{'lift': .012, **k})

    def blade(self, x, z, high, lean, width, tone, y=0., back=0., bend=1.8, normal=(-.25, .75, .6)):
        """One long blade of grass, bent over by the wind. lean: how far its tip is carried to +x."""
        t = np.array([0, .42, .78, 1.])
        q = np.column_stack([x + lean * t ** bend, y + high * (t - .28 * (lean / max(high, .01)) ** 2 * t ** 3), z + back * t ** bend])
        w = np.array([.55, 1., .6]) * width / 2
        d = unit(np.gradient(q, axis=0))
        s = unit(np.cross([0, .78, .626], d))
        V = [q[0] - s[0] * w[0], q[0] + s[0] * w[0], q[1] - s[1] * w[1], q[1] + s[1] * w[1], q[2] - s[2] * w[2], q[2] + s[2] * w[2], q[3]]
        return self.add(V, normal, ramp(tone, np.array([.04, .04, .42, .50, .76, .84, 1.])), [(0, 3, 1), (0, 2, 3), (2, 5, 3), (2, 4, 5), (4, 6, 5)])

    def twig(self, pts, width, tone, normal=(0, .78, .626)):
        """A flat branch end: broad where it leaves the bough, then a point."""
        P = np.asarray(pts, float)
        n = len(P)
        s = unit(np.cross(normal, unit(np.gradient(P, axis=0))))
        w = width / 2 * (1 - np.linspace(0, 1, n) ** 1.3)[:, None]
        V = np.empty((2 * n - 1, 3)); V[0:-1:2], V[1::2], V[-1] = (P - s * w)[:-1], (P + s * w)[:-1], P[-1]
        F = [q for i in range(n - 2) for q in ((2 * i, 2 * i + 2, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 1))] + [(2 * n - 4, 2 * n - 2, 2 * n - 3)]
        return self.add(V, normal, tone, F)

    def grass(self, x0, x1, z, count, high, tone, seed=0, lean=.8, width=.035, deep=.10):
        """A run of long grass in one sweep of wind."""
        r = np.random.RandomState(self.seed * 17 + seed)
        m = self.mark()
        for k in range(count):
            x = x0 + (x1 - x0) * (k + r.uniform(.1, .9)) / count
            h = high * r.uniform(.6, 1.1)
            self.blade(x, z + r.uniform(-deep, deep), h, h * lean * (1 + .35 * np.sin(x * 2.1 + seed)) * r.uniform(.8, 1.2), width * r.uniform(.7, 1.2), tone, back=r.uniform(-.03, .05))
        return self.calm(m, .5)

    # paint on the ground
    def drag(self, a, b, width, colour, into, seed=0, y=.012, dry=4, bow=0.):
        """A broad dry brush stroke on the ground, from a to b (x, z)."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        m = (a + b) / 2 + np.array([-(b - a)[1], (b - a)[0]]) * bow
        self.ink([(a[0], y, a[1]), (m[0], y, m[1]), (b[0], y, b[1])], (0, 1, 0), width, seed, colour, into, dry, 0., 8, .12, .22, True)
        r = np.random.RandomState(seed + 7)          # the brush was already dry where it touched down
        d = unit(np.append(b - a, 0))[:2]
        s = np.array([-d[1], d[0]])
        c = col(colour) * .25 + col(into) * .75
        for j in range(dry):
            o = ((j + .5) / dry * 2 - 1) * width * .25
            h, L = width * .30 / dry * r.uniform(.7, 1.1), width * r.uniform(.6, 2.2)
            e = np.linalg.norm(b - a) * .10
            q = [a + d * e + s * (o - h), a + d * e + s * (o + h), a - d * L + s * o]
            self.add([(u, y, w) for u, w in q], (0, 1, 0), c, [(0, 1, 2)])
        return self

    def pool(self, x, z, rx, rz, inner, outer, y=.014, sides=18, wob=.10, seed=0, turn=0., rings=2, soft=.7):
        """A flat blot with a brushed edge."""
        r = np.random.RandomState(self.seed * 77 + seed)
        a = np.arange(sides) * 2 * np.pi / sides
        w = 1 + wob * (np.sin(a * 2 + r.uniform(0, 6)) * .6 + np.sin(a * 3 + r.uniform(0, 6)) * .5 + r.uniform(-.7, .7, sides))
        q = np.column_stack([np.cos(a) * w * rx, np.zeros(sides), np.sin(a) * w * rz]) @ turned(turn).T
        o = np.array([x, y, z])
        V, C = [o[None]], [col(inner)[None]]
        for k in range(1, rings + 1):
            t = k / rings
            V.append(o + q * (t if k == rings else t * soft / (rings - 1) * (rings - 1)))
            C.append(np.repeat((col(inner) + (col(outer) - col(inner)) * (k == rings))[None], sides, 0))
        F = [(0, 1 + (j + 1) % sides, 1 + j) for j in range(sides)]
        for k in range(rings - 1):
            p = 1 + k * sides
            for j in range(sides):
                m = (j + 1) % sides
                F += [(p + j, p + m, p + sides + m), (p + j, p + sides + m, p + sides + j)]
        return self.add(np.concatenate(V), (0, 1, 0), np.concatenate(C), F)

    def mound(self, spots, triangles, paint, h=.045, k=.10, rough=(.012, 2.6, 8), flat=1.):
        """Low heaps with thin edges that run out into the ground. spots: (x, z, half width, half depth, height)."""
        b = Clay(h, k, rough)
        for x, z, w, d, top in spots:
            deep = top * 1.6 * flat
            g = 1 / math.sqrt(1 - (deep / (deep + top)) ** 2)
            b.ball((x, -deep, z), (w * g, deep + top, d * g))
        b.build(-.015)
        m = self.mark()
        self.clay(b, triangles, paint)
        self.calm(m, .25)
        return b

    def lay_flat(self, since, k=.6):
        """Bends the light on everything added after mark() towards flat ground, so that its edge disappears."""
        for i in range(since, len(self.n)):
            self.n[i] = unit(self.n[i] * (1 - k) + np.array([0, k, 0]))
        return self

    def strip(self, pts, wide, inner, outer, y=.013):
        """A track pressed into the ground; both ends fade into the colour outer."""
        P = np.asarray(pts, float)
        n = len(P)
        T_ = unit(np.gradient(P, axis=0))
        side = np.column_stack([-T_[:, 1], T_[:, 0]]) * wide / 2
        t = np.sin(np.pi * np.linspace(0, 1, n)) ** .5
        c = col(outer) + (col(inner) - col(outer)) * t[:, None]
        rim = col(outer) + (col(inner) - col(outer)) * t[:, None] * .45
        V = np.stack([np.column_stack([q[:, 0], np.full(n, y), q[:, 1]]) for q in (P - side, P - side * .5, P + side * .5, P + side)], 1).reshape(-1, 3)
        C = np.stack([rim, c, c, rim], 1).reshape(-1, 3)
        return self.add(V, (0, 1, 0), C, [q for i in range(n - 1) for j in range(3) for q in ((4 * i + j, 4 * i + j + 1, 4 * i + j + 5), (4 * i + j, 4 * i + j + 5, 4 * i + j + 4))])

    def shape(self, pts, colour, y=None, normal=(0, 1, 0), edge=None):
        """A flat polygon as a fan from its middle. edge: another colour for the rim."""
        P = np.asarray(pts, float)
        if P.shape[1] == 2:
            P = np.column_stack([P[:, 0], np.full(len(P), .014 if y is None else y), P[:, 1]])
        c = col(colour)
        C = np.vstack([c[None], np.repeat((c if edge is None else col(edge))[None], len(P), 0)])
        return self.add(np.vstack([P.mean(0), P]), normal, C, [(0, 1 + (i + 1) % len(P), 1 + i) for i in range(len(P))])

    def foot(self, x, z, way, colour, size=.24, y=.018, left=False, heel=True):
        """One footprint: a sole and a heel. way: degrees, 0 walks to +x."""
        s = 1 if left else -1
        sole = np.array([(1.02, .02), (.93, .22), (.70, .33), (.42, .32), (.14, .22), (.0, .13), (.0, -.13), (.20, -.18), (.55, -.25), (.86, -.21)]) * [1, s]
        back = np.array([(-.07, .16), (-.30, .20), (-.50, .10), (-.50, -.08), (-.30, -.19), (-.07, -.15)]) * [1, s]
        a = math.radians(way)
        M = np.array([[math.cos(a), math.sin(a)], [-math.sin(a), math.cos(a)]])
        for q in (sole, back) if heel else (sole,):
            q = q * size * .62 @ M + [x, z]
            self.shape(q, colour, y)
        return self

    # ---- the end --------------------------------------------------------------------------------------------------
    def done(self, shade=.80, reach=.55, rays=56):
        """Joins everything and paints soft contact shade into the colours."""
        import bpy  # noqa: F401  (brings mathutils)
        from mathutils.bvhtree import BVHTree
        v, n, c, f = [np.concatenate(a) for a in (self.v, self.n, self.c, self.f)]
        g = np.array([[-20, 0, -20], [20, 0, -20], [20, 0, 20], [-20, 0, 20.]])
        bvh = BVHTree.FromPolygons(np.vstack([v, g]).tolist(), f.tolist() + [[len(v), len(v) + 1, len(v) + 2], [len(v), len(v) + 2, len(v) + 3]])
        i = np.arange(rays) + .5
        z = np.sqrt(1 - i / rays)
        th = i * 2.399963
        d = np.column_stack([np.sqrt(1 - z * z) * np.cos(th), np.sqrt(1 - z * z) * np.sin(th), z])
        a = unit(np.cross(n, np.where(np.abs(n[:, :1]) < .7, [[1., 0, 0]], [[0, 1., 0]])))
        b = np.cross(n, a)
        occ = np.zeros(len(v))
        for k in range(len(v)):
            o = v[k] + n[k] * .012
            o[1] = max(o[1], .004)
            for q in d @ np.stack([a[k], b[k], n[k]]):
                hit = bvh.ray_cast(o.tolist(), q.tolist(), reach)
                if hit[0] is not None:
                    occ[k] += 1 - hit[3] / reach
        w = np.concatenate([np.full(len(a), self.w.get(i, 1.)) for i, a in enumerate(self.v)])
        occ = (np.clip(occ / rays * 1.25, 0, 1) * w)[:, None] * shade
        c = c * (1 + (self.sides - 1) * ((1 - np.abs(n[:, 1])) * w)[:, None])
        c = c * ANSWER.get(self.region, (1, 1, 1))
        c = c / np.maximum(1, c.max(1, keepdims=True))      # keep the hue where the paint is already full
        c = np.clip(c + (np.array([toward(self.region, q, -1) for q in c]) - c) * occ, 0, 1)
        self.mesh = v, n, c, f
        return self

    def report(self):
        v, _, _, f = self.mesh
        lo, hi = v.min(0), v.max(0)
        return f'{self.name:<18} {len(f):>5} triangles, {hi[0] - lo[0]:.2f} x {hi[2] - lo[2]:.2f}, {hi[1]:.2f} high' + ('  (at walls only)' if self.tall else '' if hi[1] <= KNEE else '  TOO HIGH')
