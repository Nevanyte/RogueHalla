#!/usr/bin/env python3
"""P-LORE-REDESIGN-1 part B: white above, wine red underneath, one gold and teal accent, for pale figures.

    holy.py                 rebuild the six banks from the base commit
    holy.py preview DIR     contact sheets of the current files (two-sided light, as Figure.shader draws them)
    holy.py picture OUT     today, before the teal, and now

Red vertices are chosen by connected part, height band and face direction, never by brightness.
(Only the grey-to-warm-grey recolour looks at a vertex's own colour.)
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb
from lore_redesign_check import BASE, HOLY

BEFORE = "64bba8054fb0a2b0721bb25bc730cb5141cd11b8"                                  # the version before the teal, shown in the picture
FIGURES = HOLY + ["BloodSaint"]
RED = "8A2B34"                                        # wine red
IVORY = "EDE6D6"
TEAL, TEAL_LIGHT, TEAL_SHADE = "teal", "279FA4", "0E7C7E"  # one accent a figure, lit and in shade
PALE, GOLD, TRIM = "A9DDD8", "D9B056", "B28C44"           # tiny gems; gold faces; gold trim
LIGHT, MID, DEEP = "B4AA9E", "9A9086", "7D746B"       # warm greys; the darker two hold an outline on marble


class Fig:
    """A base bank, split into connected parts (numbered in vertex order) in the idle pose."""

    def __init__(self, name):
        path = sb.SCULPT / (name + ".bytes")
        self.bank = sb.parse(sb.base_bytes(BASE, path))
        self.p = p = self.bank.body()
        self.n = len(p.pos)
        self.P, self.N = sb.posed(self.bank)
        self.M = sb.joints(self.bank)
        self.base = p.linear()
        _, weld = np.unique(np.c_[p.bone, np.round(p.pos * 2000).astype(int)], axis=0, return_inverse=True)
        weld = weld.ravel()
        parent = list(range(weld.max() + 1))

        def find(x):
            while parent[x] != x:
                parent[x] = parent[parent[x]]
                x = parent[x]
            return x

        for t in weld[p.tri]:
            a, b, c = (find(i) for i in t)
            parent[b] = a
            parent[find(c)] = a
        root = np.array([find(i) for i in weld])
        _, first, inverse = np.unique(root, return_index=True, return_inverse=True)
        self.lab = np.argsort(np.argsort(first))[inverse.ravel()]
        # Some shells are stored inside out (the game lights both sides alike). `out` faces away from the solid.
        self.out = self.N.copy()
        t = p.tri
        for k in range(self.lab.max() + 1):
            i = self.lab == k
            part = t[i[t[:, 0]]]
            middle = self.P[i].mean(0)
            a, b, c = (self.P[part[:, j]] - middle for j in range(3))
            if np.einsum("ij,ij->i", a, np.cross(b, c)).sum() < 0:
                self.out[i] = -self.out[i]

    def right_side_out(self, index):
        """Turn an inside-out shell: normals and winding together, so the game draws it exactly as before,
        and "up" and "down" in the bank now mean what they say."""
        if (self.out[index] * self.N[index]).sum() < 0:
            self.p.nrm[index] = -self.p.nrm[index]
            t = np.where(np.isin(self.p.tri[:, 0], index))[0]
            self.p.tri[t] = self.p.tri[t][:, [0, 2, 1]]
            self.N[index] = -self.N[index]

    def part(self, *ids):
        return np.where(np.isin(self.lab[:self.n], ids))[0]

    def paint(self, index, colour):
        if len(index):
            self.p.set_hex(index, colour)

    def red(self, index):
        """Wine red, a little darker on whatever faces the ground."""
        if len(index):
            up = self.out[index, 1]
            self.p.set_hex(index, RED, .8 + .2 * np.clip((up + .6) / 1.2, 0, 1))

    def teal(self, index, up=None):
        """The accent: lighter where it faces the sky."""
        if len(index):
            up = self.out[index, 1] if up is None else up
            lit = sb.srgb_to_linear([int(TEAL_LIGHT[k:k + 2], 16) for k in (0, 2, 4)])
            shade = sb.srgb_to_linear([int(TEAL_SHADE[k:k + 2], 16) for k in (0, 2, 4)])
            t = np.clip((up + .6) / 1.2, 0, 1)[:, None]
            self.p.set_linear(index, shade + (lit - shade) * t)

    def warm(self):
        """Lilac and blue greys become warm greys of the same lightness; navy becomes warm black."""
        L, C, h = sb.lch(self.base)
        glow = self.p.glow[:self.n].any(1)
        grey = (L > .36) & (C < .06) & (h > 180) & (h < 355) & ~glow
        navy = (L <= .36) & (C < .09) & (h > 220) & (h < 350) & ~glow
        for mask, chroma, lift in ((grey, .013, .015), (navy, .012, 0)):
            i = np.where(mask)[0]
            light = np.minimum(L[i] + lift, .97)
            a, b = chroma * np.cos(np.radians(70)), chroma * np.sin(np.radians(70))
            lms = np.stack([light + .3963377774 * a + .2158037573 * b,
                            light - .1055613458 * a - .0638541728 * b,
                            light - .0894841775 * a - 1.291485548 * b], 1) ** 3
            rgb = lms @ np.array([[4.0767416621, -1.2684380046, -.0041960863],
                                  [-3.3077115913, 2.6097574011, -.7034186147],
                                  [.2309699292, -.3413193965, 1.707614701]])
            self.p.set_linear(i, rgb)

    def sheet(self, grid, outward, bone, colour):
        """Add a strip of quads through a (rows, columns, 3) world grid, facing `outward` (same shape)."""
        rows, cols = grid.shape[:2]
        inv = np.linalg.inv(self.M[bone])
        local = grid.reshape(-1, 3) @ inv[:3, :3].T + inv[:3, 3]
        normal = outward.reshape(-1, 3) @ inv[:3, :3].T
        tri = []
        for r in range(rows - 1):
            for c in range(cols - 1):
                a, b, d, e = r * cols + c, r * cols + c + 1, (r + 1) * cols + c, (r + 1) * cols + c + 1
                for t in ((a, b, e), (a, e, d)):
                    face = np.cross(local[t[1]] - local[t[0]], local[t[2]] - local[t[0]])
                    tri.append(t if face @ normal[list(t)].sum(0) >= 0 else (t[0], t[2], t[1]))
        height = grid[..., 1].ravel()
        low_dark = .82 + .18 * (height - height.min()) / max(np.ptp(height), 1e-9)
        if colour == TEAL:
            index = self.bank.add(local, normal, tri, bone, TEAL_LIGHT)
            self.teal(index, .8 * (height - height.min()) / max(np.ptp(height), 1e-9) - .2)
        else:
            self.bank.add(local, normal, tri, bone, colour, low_dark if colour == RED else 1.0)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def limb_band(f, index, at, width, tilt, colour, out=.007, sides=20):
    """A tilted band wound round an upright limb part, just outside its surface."""
    P = f.P[index]
    lo, hi = P[:, 1].min(), P[:, 1].max()

    def hug(y, angle):
        near = P[np.abs(P[:, 1] - y) < .03]
        middle = (near.max(0) + near.min(0)) / 2
        offset = near - middle
        gap = np.abs(np.angle(np.exp(1j * (np.arctan2(offset[:, 2], offset[:, 0]) - angle))))
        radius = np.hypot(offset[:, 0], offset[:, 2])
        return middle, radius[gap <= max(.3, gap.min() + .05)].max()

    rows, normals = [], []
    for edge in (-.5, .5):
        ring, norm = [], []
        for k in range(sides + 1):
            a = 2 * np.pi * k / sides
            y = np.clip(lo + (hi - lo) * at + tilt * np.sin(a) + edge * width, lo, hi)
            c, r = hug(y, a)
            d = np.array([np.cos(a), 0, np.sin(a)])
            ring.append([c[0] + d[0] * (r + out), y, c[2] + d[2] * (r + out)])
            norm.append(d)
        rows.append(ring)
        normals.append(norm)
    f.sheet(np.array(rows), np.array(normals), int(f.p.bone[index[0]]), colour)


def acolyte(f):
    f.warm()
    f.red(f.part(35, 38))                       # cuffs
    for sleeve in (34, 37):                     # the hanging underside of each sleeve
        i = f.part(sleeve)
        f.paint(i[f.P[i, 1] < f.P[i, 1].min() + .09], DEEP)
    f.paint(f.part(68), DEEP)                   # waist band
    f.red(f.part(53))                           # head band
    f.paint(f.part(*range(58, 68)), DEEP)       # pleat insides
    f.red(f.part(71, 74))                       # shoes
    f.paint(f.part(72, 75), "E9D6A0")           # shoe straps
    # Skirt: rows of 32. The first six are the cloth itself, the rest are laid-on folds.
    skirt = f.part(57)
    row = lambda k: f.P[skirt[k * 32:k * 32 + 32]]
    f.red(skirt[24 * 32:32 * 32])               # the folds that sit inside the hem
    around = lambda q: np.vstack([q, q[:1]])
    low, high = around(row(5)), around(row(4))
    out = unit((low - [0, 0, -.0075]) * [1, 0, 1])
    bottom = low + out * .014 - [0, .012, 0]
    top = high + (row(3)[list(range(32)) + [0]] - high) * .56 + out * .012
    f.sheet(np.stack([bottom, top]), np.stack([out, out]), int(f.p.bone[skirt[0]]), RED)


def halo(f):
    """The broken ring: gold plates, a teal panel with a pale stone on both faces, a small point outside."""
    plates = (43, 45, 47, 49, 51, 53, 55)
    f.paint(f.part(*plates), GOLD)
    f.paint(f.part(*(k + 1 for k in plates)), TRIM)     # the thin edge round each
    ring = f.part(*plates)
    middle = f.P[ring].mean(0)
    for k in plates:
        i = f.part(k)
        c = f.P[i].mean(0)
        normal = np.linalg.svd(f.P[i] - c)[2][2]
        normal = normal if normal[2] > 0 else -normal
        out = c - middle
        out = unit(out - normal * (out @ normal))
        along = np.cross(normal, out)
        half = np.abs((f.P[i] - c) @ normal).max()
        bone = int(f.p.bone[i[0]])

        def plate(rows, lift, colour, side):
            grid = np.array([[c + out * r + along * x + normal * side * (half + lift) for x in (-w, 0, w)]
                             for r, w in rows])
            f.sheet(grid, np.tile(normal * side, grid.shape[:2] + (1,)), bone, colour)

        for side in (1, -1):
            plate([(-.066, .092), (0, .112), (.066, .092)], .002, GOLD, side)
            plate([(-.057, .079), (0, .101), (.057, .079)], .005, TEAL, side)
            plate([(-.022, 0), (0, .026), (.022, 0)], .008, PALE, side)
        # a short point on the outer edge
        edge = f.part(k + 1)
        reach = max(((f.P[edge] - c) @ out).max(), .066)
        point(f, c + out * (reach - .006), out, along, normal, .051, .016, bone)


def blood(f):
    """Only the half ring behind the head: gold plates and rims, slim teal inlays, three fine points each.
    Everything else on this figure stays as it is."""
    plates = (37, 40, 43, 46, 49, 52, 64)
    f.paint(f.part(*plates), GOLD)
    f.paint(f.part(*(k + 1 for k in plates)), TRIM)     # the rim
    f.paint(f.part(*(k + 2 for k in plates)), "F0CC72") # the bright bead along it
    centre = np.array([0, 1.7, f.P[f.part(*plates), 2].mean()])
    widest = np.abs(f.P[:, 0]).max() + .022
    for k in plates:
        i = f.part(k)
        c = f.P[i].mean(0)
        axes = np.linalg.svd(f.P[i] - c)[2]
        along, normal = axes[0], axes[2] if axes[2][2] > 0 else -axes[2]
        out = unit(np.cross(normal, along))
        out = out if out @ (c - centre) > 0 else -out
        along = np.cross(normal, out)
        bone = int(f.p.bone[i[0]])

        def inlay(rows, lift, colour, side):
            grid = np.array([[c + out * r + along * x + normal * side * lift for x in (-w, 0, w)] for r, w in rows])
            f.sheet(grid, np.tile(normal * side, grid.shape[:2] + (1,)), bone, colour)

        for side in (1, -1):
            inlay([(-.04, 0), (0, .075), (.04, 0)], .004, TEAL, side)
            inlay([(-.014, 0), (0, .018), (.014, 0)], .008, PALE, side)
        reach = ((f.P[f.part(k + 1)] - c) @ out).max()
        for offset, length, width in ((0, .075, .011), (-.058, .042, .008), (.058, .042, .008)):
            foot = c + out * (reach - .008) + along * offset
            # the figure must not grow: points at the sides are cut to stay inside the ring's own width
            if abs(out[0]) > 1e-6:
                length = min(length, (widest - np.sign(out[0]) * foot[0]) / abs(out[0]))
            if length > .02:
                point(f, foot, out, along, normal, length, width, bone)


def point(f, foot, out, along, normal, length, width, bone):
    """A small four-sided gold spike."""
    tip = foot + out * length
    base = [foot + along * a + normal * b for a, b in ((width, 0), (0, width * .75), (-width, 0), (0, -width * .75))]
    for a, b in zip(base, base[1:] + base[:1]):
        flat = unit(np.cross(b - a, tip - a))
        flat = flat if flat @ ((a + b) / 2 - foot) > 0 else -flat
        f.sheet(np.array([[a, b], [tip, tip]]), np.tile(flat, (2, 2, 1)), bone, TRIM)


def penitent(f):
    f.warm()
    halo(f)
    f.red(f.part(31, 35, 37))                   # back flaps, red between white
    f.red(f.part(59, 61))                       # wrist wraps
    f.paint(f.part(65, 68), MID)                # shins
    f.paint(f.part(66, 69), DEEP)               # feet
    f.paint(f.part(3), "D9D2C4")                # the bowed back
    f.paint(f.part(64, 67), "CFC6B8")
    for shin in (65, 68):
        for at in (.36, .70):
            limb_band(f, f.part(shin), at, .045, .026, RED)
    # A wrap round each sleeve.
    for sleeve in (58, 60):
        limb_band(f, f.part(sleeve), .30, .04, .03, RED, out=.004)
    # A red hem under the edge of the bowed back.
    back = f.part(3)
    P = f.P[back]
    centre = (P.max(0) + P.min(0)) / 2
    lo = P[:, 1].min()
    rows = []
    angles = np.linspace(0, 2 * np.pi, 33)
    for y in (lo + .035, lo + .11):
        near = P[np.abs(P[:, 1] - y) < .06]
        polar = np.arctan2(near[:, 2] - centre[2], near[:, 0] - centre[0])
        radius = np.hypot(near[:, 0] - centre[0], near[:, 2] - centre[2])
        ring = []
        for a in angles:
            gap = np.abs(np.angle(np.exp(1j * (polar - a))))
            r = radius[gap <= max(.35, gap.min() + .05)].max() + .012
            ring.append([centre[0] + r * np.cos(a), y, centre[2] + r * np.sin(a)])
        rows.append(ring)
    grid = np.array(rows)
    f.sheet(grid, unit((grid - centre) * [1, 0, 1]), int(f.p.bone[back[0]]), RED)


def feather_panels(f):
    eye = f.P[f.part(36)].mean(0)

    def spine(k, steps=np.linspace(.08, .97, 7)):
        """Points along a gold rib, from the root to the tip."""
        P = f.P[f.part(k)]
        gap = np.linalg.norm(P - eye, axis=1)
        t = (gap - gap.min()) / np.ptp(gap)
        middle = np.array([P[np.abs(t - a) < .12].mean(0) for a in np.linspace(.06, .94, 9)])
        return np.array([[np.interp(a, np.linspace(.06, .94, 9), middle[:, j]) for j in range(3)] for a in steps])

    for one, two, tip in ((42, 44, 54), (44, 46, 56)):
        for a, b in ((one, two), (tip, tip + 2)):
            u, v = spine(a), spine(b)
            inset = np.array([.03, .03, .04, .05, .08, .15, .3])[:, None]
            grid = np.stack([u + (v - u) * inset, (u + v) / 2, v + (u - v) * inset], 1) + [0, 0, .006]
            normal = np.tile([0., 0., 1.], grid.shape[:2] + (1,))
            f.sheet(grid, normal, int(f.p.bone[f.part(a)[0]]), TEAL)


def seraph(f):
    f.warm()
    feather_panels(f)                           # two panels a wing, between the gold ribs
    f.red(f.part(49, 61))                       # the lowest tip of each
    body = f.part(35)
    f.red(body[f.P[body, 1] < f.P[body, 1].min() + .105]) # underside of the body round the eye
    # Wing membranes: red beneath and on the lower third that faces the eye.
    for wing in (39, 51):
        i = f.part(wing)
        f.paint(i[f.out[i, 1] < -.05], IVORY)
    # A red lid lining set just outside the dark ring of the eye.
    ring = f.part(36)
    P = f.P[ring]
    centre = (P.max(0) + P.min(0)) / 2
    order = np.lexsort((P[:, 1], P[:, 0]))

    def half(sequence):
        chain = []
        for k in sequence:
            while len(chain) > 1:
                u, v = P[chain[-1], :2] - P[chain[-2], :2], P[k, :2] - P[chain[-2], :2]
                if u[0] * v[1] - u[1] * v[0] > 1e-6:
                    break
                chain.pop()
            chain.append(k)
        return chain[:-1]

    corners = half(order) + half(order[::-1])
    inner, outer = [], []
    for edge in corners + corners[:1]:
        d = (P[edge] - centre) * [1, 1, 0]
        inner.append(centre * [1, 1, 0] + d * .95 + [0, 0, P[edge, 2] - .006])
        outer.append(centre * [1, 1, 0] + d * 1.11 + [0, 0, P[edge, 2] - .006])
    grid = np.array([inner, outer])
    f.sheet(grid, np.tile([0., 0., 1.], grid.shape[:2] + (1,)), int(f.p.bone[ring[0]]), RED)


def zealot(f):
    f.warm()
    # The cloth and joints under the plates.
    f.paint(f.part(36, 40), MID)                # under the knees
    f.red(f.part(42, 56))                       # upper arms
    f.red(f.part(47, 61))                       # wrists
    f.red(f.part(65))                           # shirt
    f.paint(f.part(69, 71, 75, 77), MID)        # every other belly lame
    # One ivory back plate and a spine strip keep the back white from above.
    shirt = f.part(65)
    P = f.P[shirt]
    bone = int(f.p.bone[shirt[0]])

    def back(x, y):
        near = P[(np.abs(P[:, 1] - y) < .07) & (np.abs(P[:, 0] - x) < .08) & (P[:, 2] < 0)]
        return near[:, 2].min() if len(near) else -.2

    def plate(rows, lift, colour, columns=11):
        """rows are (height, half width); the strip lies just behind the shirt."""
        grid = np.array([[[x, y, back(x, y) - lift] for x in np.linspace(-half, half, columns)] for y, half in rows])
        f.sheet(grid, np.tile([0., 0., -1.], grid.shape[:2] + (1,)), bone, colour)

    plate([(1.34, .26), (1.27, .26), (1.20, .23), (1.13, .15), (1.04, .012)], .018, IVORY)
    for side in (-1, 1):
        edge = [(1.205, .232), (1.13, .152), (1.04, .012)]
        grid = np.array([[[side * x, y + dy, back(side * x, y) - .024] for x, y in [(h, y) for y, h in edge]]
                         for dy in (-.022, .012)])
        f.sheet(grid, np.tile([0., 0., -1.], grid.shape[:2] + (1,)), bone, "B28C44")
    # A split red cloth hangs from the belt, front and back.
    for side, z in ((1, .235), (-1, -.225)):
        for x in (-.075, .075):
            ys = np.array([.84, .70, .55, .47])
            grid = np.array([[[x * 1.25 + dx * w, y, z + side * (.84 - y) * .12] for dx in (-1, 1)]
                             for y, w in zip(ys, (.085, .10, .113, .118))])
            grid[-1, :, 1] += (np.array([-.035, .0]) if x < 0 else np.array([.0, -.035]))
            f.sheet(grid, np.tile([0., 0., side], grid.shape[:2] + (1,)), bone, RED)
        # the accent: a teal panel edged in gold down the middle, a pale stone on it
        front = lambda y: z + side * (.84 - y) * .12

        def strip(rows, lift, colour):
            grid = np.array([[[x, y, front(y) + side * lift] for x in (-w, 0, w)] for y, w in rows])
            f.sheet(grid, np.tile([0., 0., side], grid.shape[:2] + (1,)), bone, colour)

        cloth = [(.86, .10), (.70, .115), (.55, .13), (.39, .14)]
        strip([(y - (.016 if y < .5 else 0), w + .018) for y, w in cloth], .006, TRIM)
        strip(cloth, .012, TEAL)
        strip([(.69, 0), (.63, .03), (.57, 0)], .018, PALE)


def archon(f):
    f.warm()
    f.paint(f.part(2, 7), MID)                 # under the knees
    calves = f.part(2, 7)
    f.red(calves[(f.out[calves, 2] < .2) & (f.out[calves, 1] < .25)])  # red behind and at the sides
    f.red(f.part(48, 56))                       # upper arms
    f.red(f.part(52, 60))                       # wrists
    f.teal(f.part(72, 76))                      # the accent: the loincloth, its gold quills kept
    cloth = f.part(72, 76)
    low, high = f.P[cloth].min(0), f.P[cloth].max(0)
    hips = f.part(68)
    behind = f.P[hips, 2].min()
    bone = int(f.p.bone[cloth[0]])

    def panel(rows, lift, colour):
        """A matching panel behind; rows are (height, half width)."""
        grid = np.array([[[x, y, behind - lift - (high[1] - y) * .12] for x in (-w, 0, w)] for y, w in rows])
        f.sheet(grid, np.tile([0., 0., -1.], grid.shape[:2] + (1,)), bone, colour)

    top = high[1]
    panel([(top, .148), (top - .25, .165), (top - .46, .178), (low[1] - .03, .02)], .012, TRIM)
    panel([(top, .13), (top - .25, .147), (top - .45, .158), (low[1] + .005, .014)], .018, TEAL)
    f.paint(f.part(42), "E4DED0")
    f.paint(f.part(41), "DDD6C8")               # helm
    # Wings: two ivory tiers over a tier red right through, gold stays gold.
    nodes = f.bank.info["nodes"]
    wing = np.array([nodes[b].startswith("Wing hinge") for b in f.p.bone[:f.n]])
    L, C, h = sb.lch(f.base)
    for k in np.unique(f.lab[:f.n][wing]):
        i = f.part(k)
        if len(i) > 400:                        # the feather blades are closed shells stored inside out
            f.right_side_out(i)
        rib = len(i) == 238 or len(i) == 126     # gold quills
        if rib:
            continue
        lowest = nodes[f.p.bone[i[0]]].endswith(" 2")
        if 140 < len(i) < 200:                  # the flat sheet inside each tier, what is seen from in front
            f.paint(i, MID)
            continue
        under = f.out[i, 1] < 0
        ivory = "E4DAC6" if len(i) > 150 else "C4B08A"
        if lowest and len(i) > 150:             # the lowest tier is red right through, a lining under the wing
            f.red(i)
        else:
            inner = len(i) > 150 and nodes[f.p.bone[i[0]]].endswith(" 1") and abs(f.P[i, 0].mean()) < .36
            f.red(i[under]) if inner else f.paint(i[under], LIGHT)   # the middle tier's inner feathers too
            f.paint(i[~under], ivory)


DESIGNS = dict(BloodSaint=blood, Acolyte=acolyte, Penitent=penitent, SeraphShard=seraph, Zealot=zealot, Archon=archon)


def build():
    for name in FIGURES:
        f = Fig(name)
        DESIGNS[name](f)
        f.bank.save(sb.SCULPT / (name + ".bytes"))
        print(name, f.n, "->", len(f.p.pos))


def draw(bank, yaw, pitch, px, ground):
    """sb.draw with each normal turned to the side that is seen, as the game's shader does."""
    from PIL import Image
    p = bank.body()
    P, N = sb.posed(bank, p)
    y, a = np.radians(yaw), np.radians(pitch)
    R = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]) @ np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    V, Q = P @ R.T, N @ R.T
    used = np.unique(p.tri)
    mn, mx = V[used].min(0), V[used].max(0)
    ss = 2
    side = px * ss
    S = (side - 16) / max(mx[0] - mn[0], mx[1] - mn[1])
    sx, sy, z = (V[:, 0] - (mn[0] + mx[0]) / 2) * S + side / 2, side / 2 - (V[:, 1] - (mn[1] + mx[1]) / 2) * S, V[:, 2] * S
    t0, t1, t2 = p.tri.T
    x0, y0, x1, y1, x2, y2 = sx[t0], sy[t0], sx[t1], sy[t1], sx[t2], sy[t2]
    area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
    left = np.clip(np.floor(np.minimum(np.minimum(x0, x1), x2)), 0, side - 1).astype(int)
    top = np.clip(np.floor(np.minimum(np.minimum(y0, y1), y2)), 0, side - 1).astype(int)
    wide = np.clip(np.ceil(np.maximum(np.maximum(x0, x1), x2)), 0, side - 1).astype(int) - left + 1
    tall = np.clip(np.ceil(np.maximum(np.maximum(y0, y1), y2)), 0, side - 1).astype(int) - top + 1
    count = np.where(np.abs(area) > 1e-9, wide * tall, 0)
    ix = np.repeat(np.arange(len(p.tri)), count)
    k = np.arange(len(ix)) - np.repeat(np.cumsum(count) - count, count)
    X_, Y_ = left[ix] + k % wide[ix], top[ix] + k // wide[ix]
    cx, cy = X_ + .5, Y_ + .5
    u = ((cx - x0[ix]) * (y2 - y0)[ix] - (x2 - x0)[ix] * (cy - y0[ix])) / area[ix]
    v = ((x1 - x0)[ix] * (cy - y0[ix]) - (cx - x0[ix]) * (y1 - y0)[ix]) / area[ix]
    ok = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6)
    ix, u, v, X_, Y_ = ix[ok], u[ok], v[ok], X_[ok], Y_[ok]
    w = 1 - u - v
    A, B, C = t0[ix], t1[ix], t2[ix]
    mix = lambda Q_: w[:, None] * Q_[A] + u[:, None] * Q_[B] + v[:, None] * Q_[C]
    order = np.argsort(w * z[A] + u * z[B] + v * z[C], kind="stable")
    win = np.full(side * side, -1)
    win[(Y_ * side + X_)[order]] = order
    face = np.cross(V[t1] - V[t0], V[t2] - V[t0])
    face *= np.sign((face * (Q[t0] + Q[t1] + Q[t2])).sum(1))[:, None]
    n = unit(mix(Q)) * np.where(face[ix, 2] < 0, -1, 1)[:, None]
    d = np.clip(n @ np.array([-.45, .62, .64]) * .65 + .35, 0, 1)
    d = np.clip((d - .18) / .55, 0, 1)
    d = (d * d * (3 - 2 * d))[:, None]
    lit = mix(p.linear()) * (np.array([.92, .97, 1.1]) * .52 * (1 - d) + np.array([1.06, 1., .92]) * 1.08 * d)
    lit = lit + np.minimum(mix((p.glow / 255.) ** 2 * 4), 1.5) * .35
    im = np.tile(sb.srgb_to_linear(ground), (side * side, 1))
    hit = win >= 0
    im[hit] = lit[win[hit]]
    im = im.reshape(px, ss, px, ss, 3).mean((1, 3))
    return Image.fromarray(np.round(sb.linear_to_srgb(im)).astype("u1"))


GREY, MARBLE, SAND = (150, 150, 150), (0xF6, 0xF2, 0xE7), (0xE3, 0xBE, 0x7B)


def preview(folder):
    from PIL import Image
    for name in FIGURES:
        bank = sb.load(sb.SCULPT / (name + ".bytes"))
        px = 440
        im = Image.new("RGB", (px * 4, px + 220), GREY)
        for i, (yaw, pitch) in enumerate([(-22, 25), (158, 25), (68, 25), (-22, 55)]):
            im.paste(draw(bank, yaw, pitch, px, GREY), (i * px, 0))
        for k, ground in enumerate((MARBLE, SAND)):
            im.paste(Image.new("RGB", (px * 4, 110), ground), (0, px + k * 110))
            for i, yaw in enumerate((-22, 68, 158, 248, -22 + 45, -67)):
                im.paste(draw(bank, yaw, 55, 100, ground), (i * 130 + 20, px + k * 110 + 5))
        im.save(Path(folder) / (name + ".png"))


def picture(out):
    """Three rows large (today, before the teal, with teal), then the same three at game size on marble.
    Solvi, whose gold and teal these follow, stands at the right of the last large row."""
    from PIL import Image, ImageDraw, ImageFont
    px, label, small = 300, 42, 104
    width, names = px * 7, ("today", "before this change", "with teal")
    im = Image.new("RGB", (width, 3 * (px + label) + 3 * (label + small)), GREY)
    mark = ImageDraw.Draw(im)
    font = ImageFont.load_default(size=30)

    def title(y, text):
        mark.rectangle((0, y, width, y + label - 1), fill=(40, 40, 40))
        mark.text((14, y + label // 2), text, font=font, fill=(255, 255, 255), anchor="lm")

    for row, text in enumerate(names):
        title(row * (px + label), text)
        title(3 * (px + label) + row * (label + small), text + ", game size on marble")
    for column, name in enumerate(FIGURES):
        path = sb.SCULPT / (name + ".bytes")
        banks = [sb.parse(sb.base_bytes(rev, path)) for rev in (BASE, BEFORE)] + [sb.load(path)]
        for row, bank in enumerate(banks):
            im.paste(draw(bank, -32 if name == "Archon" else -22, 35, px, GREY), (column * px, row * (px + label) + label))
            y = 3 * (px + label) + row * (label + small) + label
            mark.rectangle((column * px, y, column * px + px - 1, y + small - 1), fill=MARBLE)
            for i, yaw in enumerate((-22, 68, 158)):
                im.paste(draw(bank, yaw, 55, 100, MARBLE), (column * px + i * 100, y + 2))
    x, y = 6 * px, 2 * (px + label) + label
    im.paste(sb.draw(sb.load(sb.SCULPT / "Solvi.bytes"), -12, 30, px, ground=GREY), (x, y))
    mark.text((x + 8, y + 8), "Solvi", font=font, fill=(20, 20, 20))
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    im.save(out, optimize=True)
    if Path(out).stat().st_size > 1_000_000:
        im.quantize(256, dither=Image.Dither.NONE).save(out, optimize=True)


if __name__ == "__main__":
    a = sys.argv[1:]
    if not a:
        build()
    elif a[0] == "preview":
        preview(a[1])
    elif a[0] == "picture":
        picture(a[1])
