"""What all the people share: their base figure, brush and ink. Few heavy strokes along the cloth, dark overlaps, hems that fray, and a calm face."""
import numpy as np
from kit import *

BONE, BONE_LOW, BONE_HIGH = "CFC2A4", "8F8369", "DDD1B5"
BLACK, SOOT, SMOKE = "141318", "2A282F", "4C4952"
WINE, WINE_LOW = "7A1C28", "3F0F18"
BRONZE, BRONZE_LOW = "8E7448", "4B3B26"
LEATHER, LEATHER_LOW, IRON, IRON_LOW, STEEL = "6E4A32", "33211A", "7D7B76", "3B3A3E", "A5A297"
BASE = "100993e415ac7c24b0bcb293f658e2383b3de7c2"
STRING = "8C7A58"


# ---------------------------------------------------------------- the base figure
def undress(f):
    """Keep head, arms, legs, trunk and folio. The torn cape, tails, tube and loose patches go."""
    body = f.p.bone[:f.n] == f.nodes.index("Clothing")
    f.hide(np.where(body)[0])
    for j in ("Hem 1", "Hem -1"):
        f.hide(f.find(j))
    for s in (1, -1):
        patch = f.find(f"Shoulder {s}")
        size = np.bincount(f.lab[patch])
        f.hide(patch[size[f.lab[patch]] > 200])


def hide_legs(f, *joints):
    """Under a long skirt the thighs (and shins) are never seen, but they would poke through it."""
    for j in joints:
        for s in (1, -1):
            f.hide(f.find(f"{j} {s}"))


def tuck(f, high, front=False):
    """Drop what a skirt covers above this height, so that a swinging leg does not come through the cloth.
    front: only the forward half, for an apron that is open behind."""
    for s in (1, -1):
        for j in ("Hip", "Knee"):
            i = f.find(f"{j} {s}")
            f.hide(i[(f.P[i, 1] > high) & ((f.N[i, 2] > .1) | (not front))])


def limbs(f, sleeve, cuff, hand, trouser, boot, shoe, forearm=None):
    for s in (1, -1):
        for joint, main in ((f"Shoulder {s}", sleeve), (f"Elbow {s}", forearm or sleeve)):
            for k in np.unique(f.lab[f.find(joint)]):
                i = np.where(f.lab == k)[0]
                if f.hidden[i].all():
                    continue
                size = np.ptp(f.P[i], 0).max()
                skin = joint.startswith("Elbow") and f.P[i, 2].mean() > (.38 if s > 0 else .28)
                band = len(i) == 48
                f.paint(i, hand if skin else cuff if band else main)
        f.paint(f.find(f"Hip {s}"), trouser)
        f.paint(f.find(f"Knee {s}"), boot)
        f.paint(f.find(f"Ankle {s}"), shoe)


# ---------------------------------------------------------------- brush and ink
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


class Dyed(np.ndarray):
    """A cloth grid that remembers its colours."""
    colours = None


def dyed(G, C):
    G = G.view(Dyed)
    G.colours = C
    return G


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
    under = getattr(G, "colours", None)
    G = np.asarray(G)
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
            half = width / m / cell * .62 * np.interp((t - t[0]) / (t[-1] - t[0]), [0, .08, .6, 1], [.35, 1, .9, .15])
            mid = v * c + q * width / cell * (1 + .10 * t) + lean * t + .12 * np.sin(5 * t + k)
            u = (a + (b - a) * t) * (r - 1)
            A, NA = at(u, mid - half)
            B, NB = at(u, mid + half)
            P = np.stack([A + NA * lift, B + NB * lift], 1)
            g = grid(P, "FFFFFF")
            f = np.cross(P[4, 1] - P[4, 0], P[5, 1] - P[4, 0])
            C = np.repeat((lin(colour) if isinstance(colour, str) else np.asarray(colour))[None], len(P), 0)
            if under is not None:
                cloth = under[np.clip(np.round(u).astype(int), 0, r - 1), np.round(mid).astype(int) % c]
                C = mix(C, cloth, .85 * smooth(.45, 1, np.linspace(0, 1, len(P))) + .5 * smooth(.12, 0, np.linspace(0, 1, len(P))) * (a > .01))
            C = np.repeat(C, 2, 0)
            out.append(Shape(g.V, g.T if f @ NA[4] > 0 else g.T[:, ::-1], C))
    return join(*out)


def fray(edge, colour, tip=BLACK, count=40, length=(.03, .10), width=.030, seed=1, centre=None, down=(0, -1, 0), flare=.18, closed=True, hair=False):
    """An edge that runs out in soft tongues. Each one grows out of the edge and follows its bend. colour: one, or one for each point of the edge.
    centre: what counts as inside. down: one direction, or one for each point. hair: narrower and pointed, for fur."""
    rng = np.random.default_rng(seed)
    E = np.asarray(edge, float)
    n = len(E)
    c = E.mean(0) if centre is None else np.asarray(centre, float)
    ways = np.broadcast_to(np.asarray(down, float), E.shape)
    dye = np.broadcast_to(lin(colour) if isinstance(colour, str) else np.asarray(colour, float), E.shape)
    if closed:
        E, ways, dye = (np.concatenate([a, a[:1]]) for a in (E, ways, dye))
    at = np.r_[0, np.cumsum(np.linalg.norm(np.diff(E, axis=0), axis=1))]
    whole = at[-1]
    pick = lambda a, u: np.stack([np.interp(u, at, a[:, k]) for k in range(3)], -1)
    count, m, rows = (count, 3, 3) if hair else (max(4, int(count * .55)), 6, 4)
    v, s = np.linspace(-1, 1, m), np.linspace(0, 1, rows)[:, None]
    form = (1 - np.abs(v)) ** .9 if hair else (1 - np.abs(v) ** 2.2) ** .8
    out = []
    for k in range(count):
        L = length[0] + (length[1] - length[0]) * rng.random() ** (1.4 if hair else 2.2)
        W = width * rng.uniform(.9, 1.5) * (1 if hair else 1.7)
        u = (k + .5 + rng.uniform(-.4, .4)) / count * whole + v * W / 2
        u = u % whole if closed else np.clip(u, 0, whole)
        p, way, C = pick(E, u), pick(ways, u), pick(dye, u)
        o = unit((p - c) * [1, 0, 1])
        drop = L * form * s
        lean = unit(p[-1] - p[0]) * rng.normal() * (.30 if hair else .16) * L
        P = p - way * .010 * (1 - s)[..., None] + way * drop[..., None] + o * (flare * drop ** 1.5 / max(L, 1e-6) ** .5 + .0008 * (1 + k % 3))[..., None] + lean * (form * s ** 2)[..., None]
        C = mix(np.repeat(C[None], rows, 0), tip, .75 * np.clip(form * s, 0, 1))
        for q, e in ((P, .0006), (P[:, ::-1], -.0006)):
            g = grid(q + o[::(1 if e > 0 else -1)] * e, C if e > 0 else C[:, ::-1])
            f = np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])
            out.append(Shape(g.V, g.T if (f @ o[m // 2]) * e >= 0 else g.T[:, ::-1], g.C))
    return join(*out)


def drape(f, G, clear=.016):
    """Push a cloth out so that it lies over the upper arms instead of being pierced by them."""
    G = np.array(G, float)
    d = unit(G * [1, 0, 1])
    have = np.linalg.norm(G * [1, 0, 1], axis=-1)
    need = np.zeros_like(have)
    for path, rad in f.sleeves:
        for q, k in zip(curve(path, 30), np.interp(np.linspace(0, 1, 30), np.linspace(0, 1, len(rad)), rad) + clear):
            cut = k ** 2 - (G[..., 1] - q[1]) ** 2
            along = d[..., 0] * q[0] + d[..., 2] * q[2]
            cut = cut - (q[0] ** 2 + q[2] ** 2 - along ** 2)
            need = np.maximum(need, np.where(cut > 0, along + np.sqrt(np.clip(cut, 0, None)), 0))
    more = np.clip(need - have, 0, None) * np.interp(np.arange(len(G)), [0, len(G) - 3, len(G) - 1], [1, 1, 0])[:, None]
    for _ in range(3):                                 # no hard step where the arm begins
        soft = np.pad(more, 1, mode="edge")
        more = np.maximum(more, (soft[:-2, 1:-1] + soft[2:, 1:-1] + soft[1:-1, :-2] + soft[1:-1, 2:] + 2 * soft[1:-1, 1:-1]) / 6)
    return G + d * more[..., None]


def cloth(f, rows, n, dye, columns=80, folds=9, depth=.05, power=1.3, gap=None, joint="Clothing", lining=None, edge=None, torn=None, seed=1, ragged=.0, trail=.0, over=False):
    """A garment: outside, lining, dark edge and a frayed hem. gap: (heights, half openings in degrees). torn: arguments for fray. over: it lies over the sleeves."""
    rows = refine(rows, n)
    fold = lambda a, t: depth * t ** power * (np.sin(folds * a + 1.1 * np.sin(2 * a)) + .35 * np.sin((folds * 2 + 1) * a + 2.))
    g = np.interp(rows[:, 0], *gap) if gap else 0
    G = shell(rows, "FFFFFF", g, 360 - g, columns, fold).G
    if ragged:
        t = np.linspace(1, 0, n)[:, None]
        G[..., 1] += ragged * noise(columns, 7, seed, gap is None) * t ** 3
    if trail:                                          # longer behind
        t = np.linspace(1, 0, n)[:, None]
        G[..., 1] -= trail * t ** 1.5 * smooth(-.2, 1, -np.cos(np.arctan2(G[..., 0], G[..., 2])))
    if over:
        G = drape(f, G)
    C = dye(G)
    f.add(joint, grid(G, C, closed=gap is None), crease=85)
    if lining:
        f.add(joint, grid(G * [.975, 1, .975], lining, closed=gap is None), crease=85)
    if gap:
        for e in (0, -1):
            f.add(joint, tube(np.asarray(G[:, e]), .0062, mix(edge or BLACK, C[:, e], .45), 6), crease=85)
    G = dyed(G, C)
    if torn:
        f.add(joint, fray(np.asarray(G[0]), np.asarray(C[0]), seed=seed, closed=gap is None, centre=(0, G[0, :, 1].mean(), 0), **torn), crease=85)
    return G


def arms(f, colour, low, light, r=(.066, .072, .062), fore=(.060, .056, .054), end=.86, bell=.012, lining=BLACK, torn=.045, seed=1, rolled=None):
    """Sleeves that hang: one line from the neck over the shoulder, no step at the elbow, the slack below the arm.
    rolled: the colour of a sleeve that is turned up at the elbow."""
    bend, f.sleeves = (r[2] + fore[0]) / 2, []
    for s in (1, -1):
        for j in ("Shoulder", "Elbow"):
            i = f.find(f"{j} {s}")
            hand = f.p.bone[i] == f.nodes.index(f"Elbow {s}")
            z = np.array([f.P[f.lab == k, 2].mean() for k in range(f.lab.max() + 1)])[f.lab[i]]
            keep = hand & (z > (.38 if s > 0 else .28))
            f.hide(i[~hand | (np.bincount(f.lab)[f.lab[i]] == 48)] if rolled else i[~keep])
            if keep.any():
                palm, skin = f.P[i[keep]].mean(0), np.median(f.p.linear()[i[keep]], 0)
        neck, top, elbow = V3(.080 * s, 1.096, -.006), V3(.146 * s, 1.080, .0), V3(.198 * s, .874, .112 if s > 0 else .068)
        wrist = V3(.17, .835, .345) if s > 0 else V3(-.175, .735, .255)
        n = 15
        t = np.linspace(0, 1, n)
        tip = elbow + (wrist - elbow) * end
        up = curve([neck, top, (top + elbow) / 2 + V3(.012 * s, .004, -.010), elbow], n)
        lo = curve([elbow + (elbow - wrist) * .06, (elbow + tip) / 2 + V3(0, -.006, 0), tip], n)
        if rolled:
            q = curve([up[-2], elbow + (wrist - elbow) * .20], 5)
            for m, k in ((0, .98), (2, 1.03), (4, .96)):
                f.add(f"Elbow {s}" if m else f"Shoulder {s}", ring_round(q[m], q[4] - q[0], r[2] * k, .021, mix(rolled, low, .18 * m)), crease=85)
        parts = [(f"Shoulder {s}", up, np.interp(t, [0, .26, .6, 1], [.034, r[0] * .97, r[1], bend]), 0)]
        k, c = f.nodes.index(f"Shoulder {s}"), f.nodes.index("Clothing")     # where the sleeve is, seen from the clothes of this figure
        way = f.M[c] @ np.linalg.inv(f.own[c]) @ f.own[k] @ np.linalg.inv(f.M[k])
        f.sleeves.append((up @ way[:3, :3].T + way[:3, 3], parts[0][2]))
        if not rolled:
            parts.append((f"Elbow {s}", lo, np.interp(t, [0, .12, .5, 1], [bend * .8, bend * 1.01, fore[1], fore[2]]) + bell * smooth(.25, 1, t), 1))
        for joint, path, rad, q in parts:
            G = tube(path, rad, "FFFFFF", 18, caps=False).V.reshape(n, 18, 3)
            out = unit(G - path[:, None])
            down = np.clip(-out[..., 1], 0, 1)
            a = np.linspace(0, 2 * np.pi, 18, endpoint=False)
            slack = (.014 + 1.1 * bell) * smooth(.2, 1, t) if q else .016 * np.sin(np.pi * np.clip(t * 1.05, 0, 1)) ** 2
            G[..., 1] -= slack[:, None] * down ** 1.4
            G = G + out * (.0045 * np.sin(3 * a + 5 * t[:, None] + s) * (smooth(0, .4, t) * (1 if q else smooth(1, .75, t)))[:, None])[..., None]
            fold = np.sin(4 * a + 3.2 * t[:, None] + seed)
            C = mix(colour, light, np.clip(.42 * np.clip(out[..., 1], 0, 1) + .16 * np.clip(fold, 0, 1), 0, 1))
            C = mix(C, low, np.clip(.50 * down + .22 * np.clip(-fold, 0, 1) + (.55 * smooth(.55, 1, t) if q else 0 * t)[:, None], 0, 1))
            f.add(joint, grid(G, C, closed=True), crease=85)
            marks = [(.08, .70, .36, .036, .8)] if q else [(.35, .95, .60, .040, -.8)]
            f.add(joint, brush(dyed(G, C), marks, mix(low, BLACK, .5), seed + 5 * s + q + 9), crease=85)
            if q:
                f.add(joint, grid((path[:, None] + (G - path[:, None]) * .93)[3:, ::-1], mix(lining, low, .35), closed=True), crease=85)
                f.add(joint, tube(np.asarray(G[-1]), .006, mix(colour, low, .7), 6, closed=True), crease=85)
                if torn:
                    f.add(joint, fray(G[-1], mix(colour, low, .55), low, 12, (torn * .35, torn), .026, seed + s, centre=tip, down=unit(tip - elbow) * .6 + V3(0, -.6, 0), flare=.05), crease=85)
                f.add(joint, tube(curve([elbow + (wrist - elbow) * .55, wrist, palm], 7), np.linspace(.038, .034, 7), skin, 10), crease=85)     # the wrist inside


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


def strand(P, N, width, thick, C, sides=10):
    """A soft flat band with round edges. width and thick: one per point."""
    S = unit(np.cross(unit(np.gradient(P, axis=0)), N))
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    G = P[:, None] + S[:, None] * (np.cos(a)[None, :, None] * (width / 2)[:, None, None]) + N[:, None] * (np.sin(a)[None, :, None] * (np.broadcast_to(thick, width.shape) / 2)[:, None, None])
    C = np.repeat(C[:, None], sides, 1)
    C = mix(C, C * .55, np.clip(np.abs(np.cos(a)) ** 6, 0, 1)[None] * .8)
    s = grid(G, C, closed=True)
    f = np.cross(s.V[s.T[0, 1]] - s.V[s.T[0, 0]], s.V[s.T[0, 2]] - s.V[s.T[0, 0]])
    s = s if f @ (s.V[s.T[0]].mean(0) - P[0]) > 0 else Shape(s.V, s.T[:, ::-1], s.C)
    return s + fan(G[-1], C[-1, 0]) + fan(G[0][::-1], C[0, 0])


def tail(points, normals, width, colour, tip=BLACK, n=16, torn=5, seed=1, thick=.008):
    """The loose end of a scarf or a sash: folded together where it is held, wider below, running out in soft tongues."""
    P, N = curve(points, n), unit(curve(normals, n))
    t = np.linspace(0, 1, n)
    rng = np.random.default_rng(seed)
    side = unit(np.cross(np.gradient(P, axis=0), N))
    P = P + N * (.10 * width * np.sin(5 * t + seed) * t)[:, None]
    C = mix(colour, tip, .75 * smooth(.35, 1, t))
    wide = width * np.interp(t, [0, .15, .5, 1], [.45, .75, 1, .92])
    s = strand(P, N, wide, thick * np.interp(t, [0, .3, 1], [2.6, 1.6, 1]), C, 8)
    for q in (-.24, .20):                              # two soft folds along it
        s = s + strand(P[:-1] + side[:-1] * (q * wide[:-1])[:, None] + N[:-1] * thick * .30, N[:-1], width * .40 * np.sin(np.linspace(.35, 2.9, n - 1)), thick, C[:-1] * 1.05, 5)
    way = unit(P[-1] - P[-2])
    m = max(3, torn - 1)
    for q in np.linspace(-.36, .36, m):
        a, L, u = P[-1] + side[-1] * q * width, width * rng.uniform(.25, .75), np.array([0, .4, .75, .93, 1])
        s = s + strand(a - way * .012 + way * (L * u)[:, None] + side[-1] * (rng.normal() * .10 * L * u ** 2)[:, None], np.repeat(N[-1:], 5, 0), width / m * 1.2 * np.sqrt(np.clip(1 - u ** 2.6, .004, 1)), thick * .8, np.repeat(C[-1:], 5, 0), 5)
    return s


# ---------------------------------------------------------------- clothes and small things
def fluff(path, radius, colour, dark, seed=3, sides=12, amount=.28, closed=True):
    """A rope of fleece: a tube with a restless surface, darker underneath."""
    s = tube(path, radius, colour, sides=sides, closed=closed)
    rng = np.random.default_rng(seed)
    n = len(path)
    ring = np.arange(len(s.V)) // sides
    bump = rng.normal(size=(n, sides))
    for axis, wrap in ((0, closed), (1, True)):
        bump = bump + .55 * (np.roll(bump, 1, axis) + np.roll(bump, -1, axis))
    bump = bump / bump.std() * amount * .52
    use = ring < (n + 1 if closed else n)
    P = np.asarray(path)[ring % n] if closed else np.asarray(path)[np.minimum(ring, n - 1)]
    k = 1 + np.where(use, bump[ring % n, np.arange(len(s.V)) % sides], 0)
    V = P + (s.V - P) * k[:, None]
    up = unit(s.V - P)[:, 1]
    return Shape(V, s.T, mix(dark, colour, np.clip(.74 + .34 * up + 1.1 * (k - 1), 0, 1)))


def loop(w, front, back, y, cz=0, n=40, tilt=0, wave=0):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    return np.stack([w * np.sin(a), y + tilt * np.cos(a) + wave * np.sin(5 * a), cz + np.where(np.cos(a) > 0, front, back) * np.cos(a)], -1)


def plate(w, h, colour, at, R=None, thick=.012, hole=True, edge=None):
    """A flat tag with clipped upper corners; stands in x and y, faces +z, hangs from its top."""
    c = min(w, h) * .26
    o = np.array([(-w / 2, -h), (w / 2, -h), (w / 2, -c), (w / 2 - c, 0), (-w / 2 + c, 0), (-w / 2, -c)])
    ring = lambda k, z: np.c_[o[:, 0] * k, (o[:, 1] + h / 2) * k - h / 2, np.full(6, z)]
    t = thick / 2
    G = np.stack([ring(.9, -t), ring(1, -t * .4), ring(1, t * .4), ring(.9, t)])
    s = grid(G, edge or mix(colour, "3A2E22", .35), closed=True)
    s = s + fan(ring(.9, t), colour) + fan(ring(.9, -t)[::-1], mix(colour, "3A2E22", .15))
    if hole:
        s = s + tube(loop(w * .07, w * .07, w * .07, 0, n=8) @ euler(90).T + [0, -c * .62, t], w * .035, "5A4636", sides=5, closed=True)
    return s.move(R, at)


def numbered(text, w, h, colour, ink, at, R=None, size=.55):
    p = plate(w, h, colour, (0, 0, 0))
    s = size * h
    wide = (len(text) - 1) * 1.35 * s / 1.6 + s / 1.6
    p = p + write(text, (wide / 2, -h * .88, .0065), (-1, 0, 0), (0, 1, 0), s, ink, thick=.2)
    return p.move(R, at)


def ring_path(centre, axis, radius, n=18):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    t = unit(axis)
    u = unit(np.cross(t, [0, 1, .2]))
    return np.asarray(centre, float) + radius * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * np.cross(t, u))


def ring_round(centre, axis, radius, thick, colour, n=18):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    t = unit(axis)
    u = unit(np.cross(t, [0, 1, .2]))
    w = np.cross(t, u)
    return tube(np.asarray(centre) + radius * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w), thick, colour, 8, closed=True, up=t)


def bow(at, size, colour, normal=(0, 0, 1), tails=.9):
    """A tied bow facing +z before it is turned."""
    loops = [tube(curve([(0, 0, 0), (s * .55, .42, .12), (s * .95, .1, .05), (s * .5, -.18, .12), (0, 0, 0)], 14), .13, colour, 6, flat=.5) for s in (-1, 1)]
    ends = [tube(curve([(0, 0, 0), (s * .28, -.5, .1), (s * .42, -tails, .04)], 7), .11, colour, 6, flat=.5) for s in (-1, 1)]
    k = join(*loops, *ends, blob((0, 0, .06), (.17, .17, .15), colour, 6, 8))
    z = unit(normal)
    x = unit(np.cross([0, 1, 0], z)) if abs(z[1]) < .95 else V3(1, 0, 0)
    return Shape(k.V * size, k.T, k.C).move(np.stack([x, np.cross(z, x), z], 1), at)


def parcel(size, at, paper, string, turn=0):
    w, h, d = size
    p = box(size, paper, bevel=.008, top=mix(paper, "FFFFFF", .18))
    e = .004
    for path in ([(0, -h / 2, d / 2 + e), (0, h / 2 + e, d / 2 + e), (0, h / 2 + e, -d / 2 - e), (0, -h / 2, -d / 2 - e)],
                 [(w / 2 + e, -h / 2, 0), (w / 2 + e, h / 2 + e, 0), (-w / 2 - e, h / 2 + e, 0), (-w / 2 - e, -h / 2, 0)]):
        p = p + tube(path, .008, string, 6)
    p = p + bow((0, h / 2 + .012, 0), min(w, d) * .42, string, (0, .97, .25))
    return p.move(euler(0, turn, 0), at)


def apple(at, r, colour="C8402F", leaf="5E8B3A"):
    s = lathe([(0, -.82), (.45, -.92), (.86, -.45), (1.0, .1), (.88, .62), (.5, .88), (.16, .78), (0, .6)],
              [mix(colour, "E8B24A", k) for k in (.5, .45, .2, .05, 0, .1, .3, .35)], 14)
    s = Shape(s.V * r, s.T, s.C)
    return (s + tube([(0, .6 * r, 0), (.08 * r, 1.0 * r, 0), (.22 * r, 1.4 * r, 0)], r * .09, "4A3526", 5)
            + blob((.5 * r, 1.25 * r, .05 * r), (.42 * r, .08 * r, .2 * r), leaf, 5, 7, euler(0, 0, 18))).move(None, at)


def chain(path, links, width, thick, light="E2DAC6", dark="A79F8E"):
    step = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
    point = lambda d: np.array([np.interp(d, step, path[:, j]) for j in range(3)])
    out = []
    for k in range(links):
        d = step[-1] * (k + .5) / links
        c, t = point(d), unit(point(d + .01) - point(d - .01))
        side = unit(np.cross(t, [.1, .2, 1]))
        u = side if k % 2 else unit(np.cross(side, t))
        a = np.linspace(0, 2 * np.pi, 12, endpoint=False)
        reach = step[-1] / links * .74
        out.append(tube(c + np.cos(a)[:, None] * t * reach + np.sin(a)[:, None] * u * width, thick, light if k % 2 else dark, 6, closed=True))
    return join(*out)


def seal(at, r, colour, R=None):
    """Pressed wax: an uneven disc with a raised rim and four plain strokes."""
    a = np.linspace(0, 2 * np.pi, 22, endpoint=False)
    k = 1 + .07 * np.sin(5 * a + .5) + .05 * np.sin(3 * a)
    ring = lambda q, z: np.stack([r * q * k * np.sin(a), r * q * k * np.cos(a), np.full(22, z)], -1)
    G = np.stack([ring(.96, -.006), ring(1, .0), ring(.9, .010), ring(.72, .010), ring(.66, .004)])
    s = grid(G, np.repeat(np.stack([lin(colour) * v for v in (.6, .8, 1.35, 1.1, .7)])[:, None], 22, 1), closed=True) + fan(ring(.66, .004), lin(colour) * .95)
    mark = join(*(tube([(x * r, -r * h, .006), (x * r, r * h, .006)], r * .07, lin(colour) * 1.5, 5) for x, h in ((-.39, .22), (-.13, .36), (.13, .30), (.39, .24))))
    return (s + mark).move(euler(-18) if R is None else R, at)


def label(at, R=None, size=.042, colour="C9B78E"):
    """An old paper tag on a thread, as large as a tag is."""
    return plate(size, size * 1.45, colour, (0, 0, 0), thick=.005).move(R, at) + tube([V3(*at) + [0, .05, -.004], at], .0028, STRING, 4)


def hair_cap(f, colour, low, lines, lift=.007, line=lambda c: np.interp(c, [-1, -.3, .3, 1], [-38, -22, 24, 46]), seed=1, front=0.):
    """Hair drawn over the whole head with a few heavy strokes in it."""
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 44, endpoint=False)
    e = line(np.cos(np.radians(az)))
    G = np.array([f.around(both, (0, 1.352, -.012), np.c_[az, e + (87 - e) * t], lift + front * smooth(-.1, .8, np.cos(np.radians(az))) * (1 - t) + .012 * np.sin(np.pi * t) ** .7) for t in np.linspace(0, 1, 9)])
    k = np.sin(np.radians(az) * 9 + 1)
    C = mix(low, colour, np.clip(smooth(0, .5, np.linspace(0, 1, 9))[:, None] * .7 + .3 + .16 * k, 0, 1))
    f.add("Head", grid(G, C, closed=True) + fan(G[-1], C[-1, 0]) + fan(G[-1][::-1], C[-1, 0]), crease=85)
    if not lines:
        return G
    f.add("Head", brush(dyed(G, C), lines, mix(low, BLACK, .55), seed), crease=85)
    return G


def wrap(f, colour, low, seed=1, w=.128, y=1.165, r=.030, turns=2):
    for k in range(turns):
        P = loop(w + .016 * k, w + .018 * k, w * .88 + .012 * k, y - .036 * k + .012, .004, 36, tilt=-.028 - .008 * k)
        n = noise(36, 5, seed + k)
        f.add("Clothing", tube(P, r * (1 + .16 * n), mix(low, colour, np.clip(.72 + .4 * n, 0, 1)), 9, closed=True), crease=85)


def collar(f, colour, low, high, w=.118, front=26, flare=.022):
    rows = refine([(1.135, w + .010, w + .004, w - .008, 0, 0), (1.19, w - .006, w - .012, w - .020, 0, 0), (high, w + flare, w + flare * .4, w + flare * .6, 0, -.004)], 8)
    g = np.interp(rows[:, 0], [1.135, high], [6, front])
    K = shell(rows, "FFFFFF", g, 360 - g, 44).G
    K[-1, :, 1] += .012 * np.cos(np.linspace(0, 2 * np.pi, 44)) - .008
    C = wash(low, colour, colour, 3, 5)(K)
    f.add("Clothing", grid(K, C), crease=85)
    f.add("Clothing", grid(K * [.955, 1, .955], mix(low, BLACK, .45)), crease=85)
    f.add("Clothing", tube(np.vstack([K[::-1, 0], K[0], K[:, -1], K[-1, ::-1]]), .0055, mix(low, BLACK, .5), 5), crease=85)
    f.add("Clothing", brush(dyed(K, C), [(.0, .9, .16, .030, 1), (.0, .9, .85, .030, -1)], mix(low, BLACK, .6), 8, closed=False), crease=85)


def apron(f, colour=BONE, low="4A4034", light=BONE_HIGH, rows=((.20, .232, .264, .20, 0, .004), (.45, .214, .218, .18, 0, .002), (.68, .184, .166, .15, 0, 0), (.83, .164, .150, .14, 0, 0)), half=(38, 44), seed=25, marks=None):
    """A long worn apron in front."""
    rows = refine(np.array(rows, float), 16)
    h = np.interp(rows[:, 0], [rows[0, 0], rows[-1, 0]], half)
    A = shell(rows, "FFFFFF", -h, h, 26, lambda a, t: .045 * t ** 1.3 * np.sin(9 * a + 1.1 * np.sin(2 * a))).G
    A[..., 1] += .035 * noise(26, 3, seed, False) * np.linspace(1, 0, 16)[:, None] ** 2
    C = wash(low, colour, light, seed, 9, .5)(A)
    f.add("Clothing", grid(A, C), crease=85)
    f.add("Clothing", grid(A[:, ::-1] * [.985, 1, .985], low), crease=85)
    f.add("Clothing", fray(A[0], C[0], "221B17", 16, (.03, .08), .030, seed, centre=(0, 0, 0), closed=False), crease=85)
    f.add("Clothing", brush(dyed(A, C), marks or [(.0, .6, .16, .05, 1), (.05, .5, .55, .065, -1), (.0, .75, .86, .045, 0)], mix(low, BLACK, .5), seed + 1, closed=False), crease=85)
    return A


def hood(f, low, base, light, inside, marks, seed=1, line=(-52, -46, -30, 14, 44), lift=(.030, .022, .020, .030), deep=.008):
    """A deep head cloth over everything. line: its lower edge in degrees, from the neck round to the brow. Returns the grid, edge first."""
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 44, endpoint=False)
    c = np.cos(np.radians(az))
    e, out = np.interp(c, [-1, -.5, .1, .55, 1], line), np.interp(c, [-1, 0, .6, 1], lift)
    H = np.array([f.around(both, (0, 1.352, -.012), np.c_[az, e + (87 - e) * t], deep + out * (1 - .5 * t) + .010 * np.sin(np.pi * t)) for t in np.linspace(0, 1, 11)])
    H = dyed(H, wash(low, base, light, seed, 7, .45, .25)(H))
    f.add("Head", grid(np.asarray(H), H.colours, closed=True), crease=85)
    f.add("Head", grid((np.asarray(H) * [.965, 1, .965] + [0, -.004, 0])[:, ::-1], inside, closed=True), crease=85)
    f.add("Head", tube(np.asarray(H[0]), .007, mix(low, BLACK, .3), 6, closed=True), crease=85)
    f.add("Head", brush(H, marks, mix(low, BLACK, .5), seed + 1), crease=85)
    return np.asarray(H)


def cowl(f, colour, low, light, seed=1, w=.150, y=1.120, high=1.215, marks=((.0, .9, .12, .035, 2), (.0, .8, .42, .050, -2), (.0, .9, .86, .035, 2))):
    """A soft cloth laid round the neck, flat on the shoulders."""
    rows = refine([(y - .012, w + .052, w + .034, w + .018, 0, 0), (y + .030, w + .026, w + .012, w - .004, 0, 0), (high - .025, w - .026, w - .030, w - .042, 0, .002), (high, w - .024, w - .026, w - .040, 0, .002)], 9)
    G = shell(rows, "FFFFFF", columns=44, fold=lambda a, t: .022 * np.sin(5 * a + 7 * t + seed) * t + .012 * np.sin(9 * a - 5 * t)).G
    G[..., 1] += .012 * noise(44, 4, seed) * np.linspace(1, 0, 9)[:, None] ** 3 + .012 * np.sin(np.linspace(0, 2 * np.pi, 44, endpoint=False) * 2 + seed) * np.linspace(1, .2, 9)[:, None] - .016 * np.cos(np.linspace(0, 2 * np.pi, 44, endpoint=False)) * np.linspace(1, .5, 9)[:, None]
    G = drape(f, G, .020)
    for _ in range(2):
        G = (np.roll(G, 1, 1) + np.roll(G, -1, 1) + 2 * G) / 4
    C = wash(low, colour, light, seed, 5, .5, .3)(G)
    f.add("Clothing", grid(G, C, closed=True), crease=85)
    f.add("Clothing", grid((G * [.95, 1, .95])[:, ::-1], low, closed=True), crease=85)
    f.add("Clothing", brush(dyed(G, C), marks, mix(low, BLACK, .5), seed + 1), crease=85)
    f.add("Clothing", tube(G[0], .0055, mix(low, colour, .35), 6, closed=True), crease=85)
    return G


def headband(f, colour, low, line, wide=15, lift=.021, seed=1):
    """A strip of cloth round the hair. line: the height of its lower edge in degrees, behind and in front."""
    az = np.linspace(0, 360, 40, endpoint=False)
    e = np.interp(np.cos(np.radians(az)), [-1, 1], line)
    both = np.concatenate([f.head, f.hair])
    G = np.array([f.around(both, (0, 1.345, -.01), np.c_[az, e + wide * t], lift + .006 * np.sin(np.pi * t) + .003 * np.sin(np.radians(az) * 3 + 6 * t)) for t in np.linspace(0, 1, 5)])
    f.add("Head", grid(G, mix(low, colour, np.clip(.72 + .4 * np.sin(np.radians(az) * 3 + 6 * np.linspace(0, 1, 5)[:, None] + seed), 0, 1)), closed=True), crease=85)


def lock(f, angles, down, width, colour, low, lift=.016, n=18, torn=4, seed=1):
    """One lock of hair as a brush stroke, pointed at both ends. angles: (azimuth, elevation) on the head from the parting on; down: points after it leaves the head."""
    both = np.concatenate([f.head, f.hair])
    A = f.around(both, (0, 1.345, -.01), curve([(a, e, 0) for a, e in angles], 9)[:, :2], lift)
    N = unit(A - V3(0, 1.345, -.01))
    P = np.vstack([A, down]) if len(down) else A
    M = np.vstack([N, np.repeat(unit(N[-1:] * [1, .1, 1] + [0, 0, .2]), len(down), 0)]) if len(down) else N
    P, M = curve(P, n), unit(curve(M, n))
    t = np.linspace(0, 1, n)
    C = mix(mix(low, colour, .75 + .25 * np.sin(np.pi * t)), low, .55 * smooth(.5, 1, t))
    f.add("Head", strand(P, M, width * np.interp(t, [0, .15, .6, 1], [.30, .85, 1, .06]), .016 * np.interp(t, [0, .3, 1], [.7, 1, .4]), C, 8), crease=85)


def outside(G, p, clear):
    """The distance from the middle at which a point clears the garment G."""
    a = np.arctan2(G[:, :, 0], G[:, :, 2])
    i = np.abs(np.angle(np.exp(1j * (a[len(a) // 2] - np.arctan2(p[0], p[2]))))).argmin()
    y, q = G[:, i, 1], np.linalg.norm(G[:, i] * [1, 0, 1], axis=-1)
    return np.interp(p[1], y, q) + clear if y[0] < p[1] < y[-1] else 0


def long_hair(f, colour, low, light, over, front=46, ends=((46, 1.05), (72, 1.06), (100, 1.155), (128, 1.08), (180, 1.02)), seed=1, w=.128):
    """Loose hair as one soft mass that lies on the shoulders and ends in brush points. over: the garments under it. ends: how far down it hangs, by azimuth."""
    both = np.concatenate([f.head, f.hair])
    c, n = 56, 14
    az = np.linspace(front, 360 - front, c)
    side = np.minimum(az, 360 - az)
    low_y = np.interp(side, *zip(*ends)) + .020 * noise(c, 9, seed, False)
    head = np.array([f.around(both, (0, 1.345, -.01), np.c_[az, np.full(c, e)], k + (.030 * np.exp(-((side - 92) / 26) ** 2) if e < 20 else 0)) for e, k in ((58, .004), (44, .012), (28, .018), (12, .024), (-4, .026))])
    G = np.zeros((n, c, 3))
    G[:5] = head
    for j in range(c):
        for i in range(5, n):
            t = (i - 4) / (n - 5)
            p = head[-1, j] * [1, 0, 1]
            d = unit(p)
            y = head[-1, j, 1] * (1 - t) + low_y[j] * t
            q = np.linalg.norm(p) * (1 - .10 * np.sin(np.pi * min(1, t * 1.6)))
            G[i, j] = d * max([q] + [outside(np.asarray(g), d + [0, y, 0], .030) for g in over]) + [0, y, 0]
    for _ in range(3):
        G[5:-1] = (G[4:-2] + G[6:] + 2 * G[5:-1]) / 4
        G[5:, 1:-1] = (G[5:, :-2] + G[5:, 2:] + 2 * G[5:, 1:-1]) / 4
    t = np.linspace(0, 1, n)[:, None]
    u = np.linspace(0, 1, c)
    wave = np.sin(2 * np.pi * 9 * u + .8 * np.sin(5 * t + seed) + seed)
    fine = np.sin(2 * np.pi * 19 * u + 1.5 * t + seed)
    G = G + unit(G * [1, 0, 1]) * ((.011 * wave + .003 * fine) * smooth(.05, .5, t))[..., None]
    C = mix(mix(low, colour, np.clip(.72 + .30 * wave + .10 * fine, 0, 1)), light, .5 * np.clip(wave, 0, 1) * np.sin(np.pi * np.clip(t * 1.3, 0, 1)))
    C = mix(C, low, .55 * smooth(.6, 1, t))
    f.add("Head", grid(G[::-1], C[::-1]), crease=85)
    f.add("Head", grid((G * [.96, 1, .96])[::-1, ::-1], low), crease=85)
    f.add("Head", tube(G[:, 0], np.interp(t[:, 0], [0, .2, 1], [.004, .010, .008]), C[:, 0], 6), crease=85)
    f.add("Head", tube(G[:, -1], np.interp(t[:, 0], [0, .2, 1], [.004, .010, .008]), C[:, -1], 6), crease=85)
    f.add("Head", fray(G[-1], C[-1].mean(0), low, 24, (.03, .085), .040, seed, centre=(0, 1.0, 0), flare=.10, closed=False, hair=True), crease=85)
    f.add("Head", brush(dyed(G[::-1], C[::-1]), [(.15, .9, v, .030, .4) for v in (.10, .34, .62, .88)], mix(low, BLACK, .3), seed, closed=False), crease=85)
