#!/usr/bin/env python3
"""Rebuild the Varr and Moss hero banks with a twisted rope, from the base commit of lore_redesign_check.py.

    python3 client-unity/UnityProject/Tools/lore/heroes.py

Varr's cloth, highlights and trim are then repainted (colour bytes only).

Hero vertex counts are fixed, so the rope is built from vertices the figure already has: the old sash (Varr),
plus vertices freed by collapsing over-dense nearby strips whose shape and colour do not need them. Skin weights
stay with their vertex; only position, normal, colour, dye flags and body triangles change. Deterministic.
"""
import hashlib, json, sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb                  # noqa: E402
from lore_redesign_check import BASE      # noqa: E402

WARDROBE = sb.UNITY / "Assets/Resources/Wardrobe"
ROPE, INK, TIP = "B18B4C", "1C1109", "E3C98F"
INK_LINE = "3A2A14"     # the brush stroke between two strands
REACH = .115            # the check allows .12 of movement
FOLLOW = .70            # largest difference of skin weights between a vertex and the surface it now lies on


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


class Figure:
    def __init__(self, name):
        self.name = name
        self.bank = sb.parse(sb.base_bytes(BASE, sb.SCULPT / f"{name}.bytes"))
        p = self.p = self.bank.body()
        self.P, self.N = sb.posed(self.bank)
        w = p.skin["w"] / p.skin["w"].sum(1, keepdims=True)
        bind = p.bind.reshape(-1, 4, 4).transpose(0, 2, 1)
        self.S = np.einsum("nk,nkij->nij", w, (sb.joints(self.bank) @ bind)[p.skin["b"]])
        self.inv = np.linalg.inv(self.S)
        self.W = np.zeros((len(p.pos), len(self.bank.info["names"])))
        for k in range(4):
            np.add.at(self.W, (np.arange(len(p.pos)), p.skin["b"][:, k]), w[:, k])
        _, weld = np.unique(np.round(p.pos, 4), axis=0, return_inverse=True)
        self.weld = weld.ravel()
        parent = list(range(self.weld.max() + 1))

        def root(x):
            while parent[x] != x:
                parent[x] = parent[parent[x]]
                x = parent[x]
            return x

        for t in self.weld[p.tri]:
            for v in t[1:]:
                parent[root(v)] = root(t[0])
        self.part = np.array([root(x) for x in self.weld])   # connected component of each vertex
        self.patches = []       # (positions, normals, colours as (hex, shade), triangles, surface vertices)

    def of(self, *components):
        return np.where(np.isin(self.part, components))[0]

    def add(self, pos, nrm, hexes, shade, tri, surface):
        self.patches.append((np.asarray(pos, float), unit(np.asarray(nrm, float)), list(hexes), list(shade),
                             np.asarray(tri, int), surface))


def grid(rows, cols):
    out = []
    for r in range(rows - 1):
        for c in range(cols - 1):
            a, b = r * cols + c, (r + 1) * cols + c
            out += [[a, b, b + 1], [a, b + 1, a + 1]]
    return out


class Path3:
    """A polyline by arc length. side is across the rope, up is towards the viewer."""
    def __init__(self, points):
        self.p = np.asarray(points, float)
        self.s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(self.p, axis=0), axis=1))])
        self.L = self.s[-1]

    def at(self, s):
        c = np.array([np.interp(s, self.s, self.p[:, k]) for k in range(3)])
        a, b = max(s - .02, 0), min(s + .02, self.L)
        t = unit(np.array([np.interp(b, self.s, self.p[:, k]) - np.interp(a, self.s, self.p[:, k]) for k in range(3)]))
        up = unit(np.array([0, 0, 1.]) - t * t[2])
        side = unit(np.cross(up, t))
        if side @ [1, .7, 0] < 0:
            side = -side
        return c, t, side, up


def rope(fig, path, radius, pitch, angles, surface, flat=.75, twist=.7, taper=None):
    """A twisted rope: slanting rings of vertices; each strand is dark groove, lit crest, body."""
    phi = np.radians(angles)
    phase = [(0.0, .80, .28), (.30, 1.07, 1.45), (.70, 1.0, .92)]   # place in the strand, radius, light
    k = twist * radius
    lines = []
    for i in range(-int(np.ceil(k / pitch)), int(np.ceil((path.L + k) / pitch)) + 1):
        lines += [((i + f) * pitch, fat, light) for f, fat, light in phase]
    lines = [l for l in lines if l[0] > -k - pitch * .3 and l[0] < path.L + k + pitch * .3]
    pos, nrm, shade = [], [], []
    for s0, fat, light in lines:
        for f in phi:
            s = float(np.clip(s0 + k * np.sin(f), 0, path.L))
            c, t, side, up = path.at(s)
            r = radius * fat * (taper(s) if taper else 1)
            pos.append(c + r * (side * np.sin(f) + up * np.cos(f) * flat))
            nrm.append(side * np.sin(f) * flat + up * np.cos(f))
            shade.append(light * (.62 if abs(f) > 1.5 else 1))
    fig.add(pos, nrm, [ROPE] * len(pos), shade, grid(len(lines), len(phi)), surface)


def tongue(fig, start, middle, tip, width, surface, light=1.0):
    """One point of a frayed end, with a pale tip."""
    start, middle, tip = (np.asarray(v, float) for v in (start, middle, tip))
    across = unit(np.cross([0, 0, 1.], tip - start))
    pos = [start - across * width, start + across * width, middle - across * width * .8,
           middle + across * width * .8, tip]
    shade = [.6 * light, .75 * light, light, 1.2 * light, 1.0]
    hexes = [ROPE] * 4 + [TIP]
    fig.add(pos, [[0, 0, 1]] * 5, hexes, shade, [[0, 2, 3], [0, 3, 1], [2, 4, 3]], surface)


def band(fig, path, s0, s1, radius, angles, colour, shade, surface, lift=1.14, flat=.75):
    """A wrap of thread around the rope."""
    pos, nrm = [], []
    for s in (s0, s1):
        c, t, side, up = path.at(s)
        for f in np.radians(angles):
            pos.append(c + radius * lift * (side * np.sin(f) + up * np.cos(f) * flat))
            nrm.append(side * np.sin(f) * flat + up * np.cos(f))
    fig.add(pos, nrm, [colour] * len(pos), [shade] * len(pos), grid(2, len(angles)), surface)


def stroke(fig, path, s, radius, direction, half, width, surface, flat=.75):
    """One tally stroke lying over the rope, drawn in the screen direction given in degrees."""
    d = np.array([np.cos(np.radians(direction)), np.sin(np.radians(direction)), 0])
    across = np.array([-d[1], d[0], 0])
    pos, nrm = [], []
    for edge in (-1, 1):
        for v in np.linspace(-1, 1, 7):
            o = v * half * d + edge * width / 2 * (1 - .45 * v * v) * across
            _, t0, side0, _ = path.at(s)
            c, t, side, up = path.at(float(np.clip(s + o @ t0, 0, path.L)))
            f = np.arcsin(np.clip(o @ side0 / (radius * 1.1), -.97, .97))
            pos.append(c + radius * 1.16 * (side * np.sin(f) + up * np.cos(f) * flat) + up * .004)
            nrm.append(side * np.sin(f) * flat + up * np.cos(f))
    fig.add(pos, nrm, [INK] * len(pos), [1.0] * len(pos), grid(2, 7), surface)


def point_triangle(p, a, b, c):
    """Distance from p to triangle abc."""
    ab, ac, ap = b - a, c - a, p - a
    n = np.cross(ab, ac)
    nn = n @ n
    if nn > 1e-18:
        u = np.cross(ap, ac) @ n / nn
        v = np.cross(ab, ap) @ n / nn
        if u >= 0 and v >= 0 and u + v <= 1:
            return abs(ap @ n) / np.sqrt(nn)
    best = 1e9
    for x, y in ((a, b), (b, c), (c, a)):
        e = y - x
        k = np.clip((p - x) @ e / max(e @ e, 1e-18), 0, 1)
        best = min(best, np.linalg.norm(p - x - k * e))
    return best


class Thinner:
    """Half-edge collapse: move the triangles of a point onto a neighbour when shape and colour hardly change."""
    def __init__(self, fig, tri, banned):
        self.f, self.tri = fig, [list(t) for t in tri]
        self.alive = [True] * len(self.tri)
        self.at = {}                    # welded point -> triangle numbers
        for i, t in enumerate(self.tri):
            for v in t:
                self.at.setdefault(int(fig.weld[v]), set()).add(i)
        self.copies = {}
        for v, w in enumerate(fig.weld):
            self.copies.setdefault(int(w), []).append(v)
        self.banned = {int(w) for w in fig.weld[banned]}

    def neighbours(self, w):
        count = {}
        for i in self.at.get(w, ()):
            for v in self.tri[i]:
                x = int(self.f.weld[v])
                if x != w:
                    count[x] = count.get(x, 0) + 1
        return count

    def cost(self, w, u, limit):
        """Cost of removing point w into u, or None."""
        f = self.f
        near = self.neighbours(w)
        rim = [x for x, n in near.items() if n == 1]
        if rim and u not in rim:
            return None
        pw, pu = f.P[self.copies[w][0]], f.P[self.copies[u][0]]
        swap, colour = {}, 0
        for v in self.copies[w]:
            if not any(v in self.tri[i] for i in self.at.get(w, ())):
                continue
            score = [(np.abs(f.p.col[v].astype(int) - f.p.col[x]).max() + 20 * (1 - f.N[v] @ f.N[x]), x)
                     for x in self.copies[u]]
            best, x = min(score)
            swap[v] = x
            colour = max(colour, best)
        if colour > 30 or np.abs(f.W[self.copies[w][0]] - f.W[self.copies[u][0]]).sum() > .35:
            return None
        after = []
        for i in self.at.get(w, ()):
            old = self.tri[i]
            if any(int(f.weld[v]) == u for v in old):
                continue
            new = [swap.get(v, v) for v in old]
            a, b, c = f.P[old]
            d, e, g = f.P[new]
            n0, n1 = np.cross(b - a, c - a), np.cross(e - d, g - d)
            if unit(n0) @ unit(n1) < .6 and np.linalg.norm(n0) > 1e-7:
                return None
            after.append((d, e, g))
        if not after:
            return None
        error = min(point_triangle(pw, *t) for t in after)
        if rim:                         # an outline point must lie on the new outline
            for x in rim:
                if x != u:
                    px = f.P[self.copies[x][0]]
                    e = pu - px
                    k = np.clip((pw - px) @ e / max(e @ e, 1e-18), 0, 1)
                    error = max(error, np.linalg.norm(pw - px - k * e))
        if error > limit:
            return None
        return error + colour * 1e-4, swap

    def best(self, w, limit):
        if w in self.banned or not self.at.get(w):
            return None
        options = []
        for u in sorted(self.neighbours(w)):
            c = self.cost(w, u, limit)
            if c:
                options.append((c[0], u, c[1]))
        return min(options, key=lambda o: o[:2]) if options else None

    def collapse(self, w, u, swap):
        for i in list(self.at.get(w, ())):
            old = self.tri[i]
            for x in {int(self.f.weld[v]) for v in old}:
                self.at[x].discard(i)
            if any(int(self.f.weld[v]) == u for v in old):
                self.alive[i] = False
                continue
            self.tri[i] = [swap.get(v, v) for v in old]
            for v in self.tri[i]:
                self.at[int(self.f.weld[v])].add(i)
        self.at[w] = set()

    def result(self):
        return [t for i, t in enumerate(self.tri) if self.alive[i]]


def build(fig, own, recolour=None, drop=None):
    """Give every patch vertex a figure vertex, then write it. own: components that the rope replaces.
    recolour, if given, repaints the figure around the rope (colour bytes only)."""
    f, p = fig, fig.p
    mine = f.of(*own)
    gone = np.isin(p.tri, mine).any(1)
    if drop is not None:
        gone |= drop
    kept = p.tri[~gone]
    spare = np.concatenate([mine, np.setdiff1d(p.tri[gone], np.concatenate([p.tri[~gone].ravel(), mine]))])
    target = np.concatenate([x[0] for x in f.patches])
    normal = np.concatenate([x[1] for x in f.patches])
    paint = [(h, s) for x in f.patches for h, s in zip(x[2], x[3])]
    want = []
    for x in f.patches:
        surface = x[5]
        for t in x[0]:
            d = np.linalg.norm(f.P[surface] - t, axis=1)
            near = np.argsort(d, kind="stable")[:4]
            k = 1 / (d[near] + .01) ** 2
            want.append(k @ f.W[surface[near]] / k.sum())
    want = np.array(want)
    tags = np.concatenate([np.repeat(p.tag[x[5][:1]], len(x[0]), axis=0) for x in f.patches])
    homo = np.c_[target, np.ones(len(target))]

    def fits(donors):
        local = np.einsum("dij,tj->dti", f.inv[donors], homo)[..., :3]
        dist = np.linalg.norm(local - p.pos[donors][:, None], axis=2)
        differ = np.stack([np.abs(f.W[donors] - w).sum(1) for w in want], 1)
        cost = dist + .06 * differ
        other = (p.tag[donors][:, None] != tags[None]).any(2)          # a vertex keeps its tag
        cost[(dist > REACH) | (differ > FOLLOW) | other] = np.inf
        return cost

    thin = Thinner(f, kept, spare)
    pool = list(spare)
    cost = fits(np.array(pool, int))
    near = np.where((np.linalg.norm(f.P[:, None, :] - target[::7][None], axis=2).min(1) < REACH + .03)
                    & ~np.isin(np.arange(len(p.pos)), spare))[0]
    points = sorted({int(w) for w in f.weld[near]})
    limit, queue = .0015, []

    def assign():
        owner, used = [-1] * len(target), set()
        order = np.argsort(np.isfinite(cost).sum(0), kind="stable")
        for t in order:
            for d in np.argsort(cost[:, t], kind="stable"):
                if not np.isfinite(cost[d, t]):
                    break
                if d not in used:
                    owner[t] = int(d)
                    used.add(int(d))
                    break
        return owner

    while True:
        owner = assign()
        unmet = [t for t, d in enumerate(owner) if d < 0]
        if not unmet:
            break
        if not queue:
            queue = sorted((o[0], w) for w in points for o in [thin.best(w, limit)] if o)
            if not queue:
                limit *= 1.6
                if limit > .012:
                    sys.exit(f"{f.name}: not enough free vertices for {len(unmet)} rope points")
                continue
        freed, done = [], set()
        while queue and len(freed) < max(24, len(unmet)):
            _, w = queue.pop(0)
            if w in done:
                continue
            o = thin.best(w, limit)
            if not o:
                continue
            ids = np.array(thin.copies[w])
            if not np.isfinite(fits(ids)[:, unmet]).any():
                continue
            done |= set(thin.neighbours(w))
            thin.collapse(w, o[1], o[2])
            thin.banned.add(w)
            freed += list(ids)
        if freed:
            pool += freed
            cost = np.concatenate([cost, fits(np.array(freed))])
        else:
            queue = []
            limit *= 1.6
            if limit > .012:
                sys.exit(f"{f.name}: not enough free vertices for {len(unmet)} rope points")

    ids = np.array([pool[d] for d in owner])
    local = np.einsum("nij,nj->ni", f.inv[ids], homo)[:, :3]
    p.pos[ids] = local.astype("<f4")
    n = unit(np.einsum("nij,nj->ni", np.linalg.inv(f.S[ids, :3, :3]), normal))
    p.nrm[ids] = np.round(n * 127).astype("i1")
    for i, (h, s) in zip(ids, paint):
        p.set_hex(i, h, s)
    tris, base = thin.result(), 0
    for x in f.patches:
        tris += [[ids[base + v] for v in t] for t in x[4]]
        base += len(x[0])
    p.tri = np.array(tris, int)
    print(f"{f.name}: {len(ids)} rope vertices, {len(pool) - len(spare)} freed elsewhere, limit {limit:.4f}")

    if recolour:
        recolour(f, ids)
    mask_path = WARDROBE / f"Masks/{f.name}.bytes"
    old_mask = sb.base_bytes(BASE, mask_path)
    mask = np.frombuffer(old_mask, "u1").copy()
    mask[ids] &= 0xFC
    path = sb.SCULPT / f"{f.name}.bytes"
    mask_path.write_bytes(mask.tobytes())
    f.bank.save(path)
    swap_digest(sb.base_bytes(BASE, path), path.read_bytes(), old_mask, mask.tobytes(), f.name)


def swap_digest(old_bank, new_bank, old_mask, new_mask, name):
    """Edit only this figure's two digest strings."""
    path = WARDROBE / "Fits.json"
    text = path.read_text()
    start = text.index(f'"name": "{name}"')
    for field, new in (("runtimeSha256", new_bank), ("maskSha256", new_mask)):
        key = f'"{field}": "'
        a = text.index(key, start) + len(key)
        text = text[:a] + hashlib.sha256(new).hexdigest() + text[a + 64:]
    json.loads(text)
    path.write_text(text)


def to_lch(hex_colour):
    c = sb.srgb_to_linear([int(hex_colour[k:k + 2], 16) for k in (0, 2, 4)])
    return np.array(sb.lch(c))


def from_lch(L, C, h):
    a, b = C * np.cos(np.radians(h)), C * np.sin(np.radians(h))
    l = (L + .3963377774 * a + .2158037573 * b) ** 3
    m = (L - .1055613458 * a - .0638541728 * b) ** 3
    s = (L - .0894841775 * a - 1.2914855480 * b) ** 3
    return np.clip(np.stack([4.0767416621 * l - 3.3077115913 * m + .2309699292 * s,
                             -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s,
                             -.0041960863 * l - .7034186147 * m + 1.7076147010 * s], -1), 0, 1)


def mix(a, b, t):
    """Blend two hex colours in OKLab, one result per entry of t."""
    (la, ca, ha), (lb, cb, hb) = to_lch(a), to_lch(b)
    t = np.clip(t, 0, 1)
    x = (1 - t) * ca * np.cos(np.radians(ha)) + t * cb * np.cos(np.radians(hb))
    y = (1 - t) * ca * np.sin(np.radians(ha)) + t * cb * np.sin(np.radians(hb))
    return (1 - t) * la + t * lb, np.hypot(x, y), np.degrees(np.arctan2(y, x))


def ink_and_turquoise(f, rope_ids):
    """Varr's colours: ink cloth with its painted folds kept, turquoise highlights, old gold trim.
    Parts are named by their connected component in the base bank."""
    p = f.p
    old = f.bank.parts[0].linear().copy()
    L, C, h = sb.lch(old)
    y = f.P[:, 1]
    mask = np.frombuffer(sb.base_bytes(BASE, WARDROBE / "Masks/Varr.bytes"), "u1")[:len(p.pos)]
    free = ~np.isin(np.arange(len(p.pos)), rope_ids)

    def paint(where, L_, C_, h_):
        i = np.where(where & free)[0]
        pick = lambda v: np.broadcast_to(v, len(p.pos))[i]
        p.set_linear(i, from_lch(pick(L_), pick(C_), pick(h_)))

    def group(*components):
        return np.isin(f.part, components)

    # cloth: same drawing, cool ink hue, fold highlights lifted a little
    lift = np.clip((L - .18) / .16, 0, 1)
    ink = L + .045 * lift * lift * (3 - 2 * lift)
    slate = (h > 255) & (h < 278) & (L > .30)
    paint(np.ones(len(L), bool), ink, np.where(slate, .019, np.minimum(C * .4, .014)), 260)
    paint(group(7230, 7292, 7041), ink + .025, .016, 258)                      # hood rim stays readable

    # cloak linings and tabard sides: dark warm charcoal
    lining = group(5862, 6833, 6533, 5673) | ((C > .04) & ((h > 340) | (h < 30)) & (L < .45))
    paint(lining, ink, .011, 45)

    # a hint of deep teal at the torn tips
    deep_L, deep_C, deep_h = to_lch("0A5A5E")
    low = np.clip((.42 - y) / .26, 0, 1)
    tips = group(5861, 5862, 6833, 6533, 5673, 8246) & (low > 0)
    paint(tips, ink + (deep_L * .88 - ink) * low * .7, .014 + (deep_C - .014) * low, deep_h)
    tabard = np.clip((.66 - y) / .12, 0, 1)
    paint(group(8246) & (tabard > 0), ink + (deep_L - ink) * tabard * .8, .014 + (deep_C - .014) * tabard, deep_h)

    # a few deep teal accents: shoes and one ring on each arm
    paint(group(10948, 1614, 791, 12136), np.clip(deep_L + (L - .27) * .7, .2, .52), deep_C, deep_h)

    # eyes, shoulder crystals and clasp gem
    eyes = group(6599, 8753)
    eyes &= (C > .03) | (L > .7)
    paint(eyes, *mix("7DEAE2", "E2FFFB", (L - .65) / .35))
    paint(group(6557, 7378, 6644, 7319) & (C > .03), *mix("06282C", "06282C", L * 0))
    crystals = group(11909, 12231, 12521) & (((C > .05) & (h > 270)) | (L > .72))
    paint(crystals, *mix("0E9C9A", "7DEAE2", (L - .38) / .42))
    paint(crystals & (L > .92), *mix("7DEAE2", "D6FBF6", (L - .92) / .08))
    gem = group(4061, 6337)
    paint(gem, *mix("0A6E70", "9CF2EA", (L - .25) / .6))

    # trim: old gold, darker than the rope. Dyeable trim keeps a browner hue, outside the rope's range
    gold = (h > 45) & (h < 100) & (C > .04)
    paint(gold, np.minimum(L * .91, .64), np.minimum(C, .092), np.where(mask & 3, 60, 78))


def varr():
    f = Figure("Varr")
    sash, tail, trim_a, trim_b = 1293, 9835, 1245, 1402
    marks = (5725, 5728, 7150, 7153, 8428, 8431, 9629, 9632)
    chest, hang = f.of(sash), f.of(tail)
    rows = f.P[chest].reshape(10, 7, 3)
    line = rows[:, 3] + [0, 0, -.004]
    main = Path3(list(line) + [[.150, .945, .134]])
    r = .046
    rope(f, main, r, .040, [-105, -52, 0, 52, 105], chest, twist=.75)

    # four strokes on the part that the collar leaves in view
    mid = float(np.interp(.035, main.p[:, 0], main.s))
    for i in range(4):
        stroke(f, main, mid + (i - 1.5) * .057, r, 80, .056, .021, chest)

    end = Path3([[.146, .975, .137], [.160, .905, .156], [.176, .825, .163], [.188, .765, .160]])
    rope(f, end, .033, .044, [-125, -45, 45, 125], hang, twist=.75, taper=lambda s: min(1.0, .55 + s * 14))
    band(f, end, end.L - .030, end.L + .0, .033, [-125, -60, 0, 60, 125], "4A3318", 1.0, hang)
    for start, middle, tip, w in (([.172, .775, .164], [.156, .724, .168], [.148, .650, .162], .016),
                                  ([.190, .772, .172], [.190, .712, .174], [.202, .604, .164], .017),
                                  ([.206, .778, .160], [.231, .738, .162], [.262, .672, .150], .014)):
        tongue(f, start, middle, tip, w, hang)
    build(f, (sash, tail, trim_a, trim_b) + marks, ink_and_turquoise)


def stripes(start, stop, pitch):
    """Where to put rings of vertices on inked rope: (distance, radius, colour, light)."""
    out = []
    for i in range(int(np.floor(start / pitch)) - 1, int(np.ceil(stop / pitch)) + 1):
        out += [((i + f) * pitch, fat, hexed, light) for f, fat, hexed, light in
                ((0.0, .91, INK_LINE, 1.0), (.13, .93, INK_LINE, 1.0), (.32, 1.05, ROPE, 1.47), (.76, 1.0, ROPE, 1.12))]
    return [o for o in out if start - pitch * .3 < o[0] < stop + pitch * .3]


def inked(fig, path, radius, pitch, angles, surface, flat=.8, twist=.8):
    """Rope drawn in the brush style: broad calm strands parted by one dark slanting stroke."""
    phi, k = np.radians(angles), twist * radius
    lines = stripes(-k, path.L + k, pitch)
    pos, nrm, hexes, shade = [], [], [], []
    for s0, fat, hexed, light in lines:
        for f in phi:
            s = float(np.clip(s0 + k * np.sin(f), 0, path.L))
            c, t, side, up = path.at(s)
            pos.append(c + radius * fat * (side * np.sin(f) + up * np.cos(f) * flat))
            nrm.append(side * np.sin(f) * flat + up * np.cos(f))
            hexes.append(hexed)
            shade.append(light * (.62 if abs(f) > 1.5 else 1))
    fig.add(pos, nrm, hexes, shade, grid(len(lines), len(phi)), surface)


def strap(f):
    """The bar the bottles hang from: a level length of rope between the two coat edges."""
    belt = f.of(7062)
    centre = f.P[f.p.tri].mean(1)
    front = (np.abs(centre[:, 0]) < .105) & (centre[:, 2] > .1)
    drop = front & np.isin(f.part[f.p.tri[:, 0]], (7062, 7042))       # the two old gold lines
    y = .894
    level = Path3([[x, y, z] for x, z in ((-.136, .188), (-.104, .226), (-.060, .238), (0, .243),
                                          (.060, .238), (.104, .226), (.136, .188))])
    inked(f, level, .024, .048, [-105, -52, 0, 52, 105], belt)
    for x, z in ((-.108, .224), (-.038, .241), (.038, .241), (.108, .224)):   # a hitch on each bottle collar
        rows = ((.027, .006, 1.3), (0, .029, 1.0), (-.031, .005, .8))           # height, forward, light
        hitch = [[x + dx, y + dy, z + dz + bulge] for dy, dz, _ in rows for dx, bulge in ((-.008, 0), (0, .004), (.008, 0))]
        f.add(hitch, [[n, .2, 1] for _ in rows for n in (-.8, 0, .8)], [INK_LINE, ROPE, INK_LINE] * 3,
              [light * side for _, _, light in rows for side in (1, 1.45, 1)], grid(3, 3), belt)
    return (), drop


def moss():
    f = Figure("Moss")
    own, drop = strap(f)
    build(f, own, drop=drop)


if __name__ == "__main__":
    varr()
    moss()
