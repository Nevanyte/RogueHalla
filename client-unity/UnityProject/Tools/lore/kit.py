"""Small modelling kit for the RH01 figure banks: repaint, hide and add geometry in the idle pose.

Everything is written in figure space (metres of the idle pose, +y up, +z the way the figure looks, +x its folio hand)
and stored on one existing joint. The original vertices keep their order; a hidden part only loses its triangles.
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb

V3 = lambda *a: np.array(a, float)


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def lin(h):
    if not isinstance(h, str):
        return np.asarray(h, float)
    h = h.lstrip("#")
    return sb.srgb_to_linear([int(h[k:k + 2], 16) for k in (0, 2, 4)])


def mix(a, b, t):
    """Blend two colours; t may be an array."""
    t = np.asarray(t, float)
    a, b = lin(a), lin(b)
    return a + (b - a) * (t[..., None] if t.ndim else t)


def smooth(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def euler(x=0, y=0, z=0):
    """Degrees; applied z, then x, then y."""
    a, b, c = np.radians([x, y, z])
    X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]])
    return Y @ X @ Z


class Shape:
    """Triangles with a linear colour per vertex."""

    def __init__(self, V, T, C):
        self.V, self.T = np.asarray(V, float), np.asarray(T, int)
        C = lin(C) if isinstance(C, str) else np.asarray(C, float)
        self.C = np.broadcast_to(C, self.V.shape).copy()

    def move(self, R=None, at=(0, 0, 0)):
        V = self.V if R is None else self.V @ np.asarray(R).T
        return Shape(V + np.asarray(at, float), self.T, self.C)

    def warp(self, f):
        return Shape(f(self.V), self.T, self.C)

    def tint(self, f):
        """f(V, C) -> new colours."""
        return Shape(self.V, self.T, np.clip(f(self.V, self.C), 0, 1))

    def __add__(self, o):
        return Shape(np.vstack([self.V, o.V]), np.vstack([self.T, o.T + len(self.V)]), np.vstack([self.C, o.C]))


def join(*shapes):
    out = shapes[0]
    for s in shapes[1:]:
        out = out + s
    return out


def grid(P, colour, closed=False):
    """Quads through a (rows, columns, 3) grid. Outside is where rows x columns turn right-handed."""
    r, c = P.shape[:2]
    i, j = np.meshgrid(np.arange(r - 1), np.arange(c if closed else c - 1), indexing="ij")
    k = (j + 1) % c
    a, b, d, e = (i * c + j).ravel(), (i * c + k).ravel(), ((i + 1) * c + j).ravel(), ((i + 1) * c + k).ravel()
    C = lin(colour) if isinstance(colour, str) else np.asarray(colour, float)
    if C.ndim == 3:
        C = C.reshape(-1, 3)
    return Shape(P.reshape(-1, 3), np.vstack([np.c_[a, b, e], np.c_[a, e, d]]), C)


def fan(ring, colour, tip=None):
    ring = np.asarray(ring, float)
    n = len(ring)
    tip = ring.mean(0) if tip is None else np.asarray(tip, float)
    return Shape(np.vstack([ring, tip]), np.c_[np.arange(n), (np.arange(n) + 1) % n, np.full(n, n)], colour)


def curve(points, n):
    """Catmull-Rom through the points."""
    p = np.asarray(points, float)
    if len(p) == 2:
        return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    t = np.linspace(0, len(p) - 1 - 1e-9, n)
    i = t.astype(int)
    u = (t - i)[:, None]
    a, b, c, d = q[i], q[i + 1], q[i + 2], q[i + 3]
    return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)


def tube(path, radius, colour, sides=10, flat=1.0, up=(0, 1, 0), closed=False, caps=True):
    """Round (or flattened) tube. radius: number, or one per point. colour: hex, or (points, 3)."""
    P = np.asarray(path, float)
    n = len(P)
    r = np.broadcast_to(np.asarray(radius, float), (n,))
    if closed:
        T = unit(np.roll(P, -1, 0) - np.roll(P, 1, 0))
    else:
        T = unit(np.gradient(P, axis=0))
    u = np.asarray(up, float)
    U = []
    for t in T:
        w = u - t * (u @ t)
        if np.linalg.norm(w) < 1e-3:
            w = np.cross(t, [1, 0, .3])
        u = unit(w)
        U.append(u)
    U = np.array(U)
    W = np.cross(T, U)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    G = P[:, None] + r[:, None, None] * (np.cos(a)[None, :, None] * U[:, None] * flat + np.sin(a)[None, :, None] * W[:, None])
    C = lin(colour) if isinstance(colour, str) else np.asarray(colour, float)
    CG = np.broadcast_to(C if C.ndim == 1 else C[:, None], G.shape).copy()
    if closed:
        G, CG = np.concatenate([G, G[:1]]), np.concatenate([CG, CG[:1]])
    s = grid(G, CG, closed=True)
    if caps and not closed:
        s = s + fan(G[0][::-1], CG[0, 0]) + fan(G[-1], CG[-1, 0])
    return s


def blob(centre, radii, colour, rows=9, sides=14, R=None, bump=0, seed=1):
    v = np.linspace(0, np.pi, rows)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    D = np.stack([np.sin(v)[:, None] * np.sin(a), np.cos(v)[:, None] * np.ones(sides), np.sin(v)[:, None] * np.cos(a)], -1)
    if bump:
        rng = np.random.default_rng(seed)
        k = rng.normal(size=(5, 3)) * 3
        D = D * (1 + bump * np.mean([np.sin(D @ q + i) for i, q in enumerate(k)], 0))[..., None]
    s = grid((D * np.asarray(radii, float))[::-1], colour, closed=True)
    return s.move(R, centre)


def lathe(profile, colour, sides=20, R=None, at=(0, 0, 0)):
    """profile: (radius, height) from bottom to top. colour: hex or one per row."""
    p = np.asarray(profile, float)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    G = np.stack([p[:, :1] * np.sin(a), np.repeat(p[:, 1:2], sides, 1), p[:, :1] * np.cos(a)], -1)
    C = lin(colour) if isinstance(colour, str) else np.array([lin(c) for c in colour])[:, None]
    return grid(G, np.broadcast_to(C, G.shape).copy(), closed=True).move(R, at)


def box(size, colour, R=None, at=(0, 0, 0), bevel=.01, top=None):
    """Box with rounded edges, centred on `at`. top: another colour for the upper face."""
    h = np.asarray(size, float) / 2
    b = min(bevel, h.min() * .95)
    V, T, base = [], [], 0
    for axis in range(3):
        for sign in (-1, 1):
            u, w = (axis + 1) % 3, (axis + 2) % 3
            s = lambda k: np.array([-h[k], -h[k] + b * .45, -h[k] + b, h[k] - b, h[k] - b * .45, h[k]])
            A, B = np.meshgrid(s(u), s(w), indexing="ij")
            q = np.zeros(A.shape + (3,))
            q[..., u], q[..., w], q[..., axis] = A, B, sign * h[axis]
            core = np.clip(q, -(h - b), h - b)
            q = core + b * unit(q - core)
            g = grid(q, "FFFFFF")
            t = g.T if sign < 0 else g.T[:, ::-1]
            V.append(g.V); T.append(t + base); base += len(g.V)
    V = np.vstack(V)
    C = np.tile(lin(colour), (len(V), 1))
    if top is not None:
        C[V[:, 1] > h[1] - b * .5] = lin(top)
    return Shape(V, np.vstack(T), C).move(R, at)


def ribbon(path, normal, width, colour, thick=.004, taper=None):
    """A flat strip that lies across `normal`, following a path. Two faces and an edge."""
    P = np.asarray(path, float)
    N = unit(np.broadcast_to(np.asarray(normal, float), P.shape))
    T = unit(np.gradient(P, axis=0))
    S = unit(np.cross(T, N))
    w = np.broadcast_to(np.asarray(width, float), (len(P),)) / 2
    if taper is not None:
        w = w * taper
    a, b = P - S * w[:, None], P + S * w[:, None]
    G = np.stack([a + N * thick / 2, b + N * thick / 2, b - N * thick / 2, a - N * thick / 2], 1)
    C = lin(colour) if isinstance(colour, str) else np.asarray(colour, float)
    CG = np.broadcast_to(C if C.ndim == 1 else C[:, None], G.shape).copy()
    return grid(G, CG, closed=True)


# strokes for hand-painted figures, in a box one wide and 1.6 high
STROKES = {
    "0": [[(.5, 1.6), (.08, 1.25), (.08, .4), (.5, 0), (.92, .4), (.92, 1.25), (.5, 1.6)]],
    "1": [[(.2, 1.2), (.55, 1.6), (.55, 0)]],
    "2": [[(.08, 1.25), (.4, 1.6), (.85, 1.35), (.8, .95), (.08, 0), (.95, 0)]],
    "3": [[(.1, 1.5), (.85, 1.5), (.45, .92), (.9, .6), (.6, .02), (.05, .15)]],
    "4": [[(.7, 0), (.7, 1.6), (.05, .5), (1, .5)]],
    "5": [[(.9, 1.6), (.2, 1.6), (.15, .9), (.7, .95), (.9, .5), (.6, 0), (.05, .1)]],
    "6": [[(.8, 1.55), (.3, 1.1), (.08, .45), (.45, 0), (.9, .4), (.6, .85), (.12, .6)]],
    "7": [[(.05, 1.6), (.95, 1.6), (.4, 0)]],
    "8": [[(.5, .85), (.12, 1.25), (.5, 1.6), (.88, 1.25), (.5, .85), (.05, .4), (.5, 0), (.95, .4), (.5, .85)]],
    "9": [[(.88, 1.0), (.4, .75), (.1, 1.2), (.5, 1.6), (.9, 1.2), (.85, .6), (.5, 0)]],
    "tick": [[(0, .6), (.35, 0), (1.05, 1.6)]],
    "tally": [[(0, 0), (.05, 1.6)], [(.28, .05), (.3, 1.6)], [(.55, 0), (.56, 1.55)], [(.8, .05), (.83, 1.6)], [(-.18, .25), (1.05, 1.35)]],
    "tally3": [[(0, 0), (.05, 1.6)], [(.28, .05), (.3, 1.6)], [(.55, 0), (.56, 1.55)]],
}


def write(text, at, right, up, height, colour, thick=.16, gap=1.35, lift=.003):
    """Paint figures on a flat face. at = the lower left corner, right and up = directions on the face."""
    right, up = unit(right), unit(up)
    n = unit(np.cross(up, right))                      # the bank is left-handed: a reader's right is -x on a front face
    s = height / 1.6
    out, x = [], 0.
    for key in ([text] if text in STROKES else list(text)):
        for line in STROKES.get(key, []):
            q = np.array([np.asarray(at, float) + right * (x + a) * s + up * b * s + n * lift for a, b in line])
            out.append(ribbon(q, n, thick * height, colour, thick=.002))
        x += gap
    return join(*out)


def shell(rows, colour, a0=0, a1=360, columns=48, fold=None, power=4.0):
    """Cloth round the body. rows: (y, half width, front, back, centre x, centre z) from bottom to top.
    a0..a1 are degrees from the front towards +x, one number or one per row. fold(angle, t) adds to the radius; t is 1 at the bottom, 0 at the top."""
    rows = np.asarray(rows, float)
    lo, hi = np.broadcast_to(a0, (len(rows),)), np.broadcast_to(a1, (len(rows),))
    whole = (hi - lo).min() >= 359.9
    G = np.zeros((len(rows), columns, 3))
    for i, (y, w, f, b, cx, cz) in enumerate(rows):
        a = np.radians(np.linspace(lo[i], hi[i], columns, endpoint=not whole))
        s, c = np.sin(a), np.cos(a)
        e = 2 / power
        x, z = np.sign(s) * np.abs(s) ** e, np.sign(c) * np.abs(c) ** e
        x, z = .55 * s + .45 * x, .55 * c + .45 * z
        t = 1 - i / (len(rows) - 1)
        k = 1 + (fold(a, t) if fold else 0)
        G[i] = np.stack([cx + w * x * k, np.full(len(a), y), cz + np.where(c > 0, f, b) * z * k], -1)
    s = grid(G, colour(G) if callable(colour) else colour, closed=whole)
    s.G = G
    return s


def patches(G, colours, closed=False):
    """The same quads, but each one has a single clean colour. colours: (rows - 1, columns - 1 or columns, 3)."""
    r, c = colours.shape[:2]
    i, j = np.meshgrid(np.arange(r), np.arange(c), indexing="ij")
    k = (j + 1) % G.shape[1]
    V = np.stack([G[i, j], G[i, k], G[i + 1, k], G[i + 1, j]], 2).reshape(-1, 3)
    b = np.arange(r * c)[:, None] * 4
    return Shape(V, np.vstack([b + [0, 1, 2], b + [0, 2, 3]]), np.repeat(colours.reshape(-1, 3), 4, 0))


def refine(rows, n):
    """More rows through a few given ones."""
    return curve(np.asarray(rows, float), n)


def facets(shape, crease=48):
    """Split a shape into vertices with one normal and one colour each. Edges sharper than `crease` degrees stay sharp.
    Returns the source vertex and the normal of each new vertex, and the triangles."""
    V, T, C = shape.V, shape.T, shape.C
    area = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1)
    T = T[area > 1e-10]
    F = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    U = unit(F)
    _, weld = np.unique(np.round(V * 20000).astype(np.int64), axis=0, return_inverse=True)
    weld = weld.ravel()
    corner = T.ravel()
    face = np.repeat(np.arange(len(T)), 3)
    w = weld[corner]
    order = np.argsort(w, kind="stable")
    start = np.r_[0, np.cumsum(np.bincount(w, minlength=weld.max() + 1))]
    cosine = np.cos(np.radians(crease))
    nrm = np.zeros((len(corner), 3))
    for k in range(weld.max() + 1):
        c = order[start[k]:start[k + 1]]
        if len(c):
            f = face[c]
            nrm[c] = ((U[f] @ U[f].T) >= cosine).astype(float) @ F[f]
    nrm = unit(nrm)
    key = np.c_[w, np.round(nrm * 40).astype(int), np.round(np.sqrt(np.clip(C[corner], 0, 1)) * 255).astype(int)]
    _, first, inverse = np.unique(key, axis=0, return_index=True, return_inverse=True)
    return corner[first], unit(nrm[first]), inverse.reshape(-1, 3)


class Figure:
    def __init__(self, name, rev, pose=None):
        """pose: another figure with the same limbs. Everything is then modelled in that figure's stance, and the own
        joints carry it to where it belongs."""
        self.name = name
        self.path = sb.SCULPT / (name + ".bytes")
        self.bank = sb.parse(sb.base_bytes(rev, self.path))
        self.p = p = self.bank.body()
        self.n = len(p.pos)
        self.nodes = self.bank.info["nodes"]
        self.M = sb.joints(self.bank)
        self.P, self.N = sb.posed(self.bank)
        self.own = self.M
        if pose:
            self.M = sb.joints(sb.parse(sb.base_bytes(rev, sb.SCULPT / (pose + ".bytes"))))
            S = self.M[p.bone]
            self.P = np.einsum("nij,nj->ni", S[:, :3, :3], p.pos) + S[:, :3, 3]
            self.N = unit(np.einsum("nij,nj->ni", S[:, :3, :3], p.nrm.astype(float)))
        self.base = p.linear()
        self.lab = self._parts()
        self.hidden = np.zeros(self.n, bool)

    def _parts(self):
        p = self.p
        _, weld = np.unique(np.c_[p.bone, np.round(p.pos * 2000).astype(int)], axis=0, return_inverse=True)
        weld = weld.ravel()
        lab = np.arange(weld.max() + 1)
        e = np.vstack([weld[p.tri[:, [0, 1]]], weld[p.tri[:, [1, 2]]]])
        while True:
            m, new = np.minimum(lab[e[:, 0]], lab[e[:, 1]]), lab.copy()
            np.minimum.at(new, e[:, 0], m)
            np.minimum.at(new, e[:, 1], m)
            new = new[new]
            if (new == lab).all():
                break
            lab = new
        _, first, inverse = np.unique(lab[weld], return_index=True, return_inverse=True)
        return np.argsort(np.argsort(first))[inverse.ravel()]

    def find(self, joint, low=(-9, -9, -9), high=(9, 9, 9)):
        """Vertices of every connected part of a joint whose middle lies inside the given space."""
        out = np.zeros(self.n, bool)
        on = self.p.bone[:self.n] == self.nodes.index(joint)
        for k in np.unique(self.lab[on]):
            i = self.lab == k
            c = (self.P[i].min(0) + self.P[i].max(0)) / 2
            out |= i & (c >= low).all() & (c <= high).all()
        return np.where(out)[0]

    def hide(self, index):
        self.hidden[index] = True

    def cast(self, index, at, way=(0, 0, 1)):
        """The outermost point of the given vertices' surface on the line through each `at`, seen from `way`."""
        at, d = np.atleast_2d(np.asarray(at, float)), unit(np.asarray(way, float))
        inside = np.zeros(len(self.p.pos), bool)
        inside[index] = True
        t = self.p.tri[inside[self.p.tri].all(1)]
        a, b, c = (self.P[t[:, k]] for k in range(3))
        e, g = b - a, c - a
        h = np.cross(d, g)
        det = np.einsum("ij,ij->i", e, h)
        ok = np.abs(det) > 1e-12
        a, e, g, h, det = a[ok], e[ok], g[ok], h[ok], det[ok]
        out = np.full(at.shape, np.nan)
        for k, o in enumerate(at):
            s = o - a
            u = np.einsum("ij,ij->i", s, h) / det
            q = np.cross(s, e)
            v = q @ d / det
            far = np.einsum("ij,ij->i", g, q) / det
            hit = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6)
            if hit.any():
                out[k] = o + d * far[hit].max()
        return out

    def around(self, index, centre, angles, lift=0, tilt=0):
        """Points on the surface round a centre. angles: (azimuth from +z towards +x, elevation) pairs in degrees."""
        out, angles = [], np.radians(np.asarray(angles, float))
        for (a, e), lift in zip(angles, np.broadcast_to(lift, (len(angles),))):
            d = V3(np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e))
            p = self.cast(index, [centre], d)[0]
            out.append(p + d * lift)
        return np.array(out)

    @staticmethod
    def front(shape, x, y):
        """Depth of a shape's front at (x, y), by its nearest vertex."""
        V = shape.V[shape.V[:, 2] > 0]
        return V[np.argmin((V[:, 0] - x) ** 2 + (V[:, 1] - y) ** 2), 2]

    def paint(self, index, colour, depth=.8, ref=None):
        """New colour, keeping the hand-painted light and dark of the original. depth 0 paints it flat."""
        L = self.base[index] @ [.2126, .7152, .0722]
        k = (L / max(np.median(L) if ref is None else ref, 1e-4)) ** depth
        self.p.set_linear(index, np.clip(lin(colour)[None] * np.clip(k, .35, 1.9)[:, None], 0, 1))

    def add(self, joint, shape, crease=48, glow=0., own=False):
        """Append a shape to a joint. Edges sharper than `crease` degrees stay sharp. glow: how much of its colour shines.
        own: the shape stands in the figure's own idle stance instead of the common one."""
        V, C = shape.V, shape.C
        at, nrm, tri = facets(shape, crease)
        bone = self.nodes.index(joint)
        inv = np.linalg.inv((self.own if own else self.M)[bone])
        pos = V[at] @ inv[:3, :3].T + inv[:3, 3]
        n = unit(nrm @ np.linalg.inv(inv[:3, :3]))
        i = self.bank.add(pos, n, tri, bone, "FFFFFF")
        self.p.set_linear(i, C[at])
        if glow:
            self.p.glow[i] = np.round(np.sqrt(np.clip(C[at] * glow / 4, 0, 1)) * 255)
        return i

    def finish(self):
        t = self.p.tri
        old = (t < self.n).all(1)
        keep = np.ones(len(t), bool)
        keep[old] = ~self.hidden[t[old]].all(1)
        self.p.tri = t[keep]
        return self.bank
