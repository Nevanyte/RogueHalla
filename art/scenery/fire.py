"""Scenery of dark rock and old wood: a handcart with slag, a meal on a flat stone, a tally stone with a shift bell, shovels in a row,
a slag heap, a ramp, a row of small lamps, a bench with a water barrel.

    python3 art/scenery/fire.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, turned, unit, worn
from wild import boots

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


HIDE = np.stack([col('2A1C17'), col('563A29'), col('8A5A38'), col('C79264')])


def shovel(p, x, z, L, yaw, seed):
    """A shovel lying on its back, its blade toward the front, its grip a small closed loop of wood."""
    m, wood = p.mark(), T('8C7460')
    p.rope([(0, .030, -.26, .018), (.005, .026, -.26 - L * .5, .019), (0, .026, -.26 - L, .017)], .018, wood, 6, .5, caps=False, twist=False)
    e = -.26 - L
    p.rope([(0, .026, e + .01), (-.050, .028, e - .045), (-.048, .028, e - .105), (.048, .028, e - .105), (.050, .028, e - .045), (0, .026, e + .01)], .014, wood, 5, .06, caps=False, twist=False)
    blade = lambda u, v: np.stack([(u - .5) * .25 * (1 - 2.0 * np.clip(v - .55, 0, 1) ** 1.7), .016 + .030 * (2 * u - 1) ** 2 + .016 * (1 - v), -.30 + v * .34], -1)
    p.sheet(blade, 6, 5, lambda u, v, n: ramp(IRON, .44 + .20 * p.light(n) + .46 * ease(.74, 1., v)))
    p.ink([(.0, .040, -.31), (.002, .034, -.20), (.0, .024, -.08)], (0, 1, 0), .034, seed, dry=3)
    p.ink([(.012, .044, -.36), (.014, .042, -.26 - L * .4), (.012, .042, e + .06)], (.3, 1, 0), .013, seed + 1, dry=2)
    p.ink([(-.006, .046, -.26 - L * .30), (-.004, .046, -.26 - L * .42), (-.006, .046, -.26 - L * .55)], (-.2, 1, 0), .020, seed + 2, wood[3], wood[2], 2)          # worn by hands
    p.move(m, (x, 0, z), (yaw, 0, 0))


def tools():
    """Shovels laid side by side on the ground, blades to the front, handles worn pale. One place is free. A leather cap lies beside the last."""
    p = Piece('fire', 'FireShovels', 44, sides=GLOW)
    p.drag((-1.25, .60), (1.3, .66), .24, *DUST, 1)
    p.drag((-1.0, .38), (1.25, .42), .16, '3B414D', DUST[0], 2, .010)
    for k, (L, yaw, dz) in enumerate(((.92, 2, .0), (.86, -2, .02), (0, 0, 0), (.95, 1, -.02), (.88, 3, .01))):
        x = -.84 + k * .42
        if L:
            shovel(p, x, .36 + dz, L, yaw, 50 + 5 * k)
        else:          # the mark it has left in the dust
            p.shape(np.array([(x - .115, .08), (x + .115, .08), (x + .112, .24), (x + .060, .36), (x, .40), (x - .060, .36), (x - .112, .24)]), '2C313B', .017)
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
    """A low heap of slag with a tipped basket on its side. A thin light still shows in two of the stones."""
    p = Piece('fire', 'FireHeap', 45, sides=GLOW)
    p.drag((-1.5, .72), (1.3, .78), .30, *DUST, 1)
    p.drag((-1.1, .60), (1.6, .63), .16, '333843', DUST[0], 2, .013)
    r = np.random.RandomState(12)
    c = Clay(.036, .022, (.006, 5., 3))          # broken stones, piled and grown together at the foot
    c.ball((-.18, -.22, .0), (.92, .50, .54)).ball((-.80, -.20, .14), (.50, .36, .36))
    for k in range(34):
        a, q = k * 2.4, np.sqrt((k + .5) / 34)
        x, z = -.22 + np.cos(a) * q * 1.02, .02 + np.sin(a) * q * .56
        size = r.uniform(.085, .170) * (1.15 - .35 * q)
        y = .30 * (1 - q ** 1.7) + size * .25
        c.block((x, y, z), np.array([1.1, .78, .95]) * size, size * .22, (r.uniform(0, 90), r.uniform(-22, 22), r.uniform(-22, 22)))
    c.build(-.02)
    p.clay(c, 820, lambda v, n: ramp(SLAG, .30 + .48 * p.light(n) + .26 * c.crest(v)[0] + .10 * c.crest(v)[1] + .06 * noise(v, 4, 2.2, 1)))
    for k, (x, z, dx, dz, w) in enumerate(((-.34, .10, .15, .06, .026), (.24, .16, .12, -.06, .021))):          # a thin light in two of them
        q = [(x + dx * t, .5, z + dz * t + .02 * np.sin(t * 4)) for t in (-1, -.3, .3, 1)]
        q = [(a, .30, b) for a, _, b in q]
        p.ink_on(c, q, w * 2.6, 70 + k, dry=2)
        p.ink_on(c, q, w, 72 + k, colour=LIGHT, dry=0, lift=.018)
    # the basket: woven splints, a rope handle, some grit still in it
    m = p.mark()
    weave = lambda k: ramp(HIDE, np.array([(.34, .60, .42, .66, .46, .70, .82)[k]]))[0]
    p.lathe([(.120, 0, weave(0)), (.150, .05, weave(1)), (.165, .10, weave(2)), (.180, .15, weave(3)), (.192, .20, weave(4)), (.202, .25, weave(5)), (.212, .275, weave(6)), (.190, .275, weave(4)), (.160, .12, '241A17'), (0, .12, '2E2826')], 14, shade=.22)
    for k in range(9):
        a = .35 + k * .36
        q = [(np.cos(a) * rr, y, np.sin(a) * rr) for rr, y in ((.205, .255), (.172, .12), (.128, .01))]
        p.ink(q, (np.cos(a), 0, np.sin(a)), .020, 60 + k, dry=2)
    for s in (-1, 1):
        p.rope([(-.07, .262, s * .200), (-.05, .34, s * .215), (.05, .34, s * .215), (.07, .262, s * .200)], .013, HIDE, 5, .06, caps=False)
    p.move(m, turn=(0, 0, -74)).move(m, (.96, .175, .02), (-26, 0, 0))
    for i, (x, z, s) in enumerate(((1.42, .30, .070), (1.56, .10, .050), (1.34, .46, .045))):
        rock(p, (x, s * .45, z), (s, s * .7, s * .9), 140 + i, 26, chisel=4)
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
    """Places for six small lamps on a low board across two stones. One lamp is lit; one place is empty and only its ring is left."""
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
        q = lambda j: IRON[j]
        m = p.mark()
        p.lathe([(.084, y0, q(1)), (.092, y0 + .014, q(2)), (.088, y0 + .040, q(2)), (.064, y0 + .052, q(3))], 8, (x, 0, z))
        c = p.mark()
        g = (col('F09A2E'), col(LIGHT), col('FBE39C')) if k == lit else (col('5C5F62'), col('8E8E88'), col('B9B2A2'))
        p.lathe([(.058, y0 + .050, g[0]), (.074, y0 + .095, g[2]), (.074, y0 + .135, g[2]), (.056, y0 + .185, g[1])], 8, (x, 0, z), shade=.02 if k == lit else .22)
        p.calm(c, .0 if k == lit else .4)
        p.lathe([(.060, y0 + .182, q(1)), (.094, y0 + .186, q(3)), (.050, y0 + .238, q(2)), (.030, y0 + .244, q(3)), (.026, y0 + .266, q(1)), (0, y0 + .268, q(2))], 7, (x, 0, z))
        for a in (.55, 1.57, 2.6):          # bars before the glass
            c, e = np.cos(a), np.sin(a)
            p.ink([(x + c * .080, y0 + .188, z + e * .080), (x + c * .082, y0 + .115, z + e * .082), (x + c * .078, y0 + .040, z + e * .078)], (c, .1, e), .012, 30 + k, dry=0, start=.9)
        p.rope([(x - .082, y0 + .195, z), (x - .090, y0 + .28, z - .02), (x, y0 + .345, z - .04), (x + .090, y0 + .28, z - .02), (x + .082, y0 + .195, z)], .008, IRON, 4, .10, caps=False, twist=False)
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


PIECES = (cart, meal, tally, tools, heap, slope, lamps, bench)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
