"""Snow and ice scenery: standing figures of snow, a roped lane with numbers, a stool with a coat on it.

    python3 art/scenery/frost.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, unit

COLD = (1.32, 1.18, 1.05)       # upright faces stand in blue light here
T = lambda c, **k: tones('frost', c, **k)
BONE_F, DARK_F, WARM_F = THINGS['frost']
SNOWS = T(SNOW, deep=.62, mid=.26)
WOOD = T('8E7264')
CORD = np.stack([toward('frost', WARM_F, -.35), toward('frost', 'E2B79C', .3)])


def snowed(p, c, seed, triangles=90, level=.45, lift=.045):
    """A coat of snow on everything that looks up."""
    p.skin(c, lambda v, n: n[:, 1] - level + .16 * noise(v, seed, 5., 2), triangles, lambda v, n: ramp(SNOWS, .52 + .34 * n[:, 1] + .22 * c.crest(v)[1]), lift, .012)


def digits(p, text, at, turn, size, colour, width=.03):
    """Numbers as brush strokes on a small board. at: the middle of its face."""
    from shape import turned
    S = {'1': [[(-.2, .6), (.1, 1), (.1, 0)]], '4': [[(.15, 1), (-.4, .35), (.45, .35)], [(.2, .7), (.2, 0)]], '7': [[(-.4, 1), (.4, 1), (-.05, 0)]],
         '2': [[(-.38, .8), (0, 1), (.36, .72), (-.35, 0), (.42, 0)]], '3': [[(-.35, .95), (.3, .85), (-.05, .55), (.38, .25), (-.35, .03)]],
         '5': [[(.35, 1), (-.28, 1), (-.3, .58), (.36, .4), (.1, .0), (-.36, .1)]], '6': [[(.25, 1), (-.32, .4), (0, 0), (.34, .25), (0, .5), (-.3, .3)]],
         '8': [[(.25, .8), (0, 1), (-.27, .78), (.32, .25), (0, 0), (-.34, .22), (.25, .8)]], '9': [[(.3, .7), (0, .5), (-.3, .75), (0, 1), (.3, .75), (.1, 0)]],
         '0': [[(0, 1), (-.33, .6), (-.25, .1), (.1, 0), (.34, .4), (.22, .9), (0, 1)]]}
    R = turned(*turn)
    for i, ch in enumerate(text):
        for line in S[ch]:
            q = np.array([((x + (i - (len(text) - 1) / 2) * 1.15) * size * .62, (y - .5) * size, 0) for x, y in line])
            t = np.linspace(0, len(q) - 1, 2 * len(q) - 1)
            q = np.column_stack([np.interp(t, np.arange(len(q)), q[:, a]) for a in range(3)])
            p.stroke(q @ R.T + at, R[:, 2], width, colour, .006, .7, .2)


def tag(p, at, turn, text, wide=.15, high=.12, snow=True):
    from shape import turned
    R = turned(*turn)
    p.plank(at, (wide, high, .018), turn, T('FBF3E6', deep=.6), .014, .5, '-z', 0)
    digits(p, text, np.asarray(at) + R @ [0, -.004, .019], turn, high * 1.3, SHADOW, .034)
    if snow:
        c = Clay(.022, .03)
        c.limb(np.asarray(at) + R @ [-wide * .8, high * 1.02, 0], np.asarray(at) + R @ [wide * .75, high * 1.0, 0], .034, .026)
        p.clay(c, 40, lambda v, n: ramp(SNOWS, .55 + .4 * n[:, 1]))


def figures():
    """Four people of snow and ice, one behind the other, bent against the cold. The last one is a child."""
    p = Piece('frost', 'FrostFigures', 11, True, COLD)
    people = (  # x, z, height, stoop, coat, scarf, load
        (1.36, .02, 1.50, .10, '46608F', WARM_F, 'bag'),
        (.46, -.06, 1.24, .25, 'B07C6C', BONE_F, 'stick'),
        (-.50, .05, 1.56, .08, DARK_F, 'D9906E', 'hand'),
        (-1.10, .14, .90, .05, ICE, WARM_F, ''))
    for i, (x, z, H, lean, coat, wrap, load) in enumerate(people):
        s = H / 1.5
        b = Clay(.040, .09 * s, (.008, 3.4, 20 + i))
        hip, chest, head = np.array([x - lean * .2, .55 * s, z]), np.array([x + lean * .45, 1.0 * s, z]), np.array([x + lean * 1.05 + .07 * s, 1.30 * s, z + .02])
        b.limb((x - .02, -.05, z), hip, .31 * s, .25 * s).limb(hip, chest, .25 * s, .205 * s)
        b.limb(chest + [0, .0, -.13 * s], chest + [0, 0, .13 * s], .15 * s, .15 * s)
        for d in (-1, 1):       # arms folded into the sleeves, held in front
            e = chest + np.array([.10 * s, -.24 * s, d * .22 * s])
            b.limb(chest + [0, .03 * s, d * .19 * s], e, .095 * s, .085 * s, .03)
            b.limb(e, chest + np.array([.28 * s, -.23 * s, d * .05 * s]), .085 * s, .075 * s, .03)
        if load == 'hand':
            b.limb(chest + [-.04, -.12, .20], (-.86, .58, .17), .085, .06, .04)
        b.build()
        coats = T(coat, high=.45)

        def paint(v, n, b=b, coats=coats, s=s, i=i):
            t = b.tone(v, n, i, .42, .16, .26, .20, .07) + .10 * np.clip((v[:, 1] - .5 * s), -.5, .5)
            c = ramp(coats, t)
            return mix(c, ramp(SNOWS, t + .15), ease(.30, .02, v[:, 1] + .12 * noise(v, i, 6., 2)) * .9)     # frozen to the ground
        p.clay(b, 132 if H > 1 else 92, paint)
        snowed(p, b, 30 + i, 46 if H > 1 else 30, .50, .05)
        for k, (dx, dz) in enumerate(((.12, .24), (-.12, .25), (.22, .12))):     # folds of the coat
            if i == 3 and k:
                break
            q = [(x + dx * s * .9, .62 * s, z + dz * s * .9), (x + dx * s * 1.15, .34 * s, z + dz * s * 1.2), (x + dx * s * 1.25, .12 * s, z + dz * s * 1.3)]
            p.line(b, q, .05 * s, mix(coats[0], coats[1], .4) if k != 1 else mix(coats[2], coats[3], .6), .014)
        if load == 'bag':       # a bundle on the back, tied over the shoulder
            c = Clay(.045, .05, (.012, 4., 7))
            c.ball(chest + [-.27, -.10, .02], (.20, .26, .23)).ball(chest + [-.24, .18, .02], (.09, .07, .09))
            c.build()
            p.clay(c, 74, lambda v, n: ramp(T('8F6E5E'), c.tone(v, n, 5, .50)))
            snowed(p, c, 77, 26, .45, .04)
            p.line(c, chest + np.array([[-.10, .10, .20], [-.28, .05, .24], [-.42, -.10, .16]]), .03, WARM_F)
        # head: a hood or a cap, turned to the ground, no face
        h = Clay(.034, .05 * s)
        h.ball(head, (.165 * s, .175 * s, .155 * s))
        if i in (0, 3):
            h.ball(head + [-.05 * s, .10 * s, 0], (.17 * s, .13 * s, .165 * s))
        else:
            h.limb(head + [-.02, .03, 0], head + [-.16 * s, .13 * s, 0], .175 * s, .08 * s)
        h.cut(head + np.array([.115, -.02, 0]) * s, (1, -.45, 0), .03)
        h.build()
        p.clay(h, 56, lambda v, n, h=h, coats=coats: mix(ramp(coats, h.tone(v, n, 3, .48)), col('33507F'), ease(.45, .8, n[:, 0] - .3 * n[:, 1]) * .8))
        snowed(p, h, 50 + i, 26, .44, .045)
        # a scarf: the one warm spot
        w = Clay(.032, .025)
        q = head + np.array([-.045, -.165, 0]) * s
        for a in np.arange(6) * np.pi / 3:
            w.limb(q + np.array([np.cos(a) * .15, .02 * np.sin(a * 2), np.sin(a) * .165]) * s, q + np.array([np.cos(a + 1.05) * .15, .02 * np.sin(a * 2 + 2.1), np.sin(a + 1.05) * .165]) * s, .06 * s)
        w.limb(q + np.array([.06, -.02, .16]) * s, q + np.array([.06, -.36, .245]) * s, .06 * s, .055 * s)
        p.clay(w, 50, lambda v, n, w=w, wrap=wrap: ramp(T(wrap, deep=.6, mid=.2), w.tone(v, n, 1, .56)))
        if load == 'stick':
            p.rope([(x + .44, 0, z + .18), (x + .42, .45, z + .15), (x + .39, .84, z + .09)], .028, WOOD, 5, .42, twist=False)
    # the drift that has grown round their feet
    p.mound([(x - .06, z, r * 1.25, r * 1.0, .12) for x, z, r in ((1.38, .05, .42), (.46, -.02, .44), (-.48, .08, .45), (-1.10, .16, .34), (-.05, -.10, .36), (.92, -.06, .34))], 120,
            lambda v, n: ramp(SNOWS, .60 + .22 * n[:, 1] + .9 * v[:, 1]), .055, .2)
    return p.done()


def lane():
    """A trodden strip with a slack rope beside it, and numbers on sticks."""
    p = Piece('frost', 'FrostLane', 12, sides=COLD)
    r = np.random.RandomState(4)
    # packed snow: a long blue-grey strip, darkest in the middle, its ends brushed out
    n = 25
    xs = np.linspace(-1.85, 1.85, n)
    mid = .06 * np.sin(xs * 1.7)
    jag = lambda k: .03 * np.sin(xs * 5.1 + k) + r.uniform(-.03, .03, n)
    end = (np.clip((1.85 - np.abs(xs)) / .62, .0, 1) ** .4) * (.96 + .04 * np.cos(np.arange(n) * np.pi))
    rows = [(-.42, 'C9DDF1', jag(0)), (-.25, 'A3C3E4', jag(1) * .6), (.0, '98BADF', 0 * xs), (.25, 'A3C3E4', jag(2) * .6), (.42, 'C9DDF1', jag(3))]
    m = len(rows)
    V = np.stack([np.column_stack([xs, np.full(n, .012), mid + (b + j) * end]) for b, _, j in rows], 1).reshape(-1, 3)
    C = np.tile(np.stack([col(c) for _, c, _ in rows]), (n, 1)) * (1 + .03 * np.sin(np.arange(m * n) * 2.3))[:, None]
    C = mix(C, col('D2E4F5'), np.repeat(1 - ease(.0, .75, 1.85 - np.abs(xs)), m) * .9)
    F = [(m * i + j, m * i + j + 1, m * i + j + 1 + m) for i in range(n - 1) for j in range(m - 1)] + [(m * i + j, m * i + j + 1 + m, m * i + j + m) for i in range(n - 1) for j in range(m - 1)]
    p.add(V, (0, 1, 0), C.clip(0, 1), F)
    x, k = -1.5, 0
    while x < 1.55:
        p.foot(x, .06 * np.sin(x * 1.7) + (.12 if k % 2 else -.12) + r.uniform(-.03, .03), r.uniform(-9, 9), '5B86BE' if k % 3 else '6F98CB', .27, .02, k % 2 == 0)
        x += r.uniform(.23, .28)
        k += 1
    p.mound(((-1.12, -.62, .55, .20, .12), (-.55, -.60, .42, .14, .06), (.50, -.62, .52, .19, .11), (1.15, -.58, .50, .15, .07), (-.80, .62, .55, .16, .07), (.55, .64, .60, .17, .08)), 170,
            lambda v, n: ramp(SNOWS, .60 + .22 * n[:, 1] + .9 * v[:, 1]))
    # two posts, a slack rope, old snow on both
    for x, h, lean in ((-1.2, .57, -5), (.55, .54, 7)):
        p.plank((x, h / 2 - .02, -.55), (.055, h / 2, .055), (12, 0, lean), WOOD, .018, .6, '-y', 3)
        for q in (.40, .36):
            y = q
            p.lathe([(.082, y - .018, WARM_F), (.088, y, 'EBC7AC'), (.082, y + .018, WARM_F)], 8, (x - np.radians(lean) * (y - .27), 0, -.55))
        c = Clay(.024, .03)
        c.ball((x - np.radians(lean) * h * .5, h - .005, -.55), (.090, .05, .090))
        p.clay(c, 40, lambda v, n: ramp(SNOWS, .50 + .45 * n[:, 1]))
    top = np.array([[-1.13, .38, -.49], [-.80, .22, -.45], [-.35, .125, -.43], [.10, .19, -.45], [.48, .37, -.49]])
    p.rope(top, .032, CORD, 5, .125)
    p.rope([(.60, .37, -.49), (.74, .20, -.43), (.95, .04, -.35), (1.22, .035, -.42), (1.45, .035, -.33)], .032, CORD, 5, .14)
    for x, y in ((-.62, .15), (-.2, .115), (.24, .235)):     # icicles
        p.lathe([(.0, -.10, 'C4E4F4'), (.022, 0, 'F3FAFD')], 4, (x, y + .01, -.44))
    for x, z, h, t, yaw in ((-1.45, .60, .42, '41', 9), (-.12, .63, .46, '42', -7), (1.2, .59, .40, '43', 6)):
        p.plank((x, h * .4, z - .02), (.024, h * .42, .02), (yaw, 0, 3 if x < 0 else -4), WOOD, .008, .5, '-y -z', 0)
        tag(p, (x, h, z), (yaw, -14, 3 if x < 0 else -4), t, .17, .12)
    return p.done()


def place():
    """A stool with a coat over it and a cap on top, boots beside it, a number leaning on it. Snow has begun to settle."""
    p = Piece('frost', 'FrostPlace', 13, sides=COLD)
    p.pool(.02, .10, 1.0, .62, 'AFCBE8', 'C6DCF1', .010, 26, .10, 1)       # swept clear once
    for a in (25, 145, 265):
        x, z = .19 * np.cos(np.radians(a)), .19 * np.sin(np.radians(a))
        p.rope([(x * 1.5, 0, z * 1.5), (x * .8, .30, z * .8)], .036, WOOD, 6, .4, twist=False)
    p.lathe([(.26, .275, tint('8E7264', -.4)), (.285, .29, '8E7264'), (.285, .335, tint('8E7264', .6)), (.26, .35, tint('8E7264', .3))], 14)
    # the coat: laid over the seat, the front hem and both sleeves hanging
    c = Clay(.027, .035, (.006, 5., 3))
    c.block((.0, .355, -.01), (.285, .03, .245), .03).block((.0, .25, .235), (.205, .13, .030), .03, (0, -9, 0))
    c.block((-.02, .23, -.265), (.25, .15, .035), .03, (0, 12, 0)).limb((-.13, .40, -.17), (.13, .40, -.17), .045, .045, .03)
    for s in (-1, 1):
        c.limb((s * .24, .375, .02), (s * .345, .27, .08), .075, .075, .03).limb((s * .345, .27, .08), (s * .40, .09, .15), .076, .068, .02)
    c.build()
    coat = T(WARM_F, deep=.6, mid=.22, high=.55)
    p.clay(c, 290, lambda v, n: ramp(coat, c.tone(v, n, 2, .56, .12, .30, .14, .05, 5.)))
    p.skin(c, lambda v, n: n[:, 1] - .72 + .35 * noise(v, 8, 5., 2) + 1.1 * ease(-.02, -.22, v[:, 0] + .4 * v[:, 2]) - .55, 60, lambda v, n: ramp(SNOWS, .62 + .35 * n[:, 1]), .036, .010)
    fold = tint(WARM_F, -.62)
    for q in ([(.0, .40, -.10), (.0, .40, .20), (.0, .30, .27), (.0, .13, .26)], [(.36, .27, .15), (.39, .19, .20), (.41, .12, .23)], [(-.36, .27, .15), (-.39, .19, .20), (-.41, .12, .23)], [(.12, .34, .26), (.13, .25, .27), (.12, .15, .27)]):
        p.line(c, q, .024, fold, .012, n=6)
    for s in (-1, 1):
        p.line(c, [(s * .33, .115, .17), (s * .40, .115, .23), (s * .47, .115, .17)], .04, tint(WARM_F, .7), .014)
    p.line(c, [(-.19, .145, .27), (0, .135, .27), (.19, .145, .27)], .028, tint(WARM_F, .5), .014)
    for y in (.30, .21):
        p.lathe([(.022, 0, DARK_F), (.014, .012, DARK_F), (0, .014, DARK_F)], 6, (.04, y, .268), (0, 86, 0))
    # knitted cap on top
    k = Clay(.022, .02)
    k.ball((.0, .455, -.03), (.145, .105, .14)).ball((.012, .562, -.033), .046, .010)
    k.cut((0, .445, 0), (0, -1, 0), .01)
    k.build()
    p.clay(k, 130, lambda v, n: np.where((v[:, 1] > .535)[:, None], ramp(T(BONE_F), k.tone(v, n, 1, .6)), ramp(T('3C5488', high=.4), k.tone(v, n, 1, .44) + .13 * np.sign(np.sin(np.arctan2(v[:, 2] + .03, v[:, 0]) * 8)))))
    p.lathe([(.150, .417, tint(BONE_F, -.2)), (.166, .435, tint(BONE_F, .5)), (.164, .468, tint(BONE_F, .5)), (.145, .480, tint(BONE_F, -.2))], 14, (0, 0, -.03), squash=.96)
    # boots, side by side, toes to the front
    for x, yaw in ((-.70, 9), (-.50, -6)):
        b = Clay(.026, .025)
        b.limb((x, .06, .16), (x + np.radians(yaw) * .25, .055, .40), .072, .066).limb((x, .06, .15), (x, .27, .135), .076, .086, .02)
        b.ball((x, .335, .135), (.062, .09, .062), .01, sign=-1)
        b.build()
        p.clay(b, 116, lambda v, n, b=b: mix(ramp(T('6B4A44'), b.tone(v, n, 1, .42) - .6 * ease(.30, .24, v[:, 1]) * (n[:, 1] > .5) * (np.abs(v[:, 2] - .135) < .05)), col(BONE_F), ease(.265, .285, v[:, 1]) * .9))
        p.line(b, [(x - .07, .125, .21), (x, .14, .24), (x + .07, .125, .21)], .02, DARK_F, .008)
        c2 = Clay(.024, .03)
        c2.ball((x + np.radians(yaw) * .2, .125, .34), (.056, .026, .07))
        p.clay(c2, 22, lambda v, n: ramp(SNOWS, .55 + .4 * n[:, 1]))
    tag(p, (.66, .235, .02), (-20, -15, 7), '7', .145, .165)
    p.plank((.675, .05, .01), (.022, .10, .018), (-20, -15, 7), WOOD, .008, .5, '-y -z', 0)
    # small drifts on the weather side
    p.mound(((-.42, -.42, .58, .24, .11), (.28, -.44, .44, .20, .08), (.82, -.16, .26, .20, .07)), 96, lambda v, n: ramp(SNOWS, .60 + .22 * n[:, 1] + .9 * v[:, 1]))
    return p.done()


PIECES = (figures, lane, place)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
