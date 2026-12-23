"""What both burrows share: cut stone of an older house that has gone into soft ground, and on it whatever grows in a warm swamp.

Everything is straight and heavy: flat lintels, square openings, round cypress posts, packed clay, thick roofs with wide eaves.
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

from bits import flags, lantern
from clay import GRAIN, WASH, Model, Plan, X, Y, Z, noise, ramp, rot, unit
from gothic import UP, Look, ashlar, bank, basis, box, brush, foot, ink, loft, oblong, posts, slates, strip
from palette import PLAGUE as P

L = Look(stone='1a1912 38352a 625d4b 8a836a b1aa8e', roof='14130f 332d24 5c5243 867a66 b0a48c', oak='120e0a 2e2118 574130 82664b a88a69',
         iron='0b0d0d 191d1d 2c3332 4e5856', light='141f10 4a5f22 a9ba58 eceab0', ink='0b1211', edge='c9c6a4')
CLAY = '33251b 6a5039 a5835f cbab83 e2caa4'
REED = '241c11 5d4c2f 9f8a5f cbb688 e6d7ae'
MOSS = '1c2a1e 3f5838 6f8c58 9bb47c c4d2a2'
HANG = '6d7f6c', 'a3b196'
FLOOR, JOINT = '50554b 676b5c 838672', '1b2a26'
TURN = rot('y', -90)                                        # the plan has its doors at the sides; here they are front and back
DOOR, TOP = .5, 1.45                                        # middle of the front door; height of the stone walls


def low(name, seed):
    """Stone walls of large blocks, moss on their feet, a quiet floor."""
    p = Plan('burrow')
    m = Model(name, seed, dict(P, shade='26302a'))
    for f in p.faces():
        out = f[5] == 'out'
        ashlar(m, f, TOP, L.stone, .20 if out else .05, .48 if out else .42, 1.05, tone=.06 if out else .10)
        if out:
            foot(m, f, L.stone)
    m.caps(p, lambda q: np.full(len(np.atleast_2d(q)), TOP + .06), L.stone, .16, 2.2, 0., .004, batter=.10, bevel=.03, tone=lambda q: .14)
    flags(m, p, FLOOR, JOINT, wob=.01, tone=lambda q: .04)
    bank(m, p, MOSS, .42, vary=.36)
    return m


def cushion(m, at, w, d, seed=1):
    """Moss on a level ledge: ragged, thin at its edge."""
    u, v = np.meshgrid(np.linspace(-1, 1, 9), np.linspace(-1, 1, 7), indexing='ij')
    G = np.stack((at[0] + u * w, np.full(u.shape, at[1]), at[2] + v * d), -1)
    growth(m, G, np.broadcast_to(Y, G.shape), seed, .34 - .55 * np.maximum(np.abs(u), np.abs(v)) ** 3, .06, most=14)


def window(m, c, n, w=.44, h=.30):
    """A square opening that has almost gone into the ground, under one flat stone."""
    with m.at(c, basis(n)):
        m.add([(-w, -h, .016), (w, -h, .016), (w, h, .016), (-w, h, .016)], [(0, 1, 2), (0, 2, 3)], ramp(L.stone, [.0, .0, .06, .06]), WASH)
        for s in (-1, 1):
            box(m, (s * w - .10, -h, .0), (s * w + .10, h, .09), L.stone, .06, '')
        box(m, (-w - .24, h, .0), (w + .24, h + .22, .11), L.stone, .20, '')


def common(m):
    """Posts, the heads of sunken windows, doors and lights; the same at both ends."""
    posts(m, L, [(s * 4.08, z, .58, .46) for s in (-1, 1) for z in (-2.2, 0., 2.2)] + [(s * 3.08, f * 3.08, .60, .60) for s in (-1, 1) for f in (-1, 1)], .02)
    for s in (-1, 1):
        for z in (-1.1, 1.1):
            window(m, (s * 4.30, .52, z), X * s)
    for f in (1, -1):
        c = DOOR * f
        with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
            for x in (c - 1.44, c + 1.44):                  # the old door posts, one stone each
                m.chunk((x, UP / 2 - .01, 4.02), (.86, UP - .02, .94), L.stone, .06, .004, skip='d', tone=.14)
                lantern(m, (x, 1.62, 4.53), .13, 'e4de96', L.iron, reach=1.9, hang=0, light='CFCB86')
        m.lamp((DOOR * f, 1.4, 4.9), 'b9bd72', 2.6)
    m.lamp((0, 2.0, 0), 'e2dfaa', 4.0)


def plane(m, a, b, c, d, rows, cols, seed, strokes=3, heavy=.40, lo=.36, hi=.70, low=1., high=.3, more=0., nu=14, nv=8, gone=1, green=True, col=None):
    """A flat slope of cypress boards with its eave from a to b and its upper edge from d to c, moss along the foot."""
    a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d))
    S = lambda u, v: (a + np.multiply.outer(np.asarray(u, float), b - a)) * (1 - np.asarray(v, float))[..., None] + (d + np.multiply.outer(np.asarray(u, float), c - d)) * np.asarray(v, float)[..., None]
    n = np.cross(b - a, d - a)
    n = unit(n if n[1] > 0 else -n)
    slates(m, S, n, col or L.roof, '1b1711', rows, cols, seed, lo, hi, gone if cols > 2 else 0, strokes, heavy, lift=.05, eave=False)
    if green:
        u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij')
        G = np.asarray(S(u.ravel(), v.ravel())).reshape(nu, nv, 3)
        growth(m, G, np.broadcast_to(n, G.shape), seed + 3, .44 * low * (1 - v / .5).clip(-.6, 1) + .3 * high * ((v - .75) / .25).clip(0, 1) - .06 + more, .07, most=40)
    return S, n


def growth(m, G, N, seed, f0, thick=.09, wrap=False, most=220):
    """Moss on any grid of points G with normals N. f0: how willingly it grows there."""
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
    m.add(q[use], back.reshape(-1, 3), ramp(MOSS, .28 + .22 * (f[use] * 5).clip(0, 1) + .26 * f[use].clip(0, 1) + .22 * noise(p[use], seed + 2, 1.9, 2)), WASH, crease=180)
    k = np.flatnonzero((f > -.05) & (f < .30))              # its edge breaks up into tufts
    k = m.r.permutation(np.tile(k, 3))[:most]
    m.dabs(q[k] + n[k] * .03 + m.r.normal(size=(len(k), 3)) * .10 * (1 - np.abs(n[k])), n[k], .21, ramp(MOSS, .42 + .30 * m.r.rand(len(k))), tilt=.22, down=(0, -1, 0))


def beard(m, a, b, out, count, h=.34, seed=0):
    """Pale tree moss that has caught along an eave: short, thin, in a few places."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    for t in np.linspace(.04, .96, count):
        p = a + (b - a) * (t + m.u(.02))
        k = noise(p[None], 70 + seed, .8, 2)[0]
        if k > .50:
            m.lock(p, out, .34, min(p[1] - UP - .02, h * (.5 + k)), *HANG)
