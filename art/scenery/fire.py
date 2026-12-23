"""Scenery of dark rock and old wood: a handcart with slag, a meal on a flat stone, a tally stone with a shift bell, spades in a row,
a slag heap, a ramp, a row of small lanterns, a bench with a water barrel, a stone hut, a forge with bellows.

    python3 art/scenery/fire.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from built import laid
from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, turned, unit, worn
from wild import boots

GLOW = (1.12, 1.06, 1.0)
T = lambda c, **k: tones('fire', c, **k)
BONE_E, DARK_E, HOT = THINGS['fire']
OAK = '75604F'
IRON = np.stack([col('15141A'), col('2A2B33'), col('454852'), col('8A8580')])
TIN = np.stack([col('23242C'), col('4A4B52'), col('77757A'), col('ABA39A')])
SLAG = np.stack([col('1A191F'), col('33343D'), col('555560'), col('A08474')])
GLIMMER = np.stack([col('8A5A1C'), col('D08F22'), col('F2B92E'), col('F8D878')])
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
    B = .27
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
    p.rope([(-1.06, .148, .20, .033), (-.98, .168, .20, .036), (-.88, .193, .20, .033)], .03, '3A2C24 8C7258', 5, .05)
    for i, (x, y, zz, s, glow) in enumerate(((-.30, .37, -.10, .155, 0), (.03, .39, .04, .175, .016), (.34, .37, -.09, .150, 0), (-.33, .35, .14, .105, 0), (.34, .355, .14, .115, .013), (.06, .36, -.17, .12, 0))):
        rock(p, (x, y, zz), (s, s * .72, s * .9), 60 + i, 54, chisel=5, seam=glow)
    for s in (1, -1):
        wheel(p, .10, .30, s * .375, .30)
    for i, (x, zz, s) in enumerate(((1.02, .18, .06), (1.40, -.10, .045), (-.62, .60, .05))):
        rock(p, (x, s * .5, zz), (s, s * .7, s), 80 + i, 18)
    return p.done()


def shovel(p, x, z, L, yaw, seed):
    """A wooden spade lying on its back: blade and handle from one piece of ash, an iron edge nailed round the blade, a short bar as a grip."""
    m, wood = p.mark(), T('8C7460')
    e = -.26 - L
    p.rope([(0, .034, -.24, .022), (.005, .028, -.26 - L * .5, .019), (0, .028, e, .018)], .018, wood, 6, .5, caps=False, twist=False)
    p.rope([(-.075, .028, e - .008, .017), (0, .030, e - .004, .019), (.075, .028, e - .008, .017)], .017, wood, 5, .08, twist=False)
    w = lambda v: .118 - .018 * v
    blade = lambda u, v: np.stack([(2 * u - 1) * w(v), .018 + .022 * (2 * u - 1) ** 2 + .010 * (1 - v), -.27 + v * .25], -1)
    p.sheet(blade, 4, 3, lambda u, v, n: ramp(wood, .40 + .22 * p.light(n) + .05 * noise(np.column_stack([u * 3, v, v]), seed, 3., 1)))
    # the iron: a band down both sides and across the front, thin and bright where it cuts
    q = [(-1.0, .42), (-1.04, 1.02), (-.86, 1.34), (0, 1.42), (.86, 1.34), (1.04, 1.02), (1.0, .42)]
    r = [(-.80, .42), (-.78, .90), (-.55, 1.02), (0, 1.06), (.55, 1.02), (.78, .90), (.80, .42)]
    at = lambda k: np.array([k[0] * w(min(k[1], 1)), .024 + .022 * k[0] ** 2, -.27 + k[1] * .25])
    V = np.array([at(k) for k in q] + [at(k) + [0, .006, 0] for k in r])
    p.add(V, (0, 1, .15), ramp(IRON, np.r_[np.array([.5, .7, .98, 1., .98, .7, .5]), np.full(7, .40)]), [f for j in range(6) for f in ((j, j + 1, j + 8), (j, j + 8, j + 7))])
    p.ink([(.0, .044, -.26), (.002, .038, -.16), (.0, .030, -.06)], (0, 1, 0), .030, seed, dry=3)
    p.ink([(.014, .048, -.34), (.014, .044, -.26 - L * .4), (.012, .044, e + .06)], (.3, 1, 0), .013, seed + 1, dry=2)
    p.ink([(-.006, .048, -.26 - L * .30), (-.004, .048, -.26 - L * .42), (-.006, .048, -.26 - L * .55)], (-.2, 1, 0), .020, seed + 2, wood[3], wood[2], 2)          # worn by hands
    p.move(m, (x, 0, z), (yaw, 0, 0))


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
    shovel(p, .62, .46, .78, 88, 20)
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


HIDE = np.stack([col('2A1C17'), col('563A29'), col('8A5A38'), col('C79264')])


def tools():
    """Wooden spades with iron edges, laid side by side on the ground, handles worn pale. One place is free. A leather cap lies beside the last."""
    p = Piece('fire', 'FireShovels', 44, sides=GLOW)
    p.drag((-1.25, .60), (1.3, .66), .24, *DUST, 1)
    p.drag((-1.0, .38), (1.25, .42), .16, '3B414D', DUST[0], 2, .010)
    for k, (L, yaw, dz) in enumerate(((.92, 2, .0), (.86, -2, .02), (0, 0, 0), (.95, 1, -.02), (.88, 3, .01))):
        x = -.84 + k * .42
        if L:
            shovel(p, x, .36 + dz, L, yaw, 50 + 5 * k)
        else:          # the mark it has left in the dust
            p.shape(np.array([(x - .112, .09), (x + .112, .09), (x + .108, .34), (x + .085, .42), (x, .44), (x - .085, .42), (x - .108, .34)]), '2C313B', .017)
            for z0, z1 in ((-.10, -.34), (-.46, -.62)):
                p.ink([(x, .017, z0), (x + .003, .017, z1)], (0, 1, 0), .036, 9, '333946', '3F4653', 2)
    c = Clay(.020, .03)          # the cap
    o = np.array([1.12, .030, -.34])
    c.ball(o + [0, .03, 0], (.135, .090, .125)).block(o + [.02, -.002, .125], (.115, .014, .075), .013, (6, -6, 0), .012).cut((0, .010, 0), (0, -1, 0), .01)
    p.clay(c, 130, lambda v, n: ramp(HIDE * .62, .42 + .46 * p.light(n) + .14 * c.crest(v)[0]))
    p.ink_on(c, [o + [-.12, .03, .07], o + [.02, .032, .115], o + [.13, .03, .06]], .018, 40, dry=0)
    p.ink_on(c, [o + [.0, .12, .10], o + [.0, .14, .0], o + [.0, .12, -.10]], .014, 41, dry=0)
    for i, (x, z, s) in enumerate(((-1.24, .22, .075), (1.26, .10, .065), (.12, .66, .045))):
        rock(p, (x, s * .45, z), (s, s * .7, s * .9), 110 + i, 32, chisel=4)
    return p.done()


def heap():
    """A slag heap: loose grit tipped in two loads, coarse bits rolled to its foot, a tipped basket beside it. A few small bits still shine."""
    p = Piece('fire', 'FireHeap', 45, sides=GLOW)
    p.drag((-1.5, .72), (1.3, .78), .30, *DUST, 1)
    p.drag((-1.1, .60), (1.6, .63), .16, '333843', DUST[0], 2, .013)
    r = np.random.RandomState(12)

    def tip(x, z):
        """Height of the heap: a big load with a small one beside it, sides at the slope loose stone lies at, a flat run-out."""
        big = .66 - .74 * np.sqrt(((x + .34) * .88) ** 2 + (z * 1.16) ** 2 + .022)
        small = .42 - .66 * np.sqrt(((x - .52) * .95) ** 2 + ((z - .10) * 1.12) ** 2 + .014)
        h = np.maximum(big, small)
        h = .5 * (h + np.sqrt(h * h + .0030))
        return np.minimum(h, .575) - .022

    def ground(u, v):
        a, q = u * 2 * np.pi, .02 + .98 * v
        wide = np.where(np.cos(a) > 0, 1.52, .98) * (1 + .05 * np.sin(a * 5 + 1) + .04 * np.sin(a * 9))
        x, z = -.34 + np.cos(a) * q * wide, np.sin(a) * q * .80 * (1 + .05 * np.sin(a * 7))
        q3 = np.stack([x, 0 * x, z], -1).reshape(-1, 3)
        slid = .040 * noise(q3, 5, 4.5, 2).reshape(np.shape(x)) + .014 * np.sin(a * 7 + .8) * np.sin(np.pi * np.clip(q * 1.2, 0, 1))          # loose, and here and there it slid
        slid = slid * np.clip(q * 4, 0, 1)
        return np.stack([x, np.maximum(tip(x, z) + slid, .004), z], -1)

    def grit(u, v, n):
        a = u * 2 * np.pi
        run = .05 * np.sin(a * 7 + .8) + .04 * np.sin(a * 15 + 2.)
        return ramp(SLAG, .26 + .62 * p.light(n) + run * (v > .1) + .16 * r.uniform(-.5, .5, len(u)) - .10 * (v > .85))
    p.sheet(ground, 32, 8, grit, flip=True)
    u = np.arange(16) / 16
    p.add(ground(u, 0 * u), (-.2, 1, 0), ramp(SLAG, np.full(16, .74)), [(0, k + 1, k) for k in range(1, 15)])          # its blunt top
    on = lambda x, z: tip(np.array([x]), np.array([z]))[0]
    for i in range(14):          # coarse bits roll to the foot
        a = -.45 + i * .285
        q, s = r.uniform(.74, 1.02), r.uniform(.040, .085)
        x, z = -.34 + np.cos(a) * q * (1.45 if np.cos(a) > 0 else .95), np.sin(a) * q * .78
        rock(p, (x, max(on(x, z), 0) + s * .22, z), (s, s * .70, s * .9), 140 + i, 16, chisel=3)
    for x, z, s in ((-.52, .34, .034), (.06, .50, .042), (.60, .44, .028)):          # a few small bits that still shine
        rock(p, (x, max(on(x, z), 0) + s * .5, z), (s, s * .8, s * .9), 160, 14, tone=GLIMMER, chisel=3)
    # the basket: woven splints, a rope handle, some grit still in it
    m = p.mark()
    weave = lambda k: ramp(HIDE, np.array([(.34, .60, .42, .66, .46, .70, .82)[k]]))[0]
    p.lathe([(.120, 0, weave(0)), (.150, .05, weave(1)), (.165, .10, weave(2)), (.180, .15, weave(3)), (.192, .20, weave(4)), (.202, .25, weave(5)), (.212, .275, weave(6)), (.190, .275, weave(4)), (.160, .12, '241A17'), (0, .10, '241A17')], 11)
    for k in range(9):
        a = .35 + k * .36
        q = [(np.cos(a) * rr, y, np.sin(a) * rr) for rr, y in ((.205, .255), (.172, .12), (.128, .01))]
        p.ink(q, (np.cos(a), 0, np.sin(a)), .020, 60 + k, dry=2)
    for s in (-1, 1):
        p.rope([(-.07, .262, s * .200), (-.05, .34, s * .215), (.05, .34, s * .215), (.07, .262, s * .200)], .013, HIDE, 5, .06, caps=False)
    p.move(m, turn=(0, 0, -74)).move(m, (1.30, .175, .16), (-26, 0, 0))
    for i in range(9):          # loose bits at the foot
        a = -.3 + i * .44
        s = r.uniform(.035, .072)
        rock(p, (-.24 + np.cos(a) * 1.12 * r.uniform(.95, 1.1), s * .42, .06 + np.sin(a) * .60 * r.uniform(.95, 1.15)), (s, s * .7, s * .9), 140 + i, 20, chisel=3)
    return p.done()


def slope():
    """A plank ramp up to a low stone ledge. Wheels have worn one pale track into the boards; small slag lies along its side."""
    p = Piece('fire', 'FireRamp', 46, sides=GLOW)
    p.drag((-1.95, .10), (.2, .14), .40, *DUST, 1)
    p.drag((-2.1, .0), (-.9, .02), .16, '333843', DUST[0], 2, .013)
    p.drag((-1.3, .58), (1.3, .62), .18, '3B414D', DUST[1], 3, .012)
    c = Clay(.045, .04, (.012, 2.2, 4))          # the ledge
    c.block((1.16, .19, 0), (.48, .26, .52), .06, (3, 0, 0)).block((1.40, .10, .44), (.26, .20, .20), .06, (-12, 0, 0))
    for n, d in (((.6, .8, .6), .50), ((.2, .9, .9), .56), ((1, .3, .5), .52)):
        c.cut(np.array([1.18, .19, .0]) + unit(np.array(n)) * [d, .28, d], n, .06)
    c.build()
    p.clay(c, 150, lambda v, n: ramp(SLAG, .42 + .46 * p.light(n) + .16 * c.crest(v)[0] + .06 * noise(v, 3, 2., 1)))
    p.ink_on(c, [(.86, .30, .56), (.90, .06, .58)], .050, 4, dry=3)
    p.ink_on(c, [(1.12, .36, .54), (1.16, .18, .56)], .034, 5, dry=3)
    wood, m = T(OAK), p.mark()
    a = np.degrees(np.arctan2(.40, 2.12))
    for k, z in enumerate((-.27, .0, .27)):
        p.plank((.02 * (k - 1), 0, z), (1.12, .022, .128), (0, 0, 0), wood * (1., .94, 1.04)[k], .008, .15, '-y', 0)
        p.ink([(-1.0 + .1 * k, .024, z - .05), (-.3, .024, z - .045), (.6, .024, z - .05)][::(-1) ** k], (0, 1, 0), .020, 10 + k, dry=4)
        p.ink([(-1.08, .004, z + .129), (0, .002, z + .129), (1.0, .004, z + .129)], (0, 0, 1), .022, 14 + k, dry=3)
    for x in (-.86, -.43, .0, .43, .86):          # cross strips for the feet
        p.plank((x, .032, 0), (.022, .012, .39), (1.5, 0, 0), wood, .005, .12, '-y', 0)
    for z in (-.13, .13):
        for x0, x1 in ((-1.05, -.45), (-.40, .40), (.45, 1.08)):
            p.ink([(x0, .025, z), ((x0 + x1) / 2, .025, z), (x1, .025, z)], (0, 1, 0), .070, int(20 + z * 100 + x0 * 10), wood[2] * .5 + wood[3] * .5, wood[2], 5, .002, soft_in=True)
    p.move(m, turn=(0, 0, a)).move(m, (-.34, .225, -.02))
    for x, h in ((.36, .325), (-.38, .185)):          # trestle under it
        for z in (-.36, .32):
            p.plank((x, h / 2, z), (.034, h / 2, .034), None, wood, .008, .12, '-y', 0)
        p.plank((x, h - .02, -.02), (.034, .030, .42), None, wood, .008, .12, '-y', 0)
        p.ink([(x + .020, h * .95, .356), (x + .018, .02, .356)], (0, 0, 1), .028, int(x * 10) + 40, dry=2)
    for i, (x, z, s, glow) in enumerate(((-.06, .60, .085, .010), (-.24, .70, .060, 0), (.62, .66, .070, 0), (-1.08, .56, .055, 0))):
        rock(p, (x, s * .45, z), (s, s * .7, s * .9), 150 + i, 34, chisel=4, seam=glow)
    return p.done()


def lamps():
    """Places for six small lanterns of tin and horn on a low board across two stones. One lamp is lit; one place is empty and only its ring is left."""
    p = Piece('fire', 'FireLamps', 47, sides=GLOW)
    p.drag((-1.2, .34), (1.3, .40), .26, *DUST, 1)
    wood = T(OAK)
    for i, x in enumerate((-.80, .82)):
        rock(p, (x, .06, .0), (.20, .13, .18), 160 + i, 50, chisel=5)
    p.plank((0, .180, 0), (1.16, .024, .185), None, wood, .010, .12, '-y', 0)
    p.ink([(-1.12, .176, .187), (0, .172, .187), (1.1, .178, .187)], (0, 0, 1), .028, 3, dry=4)
    p.ink([(-1.05, .205, .12), (-.2, .205, .125), (.6, .205, .12)], (0, 1, 0), .016, 4, dry=3)
    p.ink([(1.05, .205, -.11), (.3, .205, -.105), (-.4, .205, -.11)], (0, 1, 0), .014, 5, dry=3)
    lit, gone, y0 = 3, 1, .204
    for k in range(6):
        x, z = -.95 + k * .38, .010 * (-1) ** k
        if k == gone:
            t = np.linspace(.3, 6.0, 9)
            p.ink(np.column_stack([x + np.cos(t) * .080, np.full(9, y0 + .002), z + np.sin(t) * .072]), (0, 1, 0), .018, 20, dry=0, steps=14)
            continue
        t = lambda j: TIN[j]
        m = p.mark()
        p.lathe([(.088, y0, t(1)), (.094, y0 + .012, t(2)), (.090, y0 + .030, t(3)), (.080, y0 + .034, t(1))], 8, (x, 0, z))
        c = p.mark()          # a sheet of horn, bent round, the candle behind it
        g = (col('D9842B'), col(LIGHT), col('FBE39C')) if k == lit else (col('6B5340'), col('A08462'), col('CDB48C'))
        p.lathe([(.076, y0 + .032, g[0]), (.077, y0 + .10, g[2]), (.076, y0 + .175, g[1])], 8, (x, 0, z), shade=.02 if k == lit else .24)
        p.calm(c, .0 if k == lit else .4)
        p.lathe([(.084, y0 + .172, t(1)), (.092, y0 + .178, t(3)), (.088, y0 + .192, t(2)), (.022, y0 + .268, t(3)), (.0, y0 + .274, t(2))], 8, (x, 0, z))          # the cone, open at the top
        for a in (.35, 1.57, 2.8):          # three tin ribs hold the horn
            cc, e = np.cos(a), np.sin(a)
            p.ink([(x + cc * .082, y0 + .178, z + e * .082), (x + cc * .083, y0 + .10, z + e * .083), (x + cc * .082, y0 + .026, z + e * .082)], (cc, .1, e), .016, 30 + k, TIN[1], dry=0, start=.9)
        for a in (.9, 2.1):          # holes for the smoke
            cc, e = np.cos(a), np.sin(a)
            p.ink([(x + cc * .064, y0 + .222, z + e * .064), (x + cc * .052, y0 + .238, z + e * .052), (x + cc * .042, y0 + .250, z + e * .042)], (cc * .7, .7, e * .7), .016, 40 + k, dry=0)
        t_ = np.linspace(-.6, np.pi + .6, 6)          # a ring to carry it by
        p.rope(np.column_stack([x + np.cos(t_) * .038, y0 + .298 + np.sin(t_) * .038, np.full(6, z)]), .007, TIN, 4, .05, caps=False, twist=False)
    x = -.95 + lit * .38
    m = p.mark()
    p.pool(x, .085, .25, .085, 'F0B46A', wood[2] * .8 + wood[1] * .2, y0 + .001, 16, .04, 1, rings=2)          # its light on the board and on the ground
    p.pool(x + .02, .40, .66, .17, '74604F', '474C58', .016, 18, .05, 2, rings=2)
    p.calm(m, .2)
    return p.done()


def bench():
    """A short bench with a folded apron and a pair of gloves on it, boots under it, and a water barrel with a dipper beside it."""
    p = Piece('fire', 'FireBench', 48, sides=GLOW)
    p.drag((-1.3, .42), (1.3, .48), .28, *DUST, 1)
    p.drag((-.9, .32), (.6, .34), .12, '333843', DUST[0], 2, .013)
    wood, x0 = T(OAK), -.42
    p.plank((x0, .345, 0), (.80, .030, .175), None, wood, .012, .12, '-y', 0)
    for x in (x0 - .60, x0 + .60):
        p.plank((x, .16, 0), (.034, .16, .15), None, wood, .010, .1, '-y', 0)
        p.ink([(x + .018, .30, .152), (x + .016, .16, .152), (x + .020, .02, .152)], (0, 0, 1), .034, int(x * 10) + 20, dry=2)
    p.ink([(x0 - .77, .338, .177), (x0, .333, .177), (x0 + .76, .340, .177)], (0, 0, 1), .026, 3, dry=4)
    p.ink([(x0 - .10, .377, .05), (x0 + .15, .377, .055), (x0 + .40, .377, .05)], (0, 1, 0), .15, 4, wood[2] * .6 + wood[3] * .4, wood[2], 5, .002, soft_in=True)
    c = Clay(.022, .03, (.005, 5., 2))          # the apron
    c.block((x0 - .44, .400, .0), (.20, .026, .13), .024, (4, 0, 0)).block((x0 - .45, .442, -.01), (.175, .022, .112), .020, (0, 0, 0), .012)
    p.clay(c, 110, lambda v, n: ramp(HIDE, .38 + .46 * p.light(n) + .18 * c.crest(v)[0]))
    p.ink([(x0 - .62, .422, .132), (x0 - .44, .424, .134), (x0 - .27, .421, .128)], (0, .2, 1), .016, 15, dry=0)
    p.rope([(x0 - .28, .450, .06), (x0 - .20, .428, .13), (x0 - .19, .385, .182), (x0 - .205, .27, .190)], .010, HIDE, 4, .06)          # its string
    grey = np.stack([col('241F1E'), col('4C443E'), col('7C7064'), col('B9A690')])
    for s in (-1, 1):          # gloves, one laid half over the other
        g = Clay(.014, .020)
        o = np.array([x0 + .30 + s * .055, .392 + .018 * (s > 0), .0 + .02 * s])
        g.block(o, (.046, .016, .055), .014).block(o + [0, .002, .085], (.052, .018, .034), .016, None, .010)
        for j in range(4):
            g.limb(o + [-.034 + j * .0225, 0, -.045], o + [-.040 + j * .027, -.004, -.108 + .010 * abs(j - 1.4)], .0135, .011, .008)
        g.limb(o + [-s * .040, 0, .020], o + [-s * .078, -.004, -.022], .0145, .012, .010)
        p.clay(g, 96, lambda v, n: ramp(grey, .46 + .44 * p.light(n) + .12 * g.crest(v)[0]))
    boots(p, (x0 + .22, .012, .20), -84, HIDE * .80, .20, 1.10, .080, 70)
    # the barrel
    X, Z = .82, -.02
    stave = lambda k: wood[1] + (wood[3] - wood[1]) * k
    p.lathe([(.205, 0, stave(.05)), (.232, .10, stave(.30)), (.246, .24, stave(.42)), (.240, .38, stave(.46)), (.216, .50, stave(.60)), (.214, .515, stave(.95)), (.186, .515, stave(.5)), (.180, .455, col('16242C')), (.180, .455, col('1F3A46')), (0, .455, col('3C6070'))], 16, (X, 0, Z), shade=.16)
    for y, rr in ((.085, .231), (.405, .239)):
        p.lathe([(rr + .004, y, IRON[1]), (rr + .010, y + .004, IRON[2]), (rr + .010, y + .040, IRON[2]), (rr + .002, y + .044, IRON[3])], 16, (X, 0, Z))
    for k in range(6):
        a = .25 + k * .52
        p.ink([(X + np.cos(a) * rr, y, Z + np.sin(a) * rr) for rr, y in ((.222, .500), (.248, .27), (.212, .02))], (np.cos(a), 0, np.sin(a)), .016 + .012 * (k % 2), 50 + k, dry=2)
    p.ink([(X - .10, .459, Z + .03), (X + .02, .459, Z + .04), (X + .11, .459, Z + .02)], (0, 1, 0), .020, 60, '9FC0C8', dry=0)
    p.rope([(X + .06, .470, Z - .02), (X + .19, .530, Z + .03), (X + .33, .560, Z + .07)], .011, wood, 5, .3, twist=False)          # the dipper
    p.lathe([(.040, .440, IRON[1]), (.046, .475, IRON[2]), (.048, .482, IRON[3]), (.038, .480, IRON[1]), (0, .465, '1A2228')], 8, (X + .03, 0, Z - .04))
    p.pool(X + .10, .34, .26, .09, '2C313C', '474C58', .017, 14, .10, 3, rings=2)          # spilled water
    return p.done()


def hut():
    """A low shelter of dark stones laid without mortar, its walls thick and sloping. Through the square opening a bed can be seen, made, with dust on the folded blanket."""
    p = Piece('fire', 'FireHut', 49, True, GLOW)
    f = .34
    at = lambda x, y, o: np.array([x, y, f - .20 * y + o])
    quad = lambda x0, x1, y0, y1, z, c: p.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), c, [(0, 1, 2), (0, 2, 3)])
    a, b = -.42, .46
    quad(a - .02, b + .02, 0, .92, -.72, '15141A')
    p.add([(a, .012, f), (b, .012, f), (b, .012, -.72), (a, .012, -.72)], (0, 1, 0), [col('4A4C57')] * 2 + [col('1E1D24')] * 2, [(0, 1, 2), (0, 2, 3)])
    for s, x in ((1, a), (-1, b)):          # the thickness of the wall beside the opening
        p.add([(x, 0, f), (x, .88, f - .17), (x, .88, -.40), (x, 0, -.40)], (s, 0, .3), [col('3B3B45'), col('33333C'), col('17161B'), col('17161B')], [(0, 1, 2), (0, 2, 3)])
    laid(p, at, lambda y: (-1.42 + .16 * y, 1.42 - .16 * y), (.25, .22, .21, .20, .17), SLAG, 1, [(a, b, 0, .86)], (.24, .46), .050, .011, .50)
    wood = T(OAK)
    for x in (a + .05, b - .05):
        p.plank((x, .42, f - .10), (.050, .43, .055), (0, 0, 1 if x < 0 else -1), wood, .012, .3, '-y -z', 0)
    p.plank((.02, .925, f - .15), (.64, .080, .13), (0, 0, -.8), TOP, .030, .4, '-z', 0)          # one long stone over it
    # the bed: boards, straw, a folded blanket
    p.plank((.03, .105, -.16), (.34, .030, .40), None, wood, .010, .2, '-y -z', 0)
    for x in (-.27, .33):
        p.plank((x, .045, .20), (.030, .045, .030), None, wood * .8, .006, .1, '-y -z', 0)
    straw = np.stack([col('3A2C20'), col('6E5638'), col('A08254'), col('CDB282')])
    p.plank((.03, .165, -.16), (.31, .040, .37), None, straw, .030, .5, '-y -z', 0)
    grey = np.stack([col('3A3536'), col('655C5A'), col('958A80'), col('C6B8A6')])
    p.plank((.03, .225, .06), (.27, .026, .11), (2, 0, 0), grey, .018, .4, '-y -z', 0)
    p.ink([(-.18, .254, .04), (.05, .254, .05), (.22, .254, .04)], (0, 1, 0), .040, 3, 'C6B8A6', '958A80', 3)
    # the roof: flat slabs, weighed down with stones
    slabs = ((-1.02, -.18, .36, .40, 1.10, 5), (-.36, -.14, .34, .35, 1.12, -3), (.30, -.18, .35, .38, 1.105, 2), (.98, -.22, .37, .42, 1.095, -5), (-.80, -.80, .44, .36, 1.16, -4), (.04, -.76, .42, .33, 1.17, 3), (.84, -.82, .42, .37, 1.155, -2))
    for k, (x, z, w, d, y, yaw) in enumerate(slabs):
        p.plank((x, y, z), (w, .036 + .008 * (k % 2), d), (yaw, 2, (-1) ** k), TOP * (.72, .86, .78, .90, .82, .70, .88)[k], .022, .6, '-y -z', 0)
    for k, (a_, b_) in enumerate((((-.26, .20), (-.42, -.34)), ((1.14, .18), (.98, -.28)), ((-1.0, -.47), (-.74, -1.02)))):
        p.crack((a_[0], 1.166 + .05 * (k == 2), a_[1]), (b_[0], 1.166 + .05 * (k == 2), b_[1]), (0, 1, 0), .030, 60 + k, fork=False)
    for i, (x, z, s) in enumerate(((-1.05, -.10, .11), (-.30, -.42, .10), (.52, -.24, .12), (1.10, -.50, .10))):
        rock(p, (x, 1.17 + s * .5, z), (s, s * .7, s * .9), 170 + i, 26, chisel=4)
    p.drag((-1.2, .72), (1.3, .78), .28, *DUST, 1)
    p.drag((-.45, .50), (.62, .54), .22, '3B414D', DUST[0], 2, .012)
    for i, (x, z, s) in enumerate(((-1.42, .52, .10), (1.36, .50, .085), (.86, .62, .05))):
        rock(p, (x, s * .45, z), (s, s * .7, s * .9), 180 + i, 28, chisel=4)
    return p.done()


def hearth():
    """A low forge of dark stones with a few dull coals, leather bellows beside it, a pile of worn spade irons and one new spade."""
    p = Piece('fire', 'FireForge', 50, sides=GLOW)
    p.drag((-1.3, .62), (1.4, .68), .30, *DUST, 1)
    X0, X1, f, h = -.28, .92, .22, .36
    laid(p, lambda x, y, o: np.array([x, y, f + o]), (X0, X1), (.18, .16), SLAG, 1, None, (.20, .36), .040, .009, .50)
    for s, x in ((-1, X0), (1, X1)):
        p.add([(x, 0, f), (x, h, f), (x, h, -.50), (x, 0, -.50)], (s, 0, 0), ramp(SLAG, np.array([.10, .5, .5, .10]) + (.2 if s < 0 else 0)), [(0, 1, 2), (0, 2, 3)])
    m_ = (X0 + X1) / 2
    for x, z, w, d in ((m_ - .02, f - .055, .61, .085), (m_ + .02, -.44, .60, .085), (X0 + .075, -.16, .085, .20), (X1 - .075, -.16, .085, .20)):          # the rim
        p.plank((x, h + .025, z), (w, .040, d), None, TOP, .020, .5, '-y', 0)
    p.add([(X0, h, -.46), (X1, h, -.46), (X1, h, f), (X0, h, f)], (0, 1, 0), '15141A', [(0, 2, 1), (0, 3, 2)])
    p.pool(m_, -.15, .46, .20, '8A3E22', '15141A', h + .012, 14, .05, 3, rings=2)
    r = np.random.RandomState(7)
    for k in range(9):
        x, z, s = m_ + r.uniform(-.34, .34), -.15 + r.uniform(-.12, .12), r.uniform(.045, .075)
        rock(p, (x, h + .035, z), (s, s * .7, s), 200 + k, 16, chisel=3, seam=.020 if k in (2, 5) else 0)
    # the bellows, on a block
    wood = T(OAK)
    p.plank((-.86, .10, -.12), (.17, .10, .13), None, wood * .8, .016, .3, '-y', 0)
    t = np.linspace(0, 2 * np.pi, 15)[:-1]
    pear = np.column_stack([np.cos(t) * .30, np.sin(t) * (.185 - .085 * np.cos(t))])          # narrow at +x, the nozzle
    ring = lambda y, tilt, k: np.column_stack([pear[:, 0] * k, y - pear[:, 0] * tilt, pear[:, 1] * k])
    m = p.mark()
    rows = [ring(.225, .0, 1.), ring(.265, .06, .88), ring(.300, .12, 1.), ring(.335, .18, .88), ring(.375, .24, 1.)]
    V = np.vstack(rows)
    N = np.tile(np.column_stack([np.cos(t), np.full(14, .25), np.sin(t)]), (5, 1))
    p.add(V, N, ramp(HIDE, .30 + .44 * p.light(N) + np.repeat([.0, -.22, .14, -.22, .10], 14)), [q for i in range(4) for j in range(14) for k in [(j + 1) % 14] for q in ((i * 14 + j, (i + 1) * 14 + j, (i + 1) * 14 + k), (i * 14 + j, (i + 1) * 14 + k, i * 14 + k))])
    top = ring(.392, .24, 1.06)
    p.add(np.vstack([top.mean(0), top]), (.2, 1, 0), ramp(wood, np.r_[.62, np.full(14, .74)]), [(0, 1 + (j + 1) % 14, 1 + j) for j in range(14)])
    p.ink([(-.24, .456, .02), (-.05, .412, .02), (.18, .356, .01)], (.2, 1, 0), .022, 5, dry=3)
    p.rope([(-.30, .47, 0, .020), (-.40, .495, 0, .018), (-.50, .505, 0, .020)], .02, wood, 5, .3, twist=False)
    p.rope([(.28, .27, 0, .030), (.42, .285, 0, .022), (.56, .300, 0, .018)], .02, IRON, 6, .3, twist=False)
    p.move(m, (-.86, 0, -.12), (3, 0, 0))
    # worn irons, thrown on a pile, and one new spade
    for k, (x, z, yaw, L) in enumerate(((-1.02, .44, 6, 1.), (-.72, .46, -5, .74), (-.44, .45, 8, .50), (-.20, .47, -12, .28))):
        m = p.mark()          # spade irons side by side, each worn shorter than the last
        w, e = .118, .24 * L
        q = np.array([(-w, 0), (0, .012), (w, 0), (w * .98, e * .70), (w * .70, e * .95), (0, e), (-w * .70, e * .95), (-w * .98, e * .70)])
        V = np.column_stack([q[:, 0], .030 - .016 * (q[:, 1] / .24) + .012 * np.abs(q[:, 0]) / w, q[:, 1]])
        p.add(np.vstack([[0, .026, e * .42], V]), (0, 1, .2), ramp(IRON, np.array([.52, .40, .44, .40, .92, 1., 1., 1., .92])), [(0, 1 + (j + 1) % 8, 1 + j) for j in range(8)])
        p.ink([(-w * .7, .044, .030), (0, .040, .042), (w * .7, .044, .030)], (0, 1, 0), .016, 70 + k, dry=0)
        for s in (-1, 1):
            p.rope([(s * w * .86, .036, .01), (s * w * .84, .040, -.045), (s * w * .80, .036, -.090)], .013, IRON, 4, .2, twist=False)          # the straps that held the wood
        p.move(m, (x, .006, z), (yaw, 0, 0))
    shovel(p, 1.02, .52, .80, 80, 60)
    return p.done()


PIECES = (cart, meal, tally, tools, heap, slope, lamps, bench, hut, hearth)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
