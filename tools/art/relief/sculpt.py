"""Shape helpers for the relief library. Y is up, one unit is one map tile, colours are the painter's sRGB values.

Trimmed copy of the RogueHalla 3D workshop helpers (studio.py and masonry.py), which made the first landmark models.
"""
from collections import defaultdict
from contextlib import contextmanager
from functools import lru_cache
from math import cos, pi, sin, sqrt, tau
import random

import numpy as np

R = random.Random()
u = R.uniform
choice = R.choice
O = np.zeros(3)
X, Y, Z = np.eye(3)
frame, origin, current, form = np.eye(3), O, '', None
groups = defaultdict(list)


def vec(*p):
    return np.array(p, float)


def unit(a):
    return a / max(1e-10, sqrt(a @ a))


def sat(x):
    return min(1, max(0, x))


def smooth(x):
    t = sat(x)
    return t * t * (3 - 2 * t)


def rot(ax, ay, az):
    a, b, c, d, e, f = cos(ax), sin(ax), cos(ay), sin(ay), cos(az), sin(az)
    return np.array([[c, 0, d], [0, 1, 0], [-d, 0, c]]) @ np.array([[1, 0, 0], [0, a, -b], [0, b, a]]) \
        @ np.array([[e, -f, 0], [f, e, 0], [0, 0, 1]])


@lru_cache(maxsize=4096)
def _hex(c):
    return np.array(tuple(bytes.fromhex(c)), float) / 255


def color(c):
    return _hex(c) if isinstance(c, str) else np.asarray(c, float)


def mix(a, b, t):
    return color(a) * (1 - t) + color(b) * t


def ramp(cols, t):
    """A colour from a space separated list of hex colours, dark to light."""
    if isinstance(cols, str):
        cols = cols.split()
    if isinstance(cols, np.ndarray):
        return cols
    if len(cols) == 1:
        return color(cols[0])
    v = sat(t) * (len(cols) - 1)
    i = min(len(cols) - 2, int(v))
    return mix(cols[i], cols[i + 1], v - i)


def tone(c, amount=.06):
    return color(c) * (1 + u(-amount, amount))


@contextmanager
def local(pos=(0, 0, 0), y=0, x=0, z=0, s=1, basis=None):
    global origin, frame
    old = origin, frame
    origin = frame @ np.asarray(pos, float) + origin
    frame = frame @ (rot(x, y, z) if basis is None else basis) * s
    try:
        yield
    finally:
        origin, frame = old


def reset(seed):
    global frame, origin, current, form
    R.seed(seed)
    frame, origin, current, form = np.eye(3), O, '', None
    groups.clear()


def part(name, shade=None):
    """Later shapes go into this piece. shade(points, normals) returns a brightness for each corner: light that is
    painted on, for rooms where the game's own light is flat."""
    global current, form
    current, form = name, shade


def mesh(points, faces, colors, fx=None, flat=True):
    if not len(faces):
        return
    p = np.asarray(points, float) @ frame.T + origin
    f = np.asarray(faces, int)
    c = np.asarray([color(k) for k in colors]) if isinstance(colors, (list, tuple)) else color(colors)
    if c.ndim == 1:
        c = np.broadcast_to(c, (len(p), 3))
    a = np.asarray((0., 0.) if fx is None else fx, float)
    if a.ndim == 1:
        a = np.broadcast_to(a, (len(p), 2))
    if len(c) != len(p) or len(a) != len(p):
        raise ValueError((current, len(p), len(c), len(a)))
    if np.linalg.det(frame) < 0:
        f = f[:, ::-1]
    groups[current].append((p, f, c, a, flat, form))


def polygon(pts, col, **kw):
    """Convex, corners counter-clockwise as seen from the front."""
    mesh(pts, [(0, j, j + 1) for j in range(1, len(pts) - 1)], col, **kw)


def flat(pts, y, col, **kw):
    """A convex polygon on the floor from (x, z) corners in either order, facing up."""
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1]))
    if isinstance(col, list) and area > 0:
        col = col[::-1]
    polygon([(x, y, z) for x, z in (pts[::-1] if area > 0 else pts)], col, **kw)


def strip(low, high, closed=True):
    f = []
    for j in range(len(low) if closed else len(low) - 1):
        k = (j + 1) % len(low)
        f += [(low[j], high[j], high[k]), (low[j], high[k], low[k])]
    return f


def sections(rows, colors, cap=True, fx=None, smoothed=False, closed=True):
    """Skin over rings of equal length, bottom ring first. cap: True, False, 'top' or 'bottom'."""
    n, m = len(rows[0]), len(rows)
    f = []
    for i in range(1, m):
        f += strip(list(range((i - 1) * n, i * n)), list(range(i * n, (i + 1) * n)), closed)
    if cap and cap != 'top':
        f += [(0, j, j + 1) for j in range(1, n - 1)]
    if cap and cap != 'bottom':
        a = (m - 1) * n
        f += [(a, a + j + 1, a + j) for j in range(1, n - 1)]
    c = np.array([color(k) for k in colors]) if isinstance(colors, (list, tuple)) else color(colors)
    if c.ndim == 2 and len(c) == m:
        c = np.repeat(c, n, axis=0)
    mesh(np.array(rows).reshape(-1, 3), f, c.reshape(-1, 3) if c.ndim == 3 else c, fx, not smoothed)


def ring2(n, phase=0):
    return [(cos(j * tau / n + phase), sin(j * tau / n + phase)) for j in range(n)]


def square(cut=.12):
    r = 1 - cut
    if cut == 0:
        return [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    return [(1, r), (r, 1), (-r, 1), (-1, r), (-1, -r), (-r, -1), (r, -1), (1, -r)]


def lathe(pos, profile, col, n=8, cap=True, shape=None, phase=0, fx=None):
    """Rings from (radius, height[, depth radius])."""
    rows = [[np.asarray(pos) + vec(r * i, h, (other[0] if other else r) * j) for i, j in (shape or ring2(n, phase))]
            for r, h, *other in profile]
    if isinstance(col, str) and ' ' in col:
        col = [ramp(col, j / (len(rows) - 1)) for j in range(len(rows))]
    elif isinstance(col, str):
        col = color(col)
    sections(rows, col, cap, fx)


def block(center, dims, col, cut=0, bevel=0, fx=None, cap=True):
    x, y, z = center
    w, h, d = np.array(dims) * .5
    a, b = ramp(col, 0), ramp(col, 1)
    if bevel > 0:
        t = min(bevel, .65 * min(w, d, h))
        lathe((x, y, z), [(w, -h, d), (w, h - t, d), (w - t, h, d - t)], [a, mix(a, b, .7), b],
              shape=square(cut), fx=fx, cap=cap)
    else:
        lathe((x, y, z), [(w, -h, d), (w, h, d)], [a, b], shape=square(cut), fx=fx, cap=cap)


def post(pos, r, h, col, n=8, **kw):
    lathe(pos, [(r, 0), (r, h)], col, n=n, **kw)


def upright(delta, normal=Z):
    """A frame whose y axis follows delta."""
    dy = unit(np.asarray(delta, float))
    if abs(normal @ dy) > .97:
        normal = X
    dx = unit(np.cross(dy, normal))
    return np.array([dx, dy, np.cross(dx, dy)]).T


def beam(a, b, w, d, col, normal=Z, **kw):
    delta = np.asarray(b, float) - np.asarray(a, float)
    with local((np.asarray(a, float) + b) * .5, basis=upright(delta, normal)):
        block(O, (w, sqrt(delta @ delta), d), col, **kw)


def curve(points, n=3):
    a = np.asarray(points, float)
    if n <= 1:
        return a
    out = []
    for j in range(len(a) - 1):
        p, q, r, s = a[max(0, j - 1)], a[j], a[j + 1], a[min(j + 2, len(a) - 1)]
        for t in np.arange(n) / n:
            out.append(.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t ** 3))
    return np.array(out + [a[-1]])


def pipe(points, radii, paint, n=7, s=1, cap=True, flute=0, squash=1):
    """A tapered limb. paint is a list of hex colours along it, or a function (point, outward) -> colour."""
    p = curve(np.column_stack((np.asarray(points, float), np.broadcast_to(np.asarray(radii, float), len(points)))), s)
    rows, colors, dx = [], [], None
    for j, (*v, r) in enumerate(p):
        dy = unit(p[min(len(p) - 1, j + 1), :3] - p[max(0, j - 1), :3])
        if dx is None or abs(dx @ dy) > .98:
            dx = upright(dy)[:, 0]
        dx = unit(dx - (dx @ dy) * dy)
        dz = np.cross(dx, dy)
        row, cc = [], []
        for k, (a, b) in enumerate(ring2(n)):
            out = dx * a + dz * b * squash
            q = np.array(v) + out * max(.00005, r) * (1 - flute * (k % 2))
            row.append(q)
            cc.append(paint(q, out) if callable(paint) else ramp(paint, j / (len(p) - 1)) * (1 - .9 * flute * (k % 2)))
        rows.append(row)
        colors.append(cc)
    sections(rows, np.array(colors), cap)


def band(center, radius, width, y, col, angles=(0, tau), n=32, fx=None):
    """A flat arc on the floor. col: one colour, or inner and outer."""
    pts, cc, faces, tags = [], [], [], []
    ink = col if isinstance(col, list) else [col, col]
    glow = fx if isinstance(fx, list) else [fx or (0, 0)] * 2
    for i in range(n + 1):
        a = angles[0] + (angles[1] - angles[0]) * i / n
        for e in (0, 1):
            r = radius + width * (e - .5)
            pts.append((center[0] + r * cos(a), y, center[1] + r * sin(a)))
            cc.append(color(ink[e]))
            tags.append(glow[e])
        if i:
            j = 2 * i
            faces += [(j - 2, j, j - 1), (j, j + 1, j - 1)] if angles[1] > angles[0] else [(j - 2, j - 1, j), (j, j - 1, j + 1)]
    mesh(pts, faces, cc, tags)


def gem(center, w, h, d, col, n=4, fx=None):
    lathe(center, [(.0001, -h * .5), (w * .5, 0, d * .5), (.0001, h * .5)], col, n, fx=fx, cap=False)


def lozenge(center, w, h, col, fx=None):
    a = np.array(center, float)
    polygon([a + Y * h * .5, a - X * w * .5, a - Y * h * .5, a + X * w * .5], [ramp(col, v) for v in (1, .65, 0, .65)], fx=fx)


def rock(pos, w, h, d, col, n=7, cut=.65, rough=.18):
    a = ring2(n, u(0, tau))
    r = [u(1 - rough, 1 + rough) for _ in a]
    rows, colors = [], []
    for j, (t, f) in enumerate([(0, .9), (.63, 1), (1, cut)]):
        rows.append([np.asarray(pos) + vec(w * f * r[k] * x, h * (t + (u(-.5, .5) * rough if j else 0)), d * f * r[k] * z)
                     for k, (x, z) in enumerate(a)])
        colors.append([tone(ramp(col, t), .05) for _ in a])
    sections(rows, np.array(colors), True)


def contour(w, h, n=12, point=0):
    """Half circle to pointed arch, from left to right."""
    out = []
    for j in range(n + 1):
        t = -1 + 2 * j / n
        a = abs(t)
        out.append((w * sin(t * pi / 2), h * ((1 - point) * cos(t * pi / 2) + point * (1 - a ** 1.35))))
    return out


def arch(pos, r, rise, w, d, col, point=0, n=12):
    """Extruded arch. pos is the middle of the spring line."""
    pts, faces, cols = [], [], []
    for j, ((ix, iy), (ox, oy)) in enumerate(zip(contour(r, rise, n, point), contour(r + w, rise + w, n, point))):
        for (x, y, z), k in zip([(ix, iy, d / 2), (ox, oy, d / 2), (ox, oy, -d / 2), (ix, iy, -d / 2)], [.47, .96, .83, .17]):
            pts.append(np.asarray(pos) + vec(x, y, z))
            cols.append(ramp(col, k))
        if j:
            faces += strip(list(range(j * 4 - 4, j * 4)), list(range(j * 4, j * 4 + 4)))
    k = n * 4
    faces += [(0, 1, 2), (0, 2, 3), (k, k + 2, k + 1), (k, k + 3, k + 2)]
    mesh(pts, faces, cols)


def arch_panel(pos, r, h, rise, col, point=0, n=12, fx=None):
    x, y, z = pos
    polygon([(x - r, y, z), (x + r, y, z)] + [(x + dx, y + dy + h, z) for dx, dy in reversed(contour(r, rise, n, point))],
            [ramp(col, 0), ramp(col, 0)] + [ramp(col, (dy + h) / (h + rise)) for _, dy in reversed(contour(r, rise, n, point))],
            fx=fx)


def finish():
    """The pieces as (positions, normals, colours, brush and tag, triangles), shared corners joined."""
    out = {}
    for name, items in groups.items():
        rows = []
        for p, f, c, a, is_flat, shade in items:
            normal = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
            size = np.linalg.norm(normal, axis=1)
            f, normal = f[size > 1e-8], normal[size > 1e-8] / size[size > 1e-8, None]
            if not len(f):
                continue
            ix = f.reshape(-1)
            if is_flat:
                n = np.repeat(normal, 3, axis=0)
            else:
                ns = np.zeros_like(p)
                for i in range(3):
                    np.add.at(ns, f[:, i], normal)
                n = (ns / np.maximum(1e-9, np.linalg.norm(ns, axis=1))[:, None])[ix]
            q = c[ix] * (1 if shade is None else shade(p[ix], n)[:, None])
            rows.append(np.column_stack((p[ix], n, np.clip(q, 0, 1), a[ix])))
        data = np.round(np.concatenate(rows), 5)
        vertices, index = np.unique(data, axis=0, return_inverse=True)
        out[name] = vertices, index.reshape(-1, 3)
    return out
