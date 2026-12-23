"""Scenery of dark rock and old wood: a broken handcart with slag, a meal on a flat stone, a tally stone with a shift bell.

    python3 art/scenery/fire.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, turned, unit, worn

GLOW = (1.12, 1.06, 1.0)
T = lambda c, **k: tones('fire', c, **k)
BONE_E, DARK_E, HOT = THINGS['fire']
OAK = '75604F'
IRON = np.stack([col('15141A'), col('2A2B33'), col('454852'), col('8A8580')])
SLAG = np.stack([col('1A191F'), col('33343D'), col('555560'), col('A08474')])
TOP = np.stack([col('4B4E59'), col('6E7079'), col('8F8D8E'), col('B7A999')])
DUST = ('474C58', '58606C')


def rock(p, at, size, seed, triangles=40, tone=SLAG, chisel=7, seam=0., ink=0):
    """A broken rock with large plain faces. seam: width of a thin glowing split."""
    r = np.random.RandomState(seed)
    size = np.broadcast_to(np.asarray(size, float), 3)
    at = np.asarray(at, float)
    c = Clay(max(.02, size.max() / 9), .015)
    c.block(at, size * .97, size.min() * .42, (r.uniform(0, 90), r.uniform(-10, 10), r.uniform(-10, 10)))
    for _ in range(chisel):
        n = unit(r.normal(size=3) + [0, .5, 0])
        c.cut(at + n * size * r.uniform(.68, .90), n, size.max() * .16)
    c.build()
    p.clay(c, triangles, lambda v, n: ramp(tone, .42 + .46 * p.light(n) + .10 * c.crest(v)[0] + .05 * noise(v, seed, 2., 1)))
    if seam:
        a = r.uniform(.2, 1.2)
        q = np.array([at + [np.cos(a) * size[0] * t, size[1] * 1.2, np.sin(a) * size[2] * t + .22 * size[2] * np.sin(t * 3)] for t in (-.75, -.3, .2, .7)])
        p.ink_on(c, q, seam * 2.6, seed, dry=2)
        p.ink_on(c, q, seam, seed + 1, colour=LIGHT, dry=0, lift=.016)
    for k in range(ink):
        a = .9 + k * .8
        p.ink_on(c, [at + [np.cos(a) * size[0] * 1.1, size[1] * .7, np.sin(a) * size[2] * 1.1], at + [np.cos(a + .2) * size[0] * 1.2, -size[1] * .6, np.sin(a + .2) * size[2] * 1.2]], size.max() * .22, seed + 5 + k)
    return c


def wheel(p, x, y, z, r, tilt=0.):
    """A solid wheel of three boards in an iron tyre, seen from its outer side. No spokes."""
    m = p.mark()
    wood = T(OAK)
    n = 18
    a = np.arange(n) * 2 * np.pi / n
    ring = lambda q, zz: np.column_stack([np.cos(a) * q, np.sin(a) * q, np.full(n, zz)])
    V = np.vstack([ring(r, -.03), ring(r, .03), ring(r * .88, .034), ring(r * .88, .022)])
    out = np.column_stack([np.cos(a), np.sin(a), 0 * a])
    N = np.vstack([out, unit(out + [0, 0, .7]), np.tile([0, 0, 1.], (2 * n, 1))])
    p.add(V, N, ramp(IRON, .40 + .5 * p.light(N)), [q for k in range(3) for j in range(n) for q in ((k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n), (k * n + j, (k + 1) * n + (j + 1) % n, (k + 1) * n + j))])
    F = np.vstack([[0, 0, .022], ring(r * .88, .022)])
    p.add(F, (0, 0, 1), ramp(wood, .42 + .30 * F[:, 1] / r), [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)])
    p.plank((0, r * .42, .034), (r * .66, .026, .012), None, wood, .004, .1, '-z', 0)
    p.plank((0, -r * .42, .034), (r * .66, .026, .012), None, wood, .004, .1, '-z', 0)
    p.loft([(0, 0, 0, .055, .055), (0, .045, 0, .048, .048), (0, .06, 0, .024, .024)], 8, lambda v, n: ramp(IRON, .45 + .4 * p.light(n @ turned(0, 90, 0).T)))
    p.move(len(p.v) - 2, turn=(0, 90, 0)).move(len(p.v) - 2, (0, 0, .03))
    p.move(m, turn=(0, tilt, 0)).move(m, (x, y, z))


def cart():
    """An old handcart set down on its shafts, heaped with dark slag; a thin light shows in two of the stones. One shaft is mended with cord."""
    p = Piece('fire', 'FireCart', 41, sides=GLOW)
    for k, z in enumerate((-.34, .42)):
        p.drag((.05, z), (1.75, z + .02), .11, '333843', DUST[1], k, .012, 3)
    wood = T(OAK)
    B, m = .27, p.mark()
    p.plank((0, B, 0), (.56, .022, .28), None, wood, .006, .1, '-y', 0)
    for s in (-1, 1):
        for k in range(2):
            p.plank((0, B + .060 + k * .092, s * .29), (.58, .043, .016), None, wood, .005, .08, '-y', 0)
        for x in (-.42, .42):
            p.plank((x, B + .10, s * .316), (.028, .125, .012), None, wood, .004, .08, '-y', 0)
    for x in (-.575, .575):
        p.plank((x, B + .075, 0), (.016, .075, .28), None, wood, .005, .08, '-y', 0)
    z = .307
    p.ink([(-.54, B + .106, z), (-.1, B + .107, z), (.50, B + .106, z)], (0, 0, 1), .020, 1, dry=3)          # the seam between the boards
    p.ink([(.52, B + .165, z), (.15, B + .150, z), (-.20, B + .155, z)], (0, 0, 1), .024, 2, dry=3)
    p.ink([(-.36, B + .045, z), (-.1, B + .055, z), (.16, B + .045, z)], (0, 0, 1), .022, 3, dry=3)
    for s in (-1, 1):
        p.rope([(.45, B - .035, s * .20, .024), (-.60, B - .04, s * .20, .024), (-1.42, .05, s * .20, .020)], .024, wood, 6, .5, caps=True, twist=False)
    p.rope([(-1.06, .148, .20, .033), (-.98, .168, .20, .036), (-.88, .193, .20, .033)], .03, '3A2C24 8C7258', 6, .04)
    for i, (x, y, zz, s, glow) in enumerate(((-.30, .37, -.10, .155, 0), (.03, .39, .04, .175, .016), (.34, .37, -.09, .150, 0), (-.33, .35, .14, .105, 0), (.34, .355, .14, .115, .013), (.06, .36, -.17, .12, 0))):
        rock(p, (x, y, zz), (s, s * .72, s * .9), 60 + i, 54, chisel=5, seam=glow)
    for s in (1, -1):
        wheel(p, .10, .30, s * .375, .30)
    for i, (x, zz, s) in enumerate(((1.02, .18, .06), (1.40, -.10, .045), (-.62, .60, .05))):
        rock(p, (x, s * .5, zz), (s, s * .7, s), 80 + i, 18)
    return p.done()


def meal():
    """A flat stone with a grey cloth, the end of a loaf and a tin cup. A shovel lies in front of it, its handle worn pale."""
    p = Piece('fire', 'FireMeal', 42, sides=GLOW)
    p.drag((-.85, .34), (1.05, .40), .30, *DUST, 1)
    p.drag((-.6, .52), (1.2, .55), .16, '3B414D', DUST[1], 2, .013)
    top, thick = .235, .20
    m = p.mark()         # a flat slab on two stones
    O = np.array([(-.50, -.16), (-.36, -.27), (.10, -.29), (.50, -.22), (.56, .02), (.42, .22), (-.05, .27), (-.44, .19), (-.54, .02)])
    p.slab(worn(O), thick, lambda v, n: ramp(TOP, .56 + .16 * noise(v, 2, 2.4, 2) + .30 * v[:, 1]), .045, lambda v, n: ramp(SLAG, .42 + .44 * p.light(n @ turned(0, -90, 0).T)))
    p.move(m, turn=(0, -90, 0)).move(m, (.03, top - thick / 2, -.05))
    for k, (x0, x1, z) in enumerate(((-.30, -.20, .225), (.20, .13, .205), (.44, .47, .12))):
        p.crack((x0, top - .02, z), (x1, .02, z + .012), (0, .1, 1), .045, 40 + k, fork=k < 2, lift=.012)

    def cloth(u, v):
        x, z = -.26 + u * .50 + .05 * v, -.24 + v * .44 - .03 * u
        over = ease(.72, 1., v)
        return np.stack([x, top + .010 + .008 * np.sin(u * 9 + v * 4) * (1 - over) - .115 * over, z + .02 * over + .014 * np.sin(u * 12) * over], -1)
    grey = np.stack([col('34302F'), col('5E5650'), col('8C8174'), col('C9B8A0')])
    p.sheet(cloth, 8, 8, lambda u, v, n: ramp(grey, .42 + .42 * p.light(n) - .1 * ease(.7, 1., v)))
    f = lambda u, v: cloth(np.array(u), np.array(v)) + [0, .008, .010]
    p.ink([f(.30, .05), f(.33, .4), f(.30, .72)], (0, 1, 0), .016, 11, dry=2)
    p.ink([f(.62, .70), f(.64, .85), f(.62, .99)], (0, .4, 1), .026, 12, dry=2)
    p.ink([f(.20, .74), f(.21, .88), f(.20, .99)], (0, .4, 1), .020, 13, dry=2)
    b = Clay(.018, .02, (.004, 8., 3))          # the loaf, cut straight across
    b.ball((-.04, top + .040, -.07), (.120, .062, .075), None, (14, 0, 0)).cut((.035, top + .04, -.05), (1, 0, .30), .004)
    b.build()
    crust = np.stack([col('241A17'), col('46362D'), col('6E594A'), col('A08B72')])
    inside = lambda v: ease(.012, .0, np.abs((v - [.035, top + .04, -.05]) @ unit(np.array([1, 0, .30]))))
    p.clay(b, 84, lambda v, n: mix(ramp(crust, .44 + .42 * p.light(n)), col('B9AC96'), inside(v)))
    p.ink_on(b, [(-.10, top + .11, -.10), (-.06, top + .12, -.05), (-.05, top + .08, .02)], .020, 14, dry=2, lift=.006)
    p.lathe([(.040, 0, IRON[1]), (.042, .012, IRON[2]), (.042, .085, IRON[2]), (.045, .092, IRON[3]), (.038, .093, IRON[2]), (.036, .06, IRON[0]), (0, .06, '241A18')], 10, (.24, top + .008, -.12))
    p.rope([(.280, top + .075, -.115), (.312, top + .062, -.108), (.310, top + .035, -.108), (.280, top + .026, -.115)], .007, IRON, 4, .03, caps=False, twist=False)
    # the shovel
    wood = T('8C7460')
    p.rope([(-.78, .036, .44, .018), (-.1, .042, .44, .018), (.34, .046, .44, .019)], .018, wood, 6, .5, twist=False)
    p.plank((-.80, .036, .44), (.014, .014, .062), None, wood, .004, .1, '-y', 0)
    p.sheet(lambda u, v: np.stack([.34 + v * .30, .048 + .022 * (2 * u - 1) ** 2 - .034 * v, .44 + (u - .5) * .22 * (1 - .75 * np.clip(v - .55, 0, 1) ** 1.5 * 3.3)], -1), 4, 5, lambda u, v, n: ramp(IRON, .40 + .40 * p.light(n) + .30 * ease(.75, 1., v)))
    p.ink([(.36, .056, .44), (.46, .052, .442), (.56, .040, .44)], (0, 1, 0), .026, 20, dry=2)
    p.ink([(-.60, .055, .452), (-.30, .058, .452), (.05, .060, .452)], (0, 1, .4), .011, 21, dry=2)
    return p.done()


def tally():
    """A straight slab of basalt with rows of small chalk strokes, and a plain bell set in a squat trestle."""
    p = Piece('fire', 'FireTally', 43, True, GLOW)
    r = np.random.RandomState(9)
    m = p.mark()
    stone = '666A77'
    face = lambda v, n: p.wash(stone, v, n, .30, 1.7, .46, .50)
    rim = lambda v, n: ramp(SLAG, .46 + .50 * p.light(n))
    p.slab(worn([(.40, -.06), (1.02, -.06), (.98, .42), (.86, .78), (.62, .92), (.42, .80)]), .24, face, .045, rim)        # a lower piece split off beside it
    p.move(m, (.0, 0, -.12), (-10, 0, 0))
    p.slab(worn([(-.74, -.08), (.68, -.08), (.70, .52), (.60, 1.22), (.34, 1.46), (-.18, 1.84), (-.44, 1.76), (-.66, 1.30), (-.77, .62)]), .22, face, .045, rim)
    f = .113
    p.crack((.42, 1.38, f), (.56, .52, f), (0, 0, 1), .075, 1)
    p.crack((.26, -.02, f), (.12, .30, f), (0, 0, 1), .055, 2)
    p.crack((-.74, .62, f), (-.60, .16, f), (0, 0, 1), .050, 3)
    p.crack((-.24, 1.80, f), (-.32, 1.50, f), (0, 0, 1), .045, 4, fork=False)
    y = 1.33
    for row in range(8):
        late = row / 7
        x, end = -.56, (.34 if row < 7 else -.20)
        h = .098
        while x < end:
            for k in range(4):
                xx, yy = x + k * .027, y + r.uniform(-.004, .004)
                p.stroke(np.array([(xx + .003, yy + h / 2, f), (xx, yy, f), (xx - .003, yy - h / 2 * r.uniform(.85, 1.), f)]), (0, 0, 1), .013, mix(col('C9BFB0'), col('8D8A8C'), .5 * late * r.rand()), .004, .003, .3)
            if row < 7:
                p.stroke(np.array([(x - .016, y - h * .26, f), (x + .041, y, f), (x + .098, y + h * .26, f)]), (0, 0, 1), .012, 'B9AFA2', .006, .002, .3)
            x += .165
        y -= .138
    p.move(m, (-.38, 0, -.14), (3, -4, 0))
    # a squat trestle that the bell fills from side to side
    wood = T(OAK)
    X, Z = 1.20, .16
    for x in (X - .31, X + .31):
        p.plank((x, .50, Z), (.045, .52, .060), None, wood, .010, .12, '-y', 0)
        p.plank((x, .035, Z), (.055, .035, .24), None, wood, .010, .12, '-y', 0)
        p.ink([(x + .024, .98, Z + .061), (x + .020, .55, Z + .062), (x + .026, .10, Z + .061)], (0, 0, 1), .034, int(x * 10), dry=3)
    p.plank((X, .99, Z), (.40, .040, .050), None, wood, .010, .12, '-y', 0)
    p.ink([(X - .34, .976, Z + .051), (X, .973, Z + .051), (X + .32, .979, Z + .051)], (0, 0, 1), .028, 31, dry=3)
    bell = np.stack([col('1C1613'), col('453A31'), col('8A745A'), col('D6B689')])
    q = lambda t: ramp(bell, np.array([t]))[0]
    p.lathe([(0, .47, DARK_E), (.185, .425, DARK_E), (.200, .425, q(.8)), (.200, .450, q(1.)), (.168, .500, q(.78)), (.138, .580, q(.60)), (.124, .700, q(.56)), (.118, .820, q(.66)), (.098, .890, q(.84)), (.050, .925, q(.95)), (.026, .95, q(.5))], 14, (X, 0, Z))
    p.ink([(X + .060, .86, Z + .092), (X + .068, .70, Z + .106), (X + .092, .52, Z + .140)], (.5, .1, 1), .044, 32, dry=3)
    for y, rr in ((.800, .122), (.555, .148)):
        th = np.linspace(-1.1, 1.1, 5)
        N = np.column_stack([np.sin(th), 0 * th + .1, np.cos(th)])
        p.ink(np.column_stack([X + rr * np.sin(th), np.full(5, y), Z + rr * np.cos(th)]), N, .014, 33, dry=0)
    p.drag((-1.1, .42), (.75, .47), .30, *DUST, 5)
    p.drag((-.8, .30), (.95, .32), .14, '333843', DUST[0], 6, .013)
    p.lathe([(.014, 0, 'C9BFB0'), (.014, .055, 'DCD2C2'), (0, .056, 'DCD2C2')], 6, (-.02, .018, .36), (30, 0, 90))
    for i, (x, z, s) in enumerate(((-1.22, .06, .14), (-1.02, .26, .07), (.44, .16, .08))):
        rock(p, (x, s * .45, z), (s, s * .7, s * .9), 100 + i, 40, chisel=4)
    return p.done()


PIECES = (cart, meal, tally)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
