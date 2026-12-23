"""Brush and ink for figures: few heavy strokes along the cloth, dark overlaps, hems that fray, and a calm face."""
import numpy as np
from kit import *

BONE, BONE_LOW, BONE_HIGH = "CFC2A4", "8F8369", "DDD1B5"
BLACK, SOOT, SMOKE = "141318", "2A282F", "4C4952"
WINE, WINE_LOW = "7A1C28", "3F0F18"
BRONZE, BRONZE_LOW = "8E7448", "4B3B26"


def noise(n, k, seed, closed=True):
    """Soft one-dimensional noise with about k waves, from -1 to 1."""
    r = np.random.default_rng(seed)
    t = np.linspace(0, 2 * np.pi, n, endpoint=not closed)
    return sum(r.uniform(.4, 1) * np.sin(q * t + r.uniform(0, 7)) for q in (k, k * 2 + 1, k * 3 + 2)) / 1.9


def wash(low, base, light, seed=1, folds=9, pool=.6, dry=.22):
    """A dye for a cloth grid (rows from the hem up): ink that pools below and in folds, dry streaks along the cloth."""
    def dye(G):
        r, c = G.shape[:2]
        rng = np.random.default_rng(seed)
        t = np.linspace(0, 1, r)[:, None]
        a = np.arctan2(G[..., 0], G[..., 2])
        streak = rng.normal(size=c)
        streak = .6 * streak + .4 * np.roll(streak, 1)
        long = np.array([np.interp(t[:, 0], np.linspace(0, 1, 5), rng.uniform(.1, 1, 5)) for _ in range(c)]).T      # where a streak runs dry
        k = np.sin(folds * a + 1.1 * np.sin(2 * a))
        C = mix(low, base, np.clip(smooth(0, pool, t) + .07 * streak * long, 0, 1) * np.ones((r, c)))
        C = mix(C, light, np.clip(dry * np.clip(streak, 0, 1.6) * long * smooth(.12, .6, t) * .62 + .34 * np.clip(k, 0, 1) * smooth(1.05, .3, t), 0, 1))
        C = mix(C, low, .62 * np.clip(-k, 0, 1) * smooth(1.1, .35, t))
        return C
    return dye


def flat(P, normal, width, colour):
    """A one-sided painted strip; width: one per point."""
    P = np.asarray(P, float)
    N = unit(np.broadcast_to(np.asarray(normal, float), P.shape))
    S = unit(np.cross(unit(np.gradient(P, axis=0)), N)) * (np.broadcast_to(width, (len(P),)) / 2)[:, None]
    C = lin(colour) if isinstance(colour, str) else np.asarray(colour, float)
    return grid(np.stack([P - S, P + S], 1), np.broadcast_to(C if C.ndim == 1 else C[:, None], (len(P), 2, 3)).copy())


def surface(G, closed=True):
    """Position and outward normal anywhere on a cloth grid: at(u, v), u in rows from the hem, v in columns."""
    r, c = G.shape[:2]
    du = np.gradient(G, axis=0)
    dv = np.roll(G, -1, 1) - np.roll(G, 1, 1) if closed else np.gradient(G, axis=1)
    N = unit(np.cross(dv, du))
    if ((G - G.mean(1, keepdims=True)) * N).sum(-1).mean() < 0:
        N = -N

    def at(u, v):
        u = np.clip(np.asarray(u, float), 0, r - 1.001)
        v = np.mod(v, c) if closed else np.clip(v, 0, c - 1.001)
        i, j = u.astype(int), v.astype(int)
        k, a, b = (j + 1) % c, (u - i)[..., None], (v - j)[..., None]
        mixed = lambda X: (X[i, j] * (1 - b) + X[i, k] * b) * (1 - a) + (X[i + 1, j] * (1 - b) + X[i + 1, k] * b) * a
        return mixed(G), unit(mixed(N))
    return at, r, c, np.linalg.norm(np.roll(G, -1, 1) - G, axis=-1)[:, :-1].mean()


def brush(G, marks, colour=BLACK, seed=1, closed=True, lift=.0055):
    """Heavy brush strokes in the cloth. marks: (start, end, column, width, lean), start and end as shares of the height,
    column as a share of the way round, width in world units, lean in columns. Dense at the start, split and dry at the end."""
    at, r, c, cell = surface(G, closed)
    rng = np.random.default_rng(seed)
    out = []
    for a, b, v, width, lean in marks:
        steps = max(8, int(np.ceil(1.6 * (b - a) * (r - 1))))
        m = max(4, int(round(width / .011)))
        for k in range(m):
            q = (k + .5) / m - .5
            stop = 1 - abs(q) * rng.uniform(.2, 1.0) - rng.uniform(0, .42)
            go = abs(q) ** 2 * rng.uniform(.1, .5)
            t = np.linspace(go, max(stop, go + .25), steps)
            half = width / m / cell * .62 * np.interp((t - t[0]) / (t[-1] - t[0]), [0, .08, .6, 1], [.35, 1, .85, .08])
            mid = v * c + q * width / cell * (1 + .10 * t) + lean * t + .12 * np.sin(5 * t + k)
            u = (a + (b - a) * t) * (r - 1)
            A, NA = at(u, mid - half)
            B, NB = at(u, mid + half)
            P = np.stack([A + NA * lift, B + NB * lift], 1)
            g = grid(P, "FFFFFF")
            f = np.cross(P[4, 1] - P[4, 0], P[5, 1] - P[4, 0])
            C = np.repeat((lin(colour) if isinstance(colour, str) else np.asarray(colour))[None], len(P) * 2, 0)
            out.append(Shape(g.V, g.T if f @ NA[4] > 0 else g.T[:, ::-1], C))
    return join(*out)


def fray(edge, colour, tip=BLACK, count=40, length=(.03, .10), width=.030, seed=1, centre=None, down=(0, -1, 0), flare=.18, closed=True):
    """An edge that ends in brush points. centre: what counts as inside."""
    rng = np.random.default_rng(seed)
    E = np.asarray(edge, float)
    n = len(E)
    c = E.mean(0) if centre is None else np.asarray(centre, float)
    T = unit(np.roll(E, -1, 0) - np.roll(E, 1, 0)) if closed else unit(np.gradient(E, axis=0))
    out = []
    for k in range(count):
        u = (k + rng.uniform(-.48, .48)) / count * (n if closed else n - 1)
        i = int(u) % n
        j = (i + 1) % n if closed else min(i + 1, n - 1)
        w = u - int(u)
        p, t = E[i] * (1 - w) + E[j] * w, unit(T[i] + T[j])
        o = unit((p - c) * [1, 0, 1])
        L, W = length[0] + (length[1] - length[0]) * rng.random() ** 2.6, width * rng.uniform(.45, 1.5)
        s = np.linspace(0, 1, 5)[:, None]
        path = p - np.asarray(down, float) * .010 + np.asarray(down, float) * L * s + o * flare * L * s ** 1.5 + t * rng.normal() * .22 * L * s ** 2
        half = t * W / 2 * (1 - s ** 1.6)
        C = np.repeat(mix(colour, tip, np.clip(.25 + s[:, 0], 0, 1))[:, None], 2, 1)
        for e, sign in ((o * .0015, 1), (-o * .0015, -1)):
            q = np.stack([path - half * sign + e, path + half * sign + e], 1)
            g = grid(q, C)
            f = np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])
            out.append(Shape(g.V, g.T if (f @ o) * sign > 0 else g.T[:, ::-1], g.C))
    return join(*out)


def cloth(f, rows, n, dye, columns=80, folds=9, depth=.05, power=1.3, gap=None, joint="Clothing", lining=None, edge=None, torn=None, seed=1, ragged=.0):
    """A garment: outside, lining, dark edge and a frayed hem. gap: (heights, half openings in degrees). torn: arguments for fray."""
    rows = refine(rows, n)
    fold = lambda a, t: depth * t ** power * (np.sin(folds * a + 1.1 * np.sin(2 * a)) + .35 * np.sin((folds * 2 + 1) * a + 2.))
    g = np.interp(rows[:, 0], *gap) if gap else 0
    G = shell(rows, "FFFFFF", g, 360 - g, columns, fold).G
    if ragged:
        t = np.linspace(1, 0, n)[:, None]
        G[..., 1] += ragged * noise(columns, 7, seed, gap is None) * t ** 3
    C = dye(G)
    f.add(joint, grid(G, C, closed=gap is None), crease=85)
    if lining:
        f.add(joint, grid(G * [.975, 1, .975], lining, closed=gap is None), crease=85)
    if gap:
        for e in (0, -1):
            f.add(joint, tube(G[:, e], .0075, edge or BLACK, 6), crease=85)
    if torn:
        f.add(joint, fray(G[0], np.asarray(C[0].mean(0)), seed=seed, closed=gap is None, centre=(0, G[0, :, 1].mean(), 0), **torn), crease=85)
    return G


def arms(f, colour, low, light, r=(.066, .072, .062), fore=(.060, .056, .054), end=.86, bell=.012, lining=BLACK, torn=.045, seed=1):
    """Narrow sleeves with strokes along them and a frayed mouth."""
    for s in (1, -1):
        for j in ("Shoulder", "Elbow"):
            i = f.find(f"{j} {s}")
            hand = f.p.bone[i] == f.nodes.index(f"Elbow {s}")
            z = np.array([f.P[f.lab == k, 2].mean() for k in range(f.lab.max() + 1)])[f.lab[i]]
            f.hide(i[~(hand & (z > (.38 if s > 0 else .28)))])
        top, elbow = V3(.150 * s, 1.105, .0), V3(.200 * s, .872, .112 if s > 0 else .068)
        wrist = V3(.17, .835, .345) if s > 0 else V3(-.175, .735, .255)
        n = 12
        t = np.linspace(0, 1, n)
        up = curve([top, (top + elbow) / 2 + V3(.016 * s, .008, -.012), elbow + V3(.002 * s, -.010, 0)], n)
        tip = elbow + (wrist - elbow) * end
        lo = curve([elbow + V3(0, -.004, -.006), (elbow + tip) / 2 + V3(0, -.010 - .4 * bell, 0), tip], n)
        for joint, path, rad, q in ((f"Shoulder {s}", up, np.interp(t, [0, .5, 1], r), 0), (f"Elbow {s}", lo, np.interp(t, [0, .5, 1], fore) + bell * smooth(.2, 1, t), 1)):
            tb = tube(path, rad * (1 + .045 * np.sin(t * 19 + s) * smooth(.2, .8, t)), "FFFFFF", 16, caps=False)
            G = tb.V.reshape(n, 16, 3)
            C = wash(low, colour, light, seed + s + q + 1, 3, .5)(G[::-1])[::-1]
            f.add(joint, grid(G, C, closed=True), crease=85)
            f.add(joint, brush(G, [(.05, .85, .20 if q else .30, .045, 1.), (.0, .6, .68, .034, -.6)], mix(low, BLACK, .5), seed + 5 * s + q + 9), crease=85)
        f.add(f"Shoulder {s}", blob(top + V3(0, -.012, 0), (r[0] * 1.02,) * 3, colour, 8, 14), crease=85)
        f.add(f"Elbow {s}", blob(elbow, (fore[0] * 1.02,) * 3, mix(colour, low, .5), 7, 12), crease=85)
        f.add(f"Elbow {s}", tube(lo, np.maximum(np.interp(t, [0, .5, 1], fore) + bell * smooth(.2, 1, t) - .006, .01), lining, 14, caps=False), crease=85)
        if torn:
            way = unit(tip - elbow)
            a = np.linspace(0, 2 * np.pi, 16, endpoint=False)
            u = unit(np.cross(way, [0, 1, .2])); w = np.cross(way, u)
            ring = tip + (fore[2] + bell) * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w)
            f.add(f"Elbow {s}", fray(ring, mix(colour, low, .5), low, 14, (torn * .4, torn), .024, seed + s, centre=tip, down=way * .75 + V3(0, -.45, 0), flare=.05), crease=85)


def calm(f, skin, hair, brow=None, open_=.62, mouth=.0, eye="2A2320", keep=(140, 70), weary=.5, pale="D9CDB6", shade="4A2A26"):
    """A quiet face: narrow eyes under a dark lid line, hollow cheeks, a straight mouth. weary: shadows round the eyes."""
    H = "Head"
    head = f.find(H, (-.03, 1.32, -.02), (.03, 1.36, .02))
    head = head[np.bincount(f.lab[head])[f.lab[head]] > 200]
    f.head, hairs = head, []
    for k in np.unique(f.lab[f.find(H)]):
        i = np.where(f.lab == k)[0]
        n, c, s = len(i), (f.P[i].min(0) + f.P[i].max(0)) / 2, np.ptp(f.P[i], 0)
        if n == 340 or n == 48 and c[1] < 1.25 or n == 70 and s[1] < .1 or n == 42:
            f.paint(i, skin, .9)
        elif n in keep and c[1] < 1.42:
            f.paint(i, hair, .7)
            hairs.append(i)
        else:
            f.hide(i)
    f.hair = np.concatenate(hairs) if hairs else head
    P = f.P[head]

    def front(x, y, up=.004):
        x, y = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float))
        return np.nan_to_num(f.cast(head, np.stack([x, y, 0 * x], -1)), nan=.09) + [0, 0, up]
    f.face = front
    C = f.p.linear()[head]
    for x, y, rx, ry, k in ((.050, 1.334, .040, .026, .30 + .35 * weary), (.084, 1.276, .026, .036, .20 + .25 * weary), (.0, 1.252, .040, .010, .22), (.0, 1.385, .10, .018, .18)):
        for s in ((-1, 1) if x else (1,)):
            d = np.linalg.norm((P - V3(s * x, y, .10)) / V3(rx, ry, .07), axis=1)
            C = mix(C, mix(skin, shade, .75), k * np.exp(-d ** 2))
    f.p.set_linear(head, C)
    for s in (-1, 1):
        cx, cy, rx, ry = s * .0495, 1.3300, .0225, .0175 * open_
        a = np.linspace(0, 2 * np.pi, 20, endpoint=False)
        for r1, r2, x0, col, up in ((rx, ry, cx, pale, .0035), (.0102, min(.0102, ry * .98), cx - s * .001, eye, .0050), (.0050, min(.0055, ry * .7), cx - s * .001, "0E0C10", .0060)):
            ring = front(x0 + r1 * np.sin(a), cy + r2 * np.cos(a) * np.where(np.cos(a) > 0, 1, .8) - .0008, up)
            f.add(H, Shape(np.vstack([ring, front([x0], [cy], up + .001)]), np.c_[np.arange(20), (np.arange(20) + 1) % 20, np.full(20, 20)], col), crease=85)
        x = np.linspace(cx - s * .024, cx + s * .031, 13)
        q = (x - cx) / .0235 * s
        y = cy + ry * np.sqrt(np.clip(1.02 - np.clip(q, -1, 1) ** 2, 0, 1)) - .0035 * np.clip(q, 0, 2) ** 2
        f.add(H, ribbon(front(x, y, .0065), [0, .15, 1], .0078, "15110F", .003, np.interp(np.linspace(0, 1, 13), [0, .25, .75, 1], [.25, 1, .9, .1])), crease=85)
        x = np.linspace(cx - .018, cx + .018, 8)
        f.add(H, ribbon(front(x, cy - .0165 * open_ - .003, .003), [0, 0, 1], .0032, mix(skin, shade, .8), .002, np.sin(np.linspace(.3, 2.84, 8))), crease=85)
        x = np.linspace(.016, .088, 11) * s
        y = 1.3600 + .010 * np.sin(np.linspace(1.0, 2.7, 11)) + .19 * (.045 - np.abs(x)) * weary
        f.add(H, ribbon(front(x, y, .0045), [0, .2, 1], .0085, brow or hair, .004, np.interp(np.linspace(0, 1, 11), [0, .3, 1], [.5, 1, .08])), crease=85)
    f.add(H, blob(front([0], [1.303], .002)[0], (.0125, .0105, .0135), mix(skin, shade, .10), 8, 12), crease=85)
    f.add(H, blob(front([0], [1.328], -.006)[0], (.0085, .030, .013), mix(skin, "FFFFFF", .04), 8, 12), crease=85)
    x = np.linspace(-.026, .026, 11)
    f.add(H, ribbon(front(x, 1.2655 + mouth * .008 * (x / .026) ** 2, .0035), [0, 0, 1], .0058, mix(skin, "3A1418", .78), .003, np.sin(np.linspace(.35, 2.8, 11)) ** .6), crease=85)


def band(rows, colour, columns=48, folds=0, depth=0):
    return shell(rows, colour, columns=columns, fold=(lambda a, t: depth * np.sin(folds * a + 1.1 * np.sin(2 * a))) if folds else None)


def cord(points, r, colour, n=16, knots=0, seed=1):
    P = curve(points, n)
    s = tube(P, r, colour, 6)
    for k in range(knots):
        s = s + blob(P[int((k + .7) / knots * (n - 1))], (r * 2.1, r * 1.7, r * 2.1), colour, 5, 7)
    return s


def tail(points, normals, width, colour, tip=BLACK, n=16, torn=5, seed=1, thick=.008):
    """The loose end of a scarf or a sash, running out into brush points."""
    P, N = curve(points, n), unit(curve(normals, n))
    t = np.linspace(0, 1, n)
    C = mix(colour, tip, .75 * smooth(.35, 1, t))
    s = ribbon(P, N, width * np.interp(t, [0, .3, .8, 1], [.6, 1, 1.05, .85]), C, thick)
    way, side = unit(P[-1] - P[-2]), unit(np.cross(P[-1] - P[-2], N[-1]))
    rng = np.random.default_rng(seed)
    for q in np.linspace(-.36, .36, torn):
        a = P[-1] + side * q * width
        L = width * rng.uniform(.6, 1.5)
        s = s + ribbon(np.array([a - way * .01, a + way * L * .5, a + way * L + side * rng.normal() * .01]), N[-1], np.array([1, .7, .06]) * width / torn * 1.25, C[-1], thick * .7)
    return s
