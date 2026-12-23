"""Paint: palettes, the three small brush textures, bark colour, ink strokes, growths, leaf dabs, hanging moss, GLB."""
import json
import math
import struct
import zlib

import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
from skimage import measure

from wood import CLEAR, WALL, Wood, decimate, ease, inside, is_wall, noise, tube_mesh, unit

BARK = '2f2325 503c37 775b4b 9b7c63 bb9e81 d3bc9e'
INK = '35272c'
MOSS = '4c6650 6f8a66 93a97f b3c29b'
JADE = '213d45 325759 4a7769 6b937a 93b28d bccda6'
BEARD = '5f7a72 8fa595 b7c5ab dbdfc6'
SIZE = 512


def rgb(s):
    return np.array([[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)] for h in s.split()])


def ramp(cols, t):
    c = rgb(cols) if isinstance(cols, str) else cols
    v = np.clip(t, 0, 1) * (len(c) - 1)
    i = np.minimum(len(c) - 2, v.astype(int))
    w = (v - i)[..., None]
    return c[i] * (1 - w) + c[i + 1] * w


def mix(a, b, t):
    t = np.asarray(t)[..., None]
    return a * (1 - t) + b * t


def linear(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


# ---- textures ----------------------------------------------------------------------------------------------------
LEAF_KINDS = {  # dabs in a cell, half length, half width (share of the cell), how far the tip narrows
    'round': ((8, .175, .118, .16), (13, .135, .092, .16)),
    'slim': ((13, .215, .054, .40), (18, .175, .046, .40)),
    'feather': ((18, .130, .058, .10), (26, .100, .046, .10)),
}
SOLID = ((497.) / SIZE, (447.) / SIZE)


def brush_atlas(kind, seed):
    """512 px. Rows 0-1: eight leaf clusters. Row 2: four ink strokes. Row 3: four moss clumps. Right edge: plain paint."""
    r = np.random.RandomState(seed)
    img = np.ones((SIZE, SIZE, 4), 'f4')
    img[..., 3] = 0
    c = SIZE // 4
    yy, xx = (np.mgrid[0:c, 0:c] + .5) / c
    for cell in range(8):
        count, hl, hw, tip = LEAF_KINDS[kind][cell // 4]
        a = np.full((c, c), -1., 'f4')
        col = np.full((c, c), .88, 'f4')
        lean = r.uniform(-.5, .5)
        for i in range(count):
            q = i / max(1, count - 1)
            rad = .36 * math.sqrt(r.uniform(0, 1)) * (1.05 - .25 * q)
            ang = r.uniform(0, 6.283)
            px, py = .5 + rad * math.cos(ang), .5 + rad * math.sin(ang)
            t = lean + math.atan2(px - .5, .62 - py + .25) * .75 + r.uniform(-.45, .45)     # tips fan outward and down
            l, w = hl * r.uniform(.75, 1.2), hw * r.uniform(.8, 1.2)
            dx, dy = xx - px, yy - py
            v = (dx * math.sin(t) + dy * math.cos(t)) / l
            u = (dx * math.cos(t) - dy * math.sin(t)) / (w * (1 - tip * v).clip(.3, 2))
            s = 1 - np.sqrt(u * u + v * v)
            s = s * min(l, w) * c / 2.2
            tone = r.uniform(.88, 1.) * (1 + .035 * v) * (1 - .045 * np.exp(-np.maximum(s, 0) * 1.1))
            m = s > a * 0 - .15
            col = np.where(m, tone, col)
            a = np.maximum(a, s)
        img[(cell // 4) * c:(cell // 4 + 1) * c, (cell % 4) * c:(cell % 4 + 1) * c, 0] = col.clip(0, 1)
        img[(cell // 4) * c:(cell // 4 + 1) * c, (cell % 4) * c:(cell % 4 + 1) * c, 3] = (.5 + .5 * a).clip(0, 1)
    img[..., 1] = img[..., 2] = img[..., 0]
    # Ink: a loaded brush that swells, runs dry and splits into hairs.
    sh, sw = c // 2, 240
    y, x = (np.mgrid[0:sh, 0:sw] + .5) / np.array([sh, sw])[:, None, None]
    for k in range(4):
        hair = ndimage.gaussian_filter(r.normal(size=(sh, sw)), (.9, 26), mode='wrap')
        hair /= hair.std()
        edge = ndimage.gaussian_filter1d(r.normal(size=(2, sw)), 14, axis=1)
        edge /= edge.std() * 14
        w = .42 * (np.sin(np.pi * x ** r.uniform(.5, .8)).clip(0) ** .55)
        mid = .5 + .05 * np.sin(x * 5 + k)
        s = np.minimum(w - (mid + edge[0] - y), w - (y - mid - edge[1])) * sh / 2.4
        dry = (hair - 1.55 + 2.0 * x ** 1.6) * 1.4
        s = np.minimum(s, -dry + 1.2)
        i, j = 2 * c + (k // 2) * sh, (k % 2) * sw
        img[i:i + sh, j:j + sw, 3] = (.5 + .5 * s).clip(0, 1)
        img[i:i + sh, j:j + sw, :3] = (.93 + .035 * hair[..., None]).clip(.8, 1)
    # Moss: one lock per cell, soft waving threads that start together and end each at its own length. The slim kind has two cells of
    # trailing willow twigs instead.
    mw = 120
    y, x = np.mgrid[0:c, 0:mw] + .5
    for k in range(4):
        a = np.full((c, mw), -2., 'f4')
        col = np.full((c, mw), .9, 'f4')
        if kind == 'slim' and k > 1:
            for i in range(5):
                x0 = (i + r.uniform(.25, .75)) / 5
                reach = r.uniform(.62, 1.)
                stem = lambda v: (x0 + .05 * np.sin(v * 3 + i)) * mw
                n = int(17 * reach)
                for j in range(n):
                    v = (j + r.uniform(0, .6)) / 17
                    sgn = 1 if j % 2 else -1
                    px, py = stem(v) + sgn * 4.6, v * c + 7
                    t = sgn * r.uniform(.30, .62)
                    dx, dy = x - px, y - py
                    q = (dx * math.sin(t) + dy * math.cos(t)) / r.uniform(9., 12.)
                    u = (dx * math.cos(t) - dy * math.sin(t)) / 3.3
                    s = (1 - np.sqrt(u * u + q * q)) * 2.2
                    col = np.where(s > -.2, r.uniform(.84, 1.), col)
                    a = np.maximum(a, s)
        else:
            sway = r.uniform(0, 6.3)
            for i in range(15):
                q = (i + r.uniform(.2, .8)) / 15
                order = abs(q - .5) * 2
                reach = r.uniform(.45, .8) if i % 3 else r.uniform(.8, 1.)
                reach *= 1 - .35 * order
                v = (y - 1) / c / reach
                px = (.5 + (q - .5) * (.42 + .42 * v.clip(0, 1) ** .7) + .045 * np.sin(v * 5. + sway + q * 2.2) + .02 * np.sin(v * 11 + i)) * mw
                wide = r.uniform(3.8, 6.4) * ((1.02 - v).clip(0) ** .6) * (.55 + .45 * np.minimum(1, v * 5))
                s = np.minimum(np.minimum(wide - abs(x - px), (1 - v) * 16), (y - 1 - 10 * order * r.rand()) * .9)
                col = np.where(s > -.2, r.uniform(.80, 1.) * (.93 + .07 * np.minimum(1, wide - abs(x - px))), col)
                a = np.maximum(a, s)
        i, j = 3 * c, k * mw
        img[i:i + c, j:j + mw, 3] = (.5 + .5 * a).clip(0, 1)
        img[i:i + c, j:j + mw, :3] = col[..., None].clip(0, 1)
    img[2 * c:, 482:, :] = 1
    return np.round(img.clip(0, 1) * 255).astype('u1')


def bark_texture(seed):
    """512 px, tiles both ways: soft washes and dry-brush hairs that run along the wood."""
    r = np.random.RandomState(seed)

    def grain(across, along):
        g = ndimage.gaussian_filter(r.normal(size=(SIZE, SIZE)), (along, across), mode='wrap')
        return g / g.std()
    wash, band, hair, wet = grain(16, 70), grain(5, 60), grain(1.6, 34), grain(9, 9)
    crack = np.exp(-(band + .3 * hair) ** 2 / .012) * ease(-.2, .9, grain(12, 40))
    v = .855 + .045 * wash + .035 * band + .038 * hair + .022 * wet - .30 * crack
    v = v.clip(.42, 1.)
    img = np.stack([v, v * .985 + .008, v * .97 + .018, np.ones_like(v)], -1)
    return np.round(img.clip(0, 1) * 255).astype('u1')


# ---- a bag of triangles -------------------------------------------------------------------------------------------
class Part:
    def __init__(self):
        self.v, self.n, self.uv, self.c, self.f, self.count = [], [], [], [], [], 0

    def add(self, v, n, uv, c, f):
        self.v.append(np.asarray(v, 'f4')); self.n.append(np.asarray(n, 'f4')); self.uv.append(np.asarray(uv, 'f4'))
        self.c.append(np.asarray(c, 'f4')); self.f.append(np.asarray(f, 'i8') + self.count)
        self.count += len(v)

    def done(self):
        return [np.concatenate(a) for a in (self.v, self.n, self.uv, self.c, self.f)]


def cards(part, c, across, down, n, w, h, cell, top, bottom):
    """Quads with one brush cell each. across, down: unit vectors; top, bottom: colours of the two ends."""
    N = len(c)
    w, h = np.broadcast_to(w, N)[:, None] / 2, np.broadcast_to(h, N)[:, None] / 2
    v = np.stack([c - across * w - down * h, c + across * w - down * h, c + across * w + down * h, c - across * w + down * h], 1)
    u0, v0, u1, v1 = [np.asarray(x, float) for x in cell]
    uv = np.stack([np.stack([u0, v0], -1), np.stack([u1, v0], -1), np.stack([u1, v1], -1), np.stack([u0, v1], -1)], 1)
    col = np.stack([top, top, bottom, bottom], 1)
    f = np.arange(N)[:, None] * 4 + np.array([[0, 1, 2, 0, 2, 3]])
    part.add(v.reshape(-1, 3), np.repeat(n, 4, 0), uv.reshape(-1, 2), col.reshape(-1, 3), f.reshape(-1, 3))


def leaf_cell(i):
    i = np.asarray(i)
    u, v = (i % 4) * .25, (i // 4) * .25
    e = 1.5 / SIZE
    return u + e, v + e, u + .25 - e, v + .25 - e


# ---- the painter -------------------------------------------------------------------------------------------------
class Tree:
    """Holds one tree while it is built: wood field, crown field, parts."""

    def __init__(self, name, seed, leaf='round', bark=BARK, jade=JADE, moss=MOSS, beard=BEARD, moss_amount=0.):
        self.name, self.seed, self.leaf = name, seed, leaf
        self.pal = dict(bark=bark, jade=jade, moss=moss, beard=beard)
        self.moss_amount = moss_amount
        self.wood = Wood()
        self.crown = Crown(seed)
        self.bark, self.brush, self.leaves = Part(), Part(), Part()
        self.r = np.random.RandomState(seed)

    # colour of the wood at any point
    def wood_colour(self, p, n, thin=False):
        w = self.wood
        nz = noise(p, self.seed + 1, .55)
        fine = noise(p, self.seed + 2, 1.7, 2)
        if thin:
            v = .50 + .13 * n[:, 1] + .10 * nz
            ao = np.ones(len(p))
        else:
            hollow = w.at(w.near, p) * 3.4
            broad = w.at(w.far, p) * 1.0
            occ = sum((d - w.at(w.F, p + n * d)).clip(0) / d * k for d, k in ((.35, .30), (.9, .36), (2., .34)))
            ao = np.exp(-1.15 * occ)
            v = .20 + .26 * np.clip(hollow, -1, 1) + .16 * np.clip(broad, -1, 1) + .37 * ao + .13 * n[:, 1] + .10 * nz + .05 * fine
        cover = self.crown.cover(p)
        v = v - .07 * cover
        v = v * ease(-1.1, 1.3, p[:, 1]) + .02
        v = .13 + .87 * v if thin else v
        c = ramp(self.pal['bark'], v)
        # Shade is a cool wash, never black: the trunk has to read under the crown.
        c = mix(c, c * np.array([.90, .93, .97]) + np.array([.012, .018, .020]), ease(.1, 1., cover) * .8)
        c = mix(c, rgb('6b4a3c')[0], .20 * ease(.1, .9, nz) * ease(.3, .6, v))
        if not thin and len(w.cuts):
            rim = w.at(w.hollow, p)
            c = mix(c, rgb('33262b')[0] + .13 * (v - .3)[:, None], ease(.34, .04, np.abs(rim)) * (.12 + .82 * ease(8.6, 3.4, p[:, 1])) * ease(5.6, 3.2, np.hypot(p[:, 0], p[:, 2])))
        # Mud line: the wood is wet at the foot.
        wet = ease(.85, .15, p[:, 1] + .35 * nz)
        c = mix(c, c * np.array([.70, .70, .72]) + np.array([.01, .012, .012]), wet * .8)
        m = self.moss_mask(p, n, nz, fine, thin)
        c = mix(c, ramp(self.pal['moss'], .28 + .5 * (ao if not thin else .9) * v + .22 * n[:, 1] + .15 * fine), m)
        return c

    def moss_mask(self, p, n, nz=None, fine=None, thin=False):
        """Small islands of moss on the upper side of roots, burls and limbs. The wood stays brown."""
        a = noise(p, self.seed + 9, .95, 2) + .45 * noise(p, self.seed + 10, 2.6, 2)
        up = n[:, 1]
        s = .60 * a + .55 * up - (.78 - self.moss_amount) - .25 * ease(1.2, .3, p[:, 1])
        return ease(.0, .06, s) * .92

    # ---- wood -----------------------------------------------------------------------------------------------------
    def make_wood(self, triangles=16000):
        w = self.wood.build()
        v, f = w.mesh(triangles)
        n = w.grad(v)
        self.wood_mesh = v, f, n
        from mathutils.bvhtree import BVHTree
        self.bvh = BVHTree.FromPolygons(v.tolist(), f.tolist())
        # UVs per corner: round the limb and along it, unwrapped inside each face.
        cen = v[f].mean(1)
        who, _, s0, th0, _ = w.guide(cen)
        rep = w.reps[w.cid[who]]
        A, B, SA, SB = w.A[who], w.B[who], w.SA[who], w.SB[who]
        uv = np.empty((len(f), 3, 2))
        for k in range(3):
            q = v[f[:, k]] - A
            ab = B - A
            t = (q * ab).sum(1) / np.maximum(1e-9, (ab * ab).sum(1))
            d = q - ab * t[:, None]
            th = np.arctan2((d * w.VA[who]).sum(1), (d * w.UA[who]).sum(1))
            th = th0 + (th - th0 + np.pi) % (2 * np.pi) - np.pi
            uv[:, k, 0] = th / (2 * np.pi) * rep
            uv[:, k, 1] = (SA + (SB - SA) * t) / 5.5
        key = np.column_stack([f.ravel(), np.round(uv.reshape(-1, 2) * 40)]).astype('i8')
        _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
        col = self.wood_colour(v, n)
        src = f.ravel()[first]
        self.bark.add(v[src], n[src], uv.reshape(-1, 2)[first], col[src], inv.reshape(-1, 3))
        for P, sides in w.tubes:
            tv, tn, tf, row, ang, _ = tube_mesh(P, sides)
            self.bark.add(tv, tn, np.column_stack([ang / 6.283, row * .13]), self.wood_colour(tv, tn, True), tf)
        return self

    def surface(self, count, weight, gap, seed):
        """Points on the wood, spread by weight(p, n), at least gap apart."""
        v, f, n = self.wood_mesh
        r = np.random.RandomState(seed)
        a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
        N = count * 14
        i = r.choice(len(f), N, p=area / area.sum())
        s, t = np.sqrt(r.rand(N)), r.rand(N)
        p = a[i] * (1 - s)[:, None] + b[i] * (s * (1 - t))[:, None] + c[i] * (s * t)[:, None]
        m = self.wood.grad(p)
        q = weight(p, m)
        order = np.argsort(-q * (.35 + .65 * r.rand(N)), kind='stable')
        order = order[q[order] > .02]
        p, m = p[order], m[order]
        return thin_out(p, m, gap, count)

    def strokes(self, count, length, width, colour, where, gap=.35, seed=0, lift=.035, pull=.0):
        """Long brush strokes that follow the grain of the wood."""
        w = self.wood
        r = np.random.RandomState(self.seed * 7 + seed)
        p0, _ = self.surface(count, where, gap, self.seed * 5 + seed)
        N = len(p0)
        want = r.uniform(*length, N) * (.6 + .8 * r.rand(N) ** 2)
        step = .28
        half = np.ceil(want / 2 / step).astype(int)
        K = half.max()
        track = np.empty((2 * K + 1, N, 3))
        track[K] = p0
        good = np.zeros((2 * K + 1, N), bool)
        good[K] = True
        for sign in (1, -1):
            p, alive = p0.copy(), np.ones(N, bool)
            last = None
            for j in range(1, K + 1):
                n = w.grad(p)
                t = w.guide(p)[1]
                t = unit(t - n * (t * n).sum(1, keepdims=True))
                if last is None:
                    last = sign * t
                t = t * np.sign((t * last).sum(1, keepdims=True) + 1e-9)
                if pull:
                    g = np.stack([w.at(w.near, p + d) - w.at(w.near, p - d) for d in np.eye(3) * .15], -1)
                    g -= n * (g * n).sum(1, keepdims=True)
                    t = unit(t - pull * g / .3)
                last = unit(.6 * last + .4 * t)
                q = w.snap(p + last * step, 2)
                alive &= (np.abs(w.at(w.F, q)) < .06) & (q[:, 1] > .1) & (j <= half) & (np.linalg.norm(q - p, axis=1) < .5)
                p = np.where(alive[:, None], q, p)
                track[K + sign * j] = p
                good[K + sign * j] = alive
        cell = r.randint(0, 4, N)
        flip = r.rand(N) < .5
        for i in range(N):
            P = track[good[:, i], i]
            if len(P) < 4:
                continue
            step = np.diff(P, axis=0)
            if np.linalg.norm(P[-1] - P[0]) < .86 * np.linalg.norm(step, axis=1).sum() or (unit(step[1:]) * unit(step[:-1])).sum(1).min() < .7:
                continue        # knotted where two roots meet: no brush turns like that
            P = P[::-1] if flip[i] else P
            if len(P) > 5:
                P = np.array([np.interp(np.linspace(0, len(P) - 1, max(4, int(len(P) * .72))), np.arange(len(P)), P[:, a]) for a in range(3)]).T
            nn = np.empty_like(P)
            for j in range(len(P)):
                hit = self.bvh.find_nearest(P[j].tolist())
                P[j], nn[j] = hit[0], hit[1]
            nn = unit(nn + self.wood.grad(P))
            T = unit(np.gradient(P, axis=0))
            side = unit(np.cross(nn, T))
            wd = r.uniform(*width) / 2
            P = P + nn * (lift + .012 * r.rand())
            M = len(P)
            e = 1.5 / SIZE
            u = np.linspace((cell[i] % 2) * 240 / SIZE + e, (cell[i] % 2 + 1) * 240 / SIZE - e, M)
            v0, v1 = .5 + (cell[i] // 2) * .125 + e, .5 + (cell[i] // 2 + 1) * .125 - e
            col = colour(P, nn)
            V = np.stack([P - side * wd, P + side * wd], 1).reshape(-1, 3)
            UV = np.stack([np.stack([u, np.full(M, v0)], -1), np.stack([u, np.full(M, v1)], -1)], 1).reshape(-1, 2)
            k = np.arange(M - 1)[:, None] * 2
            f = (k + np.array([[0, 1, 3, 0, 3, 2]])).reshape(-1, 3)
            self.brush.add(V, np.repeat(nn, 2, 0), UV, np.repeat(col, 2, 0), f)
        return self

    def ink(self, bold=230, fine=150, dry=170, wash=110):
        w = self.wood

        def groove(p, n):
            h = -w.at(w.near, p) * 3.4
            return ease(-.05, .5, h) * (.25 + .75 * ease(-.7, .1, n[:, 1])) * ease(.2, 1., p[:, 1])

        def ridge(p, n):
            return ease(.0, .5, w.at(w.near, p) * 3.4) * ease(.4, 1.2, p[:, 1]) * (1 - .9 * self.moss_mask(p, n))

        def ink_c(p, n):
            return np.repeat(rgb(INK), len(p), 0) + .02 * noise(p, 3, .8, 1)[:, None]
        self.strokes(wash, (2., 5.), (.34, .62), lambda p, n: self.wood_colour(p, n) * .80, lambda p, n: .3 + groove(p, n), .7, 1, .022)
        self.strokes(bold, (1.6, 5.6), (.09, .21), ink_c, groove, .62, 2, .04, .35)
        self.strokes(fine, (.8, 2.4), (.05, .10), ink_c, lambda p, n: .4 + 0 * p[:, 0], .5, 3, .036)
        self.strokes(dry, (1.2, 3.4), (.10, .24), lambda p, n: np.minimum(1, self.wood_colour(p, n) * 1.16 + .045), ridge, .45, 4, .03)
        return self

    def moss_dabs(self, count=420, size=(.34, .75)):
        """Soft tufts on the painted moss islands so that their edge is brushwork."""
        p, n = self.surface(count, lambda p, n: self.moss_mask(p, n) * ease(.35, .8, p[:, 1]), .22, self.seed + 40)
        r = np.random.RandomState(self.seed + 41)
        N = len(p)
        nn = unit(n + .35 * r.normal(size=(N, 3)))
        a = unit(np.cross(nn, r.normal(size=(N, 3))))
        d = np.cross(nn, a)
        s = r.uniform(*size, N)
        keep = inside(p[:, 0], p[:, 2]) > np.where(p[:, 1] < 2.6, s * .55, -9)
        p, n, a, d, s, N = p[keep], n[keep], a[keep], d[keep], s[keep], keep.sum()
        cover = self.crown.cover(p)
        t = .36 + .30 * n[:, 1] + .16 * r.uniform(-1, 1, N) - .10 * cover
        c = ramp(self.pal['moss'], t)
        cards(self.brush, p + n * .07, a, d, n, s, s, leaf_cell(r.randint(0, 8, N)), c, c * .93)
        return self

    def shelf(self, p, out, size, tilt=0., tone=0, thick=.34, seg=9):
        """One bracket fungus: a soft half disc with a pale lip."""
        out = np.array([out[0], 0, out[2]], float)
        out /= np.linalg.norm(out)
        side = np.array([out[2], 0, -out[0]])
        up = unit(np.array([0, 1., 0]) + side * tilt)
        side = np.cross(up, out)
        a = np.linspace(-1.68, 1.68, seg)
        wob = 1 + .06 * np.sin(a * 3.1 + size * 9)
        rows = [(.12, .62, .05), (.40, .60, .42), (.60, .55, .22), (.86, .36, .74), (1.0, .06, 1.0), (.90, -.16, .34), (.15, -.72, .08)]
        tones = [('6f5243 9a7355 c29a72 ead9b8', 1), ('6b5651 957a6b bca48c ebdfc8', 1), ('5f5a52 87806c b2a684 e8e0c0', 1)][tone % 3][0]
        v, c, n = [], [], []
        for rr, hh, t in rows:
            q = p + size * (rr * wob[:, None] * (np.cos(a)[:, None] * out * .86 + np.sin(a)[:, None] * side) + up * hh * thick) - out * size * .16
            v.append(q)
            c.append(ramp(tones, np.full(seg, t) + .05 * np.sin(a * 5 + size * 20)))
            nn = up * (1 if hh > .1 else (-.9 if hh < -.1 else .2)) + (np.cos(a)[:, None] * out + np.sin(a)[:, None] * side) * (.35 + .5 * rr)
            n.append(unit(nn))
        v, c, n = np.concatenate(v), np.concatenate(c) * .94, np.concatenate(n)
        c = c * (1 - .12 * self.crown.cover(v))[:, None]
        f = []
        for i in range(len(rows) - 1):
            for j in range(seg - 1):
                q0 = i * seg + j
                f += [(q0, q0 + 1, q0 + seg + 1), (q0, q0 + seg + 1, q0 + seg)]
        self.brush.add(v, n, np.tile(SOLID, (len(v), 1)), c, f)

    def shelves(self, spots):
        """Stairs of bracket fungus. A spot is (angle in degrees from the front, height, count, size)."""
        r = np.random.RandomState(self.seed + 60)
        for k, spot in enumerate(spots):
            deg, y, count, size = spot[:4]
            ox, oz = spot[4:6] if len(spot) > 4 else (0, 0)
            for i in range(count):
                a = math.radians(deg + r.uniform(-7, 7) + (i % 2 * 2 - 1) * 5)
                yy = y - i * size * .60 + r.uniform(-.05, .05)
                d = np.array([math.sin(a), 0, math.cos(a)])
                hit = self.wood.ray(np.array([ox, yy, oz]) + d * 9, -d)
                if hit is None:
                    continue
                p, n = hit
                s = size * (1 - .13 * abs(i - (count - 1) / 2.6)) * r.uniform(.8, 1.12)
                if yy < 2.4 and inside(*(p + d * s)[[0, 2]]) < .05:
                    s *= .55
                    if inside(*(p + d * s)[[0, 2]]) < .03:
                        continue
                self.shelf(p, unit((n * [1, 0, 1] + .8 * d)[None])[0], s, r.uniform(-.14, .14), k)
        return self

    # ---- crown ----------------------------------------------------------------------------------------------------
    def make_leaves(self, wash=2300, mid=4600, light=2300, size=1., shell=3600, bias=0., tuck=.0):
        cr = self.crown.build()
        r = np.random.RandomState(self.seed + 80)
        v, f = cr.mesh(shell)
        n = cr.grad(v, cr.soft)
        jade = self.pal['jade']
        t = cr.light(v, n) - .16 + bias
        self.leaves.add(v - n * .22, n, np.tile(SOLID, (len(v), 1)), ramp(jade, t) * .93, f)
        layers = ((wash, (1.75, 2.35), -.05, -.10, 0, .95), (mid, (1.15, 1.65), .14, .0, 0, .55), (light, (.75, 1.15), .30, .10, 4, .42))
        for k, (count, sz, lift, tone, cell, gap) in enumerate(layers):
            p, m = cr.points(count, gap * size, self.seed + 81 + k, top=k == 2)
            N = len(p)
            big = cr.grad(p, cr.soft)
            t = cr.light(p, big) + tone + bias + .035 * r.normal(size=N)
            s = r.uniform(*sz, N) * size
            nn = unit(.62 * m + np.array([0, .42, 0]) + .42 * r.normal(size=(N, 3)))
            hang = unit(np.array([0, -1., 0]) + .55 * big * [1, 0, 1] + .45 * r.normal(size=(N, 3)))
            down = unit(hang - nn * (hang * nn).sum(1, keepdims=True))
            acr = np.cross(down, nn)
            q = p + m * lift * size
            low = q[:, 1] - s * .5
            q[:, 1] += np.maximum(0, CLEAR + .12 - low)
            ci = r.randint(0, 4, N) + (4 if k == 2 else 4 * (r.rand(N) < .45))
            nv = unit(big + np.array([0, .25, 0]) + .12 * r.normal(size=(N, 3)))
            cards(self.leaves, q, acr, down, nv, s, s, leaf_cell(ci), ramp(jade, t + .035), ramp(jade, t - .035))
        return self

    def hang_moss(self, clumps, length=(.7, 3.6), spots=None, seed=0, width=(.75, 1.35), low=4.3, spread=.85, each=(4, 9), wood=0,
                  willow=False, gap=.95, power=2.0):
        """Ragged beards: a few long ones, many short ones, bare rim between them. willow: trailing twigs in leaf colour."""
        cr = self.crown
        r = np.random.RandomState(self.seed + 90 + seed)
        if spots is None:
            p, n = cr.points(clumps * 9, .5, self.seed + 95 + seed, top=False, under=.42 if willow else .1)
            q = noise(p, self.seed + 96, .42, 2) + (0 if willow else 1.6 * np.minimum(1, cr.seen(p - np.array([0, 1.3, 0]))))
            order = np.argsort(-(q + .5 * r.rand(len(p))), kind='stable')
            p, n = thin_out(p[order], n[order], gap, clumps)
            p = p + unit(n * [1, 0, 1]) * .2 + np.array([0, .25, 0])
        else:
            p = np.asarray(spots, float)
        if wood:
            wp, wn = self.surface(wood, lambda p, n: ease(-.1, -.6, n[:, 1]) * ease(CLEAR + 1, CLEAR + 2, p[:, 1]), 1.1, self.seed + 97 + seed)
            p = np.vstack((p, wp))
        for c in p:
            big = length[0] + (length[1] - length[0]) * r.rand() ** power
            lean = r.normal(size=2) * .10
            if not willow:
                self.beard(c, big, r, width, low, spread, each)
                continue
            for i in range(r.randint(*each)):
                q = c + np.array([r.normal() * spread * .5, r.uniform(-.05, .35), r.normal() * spread * .5])
                L = .6 + big * r.uniform(.35, 1.)
                over = inside(q[0], q[2]) > .55
                L = min(L, q[1] - (low if over else CLEAR + .06))
                if L < .4:
                    continue
                W = r.uniform(*width) * (.75 + .25 * min(1, L / 2))
                a = r.uniform(0, np.pi)
                k = r.randint(2, 4)
                seg = 2 if L < 1.5 else 3
                t = np.linspace(0, 1, seg + 1)
                sway = np.array([lean[0], 0, lean[1]]) * L + np.array([r.normal(), 0, r.normal()]) * .06 * L
                mid = q + np.outer(t ** 1.7, sway) - np.outer(t, [0, L, 0])
                shade = -.10 * float(cr.cover(q[None])[0]) + r.uniform(-.08, .08)
                col = ramp(self.pal['jade'], .34 + .26 * t + shade)
                for turn in (0, np.pi / 2):
                    s = np.array([math.cos(a + turn), 0, math.sin(a + turn)]) * W / 2
                    V = np.stack([mid - s, mid + s], 1).reshape(-1, 3)
                    e = 1.5 / SIZE
                    u0, u1 = k * 120 / SIZE + e, (k + 1) * 120 / SIZE - e
                    vv = .75 + e + t * (.25 - 2 * e)
                    UV = np.stack([np.stack([np.full(seg + 1, u0), vv], -1), np.stack([np.full(seg + 1, u1), vv], -1)], 1).reshape(-1, 2)
                    kk = np.arange(seg)[:, None] * 2
                    F = (kk + np.array([[0, 1, 3, 0, 3, 2]])).reshape(-1, 3)
                    nn = np.tile(unit(np.array([[0, .75, 0]]) + 0 * V[:1]), (len(V), 1))
                    self.leaves.add(V, nn, UV, np.repeat(col, 2, 0), F)
        return self

    def beard(self, c, big, r, width, low, spread, each):
        """One beard: locks side by side along the rim, long near its heart, short and thin toward the ends."""
        cr = self.crown
        n = int(r.randint(*each) * (.7 + .3 * min(2.2, big / 1.6)))
        out = cr.grad(c[None], cr.soft)[0] * [1, 0, 1]
        ang = math.atan2(out[0], out[2]) + r.normal() * .35 if np.abs(out).sum() > .05 else r.uniform(0, 6.28)
        side, fwd = np.array([math.cos(ang), 0, -math.sin(ang)]), np.array([math.sin(ang), 0, math.cos(ang)])
        half = spread * (.55 + .32 * big ** .6)
        heart = r.uniform(-.5, .5)
        drift = r.normal(size=2) * .05
        base = float(cr.cover(c[None])[0])
        for i in range(n):
            u = -1 + 2 * (i + r.uniform(.15, .85)) / n
            q = c + side * u * half + fwd * r.normal() * .22 + np.array([0, r.uniform(-.1, .3) - .25 * u * u, 0])
            L = (.35 + big * (1 - .8 * min(1, abs(u - heart)) ** 1.2) * r.uniform(.45, 1.05)) * 1.12
            over = inside(q[0], q[2]) > .55
            L = min(L, q[1] - (low + r.uniform(0, .7) if over else CLEAR + .05 + r.uniform(0, .5)))
            if L < .45:
                continue
            W = r.uniform(*width) * (.62 + .38 * min(1, L / 2.4))
            seg = 2 if L < 1.3 else 3
            t = np.linspace(0, 1, seg + 1)
            bow = side * r.normal() * .07 + fwd * r.normal() * .05 + np.array([drift[0], 0, drift[1]])
            mid = q + np.outer(np.sin(t * 2.6) * .8 + t * .3, bow * L) - np.outer(t, [0, L, 0])
            tone = r.uniform(-.13, .13) - .11 * base - .10 * abs(u)
            col = ramp(self.pal['beard'], .30 + .52 * t ** .7 + tone)
            k = r.randint(0, 4) if self.leaf != 'slim' else r.randint(0, 2)
            turn = ang + (r.normal() * .35 if i % 3 else math.pi / 2 + r.normal() * .4)
            s = np.array([math.cos(turn), 0, -math.sin(turn)]) * W / 2 * (1 if r.rand() < .5 else -1)
            V = np.stack([mid - s, mid + s], 1).reshape(-1, 3)
            e = 1.5 / SIZE
            u0, u1 = k * 120 / SIZE + e, (k + 1) * 120 / SIZE - e
            vv = .75 + e + t * (.25 - 2 * e)
            UV = np.stack([np.stack([np.full(seg + 1, u0), vv], -1), np.stack([np.full(seg + 1, u1), vv], -1)], 1).reshape(-1, 2)
            F = (np.arange(seg)[:, None] * 2 + np.array([[0, 1, 3, 0, 3, 2]])).reshape(-1, 3)
            self.leaves.add(V, np.tile(unit(np.array([[0, .75, 0]]) + .4 * fwd), (len(V), 1)), UV, np.repeat(col, 2, 0), F)

    # ---- file -----------------------------------------------------------------------------------------------------
    def save(self, path):
        atlas, bark = brush_atlas(self.leaf, self.seed), bark_texture(self.seed)
        meshes = [('Wood', [(self.bark.done(), 0), (self.brush.done(), 1)]), ('Leaves', [(self.leaves.done(), 1)])]
        write_glb(path, self.name, meshes, [('Bark', bark, False), ('Brush', atlas, True)])
        count = {k: sum(len(p[4]) for p, _ in prims) for k, prims in meshes}
        print(f'{self.name}: wood {count["Wood"]:,} + leaves {count["Leaves"]:,} = {sum(count.values()):,} triangles, '
              f'{path.stat().st_size / 1e6:.1f} MB')


def thin_out(p, n, gap, count):
    """Keep points in the given order that are at least gap apart."""
    tree = cKDTree(p)
    dead = np.zeros(len(p), bool)
    keep = []
    for i, near in enumerate(tree.query_ball_point(p, gap, return_sorted=True)):
        if dead[i]:
            continue
        keep.append(i)
        dead[near] = True
        if len(keep) >= count:
            break
    return p[keep], n[keep]


class Crown:
    H = .25
    LO = np.array([-16.5, 4.5, -16.5])
    DIM = (133, 76, 133)

    def __init__(self, seed):
        self.blobs, self.seed, self.F, self.floor = [], seed, None, None

    def cloud(self, x, y, z, rx, ry, rz, puffs=16, puff=(.9, 1.6), k=.5, flat=.45, yaw=0., low=-.25):
        """A leaf mass: one flattened body with smaller tufts pushed out of it. flat: how much of the belly is cut."""
        r = np.random.RandomState(self.seed * 31 + len(self.blobs))
        c = np.array([x, y, z], float)
        cs, sn = math.cos(yaw), math.sin(yaw)
        self.blobs.append((c, np.array([rx, ry, rz], float), k, yaw, flat))
        i = np.arange(puffs) + .5
        up = low + (1 - low) * (i / puffs)
        th = i * 2.39996 + r.uniform(0, 6.28)
        d = np.column_stack([np.sqrt(1 - up ** 2) * np.cos(th), up, np.sqrt(1 - up ** 2) * np.sin(th)]) + .18 * r.normal(size=(puffs, 3))
        d = unit(d) * np.array([rx, ry, rz]) * r.uniform(.74, 1.22, puffs)[:, None]
        d = np.column_stack([d[:, 0] * cs + d[:, 2] * sn, d[:, 1], -d[:, 0] * sn + d[:, 2] * cs])
        for q in d:
            s = r.uniform(*puff)
            self.blobs.append((c + q, np.array([s * 1.12, s * r.uniform(.62, .85), s * 1.12]), .22, 0., .2))

    def build(self):
        if self.F is not None:
            return self
        F = np.full(self.DIM, 5., 'f4')
        ax = [self.LO[i] + self.H * np.arange(self.DIM[i]) for i in range(3)]
        for c, rad, k, yaw, flat in self.blobs:
            R = rad.max() + 1.2
            lo = np.maximum(0, np.floor((c - R - self.LO) / self.H).astype(int))
            hi = np.minimum(self.DIM, np.ceil((c + R - self.LO) / self.H).astype(int) + 1)
            if (hi <= lo).any():
                continue
            X, Y, Z = np.meshgrid(*[ax[i][lo[i]:hi[i]] - c[i] for i in range(3)], indexing='ij')
            if yaw:
                X, Z = X * math.cos(yaw) - Z * math.sin(yaw), X * math.sin(yaw) + Z * math.cos(yaw)
            k0 = np.sqrt((X / rad[0]) ** 2 + (Y / rad[1]) ** 2 + (Z / rad[2]) ** 2)
            k1 = np.sqrt((X / rad[0] ** 2) ** 2 + (Y / rad[1] ** 2) ** 2 + (Z / rad[2] ** 2) ** 2)
            d = k0 * (k0 - 1) / np.maximum(k1, 1e-4)
            d = np.maximum(d, -rad[1] * (1 - flat) - Y).astype('f4')
            s = tuple(slice(a, b) for a, b in zip(lo, hi))
            f = F[s]
            e = np.maximum(k - np.abs(f - d), 0) / k
            F[s] = np.minimum(f, d) - e * e * k * .25
        X, Y, Z = np.meshgrid(*ax, indexing='ij')
        F = np.maximum(F, CLEAR + .75 - Y).astype('f4')
        self.F = F
        self.soft = ndimage.gaussian_filter(F, .38 / self.H, mode='nearest')
        self.wide = ndimage.gaussian_filter(F, 1.3 / self.H, mode='nearest')
        solid = (F < 0).astype('f4')
        above = np.cumsum(solid[:, ::-1], axis=1)[:, ::-1] * self.H
        self.above = ndimage.gaussian_filter(np.minimum(above, 3.), (1.2 / self.H, .3 / self.H, 1.2 / self.H), mode='nearest')
        return self

    def at(self, G, p):
        return ndimage.map_coordinates(G, ((p - self.LO) / self.H).T, order=1, mode='nearest')

    def cover(self, p):
        """0 under the open sky, 1 under a deep crown."""
        if self.F is None:
            self.build()
        return ease(.1, 2.4, self.at(self.above, p + np.array([0, .6, 0])))

    def seen(self, p):
        """From how many of the four turns of the game camera a point is not behind leaves."""
        t = np.arange(.6, 16, .4)[:, None, None]
        n = np.zeros(len(p))
        for a in range(4):
            d = np.array([.7796 * math.sin(a * math.pi / 2), .6263, .7796 * math.cos(a * math.pi / 2)])
            q = p + t * d
            free = self.at(self.F, q.reshape(-1, 3)).reshape(len(t), -1) > .05
            n += free.all(0)
        return n

    def grad(self, p, G=None, e=.25):
        G = self.F if G is None else G
        return unit(np.stack([self.at(G, p + d) - self.at(G, p - d) for d in np.eye(3) * e], -1))

    def light(self, p, n):
        """How light the paint is: tops and crests are pale, bellies and creases are misty blue-green."""
        crest = self.at(self.wide, p)
        fine = self.at(self.soft, p)
        occ = sum((d - self.at(self.F, p + n * d)).clip(0) / d * k for d, k in ((.7, .45), (1.8, .55)))
        over = ease(.3, 2.6, self.at(self.above, p + n * .5 + np.array([0, 1.4, 0])))
        t = .03 + .47 * n[:, 1] + .24 * np.clip(crest, -.8, .8) + .62 * np.clip(fine, -.5, .5) - .50 * occ - .30 * over
        return t + .055 * noise(p, self.seed + 5, .35, 2) + .13

    def mesh(self, triangles):
        G = self.F
        v, f, _, _ = measure.marching_cubes(G, 0.)
        v = v * self.H + self.LO
        self.full = v, f
        a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
        n = np.cross(b - a, c - a)
        if (n * self.grad((a + b + c) / 3)).sum() < 0:
            f = f[:, ::-1]
        v, f = v, f[self.grad(v[f].mean(1))[:, 1] > -.75]
        return decimate(v, f, triangles)

    def points(self, count, gap, seed, top=False, under=False):
        v, f = self.full
        r = np.random.RandomState(seed)
        a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
        N = count * 8
        i = r.choice(len(f), N, p=area / area.sum())
        s, t = np.sqrt(r.rand(N)), r.rand(N)
        p = a[i] * (1 - s)[:, None] + b[i] * (s * (1 - t))[:, None] + c[i] * (s * t)[:, None]
        n = self.grad(p)
        if under:
            out = unit(self.grad(p, self.soft) * [1, 0, 1])
            keep = (n[:, 1] < under) & (self.at(self.F, p + np.array([0, -1.2, 0]) + out * .3 * (under > .2)) > .3) & (self.at(self.F, p + out * 1.5) > .9)
        elif top:
            keep = (self.light(p, self.grad(p, self.soft)) > .42 + .10 * r.normal(size=N)) & (n[:, 1] > -.1)
        else:
            keep = n[:, 1] > -.55 + .2 * r.normal(size=N)
        return thin_out(p[keep], n[keep], gap, count)


# ---- GLB ---------------------------------------------------------------------------------------------------------
def png(img):
    h, w, c = img.shape
    raw = b''.join(b'\0' + img[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')


def write_glb(path, name, meshes, materials):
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
        for (v, n, uv, c, f), mat in prims:
            n = n / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True))
            col = np.round(np.column_stack([linear(c), np.ones(len(c))]) * 65535).astype('<u2')
            out.append(dict(attributes=dict(
                POSITION=accessor(v.astype('<f4'), 'VEC3', 5126, min=v.min(0).astype(float).tolist(), max=v.max(0).astype(float).tolist()),
                NORMAL=accessor(n.astype('<f4'), 'VEC3', 5126), TEXCOORD_0=accessor(uv.astype('<f4'), 'VEC2', 5126),
                COLOR_0=accessor(col, 'VEC4', 5123, normalized=True)),
                indices=accessor(f.astype('<u4').ravel(), 'SCALAR', 5125, 34963), material=mat))
        gm.append(dict(name=mname, primitives=out))
        nodes.append(dict(name=mname, mesh=len(gm) - 1))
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
    doc = dict(asset=dict(version='2.0', generator='RogueHalla art/bog-tree'), extensionsUsed=['KHR_materials_unlit'], scene=0,
               scenes=[dict(nodes=[len(nodes) - 1])], nodes=nodes, meshes=gm, materials=mats, images=images, textures=textures,
               samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)], accessors=acc, bufferViews=views, buffers=[dict(byteLength=len(blob))])
    js = json.dumps(doc, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    total = 12 + 8 + len(js) + 8 + len(blob)
    path.write_bytes(struct.pack('<4sII', b'glTF', 2, total) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(blob), b'BIN\0') + bytes(blob))
