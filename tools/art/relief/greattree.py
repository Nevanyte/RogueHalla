#!/usr/bin/env python3
"""The giant tree of the Plague bog: a pale crag of a trunk under tiers of jade cloud (design A, owner 2026-12-23).

  python3 tools/art/relief/greattree.py            build, check, write GreatTree.bytes
  python3 tools/art/relief/greattree.py --check    build, check, compare with the file in the tree

Y is up, z is south, one unit is one tile, the origin is the middle of the 29 x 29 plan in bog.txt. The plan is read, never
written: wood at foot height is cut to its wall tiles, so what looks solid is solid. Wood is one implicit surface with
bark strokes on it; every leaf mass is a pile of brush dabs whose ragged edge is cut in GreatTree.shader.
The two bytes after the colour of a vertex are (across, along) inside a dab, from .02 to .98; plain surfaces have 0, 0.
Record kind 1 is wood, 3 is leaves. The numbers are the same on every run.
"""
import struct
import sys
from math import pi, tau
from pathlib import Path

sys.dont_write_bytecode = True
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree

from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

import library

np.seterr(all='ignore')     # Apple's maths library reports false alarms in matmul
ROOT = Path(__file__).resolve().parents[3]
FILE = ROOT / 'client-unity/UnityProject/Assets/Resources/Relief/GreatTree.bytes'
PLAN = [r for r in (ROOT / 'crates/rh-sim/src/mapgen/landmarks/signature/bog.txt').read_text().splitlines() if r and r[0] != ';']
WALL = np.array([[c in 'Tr' for c in r] for r in PLAN])
HALF, FINE, STEP, TOP = 14.5, 20, .26, 32.
CAMERA = np.array([0, .78, .6257795])       # from the ground to the eye, for a tree that is not turned

BARK = '1c1514 45332a 755943 a1805e c9a983'
STROKE = '8a6b50 b89773 d8bd98'
BEARD = '1b2524 47544f 7f8b84 abb4a8 c9cdbf'       # the hanging moss: dark where it is rooted, silver below
MOSS = '3a5230 5f7c40 96a556'
INK = '141a26'
MIST = 'dfeee4'
MUD = '150f0d'
# Close watercolour tones: blue-green shade, mid jade, misty jade, and the warm light of the sun.
JADE = ('314f4c 507a6b 789c82 a4bb99 cfd4a8', '34554f 568370 80a488 acc2a0 d5d9ae', '3a5e56 5c8874 8aad90 b5c9a7 dadeb6')


def rgb(s):
    return np.array([[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)] for h in s.split()])


def ramp(cols, t):
    c = rgb(cols)
    v = np.clip(t, 0, 1) * (len(c) - 1)
    i = np.minimum(len(c) - 2, v.astype(int))
    w = (v - i)[..., None]
    return c[i] * (1 - w) + c[i + 1] * w


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def unit(v):
    return v / np.maximum(1e-9, np.linalg.norm(v, axis=-1))[..., None]


def noise(p, seed, octaves=3):
    r = np.random.RandomState(seed)
    out, amp, f = 0, 1., 1.
    for _ in range(octaves):
        for _ in range(3):
            k = r.normal(size=3) * f
            out = out + amp * np.sin(p @ k + r.uniform(0, tau) + 1.3 * np.sin(p @ (r.normal(size=3) * f * .7))) / 3
        amp, f = amp * .5, f * 2.1
    return out


def inside():
    """Tiles from any point to the edge of the wall tiles, positive inside. Corners are rounded inward only."""
    m = np.pad(np.kron(WALL, np.ones((FINE, FINE))), 4 * FINE)
    edge = (ndimage.distance_transform_edt(m) - ndimage.distance_transform_edt(1 - m)) / FINE
    soft = ndimage.gaussian_filter(m, .38 * FINE) > .5
    round_ = (ndimage.distance_transform_edt(soft) - ndimage.distance_transform_edt(~soft)) / FINE
    return np.minimum(edge - .08, round_)


DEPTH = inside()


def depth(x, z):
    return ndimage.map_coordinates(DEPTH, [(z + HALF + 4) * FINE - .5, (x + HALF + 4) * FINE - .5], order=1, mode='nearest')


def curve(pts, n=6):
    p = np.array(pts, float)
    q = np.vstack((2 * p[0] - p[1], p, 2 * p[-1] - p[-2]))
    out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])


def spur(path, width, seed, strands=4, end=.12, fan=1.):
    """A root: a crest that falls away like a mountain ridge, with strands that leave it and dive into the mud."""
    r = np.random.RandomState(seed)
    p = np.array([(x, h, z) for x, z, h in path], float)
    out = [(p, width, end)]
    d = np.gradient(p, axis=0)
    side = unit(np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0])))
    run = np.linspace(0, 1, len(p))
    for k in range(strands):
        sign = 1 if k % 2 else -1
        spread = (.35 + .50 * run + r.uniform(-.1, .1)) * width * fan * (1.15 if k < 2 else .62)
        q = p * [1, .62 if k < 2 else .85, 1] + sign * spread[:, None] * side
        q[-1, 1] = -.12
        out.append((q, width * r.uniform(.42, .56), end * .8))
    return out


# Where roots run: (x, z, height of the crest).
ROOTS = spur([(-2.2, -2.9, 3.9), (-3.4, -4.2, 3.0), (-4.7, -5.6, 2.2), (-5.2, -7.2, 1.2), (-5.5, -8.8, -.1)], .84, 1) \
    + spur([(2.3, -2.4, 5.0), (3.4, -4., 3.3), (4.5, -5.6, 2.2), (5.0, -7.2, 1.2), (5.5, -8.8, -.1)], .84, 2) \
    + spur([(-2.6, 1.9, 3.8), (-4.6, 2.7, 3.0), (-6.4, 3.5, 2.3), (-7.9, 4.6, 1.3), (-9.4, 5.7, -.1)], .88, 3)
# The three free stumps: roots of the same tree that rise from the mud and broke off.
BROKEN = [[(8.1, 1.4, -.05), (8.5, 2.3, .75), (8.6, 3.3, 1.35), (8.4, 4.2, 1.9)], [(-7.2, 11.3, -.05), (-7.5, 10.5, .75), (-7.6, 9.7, 1.4), (-7.4, 9.0, 1.95)],
          [(5.8, 12.2, -.05), (5.5, 11.3, .75), (5.4, 10.4, 1.4), (5.6, 9.8, 1.95)]]
GRAIN = ROOTS + [(np.array([(x, h, z) for x, z, h in path]), .6, .5) for path in BROKEN]     # what the bark strokes follow


def ridges(k, phase, twist, sharp):
    return lambda angle, y: 1 - 2 * np.abs(np.sin(.5 * (k * (angle + twist * y) + phase))) ** sharp


CREST = ridges(8, .6, .13, .8)
FIBRE = ridges(19, 1., .11, 1.)


def middle(y):
    """Where the middle of the trunk is at a height: the old tree leans."""
    k = ease(1.5, 10, np.asarray(y, float))
    return .5 * k, -1.0 * k


def trunk(angle, y, p):
    """Radius of the bole: swollen and deeply folded at the foot, half as wide where it forks."""
    r = np.interp(y, [-1, 0, 1.2, 2.6, 4.2, 6, 8, 10, 13], [5.1, 4.95, 4.5, 3.6, 2.95, 2.55, 2.4, 2.35, 1.3])
    lump = .16 * np.sin(p[..., 1] * 1.1 + 2 * angle) + .12 * np.sin(p[..., 1] * .7 - 3 * angle + 1)
    return r * (1 + .30 * CREST(angle, y) * np.interp(y, [0, 2, 6, 10], [.8, 1, .55, .4]) + .06 * FIBRE(angle, y)) + lump


def blend(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def pit(p, o, size, az):
    """How far a point is from the middle of a hollow: 1 on its wall. size: across, up, deep."""
    d, c, s_ = p - o, np.cos(az), np.sin(az)
    return np.sqrt(((d[..., 2] * c - d[..., 0] * s_) / size[0]) ** 2 + (d[..., 1] / size[1]) ** 2 + ((d[..., 0] * c + d[..., 2] * s_) / size[2]) ** 2)


def surface(limbs, burls, hollows):
    """Points, normals, hollows and triangles of the wood, from a field that is negative inside it."""
    low = np.array([-13.5, -.3, -13.5])
    count = ((np.array([13.5, TOP - 2, 13.5]) - low) / STEP).astype(int) + 1
    ax = [low[i] + STEP * np.arange(count[i]) for i in range(3)]
    x, y, z = np.meshgrid(*ax, indexing='ij')
    p = np.stack((x, y, z), -1)
    x2, z2 = np.meshgrid(ax[0], ax[2], indexing='ij')
    d = depth(x2.ravel(), z2.ravel()).reshape(x2.shape)
    # A low apron of roots covers every wall tile and slopes down to its edge.
    # Spurs run out over it and dive into the mud; between them it is nearly flat.
    flat = np.stack((x2, 0 * x2, z2), -1)
    lane = 1 - np.abs(np.sin(15 * np.arctan2(z2, x2) + .9 * noise(flat * .5, 5, 2))) ** .7
    apron = (.26 + .85 * lane + .10 * noise(flat * 1.9, 6, 2)) * np.clip(d / .9, 0, 1) ** .7 + .10
    for path in BROKEN:
        d = np.where(np.hypot(x2 - np.mean([q[0] for q in path]), z2 - np.mean([q[1] for q in path])) < 2.6, -1., d)
    f = np.where(d[:, None, :] > 0, (y - apron[:, None, :]) * .75, 1.)
    cx, cz = middle(y)
    body = (np.hypot(x - cx, z - cz) - trunk(np.arctan2(z - cz, x - cx), y, p)) * .8
    f = blend(f, np.maximum(body, y - 11.2 - .5 * np.sin(x * 1.3) * np.cos(z * 1.1)), .5)
    for pts, r0, r1 in list(limbs) + ROOTS:
        c = curve(pts)
        r = r0 + (r1 - r0) * np.linspace(0, 1, len(c)) ** .85
        soft = .5 if r0 > .7 else .24 if r0 > .2 else .08
        for a, b, ra, rb in zip(c, c[1:], r, r[1:]):
            pad = max(ra, rb) + 1
            box = tuple(slice(max(0, int((min(a[k], b[k]) - pad - low[k]) / STEP)), max(1, int((max(a[k], b[k]) + pad - low[k]) / STEP) + 2)) for k in range(3))
            q = p[box]
            t = np.clip(((q - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
            f[box] = blend(f[box], np.linalg.norm(q - a - t[..., None] * (b - a), axis=-1) - (ra + (rb - ra) * t), soft)
    for o, r in burls:
        w = np.linalg.norm(p - o, axis=-1)
        f = blend(f, w - r * (1 + .10 * np.sin(p @ [5., 3.1, 4.2]) + .07 * np.sin(p @ [-4., 6.3, 2.2])), .30)
    for o, size, az in hollows:
        w = pit(p, o, size, az)
        over = (p - o) @ [np.cos(az), 0, np.sin(az)]
        f = blend(f, np.maximum((w - 1.34) * min(size[0], size[2]) * .8, over - .16), .30)        # the healed lip round it
        f = -blend(-f, (w - 1) * min(size[0], size[2]), .12)
    # Nothing at foot height leaves the wall tiles; from there up the wood may lean out.
    f = np.where(y < 3, -blend(-f, d[:, None, :] - .42 * np.clip(y, 0, 1.2) + np.maximum(0, y - 1.6) * 1.8, .22), f)
    return skin(f, low)


def stump(path, seed, step=.1):
    """A root that rose from the mud here and broke off: ridged along its length, splintered at the high end."""
    r = np.random.RandomState(seed)
    a, b = np.array(path[0]), np.array(path[-1])
    cells = np.argwhere(ndimage.label(WALL)[0] == ndimage.label(WALL)[0][int((a[1] + b[1]) / 2 + HALF), int((a[0] + b[0]) / 2 + HALF)])
    mid = cells.mean(0)[::-1] + .5 - HALF
    sign = np.sign(b[1] - a[1])
    low = np.array([mid[0] - 1.6, -.3, mid[1] - 2.1])
    ax = [np.arange(low[i], h, step) for i, h in ((0, mid[0] + 1.6), (1, 3.4), (2, mid[1] + 2.1))]
    x, y, z = np.meshgrid(*ax, indexing='ij')
    s, l = x - mid[0], (z - mid[1]) * sign / 1.5
    turn = np.arctan2(l, s)
    edge = (1.03 + .07 * np.sin(7 * turn + r.uniform(0, tau)) - np.hypot(s, l * .97))
    d = np.minimum(edge, depth(x.ravel(), z.ravel()).reshape(x.shape) + .05)
    bend = s + .22 * np.sin(2.2 * l + r.uniform(0, tau))
    lane = 1 - np.abs(np.sin(4.1 * bend + r.uniform(0, tau))) ** .8
    rise = np.interp(l, [-1, -.5, .1, .45, .62, .85, 1], [.14, .50, .92, 1.10, 1.06, .62, .20])
    h = np.clip(d / .75, 0, 1) ** .75 * (.18 + rise * (.80 + .28 * lane)) + .04
    f = (y - h) * .55
    p = np.stack((x, y, z), -1)
    for k in range(3):          # the splinters
        o = np.array([mid[0] - .5 + .2 * k, .7, mid[1] + sign * 1.5 * r.uniform(.28, .55)])
        q = o + [r.uniform(-.18, .18), r.uniform(.45, .85), sign * r.uniform(.05, .4)]
        t = np.clip(((p - o) @ (q - o)) / ((q - o) @ (q - o)), 0, 1)
        f = blend(f, np.linalg.norm((p - o - t[..., None] * (q - o)) * [1.25, 1, .8], axis=-1) - (.24 - .235 * t), .10)
    f = np.where(y < 3, -blend(-f, d + np.maximum(0, y - 1.6) * 1.2, .06), f)
    return skin(f, low, step)


def skin(f, low, STEP=STEP):
    """Naive surface nets: one corner in every cell the surface passes, joined across every edge it cuts."""
    s, n = f < 0, np.array(f.shape) - 1
    c = sum(s[i:n[0] + i, j:n[1] + j, k:n[2] + k].astype(int) for i, j, k in np.ndindex(2, 2, 2))
    active = (c > 0) & (c < 8)
    index = -np.ones(tuple(n), int)
    cells = np.argwhere(active)
    index[active] = np.arange(len(cells))
    total, cuts = np.zeros((len(cells), 3)), np.zeros(len(cells))
    for ax in range(3):
        for o in np.ndindex(2, 2):
            a = np.insert(np.array(o), ax, 0)
            b = a + np.eye(3, dtype=int)[ax]
            va, vb = f[tuple((cells + a).T)], f[tuple((cells + b).T)]
            k = (va < 0) != (vb < 0)
            q = np.repeat(a[None].astype(float), k.sum(), 0)
            q[:, ax] = va[k] / (va[k] - vb[k])
            total[k] += q
            cuts[k] += 1
    pos, faces = low + STEP * (cells + total / cuts[:, None]), []
    for ax in range(3):
        u, v = (ax + 1) % 3, (ax + 2) % 3
        a, b = [slice(None)] * 3, [slice(None)] * 3
        a[ax], b[ax] = slice(0, -1), slice(1, None)
        e = np.argwhere(s[tuple(a)] != s[tuple(b)])
        e = e[(e[:, u] > 0) & (e[:, v] > 0) & (e[:, u] < n[u]) & (e[:, v] < n[v])]
        du, dv = np.eye(3, dtype=int)[u], np.eye(3, dtype=int)[v]
        q = np.array([index[tuple((e - i * du - j * dv).T)] for i, j in ((1, 1), (0, 1), (0, 0), (1, 0))]).T
        turn = ~s[tuple(e.T)]
        q[turn] = q[turn][:, ::-1]
        faces += [q[:, [0, 1, 2]], q[:, [0, 2, 3]]]
    t = np.concatenate(faces)
    g, at = np.stack(np.gradient(f, STEP), -1), ((pos - low) / STEP).T
    normal = unit(np.stack([ndimage.map_coordinates(g[..., i], at, order=1, mode='nearest') for i in range(3)], -1))
    crest = ndimage.map_coordinates(ndimage.gaussian_filter(f, 1.6 * (.26 / STEP) ** .5) - f, at, order=1, mode='nearest')
    t = t[pos[t][:, :, 1].max(1) > -.1]
    used, t = np.unique(t, return_inverse=True)
    return pos[used], normal[used], crest[used], t.reshape(-1, 3)


def moss(p, n, share):
    """How mossy each point is: small patches with ragged edges on what faces up, in all the given share of the low bark."""
    v = .55 * n[:, 1] + .9 * noise(p * .85, 5, 2) + .25 * noise(p * 3.1, 6, 2) - .12 * n[:, 0]
    low = p[:, 1] < 8
    if not low.any():
        return .8 * ease(.45, .8, v)[:, None]
    return ease(-.05, .10, v - np.quantile(v[low & (p[:, 1] > .05)], 1 - share))[:, None] * (1 - ease(8, 11, p[:, 1]))[:, None]


def mossy(p, n):
    return ramp(MOSS, .38 + .30 * n[:, 1] + .30 * noise(p * 2.3, 7, 2))


def bark(p, n, crest):
    """Brown bark: light crests, ink hollows, wet and dark near the water, moss in a few small patches."""
    cx, cz = middle(p[:, 1])
    a = np.arctan2(p[:, 2] - cz, p[:, 0] - cx)
    long_ = noise(np.column_stack((np.cos(a) * 5.5, p[:, 1] * .24, np.sin(a) * 5.5)), 3)
    wide = noise(p * .33, 4, 2)
    v = .50 + .18 * long_ + .10 * wide + np.clip(crest * 3, -.32, .26) + .16 * n[:, 1] \
        + .24 * CREST(a, p[:, 1]) * (1 - ease(5, 8.5, np.hypot(p[:, 0], p[:, 2]))) - .16 * (1 - ease(.5, 3.5, p[:, 1]))
    m = .9 * moss(p, n, .15)
    c = ramp(BARK, np.maximum(v, .16)) * (1 - m) + mossy(p, n) * m
    # Where the root meets the mud it is nearly black: a contact shadow that shows where the wall begins.
    mud = (1 - ease(.10, .62, p[:, 1] + .30 * noise(p * 1.3, 9, 2)))[:, None]
    return np.clip(c + (rgb(MUD)[0] - c) * .9 * mud, 0, 1)


class Dabs:
    """Collects brush dabs and plain surfaces of one piece."""

    def __init__(self, seed):
        self.r, self.v, self.t, self.n = np.random.RandomState(seed), [], [], 0

    def plain(self, points, normals, colours, triangles, drift=0):
        self.v.append(np.column_stack((points, normals, colours, np.zeros(len(points)), np.full(len(points), float(drift)))))
        self.t.append(np.asarray(triangles) + self.n)
        self.n += len(points)

    def dab(self, centre, way, side, light, length, width, colour, kind=0):
        k = len(centre)
        rows = [np.column_stack((centre + way * (length * (b - .5))[:, None] + side * (width * (a - .5))[:, None], light, colour,
                                 np.full(k, (kind + .04 + .92 * a) / 4), np.full(k, .02 + .96 * b))) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]
        i = np.arange(k) * 4 + self.n
        self.v.append(np.stack(rows, 1).reshape(-1, 11))
        self.t += [np.column_stack((i, i + 1, i + 2)), np.column_stack((i, i + 2, i + 3))]
        self.n += 4 * k

    def done(self):
        return np.concatenate(self.v), np.concatenate(self.t)


def strokes(out, limbs, p, n, c, t, count=9000):
    """Long dry strokes along the wood. A stroke whose end leaves the surface is not laid, so none breaks the outline."""
    r = out.r
    area = np.linalg.norm(np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]), axis=1)
    i = r.choice(len(t), count, p=area / area.sum())
    w = r.dirichlet((1, 1, 1), count)[:, :, None]
    q, nn, cc = (p[t[i]] * w).sum(1), unit((n[t[i]] * w).sum(1)), (c[t[i]] * w).sum(1)
    way = np.column_stack((-.05 * q[:, 2], np.ones(count), .05 * q[:, 0]))
    best = np.maximum(0, np.hypot(q[:, 0], q[:, 2]) - np.interp(q[:, 1], [0, 3, 6, 10, 12, 13], [4.6, 3.4, 2.5, 2.3, 1., -3.]))
    for pts, r0, r1 in list(limbs) + GRAIN:
        k = curve(pts, 3)
        for j, (a, b) in enumerate(zip(k, k[1:])):
            s = np.clip(((q - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
            far = np.linalg.norm(q - a - s[:, None] * (b - a), axis=1) - (r0 + (r1 - r0) * j / (len(k) - 1))
            near = far < best
            best[near], way[near] = far[near], unit(b - a)
    way = way - (way * nn).sum(1)[:, None] * nn
    ok = np.linalg.norm(way, axis=1) > .3
    way = unit(way + r.normal(0, .06, (count, 3)) * ok[:, None])
    foot = q[:, 1] < 2.4
    length = np.where(foot, r.uniform(.5, 1.25, count), r.uniform(.9, 2.2, count))
    width = np.where(foot, r.uniform(.07, .16, count), r.uniform(.10, .26, count))
    q = q + nn * .02
    tree = cKDTree(p)
    for s in (-.5, -.25, .25, .5):
        e = q + way * (length * s)[:, None]
        far, j = tree.query(e)
        ok &= (np.abs(((e - p[j]) * n[j]).sum(1)) < .075) & (far < .34) & ((n[j] * nn).sum(1) > .72)
        ok &= (e[:, 1] > 1.6) | (depth(e[:, 0], e[:, 2]) > .04) & (e[:, 1] > .5)
    dark = r.uniform(0, 1, count) < .5
    colour = np.where(dark[:, None], cc * r.uniform(.5, .78, count)[:, None] + rgb(INK)[0] * .1, cc * .7 + ramp(STROKE, r.uniform(.5, 1, count)) * .33)
    out.dab(q[ok], way[ok], unit(np.cross(nn, way))[ok], nn[ok], length[ok], width[ok], np.clip(colour[ok], 0, 1))


BRUSH, LEAF, VEIL, HANG = 0, 1, 2, 3     # what a dab is: the shader reads it from the quarter of `across` it lies in


def mass(out, centre, size, cols, yaw, soft, tuft=1.3, peak=.35, lift=0.):
    """One leaf mass: overlapping round tufts on a flat dome. A tuft is a smooth form with brush dabs that melt into it;
    single leaves are laid on the rim and as a few accents. Light and normals follow the tuft, never the leaf."""
    r = out.r
    centre, size = np.array(centre, float), np.array(size, float)
    phase, ca, sa = r.uniform(0, tau, 3), np.cos(yaw), np.sin(yaw)

    def put(x, z):
        q, a = np.hypot(x, z), np.arctan2(z, x)
        e = 1 + .13 * np.sin(2 * a + phase[0]) + .10 * np.sin(3 * a + phase[1]) + .05 * np.sin(5 * a + phase[2])
        y = np.sqrt(np.clip(1 - q ** 2.2, 0, 1)) * (1 - peak) + np.clip(1 - q, 0, 1) ** 1.1 * peak - .30 * q ** 3
        px, pz = x * e * size[0], z * e * size[2]
        return np.column_stack((centre[0] + px * ca - pz * sa, centre[1] + size[1] * y, centre[2] + px * sa + pz * ca))

    def tone(p, n, q):
        return np.clip(.34 + .18 * n[:, 1] + .30 * np.clip((p[:, 1] - centre[1]) / size[1], -.6, 1.2) - .10 * q ** 2
                       + .09 * noise(p * .55, 9, 2) + .008 * (centre[1] - 12) + lift, .02, .98)

    puffs = []
    for _ in range(1500):
        a, q = r.uniform(0, tau), r.uniform(0, 1) ** (.5 if peak < .6 else .62)
        x, z, pr = q * np.cos(a), q * np.sin(a), tuft * (1.10 - .45 * q) * r.uniform(.70, 1.30)
        o = put(np.array([x]), np.array([z]))[0]
        if all(((o - w[0]) ** 2).sum() > (.66 * (pr + w[1])) ** 2 for w in puffs):
            puffs.append((o, pr, x, z))
    # The shaded underpainting: one low dome under the dabs, so the crown is not hollow and gaps read as depth.
    g, rows = 22, np.array([.02, .28, .50, .68, .82, .80])
    a = np.arange(g) * tau / g
    p = np.concatenate([put(q * np.cos(a), q * np.sin(a)) - [0, .62 * tuft + (.55 if i == 5 else 0), 0] for i, q in enumerate(rows)])
    q = np.repeat(rows, g)
    n = unit(np.column_stack((p[:, 0] - centre[0], np.repeat([3., 3, 3, 2, .6, -1], g), p[:, 2] - centre[2])))
    j, k = [m.ravel() for m in np.meshgrid(np.arange(5), np.arange(g), indexing='ij')]
    A, B, C, D = j * g + k, j * g + (k + 1) % g, (j + 1) * g + k, (j + 1) * g + (k + 1) % g
    out.plain(p, n, ramp(cols, np.clip(tone(p, n, q) - .30, .02, .22)), np.concatenate((np.column_stack((A, B, D)), np.column_stack((A, D, C)))))
    for o, pr, x, z in puffs:
        q = np.hypot(x, z)
        out_ = np.array([x * ca - z * sa, 0, x * sa + z * ca])
        flat = np.array([1.22, .66, 1.22]) * pr
        # The dabs, lying along it.
        for kind, count, length, width in ((BRUSH, 27 if soft else 21, (.80, 1.30), (.58, .92)),
                                           (LEAF, (1.5 + 5 * q ** 3) if soft else (4 + 11 * q ** 2), (.40, .66), (.26, .42))):
            c = int(count * pr * pr + .5)
            if not c:
                continue
            low = r.uniform(0, 1, c) ** (.8 if kind == BRUSH else .55)
            t, a = np.arccos(1 - 1.42 * low), r.uniform(0, tau, c)
            n = np.column_stack((np.sin(t) * np.cos(a), np.cos(t), np.sin(t) * np.sin(a)))
            p = o + n * flat * (r.uniform(.86, 1.06, c) if kind == BRUSH else r.uniform(.98, 1.16, c))[:, None] - [0, .3 * pr, 0]
            way = np.column_stack((np.cos(t) * np.cos(a), -np.sin(t) - .1, np.cos(t) * np.sin(a)))
            way = unit(way + .35 * out_ + r.normal(0, .22, (c, 3)))
            lie = unit(n + [0, .9 if kind == BRUSH else .4, 0])
            way = unit(way - (way * lie).sum(1)[:, None] * lie)
            side = unit(np.cross(lie, way) + n * r.normal(0, .08, c)[:, None])
            v = tone(p, n, q) + r.normal(0, .02 if kind == BRUSH else .045, c) + (0 if kind == BRUSH else .04)
            v = np.maximum(v, .05 if kind == BRUSH else .20)
            out.dab(p, way, side, unit(n * .60 + out_ * .95 * q + [0, .65 - .35 * q, 0]), r.uniform(*length, c), r.uniform(*width, c), ramp(cols, v), kind)
    return put, tone


def strand(out, top, length, cols):
    """A thin hanging thread of moss with small leaves."""
    r = out.r
    k = max(3, int(length / .30))
    y = np.arange(k) * length / k
    sway = .10 * np.sin(y * 1.7 + r.uniform(0, tau))
    p = top + np.column_stack((sway + r.normal(0, .05, k), -y, r.normal(0, .06, k)))
    way = unit(np.column_stack((r.normal(0, .35, k), -np.ones(k), r.normal(0, .35, k))))
    a = r.uniform(0, tau, k)
    out.dab(p, way, unit(np.cross(way, np.column_stack((np.cos(a), 0 * a, np.sin(a))))), np.tile([0, 1., 0], (k, 1)),
            np.linspace(.62, .34, k), np.linspace(.26, .13, k), ramp(cols, np.linspace(.42, .22, k)), LEAF)


def veil(out, height, x, z, wide, deep):
    """Mist between two tiers: a few flat washes the shader draws at a breath of strength."""
    r, k = out.r, 5
    p = np.column_stack((x + r.uniform(-.35, .35, k) * wide, height + r.uniform(-.4, .4, k), z + r.uniform(-.35, .35, k) * deep))
    out.dab(p, np.tile([0, .25, .97], (k, 1)), np.tile([1., 0, 0], (k, 1)), np.tile([0, 1., 0], (k, 1)),
            deep * r.uniform(.8, 1.2, k), wide * r.uniform(.8, 1.2, k), np.tile(rgb(MIST)[0], (k, 1)), VEIL)


# The limbs: (degrees round the trunk, distance, height) of their bends, thickness at the trunk. Heavy, crooked, out and
# down and up again. They leave the four sides free, so every turn of the map shows the trunk and the fork.
LIMBS = [([(40, 0, 7.6), (62, 2.7, 11.2), (44, 5.2, 11.0), (50, 7.6, 9.7), (43, 9.7, 11.2), (48, 11.2, 13.8)], 1.30),
         ([(130, 0, 8.4), (112, 2.3, 12.6), (136, 4.4, 14.2), (126, 6.4, 13.2), (133, 8.0, 15.0), (129, 8.9, 17.4)], 1.12),
         ([(225, 0, 7.0), (208, 2.8, 9.8), (228, 5.6, 10.0), (219, 8.3, 8.6), (226, 10.4, 9.8), (222, 11.8, 12.2)], 1.38),
         ([(318, 0, 8.6), (300, 2.0, 13.4), (326, 3.7, 15.2), (311, 5.6, 16.9), (320, 7.2, 18.0), (315, 7.9, 19.4)], 1.05),
         ([(80, 0, 9.0), (60, .8, 13.6), (120, 1.6, 16.6), (82, 3.3, 18.6), (96, 4.0, 21.4)], .92)]
# The leaf masses: small flat pads in loose layers round every limb end. Degrees, distance, height, size (out, up, across),
# tone, tuft.
MASSES = [(47, 11.2, 14.6, (3.1, .75, 2.7), 0, .80), (62, 9.2, 13.2, (2.3, .55, 2.0), 0, .72), (31, 8.8, 15.7, (2.5, .6, 2.1), 1, .75), (40, 13.2, 13.2, (1.7, .5, 1.6), 0, .66),
          (129, 9.1, 18.2, (3.2, .75, 2.7), 1, .80), (147, 8.0, 16.2, (2.5, .6, 2.0), 0, .72), (113, 7.4, 19.6, (2.2, .6, 1.9), 2, .72), (131, 11.6, 16.6, (1.8, .5, 1.6), 0, .66),
          (222, 11.8, 13.0, (3.3, .75, 2.6), 0, .80), (239, 9.6, 14.3, (2.4, .6, 2.0), 1, .72), (207, 11.0, 11.9, (2.0, .55, 1.8), 0, .72), (226, 13.7, 11.6, (1.6, .5, 1.5), 0, .66),
          (315, 8.0, 20.3, (3.0, .75, 2.7), 2, .80), (333, 7.2, 18.2, (2.3, .6, 2.0), 1, .72), (298, 7.0, 18.0, (2.1, .55, 1.8), 1, .70), (318, 10.6, 18.6, (1.8, .5, 1.6), 1, .66),
          (96, 4.2, 22.4, (3.2, .85, 2.7), 2, .80), (60, 3.4, 20.6, (2.1, .55, 1.8), 1, .70), (160, 3.2, 21.4, (1.9, .55, 1.7), 2, .70)]


def polar(points):
    return np.array([[np.cos(np.radians(a)) * d, h, np.sin(np.radians(a)) * d] for a, d, h in points])


def twig(out, path, radius, seed, tag=1, fine=5, dead=0., thin=.86):
    """A drowned root in the pools: round, bent and mossy, half under water."""
    r = np.random.RandomState(seed)
    c, m = curve(path, fine), 9 if radius > .12 else 6
    d = unit(np.gradient(c, axis=0))
    side = unit(np.cross(d, [0, 1., 0]))
    up = np.cross(side, d)
    w = radius * (1 - np.linspace(0, 1, len(c)) ** 1.6 * thin) * (1 + .12 * np.sin(np.arange(len(c)) * 1.1 + seed))
    w[0] *= .5
    a = np.arange(m) * tau / m
    n = side[:, None] * np.cos(a)[None, :, None] + up[:, None] * np.sin(a)[None, :, None]
    p = (c[:, None] + n * w[:, None, None]).reshape(-1, 3)
    n = n.reshape(-1, 3)
    v = .34 + .22 * n[:, 1] + .10 * noise(p * 2.2, 5, 2)
    m_ = .9 * moss(p, n, .06)
    j, k = [q.ravel() for q in np.meshgrid(np.arange(len(c) - 1), np.arange(m), indexing='ij')]
    A, B, C, D = j * m + k, j * m + (k + 1) % m, (j + 1) * m + k, (j + 1) * m + (k + 1) % m
    out.plain(p, n, ramp(BARK, v + .12 + dead) * (1 - m_) + mossy(p, n) * m_, np.concatenate((np.column_stack((A, D, B)), np.column_stack((A, C, D)))), tag)


def marsh():
    """The lilies, reeds and litter of Relief.bytes as they are, without its dark angular snags."""
    raw = (FILE.parent / 'Relief.bytes').read_bytes()
    a, b = library.read(raw)['Warren/Marsh0']
    p, n, c, tag, t = library.decode(raw[a:b])
    at, back = np.unique(p.round(3), axis=0, return_inverse=True)
    back = back.ravel()
    g = back[t]
    e = np.concatenate((g[:, :2], g[:, 1:]))
    _, piece = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(at), len(at))), False)
    piece = piece[back]
    gone = np.zeros(len(p), bool)
    for k in np.unique(piece):
        m = piece == k
        s, mean = np.ptp(p[m], axis=0), c[m].mean(0)
        gone |= m & (mean[0] > mean[1]) & (max(s[0], s[2]) > .22) & (tag[m].max() < .01)
    keep = ~gone[t].any(1)
    used, faces = np.unique(t[keep], return_inverse=True)
    out = Dabs(5)
    out.v.append(np.column_stack((p, n, c, tag))[used])
    out.t.append(faces.reshape(-1, 3))
    out.n = len(used)
    return out.done()


def hang(out, top, length, width, r, rows=5, dark=0.):
    """Threads of moss that hang from these points. The shader turns each one to the eye and cuts its threads, so what is
    stored is the middle line, the width, a phase and the length (in the normal). top: (n, 3), or (rows, n, 3) laid on wood."""
    n = len(length)
    b = np.linspace(0, 1, rows)
    line_ = top if top.ndim == 3 else top[None] - np.multiply.outer(b, np.column_stack((0 * length, length, 0 * length)))
    phase, tone = r.uniform(-1, 1, n), r.normal(0, .05, n) - dark
    v = []
    for a in (0, 1):
        for k in range(rows):
            col = ramp(BEARD, .12 + .56 * ease(0, .5, b[k]) + .06 * b[k] + tone)
            v.append(np.column_stack((line_[k], np.clip(width / 4, 0, 1), phase, np.clip(length / 8, 0, 1), col, np.full(n, (HANG + .04 + .92 * a) / 4), np.full(n, .02 + .96 * b[k]))))
    v = np.stack(v, 1)
    i = (np.arange(n) * 2 * rows + out.n)[:, None] + np.arange(rows - 1)
    out.v.append(v.reshape(-1, 11))
    out.t += [np.stack((i, i + rows, i + rows + 1), -1).reshape(-1, 3), np.stack((i, i + rows + 1, i + 1), -1).reshape(-1, 3)]
    out.n += 2 * rows * n


FLOOR = 3.4     # moss over open ground ends this high: above every head, name and bar


def beards(out, path, sag, longest, gap, seed, brow=None):
    """Moss under a limb or along the hem of a cloud: groups of threads with bare wood between them, long in the middle."""
    r = np.random.RandomState(seed)
    run = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))))
    s = r.uniform(0, gap)
    while s < run[-1]:
        k, half = r.randint(5, 11), r.uniform(.45, 1.2)
        reach = longest * r.uniform(.5, 1.)
        o = np.clip(r.normal(0, .5, k), -1, 1)
        at = np.clip(s + o * half, 0, run[-1])
        top = np.column_stack([np.interp(at, run, path[:, i]) for i in range(3)]) + np.column_stack((r.normal(0, .10, k), -sag - .4 * r.uniform(0, 1, k) ** 2, r.normal(0, .10, k)))
        length = reach * (1 - .55 * np.abs(o)) * r.uniform(.45, 1.1, k)
        length = np.minimum(length, top[:, 1] - FLOOR)
        if brow is not None:        # nothing hangs over the old face
            a = np.angle(np.exp(1j * (np.arctan2(top[:, 2], top[:, 0]) - np.radians(brow))))
            length = np.where((np.abs(a) < .95) & (np.hypot(top[:, 0], top[:, 2]) < 6), np.minimum(length, top[:, 1] - 7.6), length)
        ok = length > .5
        hang(out, top[ok], length[ok], (r.uniform(.6, 1.3, k) * (.75 + .11 * length))[ok], r)
        s += half + gap * r.uniform(.5, 1.6)


def shelves(out, spot, normal, count, size, r):
    """Shelf fungi, one above the other like steps: ochre with a pale rim, dark below."""
    up = np.array([0, 1., 0])
    for k in range(count):
        out_ = unit((normal * [1, 0, 1])[None])[0]
        side = np.cross(up, out_)
        o = spot + up * (k * size * .95) + side * r.uniform(-.35, .35) * size * 1.6 - out_ * .12
        w = size * r.uniform(.7, 1.15) * (1 - .10 * k)
        a = np.linspace(-pi / 2, pi / 2, 9)
        ring = np.array([side * np.sin(t) * w * 1.15 + out_ * np.cos(t) * w for t in a])
        rows = [np.repeat(o[None] + up * .16 * w, 9, 0), o + ring * .72 + up * .12 * w, o + ring - up * .02 * w, o + ring * .8 - up * .14 * w, np.repeat(o[None] - up * .22 * w, 9, 0)]
        ns = [np.tile(up, (9, 1)), np.tile(unit((up + .2 * out_)[None])[0], (9, 1)), unit(ring + up * .3 * w), np.tile(-up, (9, 1)), np.tile(-up, (9, 1))]
        cs = [rgb('6e4a2a')[0], rgb('b5803f')[0], rgb('ead9ae')[0], rgb('5d4630')[0], rgb('2c2119')[0]]
        i = np.arange(8)
        t = np.concatenate([np.concatenate((np.column_stack((j * 9 + i, j * 9 + i + 1, j * 9 + i + 10)), np.column_stack((j * 9 + i, j * 9 + i + 10, j * 9 + i + 9)))) for j in range(4)])
        out.plain(np.concatenate(rows), np.concatenate(ns), np.concatenate([np.tile(c, (9, 1)) for c in cs]), t, .25)


POOL = np.array([[c == '%' for c in r] for r in PLAN])


def driftwood(out):
    """Drowned roots, of the tree's own bark, each wholly in the water: none lies across a pool's rim. Low and walked
    over: their corners carry the tag (0, 1)."""
    m = np.pad(np.kron(POOL, np.ones((FINE, FINE))), 4 * FINE)
    wet = ndimage.distance_transform_edt(m) / FINE
    r, laid = np.random.RandomState(3), []
    for i, (x, z) in enumerate(((-9.5, 6.4), (9.6, -5.8), (6.2, 9.2), (-8.4, -7.6), (-3.2, 10.2), (11.2, 1.6))):
        best = None
        for _ in range(900):
            o, turn, long_ = np.array([x + r.normal(0, 1.1), 0, z + r.normal(0, 1.1)]), r.uniform(0, tau), r.uniform(.75, 1.7)
            way, side = np.array([np.cos(turn), 0, np.sin(turn)]), np.array([-np.sin(turn), 0, np.cos(turn)])
            ends = np.array([o - way * long_, o, o + way * long_, o - way * long_ * .4 + side * .85, o + way * long_ * .7 - side * .75])
            room = ndimage.map_coordinates(wet, [(ends[:, 2] + HALF + 4) * FINE, (ends[:, 0] + HALF + 4) * FINE], order=1).min()
            if room > .42 and (best is None or long_ > best[3]):
                best = o, way, side, long_
        if best is None:
            continue
        o, way, side, long_ = best
        q = [o - way * long_ + [0, -.16, 0], o - way * long_ * .4 + side * .14 + [0, .10, 0], o + way * long_ * .3 - side * .10 + [0, .13, 0], o + way * long_ + side * .1 + [0, -.10, 0]]
        twig(out, q, .13 + .03 * long_, i)
        twig(out, [q[1], q[1] + way * .2 + side * .4 + [0, .16, 0], q[1] + way * .3 + side * .7 + [0, .20, 0]], .09, 10 + i)
        twig(out, [q[2], q[2] + way * .20 - side * .35 + [0, .06, 0], q[2] + way * .5 - side * .6 + [0, -.10, 0]], .09, 20 + i)
        laid.append(long_)
    print(len(laid), 'drowned roots, all in the water')


def knees(out):
    """Groups of root ends that stand up round the foot, all on wall tiles."""
    r, spots = np.random.RandomState(12), []
    for _ in range(6000):
        a, d = r.uniform(0, tau), r.uniform(4.9, 9.5)
        x, z = d * np.cos(a), d * np.sin(a)
        room = depth(np.array([x]), np.array([z]))[0]
        if .34 < room < 1.2 and np.sin(3 * a + 1) > -.2 and all(np.hypot(x - q[0], z - q[1]) > .55 for q in spots):
            spots.append((x, z))
            h = r.uniform(.55, 1.35) * (1 if len(spots) % 3 else .7)
            lean = r.normal(0, .07, 2)
            twig(out, [(x, -.1, z), (x + lean[0], h * .55, z + lean[1]), (x + 2 * lean[0], h + .25, z + 2 * lean[1])], min(.27, room * .8), 60 + len(spots), 0, 3, .06, .70)
        if len(spots) == 26:
            break


def tree(face=False):
    """face: the same tree whose hollow, burls and beard hint at a tired old face on its west side."""
    limbs = [(polar(path) + np.column_stack([k * np.exp(-np.arange(len(path)) * .8) for k in (.5, np.zeros(1)[0], -1.)]), r0, .26) for path, r0 in LIMBS]

    def on(az, h, sink=0.):
        """A point on the bole."""
        a = np.radians(az)
        cx, cz = middle(h)
        d = np.array([np.cos(a), 0, np.sin(a)])
        o = np.array([cx, h, cz])
        return o + d * (float(trunk(np.array(a), np.array(float(h)), o + d * 2.5)) - sink)

    burls = [(on(70, 6.6, .1), .72), (on(300, 4.9, .1), .62), (on(20, 8.2, .1), .55), (on(250, 7.6, .15), .60)]
    for k, at, r0 in ((0, .55, .85), (1, .42, .62), (2, .50, .95), (3, .55, .55)):
        c = curve(limbs[k][0])
        burls.append((c[int(at * len(c))] + [0, -.25, 0], r0 * .85))
    if face:
        w = 187
        hollows = [(on(w - 21, 5.65, .0), (.50, .42, .75), np.radians(w - 20)), (on(w + 21, 5.5, .0), (.54, .38, .75), np.radians(w + 21))]
        burls += [(on(w - 26, 6.75, .22), .52), (on(w + 26, 6.55, .20), .58), (on(w - 9, 6.95, .28), .42), (on(w + 10, 6.9, .28), .44), (on(w, 4.75, -.12), .52), (on(w, 5.4, 0), .36),
                  (on(w, 6.0, .12), .30), (on(w - 34, 4.9, .05), .55), (on(w + 35, 4.8, .05), .60)]
    else:
        hollows = [(on(191, 4.7, .1), (.90, 1.45, 1.4), np.radians(191))]
        burls += [(on(240, 5.6, .05), .66), (on(164, 6.8, .05), .55), (on(226, 6.9, .1), .40)]
    p, n, crest, t = surface(limbs, burls, hollows)
    whole = len(p)
    for k, path in enumerate(BROKEN):
        q = stump(path, 40 + k)
        t = np.concatenate((t, q[3] + len(p)))
        p, n, crest = np.concatenate((p, q[0])), np.concatenate((n, q[1])), np.concatenate((crest, q[2] * 4 - .05))
    c = bark(p, n, crest)
    for o, size, az in hollows:
        c = c + (rgb('0d0a0b')[0] - c) * (1 - ease(.90, 1.22, pit(p, o, size, az)))[:, None] * .96
    for o, r0 in burls:      # rings of light and dark on a burl
        w = np.linalg.norm(p - o, axis=1)
        k = (1 - ease(r0 * 1.0, r0 * 1.35, w))[:, None]
        c = c * (1 + k * (.16 * np.sin(p[:, 1] * 11 + 3 * noise(p * 1.5, 8, 1)) + .10)[:, None])
    c = np.clip(c, 0, 1)
    wood = Dabs(77)
    wood.plain(p, n, c, t)
    free = np.ones(len(p), bool)
    for o, size, az in hollows:
        free &= pit(p, o, size, az) > 1.3
    for o, r0 in burls:
        free &= np.linalg.norm(p - o, axis=1) > r0 * 1.2
    strokes(wood, limbs, p, n, c, t[free[t].all(1)], 7000)
    driftwood(wood)
    knees(wood)
    r = np.random.RandomState(21)
    # Dead wood above the leaves, like antlers.
    cx, cz = middle(10)
    for k, (path, r0) in enumerate((([(0, 9.6, 0), (-1.0, 13.6, .5), (-2.6, 17.4, .3), (-2.3, 21.4, 1.0), (-3.7, 25.4, .8)], .52), ([(-2.5, 17.0, .3), (-4.6, 19.6, -.3), (-4.9, 22.6, -.9)], .27),
                                    ([(-2.4, 20.6, .9), (-.9, 23.0, 1.7), (-1.0, 25.4, 1.9)], .22), ([(-4.7, 20.2, -.4), (-6.2, 21.6, .1), (-6.5, 23.4, .2)], .15), ([(-3.0, 23.6, .9), (-4.6, 24.6, 1.5), (-4.9, 26.0, 1.6)], .13),
                                    ([(0, 9.8, 0), (1.6, 13.4, -1.6), (2.0, 16.6, -3.2), (3.6, 19.8, -3.4)], .40), ([(1.9, 16.0, -2.9), (.7, 18.6, -4.4), (.9, 20.6, -4.9)], .20))):
        twig(wood, np.array(path) + [cx, 0, cz], r0, 80 + k, 0, 6, .22, .80)
    # Crooked side branches.
    for k, (path, r0, _) in enumerate(limbs):
        c_ = curve(path)
        for at in (.40, .62, .80):
            q, o = c_[int(at * len(c_))], r.normal(0, 1, 3) * [1, .3, 1]
            out_ = unit((q * [1, 0, 1])[None])[0] * .8 + o * .5
            twig(wood, [q, q + out_ * 1.1 + [0, .7, 0], q + out_ * 2.0 + [0, .5, 0], q + out_ * 2.7 + [0, 1.6, 0]], .24, 120 + 10 * k + int(at * 10), 0, 4, 0., .8)
    tree_ = cKDTree(p[:whole])
    for az, h, count, size in ((236, 2.7, 4, .74), *(() if face else ((160, 3.9, 3, .56),)), (58, 3.6, 4, .72), (300, 5.6, 3, .62), (120, 6.4, 3, .55)):
        i = tree_.query(on(az, h))[1]
        shelves(wood, p[i], n[i], count, size, r)
    leaf = Dabs(11)
    for (a, d, h, size, cols, tuft) in MASSES:
        spot = polar([(a, d, h)])[0]
        put, _ = mass(leaf, spot, size, JADE[cols], np.radians(a), False, tuft)
        b = np.linspace(0, tau, 40)
        q = .84 + .06 * np.sin(5 * b + a)
        beards(leaf, put(q * np.cos(b), q * np.sin(b)), .48, 9.5 if size[0] > 2.8 else 6.5, 1.05, int(a) + 300, 187 if face else None)
        # Its underside: deep shade that shows past the hem, so the pad stands off whatever is behind it.
        k = int(15 * (size[0] + size[2]) / 2 * 1.3)
        b, q = leaf.r.uniform(0, tau, k), leaf.r.uniform(.84, 1.04, k)
        o = put(q * np.cos(b), q * np.sin(b)) - [0, .42, 0] - np.outer(leaf.r.uniform(0, .35, k), [0, 1, 0])
        w_ = unit(np.column_stack((-np.sin(b + np.radians(a)), 0 * b, np.cos(b + np.radians(a)))))
        leaf.dab(o, w_, unit(np.cross(w_, np.tile([0, 1., 0], (k, 1)))), np.tile([0, .2, 0], (k, 1)) + .9 * unit(o * [1, 0, 1] - spot * [1, 0, 1]), leaf.r.uniform(.9, 1.5, k), leaf.r.uniform(.6, .95, k), ramp('0f2426 1d3f3f', leaf.r.uniform(0, 1, k)), BRUSH)
        # What carries it.
        near = min(((np.linalg.norm(q_ - spot), i_, j_) for i_, (path, _, _) in enumerate(limbs) for j_, q_ in enumerate(curve(path))))
        q_ = curve(limbs[near[1]][0])[max(0, near[2] - 3)]
        if near[0] > .8:
            twig(wood, [q_, q_ * .5 + spot * .5 - [0, .7, 0], spot - [0, .25, 0]], .26, 500 + int(a), 0, 4, 0., .7)
    for k, (path, r0, r1) in enumerate(limbs):
        c_ = curve(path)
        c_ = c_[len(c_) // 5:]
        beards(leaf, c_, r0 * .45, 8.0, 1.0, 400 + k, 187 if face else None)
    beards(leaf, np.array([(-1.0, 13.6, .5), (-2.6, 17.4, .3)]) + [cx, 0, cz], .15, 2.6, .9, 410)
    beards(leaf, np.array([(-2.6, 18.2, .3), (-4.6, 19.6, -.3), (-6.2, 21.6, .1)]) + [cx, 0, cz], .1, 3.0, .8, 411)
    beards(leaf, np.array([(2.0, 16.6, -3.2), (3.6, 19.8, -3.4)]) + [cx, 0, cz], .1, 2.6, .8, 412)
    # Moss that lies on the bole, from under the fork and the burls.
    b = np.linspace(0, 1, 5)
    sites = [(az, 8.6, 2.6) for az in (8, 78, 100, 262, 285, 350)] + [(246, 7.2, 3.4), (66, 6.8, 2.6), (290, 5.4, 2.4)]
    sites += [(187, 4.25, 3.3), (176, 4.4, 2.6), (198, 4.35, 2.8), (187, 4.0, 2.8), (178, 4.6, 1.4), (196, 4.55, 1.4)] if face else [(236, 5.0, 2.4), (170, 7.6, 2.4), (212, 7.9, 1.6)]
    for az, h, long_ in sites:
        k = r.randint(5, 9)
        aa, ll = az + r.normal(0, 6 if face and 162 < az < 212 else 10, k), long_ * r.uniform(.45, 1.05, k)
        drop = .7 * r.uniform(0, 1, k) ** 2
        rows = np.array([[on(aa[j], max(1.0, h - drop[j] - ll[j] * q), -.55 if face and 170 < az < 204 else -.22) for j in range(k)] for q in b])
        room = depth(rows[..., 0].ravel(), rows[..., 2].ravel()).reshape(5, k)
        rows[..., 0] *= np.where(room < .3, .82, 1)
        rows[..., 2] *= np.where(room < .3, .82, 1)
        hang(leaf, rows, ll, r.uniform(.40, .80, k), r)
    # Ferns in the fork, and a few vines.
    for k in range(16):
        a, long_ = r.uniform(0, tau), r.uniform(1.1, 1.9)
        q = np.linspace(.12, 1, 6)[:, None]
        rib = np.array([cx, 11.1, cz]) + q * long_ * np.array([np.cos(a), 0, np.sin(a)]) + (np.sin(q * 2.4) * .8 * long_ * .7) * [0, 1, 0]
        for s_ in (-1, 1):
            w = unit(np.tile([np.cos(a) - s_ * np.sin(a) * 1.3, .1, np.sin(a) + s_ * np.cos(a) * 1.3], (6, 1)))
            leaf.dab(rib + w * .16, w, unit(np.cross(w, np.tile([0, 1., 0], (6, 1)))), np.tile([0, 1., 0], (6, 1)), np.linspace(.62, .28, 6), np.linspace(.24, .12, 6), ramp(MOSS, np.linspace(.35, .85, 6)), LEAF)
    for k, at, long_ in ((0, .62, 4.4), (2, .45, 3.4), (1, .7, 5.5), (3, .5, 6.0), (4, .6, 5.0)):
        c_ = curve(limbs[k][0])
        o = c_[int(at * len(c_))]
        strand(leaf, o, min(long_, o[1] - 6.3), JADE[0])
    veil(leaf, 16.5, -3, 3, 9, 5)
    return {'Warren/TreeWood': (*wood.done(), 1), 'Warren/TreeLeaf': (*leaf.done(), 2), 'Warren/TreeMarsh': (*marsh(), 3)}


def tiles(wood, low=.12, high=1.6):
    """Share of every tile of the plan that shows wood higher than low from straight above, and for every point
    of wood between low and high that is over floor, how far it is from the wall."""
    v, t = wood
    q = v[t[~((v[t[:, 0], 9] == 0) & (v[t[:, 0], 10] == 1))]][:, :, :3]      # without the driftwood
    grid = np.full((29 * FINE, 29 * FINE), -1.)
    for a, b, c in q:
        x0, z0 = np.maximum(0, np.floor((np.minimum(np.minimum(a, b), c)[[0, 2]] + HALF) * FINE)).astype(int)
        x1, z1 = np.minimum(29 * FINE - 1, np.ceil((np.maximum(np.maximum(a, b), c)[[0, 2]] + HALF) * FINE)).astype(int)
        if x1 < x0 or z1 < z0:
            continue
        px, pz = np.meshgrid((np.arange(x0, x1 + 1) + .5) / FINE - HALF, (np.arange(z0, z1 + 1) + .5) / FINE - HALF)
        e, f = b - a, c - a
        det = e[0] * f[2] - e[2] * f[0]
        if abs(det) < 1e-9:
            continue
        u = ((px - a[0]) * f[2] - (pz - a[2]) * f[0]) / det
        w = (e[0] * (pz - a[2]) - e[2] * (px - a[0])) / det
        k = (u >= 0) & (w >= 0) & (u + w <= 1)
        s = grid[z0:z1 + 1, x0:x1 + 1]
        s[k] = np.maximum(s[k], (a[1] + u * e[1] + w * f[1])[k])
    share = (grid > low).reshape(29, FINE, 29, FINE).mean((1, 3))
    foot = q.reshape(-1, 3)
    foot = foot[(foot[:, 1] > low) & (foot[:, 1] < high)]
    wall = np.pad(WALL, 1)
    ix, iz = (np.floor(foot[:, [0, 2]] + HALF).astype(int) + 1).T
    over = foot[~wall[iz, ix]]
    away = ndimage.distance_transform_edt(~np.kron(WALL, np.ones((FINE, FINE), bool))) / FINE
    ix, iz = np.clip(((over[:, [0, 2]] + HALF) * FINE).astype(int), 0, 29 * FINE - 1).T
    return share, away[iz, ix]


def check(pieces):
    share, out = tiles(pieces['Warren/TreeWood'][:2])
    assert not (out > .1).any(), ('wood at foot height over floor', out.max())
    assert share[WALL].min() > .5, ('a wall tile with too little wood', share[WALL].min())
    leaf = pieces['Warren/TreeLeaf'][0]
    moss = leaf[:, 9] > .75
    assert leaf[~moss, 1].min() > 6, 'leaves hang into the fight'
    low = leaf[moss & (leaf[:, 1] < FLOOR - .01)]
    assert (depth(low[:, 0], low[:, 2]) > 0).all(), 'low moss over open floor'
    print(f'{WALL.sum()} wall tiles, wood on {share[WALL].min():.0%} of the barest and {share[WALL].mean():.0%} on average; foot-height wood reaches {out.max(initial=0):.2f} tile over floor')
    for name, (v, t, _) in pieces.items():
        print(name, len(v), 'corners', len(t), 'triangles', v[:, :3].min(0).round(1), v[:, :3].max(0).round(1))


def pack(pieces):
    return library.MAGIC + struct.pack('<i', len(pieces)) + b''.join(library.encode(n, v, t, k) for n, (v, t, k) in pieces.items())


if __name__ == '__main__':
    made = tree('--face' in sys.argv)
    check(made)
    raw = pack(made)
    if '--bare' in sys.argv:         # the pools without the tree, to measure its outline in a picture
        one = np.zeros((3, 11))
        one[:, 0], one[:, 1], one[:, 5] = [0, .01, 0], [-3, -3, -2.99], 1
        made = {n: (one, np.array([[0, 1, 2]]), k) if 'Marsh' not in n else (v, t, k) for n, (v, t, k) in made.items()}
        raw = pack(made)
    if '--check' in sys.argv:
        if FILE.read_bytes() != raw:
            sys.exit('GreatTree.bytes is not what this script makes')
    else:
        FILE.write_bytes(raw)
        print('wrote', FILE.name, len(raw), 'bytes')
