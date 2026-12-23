"""Pictures of small scenery from the game camera, under the sun of each region (the numbers of WorldSun.cs).

The camera, the fighter, labels and grids come from art/bog-tree/kit/look.py. Grounds and rocks here are stand-ins.
"""
import math

import numba as nb
import numpy as np
from scipy import ndimage

import shape
from shape import Clay, Piece, col, ease, noise, ramp, rgb, unit

import look
from look import EYE, UP, finish, linear, srgb

REACH, RES = 8, 72       # the painted ground covers -8 to 8 tiles at 72 px each
# bearing of the shadow in degrees south of east, its length per tile of height, colour of sun and sky
SUNS = dict(fire=(27, 1.22, (1.22, .93, .70), (1.00, .90, 1.14)), sentenced=(22, 1.45, (1.00, .95, 1.12), (.88, .92, 1.26)),
            plague=(41, .92, (1.08, 1.05, .74), (.84, 1.03, 1.10)), frost=(30, 1.50, (1.10, 1.00, .86), (.78, .97, 1.28)),
            holy=(45, .86, (1.13, 1.00, .78), (.92, .96, 1.18)))
SHARE = .46
MIX = .72        # how much of the sun and sky colour reaches the paint (SculptedDay)


@nb.njit(parallel=True, cache=True)
def _fill(P, C, N, rgb, nrm, zb, bands):
    H, W = zb.shape
    for b in nb.prange(bands):
        r0, r1 = H * b // bands, H * (b + 1) // bands
        for i in range(len(P)):
            x0, y0, x1, y1, x2, y2 = P[i, 0, 0], P[i, 0, 1], P[i, 1, 0], P[i, 1, 1], P[i, 2, 0], P[i, 2, 1]
            ya, yb = min(y0, y1, y2), max(y0, y1, y2)
            if yb < r0 or ya >= r1:
                continue
            area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
            if abs(area) < 1e-9:
                continue
            ja, jb = max(r0, int(math.ceil(ya - .5))), min(r1 - 1, int(math.floor(yb - .5)))
            ia, ib = max(0, int(math.ceil(min(x0, x1, x2) - .5))), min(W - 1, int(math.floor(max(x0, x1, x2) - .5)))
            for j in range(ja, jb + 1):
                y = j + .5
                for ii in range(ia, ib + 1):
                    x = ii + .5
                    w0 = ((x1 - x) * (y2 - y) - (x2 - x) * (y1 - y)) / area
                    w1 = ((x2 - x) * (y0 - y) - (x0 - x) * (y2 - y)) / area
                    w2 = 1. - w0 - w1
                    if w0 < 0. or w1 < 0. or w2 < 0.:
                        continue
                    z = w0 * P[i, 0, 2] + w1 * P[i, 1, 2] + w2 * P[i, 2, 2]
                    if z <= zb[j, ii]:
                        continue
                    zb[j, ii] = z
                    for k in range(3):
                        rgb[j, ii, k] = w0 * C[i, 0, k] + w1 * C[i, 1, k] + w2 * C[i, 2, k]
                        nrm[j, ii, k] = w0 * N[i, 0, k] + w1 * N[i, 1, k] + w2 * N[i, 2, k]


class Scene:
    """things: meshes (v, n, c, f) with sRGB colours, already in place."""

    def __init__(self, region, ground):
        self.region, self.ground, self.things = region, ground, []

    def put(self, mesh, x=0., z=0., yaw=0., size=1., y=0.):
        v, n, c, f = mesh.mesh if isinstance(mesh, Piece) else mesh
        R = shape.turned(yaw)
        self.things.append((v @ R.T * size + [x, y, z], n @ R.T, c, f))
        return self

    def fighter(self, x, z):
        for v, n, c, f in look.fighter(x, z):
            self.things.append((v, n, srgb(c), f))
        return self

    def shot(self, wide, high, centre, ppu, ss=2):
        """centre: the tile (x, z) in the middle of the picture."""
        W, H, s = wide * ss, high * ss, ppu * ss
        cx, cu = centre[0], centre[1] * UP[2]
        bearing, reach, warm, cool = SUNS[self.region]
        warm, cool = 1 + (np.array(warm) - 1) * MIX, 1 + (np.array(cool) - 1) * MIX
        b = math.radians(bearing)
        sun = unit(np.array([-math.cos(b) * reach, 1., -math.sin(b) * reach]))
        jj, ii = np.mgrid[0:H, 0:W] + .5
        X = ((ii - W / 2) / s + cx).astype('f4')
        U = ((H / 2 - jj) / s + cu).astype('f4')
        Z = -U / .78
        a = self.ground(X, Z).astype('f4')
        nrm = np.zeros((H, W, 3), 'f4')
        nrm[..., 1] = 1
        zb = (Z * EYE[2]).astype('f4')
        v, n, c, f = [np.concatenate(q) for q in zip(*[(v, n, c, f + o) for (v, n, c, f), o in zip(self.things, np.cumsum([0] + [len(t[0]) for t in self.things[:-1]]))])]
        P = np.stack([(v[:, 0] - cx) * s + W / 2, H / 2 - (v @ UP - cu) * s, v @ EYE], -1)
        _fill(P[f].astype('f8'), c[f].astype('f4'), n[f].astype('f4'), a, nrm, zb, 16)
        nrm = unit(nrm)
        # every pixel back into the world, then into the picture the sun sees
        W3 = np.stack([X, U * UP[1] + zb * EYE[1], U * UP[2] + zb * EYE[2]], -1)
        A = unit(np.cross([0, 1., 0], sun))
        B = np.cross(sun, A)
        ls = 130.
        lo = np.array([(v @ A).min(), (v @ B).min()]) - .2
        dim = np.ceil((np.array([(v @ A).max(), (v @ B).max()]) + .2 - lo) * ls).astype(int)
        lz = np.full((dim[1], dim[0]), -1e9, 'f4')
        Q = np.stack([(v @ A - lo[0]) * ls, (v @ B - lo[1]) * ls, v @ sun], -1)
        _fill(Q[f].astype('f8'), c[f].astype('f4'), n[f].astype('f4'), np.zeros((dim[1], dim[0], 3), 'f4'), np.zeros((dim[1], dim[0], 3), 'f4'), lz, 16)
        q = W3 + nrm * .035
        u, w, d = (q @ A - lo[0]) * ls, (q @ B - lo[1]) * ls, q @ sun
        hidden = np.zeros((H, W), 'f4')
        taps = [(r * math.cos(t), r * math.sin(t)) for r, k in ((0, 1), (1.7, 6), (3.6, 10), (5.4, 14)) for t in np.arange(k) * 6.283 / k + r]
        for da, db in taps:
            i, j = np.floor(u + da).astype(int), np.floor(w + db).astype(int)
            ok = (i >= 0) & (j >= 0) & (i < dim[0]) & (j < dim[1])
            hidden += np.where(ok, ease(.02, .06, lz[j.clip(0, dim[1] - 1), i.clip(0, dim[0] - 1)] - d), 0)
        hidden /= len(taps)
        # soft contact shade on the ground near a foot
        g = np.zeros((2 * REACH * 20, 2 * REACH * 20))
        t = v[f].mean(1)
        area = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1) / 2
        k = (t[:, 1] > .03) & (t[:, 1] < .5)
        ix = np.floor((t[k][:, [0, 2]] + REACH) * 20).astype(int)
        ok = ((ix >= 0) & (ix < len(g))).all(1)
        np.add.at(g, (ix[ok, 1], ix[ok, 0]), area[k][ok])
        g = 1 - np.exp(-ndimage.gaussian_filter(np.minimum(g * 400, 3.), 2.6) * .9)
        close = ndimage.map_coordinates(g, [(W3[..., 2] + REACH) * 20 - .5, (W3[..., 0] + REACH) * 20 - .5], order=1, mode='nearest') * ease(.12, .0, W3[..., 1]) * .8
        # SculptedDay of SculptedLight.hlsl
        face = np.minimum(1.28, np.clip(nrm @ sun, 0, 1) / max(.4, sun[1]))
        up = .5 + .5 * nrm[..., 1]
        light = SHARE * face * (1 - hidden) + SHARE * .34 * (1 - up) * (1 - .6 * hidden)
        day = np.array(cool) * ((1 - SHARE) * (.80 + .20 * up) * (1 - .44 * close))[..., None] + np.array(warm) * light[..., None]
        return finish(linear(np.clip(a * day, 0, 1)), ss)


# ---- grounds --------------------------------------------------------------------------------------------------------
class Ground:
    def __init__(self, base):
        n = 2 * REACH * RES
        g = (np.arange(n) + .5) / RES - REACH
        self.X, self.Z = np.meshgrid(g, g)
        self.p = np.column_stack((self.X.ravel(), 0 * self.X.ravel(), self.Z.ravel()))
        self.c = np.empty((n, n, 3))
        self.c[:] = col(base)

    def n(self, seed, freq, octaves=3):
        return noise(self.p, seed, freq, octaves).reshape(self.X.shape)

    def lay(self, colour, t):
        t = np.clip(t, 0, 1)[..., None]
        self.c = self.c * (1 - t) + col(colour) * t
        return self

    def dabs(self, colours, count, size, seed, where=None, strength=.5, angle=0., spread=.5, thin=.35):
        """Loose brush dabs, so that the ground is painted and not just blurred."""
        r = np.random.RandomState(seed)
        H = len(self.c)
        cs = rgb(colours)
        for _ in range(count):
            x, z = r.uniform(-REACH, REACH, 2)
            if where is not None:
                i, j = int((z + REACH) * RES), int((x + REACH) * RES)
                if r.rand() > where[min(i, H - 1), min(j, H - 1)]:
                    continue
            L, a = r.uniform(*size), math.radians(angle) + r.normal() * spread
            w = L * thin * r.uniform(.7, 1.3)
            R = int(L * RES) + 2
            i, j = int((z + REACH) * RES), int((x + REACH) * RES)
            i0, i1, j0, j1 = max(0, i - R), min(H, i + R), max(0, j - R), min(H, j + R)
            if i1 <= i0 or j1 <= j0:
                continue
            dx, dz = self.X[i0:i1, j0:j1] - x, self.Z[i0:i1, j0:j1] - z
            u, v = (dx * math.cos(a) + dz * math.sin(a)) / L, (-dx * math.sin(a) + dz * math.cos(a)) / w
            v = v + .35 * u * u
            s = 1 - np.sqrt(u * u + v * v)
            t = np.clip(s * w * RES / 1.6, 0, 1)[..., None] * strength * r.uniform(.5, 1)
            self.c[i0:i1, j0:j1] = self.c[i0:i1, j0:j1] * (1 - t) + cs[r.randint(len(cs))] * t
        return self

    def __call__(self, x, z):
        q = [(z + REACH) * RES - .5, (x + REACH) * RES - .5]
        return np.stack([ndimage.map_coordinates(self.c[..., i], q, order=1, mode='nearest') for i in range(3)], -1)


def crag(region, seed, wide, high, deep, tones, cap=None, blocks=5, up=.25, h=.06, triangles=1600, moss=None):
    """A stand-in for the game's own rock walls: one worn mass with a wandering back, broad planes and a wide foot."""
    r = np.random.RandomState(seed)
    p = Piece(region, 'rock', seed, True)
    c = Clay(h, .20, (.075, 1.5, seed))
    for i in range(blocks):
        q = (i + .5) / blocks
        x = (q - .5) * wide * .80 + r.uniform(-.12, .12)
        t = high * (1 - .9 * abs(q - .5) ** 1.3) * r.uniform(.82, 1.)
        c.ball((x, -.1 * high, r.uniform(-.12, .10)), (wide / blocks * .92, t * 1.1, deep * r.uniform(.52, .62)))
    for k in range(16):          # broad planes along the front, the back and the top, worn into one another
        side = 1 if k % 3 else -1
        n = unit(np.array([r.uniform(-.62, .62), r.uniform(.10, 1.2), side]))
        x = r.uniform(-.38, .38) * wide
        t = high * (1 - .9 * abs(x / wide) ** 1.3)
        ridge = np.array([x, t * r.uniform(.55, .80), side * deep * r.uniform(.26, .42)])
        c.cut(ridge + n * abs(n[0]) * wide * .26, n, .045)
    c.build()
    p.clay(c, triangles, lambda v, n: ramp(tones, c.tone(v, n, seed, .40, .20, .30, .22, .10, 1.1) + .12 * (v[:, 1] / high - .5)))
    if cap is not None:
        p.skin(c, lambda v, n: n[:, 1] - .62 + .22 * noise(v, seed + 2, 1.4, 2), triangles // 3, lambda v, n: ramp(cap, .45 + .5 * n[:, 1] + .3 * c.crest(v)[1]), .05, .01)
    return p.done(.5)
