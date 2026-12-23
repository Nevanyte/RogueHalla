"""Swamp scenery with pieces of a sunken town: a roof with a boat tied to it, a bed between roots, a front door in the moss.

    python3 art/scenery/plague.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit

DIM = (1.24, 1.18, 1.10)
T = lambda c, **k: tones('plague', c, **k)
BONE_P, DARK_P, JADE = THINGS['plague']
WOOD = T('8A6A50')
BARK = T(WETWOOD, high=.7)
TILES = T('A96B4A', deep=.7, high=.55)
PLASTER = T('E2D6A8', deep=.7)
MOSSES = T('6FA262', deep=.75, mid=.35, high=.45)


def mossy(p, c, triangles, level=.5, seed=0, lift=.035, more=None):
    p.skin(c, lambda v, n: n[:, 1] - level + .42 * noise(v, seed, 3.2, 2) + (0 if more is None else more(v)), triangles,
           lambda v, n: ramp(MOSSES, .34 + .34 * n[:, 1] + .22 * c.crest(v)[1] + .10 * noise(v, seed + 1, 7., 1)), lift, .008)


def slip(p, at, yaw=0., size=1., lean=0.):
    """A blank paper slip on a thread."""
    R = turned(yaw, -20, lean)
    q = np.array([(-.050, 0, 0), (.050, 0, 0), (.046, -.165, .012), (-.054, -.155, .012)]) * size @ R.T + at
    p.add(q, R[:, 2] * .3 + [0, .7, 0], np.stack([col('FFF6D8')] * 2 + [col('FFFDF0')] * 2), [(0, 1, 2), (0, 2, 3)])
    e = np.array([(-.030, -.065, .010), (.0, -.072, .012), (.030, -.062, .010)]) * size @ R.T + at
    p.stroke(e, R[:, 2], .012, 'C2B48A', .004)


def strand(p, top, long, wide=.10, seed=0, tone=MOSSES):
    """One lock of hanging moss: three thin pointed blades."""
    r = np.random.RandomState(seed)
    for k in range(3):
        L = long * r.uniform(.65, 1.)
        x = (k - 1) * wide * .3
        y = np.linspace(0, -L, 4)
        q = np.column_stack([top[0] + x + .025 * np.sin(y * 9 + k + seed), top[1] + y, top[2] + .02 * k + 0 * y])
        w = np.array([1., .9, .55]) * wide * .5
        V, C = [], []
        for i in range(3):
            V += [q[i] - [w[i] / 2, 0, 0], q[i] + [w[i] / 2, 0, 0]]
            C += [ramp(tone, np.array([.62 + .12 * k - .10 * i]))[0]] * 2
        V.append(q[3]); C.append(ramp(tone, np.array([.75]))[0])
        p.add(V, (0, .5, 1), C, [(0, 1, 3), (0, 3, 2), (2, 3, 5), (2, 5, 4), (4, 5, 6)])


def fern(p, at, size, count=6, seed=0, tone=MOSSES):
    r = np.random.RandomState(seed)
    for k in range(count):
        a = 6.283 * k / count + r.uniform(-.3, .3)
        d = np.array([np.cos(a), 0, np.sin(a)])
        L = size * r.uniform(.8, 1.15)
        q = np.array([np.asarray(at) + d * L * t + [0, L * (.9 * t - .75 * t * t), 0] for t in (0, .35, .7, 1.)])
        p.stroke(q, unit(np.array([0, 1., 0]) + .4 * d), size * .30, np.stack([ramp(tone, np.array([.25 + .5 * t]))[0] for t in (0, .35, .35, .7, .7, 1.)]), 0, bow=.8)


def ripple(p, x, z, rx, a0, a1, colour, wide=.03, y=.02):
    a = np.radians(np.linspace(a0, a1, 7))
    p.stroke(np.column_stack([x + rx * np.cos(a), np.full(7, y), z + rx * .7 * np.sin(a)]), (0, 1, 0), wide, colour)


def roof():
    """The top of a house in dark water: tiles, a gable with a window, a chimney with ferns, and a small boat tied to it."""
    p = Piece('plague', 'PlagueRoof', 31, True, DIM)
    r = np.random.RandomState(5)
    p.pool(.10, .30, 2.02, 1.30, '2E6E66', '5F8F62', .009, 40, .07, 1)
    p.pool(.10, .30, 1.90, 1.20, WATER, '2A6E6C', .012, 40, .07, 1)
    m = p.mark()
    H, D, L = .98, .84, .98          # ridge height, depth of a slope, half length
    down = unit(np.array([0, -H, D]))
    out = unit(np.array([0, D, H]))
    slope = np.hypot(H, D)
    # the slab under the tiles
    p.add([(-L, H - .02, 0), (L, H - .02, 0), (L, -.05, D * 1.03), (-L, -.05, D * 1.03)], out, DARK_P, [(0, 3, 2), (0, 2, 1)])
    p.add([(-L, H, 0), (L, H, 0), (L, -.05, -D * 1.03), (-L, -.05, -D * 1.03)], out * [1, 1, -1], tint('A96B4A', -.3), [(0, 1, 2), (0, 2, 3)])
    rows, n = 6, 8
    for i in range(rows):
        a, b = slope * i / rows, slope * (i + 1.22) / rows
        for k in range(n + (i % 2)):
            x = -L + (k + .5 - .5 * (i % 2)) * 2 * L / n
            w = L / n * .96
            if (i, k) in ((2, 5), (3, 5), (3, 6), (4, 2)) or b > slope * 1.05 and r.rand() < .25:
                continue
            x0, x1 = max(-L - .03, x - w), min(L + .03, x + w)
            lift = .030 + r.uniform(0, .014)
            slip_ = r.uniform(-.012, .03)
            base = np.array([0, H, 0]) + out * .012
            P = [base + down * a + [x0, 0, 0], base + down * a + [x1, 0, 0], base + down * (b - .035 + slip_) + out * lift + [x1, 0, 0],
                 base + down * (b + slip_) + out * lift + [(x0 + x1) / 2, 0, 0], base + down * (b - .035 + slip_) + out * lift + [x0, 0, 0]]
            t = r.uniform(.40, .78) - .16 * ease(.35, .0, P[3][1])
            c = [ramp(TILES, np.array([t + d]))[0] for d in (-.18, -.14, .10, .20, .06)]
            p.add(P, out, c, [(0, 4, 3), (0, 3, 2), (0, 2, 1)])
            q = [P[4], P[3], P[2]]
            p.add(q + [x_ - out * .035 for x_ in q], unit(down + .3 * out), ramp(TILES, np.array([.12]))[0], [(0, 3, 4), (0, 4, 1), (1, 4, 5), (1, 5, 2)])
    for x in (.24, .36, .48):       # laths where tiles are gone
        pass
    for s in (.42, .56):
        q = np.array([0, H, 0]) + down * slope * s + out * .012
        p.stroke(np.array([q + [.18, 0, 0], q + [.40, 0, 0], q + [.62, 0, 0]]), out, .05, 'B08F74', .002, bow=.15)
    # ridge caps
    for k in range(6):
        x = -L + (k + .5) * 2 * L / 6
        w = L / 6 * 1.04
        a = np.linspace(-1.05, 1.05, 4)
        V = np.array([(x + s * w, H - .03 + .075 * np.cos(t) + .012 * (s > 0), .085 * np.sin(t)) for s in (-1, 1) for t in a])
        N = np.array([(0, np.cos(t), np.sin(t)) for s in (-1, 1) for t in a])
        p.add(V, N, ramp(TILES, np.repeat([.70, .95], 4) + r.uniform(-.1, .1)), [(j, j + 1, j + 5) for j in range(3)] + [(j, j + 5, j + 4) for j in range(3)])
    # gable end
    P = np.array([(L - .06, H - .06, 0), (L - .06, -.05, D * .93), (L - .06, -.05, -D * .93)])
    p.add(P, (1, 0, 0), np.stack([col('FFF3C8'), col('B4B486'), col('B4B486')]), [(0, 1, 2)])
    e = lambda y, z: np.array([L - .055, y, z])
    for a, b, w in ((e(H, 0), e(-.03, D * .95), .085), (e(H, 0), e(-.03, -D * .95), .085), (e(.36, .55), e(.36, -.55), .06)):
        s = unit(np.cross([1, 0, 0], b - a)) * w / 2
        p.add([a - s, a + s, b + s, b - s], (1, 0, 0), ramp(BARK, np.array([.45, .6, .4, .35])), [(0, 1, 2), (0, 2, 3)])
    t = np.linspace(0, np.pi, 6)
    win = [e(.40, -.13), e(.40, .13)] + [e(.60 + .12 * np.sin(q), .13 * np.cos(q)) for q in t]
    p.shape(np.array(win) + [.004, 0, 0], '24433F', normal=(1, 0, 0), edge='3C6B60')
    p.stroke(np.array([e(.40, 0), e(.56, 0), e(.72, 0)]) + [.010, 0, 0], (1, 0, 0), .03, 'D9C79A', bow=.1)
    p.stroke(np.array([e(.57, -.13), e(.57, 0), e(.57, .13)]) + [.010, 0, 0], (1, 0, 0), .03, 'D9C79A', bow=.1)
    # chimney, a little crooked
    for k in range(4):
        p.plank((-.50 + r.uniform(-.012, .012), .78 + k * .17, -.10 + r.uniform(-.012, .012)), (.165, .088, .15), (r.uniform(-4, 4), 0, 2), (T('B07A58'), T('9A6248'))[k % 2], .016, .6, '-y', 0)
    p.plank((-.505, 1.42, -.10), (.20, .04, .185), (3, 0, 2), PLASTER, .016, .5, '-y', 0)
    p.shape(np.array([(-.60, 1.463, -.18), (-.41, 1.463, -.18), (-.41, 1.463, -.02), (-.60, 1.463, -.02)]), SHADOW)
    fern(p, (-.50, 1.45, -.10), .30, 7, 3)
    for y in (1.08, 1.13):      # the boat's rope, twice round the chimney
        p.lathe([(.238, y - .02, 'A5845E'), (.250, y, 'F3DFB0'), (.238, y + .02, 'A5845E')], 4, (-.50, 0, -.10), (0, 0, 2), seam=np.pi / 4)
    p.move(m, (-.32, -.03, -.30), (-33, 0, 0)).move(m, turn=(0, 3, 4), about=(0, 0, 0))
    # moss along the foot and the ridge
    for x, z, s in ((-1.02, .02, .20), (-.44, .50, .24), (-.72, .30, .13)):
        c = Clay(.05, .06, (.02, 5., int(x * 10) + 20))
        c.ball((x, .02, z), (s, s * .55, s * .7)).ball((x + s * .7, .0, z + .06), (s * .6, s * .4, s * .5))
        p.clay(c, 34, lambda v, n: ramp(MOSSES, .40 + .42 * n[:, 1]))
    # the boat
    m = p.mark()
    A, W, deep = .74, .27, .20
    half = lambda u: W * np.sin(np.pi * np.clip(u, 0, 1)) ** .62
    rim = lambda u: deep + .10 * np.abs(2 * u - 1) ** 2.4

    def hull(inside):
        k = .84 if inside else 1.

        def fn(u, v):
            a = (v - .5) * np.pi
            return np.stack([(u - .5) * 2 * A * (.95 if inside else 1), rim(u) - (deep * (.72 if inside else 1.12) + .06 * np.abs(2 * u - 1)) * np.cos(a) ** .8, half(u) * k * np.sin(a)], -1)
        return fn
    boat = T('9C7350')
    p.sheet(hull(False), 8, 6, lambda u, v, n: ramp(boat, .40 + .22 * np.sin(v * 40) * (np.abs(v - .5) > .15) + .3 * np.abs(v - .5)))
    p.sheet(hull(True), 8, 4, lambda u, v, n: ramp(boat, .16 + .55 * np.abs(v - .5) + .10 * (np.floor(u * 8) % 2)), flip=True)
    for s in (0, 1):
        def edge(u, v, s=s):
            k = (1 if s else -1)
            return np.stack([(u - .5) * 2 * A * (1.03 - .09 * v), rim(u) + .016 + 0 * v, k * half(u) * (1.06 - .24 * v)], -1)
        p.sheet(edge, 8, 1, lambda u, v, n: ramp(T('D9B684')[1:], .45 + .4 * v + .12 * np.sin(u * 30)), flip=bool(s))
    for x in (-.26, .22):
        p.plank((x, .17, 0), (.065, .018, .235), (3, 0, 0), T('C79B6C')[1:], .01, .5, '-y', 1)
    c = Clay(.03, .03, (.006, 7., 2))
    c.block((.40, .165, .0), (.13, .055, .14), .04, (12, 0, 0)).block((.40, .22, -.01), (.10, .035, .12), .03, (4, 0, 3))
    p.clay(c, 70, lambda v, n: mix(ramp(T(BONE_P), c.tone(v, n, 1, .5)), col(JADE), (np.sin(v[:, 0] * 48) > .55) * .8))
    p.rope([(-.62, .20, .10, .014), (-.05, .235, .16, .014), (.35, .26, .20, .012)], .014, 'A5845E F3DFB0', 5, .3, twist=False)
    p.stroke(np.array([(-.86, .19, .07), (-.76, .195, .085), (-.62, .205, .10)]), (0, 1, .2), .10, 'E9C79A', bow=.3)
    p.move(m, (.60, .0, 1.02), (14, 0, 0))
    p.rope([(-.70, 1.08, -.28), (-.66, .62, .22), (-.46, .24, .84), (-.13, .27, 1.19)], .019, 'A5845E F3DFB0', 4, .14)
    for q in ((.60, 1.08, .92, 20, 100), (.60, 1.08, 1.10, 60, 130), (-.35, .30, 1.15, 95, 150), (.55, -.05, 1.05, -30, 15)):
        ripple(p, *q, '8FC4AC')
    return p.done()


def bed():
    """A made bed between great roots. Moss grows over its foot; blank paper slips hang in the moss above it."""
    p = Piece('plague', 'PlagueBed', 32, sides=DIM)
    # roots: one behind, bending down on the right, one in front of the foot
    w = Clay(.045, .10, (.016, 3.2, 2))
    for q in (((-1.30, -.02, -.28, .15), (-1.05, .24, -.54, .17), (-.55, .370, -.68, .155), (.10, .38, -.72, .15), (.65, .34, -.68, .145), (1.08, .20, -.40, .13), (1.32, -.02, .02, .10)),
              ((.62, .33, -.62, .12), (1.05, .30, -.78, .10), (1.42, -.02, -.80, .08)), ((-.98, .20, -.48, .13), (-1.22, .10, .02, .12), (-1.18, .02, .46, .10), (-1.0, -.06, .74, .07)),
              ((-.50, .36, -.64, .10), (-.64, .22, -.86, .09), (-.80, -.02, -.98, .07))):
        for a, b in zip(q[:-1], q[1:]):
            w.limb(a[:3], b[:3], a[3], b[3])
    w.build()
    grain = lambda v: np.sin(np.arctan2(v[:, 1] - .2, v[:, 2] + .5) * 9 + 3 * v[:, 0])
    p.clay(w, 176, lambda v, n: ramp(BARK, w.tone(v, n, 2, .46, .22, .24, .16, .06) + .07 * grain(v)))
    mossy(p, w, 56, .86, 4, .026)
    for q in ([(-.9, .38, -.40), (-.4, .44, -.55), (.2, .43, -.58)], [(-.75, .26, -.40), (-.2, .31, -.52), (.4, .29, -.55)], [(-1.12, .22, -.1), (-1.12, .16, .2), (-1.06, .08, .5)], [(.85, .30, -.36), (1.10, .20, -.2), (1.22, .06, .0)]):
        p.line(w, q, .035, DARK_P, .012)
    p.line(w, [(-.6, .60, -.60), (0, .62, -.62), (.5, .55, -.58)], .04, tint(WETWOOD, .8), .012)
    # bedstead and mattress
    for x, h in ((-.86, .22), (.80, .15)):
        p.plank((x, h, .04), (.035, h, .40), (0, 0, 0), WOOD, .02, .6, '-y', 1)
    p.plank((-.03, .13, .405), (.80, .06, .025), None, WOOD, .014, .5, '-y -z', 1)
    p.plank((-.03, .195, .03), (.79, .085, .36), None, T('EADFBE', deep=.6), .045, .3, '-y -x +x', 0)
    k = Clay(.028, .04, (.006, 5., 1))      # the pillow, with the hollow of a head
    k.block((-.59, .325, .02), (.165, .050, .27), .045, (4, 0, 5))
    for a, b in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        k.ball((-.59 + a * .150, .318, .02 + b * .255), (.040, .034, .040), .05)
    k.ball((-.585, .425, .01), (.095, .075, .125), .05, sign=-1)
    p.clay(k, 72, lambda v, n: ramp(T('FBF1D0', deep=.55, mid=.2), .34 + .36 * n[:, 1] + .30 * k.crest(v)[0] + .1 * k.crest(v)[1]))
    # quilt of patches, one corner turned back
    cloth = [col(h) for h in ('E9DD8C', 'B0694A', 'F0E6C6', '4E9C82', 'D9A860', '6E8F62')]
    pick = np.random.RandomState(12).randint(0, 6, (12, 12))

    def lie(u, v):
        x = -.34 + u * 1.14
        z = -.38 + v * .86
        over = ease(.88, 1., v)
        y = .322 + .035 * np.sin(np.pi * np.clip(u * 1.1, 0, 1)) * np.sin(np.pi * v) + .012 * np.sin(u * 12.57) * np.sin(v * 9.4) - .20 * over - .05 * ease(.12, .0, v)
        fold = ease(.22, .0, u) * ease(.5, 1., v)
        return np.stack([x + .10 * fold, y + .06 * fold, z - .09 * over - .10 * fold], -1)

    def patch(u, v, n):
        i, j = np.floor(u * 6).astype(int), np.floor(v * 4).astype(int)
        i, j = np.clip(i, 0, 5), np.clip(j, 0, 3)
        q = np.stack(cloth)[(pick[i, j] + i + 2 * j) % 6]
        s = (np.floor(u * 12) + np.floor(v * 8)) % 2
        return q * (.95 + .08 * s)[:, None]
    p.sheet(lie, 12, 8, patch, crisp=True)
    # moss creeping over the foot
    f = Clay(.045, .08, (.02, 4., 9))
    f.ball((.72, .25, -.14), (.24, .12, .24)).ball((.86, .10, .30), (.17, .12, .17)).ball((.44, .31, -.32), (.20, .055, .10)).ball((1.02, .04, .10), (.24, .10, .26)).ball((.56, .33, .06), (.12, .035, .08))
    p.clay(f, 72, lambda v, n: ramp(MOSSES, .28 + .40 * n[:, 1] + .25 * f.crest(v)[1] + .12 * noise(v, 3, 6., 1)))
    # moss locks with slips
    lock = p.mark()
    for i, x in enumerate(np.linspace(-.74, .58, 7)):
        y = .46 - .05 * abs(x) + .02 * np.sin(i * 2.)
        z = -.50 - .05 * np.cos(x * 1.3)
        strand(p, (x, y, z), .19 + .05 * np.sin(i * 1.7), .15, i, T('93BE84', deep=.6, mid=.2))
        if i != 3:
            slip(p, (x + .05, y - .045 - .03 * (i % 2), z + .08), 10 * np.sin(i), 1., 9 * np.cos(i * 2))
    p.calm(lock, .35)
    # slippers
    for x, yaw in ((-.42, 8), (-.24, -6)):
        s = Clay(.024, .02)
        s.limb((x, .04, .60), (x + .01, .04, .74), .055, .062).ball((x, .10, .57), (.045, .06, .06), .01, sign=-1)
        p.clay(s, 30, lambda v, n, s=s: ramp(T('B0694A'), s.tone(v, n, 1, .50)))
    return p.done()


def door():
    """A painted front door lying in the moss, two steps going down into dark water, and a street lamp sunk to its head."""
    p = Piece('plague', 'PlagueDoor', 33, sides=DIM)
    r = np.random.RandomState(2)
    # steps
    st = T('D5D3B4', deep=.75)
    p.pool(.62, .46, .80, .50, '2E6E66', '6D9A5E', .009, 34, .08, 1)
    p.pool(.62, .46, .72, .42, WATER, '2A6E6C', .012, 34, .08, 1)
    p.pool(.60, .44, .48, .26, '01363D', WATER, .015, 22, .10, 2)
    p.plank((.62, .10, -.30), (.52, .10, .17), (-2, 0, 0), st, .03, .6, '-y', 0)
    p.plank((.61, .045, .03), (.47, .045, .17), (2, 0, 1), st, .03, .6, '-y', 0)
    p.plank((.62, .012, .34), (.42, .012, .14), (-3, 0, 0), T('5F948A'), .012, .6, '-y', 0)
    for a in (20, 95, 150):
        ripple(p, .62, .42, .52 + a * .0006, a - 18, a + 30, '8FC4AC', .028, .022)
    p.sheet(lambda u, v: np.stack([.40 + u * .44, .214 + .004 * np.sin(u * 9), -.40 + v * .19 + .01 * np.sin(u * 7)], -1), 8, 3, lambda u, v, n: ramp(T('B0694A')[1:], .5 + .3 * ((np.floor(u * 8) + np.floor(v * 3)) % 2) - .1), crisp=True)
    # the door
    m = p.mark()
    teal = T('4FA791', deep=.7, high=.5)
    p.plank((0, .055, 0), (.36, .032, .70), None, teal, .02, .5, '-y', 0, fade=.05)
    for x in (-.16, .16):
        for z, d in ((-.36, .22), (.22, .27)):
            q = np.array([(x - .115, .089, z - d), (x + .115, .089, z - d), (x + .115, .089, z + d), (x - .115, .089, z + d)])
            p.add(q, (0, 1, 0), ramp(teal, np.array([.30, .30, .42, .42])), [(0, 2, 1), (0, 3, 2)])
            p.stroke(np.array([q[3], (q[3] + q[2]) / 2, q[2]]), (0, 1, 0), .022, tint('4FA791', .6), .003, bow=.2)
            p.stroke(np.array([q[0], (q[0] + q[3]) / 2, q[3]]), (0, 1, 0), .022, tint('4FA791', -.8), .003, bow=.2)
    p.lathe([(.05, .085, 'A5845E'), (.05, .10, 'D9B87C'), (.022, .105, 'A5845E'), (.026, .125, 'D9B87C'), (.042, .145, 'F3DDA6'), (.03, .17, 'FFF1C8'), (0, .175, 'FFF1C8')], 9, (.285, 0, .05))
    p.plank((0, .092, -.02), (.13, .008, .035), None, 'A5845E D9B87C F3DDA6', .006, .3, '-y', 0)
    p.stroke(np.array([(-.10, .103, -.02), (0, .103, -.02), (.10, .103, -.02)]), (0, 1, 0), .022, SHADOW, bow=.2)
    p.stroke(np.array([(-.33, .090, .63), (-.10, .090, .60), (.05, .090, .66)]), (0, 1, 0), .02, tint('4FA791', -.8))
    p.move(m, (-.58, .02, .10), (24, 3, -4))
    # moss creeping over the door from two corners
    p.mound(((-1.02, -.42, .34, .26, .13), (-.72, -.62, .36, .20, .11), (-.12, .62, .22, .16, .09), (-.36, .80, .28, .14, .08), (-1.12, .10, .18, .26, .08)), 150,
            lambda v, n: ramp(MOSSES, .16 + .34 * n[:, 1] + 1.2 * v[:, 1] + .14 * noise(v, 3, 6., 1)), .045, .06, (.018, 5., 4))
    fern(p, (-.98, .10, -.46), .24, 6, 1)
    fern(p, (-.20, .06, .76), .19, 5, 2)
    # the lamp, fallen back into the moss, its pole already under
    m = p.mark()
    iron = lambda k: ramp(T('4B6A62', deep=.85), np.array([k]))[0]
    p.lathe([(.05, -.05, iron(.2)), (.045, .12, iron(.45)), (.080, .14, iron(.8)), (.100, .17, iron(.4)), (.100, .17, 'D9C25E'), (.155, .44, 'FFF3B0'), (.155, .44, iron(.3)), (.185, .455, iron(.85)), (.09, .54, iron(.6)), (.035, .56, iron(.8)), (.042, .60, iron(.95)), (0, .63, iron(.95))], 6, seam=.5)
    for i in range(6):
        a = .5 + i * np.pi / 3
        d = np.array([np.cos(a), 0, np.sin(a)])
        p.stroke(np.array([d * .103 + [0, .17, 0], d * .132 + [0, .305, 0], d * .160 + [0, .44, 0]]), d, .034, iron(.35), .004, bow=.1)
    p.move(m, (1.30, .05, -.02), (0, -40, -16), size=1.12)
    p.mound(((1.26, .04, .26, .18, .11), (1.48, .14, .20, .14, .07), (1.06, -.14, .20, .12, .06)), 70, lambda v, n: ramp(MOSSES, .16 + .34 * n[:, 1] + 1.2 * v[:, 1] + .14 * noise(v, 3, 6., 1)), .04, .06, (.018, 5., 4))
    return p.done()


PIECES = (roof, bed, door)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
