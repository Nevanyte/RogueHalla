"""Plain, heavy forms: straight slopes, masses that lean inward, rings of long stones, and what settles on them."""
import numpy as np

from clay import WASH, X, Y, Z, noise, ramp, unit
from gothic import box, courses, ink, loft, oblong, slates


def slope(m, a, b, c, d, rows, cols, seed, col=None, lift=.09, lo=.36, hi=.74, gone=0, shine=True, L=None):
    """A flat roof slope of heavy slabs (or boards) with its eave from a to b and its upper edge from d to c."""
    a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d))
    S = lambda u, v: (a + np.multiply.outer(np.asarray(u, float), b - a)) * (1 - np.asarray(v, float))[..., None] + (d + np.multiply.outer(np.asarray(u, float), c - d)) * np.asarray(v, float)[..., None]
    n = np.cross(b - a, d - a)
    n = unit(n if n[1] > 0 else -n)
    slates(m, S, n, col or L.roof, L.ink, rows, cols, seed, lo, hi, gone, 0, .4, lift=lift, eave=False)
    q = [a + (b - a) * t + n * (lift + .03) + (d - a) * .015 for t in (.02, .5, .98)]           # the eave catches the sky
    if shine:
        ink(m, q, unit(n * [1.5, .6, 1.5]), [.03, .08, .03], L.edge, .012, 7)
    return S, n


def batter(m, c, y0, y1, w0, w1, seed, size=(.46, .92), tone=.0, hole=None, L=None):
    """A square mass of cut basalt that leans inward as it rises. w0, w1: half width and half depth at its foot and its top.
    hole: (half width, from, to) left free of stones on the front."""
    c = np.asarray(c, float)
    ys = np.linspace(y0, y1, 5)
    at = lambda y: np.array(w0) + (np.array(w1) - np.array(w0)) * (y - y0) / (y1 - y0)
    loft(m, [oblong(c, *at(y), y, .12) for y in ys], [.28 + tone, .34 + tone, .40 + tone, .46 + tone, .52 + tone], L.stone, top=False)
    for i, n in enumerate((Z, -Z, X, -X)):
        k = 0 if abs(n[2]) else 1
        a0, a1 = w0[k], w1[k]
        d0, d1 = w0[1 - k], w1[1 - k]
        H = np.hypot(y1 - y0, d0 - d1)
        up = unit(Y * (y1 - y0) + n * (d1 - d0))
        r = np.cross(Y, n)
        with m.at(c + n * d0 + Y * y0, np.column_stack((r, up, np.cross(r, up)))):
            w = lambda v: a0 + (a1 - a0) * v / H

            def inside(u, v):
                ok = np.abs(u) < w(v) - .13
                if hole and i == 0:
                    ok &= ~((np.abs(u) < hole[0]) & (v > hole[1] - y0) & (v < hole[2] - y0))
                return ok
            courses(m, Z, (0, 0, 0), -a0, a0, .02, H - .02, inside, L.stone, lambda u, v: .46 + tone + .16 * v / H + .10 * np.sign(noise(np.array([[u * 2.1, v * 2.3, seed + i]]), 3, 1., 1)[0] - .62), *size, lift=.03, seed=seed * 5 + i, joint=.016)
            yield i, n, H, w


def collar(m, c, y, h, w, d, t, col=None, tone=.12, worn=.045, L=None):
    """A square ring of four long stones (or iron bars): outer half width w, half depth d, t thick."""
    x, _, z = c
    for a, b in (((x - w, y, z + d - t), (x + w, y + h, z + d)), ((x - w, y, z - d), (x + w, y + h, z - d + t)), ((x - w, y, z - d + t), (x - w + t, y + h, z + d - t)), ((x + w - t, y, z - d + t), (x + w, y + h, z + d - t))):
        box(m, a, b, col or L.stone, tone, '', worn)


def cover(m, G, N, seed, f0, thick=.09, wrap=False, most=220, col=None):
    """Moss or snow on any grid of points G with normals N. f0: how willingly it grows there."""
    a, b = G.shape[:2]
    p, n = G.reshape(-1, 3), N.reshape(-1, 3)
    f = .75 * noise(p, seed, .6, 2) + .62 * noise(p, seed + 1, 1.7, 2) - .72 + np.asarray(f0, float).ravel()
    q = p + n * (.02 + .05 * (f * 6).clip(-1.4, 1) + thick * f.clip(0, 1))[:, None]
    i, j = np.meshgrid(np.arange(a - 1), np.arange(b if wrap else b - 1), indexing='ij')
    A, B = (i * b + j).ravel(), (i * b + (j + 1) % b).ravel()
    g = np.vstack((np.column_stack((A, B, B + b)), np.column_stack((A, B + b, A + b))))
    g = g[(f[g] > 0).any(1)]
    if not len(g):
        return
    t = q[g]
    d = (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * n[g].mean(1)).sum(1)
    g[d < 0] = g[d < 0][:, ::-1]
    use, back = np.unique(g, return_inverse=True)
    m.add(q[use], back.reshape(-1, 3), ramp(col, .28 + .22 * (f[use] * 5).clip(0, 1) + .26 * f[use].clip(0, 1) + .22 * noise(p[use], seed + 2, 1.9, 2)), WASH, crease=180)
    k = np.flatnonzero((f > -.05) & (f < .30))              # its edge breaks up into tufts
    k = m.r.permutation(np.tile(k, 3))[:most]
    m.dabs(q[k] + n[k] * .03 + m.r.normal(size=(len(k), 3)) * .10 * (1 - np.abs(n[k])), n[k], .21, ramp(col, .42 + .30 * m.r.rand(len(k))), tilt=.22, down=(0, -1, 0))
