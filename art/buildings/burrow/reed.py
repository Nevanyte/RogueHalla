"""Burrow, the first one: the sunken stone house under one broad, thick roof of marsh reed. Its two old stone doors still stand upright."""
from swamp import *


def _outline():
    """The eave as seen from above, and the point on the ridge that every part of it climbs to. Open where the doors stand."""
    q = np.array([(2.72, 4.78), (4.78, 2.72), (4.78, -2.72), (2.72, -4.78), (-2.72, -4.78), (-4.78, -2.72), (-4.78, 2.72), (-2.72, 4.78)])
    p = []
    for i in range(8):
        a, b = q[i], q[(i + 1) % 8]
        k = int(round(np.linalg.norm(b - a) / .36))
        t = np.arange(k) / k
        p += list(a + (b - a) * t[:, None])
    p = np.array(p)
    p = .25 * np.roll(p, 1, 0) + .5 * p + .25 * np.roll(p, -1, 0)                # hips worn round
    return p


EAVE, RIDGE, HALF = 2.62, 7.70, 2.45                        # heights of the eave and the ridge; half its length
GAP, BACK = 1.98, 3.42                                      # the roof stops this far beside a door and starts behind it
THICK = .40


def loops():
    p = _outline()
    top = np.column_stack((np.clip(p[:, 0] * .80, -HALF, HALF), np.full(len(p), RIDGE), 0 * p[:, 1]))
    low = np.column_stack((p[:, 0], np.full(len(p), EAVE), p[:, 1]))
    away = np.zeros(len(p))
    for i in range(len(p)):
        if abs(p[i, 0] - DOOR) < GAP and abs(p[i, 1]) > 4.6:
            away[i] = (abs(p[i, 1]) - BACK) / abs(p[i, 1])
    return low, top, away


def thatch(m):
    eave, top, away = loops()
    k = len(eave)
    ts = np.array([0, .07, .17, .28, .39, .50, .62, .74, .87, 1.])
    T = np.maximum(ts[:, None], away + np.linspace(0, .22, len(ts))[:, None] * (away > 0))
    G = eave + (top - eave) * T[..., None]
    G[..., 1] -= .16 * np.sin(np.pi * T) * (1 - T)          # a slightly hollow slope, as reed is laid
    du = np.roll(G, -1, 1) - np.roll(G, 1, 1)
    dv = np.gradient(G, axis=0)
    N = np.cross(du, dv)
    N = unit(np.where(N[..., 1:2] < 0, -N, N))
    N[0], N[-1] = N[1], Y
    O = G + N * THICK * np.r_[.86, np.ones(len(ts) - 2), .62][:, None, None]
    low = G[0]
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(eave, axis=0), axis=1))]

    def skin(A, n, lum, seed=3, rough=.20, mat=GRAIN):
        a = len(A)
        v = A.reshape(-1, 3)
        r = noise(np.column_stack((np.tile(s, a), np.zeros(a * k), np.zeros(a * k))), seed, 2.6, 2) - .5           # bundles, eave to ridge
        lum = np.repeat(lum, k)
        if len(A) > 5:                                      # mended with fresh reed in two places
            i, j = np.arange(a * k) // k, np.arange(a * k) % k
            lum = lum + .17 * ((i > 1) & (i < 6) & (np.abs((j - 84) % k) < 5)) + .15 * ((i > 2) & (i < 7) & (np.abs(j - 40) < 4))
        c = ramp(REED, lum + rough * r + .26 * (noise(v, seed + 1, .6, 2) - .5))
        i, j = np.meshgrid(np.arange(a - 1), np.arange(k), indexing='ij')
        P0, P1 = (i * k + j).ravel(), (i * k + (j + 1) % k).ravel()
        f = np.vstack((np.column_stack((P0, P1, P1 + k)), np.column_stack((P0, P1 + k, P0 + k))))
        h = np.r_[0, np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=2).mean(1))]
        UV = np.column_stack((np.tile(s, a) * .75, np.repeat(h, k) * .10))[f]
        last = (f % k == 0) & ((f % k == k - 1).any(1)[:, None])
        UV[..., 0] += np.where(last, round((s[-1] + .36) * .75 * 4) / 4, 0)
        t = v[f]
        d = (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * n.reshape(-1, 3)[f].mean(1)).sum(1) < 0
        f[d], UV[d] = f[d][:, ::-1], UV[d][:, ::-1]
        m.add(v, f, c, mat, UV, 50)
    skin(O, N, np.interp(ts, [0, .1, .5, 1], [.66, .76, .84, .94]))
    # the cut end of the reed along the eave, and its dark underside
    for A, B, l0, l1, nn in ((O[0], low, .80, .42, None), (low, G[1] - N[0] * .02, .08, .02, -Y)):
        v = np.vstack((A, B))
        g = np.array([t for i in range(k) for t in ((i, (i + 1) % k, k + (i + 1) % k), (i, k + (i + 1) % k, k + i))])
        t = v[g]
        d = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
        o = t.mean(1) * [1, 0, 1] if nn is None else np.broadcast_to(nn, d.shape)
        g[(d * o).sum(1) < 0] = g[(d * o).sum(1) < 0][:, ::-1]
        r = .14 * (noise(np.column_stack((s, s * 0, s * 0)), 9, 3., 2) - .5)
        m.add(v, g, np.vstack((ramp(REED, l0 + r), ramp(REED, l1 + r))), WASH, crease=40)
    # the ridge: a second, thicker layer of sedge, held by long rods
    a, b, na, nb = O[-3], O[-1], N[-3], N[-1]
    at = lambda t: a * (1 - t) + b * t
    cap = np.stack((at(.0), at(.02) + na * .14, at(.5) + na * .16, b + nb * .16))
    skin(cap, np.stack((na, na, na, nb)), np.array([.10, .62, .72, .92]), 7, .12)
    for z in (1, -1):
        for t in (.22, .66):
            q = (at(t) + na * .17)[(np.sign(eave[:, 2]) == z) & (np.abs(at(t)[:, 0]) < 2.6) & (np.abs(eave[:, 2]) > 3.6)]
            q = q[np.argsort(q[:, 0])]
            m.tube(q, .035, L.oak, 4, len(q), cap=False, tone=.02)
    # ink gathers in the shade under that second layer and runs out towards the hips
    for z in (1, -1):
        on = (np.sign(eave[:, 2]) == z) & (np.abs(eave[:, 2]) > 3.6)
        q = (O[-3] * .9 + O[-4] * .1)[on]
        q = q[np.argsort(q[:, 0] * z)]
        ink(m, q[1:-1], N[5][on][0], [.05, .20, .13, .22, .03], L.ink, .05, 9)
    return O, N, ts


def door(m, f):
    """The old doorway: one stone over two, a ledge, and what is left of the wall above it."""
    c = DOOR * f
    box(m, (c - 1.92, UP, 3.50), (c + 1.92, 2.94, 4.56), L.stone, .10, '', .07)
    box(m, (c - 2.08, 2.94, 3.40), (c + 2.08, 3.17, 4.74), L.stone, .24, '', .05)
    box(m, (c - 1.70, 3.17, 3.10), (c + .46, 4.22, 4.42), L.stone, .12, 'd', .07)
    box(m, (c + .48, 3.17, 3.10), (c + 1.70, 3.80, 4.40), L.stone, .05, 'd', .07)
    box(m, (c - 1.84, 4.22, 2.90), (c + .04, 4.43, 4.56), L.stone, .24, '', .05)
    # a plain sunken band across the lintel, worn almost flat
    box(m, (c - 1.45, 2.46, 4.55), (c + 1.45, 2.54, 4.585), L.stone, -.22, '')
    brush(m, (c - 1.86, 2.86, 4.57), Z, (1, -.02, 0), 2.3, .22, L.ink, .02)
    for i, (x, y, z, w, d) in enumerate(((c - .90, 4.44, 3.8, .92, .66), (c + 1.10, 3.81, 3.85, .58, .52), (c - 1.90, 3.18, 4.10, .24, .58), (c + 1.90, 3.18, 4.05, .22, .60))):
        cushion(m, (x, y, z), w, d, 31 + i)


def build():
    m = low('Burrow', 61)
    with m.at((0, 0, 0), TURN):
        common(m)
        m.part = 'Roof'
        O, N, ts = thatch(m)
        for f in (1, -1):
            with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
                door(m, f)
        t = np.interp(ts, [0, .2, .5, .8, 1], [.44, .26, .0, -.16, -.5])[:, None]
        fine = lambda A: np.stack([A, (A + np.roll(A, -1, 1)) / 2], 2).reshape(len(A), -1, A.shape[2])                # twice as fine, both ways
        tall = lambda A: np.insert(A, range(1, len(A)), (A[1:] + A[:-1]) / 2, 0)
        O, N = tall(fine(O)), unit(tall(fine(N)))
        growth(m, O, N, 21, np.broadcast_to(tall(t), O.shape[:2]), wrap=True)
    m.finish(HERE / 'reed.glb')


if __name__ == '__main__':
    build()
