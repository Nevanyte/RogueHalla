"""Scenery of dark rock and pale worn wood: a loaded handcart, someone's lunch on a stone, a counting stone with a bell.

    python3 art/scenery/fire.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, rgb, tint, turned, unit

GLOW = (1.14, 1.18, 1.14)
T = lambda c, **k: tones('fire', c, **k)
BONE_E, DARK_E, HOT = THINGS['fire']
CHALK = 'F0EADB'
ROCKS = T('4C6382', deep=.8, high=.45)
IRON = T('66727F', deep=.85, high=.5)
COPPER = T('C98A52', deep=.7, high=.9)
PALE = T('C9BAA0', deep=.75, high=.6)
WOOD = T('8E6E54')
CORD = np.stack([col(LEATHER), col('E0C29A')])


def lump(p, at, size, seed, triangles=40, tones=ROCKS, seam=False, chisel=7):
    """One broken rock with crisp faces. seam: a thin line of light where it split."""
    r = np.random.RandomState(seed)
    size = np.broadcast_to(np.asarray(size, float), 3)
    at = np.asarray(at, float)
    c = Clay(max(.02, size.max() / 9), .02)
    c.block(at, size, size.min() * .18, (r.uniform(0, 90), r.uniform(-12, 12), r.uniform(-12, 12)))
    for _ in range(chisel):
        n = unit(r.normal(size=3) + [0, .5, 0])
        c.cut(at + n * size * r.uniform(.62, .90), n, .012)
    c.build()
    p.clay(c, triangles, lambda v, n: ramp(tones, c.tone(v, n, seed, .42, .20, .42, .16, .10, 4.)))
    if seam:
        a = r.uniform(0, 3.14)
        q = np.array([at + [np.cos(a) * size[0] * t, size[1] * 1.2, np.sin(a) * size[2] * t + .25 * size[2] * np.sin(t * 3)] for t in (-.75, -.3, .2, .7)])
        p.line(c, q, size.max() * .16, LIGHT, .008, .5, 6)
        p.line(c, q, size.max() * .06, 'FFF3B0', .012, .5, 6)
    return c


def wheel(p, x, y, z, r, side):
    """A solid wheel of boards, no spokes."""
    m = p.mark()
    p.lathe([(0, 0, PALE[1]), (r * .86, 0, PALE[2]), (r * .86, 0, IRON[1]), (r, .004, IRON[2]), (r, .05, IRON[1]), (r * .8, .05, IRON[1])], 14, seam=.22)
    for k in (-.42, .0, .42):
        w = r * .84 * np.sqrt(1 - k * k)
        p.stroke(np.array([(-w, -.006, k * r), (0, -.006, k * r + .004), (w, -.006, k * r)]), (0, -1, 0), .018, WOOD[0], bow=.15)
    for k in (-.5, .5):
        w = r * .80 * np.sqrt(1 - k * k)
        q = np.array([(k * r - .028, -.012, -w), (k * r + .028, -.012, -w), (k * r + .028, -.012, w), (k * r - .028, -.012, w)])
        p.add(q, (0, -1, 0), ramp(PALE, np.array([.55, .75, .60, .80])), [(0, 1, 2), (0, 2, 3)])
    p.lathe([(.060, 0, IRON[1]), (.052, -.035, IRON[2]), (.022, -.045, IRON[3]), (0, -.045, IRON[3])], 8)
    p.move(m, turn=(0, -90 * side, 0))
    p.move(m, (x, y, z))


def cart():
    """A handcart of pale boards, its shafts on the ground, heaped with split rock. A mended shaft, a jacket, two ruts behind it."""
    p = Piece('fire', 'FireCart', 41, sides=GLOW)
    r = np.random.RandomState(6)
    for z in (-.40, .40):       # ruts
        p.strip([(x, z + .03 * np.sin(x * 2.3)) for x in np.linspace(-.2, 1.7, 8)], .15, '3C4A5E', '536170')
    m = p.mark()
    B = .285                    # height of the floor
    p.plank((0, B, 0), (.50, .025, .29), None, PALE, .014, .5, '-y +y', 0)
    p.add([(-.48, B + .027, -.27), (.48, B + .027, -.27), (.48, B + .027, .27), (-.48, B + .027, .27)], (0, 1, 0), '4C423E', [(0, 2, 1), (0, 3, 2)])
    for s in (-1, 1):           # two boards on each side, never quite level
        p.plank((.0, B + .055, s * .305), (.54, .046, .022), (0, 0, .6 * s), PALE, .012, .7, '-y', 2)
        p.plank((-.02, B + .150, s * .312), (.53, .044, .022), (0, 0, -1.4), PALE, .012, .7, '-y', 2)
        for x in (-.40, .36):
            p.plank((x, B + .09, s * .345), (.030, .125, .016), (0, 0, 2 * s), WOOD, .008, .6, '-y', 0)
    p.plank((.52, B + .095, 0), (.020, .085, .29), None, PALE, .012, .7, '-y', 1)
    p.plank((-.53, B + .06, 0), (.020, .05, .29), None, PALE, .012, .7, '-y', 1)
    for z in (-.22, .22):       # shafts down to the ground
        p.rope([(.30, B - .03, z, .026), (-.60, B - .02, z, .028), (-1.22, .20, z * 1.05, .026)], .026, PALE, 6, .45, twist=False)
    p.rope([(-.98, .226, .228, .040), (-.86, .238, .227, .044), (-.72, .252, .225, .040)], .04, CORD, 7, .035)
    # the load
    for i, (x, y, z, s, glow) in enumerate(((-.26, .375, -.10, .150, 0), (.02, .39, .06, .160, 1), (.30, .375, -.08, .145, 0), (-.30, .36, .16, .10, 0), (.31, .37, .17, .11, 1), (.04, .37, -.20, .11, 0), (-.11, .475, -.07, .085, 0))):
        lump(p, (x, y, z), (s, s * .78, s * .92), 60 + i, 44 if s > .14 else 30, T('6A839C', high=.45) if i % 2 else ROCKS, glow)
    # a jacket thrown over the side
    def jacket(u, v):
        a = np.interp(v, [0, .30, .45, 1], [0, .15, .24, .42])
        x = -.32 + u * .36 + .03 * np.sin(v * 5)
        out = ease(.25, .5, v)
        return np.stack([x + (u - .5) * .10 * v, B + .225 - .02 * v - .26 * ease(.40, 1., v) + .010 * np.sin(u * 9), .20 + .165 * ease(0, .45, v) + .015 * np.sin(u * 8 + v * 3)], -1)
    p.sheet(jacket, 5, 6, lambda u, v, n: ramp(T('D9793C', deep=.65, high=.6), .44 + .20 * np.sin(u * 9 + v * 2) + .25 * n[:, 1] + .1 * v))
    p.stroke(np.array([jacket(np.array(u), np.array(.97)) + [0, 0, .012] for u in (.04, .35, .65, .96)]), (0, .2, 1), .03, BONE_E, bow=.3)
    p.rope([(-.42, .515, -.23, .017), (.05, .515, -.15, .017), (.46, .50, -.05, .018)], .017, PALE, 6, .45, twist=False)      # the shovel on top
    p.plank((-.43, .515, -.23), (.016, .015, .06), (12, 0, 0), PALE, .006, .4, '-y', 0)
    p.sheet(lambda u, v: np.stack([.44 + v * .27, .490 - .03 * v + .035 * (2 * u - 1) ** 2, -.05 + .055 * v + (u - .5) * .22 * (1 - .8 * v ** 4)], -1), 4, 4, lambda u, v, n: ramp(IRON, .46 + .42 * v + .2 * (2 * u - 1) ** 2))
    p.move(m, turn=(0, 0, 3.5), about=(.06, .27, 0))
    for s in (-1, 1):
        wheel(p, .08, .262, s * .425, .262, s)
    for i, (x, z, s) in enumerate(((.92, .16, .07), (1.22, -.22, .05), (-.55, .62, .055), (.62, .62, .045))):      # loose stones
        lump(p, (x, s * .5, z), (s, s * .7, s), 80 + i, 20)
    return p.done()


def lunch():
    """A flat stone laid as a table: a checked cloth, bread with a bite out of it, an onion, a mug. A lunch tin on the seat beside it, gloves on the ground."""
    p = Piece('fire', 'FireLunch', 42, sides=GLOW)
    p.pool(.02, .30, 1.0, .40, '48566A', '53616F', .010, 30, .10, 4)
    t = Clay(.05, .03, (.010, 3., 2))
    t.block((.12, .10, -.04), (.56, .17, .36), .05, (6, 0, 1))
    for n, d in (((1, .3, .5), .52), ((-1, .4, .6), .50), ((.8, .2, -1), .50), ((-.7, .5, -1), .48), ((.1, .6, 1), .315)):
        n = unit(np.array(n, float))
        t.cut(np.array([.12, .10, -.04]) + n * d * np.array([1., .5, .72]), n, .02)
    t.build()
    p.clay(t, 130, lambda v, n: ramp(ROCKS, t.tone(v, n, 1, .44, .22, .36, .12, .10, 3.)))
    top = .272
    cream, blue = col('F3EAD6'), col('B4583A')

    def cloth(u, v):
        x, z = -.30 + u * .80 + .05 * v, -.29 + v * .50 - .05 * u
        over = ease(.80, 1., v)
        return np.stack([x + .012 * np.sin(v * 8), top + .010 * np.sin(u * 11 + v * 3) * (1 - over) + .006 - .13 * over, z + .07 * over + .012 * np.sin(u * 14) * over], -1)
    p.sheet(cloth, 10, 8, lambda u, v, n: np.where(((np.floor(u * 10) % 2 + np.floor(v * 8) % 2) == 2)[:, None], blue, np.where(((np.floor(u * 10) % 2 + np.floor(v * 8) % 2) == 1)[:, None], mix(cream, blue, .42 * np.ones(len(u))), cream)), crisp=True)
    # bread: a round loaf, one bite gone, a slice in front
    b = Clay(.022, .02, (.005, 7., 3))
    b.ball((-.06, top + .05, -.12), (.155, .095, .115), None, (18, 0, 0)).ball((.115, top + .085, -.055), .062, .008, sign=-1).ball((.10, top + .06, -.12), .05, .008, sign=-1)
    b.build()
    p.clay(b, 130, lambda v, n: mix(ramp(T('D9A060', deep=.65), b.tone(v, n, 1, .40)), col('FFF0C9'), ease(.0, .012, .078 - np.minimum(np.linalg.norm(v - [.115, top + .085, -.055], axis=1), np.linalg.norm(v - [.10, top + .06, -.12], axis=1) + .012))))
    for k in (-.05, .0, .05):
        q = np.array([(-.12 + k * 1.2, top + .3, -.20), (-.10 + k * 1.2, top + .3, -.12), (-.10 + k * 1.2, top + .3, -.05)])
        q[:, 1] = top + .13
        p.line(b, q, .018, 'F9DFA8', .006)
    p.lathe([(.075, 0, 'B9773E'), (.085, .012, 'E2AE6C'), (.078, .028, 'B9773E'), (.070, .029, 'FFF0C9'), (0, .030, 'FFF8E0')], 11, (.10, top + .012, .06), (0, 0, 3), squash=.8)
    # onion and mug
    o = Clay(.018, .015)
    o.ball((-.22, top + .045, .06), (.052, .046, .052)).limb((-.22, top + .08, .06), (-.205, top + .125, .055), .014, .006)
    p.clay(o, 50, lambda v, n: ramp(T('E9DCC6', deep=.6), o.tone(v, n, 1, .45)))
    p.lathe([(.058, 0, tint('8FA3B4', -.4)), (.062, .015, '8FA3B4'), (.062, .115, 'B4C3CC'), (.066, .128, BONE_E), (.056, .130, BONE_E), (.054, .095, '3A2A28'), (0, .095, '5A3A30')], 11, (.34, top + .01, -.10))
    p.rope([(.40, top + .10, -.09), (.445, top + .09, -.075), (.445, top + .045, -.075), (.40, top + .035, -.09)], .011, IRON[1:], 5, .03, caps=False, twist=False)
    # the seat with a cap, gloves on the ground
    lump(p, (-.80, .09, .12), (.25, .15, .21), 91, 80, ROCKS, False, 6)
    tin = '9FB2BF'                # a dented lunch tin with a wire handle
    p.lathe([(.105, .215, tint(tin, -.5)), (.115, .235, tint(tin, -.2)), (.112, .345, tin), (.112, .345, HOT), (.112, .365, HOT), (.118, .368, tint(tin, .6)), (.118, .385, tint(tin, .2)), (.080, .408, tint(tin, .5)), (.026, .414, tint(tin, .2)), (.022, .435, DARK_E), (0, .438, DARK_E)], 12, (-.80, 0, .08), (0, 0, 3))
    p.rope([(-.915, .33, .10, .009), (-.93, .27, .22, .009), (-.80, .245, .275, .009), (-.67, .27, .22, .009), (-.685, .33, .10, .009)], .009, IRON[1:], 4, .07, twist=False)
    for x, z, a in ((-1.00, .42, 28), (-.80, .50, 8)):         # work gloves, one on its back
        m = p.mark()
        g = Clay(.020, .018)
        g.block((0, .028, 0), (.050, .018, .060), .020).block((.0, .028, -.115), (.058, .022, .034), .012)
        for q, L in ((-.036, .075), (-.012, .092), (.012, .090), (.036, .072)):
            g.limb((q, .028, .05), (q * 1.35, .026, .05 + L), .0165, .0135, .006)
        g.limb((.045, .028, -.03), (.105, .026, .035), .020, .016)
        p.clay(g, 74, lambda v, n, g=g: mix(ramp(T(LEATHER, high=.75), g.tone(v, n, 1, .56, .2, .4)), col(BONE_E), ease(-.08, -.085, v[:, 2])))
        p.move(m, (x, 0, z), (a, 0, 0))
    # the shovel, laid down
    p.rope([(-.60, .035, .62, .019), (.10, .05, .56, .019), (.62, .045, .50, .018)], .019, PALE, 6, .5, twist=False)
    p.plank((-.63, .04, .625), (.018, .016, .065), (-5, 0, 0), PALE, .006, .4, '-y', 0)
    p.sheet(lambda u, v: np.stack([.60 + v * .30, .035 + .045 * (2 * u - 1) ** 2 + .02 * np.sin(v * 3), .50 - .04 * v + (u - .5) * .24 * (1 - .8 * v ** 4)], -1), 4, 5, lambda u, v, n: ramp(IRON, .42 + .40 * v + .25 * (2 * u - 1) ** 2))
    p.stroke(np.array([(.62, .060, .500), (.70, .062, .49), (.80, .058, .475)]), (0, 1, 0), .02, BONE_E, bow=.4)
    return p.done()


def tally():
    """A tall flat rock with rows of chalk strokes, neat at the top and uneven at the bottom, and a bell on a bracket."""
    p = Piece('fire', 'FireTally', 43, True, GLOW)
    r = np.random.RandomState(9)
    m = p.mark()
    c = Clay(.055, .03, (.012, 2.2, 3))
    c.block((0, .76, 0), (.86, .86, .22), .05)
    for n, at in (((-1, .9, .1), (-.62, 1.40, 0)), ((1, 1.3, .0), (.50, 1.50, 0)), ((-1, .1, .5), (-.82, .6, .1)), ((1, .15, .5), (.83, .7, .1)), ((0, 1, .8), (0, 1.55, .14)), ((.5, -.1, 1), (.72, .3, .22))):
        c.cut(at, n, .02)
    c.build()
    p.clay(c, 200, lambda v, n: ramp(T('3E516E', deep=.7, high=.5), c.tone(v, n, 1, .40, .20, .40, .12, .10, 1.8) + .06 * (v[:, 1] - .8)))
    for q in ([(-.75, .9, .2), (-.5, .75, .24), (-.45, .5, .24)], [(.6, 1.2, .24), (.55, 1.0, .24), (.72, .8, .24)], [(.2, .25, .24), (.05, .15, .24), (.0, .0, .24)]):
        p.line(c, q, .03, tint(ROCK_E, -.9), .008)
    # the strokes: groups of four with one across
    y = 1.36
    for row in range(7):
        x = -.60 + (.10 if row == 0 else 0) + r.uniform(-.02, .02)
        messy = row / 6.
        end = .56 - (.10 if row == 0 else 0) if row < 6 else .02
        h = .145 - .02 * messy
        while x < end:
            y0 = y - .012 * messy * (x + .6) * 8 + r.uniform(-.012, .012) * (1 + messy * 2)
            for k in range(4):
                lean = r.uniform(-.012, .012) + messy * r.uniform(-.045, .012)
                hh = h * r.uniform(.85, 1.1) * (1 - .25 * messy * r.rand())
                xx = x + k * .040
                p.stroke(np.array([(xx + lean, y0 + hh / 2, .226), (xx, y0, .228), (xx - lean, y0 - hh / 2, .226)]), (0, 0, 1), .020, tint(CHALK, -.10 * messy * r.rand()), .004, bow=.2)
            if row < 6:
                p.stroke(np.array([(x - .028, y0 - h * .30, .230), (x + .06, y0, .232), (x + .148, y0 + h * .28, .230)]), (0, 0, 1), .018, CHALK, .005, bow=.3)
            x += .235 + r.uniform(-.006, .02)
        y -= .185
    p.move(m, (-.28, 0, -.10), (4, -9, 0), (0, 0, 0))
    # post, bracket and bell
    X, Z = 1.12, .14
    p.plank((X, .80, Z), (.062, .82, .062), (5, 0, 1), PALE, .018, .6, '-y', 3)
    p.plank((X - .16, 1.50, Z), (.30, .045, .045), (3, 0, -2), PALE, .014, .5, '', 1)
    p.plank((X - .13, 1.32, Z), (.20, .030, .030), (3, 0, 40), PALE, .010, .5, '', 0)
    bx = X - .34
    p.lathe([(.020, 1.39, IRON[1]), (.020, 1.46, IRON[2])], 6, (bx, 0, Z))
    q = ramp(T('DDA05A', deep=.6, high=.9), np.array([.30, .55, .72, .88, 1., 1., .15]))
    m = p.mark()
    p.lathe([(.0, 1.395, q[4]), (.055, 1.385, q[3]), (.085, 1.34, q[2]), (.098, 1.24, q[1]), (.125, 1.16, q[2]), (.168, 1.115, q[4]), (.168, 1.095, q[5]), (.135, 1.10, q[0]), (.0, 1.16, DARK_E)], 13, (bx, 0, Z))
    p.lathe([(.100, 1.225, q[4]), (.106, 1.215, q[4]), (.112, 1.205, q[1])], 13, (bx, 0, Z))
    p.stroke(np.array([(bx - .035, 1.36, Z + .10), (bx - .045, 1.26, Z + .115), (bx - .06, 1.15, Z + .145)]), (0, .3, 1), .035, 'FFE2AE', .004)
    p.calm(m, .5)
    p.lathe([(.030, 1.10, IRON[1]), (.040, 1.06, IRON[2]), (.0, 1.03, IRON[1])], 7, (bx, 0, Z + .02))
    p.rope([(bx + .02, 1.08, Z + .05, .011), (bx + .14, .92, Z + .08, .011), (X - .07, .96, Z + .09, .011), (X - .03, .80, Z + .085, .011), (X - .05, .62, Z + .09, .011)], .011, CORD, 5, .10)      # its cord, hung on the post
    # worn ground in front, the chalk, stones round the foot
    p.pool(-.22, .54, .66, .26, '7C8A96', '5F6E7C', .010, 30, .10, 1)
    p.foot(-.36, .52, 92, '46546A', .25, .018).foot(-.12, .50, 86, '46546A', .25, .018, True)
    p.lathe([(.022, 0, CHALK), (.024, .07, 'FFFFFF'), (0, .072, 'FFFFFF')], 6, (.20, .02, .40), (30, 0, 90))
    for i, (x, z, s) in enumerate(((-1.10, .12, .16), (-.86, .30, .09), (.56, .20, .10), (1.30, .22, .10), (.94, .30, .07))):
        lump(p, (x, s * .45, z), (s, s * .7, s * .9), 100 + i, 28)
    return p.done()


PIECES = (cart, lunch, tally)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
