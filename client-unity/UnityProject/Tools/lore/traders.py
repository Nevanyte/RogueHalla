#!/usr/bin/env python3
"""The people who trade: one build function each, from the base commit, in the stance and with the tools of the archivists.

    traders.py                    write the banks
    traders.py look OUT [NAME...]      quick picture without writing anything
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
import look
from archivists import BASE, hide_legs, limbs, loop, plate, ring_path, ring_round, tuck, undress
from ink import *

STANCE = "QuestArchivist_Holy"
LEATHER, LEATHER_LOW, IRON, IRON_LOW, STEEL = "6E4A32", "33211A", "7D7B76", "3B3A3E", "A5A297"
HAND, FREE = V3(.16, .82, .405), V3(-.18, .71, .325)
STRING = "8C7A58"


def bare(f, held):
    undress(f)
    f.hide(f.find(held))


def label(at, R=None, size=.042, colour="C9B78E"):
    """An old paper tag on a thread, as large as a tag is."""
    return plate(size, size * 1.45, colour, (0, 0, 0), thick=.005).move(R, at) + tube([V3(*at) + [0, .05, -.004], at], .0028, STRING, 4)


def hair_cap(f, colour, low, lines, lift=.007, line=lambda c: np.interp(c, [-1, -.3, .3, 1], [-38, -22, 24, 46]), seed=1):
    """Hair drawn over the whole head with a few heavy strokes in it."""
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 44, endpoint=False)
    e = line(np.cos(np.radians(az)))
    G = np.array([f.around(both, (0, 1.352, -.012), np.c_[az, e + (87 - e) * t], lift + .012 * np.sin(np.pi * t) ** .7) for t in np.linspace(0, 1, 9)])
    k = np.sin(np.radians(az) * 9 + 1)
    f.add("Head", grid(G, mix(low, colour, np.clip(smooth(0, .5, np.linspace(0, 1, 9))[:, None] * .7 + .3 + .16 * k, 0, 1)), closed=True), crease=85)
    f.add("Head", brush(G, lines, mix(low, BLACK, .55), seed), crease=85)
    return G


# ---------------------------------------------------------------- goods
def hilt(at, way, grip=LEATHER_LOW, metal=IRON, long=.15, guard=.075):
    """The part of a sword that looks out of a pack: guard, grip and pommel. way points to the pommel."""
    at, way = V3(*at), unit(way)
    side = unit(np.cross(way, [0, 0, 1]))
    return (tube([at - way * .10, at], .020, IRON_LOW, 6, flat=.45) + tube(curve([at - side * guard, at + way * .012, at + side * guard], 7), .015, metal, 7)
            + tube([at, at + way * long], .017, grip, 8) + blob(at + way * (long + .012), (.027, .027, .027), metal, 7, 10))


def helmet(at, R=None, metal=IRON):
    s = lathe([(.098, 0), (.108, .008), (.104, .03), (.100, .07), (.082, .115), (.045, .143), (0, .15)], [IRON_LOW, metal, metal, metal, "8E8B83", STEEL, STEEL], 18)
    s = s.warp(lambda V: V - np.exp(-(((V - V3(.05, .11, .06)) / .045) ** 2).sum(1))[:, None] * V3(.018, .022, .022))   # a dent
    s = s + tube([(0, .012, .105), (0, .07, .104), (0, .128, .062), (0, .153, 0), (0, .128, -.062), (0, .03, -.106)], .011, BRONZE, 6)
    return (s + ring_round(V3(0, .008, 0), (0, 1, 0), .106, .012, BRONZE)).move(R, at)


def shoes(at, colour=LEATHER, turn=0):
    """A pair of boots, hung up by the laces."""
    one = blob((0, -.165, .035), (.042, .036, .080), colour, 8, 12) + tube([(0, -.02, -.005), (0, -.08, -.005), (0, -.16, .0)], [.046, .040, .040], colour, 10) \
        + ring_round(V3(0, -.022, -.005), (0, 1, 0), .044, .010, BONE) + blob((0, -.193, .035), (.045, .012, .084), LEATHER_LOW, 6, 12)
    s = one.move(euler(18, -24, 8), (.045, 0, .005)) + one.move(euler(4, 22, -7), (-.045, -.035, .01))
    s = s + tube(curve([(.045, -.02, .0), (.01, .075, 0), (-.045, -.05, 0)], 9), .006, STRING, 5)
    return s.move(euler(0, turn, 0), at)


def roll(a, b, r, stripes, n=22):
    """A rolled blanket with its spiral ends."""
    P = curve([a, b], n)
    s = tube(P, r * (1 + .03 * np.sin(np.arange(n) * 1.3)), np.array([lin(stripes[(k // 2) % len(stripes)]) for k in range(n)]), 14)
    w = unit(np.subtract(b, a))
    u = unit(np.cross(w, [0, 0, 1])); v = np.cross(w, u)
    for e, k in ((V3(*a), -1), (V3(*b), 1)):
        t = np.linspace(.4, 4.2 * np.pi, 26)
        s = s + tube(e + k * w * .003 + (r * .88 * t / t[-1])[:, None] * (np.cos(t)[:, None] * u + np.sin(t)[:, None] * v), .006, mix(stripes[0], BLACK, .45), 5)
    for q in (.24, .76):
        s = s + ring_round(V3(*a) + (np.subtract(b, a)) * q, w, r * 1.03, .010, LEATHER_LOW)
    return s


# ---------------------------------------------------------------- the five
def villager(f):
    bare(f, "Offered parcel")
    coat, coat_low, coat_light = "5B5348", "231F1E", "82776A"
    hide_legs(f, "Hip")
    tuck(f, .30)
    limbs(f, coat, BONE, "A27A5C", coat_low, "3E2E26", "2A1F1B")
    arms(f, coat, coat_low, coat_light, (.070, .078, .068), (.062, .060, .058), .84, bell=.016, seed=3)
    calm(f, "A27A5C", "8E867A", weary=.7, mouth=.5)
    # a plain bone tunic, a long travelling coat over it
    G = cloth(f, [(.26, .250, .205, .20, 0, .012), (.55, .222, .178, .175, 0, .004), (.80, .206, .162, .156, 0, 0), (1.0, .215, .162, .152, 0, 0), (1.10, .195, .145, .135, 0, 0), (1.165, .115, .106, .10, 0, 0)], 16,
              wash("6E6350", BONE, BONE_HIGH, 4, 7), 44, 7, .03, torn=dict(count=26, length=(.02, .08), tip="4A4034"), seed=4)
    f.add("Clothing", brush(G, [(.0, .42, .03, .055, 1.5), (.02, .36, .95, .04, -1)], "3A322A", 5), crease=85)
    G = cloth(f, [(.17, .345, .245, .300, 0, .0), (.42, .310, .222, .262, 0, 0), (.80, .262, .186, .196, 0, 0), (1.0, .262, .184, .182, 0, 0), (1.10, .228, .162, .156, 0, 0), (1.17, .130, .120, .110, 0, 0)], 20,
              wash(coat_low, coat, coat_light, 2, 8), 60, 8, .05, gap=([.17, .8, 1.0, 1.17], [40, 27, 24, 14]), lining="2A2422", edge=coat_low, torn=dict(count=44, length=(.02, .13), width=.030), seed=2, ragged=.03)
    f.add("Clothing", brush(G, [(.0, .62, .07, .080, 1), (.02, .62, .20, .075, 2), (.0, .5, .36, .070, -1), (.10, .8, .84, .070, -2), (.0, .6, .66, .065, 1), (.0, .6, .94, .070, -1)], BLACK, 6, closed=False), crease=85)
    f.add("Clothing", band([(.775, .226, .180, .172, 0, 0), (.825, .224, .178, .170, 0, 0)], LEATHER_LOW))
    # a cloth laid round the shoulders, the beard falls over it
    wrap(f, "4A3F36", "1E1917", seed=8)
    beard(f, "A39A8A", "4A4540")
    travel_hat(f)
    frame(f)
    # a small bundle in the hand, tied with string
    P = lambda q, crease=85: f.add("Offered parcel", q, crease=crease)
    at = HAND + [0, -.030, .02]
    P(box((.115, .070, .090), "A8997A", euler(0, 14, 0), at, .016, "BDAE8C"), 50)
    for a in (14, 104):
        P(ring_round(at, V3(np.cos(np.radians(a)), 0, -np.sin(np.radians(a))), .001, .001, STRING))
        R = euler(0, a, 0)
        w, h = (.0475, .037) if a == 14 else (.060, .037)
        P(tube([at + R @ V3(0, -h, w), at + R @ V3(0, h, w), at + R @ V3(0, h, -w), at + R @ V3(0, -h, -w)], .0042, "4B3B26", 5))


def beard(f, colour, low):
    """A grey beard in brush strokes, longest at the chin."""
    rng = np.random.default_rng(2)
    for layer, (n, wide, back) in enumerate(((9, 74, 0), (7, 52, .010))):
        for k, a in enumerate(np.radians(np.linspace(-wide, wide, n))):
            L = (.060 + .085 * np.cos(a) ** 3) * (1 - .22 * layer) * rng.uniform(.9, 1.1)
            root = f.face([.086 * np.sin(a)], [1.262 - .008 * np.cos(a) + .010 * layer], .002)[0] if abs(a) < 1.0 else V3(.106 * np.sin(a), 1.288, .02 + .07 * np.cos(a))
            P = curve([root, root + [-.10 * L * np.sin(a), -L * .5, .016 + back], root + [-.45 * L * np.sin(a), -L, .010 + back]], 7)
            f.add("Head", tube(P, np.interp(np.linspace(0, 1, 7), [0, .35, 1], [.016, .021, .002]), mix(low, colour, np.interp(np.linspace(0, 1, 7), [0, .3, 1], [.5, 1, .55]) * (.72 if (k + layer) % 3 == 0 else 1)), 7), crease=85)
    for s in (1, -1):
        t = np.linspace(0, 1, 7)
        f.add("Head", tube(f.face(s * .046 * t, 1.280 - .022 * t ** 1.6, .008), np.interp(t, [0, .4, 1], [.007, .009, .002]), colour, 6), crease=85)


def wrap(f, colour, low, seed=1, w=.128, y=1.165, r=.030, turns=2):
    for k in range(turns):
        P = loop(w + .016 * k, w + .018 * k, w * .88 + .012 * k, y - .036 * k + .012, .004, 36, tilt=-.028 - .008 * k)
        n = noise(36, 5, seed + k)
        f.add("Clothing", tube(P, r * (1 + .16 * n), mix(low, colour, np.clip(.72 + .4 * n, 0, 1)), 9, closed=True), crease=85)


def travel_hat(f):
    """A wide low hat of old reed, frayed at the rim."""
    R, at = euler(-21, 0, 5), V3(0, 1.440, -.040)
    a = np.linspace(0, 2 * np.pi, 40, endpoint=False)
    prof = [(.218, -.030), (.188, -.008), (.150, .026), (.095, .064), (.045, .092), (.012, .104)]
    G = np.stack([np.stack([r * np.sin(a), y + .010 * np.sin(2 * a + 1) * (r / .218) ** 2, r * np.cos(a)], -1) for r, y in curve(prof, 9)])
    rng = np.random.default_rng(3)
    reed = .5 + .5 * np.sin(a * 20) * .5 + .28 * rng.normal(size=40)
    t = np.linspace(0, 1, 9)[:, None]
    C = mix(mix("4E4536", "8F8264", np.clip(.45 + .4 * reed * np.ones((9, 1)), 0, 1)), "B5A987", .5 * smooth(.3, 1, t))
    H = lambda s, crease=85: f.add("Head", s.move(R, at), crease=crease)
    H(grid(G, C, closed=True)); H(grid((G - [0, .008, 0])[:, ::-1], "2E251A", closed=True))
    H(blob((0, .106, 0), (.018, .012, .018), "4A3B26", 6, 10))
    H(brush(G, [(.0, .75, .10, .055, 0), (.0, .55, .62, .070, 1), (.05, .6, .36, .045, -1)], "2A2119", 4))
    H(fray(G[0], "7C7058", "3A3026", 36, (.008, .040), .016, 5, centre=(0, 0, 0), down=(0, -.25, 0), flare=1.0))
    H(tube(loop(.108, .108, .108, .058, 0, 30), .007, BLACK, 6, closed=True))


def frame(f):
    """A tall narrow carrying frame with its load."""
    P = lambda s, crease=60: f.add("Clothing", s, crease=crease)
    wood = "4E3A2A"
    for x in (-.135, .135):
        P(tube(curve([(x, .46, -.215), (x * 1.02, .95, -.235), (x * .95, 1.42, -.262)], 8), .014, wood, 7))
    for y in (.52, .80, 1.08, 1.34):
        P(tube([(-.155, y, -.228), (.155, y, -.228)], .010, wood, 6))
    for s in (1, -1):
        P(ribbon(curve([(s * .118, .82, .188), (s * .140, .98, .196), (s * .150, 1.10, .140), (s * .150, 1.155, .01), (s * .145, 1.09, -.15), (s * .13, 1.02, -.21)], 16),
                 unit(curve([(0, 0, 1), (0, .1, 1), (0, .8, .7), (0, 1, 0), (0, .6, -.8), (0, 0, -1)], 16)), .030, LEATHER_LOW, .008))
    # the wrapped load
    h, a = np.linspace(0, 1, 15), np.linspace(0, 2 * np.pi, 36, endpoint=False)
    w = np.interp(h, [0, .08, .3, .55, .8, .95, 1], [.03, .11, .150, .138, .150, .10, .02])[:, None] * (1 + .05 * np.sin(5 * a + 3 * h[:, None]) + .03 * np.sin(11 * a))
    L = np.stack([w * np.sin(a) * 1.05, .50 + .60 * h[:, None] + 0 * a, -.335 + w * np.cos(a) * .72], -1)
    P(grid(L, wash("4A3F31", "8A7B5F", "A89876", 5, 5)(L), closed=True), 85)
    P(brush(L, [(.06, .7, .40, .060, 1), (.1, .85, .56, .075, -1), (.05, .5, .20, .05, 1)], BLACK, 7), 85)
    for y in (.68, .93):
        k = np.argmin(np.abs(L[:, 0, 1] - y))
        P(tube(L[k] * [1.02, 1, 1] + [0, 0, -.002], .008, LEATHER_LOW, 6, closed=True), 85)
    P(roll((-.205, 1.165, -.315), (.205, 1.165, -.315), .058, ["7C6E56", "6E614C", "3A3230"], 20), 70)
    P(hilt((-.085, 1.26, -.285), (-.22, 1, -.08), long=.12, guard=.058)); P(hilt((-.025, 1.22, -.300), (-.05, 1, -.16), "262B3D", BRONZE, .115, .052))
    q = [V3(.075, 1.00, -.30), V3(.175, 1.50, -.385)]     # a rolled banner
    P(tube(q, .009, wood, 6)); P(blob(q[1] + [0, .018, 0], (.013, .032, .013), BRONZE, 6, 7))
    C = curve([q[0] + (q[1] - q[0]) * k for k in (.32, .94)], 12)
    P(tube(C, .026 * (1 + .12 * noise(12, 2, 3, False)), mix("151A2B", "33405F", np.clip(.5 + .5 * noise(12, 3, 5, False), 0, 1)), 9), 85)
    P(tail([C[-2], C[-2] + V3(.05, -.02, -.03), C[-2] + V3(.075, -.12, -.04), C[-2] + V3(.080, -.25, -.03)], [(0, .3, -1), (.3, .2, -1), (.4, 0, -1), (.4, 0, -1)], .070, "2C3652", BLACK, seed=6))
    P(helmet((.185, .80, -.285), euler(16, 0, -20)).move(np.eye(3) * .86, V3(.185, .80, -.285) * .14)); P(shoes((-.195, .93, -.275), "5A4030", -70).move(np.eye(3) * .85, V3(-.195, .93, -.275) * .15))
    P(label((.225, .86, -.185), euler(-10, 60, 5))); P(label((-.185, .845, -.205), euler(-10, -60, -5))); P(label((-.105, 1.375, -.275), euler(-14, 14, 0)))


def broker(f):
    bare(f, "Suspended soul seal")
    hide_legs(f, "Hip", "Knee")
    coat, coat_low, coat_light = "2B2930", BLACK, "4D4954"
    limbs(f, coat, BONE, "B9A48E", coat_low, coat_low, BLACK)
    arms(f, coat, coat_low, coat_light, (.058, .064, .056), (.054, .052, .050), .84, bell=.026, lining=WINE_LOW, seed=11)
    calm(f, "B9A48E", "77726C", weary=1.0, open_=.52, mouth=-.2, eye="4A4640")
    hair_cap(f, "6A6560", "2C2A2C", [(.05, .8, .06, .030, 0), (.0, .7, .22, .036, 1), (.0, .7, .78, .036, -1), (.0, .6, .5, .05, 0)], seed=5)
    # a long grey robe, a black coat open over it
    ash, ash_low = "9A9384", "4A4640"
    G = cloth(f, [(.07, .205, .185, .19, 0, .012), (.35, .172, .156, .16, 0, .006), (.60, .146, .134, .14, 0, .002), (.82, .130, .124, .12, 0, 0), (1.0, .150, .134, .13, 0, 0), (1.09, .148, .126, .118, 0, 0), (1.16, .100, .096, .09, 0, 0)], 16,
              wash(ash_low, ash, BONE_HIGH, 10, 7), 48, 7, .03, torn=dict(count=26, length=(.01, .05), width=.026, tip="2A2726"), seed=9)
    f.add("Clothing", brush(G, [(.0, .55, .035, .050, .6), (.0, .42, .955, .060, -.6), (.45, .85, .99, .030, 0)], SOOT, 10), crease=85)
    G = cloth(f, [(.05, .238, .212, .262, 0, .012), (.32, .198, .176, .206, 0, .008), (.60, .163, .150, .158, 0, .002), (.82, .146, .137, .134, 0, 0), (1.0, .164, .144, .142, 0, 0), (1.09, .160, .134, .126, 0, 0), (1.16, .107, .102, .096, 0, 0)], 22,
              wash(coat_low, coat, coat_light, 12, 8), 60, 8, .045, gap=([.05, .55, .82, 1.0, 1.16], [36, 20, 11, 17, 26]), lining=WINE_LOW, edge=BLACK, torn=dict(count=40, length=(.02, .10), width=.026), seed=12, ragged=.03)
    f.add("Clothing", brush(G, [(.0, .6, .10, .065, 2), (.02, .75, .30, .060, -1), (.0, .55, .50, .085, 1), (.0, .62, .72, .065, -2), (.0, .6, .92, .055, 1)], BLACK, 13, closed=False), crease=85)
    f.add("Clothing", band([(.80, .150, .142, .138, 0, 0), (.835, .150, .142, .138, 0, 0)], WINE_LOW, 40)); f.add("Clothing", box((.034, .040, .012), BRONZE, None, (0, .818, .146), .004), crease=48)
    # a short mantle of worn grey cloth, cut in long points
    M = cloth(f, [(.88, .214, .178, .192, 0, 0), (.98, .218, .176, .178, 0, 0), (1.08, .192, .152, .146, 0, 0), (1.15, .120, .114, .106, 0, 0)], 11, wash("2C2A2E", "6E6A6C", "8F8A86", 14, 6, dry=.3), 52, 6, .05,
              gap=([.88, 1.15], [38, 20]), lining=WINE_LOW, edge=BLACK, torn=dict(count=24, length=(.03, .17), width=.046), seed=15, ragged=.04)
    f.add("Clothing", brush(M, [(.0, .95, .08, .045, 1), (.0, .95, .25, .060, 1), (.0, .8, .50, .075, 0), (.0, .95, .77, .060, -1), (.0, .9, .93, .040, -1)], BLACK, 16, closed=False), crease=85)
    # a high collar of old bone cloth
    collar(f, BONE, BONE_LOW, 1.275)
    # knotted cords at the belt
    for k, (x, L, n) in enumerate(((-.108, .20, 6), (-.088, .27, 8), (-.128, .15, 4))):
        f.add("Clothing", cord([(x, .815, .105), (x * 1.04, .815 - L * .5, .135), (x * 1.08, .815 - L, .150)], .0056, (BONE_LOW, BONE, STRING)[k], 14, n), crease=85)
    # an old tall hat, its nap rubbed grey
    R, at = euler(-10, 0, -4), V3(0, 1.418, -.026)
    a = np.linspace(0, 2 * np.pi, 36, endpoint=False)
    rng = np.random.default_rng(6)
    prof = curve([(.122, .004), (.119, .05), (.113, .10), (.112, .145), (.118, .180), (.110, .190), (.05, .184), (.004, .183)], 14)
    H = np.stack([np.stack([r * np.sin(a) - .22 * np.clip(h - .06, 0, 1) ** 1.2, h - .012 * np.cos(a + .6) * smooth(.1, .18, h), r * np.cos(a) * .97], -1) for r, h in prof])
    put = lambda s, crease=85: f.add("Head", s.move(R, at), crease=crease)
    put(grid(H, wash(SOOT, "4C4952", "77737A", 17, 5, .3, .3)(H), closed=True))
    put(brush(H, [(.05, .62, .10, .050, 0), (.0, .6, .40, .060, 1), (.05, .62, .80, .045, 0)], BLACK, 18))
    B = np.stack([np.stack([r * np.sin(a), y + .012 * np.cos(2 * a) * (r / .18) ** 3, r * np.cos(a) * .96], -1) for r, y in ((.182, .000), (.172, .004), (.145, .003), (.118, .010))])
    put(grid(B, mix(BLACK, "5E5A62", np.clip(.45 + .3 * noise(36, 6, 3), 0, 1) * np.ones((4, 1))), closed=True)); put(grid((B - [0, .008, 0])[:, ::-1], BLACK, closed=True)); put(tube(B[0] - [0, .004, 0], .006, BLACK, 6, closed=True))
    put(lathe([(.1255, .010), (.1225, .046)], WINE, 36)); put(fray(B[0], SOOT, BLACK, 18, (.004, .028), .016, 9, centre=(0, 0, 0), down=(0, -.3, 0), flare=.9))
    scales(f)


def collar(f, colour, low, high, w=.118, front=26, flare=.022):
    rows = refine([(1.135, w + .010, w + .004, w - .008, 0, 0), (1.19, w - .006, w - .012, w - .020, 0, 0), (high, w + flare, w + flare * .4, w + flare * .6, 0, -.004)], 8)
    g = np.interp(rows[:, 0], [1.135, high], [6, front])
    K = shell(rows, "FFFFFF", g, 360 - g, 44).G
    K[-1, :, 1] += .012 * np.cos(np.linspace(0, 2 * np.pi, 44)) - .008
    f.add("Clothing", grid(K, wash(low, colour, colour, 3, 5)(K)), crease=85)
    f.add("Clothing", grid(K * [.955, 1, .955], mix(low, BLACK, .45)), crease=85)
    f.add("Clothing", tube(np.vstack([K[::-1, 0], K[0], K[:, -1], K[-1, ::-1]]), .0055, mix(low, BLACK, .5), 5), crease=85)
    f.add("Clothing", brush(K, [(.0, .9, .16, .030, 1), (.0, .8, .5, .05, 0), (.0, .9, .85, .030, -1)], mix(low, BLACK, .6), 8, closed=False), crease=85)


def scales(f):
    """A small old hand balance: a light on one pan, a seal of red wax on the other."""
    P = lambda s, crease=50, glow=0: f.add("Suspended soul seal", s, crease=crease, glow=glow)
    at = HAND + [.0, 0, .050]
    P(tube([at + [0, -.045, 0], at + [0, .185, 0]], [.0095, .0065], BRONZE_LOW, 7)); P(blob(at + [0, -.050, 0], (.015, .012, .015), BRONZE, 6, 8))
    P(tube([HAND, at], .009, BRONZE_LOW, 6))
    tip, span, dip = at + [0, .178, 0], .128, .012
    P(blob(tip + [0, .020, 0], (.011, .018, .011), BRONZE, 6, 8))
    P(tube(curve([tip + [-span, dip, 0], tip + [-.06, .013, 0], tip, tip + [.06, .001, 0], tip + [span, -dip, 0]], 13), np.interp(np.abs(np.linspace(-1, 1, 13)), [0, 1], [.0095, .005]), BRONZE, 7))
    for s in (-1, 1):
        top = tip + [s * span, -s * dip, 0]
        c = top + [0, -.125, 0]
        for q in np.radians([30, 150, 270]):
            P(tube([top, c + [.045 * np.sin(q), .006, .045 * np.cos(q)]], .0024, BONE_LOW, 4))
        P(lathe([(0, -.014), (.028, -.010), (.046, .004), (.050, .009), (.045, .010), (.026, -.001), (0, -.004)], [BRONZE_LOW, BRONZE_LOW, BRONZE, "B0945E", BRONZE, BRONZE_LOW, BRONZE_LOW], 16, None, c))
        if s < 0:
            P(blob(c + [0, .020, 0], (.0215, .024, .0215), "F2B92E", 8, 12), 85, glow=1.0)
            P(lathe([(.012, .034), (.008, .052), (0, .078)], ["F2B92E", "F6D88A", "F6D88A"], 8, None, c), 85, glow=1.1)
        else:
            P(blob(c + [0, .008, 0], (.029, .010, .029), WINE, 7, 12, bump=.12), 85); P(ring_round(c + [0, .017, 0], (0, 1, 0), .015, .003, WINE_LOW, 14))


def hag(f):
    bare(f, "Offered parcel")
    hide_legs(f, "Hip", "Knee")
    dark, dark_low, dark_light = "463D3F", "1C181B", "6E6262"
    limbs(f, dark, BONE, "8C6A54", dark_low, dark_low, BLACK)
    arms(f, dark, dark_low, dark_light, (.062, .068, .060), (.058, .058, .058), .80, bell=.024, lining=WINE_LOW, torn=.07, seed=21)
    calm(f, "8C6A54", "A39C8E", weary=1.0, open_=.60, mouth=.35, eye="3A2A20")
    for s in (1, -1):                                   # age in the face
        x = np.linspace(.040, .056, 6) * s
        f.add("Head", ribbon(f.face(x, np.linspace(1.300, 1.258, 6), .0025), (0, 0, 1), .0042, "4A2E24", .002, np.sin(np.linspace(.3, 2.8, 6))), crease=85)
    # skirts in two layers
    G = cloth(f, [(.05, .280, .295, .275, 0, .0), (.30, .240, .240, .225, 0, 0), (.58, .195, .178, .170, 0, 0), (.80, .158, .142, .136, 0, 0), (.98, .165, .144, .140, 0, 0), (1.09, .158, .130, .124, 0, 0), (1.16, .108, .100, .094, 0, 0)], 26,
              wash(dark_low, dark, dark_light, 22, 9), 76, 9, .055, torn=dict(count=42, length=(.02, .06), width=.032), seed=23)
    f.add("Clothing", brush(G, [(.0, .5, .07, .080, 2), (.0, .6, .24, .060, -1), (.0, .55, .46, .085, 1), (.02, .6, .66, .065, -2), (.0, .5, .88, .070, 1)], BLACK, 24), crease=85)
    apron(f)
    # the dark red shawl, black toward its torn edge
    rows = [(.70, .285, .232, .285, 0, -.01), (.86, .272, .214, .245, 0, 0), (1.0, .250, .192, .205, 0, 0), (1.09, .208, .158, .162, 0, 0), (1.155, .135, .122, .115, 0, 0)]
    S = cloth(f, rows, 20, wash("1E0B11", WINE, "96323C", 27, 8, .75, .3), 72, 8, .055, gap=([.70, .9, 1.05, 1.155], [48, 30, 13, 9]), lining="22100F", edge="240C12", torn=dict(count=34, length=(.05, .13), width=.042, tip="0F070A"), seed=28, ragged=.05)
    f.add("Clothing", brush(S, [(.0, .75, .12, .065, 2), (.0, .6, .30, .085, -1), (.02, .8, .52, .075, 1), (.0, .6, .72, .085, 1), (.0, .75, .90, .060, -2)], "1A070C", 29, closed=False), crease=85)
    f.add("Clothing", box((.030, .044, .014), BRONZE, euler(-8, 0, 40), (0, 1.092, .166), .006), crease=48)
    # loose grey hair on both sides of the face
    for s in (1, -1):
        for k, (x, L, w) in enumerate(((.088, .25, .040), (.104, .30, .046), (.112, .20, .040))):
            z = .075 - .028 * k
            f.add("Head", tail([(s * x, 1.330, z), (s * (x + .016), 1.330 - L * .4, z + .020), (s * (x + .010), 1.330 - L * .75, z + .050), (s * (x - .004), 1.330 - L, z + .050)], [(s, 0, 1.2 - .5 * k)] * 4, w, ("A9A296", "8C867C", "77726C")[k], "3E3A38", 12, 4, seed=5 * k + s + 2, thick=.010), crease=60)
    # a deep head cloth over it all
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 44, endpoint=False)
    c = np.cos(np.radians(az))
    low = np.interp(c, [-1, -.5, .1, .55, 1], [-52, -46, -30, 14, 44])
    lift = np.interp(c, [-1, 0, .6, 1], [.030, .022, .020, .030])
    H = np.array([f.around(both, (0, 1.352, -.012), np.c_[az, low + (87 - low) * t], .008 + lift * (1 - .5 * t) + .010 * np.sin(np.pi * t)) for t in np.linspace(0, 1, 11)])
    f.add("Head", grid(H, wash("1E0B11", "5A1822", "7E2832", 31, 7, .45, .25)(H), closed=True), crease=85)
    f.add("Head", grid((H * [.965, 1, .965] + [0, -.004, 0])[:, ::-1], "17090C", closed=True), crease=85)
    f.add("Head", tube(H[0], .007, "240C12", 6, closed=True), crease=85)
    f.add("Head", brush(H, [(.0, .8, .10, .050, 1), (.0, .75, .33, .065, -1), (.0, .8, .60, .070, 1), (.0, .8, .87, .050, -1)], "1A070C", 32), crease=85)
    keepsakes(f)
    mirror(f)


def apron(f, colour=BONE, low="4A4034", light=BONE_HIGH, rows=((.20, .232, .264, .20, 0, .004), (.45, .214, .218, .18, 0, .002), (.68, .184, .166, .15, 0, 0), (.83, .164, .150, .14, 0, 0)), half=(38, 44), seed=25, marks=None):
    """A long worn apron in front."""
    rows = refine(np.array(rows, float), 16)
    h = np.interp(rows[:, 0], [rows[0, 0], rows[-1, 0]], half)
    A = shell(rows, "FFFFFF", -h, h, 26, lambda a, t: .045 * t ** 1.3 * np.sin(9 * a + 1.1 * np.sin(2 * a))).G
    A[..., 1] += .035 * noise(26, 3, seed, False) * np.linspace(1, 0, 16)[:, None] ** 2
    C = wash(low, colour, light, seed, 9, .5)(A)
    f.add("Clothing", grid(A, C), crease=85)
    f.add("Clothing", grid(A[:, ::-1] * [.985, 1, .985], low), crease=85)
    f.add("Clothing", fray(A[0], C[0].mean(0), "221B17", 16, (.03, .08), .030, seed, centre=(0, 0, 0), closed=False), crease=85)
    f.add("Clothing", brush(A, marks or [(.0, .6, .16, .05, 1), (.05, .5, .55, .065, -1), (.0, .75, .86, .045, 0)], mix(low, BLACK, .5), seed + 1, closed=False), crease=85)
    return A


def keepsakes(f):
    """Small things on a cord at the waist: a key, rings, a locket, a button."""
    f.add("Clothing", tube(loop(.172, .160, .148, .815, 0, 40, tilt=-.006), .008, LEATHER_LOW, 6, closed=True), crease=85)
    for k, (x, L) in enumerate(((-.095, .11), (-.050, .15), (.0, .12), (.050, .165), (.098, .10))):
        z = .160 * np.sqrt(max(1 - (x / .19) ** 2, 0)) + .020
        a, b = V3(x, .812, z), V3(x * 1.05, .812 - L, z + .020)
        P = lambda s, crease=60: f.add("Clothing", s, crease=crease)
        P(tube([a, b], .0030, STRING, 4))
        if k == 0:                                      # a key
            P(ring_round(b + [0, -.012, 0], (0, 0, 1), .012, .0038, IRON, 12)); P(tube([b + [0, -.024, 0], b + [0, -.070, 0]], .0042, IRON, 6)); P(box((.016, .014, .006), IRON, None, b + [.009, -.062, 0], .002))
        elif k == 1:                                    # a locket
            P(blob(b + [0, -.018, 0], (.016, .020, .007), BRONZE, 7, 12), 85)
        elif k == 2:                                    # two rings
            P(ring_round(b + [0, -.010, 0], (.3, 0, 1), .011, .0032, BRONZE, 12)); P(ring_round(b + [.004, -.022, .003], (-.5, 0, 1), .010, .0030, STEEL, 12))
        elif k == 3:                                    # a lock of hair
            P(tail([b, b + [0, -.03, .003], b + [.003, -.06, 0]], [(0, 0, 1)] * 3, .014, "5A3A24", "2A1A12", 6, 3, seed=5, thick=.005)); P(ring_round(b + [0, -.004, 0], (0, 1, 0), .007, .003, WINE, 10))
        else:
            P(blob(b + [0, -.012, 0], (.012, .012, .004), BONE_HIGH, 6, 10), 85)


def mirror(f):
    """A small old hand mirror, nearly blind."""
    P = lambda s, crease=50: f.add("Offered parcel", s.move(R, at), crease=crease)
    R, at = euler(-30, 8, -8), HAND + [0, .005, .030]
    a = np.linspace(0, 2 * np.pi, 28, endpoint=False)
    c, rx, ry = V3(0, .135, 0), .060, .074
    oval = lambda k, z: np.stack([c[0] + rx * k * np.sin(a), c[1] + ry * k * np.cos(a), np.full(28, z)], -1)
    P(tube([(0, -.055, 0), (0, -.01, 0), (0, .066, 0)], [.010, .0085, .012], BRONZE_LOW, 8), 85); P(blob((0, -.060, 0), (.014, .011, .011), BRONZE, 6, 8), 85)
    G = np.stack([oval(k, .005) for k in (.95, .7, .4, .02)])
    C = mix("2E3A44", "93A5A8", np.clip(smooth(-.07, .08, G[..., 0] * .6 + (G[..., 1] - c[1]) * .8) + .10 * np.sin(G[..., 1] * 90), 0, 1))
    g = grid(G, C, closed=True)
    n = np.cross(g.V[g.T[0, 1]] - g.V[g.T[0, 0]], g.V[g.T[0, 2]] - g.V[g.T[0, 0]])
    P(Shape(g.V, g.T if n[2] > 0 else g.T[:, ::-1], g.C), 85); P(fan(oval(1, -.007), BRONZE_LOW), 85); P(fan(oval(1, -.007)[::-1], BRONZE_LOW), 85)
    P(tube(oval(1.02, 0), .0095, BRONZE, 8, closed=True), 85)
    P(ribbon(np.array([c + [-.018 + t * .022, t * .042, .0075] for t in np.linspace(-1, 1, 6)]), (0, 0, 1), .007, "D5DEDC", .001, np.sin(np.linspace(.3, 2.84, 6))), 85)


def apothecary(f):
    bare(f, "Offered tincture")
    hide_legs(f, "Hip", "Knee")
    linen, peat, peat_low, peat_light, honey, mint = "DCCB9A", "43362A", "17110E", "6B5A44", "C9B45E", "6BB797"
    limbs(f, peat, linen, "9A7050", peat_low, peat_low, "241A14")
    arms(f, peat, peat_low, peat_light, (.062, .070, .062), (.058, .056, .054), .74, bell=.018, lining="6E6040", seed=41)
    calm(f, "9A7050", "3A241A", weary=.75, open_=.58, mouth=.5)
    G = cloth(f, [(.06, .250, .222, .245, 0, .008), (.32, .212, .188, .200, 0, .004), (.60, .172, .154, .155, 0, 0), (.82, .152, .138, .134, 0, 0), (1.0, .170, .146, .142, 0, 0), (1.09, .164, .134, .126, 0, 0), (1.16, .108, .102, .096, 0, 0)], 26,
              wash(peat_low, peat, peat_light, 42, 8), 72, 8, .05, torn=dict(count=40, length=(.02, .06), width=.030, tip="0F0B09"), seed=43)
    f.add("Clothing", brush(G, [(.0, .5, .22, .070, -1), (.0, .65, .38, .065, 1), (.0, .55, .55, .085, 1), (.02, .6, .76, .070, -2)], "0F0B09", 44), crease=85)
    apron(f, linen, "6A5838", "EADDB2", ((.15, .238, .226, .20, 0, .006), (.42, .206, .190, .18, 0, .003), (.68, .168, .154, .15, 0, 0), (.84, .156, .143, .14, 0, 0), (1.04, .166, .148, .14, 0, 0)), (44, 40), 45,
          [(.0, .46, .14, .055, 1), (.04, .40, .46, .075, -1), (.0, .52, .84, .05, 0)])
    for s in (1, -1):
        f.add("Clothing", ribbon(curve([(s * .098, 1.03, .158), (s * .104, 1.10, .140), (s * .100, 1.160, .02), (s * .092, 1.09, -.140), (s * .05, .85, -.150)], 14), unit(curve([(0, .3, 1), (0, 1, .6), (0, 1, 0), (0, .3, -1), (0, 0, -1)], 14)), .024, "A8966A", .007), crease=60)
    f.add("Clothing", band([(.785, .172, .162, .15, 0, 0), (.825, .170, .160, .148, 0, 0)], LEATHER_LOW))
    wrap(f, linen, "7A6A46", seed=46, r=.024)
    # small vials on the belt, a worn folio at the hip
    for d, fill in ((-46, honey), (-22, "8A5A38"), (4, "7C8A56"), (30, honey)):
        q = np.radians(d)
        at = V3(.180 * np.sin(q), .755, .172 * np.cos(q))
        f.add("Clothing", lathe([(0, -.036), (.014, -.036), (.016, -.030), (.016, .012), (.009, .022), (.010, .028), (0, .028)], [mix(fill, BLACK, .5), fill, fill, fill, "B9B49C", "B9B49C", "B9B49C"], 10, None, at), crease=50)
        f.add("Clothing", tube([at + [0, .024, 0], at + [0, .042, 0]], .008, "7A5A3A", 7), crease=50)
    R = euler(-8, 66, -8)
    f.add("Clothing", (box((.115, .150, .024), LEATHER, None, (0, 0, 0), .006) + box((.106, .142, .020), "BDAE88", None, (.008, 0, 0), .003)).move(R, (.215, .60, .075)), crease=48)
    f.add("Clothing", cord([(.170, .805, .04), (.200, .74, .07), (.214, .675, .075)], .0045, LEATHER_LOW, 7), crease=85)
    # a plain head cloth, knotted behind
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 44, endpoint=False)
    c, t = np.cos(np.radians(az)), np.linspace(0, 1, 10)
    low = np.interp(c, [-1, -.4, .3, 1], [-34, -20, 14, 40])
    H = np.array([f.around(both, (0, 1.352, -.012), np.c_[az, low + (87 - low) * k], .010 + .008 * np.sin(np.pi * k) + .010 * (1 - k) ** 2 * np.interp(c, [-1, 0], [1, 0])) for k in t])
    f.add("Head", grid(H, wash("6A5C40", linen, "EADDB2", 46, 7, .4, .2)(H), closed=True), crease=85)
    f.add("Head", tube(H[0], .006, "6A5C40", 6, closed=True), crease=85)
    f.add("Head", brush(H, [(.0, .7, .13, .045, 1), (.0, .8, .36, .055, -1), (.0, .75, .62, .060, 1), (.0, .7, .88, .040, -1)], "3A2E20", 47), crease=85)
    f.add("Head", blob((0, 1.300, -.142), (.026, .022, .020), linen, 6, 9), crease=85)
    for s in (1, -1):
        f.add("Head", tail([(s * .010, 1.300, -.148), (s * .040, 1.265, -.172), (s * .060, 1.205, -.180)], [(0, .3, -1)] * 3, .050, linen, "6A5C40", 8, 4, seed=48 + s), crease=60)
    herbs(f, honey, linen)
    P = lambda s, crease=60, glow=0: f.add("Offered tincture", s, crease=crease, glow=glow)
    at = HAND + [0, .012, .022]
    P(lathe([(0, -.040), (.032, -.040), (.044, -.020), (.046, .008), (.036, .034), (.017, .050)], ["6A4A1E", "8A6428", "B08A3A", "D2B456", "D8CC94", "CFC8AC"], 16, None, at), 85, glow=.12)
    P(lathe([(.016, .048), (.014, .066), (.014, .082), (.020, .086), (.019, .094), (0, .094)], "BDB596", 12, None, at)); P(tube([at + [0, .088, 0], at + [0, .114, 0]], .0125, "7A5A3A", 8))
    P(tail([at + [.0, .062, .018], at + [.010, .040, .040], at + [.014, .0, .050], at + [.018, -.045, .048]], [(0, .3, 1), (0, .2, 1), (0, 0, 1), (0, 0, 1)], .013, mint, "2E5A4A", 10, 2, seed=3, thick=.003)); P(ring_round(at + [0, .060, 0], (0, 1, 0), .017, .004, mint))


def herbs(f, honey, linen):
    """Dried stalks tied in a bundle, carried slantwise on the back."""
    rng = np.random.default_rng(7)
    P = lambda s, crease=85: f.add("Clothing", s, crease=crease)
    a, b = V3(-.165, .62, -.205), V3(.155, 1.36, -.225)
    way = unit(b - a)
    side = unit(np.cross(way, [0, 0, 1]))
    for k in range(20):
        u, v = rng.uniform(-1, 1), rng.uniform(-1, 1)
        L = rng.uniform(.82, 1.12)
        mid = a + (b - a) * .45
        path = curve([a + side * u * .055 + V3(0, 0, v * .030), mid + side * u * .026 + V3(0, 0, v * .020), a + (b - a) * L + side * u * .115 + V3(0, 0, v * .055 - .02)], 10)
        P(tube(path, .0048, ("6E5E38", "55492E", "7E6E44")[k % 3], 5))
        for j in range(6, 10):
            for w in (1, -1):
                if k % 3 == 0:
                    P(blob(path[j] + side * w * .008, (.007, .016, .007), honey, 4, 6))
                elif k % 3 == 1 and j % 2:
                    q = path[j]
                    P(ribbon(curve([q, q + side * w * .022 + way * .018, q + side * w * .045 + way * .014], 5), (0, .2, -1), .020, "6E6B3E", .002, np.sin(np.linspace(.25, 2.95, 5))))
        if k % 3 == 2:
            P(blob(path[-1], (.018, .016, .018), linen, 5, 8, bump=.25, seed=k), 60)
    for t in (.36, .54):
        P(ring_round(a + (b - a) * t, way, .042, .008, LEATHER_LOW))
    P(ribbon(curve([(-.150, .84, .100), (-.03, .95, .172), (.095, 1.07, .160), (.135, 1.135, .03), (.10, 1.08, -.135), (.0, .95, -.170), (-.09, .80, -.170)], 24), unit(curve([(-.8, 0, .6), (0, 0, 1), (.3, .3, 1), (.3, 1, .2), (.3, .4, -1), (0, 0, -1), (-.3, 0, -1)], 24)), .034, LEATHER_LOW, .008))


def scout(f):
    bare(f, "Folded coat")
    hide_legs(f, "Hip")
    linen, linen_low, blue, blue_low, blue_light = "B9AF99", "5A554E", "34405A", "10131D", "5A6784"
    skin = "B89C88"
    limbs(f, linen, linen, skin, "5A5148", "5A5148", "2A2220")
    arms(f, linen, linen_low, "CFC5AC", (.058, .062, .054), (.050, .046, .042), .72, bell=.004, lining=linen_low, torn=.05, seed=51)
    calm(f, skin, "4A3A2E", weary=1.0, open_=.60, mouth=-.5, shade="4A3238")
    hair_cap(f, "4E3E32", "211A18", [(.0, .85, .05, .035, 2), (.0, .8, .20, .040, 1), (.0, .8, .80, .040, -1), (.0, .7, .5, .06, 0)], seed=52)
    rng = np.random.default_rng(4)
    for k in range(9):                                  # loose strands
        a = np.radians(-70 + 17 * k)
        root = f.around(np.concatenate([f.head, f.hair]), (0, 1.352, -.012), [(np.degrees(a), 38)], .012)[0]
        P = curve([root, root + [.02 * np.sin(a), -.030, .016 * np.cos(a)], root + [.022 * np.sin(a) + rng.normal() * .012, -.075 - rng.uniform(0, .03), .012 * np.cos(a)]], 6)
        f.add("Head", tube(P, np.interp(np.linspace(0, 1, 6), [0, .3, 1], [.010, .012, .002]), "3E3028", 5), crease=85)
    # a thin shirt
    G = cloth(f, [(.31, .216, .238, .185, 0, .010), (.60, .164, .150, .152, 0, .004), (.80, .138, .130, .126, 0, 0), (1.0, .160, .140, .134, 0, 0), (1.09, .156, .128, .120, 0, 0), (1.16, .104, .098, .092, 0, 0)], 20,
              wash(linen_low, linen, "CFC5AC", 53, 8), 60, 8, .05, torn=dict(count=26, length=(.03, .09), width=.034, tip="2A2726"), seed=54, ragged=.05)
    f.add("Clothing", brush(G, [(.0, .5, .05, .045, .6), (.0, .6, .16, .050, 1), (.0, .7, .32, .060, -1), (.02, .75, .54, .065, 1), (.0, .6, .76, .055, -1), (.0, .42, .93, .055, -.6)], "2A2726", 55), crease=85)
    f.add("Clothing", band([(.755, .154, .144, .140, 0, 0), (.785, .152, .142, .138, 0, 0)], LEATHER_LOW))
    f.add("Clothing", tube([V3(-.168, .775, .07), V3(-.188, .60, .095)], .017, LEATHER, 9), crease=50)      # a spyglass
    for t in (.0, .5, 1.0):
        f.add("Clothing", ring_round(V3(-.168, .775, .07) + V3(-.020, -.175, .025) * t, (-.020, -.175, .025), .018, .0045, BRONZE), crease=85)
    # strips of cloth wound round shins and hands
    for s in (1, -1):
        x, z1, z0 = s * .10, .115 if s > 0 else .085, .035 if s > 0 else -.02
        for k in range(6):
            t = k / 5
            f.add(f"Knee {s}", ring_round(V3(x, .33 - .21 * t, z1 + (z0 - z1) * t), (.18 * (-1) ** k, 1, .3), .066 - .006 * t, .011, ("6E6658", "5A5348")[k % 2], 14), crease=85)
        at, way = (V3(.158, .828, .385), V3(-.02, -.02, .3)) if s > 0 else (V3(-.177, .718, .292), V3(.0, -.13, .3))
        for k in range(4):
            f.add(f"Elbow {s}", ring_round(at + unit(way) * (.017 * k - .055), way + V3(.1 * (-1) ** k, .06, 0), .047, .0095, ("8C8370", "6E6658")[k % 2], 14), crease=85)
    # one long scarf, drawn up to the chin
    wrap(f, blue, blue_low, 56, .122, 1.165, .036, 3)
    f.add("Clothing", tail([(-.02, 1.14, -.13), (-.075, 1.04, -.205), (-.110, .88, -.250), (-.150, .72, -.310), (-.170, .60, -.40)], [(-.1, .5, -1), (-.1, .3, -1), (-.2, .4, -1), (-.2, .5, -1), (-.1, .7, -1)], .150, blue, blue_low, 20, 8, seed=58, thick=.012), crease=60)
    f.add("Clothing", tail([(.05, 1.13, .12), (.085, 1.05, .172), (.090, .96, .178), (.092, .88, .172)], [(.3, .4, 1), (.3, .1, 1), (.2, 0, 1), (.2, 0, 1)], .125, blue_light, blue_low, 14, 7, seed=57, thick=.012), crease=60)
    # a paper tag on its string
    P = lambda s, crease=60: f.add("Folded coat", s, crease=crease)
    at = HAND + V3(.0, -.012, .045)
    P(cord([at, at + [.012, -.030, .012], at + [.006, -.068, .012]], .0034, STRING, 8), 85)
    P(plate(.050, .078, "C9B78E", at + V3(.006, -.062, .014), euler(-10, 14, 5), thick=.005)); P(write("1", at + V3(.016, -.128, .0245), (-1, 0, 0), (0, 1, 0), .036, BLACK, thick=.2).move(None, (0, 0, .004)))


BUILD = dict(WanderingVillager=villager, SoulBroker=broker, BargainHag=hag, Apothecary=apothecary, CoatScout=scout)


def build(name):
    f = Figure(name, BASE, STANCE)
    BUILD[name](f)
    f.finish()
    return f


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "look":
        jobs = []
        for n in a[2:] or list(BUILD):
            f = build(n)
            print(n, f.n, "->", len(f.p.pos), "drawn", len(np.unique(f.p.tri)), "triangles", len(f.p.tri))
            jobs += [look.job(f.bank, "None_", yaw=y, pitch=p, w=420, h=560, scale=300, focus=(0, .83, 0), ss=2) for y, p in ((19, 24), (155, 24), (19, look.GAME))]
        im = look.shots(jobs)
        look.col([look.row(im[i:i + 3]) for i in range(0, len(im), 3)]).save(a[1])
    else:
        for n in BUILD:
            f = build(n)
            f.bank.save(f.path)
            print("wrote", f.path.name)
