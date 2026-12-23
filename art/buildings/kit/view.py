"""Pictures of the finished .glb files: the camera of the game, the sun of each region as the game sets it (WorldSun.cs,
SculptedLight.hlsl), cast shadows, lamps, and a roof that fades. Ground and fighter are stand-ins."""
import json
import math
import struct
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parents[2] / 'art/bog-tree/kit')]

import numba as nb
import numpy as np
from PIL import Image
from scipy import ndimage

import look
from look import grid, label, save, srgb, turn       # noqa: F401
from paint import rgb
from wood import ease, noise, unit

EYE, UP = look.EYE, look.UP
SS = 2

# bearing and reach of the shadow, sun and sky hue: the game's numbers, except sentenced: there a proposal, nearly
# neutral with a trace of purple (the game has (1.00, .95, 1.12), (.88, .92, 1.26))
SUNS = dict(fire=(27, 1.22, (1.22, .93, .70), (1.00, .90, 1.14)), sentenced=(22, 1.45, (1.04, .98, 1.00), (.95, .93, 1.09)),
            plague=(41, .92, (1.08, 1.05, .74), (.84, 1.03, 1.10)), frost=(30, 1.50, (1.10, 1.00, .86), (.78, .97, 1.28)),
            holy=(45, .86, (1.13, 1.00, .78), (.92, .96, 1.18)))


def sunway(region):
    b, reach, *_ = SUNS[region]
    r = math.radians(b)
    return unit(np.array([-math.cos(r) * reach, 1., -math.sin(r) * reach]))


# ---- rasteriser --------------------------------------------------------------------------------------------------
@nb.njit(parallel=True, cache=True)
def _raster(P, T, K, A, ids, zb, B, bands):
    H, W = zb.shape
    size = A.shape[1]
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
            for j in range(max(r0, int(math.ceil(ya - .5))), min(r1 - 1, int(math.floor(yb - .5))) + 1):
                y = j + .5
                for ii in range(max(0, int(math.ceil(min(x0, x1, x2) - .5))), min(W - 1, int(math.floor(max(x0, x1, x2) - .5))) + 1):
                    x = ii + .5
                    w0 = ((x1 - x) * (y2 - y) - (x2 - x) * (y1 - y)) / area
                    w1 = ((x2 - x) * (y0 - y) - (x0 - x) * (y2 - y)) / area
                    w2 = 1. - w0 - w1
                    if w0 < 0. or w1 < 0. or w2 < 0.:
                        continue
                    z = w0 * P[i, 0, 2] + w1 * P[i, 1, 2] + w2 * P[i, 2, 2]
                    if z <= zb[j, ii]:
                        continue
                    if K[i] >= 0:
                        u = w0 * T[i, 0, 0] + w1 * T[i, 1, 0] + w2 * T[i, 2, 0]
                        v = w0 * T[i, 0, 1] + w1 * T[i, 1, 1] + w2 * T[i, 2, 1]
                        if A[K[i], int(v * size) % size, int(u * size) % size] < .5:
                            continue
                    zb[j, ii] = z
                    ids[j, ii] = i
                    B[j, ii, 0] = w0
                    B[j, ii, 1] = w1


def raster(P, T, K, A, H, W, z0=None):
    ids = np.full((H, W), -1, 'i4')
    zb = np.full((H, W), -1e9) if z0 is None else z0.copy()
    B = np.zeros((H, W, 2), 'f4')
    _raster(P.astype('f8'), T.astype('f4'), K, A, ids, zb, B, 32)
    return ids, zb, B


# ---- reading -----------------------------------------------------------------------------------------------------
def load(path):
    """Triangles by part, plus textures and lamps."""
    t = look.load(path)
    raw = Path(path).read_bytes()
    doc = json.loads(raw[20:20 + struct.unpack_from('<I', raw, 12)[0]])
    clip = [doc['materials'][p['material']].get('alphaMode') == 'MASK' for m in doc['meshes'] for p in m['primitives']]
    parts = [dict(p, clip=c) for p, c in zip(t['parts'], clip)]
    lamps = [(np.array(n['translation'], float), np.array(n['extras']['colour']), n['extras']['reach']) for n in doc['nodes'] if n['name'].startswith('Lamp')]
    return dict(parts=parts, tex=t['tex'], lamps=lamps)


def _records(raw):
    """Name -> positions, normals, sRGB colours, triangles of the relief library (format RHG1)."""
    count, p, out = struct.unpack_from('<i', raw, 4)[0], 8, {}
    for _ in range(count):
        name = raw[p + 2:p + 2 + raw[p]].decode('ascii')
        p += 2 + raw[p]
        n, m = struct.unpack_from('<II', raw, p + 24)
        out[name] = p, n, m
        p += 32 + 14 * n + 2 * m
    return out


def _decode(raw, p, n, m):
    low, high = np.frombuffer(raw, '<f4', 6, p).astype(float).reshape(2, 3)
    rows = np.frombuffer(raw, np.uint8, 14 * n, p + 32).reshape(n, 14)
    return low + rows[:, :6].copy().view('<u2') * (high - low) / 65535, rows[:, 6:9].copy().view(np.int8) / 127., rows[:, 9:12] / 255., \
        np.frombuffer(raw, '<u2', m, p + 32 + 14 * n).reshape(-1, 3).astype(int)


def today(name):
    """The building the game shows now, moved to the middle of its plan."""
    raw = _relief()
    d = _records(raw)
    parts = []
    for piece, mesh in (('Walls0', 'Walls'), ('CoverRoof0', 'Roof')):
        P, N, C, T = _decode(raw, *d[f'{name}/{piece}'])
        if mesh == 'Walls':
            mid = np.array([round(P[:, 0].max()) / 2, 0, round(P[:, 2].max()) / 2])
        parts.append(dict(mesh=mesh, v=P - mid, n=N, uv=np.zeros((len(P), 2)), c=look.linear(C), a=np.ones(len(P)), f=T, tex=-1, clip=False))
    return dict(parts=parts, tex=np.ones((1, 512, 512, 4), 'f4'), lamps=[])


_raw = None


def _relief():
    """Relief.bytes from this checkout, or from the branch that carries the newest world."""
    global _raw
    if _raw is None:
        import subprocess
        root = HERE.parents[2]
        path = 'client-unity/UnityProject/Assets/Resources/Relief/Relief.bytes'
        for ref in ('origin/feature/world-3d', 'HEAD'):
            r = subprocess.run(['git', 'show', f'{ref}:{path}'], cwd=root, capture_output=True)
            if r.returncode == 0:
                _raw = r.stdout
                break
        else:
            _raw = (root / path).read_bytes()
    return _raw


# ---- grounds -----------------------------------------------------------------------------------------------------
RES, REACH = 16, 16
_grounds = {}


def ground(region, path):
    """Soft painted ground, sRGB. path: polylines (x, z, half width) of worn ground."""
    key = region, str(path)
    if key in _grounds:
        return _grounds[key]
    n = 2 * REACH * RES
    g = (np.arange(n) + .5) / RES - REACH
    X, Z = np.meshgrid(g, g)
    p = np.column_stack((X.ravel(), 0 * X.ravel(), Z.ravel()))
    N = lambda s, f, o=2: noise(p, s, f, o).reshape(n, n)
    big, mid, small = N(3, .22), N(4, .8), N(5, 2.4)
    hatch = ndimage.gaussian_filter(np.random.RandomState(1).normal(size=(n, n)), (1.2, 9))
    hatch /= hatch.std()
    way = np.full((n, n), 9.)
    for line in path:
        q = np.asarray(line, float)
        for a, b in zip(q[:-1], q[1:]):
            d = b[:2] - a[:2]
            t = (((X - a[0]) * d[0] + (Z - a[1]) * d[1]) / (d @ d)).clip(0, 1)
            way = np.minimum(way, np.hypot(X - a[0] - t * d[0], Z - a[1] - t * d[1]) - (a[2] + (b[2] - a[2]) * t))
    way = ease(.35, -.25, way + .22 * mid + .10 * small)
    far = np.hypot(X, Z)
    c = np.empty((n, n, 3))
    lay = lambda h, t: c * (1 - np.asarray(t)[..., None]) + rgb(h)[0] * np.asarray(t)[..., None]
    if region == 'frost':
        c[:] = rgb('dbe9f1')[0]
        c = lay('c4d9ea', ease(.0, .6, big + .4 * mid))
        lake = ease(.05, .14, big * .8 + .18 * mid + .1 * (far - 8.6))
        c = lay('f3f7f6', ease(-.05, .06, big * .8 + .18 * mid + .1 * (far - 8.6)) * .8)
        c = lay('8fc0e0', lake)
        c = lay('74aad4', lake * ease(-.2, .6, N(8, .5)))
        c = lay('d8edf6', lake * ease(.90, .99, np.abs(np.sin(X * 1.1 + Z * .5 + 1.6 * N(9, .35)))) * .7)
        c = lay('a9c3dc', way * .75)
        c = lay('8fadce', way * ease(.1, .6, small) * .5)
    elif region == 'holy':
        c[:] = rgb('E3BE7B')[0]
        c = lay('edcf95', ease(-.1, .6, big + .3 * mid))
        c = lay('cfa565', ease(.1, .7, -big + .4 * mid) * .7)
        c = lay('f1e6cc', way * .9)
        cell = np.minimum(np.abs((X * .7 + .12 * mid) % 1 - .5), np.abs((Z * .7 + .12 * small) % 1 - .5))
        c = lay('b99c6c', way * ease(.05, .0, cell) * .55)
    elif region == 'plague':
        c[:] = rgb('557A45')[0]
        c = lay('6f9350', ease(-.1, .6, big + .4 * mid) * .8)
        c = lay('48663f', ease(.1, .7, -big + .4 * mid) * .8)
        pool = ease(.42, .52, -big * .9 + .2 * mid + .06 * (far - 8.5))
        c = lay('a9b56c', ease(.33, .43, -big * .9 + .2 * mid + .06 * (far - 8.5)) * .8)
        c = lay('0d6067', pool)
        c = lay('024A50', pool * ease(-.1, .5, N(8, .6)))
        c = lay('B98E68', way * .85)
        c = lay('8f6d52', way * ease(.05, .6, small) * .6)
    elif region == 'fire':
        c[:] = rgb('50585a')[0]
        c = lay('656b6b', ease(-.1, .7, big + .4 * mid) * .7)
        c = lay('394143', ease(.0, .7, -big + .4 * mid) * .85)
        c = lay('7d7468', way * .75)
        c = lay('655e5a', way * ease(.05, .6, small) * .6)
        w = np.abs(N(8, .30) + .25 * N(9, 1.1)) + .5 * ease(11.5, 8.6, far) + way
        c = lay('2a2e34', ease(.17, .05, w))
        c = lay('d9632b', ease(.055, .02, w))
        c = lay('FFB45C', ease(.022, .006, w))
    else:
        # dry grass on dark earth, and worn brown tiles
        blade = ndimage.gaussian_filter(np.random.RandomState(2).normal(size=(n, n)), (2.6, .55))
        blade /= blade.std()
        tuft = N(6, 1.5) + .5 * N(7, 3.6)
        dense = ease(-.45, .55, big + .45 * mid + .55 * tuft + .16 * blade)
        c[:] = rgb('4a3b2a')[0]
        c = lay('382c1f', ease(.0, .8, -big + .5 * mid + .3 * tuft) * .7)
        c = lay('2c2218', dense * ease(.1, .8, -tuft) * .45)
        c = lay('75613c', dense * .72)
        c = lay('90794a', dense * ease(.0, .8, tuft + .15 * blade) * .70)
        c = lay('b39c66', dense * ease(.6, 1.8, blade + .8 * tuft) * .55)
        c = lay('2e2419', ease(.9, 2.1, -blade) * (.10 + .35 * dense))
        row = np.floor(Z * .85)
        col = X * .75 + .5 * (row % 2)
        cell = np.minimum(np.abs((col + .03 * mid) % 1 - .5) * -1 + .5, np.abs((Z * .85 + .03 * small) % 1 - .5) * -1 + .5)
        t = np.random.RandomState(4).rand(97)[((np.floor(col) * 31 + row * 17) % 97).astype(int)]
        stone = way * ease(.35, .65, way + .25 * mid)
        c = lay('5d4934', stone * .95)
        c = lay('7b6448', stone * t * .75)
        c = lay('43331f', stone * ease(.35, .0, t) * .6)
        c = lay('251b12', stone * ease(.07, .02, cell) * .85)
        c = lay('7c6840', stone * ease(.10, .02, cell) * ease(.1, .6, small) * .6)
    c = c * (1 + .035 * small + .03 * mid + .018 * hatch)[..., None]
    _grounds[key] = c.astype('f4')
    return _grounds[key]


# ---- one picture ---------------------------------------------------------------------------------------------------
def _soup(parts, k, flip, tone=1.):
    """All triangles of some parts in one bag of corner arrays."""
    out = [[] for _ in range(7)]
    for q in parts:
        v, n, f = turn(q['v'], k, flip), turn(q['n'], k, flip), q['f']
        for a, b in zip(out, (v[f], n[f], q['uv'][f], q['c'][f], q['a'][f], np.full(len(f), q['tex'], 'i4'), np.full(len(f), q['clip']))):
            a.append(b)
    return [np.concatenate(a) for a in out]


def _day(n, hidden, closed, region, way):
    """The game's sun and sky on a surface (SculptedDay)."""
    _, _, warm, cool = SUNS[region]
    share = .50
    face = np.minimum(1.28, np.maximum(0, n @ way) / max(.4, way[1]))
    up = .5 + .5 * n[:, 1]
    light = share * face * (1 - hidden)
    back = share * .34 * (1 - up) * (1 - .6 * hidden)
    return np.array(cool) * ((1 - share) * (.8 + .2 * up) * (1 - .44 * closed))[:, None] + np.array(warm) * (light + back)[:, None]


class Scene:
    def __init__(self, model, region, k=0, flip=False, men=(), path=((( 0, 3, 1.1), (0, 16, 1.3)),)):
        self.region, self.path, self.way = region, path, sunway(region)
        A = lambda name: [p for p in model['parts'] if (p['mesh'] == 'Roof') == (name == 'Roof')]
        self.low, self.roof = _soup(A('low'), k, flip), _soup(A('Roof'), k, flip)
        self.tex = model['tex']
        self.alpha = np.ascontiguousarray(self.tex[..., 3]).astype('f4')
        men = [q for x, z in men for q in look.fighter(x, z)]
        self.men = None
        if men:
            f = [(v[f], n[f], np.zeros((len(f), 3, 2)), np.asarray(c)[f], np.ones((len(f), 3)), np.full(len(f), -1, 'i4'), np.zeros(len(f), bool)) for v, n, c, f in men]
            self.men = [np.concatenate(a) for a in zip(*f)]
        self.lamps = [(turn(p[None], k, flip)[0], c, r) for p, c, r in model['lamps']]
        self.maps = {}

    def _shadow(self, name, bags):
        """How far along the sun the first thing stands, for a square round the building."""
        if name in self.maps:
            return self.maps[name]
        x = unit(np.cross([0, 1., 0], self.way))
        y = np.cross(self.way, x)
        s, half = 64, 13
        v = np.concatenate([b[0] for b in bags])
        P = np.stack((v @ x * s + half * s, v @ y * s + half * s, v @ self.way), -1)
        K = np.concatenate([np.where(b[6], b[5], -1) for b in bags]).astype('i4')
        _, z, _ = raster(P, np.concatenate([b[2] for b in bags]), K, self.alpha, 2 * half * s, 2 * half * s)
        self.maps[name] = z, x, y, s, half
        return self.maps[name]

    def _hidden(self, p, n, name, bags):
        z, x, y, s, half = self._shadow(name, bags)
        q = p + n * .07
        a, b, d = q @ x * s + half * s, q @ y * s + half * s, q @ self.way
        out = np.zeros(len(p))
        g = np.arange(22) * 2.39996
        spots = np.column_stack((np.cos(g), np.sin(g))) * 7. * np.sqrt((np.arange(22) + .5) / 22)[:, None]
        for i, j in spots:
            u, v = (a + i).astype(int).clip(0, z.shape[1] - 1), (b + j).astype(int).clip(0, z.shape[0] - 1)
            out += z[v, u] > d + .09
        return out / len(spots)

    def _lit(self, p, n, base, glow, shade, closed):
        day = _day(n, shade, closed, self.region, self.way)
        c = base * day
        if self.lamps:
            dusk = 1 / np.clip(day @ [.2126, .7152, .0722], .36, 1)
            d = np.zeros_like(c)
            for q, col, reach in self.lamps:
                ray = q - p
                d2 = (ray ** 2).sum(1)
                e = np.maximum(0, 1 - d2 / reach ** 2)
                m = e > 0
                l = ray[m] / np.sqrt(np.maximum(d2[m], 1e-5))[:, None]
                w = ((n[m] * l).sum(1) + .08).clip(0) / 1.08
                d[m] += col * (e[m] ** 2 * (.35 + .65 * w))[:, None]
            room = ((.98 - c.max(1)) * 3).clip(0, 1)[:, None]
            d = d * dusk[:, None] * .95
            c = c + (c + .074) * d / np.maximum(1, d.max(1) / 1.25)[:, None] * room
        return np.where(glow[:, None] > 0, c * (1 - glow[:, None]) + base * 1.12 * glow[:, None], c)

    def _layer(self, bag, size, z0=None, bags=None, name='', closed=0.):
        W, H, centre, ppu = size
        v, n, uv, c, a, tex, clip = bag
        P = np.stack(((v[..., 0] - centre[0]) * ppu + W / 2, H / 2 - (v @ UP - centre[1]) * ppu, v @ EYE), -1)
        ids, z, B = raster(P, uv, np.where(clip, tex, -1).astype('i4'), self.alpha, H, W, z0)
        m = ids >= 0
        i, b = ids[m], B[m]
        w = np.column_stack((b, 1 - b.sum(1)))[:, :, None]
        mix = lambda q: (q[i] * w).sum(1)
        t, base = mix(uv), mix(c)
        k = tex[i]
        size_t = self.tex.shape[1]
        ok = k >= 0
        fu, fv = t[ok, 0] * size_t - .5, t[ok, 1] * size_t - .5
        iu, iv = np.floor(fu).astype(int), np.floor(fv).astype(int)
        du, dv = (fu - iu)[:, None], (fv - iv)[:, None]
        T = lambda y, x: self.tex[k[ok], y % size_t, x % size_t, :3]
        base[ok] *= (T(iv, iu) * (1 - du) + T(iv, iu + 1) * du) * (1 - dv) + (T(iv + 1, iu) * (1 - du) + T(iv + 1, iu + 1) * du) * dv
        nn = unit(mix(n))
        flat = np.where(clip[i], 0, 1)
        nn = np.where(((nn @ EYE) < -.05)[:, None] & (flat == 0)[:, None], -nn, nn)
        p = mix(v)
        shade = self._hidden(p, nn, name, bags) if bags else np.zeros(len(p))
        col = self._lit(p, nn, srgb(base), 1 - mix(a[..., None])[:, 0], shade, closed)
        rgbo = np.zeros((H, W, 3), 'f4')
        rgbo[m] = col
        return rgbo, m, z

    def picture(self, wide, high, centre, ppu, roof=1., ss=SS):
        W, H = int(wide * ss), int(high * ss)
        size = W, H, centre, ppu * ss
        # the ground
        jj, ii = np.mgrid[0:H, 0:W] + .5
        x = ((ii - W / 2) / size[3] + centre[0]).ravel()
        z = (-((H / 2 - jj) / size[3] + centre[1]) / .78).ravel()
        g = ground(self.region, self.path)
        q = [(z + REACH) * RES - .5, (x + REACH) * RES - .5]
        base = np.stack([ndimage.map_coordinates(g[..., i], q, order=1, mode='mirror') for i in range(3)], -1)
        p = np.column_stack((x, 0 * x, z))
        all_ = [self.low] + ([self.men] if self.men else [])
        full = all_ + [self.roof]
        up = np.tile([0., 1, 0], (len(p), 1))
        sh = self._hidden(p, up, 'full', full)
        near = self._contact(p)
        img = self._lit(p, up, base, np.zeros(len(p)), sh, near).reshape(H, W, 3).astype('f4')
        z0 = (z * EYE[2]).reshape(H, W) - 1e-3
        see = roof < 1
        rgbo, m, zb = self._layer(self.low, size, z0, all_ if see else full, 'low' if see else 'full')
        img[m] = rgbo[m]
        if self.men:
            rgbo, m, zb = self._layer(self.men, size, zb, None)
            img[m] = rgbo[m]
        rgbo, m, _ = self._layer(self.roof, size, zb, full, 'full')
        img[m] = img[m] * (1 - roof) + rgbo[m] * roof
        img = img.clip(0, 1).reshape(high, ss, wide, ss, 3).mean((1, 3))
        return Image.fromarray(np.round(img * 255).astype('u1'))

    def _contact(self, p):
        """Soft dark round the foot of the walls."""
        if not hasattr(self, 'foot'):
            v = self.low[0]
            a = np.linalg.norm(np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0]), axis=1) / 2
            m = v.mean(1)
            k = (m[:, 1] < 1.2) & (m[:, 1] > .08)
            img = np.zeros((2 * REACH * 8,) * 2)
            i = np.floor((m[k][:, [0, 2]] + REACH) * 8).astype(int)
            np.add.at(img, (i[:, 1], i[:, 0]), a[k])
            self.foot = ndimage.gaussian_filter(np.minimum(img * 40, 1), 3.2)
        return (1.5 * ndimage.map_coordinates(self.foot, [(p[:, 2] + REACH) * 8 - .5, (p[:, 0] + REACH) * 8 - .5], order=1)).clip(0, 1)
