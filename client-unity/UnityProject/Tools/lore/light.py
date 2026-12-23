"""Soft painted light for the field models, laid into their own colours.

The enamel shader draws two hard tones and an even contour. Both follow from the normals a model brings along, so a model
can ask for less: its face normals look at the camera, which leaves the shader at one calm tone, and its outline normals lean
into the view, which makes the contour thinner. Light, shadow and the swelling of the line are worked out here instead."""
import numpy as np
import sculpt_bank as sb
from fieldform import Form, READING
from kit import lin, smooth, unit, V3
from leftovers import waves

SUN = unit(V3(-.46, .64, -.62))                        # file space after READING: to the upper left and towards the player
WARM, COOL, BOUNCE = np.array([1.04, 1.0, .93]), np.array([.40, .43, .52]), np.array([.14, .115, .085])
BUDGET = 150000                                        # bytes for one object; the tests allow 220000


def split(P, N, S, C, K, T, h):
    """Halve every edge longer than h. A new point in a smooth edge is lifted onto the curve its two normals describe, so outlines turn round."""
    for _ in range(3):
        e = np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), axis=1)
        u, inv = np.unique(e, axis=0, return_inverse=True)
        inv = inv.ravel()
        a, b = u.T
        long = np.linalg.norm(P[a] - P[b], axis=1) > h
        # the same edge seen from two faces that do not share their corners is a crease: leave it straight
        _, weld = np.unique(np.round(P * 20000).astype(np.int64), axis=0, return_inverse=True)
        weld = weld.ravel()
        w = np.sort(np.stack([weld[a], weld[b]], 1), axis=1)
        _, wi, count = np.unique(w, axis=0, return_inverse=True, return_counts=True)
        crease = count[wi.ravel()] > 1
        if not long.any():
            break
        m = (P[a] + P[b]) / 2
        lift = -(np.einsum("ij,ij->i", m - P[a], N[a])[:, None] * N[a] + np.einsum("ij,ij->i", m - P[b], N[b])[:, None] * N[b]) / 2
        far = np.linalg.norm(P[a] - P[b], axis=1)[:, None]
        lift *= np.minimum(1, .16 * far / np.maximum(np.linalg.norm(lift, axis=1, keepdims=True), 1e-9))
        m = m + np.where(crease[:, None], 0, .75 * lift)
        new = np.full(len(u), -1)
        new[long] = len(P) + np.arange(long.sum())
        P = np.vstack([P, m[long]])
        N = np.vstack([N, unit(N[a] + N[b])[long]])
        S = np.vstack([S, unit(S[a] + S[b] + 1e-9)[long]])
        C = np.vstack([C, ((C[a] + C[b]) / 2)[long]])
        K = np.vstack([K, ((K[a] + K[b]) / 2)[long]])
        n = len(T)
        q = new[np.stack([inv[:n], inv[n:2 * n], inv[2 * n:]], 1)]
        out = [T[(q < 0).all(1)]]
        for k in range(3):
            r = lambda j: (k + j) % 3
            t, x = np.roll(T, -k, axis=1), np.roll(q, -k, axis=1)
            one = (x[:, 0] >= 0) & (x[:, 1] < 0) & (x[:, 2] < 0)
            out += [np.stack([t[one, 0], x[one, 0], t[one, 2]], 1), np.stack([x[one, 0], t[one, 1], t[one, 2]], 1)]
            two = (x[:, 0] >= 0) & (x[:, 1] >= 0) & (x[:, 2] < 0)
            out += [np.stack([x[two, 0], t[two, 1], x[two, 1]], 1), np.stack([t[two, 0], x[two, 0], x[two, 1]], 1), np.stack([t[two, 0], x[two, 1], t[two, 2]], 1)]
        al = (q >= 0).all(1)
        t, x = T[al], q[al]
        out += [np.stack([t[:, 0], x[:, 0], x[:, 2]], 1), np.stack([x[:, 0], t[:, 1], x[:, 1]], 1), np.stack([x[:, 2], x[:, 1], t[:, 2]], 1), x]
        T = np.concatenate(out)
    return P, N, S, C, K, T


def points(P, T, n, seed=1):
    """Points spread evenly over the surface."""
    r = np.random.default_rng(seed)
    a, b, c = (P[T[:, k]] for k in range(3))
    area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
    i = r.choice(len(T), n, p=area / area.sum())
    u, v = r.random((2, n, 1))
    f = u + v > 1
    u, v = np.where(f, 1 - u, u), np.where(f, 1 - v, v)
    return a[i] + (b - a)[i] * u + (c - a)[i] * v


def seen(P, N, Q, way, cell=.016, bias=.022):
    """0..1: how free each point is towards `way`, with the surface points Q in between."""
    k = unit(way)
    x = unit(np.cross(k, V3(.31, .9, .2)))
    y = np.cross(k, x)
    low = np.minimum(Q.min(0), P.min(0)).min() - 1
    j = lambda A: ((A @ np.stack([x, y], 1) - low * 0 + 3) / cell).astype(int)
    size = int(6 / cell)
    depth = np.full(size * size, -9.)
    q = j(Q)
    np.maximum.at(depth, q[:, 0] * size + q[:, 1], Q @ k)
    at = P + N * bias
    f = (at @ np.stack([x, y], 1) + 3) / cell - .5
    i = np.floor(f).astype(int)
    w = f - i
    out, own = 0, at @ k
    for dx in (0, 1):
        for dy in (0, 1):
            share = (w[:, 0] if dx else 1 - w[:, 0]) * (w[:, 1] if dy else 1 - w[:, 1])
            out = out + share * (depth[(i[:, 0] + dx) * size + i[:, 1] + dy] < own + bias)
    return out


# how bright a region's things are lit, and how strong their pale edge is
REGIONS = dict(Sentenced=(1.04, .45), Fire=(1.22, .75), Plague=(1.14, .5), Frost=(1., .2), Holy=(1., .25))


def paint(form, near=None, token=False, h=.05, R=READING, sheen=1.06, gain=1., edge=.35):
    """form: a Form with .K = (glow, share of the contour, how much of the colour stays unlit) for each vertex. near: another Form that throws shade on it as well."""
    P, N, S = (A @ R.T for A in (form.P, form.N, form.shell))
    P, N, S, C, K, T = split(P, N, S, sb.srgb_to_linear(form.C[:, :3].astype(float)), form.K, form.T, h)
    base = P + (form.pivot @ R.T if token else 0)
    Q = points(base, T, 60000)
    if near is not None:
        Q = np.vstack([Q, points(near.P @ R.T, near.T, 60000, 2)])
    r = np.random.default_rng(4)
    sun = np.mean([seen(base, N, Q, SUN + .16 * unit(r.normal(size=3))) for _ in range(7)], 0)
    sky, free = np.zeros(len(P)), np.zeros(len(P))
    for d in unit(r.normal(size=(40, 3)) + [0, .5, -.45]):
        c = np.clip(N @ d, 0, 1)
        sky += c * seen(base, N, Q, d); free += c
    sky = np.where(free > .5, sky / np.maximum(free, .5), .6) ** 1.25
    d = N @ SUN
    key = smooth(-.12, .95, d) * sun                   # wrapped, so that round things turn slowly out of the light
    light = 1.22 * key[:, None] * WARM + (.42 + .58 * smooth(-1, 1, N[:, 1]))[:, None] * sky[:, None] * COOL + (smooth(.2, -1, N[:, 1]) * sky)[:, None] * BOUNCE
    gleam = np.clip(N @ unit(SUN + [0, 0, -1]), 0, 1) ** 26 * sun
    light += .10 * gleam[:, None] * WARM
    rim = (1 - np.abs(N[:, 2])) ** 1.6 * smooth(.05, .8, N @ unit(V3(-.62, .78, 0))) * (.3 + .7 * sun)
    light = light * gain + edge * rim[:, None] * WARM  # a pale edge on the side of the light, where there is no drawn line
    glow = K[:, 0]
    hot = np.where(glow > .3)[0]
    if near is not None and (near.K[:, 0] > .3).any() or len(hot):       # fire and lamps warm what stands beside them
        L = [base[hot]] if len(hot) else []
        if near is not None:
            L.append((near.P @ R.T)[near.K[:, 0] > .3])
        L = np.vstack(L)
        L = L[r.choice(len(L), min(len(L), 40), replace=False)]
        g = 0
        for l in L:
            v = l - base
            q = np.linalg.norm(v, axis=1)
            g = g + np.clip(.35 + .65 * np.einsum("ij,ij->i", N, v / np.maximum(q, 1e-6)[:, None]), 0, 1) / (1 + (q / .10) ** 2)
        light += (1.5 * g / len(L))[:, None] * np.array([1.25, .72, .30])
    grey = C @ [.2126, .7152, .0722]
    tone = np.clip(C + (C - grey[:, None]) * -.14, 0, 1)
    tone = tone * (1 + .11 * waves(base, 3, 26)[:, None] + .07 * waves(base, 8, 60)[:, None])        # worn, never one flat colour
    lit = tone * light + (.012 * sky)[:, None] * COOL
    lit = lit / (1 + .10 * lit)
    keep = K[:, 2:3]                                   # the ground's own colour, where the spot runs out into it
    lit = lit * (1 - keep) + C * keep
    wash, k = np.array([1.21, 1.12, .97]), .12 if token or sheen > 1.1 else .10       # solve the shader's own sum for the colour that gives this picture
    haze = np.array([.012, .014, .027]) + k * (.96 * .23 * np.array([1., .84, .57]) + np.array([.08, .054, .035]))
    c = np.where((glow > .3)[:, None], C, np.maximum(lit / sheen - haze, 0) / (wash + .96 * .77 * k))
    a = unit(S[:, :2] + 1e-9)
    shade = smooth(-.75, .9, a @ unit(np.array([.62, -.78])))
    w = K[:, 1] * (.16 + .62 * shade) * (.74 + .36 * waves(base, 12, 7))
    w = np.clip(np.where(glow > .3, .12, w), .0, .9)
    m = w * np.sqrt(.026 / (1 - w ** 2))
    S = np.c_[a * m[:, None], np.sqrt(1 - m ** 2)]
    face = np.tile([0., 0, -1], (len(P), 1))
    srgb = np.round(np.clip(sb.linear_to_srgb(np.clip(c, 0, 1)), 0, 255))
    return Form(P @ R, face @ R, S @ R, np.c_[srgb, np.round(np.clip(glow, 0, 1) * 245)], T, form.pivot)


def tidy(f):
    """Corners that carry the same everything become one."""
    key = np.c_[np.round(f.P * 8000), np.round(f.shell * 60), f.C]
    _, first, inv = np.unique(key.astype(np.int64), axis=0, return_index=True, return_inverse=True)
    T = inv.ravel()[f.T]
    T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
    return Form(f.P[first], f.N[first], f.shell[first], f.C[first], T, f.pivot)


def finish(stand, token=None, **how):
    """Both parts lit, as fine as the budget allows."""
    both = [f for f in (stand, token) if f is not None]
    for h in (.030, .036, .044, .054, .066, .085, .12, .2):
        size = [(len(q[0]), len(q[5])) for q in (split(f.P, f.N, f.shell, np.asarray(f.C[:, :3], float), f.K, f.T, h) for f in both)]
        if sum(16 * v + 6 * t for v, t in size) < BUDGET * 1.08 and max(v for v, _ in size) < 10900:
            break
    s = tidy(paint(stand, None, h=h, **how))
    return (s, tidy(paint(token, stand, token=True, h=h, **how))) if token is not None else s
