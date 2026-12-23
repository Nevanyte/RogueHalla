"""Pictures: a small software renderer that reads the finished .glb files and shows them from the game camera.

On screen 1 tile toward the camera moves .78 down and 1 tile of height moves .6258 up. A tree can stand in four quarter
turns, each also mirrored. The light is a soft wash fixed to the screen (upper left); everything else is in the model.
"""
import json
import math
import struct
import zlib
from pathlib import Path

import numba as nb
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

from wood import HALF, PLAN, ease, noise, unit

EYE = np.array([0, .78, .6257795])
UP = np.array([0, .6257795, -.78])
SUN = unit(np.array([-.52, .80, .22]))
SS = 2


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)


def linear(c):
    c = np.asarray(c, float)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def rgb(h):
    return linear(np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]))


# ---- reading a GLB -------------------------------------------------------------------------------------------------
def unpng(b):
    from io import BytesIO
    im = Image.open(BytesIO(b)).convert('RGBA')
    return np.asarray(im, 'f4') / 255


def load(path):
    raw = Path(path).read_bytes()
    n = struct.unpack_from('<I', raw, 12)[0]
    doc = json.loads(raw[20:20 + n])
    base = 28 + n

    def acc(i):
        a = doc['accessors'][i]
        v = doc['bufferViews'][a['bufferView']]
        k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        t = {5120: 'i1', 5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']]
        o = base + v.get('byteOffset', 0) + a.get('byteOffset', 0)
        st = v.get('byteStride', 0)
        if st and st != k * np.dtype(t).itemsize:
            rows = np.lib.stride_tricks.as_strided(np.frombuffer(raw, 'u1', offset=o, count=st * (a['count'] - 1) + k * np.dtype(t).itemsize), (a['count'], k * np.dtype(t).itemsize), (st, 1))
            x = np.frombuffer(rows.tobytes(), t).reshape(-1, k)
        else:
            x = np.frombuffer(raw, t, a['count'] * k, o).reshape(-1, k)
        if a.get('normalized'):
            x = x.astype('f8') / np.iinfo(np.dtype(t)).max
        return x
    tex = []
    for im in doc.get('images', []):
        v = doc['bufferViews'][im['bufferView']]
        t = unpng(raw[base + v['byteOffset']:base + v['byteOffset'] + v['byteLength']])
        t[..., :3] = linear(t[..., :3])
        tex.append(t.astype('f4'))
    parts = []
    for nd in doc['nodes']:
        if 'mesh' not in nd:
            continue
        for p in doc['meshes'][nd['mesh']]['primitives']:
            at = p['attributes']
            c = acc(at['COLOR_0']).astype(float)
            m = doc.get('materials', [{}])[p['material']] if 'material' in p else {}
            ti = m.get('pbrMetallicRoughness', {}).get('baseColorTexture', {}).get('index', -1)
            parts.append(dict(mesh=nd['name'], v=acc(at['POSITION']).astype(float), n=acc(at['NORMAL']).astype(float),
                              uv=acc(at['TEXCOORD_0']).astype(float), c=c[:, :3], a=c[:, 3] if c.shape[1] > 3 else np.ones(len(c)),
                              f=acc(p['indices']).reshape(-1, 3).astype(int), tex=ti))
    return dict(name=doc['nodes'][-1]['name'], parts=parts, tex=np.stack(tex) if tex else np.ones((1, 4, 4, 4), 'f4'))


def turn(v, k, flip):
    v = np.array(v, float)
    if flip:
        v = v * [-1, 1, 1]
    for _ in range(k % 4):
        v = np.column_stack([v[:, 2], v[:, 1], -v[:, 0]])
    return v


# ---- rasteriser ----------------------------------------------------------------------------------------------------
@nb.njit(parallel=True, cache=True, fastmath=False)
def _draw(P, C, N, T, M, kind, tex, rgbo, zb, tag, mark, sun, bands):
    H, W = zb.shape
    th, tw = tex.shape[1], tex.shape[2]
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
                    r = w0 * C[i, 0, 0] + w1 * C[i, 1, 0] + w2 * C[i, 2, 0]
                    g = w0 * C[i, 0, 1] + w1 * C[i, 1, 1] + w2 * C[i, 2, 1]
                    bl = w0 * C[i, 0, 2] + w1 * C[i, 1, 2] + w2 * C[i, 2, 2]
                    k = kind[i]
                    if k != -1:
                        u = w0 * T[i, 0, 0] + w1 * T[i, 1, 0] + w2 * T[i, 2, 0]
                        v = w0 * T[i, 0, 1] + w1 * T[i, 1, 1] + w2 * T[i, 2, 1]
                    if k >= 0:
                        fu, fv = u * tw - .5, v * th - .5
                        iu, iv = int(math.floor(fu)), int(math.floor(fv))
                        a, c = fu - iu, fv - iv
                        u0, u1, v0, v1 = iu % tw, (iu + 1) % tw, iv % th, (iv + 1) % th
                        wa, wb, wc, wd = (1 - a) * (1 - c), a * (1 - c), (1 - a) * c, a * c
                        al = wa * tex[k, v0, u0, 3] + wb * tex[k, v0, u1, 3] + wc * tex[k, v1, u0, 3] + wd * tex[k, v1, u1, 3]
                        if al < .5:
                            continue
                        r *= wa * tex[k, v0, u0, 0] + wb * tex[k, v0, u1, 0] + wc * tex[k, v1, u0, 0] + wd * tex[k, v1, u1, 0]
                        g *= wa * tex[k, v0, u0, 1] + wb * tex[k, v0, u1, 1] + wc * tex[k, v1, u0, 1] + wd * tex[k, v1, u1, 1]
                        bl *= wa * tex[k, v0, u0, 2] + wb * tex[k, v0, u1, 2] + wc * tex[k, v1, u0, 2] + wd * tex[k, v1, u1, 2]
                    elif k == -2:      # tree A: brush dabs drawn by its own shader rule
                        if u > .001:
                            kd = min(3., math.floor(u * 4.))
                            ac = ((u * 4.) % 1. * 2. - 1.) / .92
                            be = (v - .5) / .48
                            if kd == 3.:       # its hanging threads; x, phase and length travel in the normal
                                sx = w0 * M[i, 0, 0] + w1 * M[i, 1, 0] + w2 * M[i, 2, 0]
                                ph = w0 * M[i, 0, 1] + w1 * M[i, 1, 1] + w2 * M[i, 2, 1]
                                ln = w0 * M[i, 0, 2] + w1 * M[i, 1, 2] + w2 * M[i, 2, 2]
                                d = min(1., max(0., (v - .02) / .96))
                                yy = d * ln
                                q = sx + .09 * math.sin(yy * 1.7 + ph) + .04 * math.sin(yy * 4.1 + 2. * ph)
                                s = .5 + .17 * math.sin(q * 15. + 3. * ph) + .19 * math.sin(q * 37. + 7. * ph + 1.2 * math.sin(yy * 1.1 + ph)) + .17 * math.sin(q * 67. + 5. * ph + .8 * math.sin(yy * 2.3))
                                s = min(1., max(0., s))
                                e1 = min(1., max(0., (1. - .58 * d - abs(ac) + .34 * (s - .5)) / .42))
                                e2 = min(1., max(0., ((.30 + .82 * s) * (1. - .34 * ac * ac) - d + .30) / .52))
                                e3 = min(1., max(0., (d - .13 * ac * ac + .06 * (s - .5)) / .10))
                                if e1 * e1 * (3. - 2. * e1) * e2 * e2 * (3. - 2. * e2) * e3 * e3 * (3. - 2. * e3) < .40:
                                    continue
                                f = .72 + .50 * s
                                r *= f; g *= f; bl *= f
                            elif kd == 2.:
                                continue
                            elif kd == 1.:
                                if math.sqrt(max(0., 1. - be * be)) * (1. - .22 * be) - abs(ac) < .22:
                                    continue
                            else:
                                if ac * ac + be * be > .48:
                                    continue
                    nx = w0 * N[i, 0, 0] + w1 * N[i, 1, 0] + w2 * N[i, 2, 0]
                    ny = w0 * N[i, 0, 1] + w1 * N[i, 1, 1] + w2 * N[i, 2, 1]
                    nz = w0 * N[i, 0, 2] + w1 * N[i, 1, 2] + w2 * N[i, 2, 2]
                    l = (nx * sun[0] + ny * sun[1] + nz * sun[2]) / max(1e-6, math.sqrt(nx * nx + ny * ny + nz * nz))
                    t = min(1., max(0., (l + .55) / 1.5))
                    t = t * t * (3. - 2. * t)
                    zb[j, ii] = z
                    rgbo[j, ii, 0] = r * (.60 + .66 * t)
                    rgbo[j, ii, 1] = g * (.67 + .52 * t)
                    rgbo[j, ii, 2] = bl * (.78 + .30 * t)
                    tag[j, ii] = mark


class Shot:
    def __init__(self, wide, high, centre, ppu, ss=SS):
        self.W, self.H, self.c, self.s, self.ss = int(wide * ss), int(high * ss), centre, ppu * ss, ss
        self.rgb = np.zeros((self.H, self.W, 3), 'f4')
        self.z = np.full((self.H, self.W), -1e9, 'f4')
        self.tag = np.zeros((self.H, self.W), 'u1')

    def project(self, v):
        x = (v[..., 0] - self.c[0]) * self.s + self.W / 2
        y = self.H / 2 - (v @ UP - self.c[1]) * self.s
        return np.stack([x, y, v @ EYE], -1)

    def draw(self, v, n, c, f, uv=None, kind=-1, tex=None, mark=1, raw=None):
        P = self.project(v)[f]
        k = np.full(len(f), kind, 'i4')
        uv = np.zeros((len(v), 2)) if uv is None else uv
        tex = np.ones((1, 2, 2, 4), 'f4') if tex is None else tex
        _draw(P.astype('f8'), c[f].astype('f4'), n[f].astype('f4'), uv[f].astype('f4'), (n if raw is None else raw)[f].astype('f4'), k, tex, self.rgb, self.z, self.tag, mark, SUN, 16)

    def ground(self, ground):
        jj, ii = np.mgrid[0:self.H, 0:self.W] + .5
        x = (ii - self.W / 2) / self.s + self.c[0]
        z = -((self.H / 2 - jj) / self.s + self.c[1]) / .78
        self.rgb[:] = ground(x, z)
        self.z[:] = z * EYE[2]

    def image(self):
        return finish(self.rgb, self.ss)


def finish(a, ss):
    a = a.reshape(a.shape[0] // ss, ss, a.shape[1] // ss, ss, 3).mean((1, 3))
    return Image.fromarray(np.round(srgb(a) * 255).astype('u1'))


# ---- the swamp under the tree --------------------------------------------------------------------------------------
RES, REACH = 20, 26


def paint_ground():
    n = 2 * REACH * RES
    g = (np.arange(n) + .5) / RES - REACH
    X, Z = np.meshgrid(g, g)
    p = np.column_stack((X.ravel(), 0 * X.ravel(), Z.ravel()))
    N = lambda s, f, o=3: noise(p, s, f, o).reshape(n, n)
    wx, wz = .30 * N(1, 1.3, 2), .30 * N(2, 1.3, 2)

    def layer(ch, blur):
        m = np.zeros((n, n), 'f4')
        a = np.kron(np.array([[c in ch for c in r] for r in PLAN], 'f4'), np.ones((RES, RES), 'f4'))
        o = int((REACH - HALF) * RES)
        m[o:o + a.shape[0], o:o + a.shape[1]] = a
        m = ndimage.map_coordinates(m, [np.arange(n)[:, None] + wz * RES, np.arange(n)[None, :] + wx * RES], order=1, mode='nearest')
        return ndimage.gaussian_filter(m, blur * RES)
    bog, path, wood = layer('%', .30), layer(':', .22), layer('Tr', .5)
    site = ndimage.gaussian_filter((np.hypot(X, Z) < 14).astype('f4'), 1.6 * RES)
    big, mid, small = N(3, .28), N(4, .8), N(5, 2.6, 2)
    c = np.empty((n, n, 3))
    c[:] = rgb('3f6650')
    lay = lambda c, h, t: c * (1 - t[..., None]) + rgb(h) * t[..., None]
    c = lay(c, '4f7c5c', ease(.0, .5, big + .3 * mid))
    c = lay(c, '33584f', ease(.1, .6, -big + .3 * mid))
    c = lay(c, '5c5d41', site * (.45 + .3 * ease(-.4, .5, mid)))
    c = lay(c, '4a4735', site * .55 * ease(.0, .6, -mid + .2 * small))
    c = lay(c, '82946a', ease(.18, .34, bog) * ease(.62, .44, bog) * .75)
    c = lay(c, '30605b', ease(.42, .55, bog))
    c = lay(c, '264a48', ease(.62, .95, bog + .12 * mid))
    c = lay(c, '5d9088', ease(.6, .9, bog) * ease(.35, .8, N(6, .9) + .25 * np.sin(Z * 5 + 2 * mid)) * .5)
    c = lay(c, '7d7357', ease(.30, .55, path) * .85)
    c = lay(c, '625b45', ease(.30, .55, path) * ease(.1, .5, small + .5 * mid) * .6)
    c = lay(c, '4a4237', ease(.15, .75, wood) * .6)
    c *= (1 + .07 * small + .05 * mid)[..., None]
    far = ease(15.5, 25., np.hypot(X, Z) + .8 * big)
    return (c * (1 - .42 * far[..., None]) + rgb('9fb8a8') * .42 * far[..., None]).astype('f4')


_ground = None


def swamp(k=0, flip=False, shade=None):
    global _ground
    if _ground is None:
        _ground = paint_ground()

    def f(x, z):
        X, Z = np.array(x), np.array(z)
        for _ in range(k % 4):
            X, Z = -Z, X
        if flip:
            X = -X
        q = [(Z + REACH) * RES - .5, (X + REACH) * RES - .5]
        c = np.stack([ndimage.map_coordinates(_ground[..., i], q, order=1, mode='mirror') for i in range(3)], -1)
        if shade is not None:
            s = ndimage.map_coordinates(shade, [(z + REACH) * 4 - .5, (x + REACH) * 4 - .5], order=1, mode='nearest')[..., None]
            c = c * (1 - s * np.array([.66, .55, .46]))
        return c
    return f


def shadow(parts):
    """Soft shade of the crown and of the foot of the trunk on the ground, for one turn."""
    n = 2 * REACH * 4
    crown, foot = np.zeros((n, n)), np.zeros((n, n))
    for q in parts:
        v, f = q['v'], q['f']
        a = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1) / 2
        p = v[f].mean(1)
        lift = p[:, 1:2] * np.array([[.26, -.02]])
        for img, keep, off in ((crown, p[:, 1] > 5, lift), (foot, (p[:, 1] < 2.2) & (p[:, 1] > -.2), 0 * lift + .12)):
            ix = np.floor((p[keep][:, [0, 2]] + off[keep] + REACH) * 4).astype(int)
            ok = ((ix >= 0) & (ix < n)).all(1)
            np.add.at(img, (ix[ok, 1], ix[ok, 0]), a[keep][ok])
    crown = ndimage.gaussian_filter(crown * 16, 3.2)
    foot = ndimage.gaussian_filter(np.minimum(foot * 16, 1.5), 2.2)
    return 1 - (1 - .50 * (1 - np.exp(-crown * .55))) * (1 - .62 * (1 - np.exp(-foot * .9)))


# ---- a fighter for scale -------------------------------------------------------------------------------------------
def fighter(x, z):
    """1.8 tiles tall: boots, red cloak, pale face, red hair, a blade."""
    out = []

    def lathe(rows, cols, cx=0., cz=0., sq=1., n=14):
        a = np.linspace(0, 2 * np.pi, n, endpoint=False)
        v = np.array([[cx + r * np.cos(t), y, cz + r * sq * np.sin(t)] for r, y in rows for t in a])
        m = np.array([[np.cos(t), .35, np.sin(t)] for _ in rows for t in a])
        f = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n) for i in range(len(rows) - 1) for j in range(n)] \
            + [(i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(rows) - 1) for j in range(n)]
        out.append((v, unit(m), np.repeat(np.array([rgb(c) for c in cols]), n, 0), np.array(f)))
    lathe([(.08, 0), (.09, .3), (.07, .5)], ['1d1a22'] * 3, -.10)
    lathe([(.08, 0), (.09, .3), (.07, .5)], ['1d1a22'] * 3, .10)
    lathe([(.33, .20), (.27, .55), (.20, 1.0), (.17, 1.30), (.08, 1.45)], ['8f2c24', 'b23c2b', 'c9503a', 'd9684a', 'd9684a'], 0, 0, .72)
    lathe([(.24, .98), (.25, 1.22), (.17, 1.40)], ['2c2733', '3a3342', '3a3342'], 0, .05, .7)
    lathe([(.05, 1.40), (.12, 1.5), (.13, 1.62), (.08, 1.74), (.01, 1.76)], ['e2b691', 'edc6a2', 'edc6a2', 'e2b691', 'e2b691'], 0, .03)
    lathe([(.10, 1.20), (.15, 1.45), (.165, 1.66), (.10, 1.78), (.01, 1.80)], ['8a2a1c', 'b43c22', 'd05a2e', 'e07a3c', 'e07a3c'], 0, -.05)
    lathe([(.05, .72), (.06, 1.0), (.07, 1.28)], ['edc6a2', '3a3342', '3a3342'], .23, .06)
    b = np.array([[.23, .70, .14], [.29, .68, .14], [.62, 1.62, .10], [.56, 1.64, .10]])
    out.append((b, np.tile([[0, .7, .7]], (4, 1)), np.tile(rgb('dfe6e2'), (4, 1)), np.array([(0, 1, 2), (0, 2, 3)])))
    return [(v + [x, 0, z], n, c, f) for v, n, c, f in out]


# ---- one picture ---------------------------------------------------------------------------------------------------
def placed(tree, k=0, flip=False, height=None):
    out = []
    for p in tree['parts']:
        q = dict(p, v=turn(p['v'], k, flip), n=turn(p['n'], k, flip))
        if tree.get('A') and 'Leaf' in p['mesh']:       # tree A's moss turns to the eye in its shader
            h = p['uv'][:, 0] >= .75
            side = ((p['uv'][:, 0] * 4) % 1 - .5) * 4 * p['n'][:, 0] * 1.087
            q['v'][h, 0] += side[h]
            q['n'][h] = unit(np.array([-.25, .6, .5]))
        if tree.get('A'):
            side = ((p['uv'][:, 0] * 4) % 1 - .5) * 4 * p['n'][:, 0] * 1.087
            q['tex'], q['raw'] = -2, np.column_stack([side, p['n'][:, 1] * 19, p['n'][:, 2] * 8])
        out.append(q)
    return out


def leafy(p):
    return p['mesh'] == 'Leaves' or 'Leaf' in p['mesh']


def shot(tree, size, centre, ppu, k=0, flip=False, men=(), veil=None, ss=SS):
    """men: tiles (x, z) in screen space. veil: opacity of the crown; the nearest leaf wins, as a depth pre-pass gives."""
    parts = placed(tree, k, flip)
    s = Shot(size[0], size[1], centre, ppu, ss)
    s.ground(swamp(k, flip, shadow(parts)))
    for x, z in men:
        for v, n, c, f in fighter(x, z):
            s.draw(v, n, c, f, mark=3)
    for p in parts:
        if not leafy(p):
            s.draw(p['v'], p['n'], p['c'], p['f'], p['uv'], p['tex'], tree['tex'], 1, p.get('raw'))
    under = s.rgb.copy() if veil is not None else None
    for p in parts:
        if leafy(p):
            s.draw(p['v'], p['n'], p['c'], p['f'], p['uv'], p['tex'], tree['tex'], 2, p.get('raw'))
    if veil is not None:
        m = (s.tag == 2)[..., None] * veil
        s.rgb = under * (1 - m) + s.rgb * m
    return s.image()


def label(im, text, size=None, at=(24, 18)):
    d = ImageDraw.Draw(im, 'RGBA')
    font = ImageFont.load_default(size or max(20, im.width // 34))
    x0, y0, x1, y1 = d.textbbox(at, text, font=font)
    d.rounded_rectangle((x0 - 12, y0 - 9, x1 + 12, y1 + 9), 8, (244, 241, 230, 215))
    d.text(at, text, font=font, fill=(43, 32, 41, 255))
    return im


def grid(images, cols, gap=10, back=(233, 236, 226)):
    w, h = images[0].size
    rows = -(-len(images) // cols)
    out = Image.new('RGB', (cols * w + (cols + 1) * gap, rows * h + (rows + 1) * gap), back)
    for i, im in enumerate(images):
        out.paste(im, (gap + i % cols * (w + gap), gap + i // cols * (h + gap)))
    return out


def save(im, path, q=88):
    im.save(path, 'WEBP', quality=q, method=6)
    print(Path(path).name, im.size, f'{Path(path).stat().st_size / 1e3:.0f} KB')
