"""Farmland scenery at dusk: a low fence with a worn rail, stubble with one thin sheaf and a thick bundle of tally sticks, headstones.

    python3 art/scenery/sentenced.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit

EVE = (1.26, 1.20, 1.06)
T = lambda c, **k: tones('sentenced', c, **k)
BONE_S, DARK_S, RED_S = THINGS['sentenced']
OLD = T('9A8C78', high=.55)            # grey-brown boards, pale where hands were
GRASS_S = T('7E8258', deep=.7, high=.5)
STRAW = T('CDB06C', deep=.6, mid=.25, high=.6)
EARS = np.stack([tint('CDB06C', -.35), col('D9BA70'), col('F0D592'), col('FBE8B4')])
SLATES = T('5A5E6E', deep=.8, high=.65)
EARTH = T(FIELD, deep=.6, high=.35)


def tuft(p, x, z, high, blades, seed, tone=GRASS_S, wide=.035, spread=.12, lean=0.):
    r = np.random.RandomState(seed)
    for k in range(blades):
        a = r.uniform(0, 6.283)
        d = np.array([np.cos(a), 0, np.sin(a)]) * spread * r.uniform(.5, 1.4)
        h = high * r.uniform(.6, 1.05)
        o = np.array([x, 0, z]) + d * .35
        m = o + [d[0] * .4 + lean * h * .4, h * .55, d[2] * .4]
        t = o + [d[0] * 1.3 + lean * h, h, d[2] * 1.3]
        w = np.array([wide / 2, 0, 0])
        c = ramp(tone, np.array([.12, .12, .50, .50, .92]) + r.uniform(-.08, .08))
        p.add([o - w, o + w, m - w * .8, m + w * .8, t], (0, .75, .6), c, [(0, 1, 3), (0, 3, 2), (2, 3, 4)])


def stalk(p, x, z, high, seed, lean=(.06, .02), ear=True, tone=EARS, wide=.018):
    """One stem of wheat with a heavy ear."""
    r = np.random.RandomState(seed)
    lx, lz = lean[0] + r.uniform(-.03, .03), lean[1] + r.uniform(-.03, .03)
    h = high * r.uniform(.88, 1.03)
    b, t = np.array([x, 0, z]), np.array([x + lx * h, h * .74, z + lz * h])
    w = np.array([wide / 2, 0, 0])
    p.add([b - w, b + w, t + w, t - w], (0, .5, .8), ramp(STRAW, np.array([.10, .10, .72, .72])), [(0, 1, 2), (0, 2, 3)])
    if ear:
        e = t + [lx * h * .7, h * .26, lz * h * .4]
        m = (t + e) / 2
        s = np.array([.030, .0, .0])
        c = ramp(tone, np.array([.45, .72, .60, 1.]) + r.uniform(-.1, .1))
        p.add([t, m - s, m + s, e], (0, .7, .6), c, [(0, 2, 1), (1, 2, 3)])


def fence():
    """A fence no higher than a shin. The rail is polished in hollows between the posts; footprints come up to it and turn along it."""
    p = Piece('sentenced', 'SentencedFence', 51, sides=EVE)
    r = np.random.RandomState(4)
    # trodden strip on the near side
    p.pool(.0, .52, 1.95, .27, '9C9A92', '85857F', .012, 26, .05, 1, rings=3, soft=.8)
    dark = '5A5B64'
    for k, (z, x) in enumerate(((1.16, -.20), (.98, -.02), (.80, -.18), (.60, -.03))):       # up to the fence
        p.foot(x, z, 92 + 4 * (-1) ** k, dark, .25, .018, k % 2 == 1)
    p.foot(-.17, .36, 90, dark, .25, .018).foot(.02, .355, 88, dark, .25, .018, True)       # standing before it
    for k in range(6):                       # and away along it
        p.foot(.30 + k * .24, .47 + (.085 if k % 2 else -.085), 0 + 5 * (-1) ** k, dark if k % 3 else '686A72', .25, .018, k % 2 == 0)
    # posts and rails
    posts = (-1.50, -.76, -.02, .74, 1.48)
    tops = (.43, .40, .44, .41, .43)
    for i, (x, h) in enumerate(zip(posts, tops)):
        p.plank((x, h / 2 - .02, 0), (.052, h / 2, .050), (r.uniform(-8, 8), 0, (-3, 2, -1, 4, -2)[i]), OLD, .020, .6, '-y', 2)
    b = Clay(.032, .03, (.004, 6., 2))
    for i in range(4):
        x0, x1, y0, y1 = posts[i], posts[i + 1], tops[i] - .085, tops[i + 1] - .085
        q = [(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - (.050, .035, .075, .040)[i] * np.sin(np.pi * t) ** 1.5, .062) for t in np.linspace(0, 1, 6)]
        for a, c in zip(q[:-1], q[1:]):
            b.limb(a, c, .038, .038, .015)
    b.build()
    worn = lambda v: np.max([np.exp(-((v[:, 0] - x) / .22) ** 2) for x in (-1.12, -.40, .36, 1.12)], 0)
    p.clay(b, 270, lambda v, n: mix(ramp(OLD, b.tone(v, n, 1, .44, .28, .14)), col('F6EAD2'), worn(v) * ease(.1, .8, n[:, 1]) * .85))
    for i in range(4):
        x0, x1 = posts[i], posts[i + 1]
        p.plank(((x0 + x1) / 2, .165 + .012 * (-1) ** i, .058), ((x1 - x0) / 2 + .03, .030, .016), (0, 0, (1.5, -2, 1, -1.2)[i]), OLD, .010, .6, '-y', 1)
    # the other side: uncut grass, with a few flowers and wheat
    k = 0
    for x in np.linspace(-1.65, 1.65, 12):
        tuft(p, x + r.uniform(-.06, .06), -.22 - r.uniform(0, .16), r.uniform(.24, .36), 6, 100 + k, wide=.045)
        k += 1
    for x, z in ((-1.2, -.42), (-.45, -.36), (.22, -.45), (.95, -.38), (1.35, -.46)):
        h = .27 + .03 * np.sin(x * 7)
        p.stroke(np.array([(x, 0, z), (x + .01, h * .5, z), (x + .03, h, z + .01)]), (0, .4, 1), .022, GRASS_S[1])
        for dx, dy, q in ((0, 0, .044), (.055, -.05, .032), (-.045, -.035, .034)):       # small pale heads, plain blots
            t = np.linspace(0, 2 * np.pi, 6, endpoint=False) + x
            c = np.array([x + .03 + dx, h + dy, z + .02])
            p.shape(np.column_stack([q * np.cos(t), .8 * q * np.sin(t), -.6 * q * np.sin(t)]) + c, 'FFF6DE', normal=(0, .7, .7), edge=BONE_S)
    return p.done()


def sheaf(p, high, wide, count, seed, tie=BONE_S):
    """Stalks that lean out of one tie, below and above it, with heavy ears."""
    r = np.random.RandomState(seed)
    y = high * .36
    p.lathe([(wide * .72, 0, STRAW[0]), (wide * .34, y, STRAW[1]), (wide * .62, high * .66, STRAW[1]), (0, high * .74, STRAW[1])], 8)
    for i in range(count):
        a = i * 2.39996
        d = np.array([np.cos(a), 0, np.sin(a)])
        k = .55 + .45 * np.sqrt((i + .5) / count)
        foot, tie_, top = d * wide * .95 * k, d * wide * .40 * k + [0, y, 0], d * wide * 1.05 * k + [0, high * (.80 - .10 * k), 0]
        n = unit(d + [0, .3, .4])
        side = unit(np.cross(n, [0, 1., 0])) * wide * .13
        c = ramp(STRAW, np.array([.22, .22, .50, .50, .80, .80]) + r.uniform(-.12, .12))
        p.add([foot - side, foot + side, tie_ - side * .8, tie_ + side * .8, top - side, top + side], n, c, [(0, 1, 3), (0, 3, 2), (2, 3, 5), (2, 5, 4)])
        tip = top + d * wide * .55 * k + [0, high * .16 * (1.2 - k), 0]
        droop = tip + d * wide * .30 - [0, high * .05, 0]
        p.stroke(np.array([top - [0, .01, 0], (top + tip) / 2 + [0, .015, 0], tip, droop]), unit(n + [0, .6, 0]), wide * .42, np.stack([ramp(EARS, np.array([t]))[0] for t in (.25, .55, .55, .8, .8, 1.)]), .002, bow=.8)
    p.lathe([(wide * .42, y - .018, tint(tie, -.4)), (wide * .50, y, tie), (wide * .42, y + .018, tint(tie, -.2))], 9)


def harvest():
    """Cut stubble, a strip still standing, one thin sheaf, and beside it a far thicker bundle of notched sticks."""
    p = Piece('sentenced', 'SentencedHarvest', 52, sides=EVE)
    r = np.random.RandomState(7)
    for i, z in enumerate((-.20, .18, .56)):        # furrows
        p.strip([(x, z + .03 * np.sin(x * 2 + i)) for x in np.linspace(-1.42, 1.42, 9)], .26, '6A5A3C', 'A39058')
        cut = p.mark()
        for x in np.linspace(-1.28, 1.28, 11):      # stubble
            if abs(x - .55) < .62 and z > 0 or abs(x + .50) < .24 and z == .18:
                continue
            for k in range(3):
                h = r.uniform(.09, .17)
                o = np.array([x + (k - 1) * .06 + r.uniform(-.02, .02), .0, z + r.uniform(-.05, .05)])
                t = r.uniform(-.025, .025)
                p.add([o + [-.018, 0, 0], o + [.018, 0, 0], o + [.018 + t, h, .01], o + [-.018 + t, h * .85, .01]], (0, .7, .7), ramp(EARS, np.array([.10, .10, .90, .90])), [(0, 1, 2), (0, 2, 3)])
        p.calm(cut, .4)
    # what still stands: a soft golden mass with three rows of drooping, whiskered ears over it
    c = Clay(.055, .10, (.04, 3.4, 4))
    for x in np.linspace(-1.02, 1.06, 7):
        c.ball((x, .06, -.62 + .03 * np.sin(x * 5)), (.27, .22 + .04 * np.sin(x * 4 + 1), .15))
    c.build()
    p.clay(c, 64, lambda v, n: ramp(STRAW, .10 + 1.3 * v[:, 1] + .10 * np.sin(v[:, 0] * 40)))
    m = p.mark()
    for row, (z, h0, count) in enumerate(((-.76, .42, 24), (-.65, .37, 25), (-.56, .30, 25), (-.46, .21, 24))):
        for k in range(count):
            x = -1.42 + 2.62 * (k + r.uniform(.1, .9)) / count
            h = h0 * r.uniform(.84, 1.10) * (1 - .35 * max(0, abs(x) - .95) / .4)
            zz = z + r.uniform(-.03, .03)
            if row == 3 or k < 2 or k > count - 3:
                a, w = np.array([x - .05, .0, zz + .06]), np.array([.011, 0, 0])
                b = np.array([x + .01, h, zz + .06])
                p.add([a - w, a + w, b + w, b - w], (0, .6, .8), ramp(EARS, np.array([.0, .0, .45, .45])), [(0, 1, 2), (0, 2, 3)])
            turn = np.radians(r.uniform(-62, 26))         # the ear leans over to the right, some hang
            d = np.array([np.cos(turn) * .8, np.sin(turn) * .62 + .10, .30])
            d /= np.linalg.norm(d)
            o = np.array([x, h, zz + .05])
            L, s = r.uniform(.125, .165), unit(np.cross([0, .7, .7], d)) * .033
            e = np.array([o, o + d * L * .40 - s, o + d * L * .40 + s, o + d * L, o + d * L * .5 + [0, .012, .016]])
            t = r.uniform(-.12, .12)
            p.add(e, (-.2, .85, .5), ramp(EARS, np.array([.30, .52, .98, .70, .86]) + t), [(0, 1, 4), (0, 4, 2), (1, 3, 4), (4, 3, 2)])
            p.add([o + d * L * .8 - s * .5, o + d * L * .8 + s * .5, o + d * L * 1.75 + [0, -.012, 0]], (0, .9, .4), EARS[2], [(0, 1, 2)])
    p.calm(m, .35)
    m = p.mark()
    sheaf(p, .56, .135, 14, 5)
    p.calm(m, .55)
    p.move(m, turn=(0, -34, 0)).move(m, (-.52, .01, .30), (-14, 0, 0))
    # the bundle of sticks, lying, tied twice
    m = p.mark()
    k = 0
    for ring, count in ((.0, 1), (.092, 6), (.178, 11)):
        for i in range(count):
            a = i * 6.283 / count + ring * 5
            y, z = .235 + ring * np.sin(a), ring * np.cos(a)
            if np.sin(a) < -.35 and ring or np.cos(a) < -.6:
                continue
            L = .50 + r.uniform(-.05, .06)
            dx = r.uniform(-.05, .05)
            tone = (OLD, T('B39A74'), T('857A6E'))[k % 3]
            p.rope([(-L + dx, y, z, .044), (L + dx, y + r.uniform(-.01, .01), z + r.uniform(-.01, .01), .044)], .044, tone, 5, 2., twist=False)
            if ring > .1:
                e = np.array([0, np.sin(a), np.cos(a)])
                for t in np.arange(-.42, .44, .12 if k % 2 else .14):
                    if abs(abs(t) - .26) < .05:
                        continue
                    c = np.array([t + dx, y, z]) + e * .045
                    s = np.cross([1, 0, 0], e) * .034
                    p.stroke(np.array([c - s, c + e * .002, c + s]), e, .026, DARK_S, .002, bow=.2)
            k += 1
    for x in (-.26, .26):
        p.lathe([(.222, x - .028, tint(BONE_S, -.5)), (.236, x, BONE_S), (.222, x + .028, tint(BONE_S, -.3))], 13, (0, .235, 0), (0, 0, 90))
    p.move(m, (.58, -.01, .36), (-9, 0, 0))
    # one stick set in the ground by the sheaf
    p.plank((-.16, .23, .34), (.040, .27, .022), (-12, 0, 5), T('B39A74'), .010, .5, '-y', 0)
    R = turned(-12, 0, 5)
    for i in range(6):
        c = np.array([-.16, .23, .34]) + R @ [0, .21 - i * .058, .024]
        p.stroke(np.array([c - R[:, 0] * .042, c, c + R[:, 0] * .042]), R[:, 2], .022, DARK_S, .002, bow=.2)
    return p.done()


def stones():
    """Three low headstones, each with four plain pale strokes. An old thin sheaf lies before the middle one."""
    p = Piece('sentenced', 'SentencedStones', 53, sides=EVE)
    for i, (x, z, w, h, lean, yaw) in enumerate(((-.86, .02, .25, .60, -4, 7), (.0, -.10, .21, .50, 5, -3), (.80, .04, .27, .58, -6, -9))):
        m = p.mark()
        c = Clay(.034, .012, (.006, 3.4, i + 2))
        c.block((0, h * .30, 0), (w, h * .36, .080), .028)
        c.limb((0, h * .62, -.052), (0, h * .62, .052), w * .985, w * .985, .012).cut((0, 0, .078), (0, 0, 1), .02).cut((0, 0, -.078), (0, 0, -1), .02)
        if i == 1:
            c.cut((w * .80, h * .98, 0), (1, .9, .3), .02)
        if i == 2:
            c.cut((-w * .7, h * 1.02, 0), (-1, 1.3, 0), .02)
        c.block((0, .02, 0), (w * 1.18, .045, .13), .02)
        c.build()
        p.clay(c, 170, lambda v, n, c=c, i=i, h=h: ramp(SLATES, c.tone(v, n, i, .42, .20, .46, .14, .10, 4.) + .10 * (v[:, 1] / h - .5)))
        for k in range(4):      # the strokes: shallow, pale, rubbed by fingers
            xx = (k - 1.5) * w * .34
            top, low = h * (.80 - .03 * abs(k - 1.5)), h * (.46 + .02 * (k % 2))
            lean_ = .008 * (-1) ** k
            q = np.array([(xx - .013 + lean_, top, .090), (xx + .013 + lean_, top - .008, .090), (xx + .015, (top + low) / 2, .090), (xx + .010 - lean_, low, .090), (xx - .010 - lean_, low + .008, .090), (xx - .015, (top + low) / 2, .090)])
            p.add(q, (0, .35, 1), np.stack([col('F6EFE0'), col('F6EFE0'), col(BONE_S), col('CFC6B8'), col('CFC6B8'), col(BONE_S)]), [(0, 1, 2), (0, 2, 5), (5, 2, 3), (5, 3, 4)])
        p.skin(c, lambda v, n, i=i: n[:, 1] - .80 + .45 * noise(v, 30 + i, 5., 2), 26, lambda v, n: ramp(T('8A9468'), .45 + .4 * n[:, 1]), .014, .006)
        p.move(m, (x, -.01, z), (yaw, -13, lean))
        # in front of it: turned earth
        p.pool(x + .01, z + .54, w * .92, .40, '66563A', 'A08E58', .012, 18, .07, i, rings=3, soft=.8)
        for k in range(5):
            s = -1 if k % 2 else 1
            tuft(p, x + s * (w + .07 + .05 * (k > 2)), z + .02 + .10 * (k - 1), .17 + .05 * (k % 3), 4, 300 + 10 * i + k, spread=.08, wide=.042)
    m = p.mark()
    sheaf(p, .50, .085, 9, 9, RED_S)
    p.calm(m, .5).move(m, (-.26, .11, .42), (0, 0, -90)).move(m, turn=(16, 0, 0), about=(.0, .06, .38))
    return p.done()


PIECES = (fence, harvest, stones)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
