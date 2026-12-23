"""Shapes for real, used things. Reader's space: +x right, +y up, +z to the player, one unit is about a grown person's leg."""
import numpy as np
from fieldform import Form
from kit import *
from ink import BLACK, SOOT, SMOKE, BONE, BONE_LOW, BONE_HIGH, WINE, WINE_LOW, BRONZE, BRONZE_LOW, LEATHER, LEATHER_LOW, IRON, IRON_LOW, STEEL, dyed, brush, noise
import sculpt_bank as sb

INK = "17171D"
TWINE, LINEN, LINEN_LOW, PAPER, PAPER_LOW = "A08B62", "C9B791", "857352", "DCCBA2", "9A8056"
WOOD, WOOD_LOW, WOOD_HIGH = "6B533F", "2B1D14", "937A5C"
FLAME, FLAME_HIGH, LIGHT = "FF8C32", "FFC45A", "F2B92E"


def waves(V, seed=1, scale=9., n=5):
    """Soft three-dimensional noise from -1 to 1."""
    r = np.random.default_rng(seed)
    return sum(np.sin(V @ (r.normal(size=3) * scale * (1 + .4 * k)) + r.uniform(0, 7)) for k in range(n)) / n * 1.4


def worn(s, low=INK, seed=1, amount=.30, foot=.35, reach=.35, scale=9.):
    """A calm painted plane: a little uneven, and darker towards its foot."""
    y = s.V[:, 1]
    lo = y.min()
    k = amount * np.clip(waves(s.V, seed, scale), 0, 1) + foot * smooth(lo + reach * max(np.ptp(y), 1e-3), lo, y)
    return Shape(s.V, s.T, mix(s.C, low, np.clip(k, 0, .85)))


class Thing:
    """Collects shapes and turns them into one field record. A moving part is built round its own pivot."""

    def __init__(self):
        self.parts = []

    def add(self, *shapes, crease=50, glow=0., sheer=0.):
        """sheer: thin cloth that daylight shines through keeps this share of its own colour in the shade."""
        for s in shapes:
            self.parts.append((s, crease, glow, sheer))
        return shapes[-1]

    def form(self, pivot=(0, 0, 0), ground=None):
        """ground: the colour it lies on. The first part, its spot, gets no contour and runs out into that colour."""
        P, N, S, C, K, T, base = [], [], [], [], [], [], 0
        for i, (s, crease, glow, sheer) in enumerate(self.parts):
            at, nrm, tri = facets(s, crease)
            pos = s.V[at]
            _, weld = np.unique(np.round(pos * 5000).astype(int), axis=0, return_inverse=True)
            weld, join_ = weld.ravel(), np.zeros((weld.max() + 1, 3))
            f = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]])
            for k in range(3):
                np.add.at(join_, weld[tri[:, k]], unit(f))
            P.append(pos); N.append(nrm); S.append(unit(join_)[weld])
            here, keep = s.C[at], np.full(len(at), float(sheer))
            if ground is not None and i == 0:
                keep = smooth(.040, .004, pos[:, 1])
                here = here * (1 - keep[:, None]) + lin(ground) * keep[:, None]
            C.append(np.c_[np.round(sb.linear_to_srgb(here)), np.full(len(at), round(glow * 245))])
            K.append(np.c_[np.full(len(at), glow), np.full(len(at), 0. if ground is not None and i == 0 else 1.), keep])
            T.append(tri + base); base += len(at)
        flip = np.array([1, 1, -1.])
        f = Form(np.vstack(P) * flip, np.vstack(N) * flip, np.vstack(S) * flip, np.clip(np.vstack(C), 0, 255), np.vstack(T)[:, ::-1], np.asarray(pivot, float) * flip)
        f.K = np.vstack(K)
        return f


# ---------------------------------------------------------------- sheets of cloth, paper and leather
class Sheet:
    """A thin sheet from a (rows, columns, 3) grid, rows from the top down, columns from left to right as the player sees them."""

    def __init__(self, G, colour, thick=.018, back=None):
        self.G = G = np.asarray(G, float)
        r, c = G.shape[:2]
        N = unit(np.cross(np.gradient(G, axis=1), -np.gradient(G, axis=0)))
        self.N, self.thick = N, thick
        C = lin(colour) if isinstance(colour, str) else np.asarray(colour, float)
        self.C = np.broadcast_to(C, G.shape).copy()
        B = self.C * .72 if back is None else np.broadcast_to(lin(back), G.shape)
        f, b = G + N * thick / 2, G - N * thick / 2
        front, rear = grid(f[::-1], self.C[::-1]), grid(b, B)
        ring = lambda A: np.concatenate([A[0, :-1], A[:-1, -1], A[-1, :0:-1], A[:0:-1, 0]])
        edge = grid(np.stack([ring(b), ring(f)]), np.stack([ring(self.C)] * 2) * .8, closed=True)
        self.shape = front + rear + edge
        e = front.V[front.T[0]]
        if np.cross(e[1] - e[0], e[2] - e[0]) @ N[-1, 0] < 0:
            front.T = front.T[:, ::-1]; rear.T = rear.T[:, ::-1]; self.shape = front + rear + edge
        k = edge.T[len(edge.T) // 4]
        q = edge.V[k]
        if np.cross(q[1] - q[0], q[2] - q[0]) @ (q.mean(0) - G.mean((0, 1))) < 0:
            edge.T = edge.T[:, ::-1]; self.shape = front + rear + edge

    def at(self, u, v):
        r, c = self.G.shape[:2]
        u, v = np.clip(np.asarray(u, float), 0, 1) * (r - 1.001), np.clip(np.asarray(v, float), 0, 1) * (c - 1.001)
        i, j = u.astype(int), v.astype(int)
        a, b = (u - i)[..., None], (v - j)[..., None]
        m = lambda X: (X[i, j] * (1 - b) + X[i, j + 1] * b) * (1 - a) + (X[i + 1, j] * (1 - b) + X[i + 1, j + 1] * b) * a
        N = unit(m(self.N))
        return m(self.G) + N * self.thick / 2, N

    def ink(self, points, width, colour=INK, seed=1, dry=.45, n=None):
        """A brush stroke through (u, v) points: u down, v to the right."""
        p = curve(np.asarray(points, float), n or max(6, 5 * len(points)))
        P, N = self.at(p[:, 0], p[:, 1])
        return stroke(P, N, width, colour, seed, dry)


def stroke(P, N, width, colour=INK, seed=1, dry=.45, lift=.004):
    """A heavy brush stroke on a surface: full at the start, split into a few hairs at the end. dry 0 keeps it whole."""
    r = np.random.default_rng(seed)
    n, S = len(P), unit(np.cross(unit(np.gradient(P, axis=0)), N))
    width = width * .72
    m = max(2, int(round(width / .014))) if dry else 1
    at, out = np.linspace(0, 1, n), []
    ends = lambda t: (np.stack([np.interp(t, at, P[:, k]) for k in range(3)], -1), unit(np.stack([np.interp(t, at, N[:, k]) for k in range(3)], -1)), unit(np.stack([np.interp(t, at, S[:, k]) for k in range(3)], -1)))
    for k in range(m):
        q = (k + .5) / m - .5
        t = np.linspace(r.uniform(0, .10) * dry * 2 * abs(q), 1 - dry * r.uniform(0, 1), n)
        p, nn, s = ends(t)
        half = width / m * .60 * np.interp(np.linspace(0, 1, n), [0, .1, .65, 1], [.55, 1, .85, .12 if dry else .6])[:, None]
        mid = p + s * q * width + nn * lift * (1 + .2 * k)
        g = grid(np.stack([mid - s * half, mid + s * half], 1), colour)
        f = np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])
        out.append(g if f @ nn[0] > 0 else Shape(g.V, g.T[:, ::-1], g.C))
    return join(*out)


def figures(text, sheet, u, v, height, width, colour=INK, seed=1, thick=.24):
    """Numbers written with a brush on a sheet. u, v: the upper left corner; height and width of one sign as shares of the sheet."""
    out, x = [], 0.
    for key in ([text] if text in STROKES else text):
        for k, line in enumerate(STROKES[key]):
            q = np.array([(u + (1 - b / 1.6) * height, v + (x + a) * width) for a, b in line])
            for i in range(len(q) - 1):                # one stroke for each straight, so that the corners stay clean
                way = (q[i + 1] - q[i]) * .06
                p = (q[i] - way) + (q[i + 1] - q[i] + 2 * way) * np.linspace(0, 1, 6)[:, None]
                P, N = sheet.at(*p.T)
                out.append(stroke(P, N, thick * height * np.linalg.norm(sheet.G[-1, 0] - sheet.G[0, 0]), colour, seed + k + i, .12))
        x += 1.35
    return join(*out)


def cloth_grid(w, h, rows=9, cols=9, wave=.05, folds=1.5, seed=1, torn=.0, slant=0., curl=.0):
    """A hanging piece of cloth, its upper left corner in the origin, with a torn lower edge."""
    u, v = np.meshgrid(np.linspace(0, 1, rows), np.linspace(0, 1, cols), indexing="ij")
    rag = 1 + torn * noise(cols, 3, seed, False)
    x, y = v * w, -u * h * rag - slant * v * w
    z = wave * np.sin(2 * np.pi * folds * v + 1.4 * u + seed) * (.35 + .65 * u) + curl * v ** 2
    return np.stack([x, y, z], -1)


# ---------------------------------------------------------------- wood, stone, string, tags
def along(path, r, angle, a, b, width, colour=INK, seed=1, dry=.45, n=None):
    """A brush stroke along a round thing. angle: 0 faces the player, positive runs over the top or the right side. r: one, or one for each point."""
    p = np.asarray(path, float)
    T, t = unit(np.gradient(p, axis=0)), np.linspace(0, 1, len(p))
    q = np.linspace(a, b, n or max(5, int(abs(b - a) * len(p)) + 2))
    get = lambda A: np.stack([np.interp(q, t, A[:, k]) for k in range(3)], -1)
    P, T, R = get(p), unit(get(T)), np.interp(q, np.linspace(0, 1, np.size(r)), np.atleast_1d(r))
    v = V3(-.10, .42, .90)
    V = unit(v - T * (T @ v)[:, None])
    W = np.cross(T, V)
    W = W * np.where((W @ V3(.5, 1, 0)) < 0, -1, 1)[:, None]
    N = V * np.cos(np.radians(angle)) + W * np.sin(np.radians(angle))
    return stroke(P + N * R[:, None], N, width, colour, seed, dry)


def pole(path, r, colour=WOOD, low=WOOD_LOW, high=WOOD_HIGH, seed=1, sides=11, marks=((-25, .05, .75, .040), (35, .95, .35, .034)), n=None, rough=.10, cut=True, tip=None):
    """A length of old wood with a grain of ink. marks: angle, start, end, width, as in `along`. tip: a colour for its end."""
    p = curve(np.asarray(path, float), n or max(7, 4 * len(path)))
    t = np.linspace(0, 1, len(p))
    rad = .86 * np.interp(t, np.linspace(0, 1, np.size(r)), np.atleast_1d(r)) * (1 + rough * noise(len(p), 2, seed, False))
    G = tube(p, rad, "FFFFFF", sides, caps=False).V.reshape(len(p), sides, 3)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    G = G + unit(G - p[:, None]) * (rough * .5 * rad[:, None] * np.sin(3 * a + seed))[..., None]
    C = mix(colour, high, np.clip(.5 * np.sin(2 * a + seed) * np.ones((len(p), 1)), 0, 1))
    C = mix(C, low, np.clip(.35 * np.clip(np.sin(3 * a + 1.7 * seed), 0, 1) + .5 * smooth(.25, 0, t)[:, None], 0, 1))
    if tip is not None:
        C = mix(C, tip, smooth(.72, .95, t)[:, None] * np.ones((1, sides)))
    out = [grid(G, C, closed=True)]
    if cut:
        out += [fan(G[-1], tip or high), fan(G[0][::-1], low)]
    out += [along(p, rad * 1.02, g, x, y, w, mix(low, INK, .6), seed + k) for k, (g, x, y, w) in enumerate(marks)]
    return join(*out)


def twine(path, r=.012, colour=TWINE, n=None, sides=6, closed=False):
    p = curve(np.asarray(path, float), n or max(6, 4 * len(path)))
    return tube(p, .8 * np.asarray(r, float), colour, sides, closed=closed)


def stone(at, radii, colour, low=INK, high=None, seed=1, bump=.10, R=None, rows=10, sides=15, flat=.0):
    """A field stone, broad planes rather than a ball. flat: how much the top and the foot are levelled."""
    s = blob((0, 0, 0), (1, 1, 1), colour, rows, sides, bump=bump, seed=seed)
    V = np.sign(s.V) * np.abs(s.V) ** .82
    V[:, 1] = np.clip(V[:, 1], -(1 - flat), 1 - flat)
    s = Shape(V * np.asarray(radii, float), s.T, s.C)
    C = mix(s.C, high if high is not None else colour, smooth(.1, .9, V[:, 1]))
    C = mix(C, low, np.clip(.45 * smooth(.2, -.9, V[:, 1]) + .30 * np.clip(waves(V, seed + 3, 2.2), 0, 1), 0, .9))
    return Shape(s.V, s.T, C).move(R, at)


def ground(rx=.50, rz=.27, colour="6E5A42", edge=INK, high=None, seed=1, height=.075, sides=32, rough=.10, at=(0, 0, 0)):
    """The spot where the thing lies: a low piece of the ground that ends like a wet brush blot."""
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    rim = 1 + rough * noise(sides, 2, seed) + .22 * rough * noise(sides, 7, seed + 1)
    rings = [(1.10, -.012), (1.04, .010), (.95, .28), (.80, .64), (.52, .97), (.2, 1.02)]
    G = np.array([np.stack([rx * k * rim ** k * np.sin(a), np.full(sides, h if h < .02 else h * height), rz * k * rim ** k * np.cos(a)], -1) for k, h in rings])
    G[2:, :, 1] += .16 * height * waves(G[2:].reshape(-1, 3), seed, 11).reshape(4, sides)
    shade = np.array([1, .92, .55, .18, 0, 0])[:, None] + .28 * waves(G.reshape(-1, 3) * [1, 0, 1], seed + 5, 10).reshape(6, sides) * np.array([0, .2, 1, 1, .8, .5])[:, None]
    C = mix(colour, edge, np.clip(shade, 0, 1))
    if high is not None:
        C = mix(C, high, np.clip(-1.4 * shade + .1, 0, .8))
    s = grid(G, C, closed=True) + fan(G[-1], C[-1].mean(0))
    return s.move(None, at)


def blades(spots, colour, low=INK, length=(.10, .20), width=.022, seed=1, spread=.5, count=4):
    """Tufts of grass or straw: soft bent tongues, each a flat blade with a dark root."""
    r = np.random.default_rng(seed)
    out = []
    for p in spots:
        for _ in range(count):
            L, a = r.uniform(*length), r.uniform(0, 2 * np.pi)
            lean = V3(np.cos(a), 0, .5 * np.sin(a)) * spread * L * r.uniform(.4, 1.2)
            t = np.linspace(0, 1, 5)[:, None]
            P = np.asarray(p, float) + [0, 1, 0] * t * L * (1 - .25 * t) + lean * t ** 1.8
            w = width * np.interp(t[:, 0], [0, .35, 1], [.8, 1, .05])
            out.append(ribbon(P, (0, .2, 1), w, mix(low, colour, smooth(0, .55, t[:, 0])), .010))
    return join(*out)


def tag(w=.22, h=.32, colour=BONE, low=BONE_LOW, thick=.030, seed=1, hole=True, corner=.28):
    """A flat tag that hangs from the origin: chamfered shoulders, a worn lower edge and an eyelet. Returns the sheet and the shape."""
    rows, cols = 9, 7
    u, v = np.meshgrid(np.linspace(0, 1, rows), np.linspace(-1, 1, cols), indexing="ij")
    wide = np.interp(u, [0, corner, 1], [.42, 1, .94])
    G = np.stack([v * w / 2 * wide, -.03 - u * h - .012 * np.sin(4 * v + seed) * u, .012 * np.cos(2.2 * v) * np.ones_like(u)], -1)
    C = mix(colour, low, np.clip(.30 * waves(G.reshape(-1, 3), seed, 14).reshape(rows, cols) + .55 * smooth(.7, 1, u) + .4 * smooth(.75, 1, np.abs(v)), 0, .8))
    s = Sheet(G, C, thick)
    parts = [s.shape]
    if hole:
        P, N = s.at(.10, .5)
        parts.append(tube([P + .012 * np.array([np.cos(a), np.sin(a), 0]) * 1.9 + N * .004 for a in np.linspace(0, 2 * np.pi, 9)[:-1]], .008, INK, 5, closed=True))
        parts.append(fan([P + .017 * np.array([np.cos(a), np.sin(a), 0]) + N * .004 for a in np.linspace(0, 2 * np.pi, 9)[:-1]], INK))
    return s, join(*parts)


def turned(profile, colour, sides=18, at=(0, 0, 0), squash=1., low=None, seed=1, amount=.3, foot=.5, R=None):
    """Something thrown or turned on a lathe, unevenly worn. squash: its depth against its width."""
    s = lathe(profile, colour, sides)
    s = Shape(s.V * [1, 1, squash], s.T, s.C)
    return (worn(s, low, seed, amount, foot) if low else s).move(R, at)


def ring(at, r, w, colour, normal=(0, 0, 1), n=16, squash=1., sides=7):
    """A closed ring; normal is the way it faces."""
    k = unit(normal)
    u = unit(np.cross(k, V3(0, 1, 0) if abs(k[1]) < .9 else V3(1, 0, 0)))
    v = np.cross(k, u)
    return tube([np.asarray(at, float) + r * (np.cos(a) * u + squash * np.sin(a) * v) for a in np.linspace(0, 2 * np.pi, n, endpoint=False)], w, colour, sides, closed=True)


def disc(at, r, colour, normal=(0, 0, 1), h=.02, n=16, squash=1.):
    """A flat round piece with a soft edge."""
    k = unit(normal)
    u = unit(np.cross(V3(0, 1, 0) if abs(k[1]) < .9 else V3(0, 0, -1), k))
    v = np.cross(k, u)
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    R = [np.asarray(at, float) + q * r * (np.cos(a)[:, None] * u + squash * np.sin(a)[:, None] * v) + k * y for q, y in ((.94, -h / 2), (1, 0), (.94, h / 2))]
    return grid(np.array(R), colour, closed=True) + fan(R[-1], colour) + fan(R[0][::-1], colour)


def knot(at, colour, low, tails=((-.07, -.16), (.06, -.13)), w=.045, size=.030, seed=1):
    """A knot in a ribbon with two soft tails. tails: where each one ends."""
    at, size, w = np.asarray(at, float), size * .78, w * .85
    out = [stone(at, (size * 1.25, size, size), colour, low, seed=seed, rows=6, sides=9)]
    for k, (x, y) in enumerate(tails):
        t = np.linspace(0, 1, 7)
        P = curve([V3(0, 0, .005), V3(x * .7 + .02 * (-1) ** k, y * .45, .018), V3(x, y, .008)], 7)
        half = w / 2 * np.interp(t, [0, .3, 1], [.5, 1, .95])
        G = np.stack([P - np.outer(half, [1, .15, 0]), P, P + np.outer(half, [1, .15, 0])], 1)
        G[-1, 1, 1] += .022
        G[..., 2] += .012 * np.sin(5 * t + k)[:, None] * [-1, .3, 1]
        out.append(Sheet(G, mix(colour, low, np.clip(.6 * smooth(.3, 0, t) + .3 * smooth(.7, 1, t), 0, 1))[:, None] * np.ones((1, 3, 1)), .014).shape.move(None, at))
    return join(*out)


def leaf(foot, tip, w, colour, low, bend=.05, face=(0, .3, 1), seed=1):
    """A leaf with a dark midrib."""
    foot, tip = np.asarray(foot, float), np.asarray(tip, float)
    n = unit(face)
    P = curve([foot, (foot + tip) / 2 + n * bend, tip], 8)
    S = unit(np.cross(n, tip - foot))
    t = np.linspace(0, 1, 8)
    half = w / 2 * np.interp(t, [0, .15, .45, .8, 1], [.12, .6, 1, .6, .04])
    G = np.stack([P - S * half[:, None], P - n * .15 * half[:, None], P + S * half[:, None]], 1)
    C = mix(colour, low, np.clip(.7 * smooth(.35, 0, t) + .15 * np.sin(5 * t + seed), 0, 1))[:, None] * np.ones((1, 3, 1))
    s = Sheet(G, C, .012)
    return join(s.shape, stroke(P[:7] + n * .006 - n * (.15 * half[:7])[:, None], np.tile(n, (7, 1)), .016, low, seed, .0, .003))


def loop(at, r, colour=TWINE, w=.011, n=12, tilt=0):
    """A closed eye of string in the picture plane."""
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    P = np.stack([r * np.sin(a), r * np.cos(a), 0 * a], -1) @ euler(0, tilt, 0).T + np.asarray(at, float)
    return tube(P, w, colour, 6, closed=True)


def flame(h=.4, r=.11, seed=1, lean=.05, core=True):
    """One living flame, a soft tongue; its foot in the origin."""
    t = np.linspace(0, 1, 9)
    path = np.stack([lean * np.sin(3.0 * t + seed) * t, t * h, .3 * lean * np.cos(4 * t + seed) * t], -1)
    s = tube(path, r * np.interp(t, [0, .12, .32, .6, .85, 1], [.45, .85, 1, .62, .24, .02]), mix(FLAME_HIGH, "D9531E", smooth(.15, .95, t)), 9)
    out = [(s, .75)]
    if core:
        c = tube(path[:7] * [1, .74, 1] + [0, .02, r * .62], r * .52 * np.interp(t[:7], [0, .2, .5, .75], [.4, 1, .6, .05]), "FFE9A8", 8)
        out.append((c, 1.))
    return out


def steam(h=.42, w=.055, colour="E4E2DA", low="A9ABAD", seed=1, swing=.07):
    """A curl of steam as one brush line that thins out."""
    t = np.linspace(0, 1, 16)
    P = np.stack([swing * np.sin(6.5 * t + seed) * (.35 + t), t * h, .02 * np.sin(5 * t)], -1)
    return tube(P, w / 2 * np.interp(t, [0, .15, .45, .8, 1], [.35, 1, .85, .45, .04]), mix(low, colour, smooth(0, .4, t)), 8, flat=1.)
