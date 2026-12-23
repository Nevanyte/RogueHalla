#!/usr/bin/env python3
"""The named archer: a person in grave linen on the skeleton of the regional bow elite, so stance, timing and line of fire stay.

    archer.py              write Resources/QuestArt/BarrowArcher.bytes
    archer.py look OUT     quick picture without writing anything
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
import look
from ink import *

RIG = "RatOgre"
OUT = sb.UNITY / "Assets/Resources/QuestArt/BarrowArcher.bytes"
LINEN, LINEN_LOW, LINEN_HIGH = "E6D8B2", "7D6A4A", "F4EBD2"
PEAT, PEAT_LOW, PEAT_HIGH = "40291B", "140C09", "704C33"
MOSS, MOSS_LOW, MOSS_HIGH = "6F7638", "2C3018", "A3A458"
YEW, YEW_LOW, YEW_HIGH = "2C1910", "110906", "55331F"
HONEY, HONEY_LOW = "E9AC45", "A56C28"
SKIN = "C2A98C"
SCALE, HIP, DROP, FORWARD = 1.21, .80, .318, -.055
LEAN, FACE, TURN, LOW = 46., 6., 24., .045


def bend(V):
    """From an upright stance into a low, forward one: the spine leans, the head looks ahead, what hangs keeps hanging."""
    y = np.linspace(HIP, 1.9, 400)
    a = np.radians(LEAN * smooth(.74, 1.0, y) + (FACE - LEAN) * smooth(1.11, 1.24, y))
    s = np.r_[0, np.cumsum((np.sin(a[1:]) + np.sin(a[:-1])) / 2 * np.diff(y))]
    c = np.r_[0, np.cumsum((np.cos(a[1:]) + np.cos(a[:-1])) / 2 * np.diff(y))]
    k = np.maximum(V[:, 1], HIP)
    t, cz, cy = (np.interp(k, y, q) for q in (a, s, c))
    w = smooth(HIP - .16, HIP, V[:, 1])                # below the hip nothing turns
    t = np.where(V[:, 1] < HIP, a[0] * w, t)
    r = np.radians(TURN) * smooth(.72, 1.02, V[:, 1]) * (1 - .8 * smooth(1.12, 1.24, V[:, 1]))      # the bow shoulder goes ahead
    x, z = np.cos(r) * V[:, 0] + np.sin(r) * V[:, 2], np.cos(r) * V[:, 2] - np.sin(r) * V[:, 0]
    out = np.stack([x, HIP + cy + np.minimum(V[:, 1] - HIP, 0) - np.sin(t) * z, cz + np.cos(t) * z], -1)
    out = out * SCALE + V3(0, -DROP, FORWARD)
    y = out[:, 1]                                      # cloth settles above the ground instead of going through it
    out[:, 1] = np.where(y < LOW + .26, LOW + .26 * np.exp(np.minimum(y - LOW - .26, 0) / .26), y)
    return out


def upright(Q):
    """The other way round: where the points of a path in the low stance lie on the upright person, as far as there is such a place."""
    x, y, z = (np.linspace(a, b, n) for a, b, n in ((-.5, .5, 41), (.45, 1.25, 41), (-.4, .5, 37)))
    V = np.stack(np.meshgrid(x, y, z, indexing="ij"), -1).reshape(-1, 3)
    B = bend(V)
    out = []
    for q in np.asarray(Q, float):
        v, step = V[np.argmin(((B - q) ** 2).sum(1))], .0125
        for _ in range(7):                              # look closer and closer round the best place
            near = v + step * np.stack(np.meshgrid(*[np.linspace(-1, 1, 5)] * 3, indexing="ij"), -1).reshape(-1, 3)
            v, step = near[np.argmin(((bend(near) - q) ** 2).sum(1))], step * .5
        if np.linalg.norm(bend(v[None])[0] - q) < .012:
            out.append(v)
    return np.array(out)


# shoulder, elbow and wrist in the low stance: the arm that holds the bow, the arm that draws
HOLD = np.array([bend(V3(-.150, 1.072, .0)[None])[0], (-.170, .735, .400), (.006, .610, .588)])
PULL = np.array([bend(V3(.150, 1.072, .0)[None])[0], (.375, .745, -.115), (.137, .628, .238)])


class Archer:
    def __init__(self):
        self.bank = sb.parse(sb.base_bytes(BASE, sb.SCULPT / (RIG + ".bytes")))
        self.p = p = self.bank.body()
        self.most = len(p.pos)
        for k in ("pos", "nrm", "bone", "col", "glow", "tri"):
            setattr(p, k, getattr(p, k)[:0])
        self.nodes, self.M = self.bank.info["nodes"], sb.joints(self.bank)

    def add(self, joint, shape, crease=85):
        """A shape in the idle stance of the figure, stored on one joint."""
        at, nrm, tri = facets(shape, crease)
        bone = self.nodes.index(joint)
        inv = np.linalg.inv(self.M[bone])
        i = self.bank.add(shape.V[at] @ inv[:3, :3].T + inv[:3, 3], unit(nrm @ self.M[bone][:3, :3]), tri, bone, "FFFFFF")
        self.p.set_linear(i, shape.C[at])
        self.log = getattr(self, 'log', []) + [(joint, len(at))]

    def limb(self, first, second, a, b, ra, rb, colour, sides=12):
        """A straight piece from a point that moves with one joint to a point that moves with another. It stretches between them."""
        s = tube(np.array([a, b]), [ra, rb], colour, sides, caps=False)
        n = unit(s.V - np.repeat([a, b], sides, 0))
        k = [self.nodes.index(first), self.nodes.index(second)]
        for q, j in enumerate(k):
            inv = np.linalg.inv(self.M[j])
            part = slice(q * sides, (q + 1) * sides)
            i = self.bank.add(s.V[part] @ inv[:3, :3].T + inv[:3, 3], n[part] @ self.M[j][:3, :3], np.zeros((0, 3), int), j, "FFFFFF")
            self.p.set_linear(i, s.C[part])
        self.p.tri = np.concatenate([self.p.tri, s.T + i[-1] + 1 - 2 * sides])

    def world(self, joint, p):
        return self.M[self.nodes.index(joint)][:3, :3] @ np.asarray(p, float) + self.M[self.nodes.index(joint)][:3, 3]


# ---------------------------------------------------------------- the person, upright
def person():
    f = Figure("CoatScout", BASE, "QuestArchivist_Holy")
    undress(f)
    f.hide(f.find("Folded coat"))
    for j in ("Hip", "Knee", "Ankle", "Shoulder", "Elbow"):
        for s in (1, -1):
            f.hide(f.find(f"{j} {s}"))
    calm(f, SKIN, "7E7566", "5A5146", weary=1.25, open_=.56, mouth=-.8, shade="35261F")
    beard(f)
    # peat has dyed the coat
    G = cloth(f, [(.45, .262, .226, .230, 0, 0), (.60, .222, .190, .196, 0, 0), (.80, .176, .152, .160, 0, 0), (.98, .186, .150, .150, 0, 0), (1.09, .170, .134, .130, 0, 0), (1.17, .100, .094, .092, 0, 0)], 16,
              wash(PEAT_LOW, PEAT, PEAT_HIGH, 11, 8), 42, 8, .06, torn=dict(count=20, length=(.03, .11), width=.044, tip=PEAT_LOW), seed=12, ragged=.05, trail=.05)
    f.add("Clothing", brush(G, [(.0, .7, .05, .055, 1), (.0, .6, .20, .050, -1), (.0, .7, .82, .055, 1)], BLACK, 13), crease=85)
    f.add("Clothing", band([(.785, .188, .164, .172, 0, 0), (.825, .186, .162, .170, 0, 0)], LEATHER_LOW, 28), crease=85)
    # the grave linen: over head and shoulders, longest behind, brown where it lay in the ground
    dye = wash(PEAT, LINEN, LINEN_HIGH, 21, 7, .5, .20)

    def grown(G):
        """Moss where it lay uppermost: on the shoulders and down the back."""
        C = dye(G)
        soaked = smooth(.64, .44, np.linspace(0, 1, len(G))[:, None] + .07 * noise(G.shape[1], 6, 4) + .03 * noise(G.shape[1], 15, 6))
        C = mix(C, mix(PEAT, PEAT_LOW, .35), .93 * soaked)      # dark as far as it lay in wet soil
        a = np.arctan2(G[..., 0], G[..., 2])
        rows = np.linspace(0, 1, len(G))[:, None]
        k = np.sin(3 * a + 2.2 * np.sin(5 * rows + 2 * a)) + .5 * np.sin(7 * a - 9 * rows)
        m = smooth(.35, .95, k) * smooth(.30, .55, rows) * smooth(-.3, .5, -np.cos(a) + .7)
        return mix(C, mix(MOSS, MOSS_HIGH, .5 + .5 * np.sin(9 * a + 14 * rows)), .45 * m)
    f.sleeves = []
    for (top, elbow, wrist), reach in ((HOLD, .10), (PULL, .20)):
        way = curve([top, (top + elbow) / 2, elbow, elbow + (wrist - elbow) * reach], 9)
        way = upright(way)
        f.sleeves.append((way, np.full(len(way), .084 / SCALE)))
    G = cloth(f, [(.37, .300, .20, .335, 0, -.03), (.58, .296, .20, .300, 0, -.02), (.80, .300, .20, .250, 0, -.01), (.96, .302, .200, .220, 0, 0), (1.06, .276, .190, .196, 0, 0), (1.125, .222, .166, .166, 0, 0), (1.172, .136, .130, .124, 0, 0)], 20,
              grown, 54, 7, .07, gap=([.37, .80, .96, 1.07, 1.17], [92, 70, 38, 9, 6]), lining=PEAT, edge="C0B28D", torn=dict(count=28, length=(.04, .16), width=.042, tip=PEAT_LOW), seed=22, ragged=.07, trail=.10, over=True)
    f.add("Clothing", brush(G, [(.0, .62, .10, .066, 1), (.0, .72, .31, .077, -1), (.0, .55, .52, .088, 1), (.0, .72, .72, .077, -1), (.0, .60, .91, .066, 1)], PEAT_LOW, 23, closed=False), crease=85)
    f.mantle = G
    veil(f)
    turf(f)
    name(f)
    quiver(f)
    return f


def veil(f):
    """The linen drawn over the head: it frames the face, falls behind the ears and lies on the shoulders."""
    both = np.concatenate([f.head, f.hair])
    c, n = 60, 17
    az = np.linspace(0, 360, c, endpoint=False)
    side = np.minimum(az, 360 - az)
    t = np.linspace(0, 1, n)[:, None]
    G = np.zeros((n, c, 3))
    brow = np.interp(side, [0, 30, 50, 66, 80], [37, 33, 18, -8, -20])            # how far down it lies on the head
    fall = np.interp(side, [0, 56, 74, 100, 140, 180], [0, 0, .115, .200, .185, .170]) # and how far it falls from there
    fall = fall * (1 + .12 * noise(c, 5, 3))
    for j in range(c):
        el = np.interp(np.linspace(0, 1, 11), [0, 1], [87, brow[j]])
        k = .012 + .034 * np.sin(np.pi * np.clip(np.linspace(0, 1, 11) * .62, 0, 1)) + .030 * smooth(70, 0, side[j]) * np.linspace(0, 1, 11) ** 2
        H = f.around(both, (0, 1.352, -.012), np.c_[np.full(11, az[j]), el], k)
        H[:, 1] += .016 * smooth(60, 180, side[j]) * np.sin(np.pi * np.linspace(0, 1, 11))
        end = H[-1]
        d = unit(end * [1, 0, 1])
        low_ = [end + V3(0, -fall[j] * q, 0) for q in np.linspace(0, 1, 7)[1:]]
        low_ = [d * max(np.linalg.norm(p * [1, 0, 1]) * (1 - .12 * np.sin(np.pi * q)), outside(np.asarray(f.mantle), p, .022)) + V3(0, p[1], 0) for p, q in zip(low_, np.linspace(0, 1, 7)[1:])]
        G[:, j] = np.vstack([H, low_])
    for _ in range(3):
        G[1:-1] = (G[:-2] + G[2:] + 2 * G[1:-1]) / 4
        G = (np.roll(G, 1, 1) + np.roll(G, -1, 1) + 4 * G) / 6
    a = np.radians(az)
    way = unit(G * [1, 0, 1] + 1e-9)
    drop = smooth(.35, 1, t) * smooth(50, 90, side)
    G = G + way * (.012 * drop * np.sin(8 * a + 1.4 * np.sin(2 * a) + 2 * t))[..., None]
    G = G + V3(0, 1, 0) * (.006 * np.sin(5 * t * np.pi + 3 * np.sin(a)) * smooth(.1, .5, t) * smooth(1, .6, t))[..., None]
    f.veil = G = G[::-1]                                # from the hem up, like every other cloth
    u = 1 - t[::-1]
    u = np.linspace(0, 1, n)[:, None]
    fold = np.sin(8 * a + 1.4 * np.sin(2 * a) + 2 * (1 - u))
    C = mix(mix(LINEN_LOW, LINEN, .45), LINEN, smooth(0, .55, u) * np.ones(c))
    C = mix(C, LINEN_HIGH, .5 * smooth(.45, .95, u + .10 * np.sin(3 * a + 5 * u)))
    C = mix(C, LINEN_LOW, .50 * np.clip(-fold, 0, 1) * smooth(.75, .2, u))
    C = mix(C, mix(MOSS, LINEN_LOW, .3), .55 * smooth(.55, 1, np.sin(2 * a + 4 * u + 1.) + .4 * np.sin(5 * a - 7 * u)) * smooth(.9, .6, u) * smooth(60, 120, side))
    G = dyed(G, C)
    f.add("Head", grid(np.asarray(G), C, closed=True) + fan(np.asarray(G[-1]), C[-1, 0]), crease=85)
    f.add("Head", grid((np.asarray(G) * [.95, 1, .95] + [0, -.006, -.004])[:10, ::-1], "2A211A", closed=True), crease=85)
    q = np.r_[np.arange(c - np.argmax(side[::-1] > 62), c), np.arange(np.argmax(side > 62))]     # a hem round the face only; on the shoulders the cloth just ends
    f.add("Head", tube(np.asarray(G[0])[q], .0052 * np.sin(np.pi * np.linspace(.04, .96, len(q))) ** .4, mix(C[0][q], LINEN_LOW, .12), 5), crease=85)
    k = slice(np.argmax(side > 84), c - np.argmax(side[::-1] > 84))
    f.add("Head", fray(np.asarray(G[0][k]), C[0][k], LINEN_LOW, 16, (.012, .050), .044, 9, centre=(0, G[0][k][:, 1].mean(), 0), closed=False), crease=85)
    # strokes run with the cloth: from the temple back and down
    f.add("Head", brush(G, [(.0, .52, .235, .036, -2), (.0, .60, .37, .050, 3), (.0, .45, .52, .055, -2), (.0, .62, .66, .048, -3), (.0, .50, .775, .036, 2)], mix(PEAT, PEAT_LOW, .4), 24), crease=85)


def beard(f):
    """Short, grey and uneven; it hides nothing of the hollow cheeks."""
    rng = np.random.default_rng(3)
    for k in range(46):
        x = rng.uniform(-1, 1)
        y = 1.236 + .050 * x ** 2 + rng.uniform(-.014, .012) + (.030 if k % 4 == 0 and abs(x) < .35 else 0)
        root = f.face(.082 * x, y, .001)[0]
        L = rng.uniform(.018, .036) * (1.25 - .5 * abs(x))
        way = unit(V3(.25 * x + .15 * rng.normal(), -1, .34 * (1 - abs(x))))
        P = np.array([root, root + way * L * .55 + [0, 0, .004], root + way * L])
        f.add("Head", tube(P, [.0056, .0050, .0008], mix("5E564B", "A79E8D", np.array([.1, .5, .9]) * rng.uniform(.6, 1)), 3), crease=85)


def turf(f):
    """What came up with them: a little soil, moss and living grass on shoulders and back."""
    rng = np.random.default_rng(8)
    at, r, c, _ = surface(f.mantle, False)
    for u, v, size in ((16.6, 12, .055), (16.0, 41, .062), (15.2, 22, .058), (14.6, 32, .050), (12.4, 27, .046)):
        P, N = at(np.array([u]), np.array([v]))
        p, n = P[0], unit(N[0] + [0, .8, 0])
        x = unit(np.cross(n, [0, 0, 1])); R = np.stack([x, n, np.cross(x, n)], 1)
        f.add("Clothing", blob(p, (size, size * .40, size * .9), PEAT_LOW, 6, 10, R, .5, int(u * 10)), crease=85)
        b = blob(p + n * size * .16, (size * .86, size * .36, size * .78), MOSS, 6, 9, R, .5, int(u * 10) + 1)
        f.add("Clothing", b.tint(lambda V, C: mix(MOSS_LOW, MOSS_HIGH, smooth(-.3, 1, (V - p) @ n / (size * .5)))), crease=85)
        for k in range(5):
            q = p + R @ V3(rng.normal() * size * .5, size * .30, rng.normal() * size * .5)
            L, lean = rng.uniform(.05, .11), R @ V3(rng.normal() * .5, 1, rng.normal() * .5 - .3)
            t = np.linspace(0, 1, 5)[:, None]
            B = q + lean * L * t + V3(0, -1, -.3) * L * .45 * t ** 2
            f.add("Clothing", tube(B, np.array([.0065, .0068, .0055, .0035, .0006]), mix(MOSS, "9C9552", np.linspace(0, 1, 5)), 4, flat=.5), crease=85)
    for v, L in ((9, .10), (15, .15), (24, .13), (31, .17), (38, .11), (45, .14)):      # roots that tore off
        P, N = at(np.array([12.5]), np.array([v + .0]))
        p, n = P[0] + N[0] * .012, N[0]
        B = curve([p + [0, .05, 0], p, p + [.02 * np.sin(v), -L * .5, 0] + n * .012, p + [.035 * np.sin(v * 2), -L, 0] + n * .004], 8)
        f.add("Clothing", tube(B, np.linspace(.0085, .002, 8), mix("8A7355", PEAT_LOW, np.linspace(.1, .8, 8)), 5), crease=85)


def name(f):
    """A strip of clean linen on the breast, written on by hand and sewn on well."""
    at, r, c, _ = surface(f.mantle, False)
    U, V = np.meshgrid(np.linspace(13.0, 15.4, 5), np.linspace(2.6, 9.2, 9), indexing="ij")
    P, N = at(U, V)
    f.add("Clothing", grid(P + N * .008, "EDE6D2"), crease=85)
    f.add("Clothing", grid((P + N * .004)[:, ::-1], LINEN_LOW), crease=85)
    paths = ([(0, .1), (.15, .9)], [(.0, .85), (.7, .2)], [(.55, .95), (.45, .1)], [(0, .45), (.8, .55)], [(.1, .95), (.75, .85)], [(.05, .15), (.7, .1)])
    x = .09
    for sign in ((0, 1), (2, 4), (0, 3, 2), (5, 0), (4, 2), (0, 1, 5)):      # six written marks, no real letters
        for q in sign:
            (a, b), (c_, d) = paths[q]
            v, u = 2.6 + 6.6 * (x + .095 * np.linspace(a, c_, 5)), 13.0 + 2.4 * (.22 + .56 * np.linspace(b, d, 5))
            Q, M = at(u, v)
            f.add("Clothing", flat(Q + M * .011, M, .0085 * np.array([.6, 1.1, 1, .8, .35]), BLACK), crease=85)
        x += .145
    for k in range(8):                                  # stitches
        for u in (13.0, 15.4):
            Q, M = at(np.array([u - .25, u + .25]), np.full(2, 3.0 + 5.8 * k / 7))
            f.add("Clothing", flat(Q + M * .012, M, .006, HONEY_LOW), crease=85)


def quiver(f):
    """Bark and leather across the back, four arrows left, each with the same yellow feathers."""
    a, b = V3(-.155, .83, -.262), V3(.150, 1.160, -.235)
    w = unit(b - a)
    x = unit(np.cross(w, [0, 0, 1])); z = np.cross(x, w)
    f.add("Clothing", tube([a, a + (b - a) * .5, b], [.046, .056, .062], np.array([lin("120B08"), lin("26160E"), lin("3A2417")]), 14), crease=50)
    for t in (.06, .52, .97):
        f.add("Clothing", ring_round(a + (b - a) * t, w, .048 + .016 * t, .008, LINEN_LOW, 14), crease=85)
    f.add("Clothing", fan(ring_path(b + w * .002, w, .056, 14), BLACK), crease=85)
    for k, (dx, dz, L, t) in enumerate(((-.026, .010, .215, 5), (.004, -.020, .255, -4), (.026, .014, .195, 10), (-.004, .026, .235, -11))):
        q = b + x * dx + z * dz
        d = unit(w + x * np.radians(t) + z * dz * 2)
        f.add("Clothing", arrow(q - d * .05, q + d * L, 40 * k, tail_only=True), crease=60)


def arrow(tail_, tip, turn=0, tail_only=False, r=.0062):
    """An arrow. tail_only: nock end up, as it stands in a quiver, from tail_ (deep) to tip (the nock)."""
    a, b = V3(*tail_), V3(*tip)
    d = unit(b - a)
    x = unit(np.cross(d, [.2, 1, .1])); y = np.cross(d, x)
    s = tube([a, b], r, "C9B48C", 6)
    nock, way = (b, -d) if tail_only else (a, d)
    for k in range(3):
        g = np.radians(turn + 120 * k)
        o = np.cos(g) * x + np.sin(g) * y
        n = np.cross(way, o)
        t = np.linspace(0, 1, 7)
        H = .030 * np.array([.55, .95, 1, .92, .75, .45, .05])
        base = nock + way * (.012 + .105 * t)[:, None] + o * r * .6
        top = base + o * H[:, None] - way * (.012 * (1 - t))[:, None]
        C = np.stack([np.repeat(lin(HONEY_LOW)[None], 7, 0), mix(HONEY, "F0C878", .4 * np.sin(5 * t) ** 2)], 1)
        G = np.stack([base, top], 1)
        s = s + grid(G + n * .0009, C) + grid((G - n * .0009)[:, ::-1], C[:, ::-1])
    s = s + tube([nock + way * .118, nock + way * .134], r * 1.35, LINEN_HIGH, 6)
    if tail_only:
        return s
    h = np.linspace(0, 1, 6)
    W = np.array([.010, .016, .026, .022, .012, .001])
    P = b + d * (.115 * h - .02)[:, None]
    leaf = np.stack([P + x * W[:, None], P + y * (.007 * np.sqrt(1 - h) + .001)[:, None], P - x * W[:, None], P - y * (.007 * np.sqrt(1 - h) + .001)[:, None]], 1)
    g = grid(leaf, "8B8A86", closed=True)
    f = np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])
    g = g if f @ (g.V[g.T[0]].mean(0) - P[0]) > 0 else Shape(g.V, g.T[:, ::-1], g.C)
    return s + g.tint(lambda V, C: mix("5A5856", "D8D4C8", np.abs((V - b) @ x) / .026)) + tube([b - d * .05, b + d * .0], r * 1.5, LINEN_LOW, 6)


# ---------------------------------------------------------------- limbs in the low stance
def sleeve(path, radii, colour, low, light, n=9, sides=12, slack=.008, seed=1, open_=True, lining=PEAT_LOW):
    P, t = curve(path, n), np.linspace(0, 1, n)
    rad = np.interp(t, np.linspace(0, 1, len(radii)), radii)
    G = tube(P, rad, "FFFFFF", sides, caps=False).V.reshape(n, sides, 3)
    out = unit(G - P[:, None])
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    down = np.clip(-out[..., 1], 0, 1)
    G = G - V3(0, 1, 0) * (slack * smooth(.1, 1, t)[:, None] * down ** 1.4)[..., None] + out * (.006 * np.sin(3 * a + 6 * t[:, None] + seed))[..., None]
    fold = np.sin(3 * a + 7 * t[:, None] + seed)
    C = mix(colour, light, np.clip(.45 * np.clip(out[..., 1], 0, 1) + .2 * np.clip(fold, 0, 1), 0, 1))
    C = mix(C, low, np.clip(.55 * down + .28 * np.clip(-fold, 0, 1) + .35 * smooth(.6, 1, t)[:, None], 0, 1))
    s = grid(G, C, closed=True)
    s = s + brush(dyed(G, C), [(.25, .95, .60, .04, .8), (.1, .7, .30, .035, -.8)], mix(low, BLACK, .5), seed)
    if open_:
        s = s + grid((P[:, None] + (G - P[:, None]) * .92)[n // 2:, ::-1], lining, closed=True) + tube(np.asarray(G[-1]), .006, mix(colour, low, .6), 6, closed=True)
        s = s + fray(G[-1], mix(colour, low, .5), low, 12, (.015, .055), .026, seed, centre=P[-1], down=unit(P[-1] - P[-2]) * .7 + V3(0, -.6, 0), flare=.05)
    return s


def wound(path, radii, turns, colours, seed=1, thick=.008, sides=12):
    """Strips of linen wound round a limb: one tube with a ridge and a dark gap for each turn, all a little askew."""
    n = turns * 3
    P = curve(path, n)
    t = np.linspace(0, 1, n)
    rng = np.random.default_rng(seed)
    ridge = np.tile([0, 1, .75], turns)
    C = np.array([lin(colours[(k // 3 + int(rng.random() < .25)) % len(colours)]) * (.42 if k % 3 == 0 else 1) for k in range(n)])
    s = tube(P, np.interp(t, np.linspace(0, 1, len(radii)), radii) + thick * ridge, C, sides)
    w = unit(P[-1] - P[0])
    x = unit(np.cross(w, [.2, .3, 1]))
    return s.warp(lambda V: V + w * ((V - P[0]) @ x)[:, None] * .38)


def fist(f, side, wrist, way, up, colour=SKIN):
    """The closed hand of the figure set, turned to where it is needed. way: from the wrist to the knuckles. up: the back of the hand."""
    source = f.find(f"Elbow {side}")
    z = np.array([f.P[f.lab == k, 2].mean() for k in range(f.lab.max() + 1)])[f.lab[source]]
    i = source[(z > (.38 if side > 0 else .28))]
    remap = np.full(len(f.P), -1); remap[i] = np.arange(len(i))
    base = sb.parse(sb.base_bytes(BASE, f.path)).body()
    t = base.tri[(remap[base.tri] >= 0).all(1)]
    P = f.P[i]
    elbow, hand = V3(.198 * side, .874, .112 if side > 0 else .068), P.mean(0)
    def frame(w, u):
        w = unit(w); u = unit(np.asarray(u, float) - w * (w @ np.asarray(u, float)))
        return np.stack([np.cross(u, w), u, w], 1)
    R = frame(way, up) @ frame(hand - elbow, (0, 1, 0)).T
    start = P[np.argsort((P - hand) @ unit(hand - elbow))[:12]].mean(0)
    L = f.base[i] @ [.2126, .7152, .0722]
    C = lin(colour)[None] * np.clip(L / np.median(L), .45, 1.5)[:, None] ** .8
    return Shape((P - start) @ R.T * SCALE + V3(*wrist), remap[t], C)


def build():
    f = person()
    a = Archer()
    p = f.bank.body()
    W = f.M[p.bone]
    P = np.einsum("nij,nj->ni", W[:, :3, :3], p.pos) + W[:, :3, 3]
    f.finish()
    used, tri = np.unique(p.tri, return_inverse=True)
    whole = Shape(bend(P[used]), tri.reshape(-1, 3), p.linear()[used])
    a.add("Hunched mass", whole)

    nock, grip = V3(.060, .590, .322), V3(.050, .580, .655)
    # legs: apart and bent, linen wound over peat-brown wool, old shoes
    for s, j in ((-1, "Braced leg"), (1, "Braced leg.001")):
        hip, knee, ankle = V3(.11 * s, .67, -.06), V3(.215 * s, .390, .11 - .04 * s), V3(.240 * s, .100, -.12 - .035 * s)
        a.add(j, tube(curve([hip, (hip + knee) / 2 + V3(.02 * s, 0, .02), knee, (knee + ankle) / 2 + V3(0, 0, -.015), ankle], 14), np.interp(np.linspace(0, 1, 14), [0, .45, .6, 1], [.100, .080, .070, .054]), PEAT, 12))
        a.add(j, wound([knee + V3(0, -.03, 0), (knee + ankle) / 2 + V3(0, 0, -.015), ankle], [.071, .069, .058], 6, (LINEN, mix(LINEN, LINEN_LOW, .4), mix(LINEN, LINEN_LOW, .7)), 3 + s))
        shoe = tube([ankle + V3(0, .02, 0), ankle + V3(0, -.05, .0)], [.056, .060], LEATHER_LOW, 12) + blob(ankle + V3(.012 * s, -.050, .050), (.058, .046, .108), LEATHER, 8, 14, euler(0, 10 * s, 0)) + blob(ankle + V3(.012 * s, -.078, .050), (.062, .016, .113), PEAT_LOW, 6, 14, euler(0, 10 * s, 0))
        a.add(j, shoe)

    # the bow arm, nearly straight: shoulder on the body, hand on the bow
    top, elbow, wrist = HOLD
    d = wrist - elbow
    a.add("Hunched mass", sleeve([(top + elbow) / 2 + V3(-.02, .0, 0), elbow, elbow + d * .20], [.070, .066, .054], PEAT, PEAT_LOW, PEAT_HIGH, seed=31))
    a.limb("Hunched mass", "Root launcher grip", elbow + d * .05, elbow + d * .62, .050, .044, LINEN_LOW)
    a.add("Root launcher grip", wound([elbow + d * .48, wrist - d * .06], [.047, .038], 6, (LINEN, mix(LINEN, LINEN_LOW, .4)), 5))
    a.add("Root launcher grip", fist(f, -1, wrist - d * .02, grip - wrist + V3(0, -.01, .03), (-.5, 1, -.1)))
    # the other hand stays on the string and goes back with it to the hip
    top, elbow, wrist = PULL
    d = wrist - elbow
    a.add("Hunched mass", sleeve([(top + elbow) / 2 + V3(.02, .0, 0), elbow, elbow + d * .34], [.074, .074, .070], PEAT, PEAT_LOW, PEAT_HIGH, seed=37))
    a.limb("Hunched mass", "Launcher cord L", elbow + d * .10, elbow + d * .80, .048, .041, mix(LINEN, LINEN_LOW, .5))
    a.add("Launcher cord L", wound([elbow + d * .72, wrist - d * .05], [.042, .037], 4, (LINEN, mix(LINEN, LINEN_LOW, .4)), 6))
    a.add("Launcher cord L", fist(f, 1, wrist - d * .02, nock - wrist, (.2, 1, -.2)))

    # the bow, the string and the arrow that lies on it
    left, right = a.world("Launcher cord L", (0, 0, 0)), a.world("Launcher cord R", (0, 0, 0))
    mid = grip
    B = curve([left + V3(-.035, .012, .045), left, mid + (left - mid) * .62 + V3(0, .0, .085), mid + (left - mid) * .16 + V3(0, 0, .012), mid + (right - mid) * .16 + V3(0, 0, .012), mid + (right - mid) * .62 + V3(0, .0, .085), right, right + V3(.035, .012, .045)], 46)
    t = np.linspace(-1, 1, 46)
    a.add("Root launcher grip", tube(B, .036 - .024 * np.abs(t) ** 1.2, mix(mix(YEW, YEW_HIGH, .5 + .5 * np.sin(17 * t)), YEW_LOW, .8 * smooth(.75, 1, np.abs(t))), 10, flat=.8))
    a.add("Root launcher grip", wound([mid + V3(-.10, .012, .006), mid + V3(.10, .010, .008)], [.036, .036], 6, (LEATHER, "8A5F40"), 9, .006, 9))
    for q in (left, right):
        a.add("Root launcher grip", blob(q, (.020, .018, .022), BONE, 6, 9))
    for q in (.30, .72):
        i = int((q + 1) / 2 * 45)
        a.add("Root launcher grip", wound([B[i], B[i + 2]], [.031 - .016 * abs(q)] * 2, 3, (LINEN_HIGH, LINEN), 4, .006, 8))
    i = int(1.32 / 2 * 45)
    for k, (dx, L) in enumerate(((.010, .20), (-.030, .15))):
        a.add("Root launcher grip", tail([B[i], B[i] + V3(dx, -.05, .035), B[i] + V3(dx * 2, -L * .7, .045), B[i] + V3(dx * 3, -L, .02)], [(0, .3, 1), (0, .1, 1), (0, 0, 1), (0, 0, 1)], .055, LINEN_HIGH, LINEN_LOW, 9, 4, seed=60 + k, thick=.006))
    for joint, q in (("Launcher cord L", left), ("Launcher cord R", right)):
        a.add(joint, tube([q, nock], .0065, "D6CBB0", 5))
    a.add("Launcher bolt", arrow(nock + V3(0, .0, -.012), nock + V3(-.012, .012, .80), 90, r=.0085))

    # a torn end of the linen
    q = a.world("Tail", (0, 0, 0))
    a.add("Tail", tail([q + V3(.02, .02, .13), q + V3(.0, -.14, .055), q + V3(-.03, -.28, .0), q + V3(-.07, -.40, -.05)], [(0, .2, -1), (0, .2, -1), (0, .4, -1), (.1, .5, -1)], .085, mix(LINEN, LINEN_LOW, .35), PEAT_LOW, 10, 4, seed=71, thick=.010))
    return a


if __name__ == "__main__":
    a = build()
    print("vertices", len(a.p.pos), "of fewer than", a.most, "triangles", len(a.p.tri), "size", np.ptp(sb.posed(a.bank)[0], 0).round(2))
    if sys.argv[1:2] == ["look"]:
        views = [("Idle", 0, 0, 24), ("Idle", 0, -35, 24), ("Idle", 0, 140, 30), ("Idle", 0, -35, look.GAME), ("AttackFirst", .45, -35, look.GAME), ("AttackFirst", .75, -35, look.GAME), ("Defeat", 1, -35, look.GAME)]
        im = look.shots([look.job(a.bank, "Plague", yaw=y, pitch=q, w=480, h=480, scale=265, focus=(0, .62, .1), clip=c, at=t, ss=2) for c, t, y, q in views])
        look.col([look.row(im[:4]), look.row(im[4:])]).save(sys.argv[2])
    else:
        assert len(a.p.pos) < a.most
        a.bank.save(OUT)
        print("wrote", OUT.name)
