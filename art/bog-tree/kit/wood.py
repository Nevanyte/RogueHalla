"""Wood: every trunk, root and limb is a tapered chain in one distance field, fused, cut to the tile plan and meshed.

Y is up, +Z is the front, 1 unit = 1 tile, the origin is the middle of the 29 x 29 plan. Same numbers on every run.
"""
import math
from pathlib import Path

import numba as nb
import numpy as np
from scipy import ndimage
from skimage import measure

ROOT = Path(__file__).resolve().parents[3]
PLAN_FILE = ROOT / 'crates/rh-sim/src/mapgen/landmarks/signature/bog.txt'
PLAN = [r for r in PLAN_FILE.read_text().splitlines() if r and r[0] != ';']
WALL = np.array([[c in 'Tr' for c in r] for r in PLAN])
HALF = 14.5
FINE = 16
H = .15
LO = np.array([-15., -.75, -15.])
DIM = (200, 150, 200)
HEAD, CLEAR = 1.8, 6.          # head height; nothing thick below CLEAR away from the wall tiles


# ---- small maths -------------------------------------------------------------------------------------------------
def unit(v):
    return v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))


def ease(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(p, seed, freq=1., octaves=3):
    """Smooth, cheap and repeatable: warped sines, about -1 to 1."""
    r = np.random.RandomState(seed)
    out, amp, f, tot = 0., 1., freq, 0.
    for _ in range(octaves):
        for _ in range(3):
            a, b = r.normal(size=3), r.normal(size=3)
            out = out + amp * np.sin(p @ (a * f) + r.uniform(0, 6.283) + 1.4 * np.sin(p @ (b * f * .8) + r.uniform(0, 6.283))) / 3
        tot += amp
        amp, f = amp * .55, f * 2.1
    return out / tot * 1.7


def spline(pts, step=.35):
    """Catmull-Rom through (x, y, z, radius) rows, resampled to even steps."""
    p = np.asarray(pts, float)
    if len(p) == 2:
        p = np.vstack((p[0], (p[0] + p[1]) / 2, p[1]))
    q = np.vstack((2 * p[0] - p[1], p, 2 * p[-1] - p[-2]))
    out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.vstack(out + [p[-1:]])
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(out[:, :3], axis=0), axis=1))]
    n = max(3, int(math.ceil(s[-1] / step)) + 1)
    even = np.linspace(0, s[-1], n)
    res = np.column_stack([np.interp(even, s, out[:, i]) for i in range(4)])
    res[:, 3] = np.maximum(res[:, 3], .02)
    return res


def wander(P, amount, seed, freq=.55):
    """An old limb is never straight: push the middle of a chain sideways, the ends stay put."""
    r = np.random.RandomState(seed)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P[:, :3], axis=0), axis=1))]
    fade = np.minimum(1, np.minimum(s, s[-1] - s) / max(1e-6, .25 * s[-1]))
    for a in range(3):
        k = freq * r.uniform(.7, 1.4)
        P[:, a] += amount * fade * (np.sin(k * s * 2 + r.uniform(0, 6.3)) + .5 * np.sin(k * s * 4.3 + r.uniform(0, 6.3))) * (.6 if a == 1 else 1)
    return P


# ---- the tile plan -----------------------------------------------------------------------------------------------
def _plan_field():
    m = np.pad(np.kron(WALL, np.ones((FINE, FINE))), 3 * FINE)
    edge = (ndimage.distance_transform_edt(m) - ndimage.distance_transform_edt(1 - m)) / FINE
    soft = ndimage.gaussian_filter(m, .50 * FINE) > .5
    smooth = (ndimage.distance_transform_edt(soft) - ndimage.distance_transform_edt(~soft)) / FINE
    return np.minimum(edge - .07, smooth - .02).astype('f4')


PLAN_FIELD = _plan_field()


def inside(x, z):
    """Tiles to the edge of the wall tiles, positive inside. Corners are rounded inward only."""
    q = [np.atleast_1d((np.asarray(a, float) + HALF + 3) * FINE - .5) for a in (z, x)]
    d = ndimage.map_coordinates(PLAN_FIELD, q, order=1, mode='nearest')
    return d if np.ndim(x) else float(d[0])


def is_wall(x, z):
    i = np.floor(np.asarray(x) + HALF).astype(int)
    j = np.floor(np.asarray(z) + HALF).astype(int)
    ok = (i >= 0) & (i < 29) & (j >= 0) & (j < 29)
    return ok & WALL[np.clip(j, 0, 28), np.clip(i, 0, 28)]


# ---- the field ---------------------------------------------------------------------------------------------------
@nb.njit(parallel=True, cache=True)
def _chain(D, lo, h, P, U, V, S, amp, lobes, ph, twist, fin, pad):
    nx, ny, nz = D.shape
    n = len(P)
    for iy in nb.prange(ny):
        y = lo[1] + iy * h
        for s in range(n - 1):
            ra, rb = P[s, 3], P[s + 1, 3]
            m = max(ra, rb) * 1.3 + pad + fin * 3.
            if y > max(P[s, 1], P[s + 1, 1]) + m:
                continue
            if fin == 0. and y < min(P[s, 1], P[s + 1, 1]) - m:
                continue
            x0 = max(0, int((min(P[s, 0], P[s + 1, 0]) - m - lo[0]) / h))
            x1 = min(nx, int((max(P[s, 0], P[s + 1, 0]) + m - lo[0]) / h) + 2)
            z0 = max(0, int((min(P[s, 2], P[s + 1, 2]) - m - lo[2]) / h))
            z1 = min(nz, int((max(P[s, 2], P[s + 1, 2]) + m - lo[2]) / h) + 2)
            ax, ay, az = P[s, 0], P[s, 1], P[s, 2]
            bx, by, bz = P[s + 1, 0] - ax, P[s + 1, 1] - ay, P[s + 1, 2] - az
            bb = bx * bx + bz * bz if fin > 0. else bx * bx + by * by + bz * bz
            bb = max(bb, 1e-9)
            for ix in range(x0, x1):
                qx = lo[0] + ix * h - ax
                for iz in range(z0, z1):
                    qz = lo[2] + iz * h - az
                    qy = y - ay
                    if fin > 0.:
                        t = (qx * bx + qz * bz) / bb
                    else:
                        t = (qx * bx + qy * by + qz * bz) / bb
                    t = min(1., max(0., t))
                    wx, wy, wz = qx - t * bx, qy - t * by, qz - t * bz
                    r = ra + (rb - ra) * t
                    if fin > 0.:
                        if wy < 0.:
                            r += fin * min(-wy, 3.)
                            wy = 0.
                    d = math.sqrt(wx * wx + wy * wy + wz * wz)
                    a = amp[s] + (amp[s + 1] - amp[s]) * t
                    if a > 0. and d > 1e-6:
                        cu = wx * (U[s, 0] + (U[s + 1, 0] - U[s, 0]) * t) + wy * (U[s, 1] + (U[s + 1, 1] - U[s, 1]) * t) + wz * (U[s, 2] + (U[s + 1, 2] - U[s, 2]) * t)
                        cv = wx * (V[s, 0] + (V[s + 1, 0] - V[s, 0]) * t) + wy * (V[s, 1] + (V[s + 1, 1] - V[s, 1]) * t) + wz * (V[s, 2] + (V[s + 1, 2] - V[s, 2]) * t)
                        th = math.atan2(cv, cu)
                        ss = S[s] + (S[s + 1] - S[s]) * t
                        q = th + twist * ss + .30 * math.sin(2 * th + ph + .21 * ss) + .16 * math.sin(3 * th + 2.1 * ph - .3 * ss)
                        g = abs(math.sin(.5 * lobes * q + ph)) ** .75
                        g2 = abs(math.sin(.5 * (2 * lobes + 1) * (th + twist * ss) + 1.7 * ph))
                        r *= 1. + a * (g - .62) + .3 * a * (g2 - .62)
                    d -= r
                    if d < D[ix, iy, iz]:
                        D[ix, iy, iz] = d


@nb.njit(parallel=True, cache=True)
def _join(F, D, x0, y0, z0, k, sign):
    """Polynomial smooth union (sign 1) or smooth cut (sign -1) of D into F."""
    a, b, c = D.shape
    for i in nb.prange(a):
        for j in range(b):
            for l in range(c):
                d = D[i, j, l]
                f = F[x0 + i, y0 + j, z0 + l]
                if sign > 0:
                    if d > f + k:
                        continue
                    e = max(k - abs(f - d), 0.) / k
                    F[x0 + i, y0 + j, z0 + l] = min(f, d) - e * e * k * .25
                else:
                    d = -d
                    if d < f - k:
                        continue
                    e = max(k - abs(f - d), 0.) / k
                    F[x0 + i, y0 + j, z0 + l] = max(f, d) + e * e * k * .25


@nb.njit(parallel=True, cache=True)
def _nearest(p, A, B, RA, RB, SA, SB, cid):
    n = len(p)
    out = np.empty((n, 3))
    who = np.empty(n, nb.int64)
    for i in nb.prange(n):
        best = 1e9
        for s in range(len(A)):
            b = B[s] - A[s]
            q = p[i] - A[s]
            t = (q[0] * b[0] + q[1] * b[1] + q[2] * b[2]) / max(1e-9, b[0] * b[0] + b[1] * b[1] + b[2] * b[2])
            t = min(1., max(0., t))
            w = q - t * b
            d = math.sqrt(w[0] * w[0] + w[1] * w[1] + w[2] * w[2]) - RA[s] - (RB[s] - RA[s]) * t
            if d < best:
                best = d
                who[i] = s
                out[i, 0] = t
                out[i, 1] = SA[s] + (SB[s] - SA[s]) * t
                out[i, 2] = d
    return who, out


def frames(P):
    T = unit(np.gradient(P[:, :3], axis=0))
    U = np.zeros_like(T)
    u = np.array([1., 0, 0]) if abs(T[0, 0]) < .8 else np.array([0, 0, 1.])
    for i, t in enumerate(T):
        u = u - t * (u @ t)
        u /= max(1e-9, np.linalg.norm(u))
        U[i] = u
    return T, U, np.cross(T, U)


class Wood:
    def __init__(self):
        self.chains, self.cuts, self.tubes = [], [], []
        self.batter = .52       # tiles that the wood steps back from the edge of the plan by two tiles up

    def add(self, pts, k=.45, flute=.0, lobes=7, twist=.1, fin=0., seed=0, wiggle=0., guide=True, step=.35):
        """One tapered chain of (x, y, z, radius). fin > 0 makes a wall that stands on the ground, like a buttress."""
        P = spline(pts, step)
        if wiggle:
            P = wander(P, wiggle, seed)
        T, U, V = frames(P)
        S = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P[:, :3], axis=0), axis=1))]
        fl = np.full(len(P), float(flute)) if np.isscalar(flute) else np.interp(np.linspace(0, 1, len(P)), np.linspace(0, 1, len(flute)), flute)
        self.chains.append(dict(P=P, T=T, U=U, V=V, S=S, amp=fl, lobes=lobes, ph=(seed * 1.37) % 6.283, twist=twist, fin=float(fin), k=k, guide=guide))
        return P

    def toes(self, seed, skip=()):
        """Root fingers on the edge tiles of the trunk disc, so that its outline is roots and not steps."""
        r = np.random.RandomState(seed)
        for i, (x, z) in enumerate(((-1.05, 5.25), (.15, 5.35), (1.2, 5.2), (2.9, 4.2), (4.15, 3.15), (5.2, 1.7), (5.3, .2), (5.2, -1.5), (4.2, -3.1), (2.9, -4.2), (1.1, -5.2), (-.2, -5.3), (-1.2, -5.2),
                                    (-2.9, -4.2), (-4.2, -3.1), (-5.2, -1.6), (-5.3, 0), (-5.2, 1.6), (-4.2, 3.1), (-2.9, 4.2))):
            if i in skip:
                continue
            h, w = r.uniform(1.1, 2.3), r.uniform(.34, .52)
            b = r.uniform(-.16, .16)
            self.add([(x * .58 - b * z, h, z * .58 + b * x, w * 1.15), (x * .78 - b * z * .5, h * .55, z * .78 + b * x * .5, w), (x * .93, .34, z * .93, w * .8), (x, .0, z, w * .5)],
                     k=.35, fin=.10, seed=seed + i, flute=.14, lobes=5, wiggle=.06)

    def blob(self, x, y, z, r, k=.7, sy=1.):
        self.add([(x, y - .01 - .5 * r * (sy - 1), z, r), (x, y + .01 + .5 * r * (sy - 1), z, r)], k=k, guide=False)

    def cut(self, pts, k=.3):
        P = spline(pts, .3)
        self.cuts.append(dict(P=P, k=k))
        return P

    def tube(self, pts, sides=5, wiggle=0., seed=0, step=.7):
        """Thin wood that the field cannot hold: twigs and hanging roots, meshed directly."""
        P = spline(pts, step)
        if wiggle:
            P = wander(P, wiggle, seed)
        self.tubes.append((P, sides))
        return P

    def build(self, mat=.34, clamp=True):
        F = np.full(DIM, 4., 'f4')
        for c in self.chains:
            self._apply(F, c['P'], c, c['k'], 1)
        axes = [LO[i] + H * np.arange(DIM[i]) for i in range(3)]
        X, Z = np.meshgrid(axes[0], axes[2], indexing='ij')
        M = inside(X, Z).astype('f4')
        self.hollow = np.full(DIM, 4., 'f4')
        for c in self.cuts:
            self._apply(F, c['P'], None, c['k'], -1)
        # A low mat of knotted roots so that every wall tile shows wood.
        if mat:
            p = np.column_stack((X.ravel(), 0 * X.ravel(), Z.ravel()))
            knots = 1 - np.abs(noise(p, 77, 1.5, 2)).reshape(X.shape)
            top = (mat + .34 * np.clip(knots, 0, 1) ** 2) * ease(-.12, .85, M) ** .8 + .06
            for j in range(int((1.6 - LO[1]) / H)):
                d = np.maximum((axes[1][j] - top) * .8, .1 - M).astype('f4')
                f = F[:, j]
                e = np.maximum(.35 - np.abs(f - d), 0) / .35
                F[:, j] = np.minimum(f, d) - e * e * .35 * .25
        if clamp:
            edge_noise = noise(np.column_stack((X.ravel(), 0 * X.ravel(), Z.ravel())), 5, 1.9, 2).reshape(X.shape).clip(-1, 1)
            for j, y in enumerate(axes[1]):
                if y > CLEAR + 1.2:
                    break
                # Roots slope into the mud at the edge of the plan instead of ending in a wall.
                slope = self.batter * float(ease(.02, 2.1, y)) * (1 + .55 * edge_noise)
                d = (slope - M) * .9 - 9 * max(0., (y - CLEAR - .15)) ** 1.5
                f = F[:, j]
                e = np.maximum(.22 - np.abs(f - d), 0) / .22
                F[:, j] = np.maximum(np.maximum(f, d) + e * e * .22 * .25, -M).astype('f4')
        self.F = F
        self.near = ndimage.gaussian_filter(F, .30 / H, mode='nearest')
        self.far = ndimage.gaussian_filter(F, .85 / H, mode='nearest')
        self.soft = ndimage.gaussian_filter(F, .11 / H, mode='nearest')
        segs = [(c, i) for c in self.chains if c['guide'] for i in range(len(c['P']) - 1)]
        self.cid = np.array([k for k, c in enumerate([c for c in self.chains if c['guide']]) for _ in range(len(c['P']) - 1)])
        g = [c for c in self.chains if c['guide']]
        self.A = np.vstack([c['P'][:-1, :3] for c in g])
        self.B = np.vstack([c['P'][1:, :3] for c in g])
        self.RA = np.concatenate([c['P'][:-1, 3] for c in g])
        self.RB = np.concatenate([c['P'][1:, 3] for c in g])
        self.SA = np.concatenate([c['S'][:-1] for c in g])
        self.SB = np.concatenate([c['S'][1:] for c in g])
        self.UA = np.vstack([c['U'][:-1] for c in g])
        self.VA = np.vstack([c['V'][:-1] for c in g])
        self.TA = np.vstack([c['T'][:-1] for c in g])
        self.reps = np.array([max(1, round(2 * math.pi * np.median(c['P'][:, 3]) / 2.6)) for c in g])
        return self

    def _apply(self, F, P, c, k, sign):
        pad = k + .5
        r = P[:, 3] * 1.3 + pad + (3 * c['fin'] if c else 0)
        lo = np.maximum(0, np.floor(((P[:, :3] - r[:, None]).min(0) - LO) / H)).astype(int)
        hi = np.minimum(DIM, np.ceil(((P[:, :3] + r[:, None]).max(0) - LO) / H).astype(int) + 1)
        if c and c['fin']:
            lo[1] = 0
        if (hi <= lo).any():
            return
        D = np.full(tuple(hi - lo), 9., 'f4')
        z = np.zeros((len(P), 3))
        if c:
            _chain(D, LO + lo * H, H, P, c['U'], c['V'], c['S'], c['amp'], c['lobes'], c['ph'], c['twist'], c['fin'], pad)
        else:
            _chain(D, LO + lo * H, H, P, z, z, z[:, 0], z[:, 0], 1, 0., 0., 0., pad)
            sl = tuple(slice(a, b) for a, b in zip(lo, hi))
            self.hollow[sl] = np.minimum(self.hollow[sl], D)
        _join(F, D, lo[0], lo[1], lo[2], k, sign)

    # sampling
    def at(self, G, p):
        return ndimage.map_coordinates(G, ((p - LO) / H).T, order=1, mode='nearest')

    def grad(self, p, G=None, e=.12):
        G = self.soft if G is None else G
        return unit(np.stack([self.at(G, p + d) - self.at(G, p - d) for d in np.eye(3) * e], -1))

    def snap(self, p, n=4):
        for _ in range(n):
            p = p - self.grad(p) * self.at(self.F, p)[:, None]
        return p

    def guide(self, p):
        """The nearest chain of each point: segment, tangent, length along it, angle round it, distance to it."""
        who, o = _nearest(np.ascontiguousarray(p, float), self.A, self.B, self.RA, self.RB, self.SA, self.SB, self.cid)
        w = p - (self.A[who] + (self.B[who] - self.A[who]) * o[:, :1])
        th = np.arctan2((w * self.VA[who]).sum(1), (w * self.UA[who]).sum(1))
        return who, self.TA[who], o[:, 1], th, o[:, 2]

    def ray(self, o, d, far=14., n=260):
        """First wood hit from the outside along d, or None."""
        o, d = np.asarray(o, float), unit(np.asarray(d, float))
        t = np.linspace(0, far, n)
        f = self.at(self.F, o + t[:, None] * d)
        i = np.nonzero(f < 0)[0]
        if not len(i):
            return None
        p = self.snap((o + t[i[0]] * d)[None])[0]
        return p, self.grad(p[None])[0]

    def mesh(self, triangles):
        v, f, _, _ = measure.marching_cubes(self.F, 0.)
        v = v * H + LO
        keep = (v[f][:, :, 1].max(1) > -.12)
        f = f[keep]
        a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
        n = np.cross(b - a, c - a)
        if (n * self.grad((a + b + c) / 3)).sum() < 0:
            f = f[:, ::-1]
        v, f = decimate(v, f, triangles)
        return v, f


def decimate(v, f, triangles):
    """Blender's quadric edge collapse."""
    import bpy
    used = np.unique(f)
    remap = np.zeros(len(v), int)
    remap[used] = np.arange(len(used))
    v, f = v[used], remap[f]
    if len(f) <= triangles:
        return v, f
    me = bpy.data.meshes.new('m')
    me.from_pydata(v.tolist(), [], f.tolist())
    ob = bpy.data.objects.new('m', me)
    bpy.context.scene.collection.objects.link(ob)
    mod = ob.modifiers.new('d', 'DECIMATE')
    mod.ratio = triangles / len(f)
    mod.use_collapse_triangulate = True
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    ev.calc_loop_triangles()
    V = np.empty(len(ev.vertices) * 3, 'f4')
    ev.vertices.foreach_get('co', V)
    T = np.empty(len(ev.loop_triangles) * 3, 'i4')
    ev.loop_triangles.foreach_get('vertices', T)
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    return V.reshape(-1, 3).astype(float), T.reshape(-1, 3)


def tube_mesh(P, sides):
    T, U, V = frames(P)
    a = np.arange(sides) * 2 * math.pi / sides
    ring = np.cos(a)[None, :, None] * U[:, None] + np.sin(a)[None, :, None] * V[:, None]
    v = (P[:, None, :3] + ring * P[:, None, 3:4]).reshape(-1, 3)
    n = ring.reshape(-1, 3)
    f = []
    for i in range(len(P) - 1):
        for j in range(sides):
            k = (j + 1) % sides
            a0, a1, b0, b1 = i * sides + j, i * sides + k, (i + 1) * sides + j, (i + 1) * sides + k
            f += [(a0, a1, b1), (a0, b1, b0)]
    return v, n, np.array(f), np.repeat(np.arange(len(P)), sides), np.tile(a, len(P)), np.repeat(T, sides, 0)
