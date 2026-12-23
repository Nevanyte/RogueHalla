#!/usr/bin/env python3
"""The archivists: one build function for each region and one for the ground between them, from the base commit.

    archivists.py                 write all six banks
    archivists.py look OUT [NAME...]   quick picture without writing anything
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
import look
from ink import *

FREE = V3(-.18, .71, .325)
PARTED = lambda c: np.interp(c, [-1, -.3, .3, .8, 1], [-38, -24, 4, 32, 40])       # hair that is parted in the middle
PAGE, PAGE_LOW = "D9CDAE", "8E7F62"


# ---------------------------------------------------------------- what they hold
def ledger(f, cover, page=PAGE, low=PAGE_LOW, writing="2A2320", seed=1):
    """The open folio, old and used: dark edges, a few lines drawn with a brush."""
    H = "Held folio"
    for k in np.unique(f.lab[f.find(H)]):
        i = np.where(f.lab == k)[0]
        n = len(i)
        if n in (720, 240, 180, 360):
            f.paint(i, {720: cover, 240: cover, 180: mix(low, page, .5), 360: page}[n], .7)
        else:
            f.hide(i)
        if n == 360:
            P = f.P[i]
            lo, hi = P.min(0), P.max(0)
            q = (P - lo) / (hi - lo)
            edge = np.maximum(np.abs(q[:, 0] - .5), np.abs(q[:, 2] - .5)) * 2
            f.p.set_linear(i, mix(f.p.linear()[i], low, .75 * smooth(.72, 1, edge)))
            write_page(f, i, lo, hi, writing, seed + k)


def write_page(f, pages, lo, hi, colour, seed, rows=5):
    rng = np.random.default_rng(seed)
    x0, x1, z0, z1 = lo[0] + .1 * (hi[0] - lo[0]), hi[0] - .1 * (hi[0] - lo[0]), lo[2] + .16 * (hi[2] - lo[2]), hi[2] - .14 * (hi[2] - lo[2])
    for r in range(rows):
        x, z = x0, z0 + (z1 - z0) * r / (rows - 1)
        while x < x1 - .03:
            L = min(rng.uniform(.03, .085), x1 - x)
            u = np.linspace(0, 1, 5)
            P = f.cast(pages, np.c_[x + L * u, 0 * u, z + .002 * np.sin(u * 5 + r)], (0, 1, 0))
            if not np.isnan(P[:, 1]).any():
                f.add("Held folio", ribbon(P + [0, .003, 0], (0, 1, 0), .0105, colour, .001, [.5, 1.1, .8, 1, .2]), crease=85)
            x += L + rng.uniform(.010, .020)


def number(text, at, R=None, size=.050, colour="C9B78E"):
    """A small old paper tag with a number in ink."""
    return numbered(text, size, size * 1.5, colour, BLACK, (0, 0, 0), None, .56).move(R, at)


def ice(f):
    """Rime on the front edge and the corners of the folio."""
    rng = np.random.default_rng(4)
    white, deep = "DCE9EC", "8FB4C6"
    for x in np.r_[np.linspace(-.03, .06, 7), np.linspace(.16, .355, 14)]:
        r = rng.uniform(.007, .015)
        f.add("Held folio", blob((x, .860, .558 + rng.uniform(-.012, .004)), (r * 1.5, r * .6, r), mix(deep, white, rng.uniform(.3, 1)), 4, 6, euler(*rng.uniform(-40, 40, 3))), crease=20)
    for x in rng.uniform(-.02, .345, 11):
        L = rng.uniform(.02, .06)
        f.add("Held folio", lathe([(0, -L), (.004, -L * .5), (.009, 0), (0, .006)], [white, "B9D3DD", deep, white], 6, None, (x, .846, .560)), crease=20)


def small_tray(f, wood, wood_low, wrap_, string, second):
    """A little wooden tray with things to give away: two packets, a letter, an apple."""
    J, c = "Elbow -1", V3(-.235, .762, .375)
    P = lambda s, crease=60: f.add(J, s, crease=crease)
    P(lathe([(0, 0), (.108, 0), (.126, .010), (.130, .026), (.122, .027), (.114, .013), (0, .012)], [wood_low, wood_low, wood_low, wood, wood, wood_low, mix(wood, wood_low, .4)], 26, None, c))
    top = c + [0, .012, 0]
    P(parcel((.075, .046, .060), top + [.040, .024, -.040], wrap_, string, 18)); P(parcel((.056, .060, .050), top + [-.052, .031, -.034], second, wrap_, -14))
    P(apple(top + [-.036, .028, .052], .031, "8E2F2A", "4F5A34"), 85)
    P(box((.080, .005, .052), "D6CAAA", euler(-6, 24, 0), top + [.040, .010, .046], .002)); P(blob(top + [.040, .015, .046], (.009, .004, .009), WINE, 5, 8), 85)


def swollen(f, page, damp, dark, writing):
    """Leaves that have drunk water: wavy, stained from the edges, a few drops below."""
    rng = np.random.default_rng(9)
    lift = lambda U, V, k, side: .850 + .010 * k * (.35 + (U if side else 1 - U)) + .012 * np.sin(5.2 * V + k * .9 + side) * (U if side else 1 - U) + .008 * np.sin(6 * U + k)
    for side, (x0, x1) in enumerate(((-.035, .150), (.158, .345))):
        for k in range(5):
            U, V = np.meshgrid(np.linspace(0, 1, 11), np.linspace(0, 1, 9), indexing="ij")
            X, Z = x0 + (x1 - x0) * U + rng.uniform(-.008, .008), .275 + .275 * V + rng.uniform(-.008, .008)
            stain = np.clip(1.25 * np.maximum(np.abs(V - .5) * 2, U if side else 1 - U) ** 4 + .25 * np.sin(4 * U + 3 * V + k), 0, 1)
            f.add("Held folio", grid(np.stack([X, lift(U, V, k, side), Z], -1)[:, ::-1], mix(mix(page, damp, .75 * stain), dark, .6 * smooth(.75, 1, stain))[:, ::-1]), crease=85)
        for row in range(4):
            v, a = .2 + .19 * row, .14
            while a < .84:
                b = min(a + rng.uniform(.16, .42), .88)
                u = np.linspace(a, b, 6)
                P = np.stack([x0 + (x1 - x0) * u, lift(u, v, 4, side) + .006, .275 + .275 * v + 0 * u], -1)
                f.add("Held folio", ribbon(P, (0, 1, 0), .0115, mix(writing, damp, .2 + .12 * row), .001, [.5, 1.1, .8, 1, .7, .2]), crease=85)
                a = b + .07
    for x, y in ((.03, .03), (.21, .02), (.30, .045)):
        f.add("Held folio", lathe([(0, -.018), (.008, -.008), (.006, .002), (0, .016)], ["B9C9BE", "8FA79E", "B9C9BE", "B9C9BE"], 7, None, (x, .842 - y, .558)), crease=85)


def tally_board(f, wood, wood_low, chalk):
    """A small slate in a worn frame, full of strokes."""
    R, at, w, h = euler(-32, -10, -4), V3(-.232, .775, .335), .180, .225
    s = box((w, h, .012), "1C1D22", None, (0, 0, 0), .003)
    for k in (1, -1):
        s = s + box((.020, h + .024, .024), wood, None, (k * w / 2, 0, .002), .005) + box((w + .024, .020, .024), mix(wood, wood_low, .35), None, (0, k * h / 2, .002), .005)
    for k in range(6):
        r, c = divmod(k, 2)
        s = s + write("tally" if k < 5 else "tally3", (w * .38 - c * w * .43, h * .19 - r * h * .295, .0065), (-1, 0, 0), (0, 1, 0), h * .235, mix(chalk, "1C1D22", .12 * r), .12)
    f.add("Elbow -1", s.move(R, at), crease=40)
    f.add("Elbow -1", tube(curve([at + R @ V3(-.05, h / 2, 0), at + R @ V3(0, h / 2 + .04, -.01), at + R @ V3(.05, h / 2, 0)], 9), .005, wood_low, 6), crease=85)


def stamp(f, wood, wood_low, wax):
    """An old hand stamp, held upright."""
    s = lathe([(0, 0), (.030, 0), (.032, .012), (.019, .020), (.012, .040), (.014, .070), (.022, .086), (.024, .102), (.016, .116), (0, .120)],
              [BLACK, BLACK, IRON, wood_low, wood_low, wood, wood, wood, mix(wood, BONE, .3), wood], 14)
    s = s + box((.084, .020, .062), wood, None, (0, -.010, 0), .005) + box((.078, .010, .056), wax, None, (0, -.024, 0), .003)
    f.add("Elbow -1", s.move(euler(-14, 20, 10), FREE + [-.014, -.062, .036]), crease=50)


# ---------------------------------------------------------------- the six
def frost(f):
    undress(f)
    hide_legs(f, "Hip")
    tuck(f, .24)
    coat, coat_low, coat_light, fur, fur_low, rime = "303E5C", "0F1524", "61718F", "7E5C44", "2A1D17", "B9CBD3"
    limbs(f, coat, fur, "C08E72", coat_low, "4A3426", "2E2219")
    arms(f, coat, coat_low, coat_light, (.068, .076, .066), (.062, .060, .058), .82, bell=.006, lining=fur_low, torn=None, seed=61)
    for s, wrist in ((1, V3(.177, .838, .312)), (-1, V3(-.180, .752, .232))):
        way = V3(-.03 * s, -.03, .23)
        f.add(f"Elbow {s}", fray(ring_path(wrist, way, .070, 14), fur, fur_low, 16, (.016, .032), .026, 62 + s, centre=wrist, down=unit(way), flare=.25, hair=True), crease=85)
        f.add(f"Elbow {s}", fluff(ring_path(wrist, way, .062, 14), .024, fur, fur_low, seed=20 + s, sides=7), crease=85)
    calm(f, "C08E72", "3B2A22", weary=.55, open_=.66, mouth=.15)
    ledger(f, "2A3552", seed=3)
    G = cloth(f, [(.15, .272, .240, .262, 0, .014), (.42, .238, .206, .222, 0, .008), (.66, .204, .178, .184, 0, .002), (.82, .188, .166, .164, 0, 0), (1.0, .200, .172, .164, 0, 0), (1.10, .190, .158, .148, 0, 0), (1.17, .125, .112, .106, 0, 0)], 22,
              wash(coat_low, coat, coat_light, 63, 8), 64, 8, .045, torn=dict(count=40, length=(.02, .09), width=.030, tip=coat_low), seed=64, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .55, .07, .070, 1), (.0, .62, .22, .065, -1), (.0, .5, .36, .080, 1), (.02, .6, .55, .075, -1), (.0, .55, .74, .070, 1), (.0, .6, .91, .060, -1)], BLACK, 65), crease=85)
    f.add("Clothing", brush(G, [(.0, .20, .02, .060, .4), (.0, .16, .15, .070, -.4), (.0, .22, .30, .060, .4), (.0, .18, .47, .080, 0), (.0, .2, .65, .070, .3), (.0, .17, .83, .070, -.3), (.0, .15, .97, .050, 0)], rime, 66, lift=.008), crease=85)
    f.add("Clothing", band([(.775, .206, .182, .178, 0, 0), (.825, .204, .180, .176, 0, 0)], LEATHER_LOW))
    # fur over the shoulders: one calm mass, tufts only along its edge
    cape = drape(f, shell(refine([(1.00, .286, .214, .204, 0, 0), (1.09, .262, .192, .184, 0, 0), (1.145, .205, .160, .148, 0, 0), (1.185, .140, .130, .118, 0, 0)], 9), "FFFFFF", columns=48).G)
    cape[..., 1] += .018 * noise(48, 5, 67) * np.linspace(1, 0, 9)[:, None] ** 2
    C = wash(fur_low, fur, "A98668", 68, 7, .35, .3)(cape)
    f.add("Clothing", grid(cape, C, closed=True), crease=85)
    f.add("Clothing", fray(cape[0], C[0], fur_low, 52, (.025, .065), .036, 67, centre=(0, 1.0, 0), flare=.30, hair=True), crease=85)
    f.add("Clothing", brush(dyed(cape, C), [(.0, .75, v, .040, .5) for v in (.10, .40, .60, .88)], fur_low, 69), crease=85)
    # a deep hood with fur round the face
    H = hood(f, coat_low, coat, coat_light, "141A2A", [(.05, .85, .12, .055, 1), (.0, .8, .33, .070, -1), (.0, .85, .60, .075, 1), (.05, .85, .86, .055, -1)], 70, line=(-62, -60, -56, -26, 40), lift=(.034, .030, .028, .036))
    face_ = np.r_[H[0, 35:], H[0, :10]]
    mid = V3(0, 1.335, .06)
    out = unit((face_ - mid) * [1, 1, .2])
    f.add("Head", fray(face_ + out * .014 + [0, 0, -.006], fur, mix(fur, fur_low, .8), 40, (.022, .048), .030, 71, centre=mid, down=out, flare=0, closed=False, hair=True), crease=85)
    f.add("Head", fluff(face_, .023, "A98668", fur_low, seed=5, sides=7, closed=False), crease=85)
    cowl(f, fur, fur_low, "A98668", 73, .140, 1.135, 1.225)
    # a broad strap across the chest with number tags, one tag in the free hand
    x = np.linspace(-.165, .165, 16)
    y = np.interp(x, [-.165, .165], [.985, .825])
    q = np.array([(G[i, :, 2] * (np.abs(G[i, :, 0]) < 9)).max() for i in range(len(G))])
    z = np.interp(y, G[:, 0, 1], q) * np.sqrt(1 - (x / .245) ** 2) + .012
    f.add("Clothing", ribbon(np.c_[x, y, z], unit(np.c_[x * 3.2, 0 * x + .1, 0 * x + 1]), .040, LEATHER_LOW, .008), crease=60)
    for k, text, turn in ((3, "7", -5), (7, "8", 4), (11, "9", -3)):
        f.add("Clothing", number(text, (x[k], y[k] - .004, z[k] + .012), euler(-12, x[k] * 170, turn), .056, "D6C7A0"))
    f.add("Elbow -1", cord([FREE + [0, -.015, .04], FREE + [-.008, -.045, .050], FREE + [-.004, -.075, .050]], .003, STRING, 7), crease=85)
    f.add("Elbow -1", number("10", FREE + [-.004, -.066, .052], euler(-14, -8, 4), .058, "D6C7A0"))
    ice(f)


def holy(f):
    undress(f)
    hide_legs(f, "Hip", "Knee")
    wine, wine_low, wine_light, ivory, ivory_low, teal, teal_low = "7E2A34", "2F0E15", "AE5A60", "D8CCAF", "7C6C52", "2A8C90", "123F42"
    limbs(f, wine, ivory, "8A5B43", wine_low, wine_low, "3E2620")
    arms(f, wine, wine_low, wine_light, (.064, .070, .064), (.062, .066, .066), .80, bell=.030, lining=ivory, torn=None, seed=81)
    calm(f, "8A5B43", "2B1D1A", weary=.15, open_=.80, mouth=.9, eye="2E1E16")
    hair_cap(f, "3A2822", "171010", [(.0, .85, .07, .040, 2), (.0, .85, .20, .045, 1), (.0, .85, .80, .045, -1), (.0, .85, .93, .040, -2), (.0, .7, .5, .06, 0)], seed=82, front=.012)
    f.add("Head", blob((0, 1.452, -.118), (.056, .050, .054), "34241F", 9, 14, bump=.06), crease=85)
    for k, a in enumerate((-50, 10, 65)):               # the knot of hair, wound in three turns
        f.add("Head", tube(ring_path((0, 1.452, -.118), euler(0, 0, a) @ V3(0, .5, 1), .053, 14), .010, ("171010", "4A342B", "171010")[k], 6, closed=True), crease=85)
    az = np.linspace(0, 360, 36, endpoint=False)
    f.add("Head", tube(f.around(np.concatenate([f.head, f.hair]), (0, 1.345, -.01), np.c_[az, 40 + 8 * np.cos(np.radians(az))], .016), .010, teal, 7, flat=1.5, closed=True), crease=85)
    ledger(f, wine_low, page="E0D5B8", seed=5)
    # an old ivory robe under a long wine coat
    G = cloth(f, [(.09, .232, .215, .215, 0, .015), (.38, .202, .182, .184, 0, .008), (.64, .176, .158, .160, 0, .002), (.82, .160, .146, .142, 0, 0), (1.0, .172, .150, .142, 0, 0), (1.09, .165, .140, .130, 0, 0), (1.16, .110, .104, .096, 0, 0)], 18,
              wash(ivory_low, ivory, "E6DCC2", 83, 7), 50, 7, .035, torn=dict(count=26, length=(.01, .05), width=.028, tip="4A3E30"), seed=84)
    f.add("Clothing", brush(G, [(.0, .5, .035, .055, .6), (.0, .36, .955, .065, -.6)], "4A3A30", 85), crease=85)
    G = cloth(f, [(.07, .272, .244, .288, 0, .010), (.36, .236, .204, .236, 0, .006), (.62, .198, .172, .184, 0, .002), (.82, .176, .158, .154, 0, 0), (1.0, .186, .160, .152, 0, 0), (1.09, .178, .148, .138, 0, 0), (1.165, .118, .110, .102, 0, 0)], 22,
              wash(wine_low, wine, wine_light, 86, 8), 60, 8, .045, gap=([.07, .5, .82, 1.0, 1.165], [40, 32, 20, 19, 26]), lining=ivory, edge=wine_low, torn=dict(count=42, length=(.02, .09), width=.028, tip=wine_low), seed=87, ragged=.02, trail=.03)
    f.add("Clothing", brush(G, [(.0, .6, .10, .070, 2), (.0, .7, .27, .065, -1), (.0, .55, .47, .085, 1), (.0, .62, .70, .070, -2), (.0, .6, .92, .065, 1)], "1C080D", 88, closed=False), crease=85)
    for s in (1, -1):                                   # the ivory lining turned back at the front
        E = G[:, :6] if s > 0 else G[:, :-7:-1]
        w = np.interp(G[:, 0, 1], [.07, .5, .84, .86, 1.165], [1, .8, .35, .75, .5])[:, None, None]
        L = E[:, :1] + (E - E[:, :1]) * w + unit(E * [1, 0, 1]) * (.007 + .010 * np.sin(np.linspace(0, np.pi, 6)))[None, :, None]
        C = wash(ivory_low, ivory, "E6DCC2", 89, 6)(L)
        f.add("Clothing", grid(L if s > 0 else L[:, ::-1], C if s > 0 else C[:, ::-1]), crease=85)
    # a broad sash, tied at the side
    n = 48
    S = shell(refine([(.765, .190, .176, .168, 0, 0), (.80, .186, .176, .166, 0, 0), (.855, .184, .170, .162, 0, 0)], 6), "FFFFFF", columns=n).G
    f.add("Clothing", grid(S, mix(teal_low, teal, np.clip(.62 + .4 * np.sin(np.arange(6)[:, None] * 2.4 + np.linspace(0, 6, n)), 0, 1)), closed=True), crease=85)
    f.add("Clothing", blob((-.130, .805, .135), (.032, .030, .024), teal, 7, 10, bump=.12), crease=85)
    for x, L, w, seed in ((-.150, .40, .070, 3), (-.118, .30, .058, 4)):
        f.add("Clothing", tail([(-.132, .800, .150), (x, .80 - L * .4, .198), (x - .008, .80 - L * .75, .222), (x - .012, .80 - L, .240)], [(-.4, .2, 1)] * 4, w, teal, teal_low, 14, 6, seed=seed, thick=.009), crease=60)
    cowl(f, ivory, ivory_low, "E6DCC2", 90, .138, 1.130, 1.205)
    small_tray(f, "7A563A", "3A261B", "B8A985", "3E2A22", "7A3A3C")


def plague(f):
    undress(f)
    hide_legs(f, "Hip", "Knee")
    linen, linen_low, wool, wool_low, wool_light, honey, mint = "D6C796", "7E7048", "4E3F30", "1A130F", "7E6A52", "A8975C", "5F9F88"
    limbs(f, linen, linen, "C09A7E", linen, linen, "8A5F40")
    arms(f, linen, linen_low, "E6DAB2", (.066, .072, .066), (.062, .062, .060), .84, bell=.018, lining=linen_low, torn=.05, seed=101)
    calm(f, "C09A7E", "6B5746", weary=.9, open_=.34, mouth=.75)
    hair_cap(f, "93826C", "5C4C3C", [], seed=102, front=.010, line=lambda c: np.interp(c, [-1, -.3, .3, .8, 1], [16, 16, 14, 32, 40]))
    f.hide(f.hair)
    # a long linen shirt
    G = cloth(f, [(.12, .245, .232, .225, 0, .015), (.38, .216, .198, .196, 0, .008), (.64, .190, .172, .172, 0, .002), (.82, .176, .160, .154, 0, 0), (1.0, .182, .160, .152, 0, 0), (1.10, .175, .148, .138, 0, 0), (1.17, .118, .108, .100, 0, 0)], 20,
              wash(linen_low, linen, "E6DAB2", 103, 8), 56, 8, .045, torn=dict(count=34, length=(.01, .06), width=.030, tip="4A4028"), seed=104, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .45, .04, .065, 1), (.0, .36, .13, .045, -1), (.0, .42, .93, .070, -1)], "4A3E2A", 105), crease=85)
    # the blanket: old wool, mended more than once, dragging behind
    G = cloth(f, [(.24, .330, .262, .330, 0, -.01), (.50, .312, .240, .284, 0, -.006), (.80, .296, .212, .224, 0, 0), (.98, .294, .204, .200, 0, 0), (1.085, .278, .192, .184, 0, 0), (1.135, .236, .170, .160, 0, 0), (1.172, .150, .138, .130, 0, 0)], 22,
              wash(wool_low, wool, wool_light, 106, 8), 58, 8, .05, gap=([.24, .8, 1.0, 1.17], [54, 44, 30, 16]), lining="6B5A40", edge=wool_low, torn=dict(count=44, length=(.02, .11), width=.032, tip=wool_low), seed=107, ragged=.03, trail=.15, over=True)
    f.add("Clothing", brush(G, [(.0, .6, .06, .075, 1), (.0, .7, .22, .070, -1), (.0, .55, .42, .090, 1), (.0, .65, .60, .080, -1), (.0, .6, .78, .075, 1), (.0, .65, .95, .065, -1)], BLACK, 108, closed=False), crease=85)
    blanket = G
    at, _, _, _ = surface(G, False)
    for u, v, h, w, col in ((3, 5, 5, 6, honey), (10, 2, 4, 5, "8A5F40"), (4, 19, 5, 7, "8A7E58"), (11, 27, 5, 6, honey), (3, 36, 5, 6, "8A5F40"), (9, 47, 5, 5, "8A7E58"), (2, 52, 4, 4, "A89A6C")):
        U, V = np.meshgrid(np.linspace(u, u + h, 7), np.linspace(v, v + w, 7), indexing="ij")     # mended places, sewn on with large stitches
        P, N = at(U + .25 * np.sin(V), V + .2 * np.sin(U * 1.3))
        edge = np.maximum(np.abs(np.linspace(-1, 1, 7))[:, None], np.abs(np.linspace(-1, 1, 7))[None])
        f.add("Clothing", grid(P + N * .006, mix(mix(col, wool_low, .25), mix(col, wool_low, .7), smooth(.6, 1, edge))), crease=85)
        ring = np.vstack([P[0, :-1], P[:-1, -1], P[-1, :0:-1], P[:0:-1, 0]]) + np.vstack([N[0, :-1], N[:-1, -1], N[-1, :0:-1], N[:0:-1, 0]]) * .008
        mid = P.mean((0, 1))
        for k in range(0, 24, 2):
            f.add("Clothing", flat(np.stack([ring[k] + (mid - ring[k]) * q for q in (-.10, .16)]), N[3, 3], .009, "CDBE93"), crease=85)
    neck = cowl(f, wool, wool_low, wool_light, 109, .160, 1.125, 1.210)
    long_hair(f, "93826C", "43362A", "B5A58C", (blanket, neck), seed=7)       # not combed today
    # the folio, thick with damp
    ledger(f, "2E261C", linen, linen_low)
    swollen(f, "E4DAB8", "A3A27A", "55634A", "3A3428")
    f.add("Held folio", tail([(.150, .905, .42), (.152, .900, .545), (.156, .845, .585), (.158, .76, .590), (.166, .69, .596)], [(0, 1, 0), (0, 1, .3), (0, .4, 1), (0, 0, 1), (0, 0, 1)], .020, mint, "2E5A4A", 14, 3, seed=4, thick=.003), crease=60)
    f.add("Elbow -1", ring_round(FREE + [-.012, .018, .018], (.2, -.2, 1), .017, .0045, mint, 12), crease=85)


def fire(f):
    undress(f)
    hide_legs(f, "Hip")
    tuck(f, .34)
    shirt, shirt_low, leather, leather_low, leather_light, skin, soot = "C6BA9C", "5E5546", "8A5A38", "27180F", "B98658", "94664A", "1C1A1C"
    limbs(f, shirt, shirt, skin, "35302F", "35302F", "241D1B", forearm=skin)
    arms(f, shirt, shirt_low, "DDD2B6", (.068, .078, .068), seed=121, rolled=shirt)
    for s in (1, -1):                                   # soot on the bare arms
        i = f.find(f"Elbow {s}")
        P = f.P[i]
        n = np.sin(P @ V3(60, 40, 30)) + np.sin(P @ V3(-35, 70, 55) + 1)
        f.p.set_linear(i, mix(f.p.linear()[i], soot, .55 * smooth(.2, 1.3, n)))
    calm(f, skin, "2E201C", weary=.85, open_=.62, mouth=-.1)
    x = np.linspace(.048, .092, 6)
    f.add("Head", ribbon(f.face(x, 1.298 - .10 * (x - .048), .003), (.4, 0, 1), .016, mix(skin, soot, .62), .001, [.3, 1, .8, .9, .5, .1]), crease=85)
    hair_cap(f, "3A2A24", "151011", [(.0, .8, .06, .035, 2), (.0, .8, .21, .045, 1), (.0, .8, .79, .045, -1), (.0, .7, .5, .06, 0)], seed=122, front=.010)
    # a band round the brow, tied behind; a pencil over the ear
    headband(f, shirt, shirt_low, (12, 34), seed=2)
    for s, L in ((1, .15), (-1, .11)):
        f.add("Head", tail([(s * .012, 1.385, -.150), (s * .036, 1.350, -.180), (s * .055, 1.385 - L, -.196)], [(0, .3, -1)] * 3, .046, shirt, soot, 9, 4, seed=123 + s), crease=60)
    a, b = V3(-.118, 1.352, .075), V3(-.142, 1.372, -.085)
    f.add("Head", tube([a, b], .0075, "A9874E", 6), crease=50); f.add("Head", lathe([(0, .026), (.0075, 0)], [BLACK, "C9B78E"], 6).move(euler(90), a), crease=50)
    ledger(f, "4F3220", seed=7)
    # shirt, trousers, a long leather apron
    G = cloth(f, [(.40, .222, .182, .196, 0, .004), (.60, .200, .168, .172, 0, .002), (.80, .184, .158, .154, 0, 0), (1.0, .192, .164, .154, 0, 0), (1.10, .184, .152, .142, 0, 0), (1.17, .122, .112, .102, 0, 0)], 18,
              wash(shirt_low, shirt, "DDD2B6", 124, 8), 54, 8, .045, torn=dict(count=30, length=(.01, .06), width=.030, tip=soot), seed=125, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .6, .28, .060, 1), (.0, .7, .42, .070, -1), (.0, .75, .57, .070, 1), (.0, .6, .73, .055, -1)], soot, 126), crease=85)
    A = apron(f, leather, leather_low, leather_light, ((.15, .262, .262, .22, 0, .010), (.42, .238, .216, .20, 0, .004), (.68, .208, .182, .17, 0, 0), (.82, .196, .172, .16, 0, 0), (1.06, .204, .178, .16, 0, 0)), (70, 30), 127,
              [(.0, .5, .08, .070, .6), (.02, .62, .28, .075, -.6), (.0, .42, .52, .100, .4), (.0, .58, .76, .080, .5), (.0, .5, .93, .065, -.4)])
    f.add("Clothing", tube(np.vstack([A[::-1, 0], A[0], A[:, -1], A[-1, ::-1]]), .006, leather_low, 6), crease=85)
    at, _, _, _ = surface(A, False)
    for v, w in ((2.0, 3.2), (8.4, 1.8), (13.5, 3.6), (20.6, 2.6)):      # the hem still glows in four places
        k = np.linspace(0, 1, 9)
        P, N = at(.22 + .10 * np.sin(k * 8 + v), v + w * k)
        f.add("Clothing", flat(P + N * .009, N, .017 * np.sin(np.pi * np.clip(k, .04, .96)) ** .6, "FF8C32"), crease=85, glow=.8)
        P, N = at(.62 + .12 * np.sin(k * 8 + v), v + w * k)
        f.add("Clothing", flat(P + N * .008, N, .024 * np.sin(np.pi * np.clip(k, .04, .96)), "8E2F14"), crease=85, glow=.15)
    f.add("Clothing", band([(.775, .208, .186, .170, 0, 0), (.822, .206, .184, .168, 0, 0)], leather_low))
    f.add("Clothing", box((.040, .050, .012), IRON, None, (.0, .80, .188), .004), crease=48)
    for s in (1, -1):
        f.add("Clothing", ribbon(curve([(s * .090, 1.04, .178), (s * .108, 1.12, .150), (s * .105, 1.165, .02), (s * .092, 1.07, -.152), (s * .085, .82, -.166)], 16), unit(curve([(0, .2, 1), (0, .8, .8), (0, 1, 0), (0, .4, -1), (0, 0, -1)], 16)), .030, leather_low, .007), crease=60)
    cowl(f, shirt_low, soot, "8A7E6A", 129, .134, 1.130, 1.200)
    tally_board(f, leather, leather_low, "CFC6B0")


def sentenced(f):
    undress(f)
    hide_legs(f, "Hip", "Knee")
    coat, coat_low, coat_light, bone, bone_low, red, red_low = "464B58", "121318", "7A8090", "C4BAA2", "6E675A", "751E1F", "420F12"
    limbs(f, coat, bone, "BDA695", coat_low, coat_low, BLACK)
    arms(f, coat, coat_low, coat_light, (.058, .062, .054), (.052, .048, .046), .84, bell=.020, lining=red_low, torn=.055, seed=141)
    calm(f, "BDA695", "6E6A68", weary=.7, open_=.56, mouth=-.15, eye="33302E")
    hair_cap(f, "7A7674", "35343A", [(.0, .8, .5, .06, 0), (.0, .8, .42, .05, 1), (.0, .8, .58, .05, -1)], seed=142, front=.010, line=PARTED)
    for s in (1, -1):                                   # combed straight back from a parting
        for k, (e0, a, e) in enumerate(((44, 66, 14), (53, 92, 2), (62, 118, -8), (72, 146, -18))):
            lock(f, [(s * 3, e0), (s * a * .5, e0 - 6), (s * a, e), (s * (a + 30), e - 14)], [], .062, ("9A9692", "7A7674", "8C8884", "6A6766")[k], "35343A", .014 + .002 * k, 14, 4, 5 * k + s + 3)
    f.hide(f.hair)
    ledger(f, red, "CFC6AE", "6E675A", BLACK, seed=9)
    # a long closed coat, narrow to the ground, with a row of small buttons
    G = cloth(f, [(.05, .215, .212, .235, 0, .012), (.34, .176, .170, .182, 0, .008), (.60, .152, .146, .148, 0, .002), (.82, .140, .134, .128, 0, 0), (1.0, .158, .142, .136, 0, 0), (1.09, .156, .132, .124, 0, 0), (1.16, .106, .100, .094, 0, 0)], 20,
              wash(coat_low, coat, coat_light, 143, 8), 50, 8, .04, torn=dict(count=28, length=(.02, .07), width=.026, tip=BLACK), seed=144)
    f.add("Clothing", brush(G, [(.0, .55, .045, .055, .6), (.0, .62, .13, .060, 1), (.0, .58, .87, .060, -1), (.0, .45, .955, .055, -.6)], BLACK, 145), crease=85)
    at, n, c, _ = surface(G)
    h = np.r_[np.linspace(1.12, .80, 10), np.linspace(.74, .06, 9)]      # the coat closes at the side, with a thin red edge and iron clasps
    v = np.interp(h, [.06, .80, 1.12], [-3.4, -3.0, 5.6])
    P, N = at(np.interp(h, G[:, 0, 1], np.arange(n)), v)
    f.add("Clothing", flat(P + N * .006, N, .011, red), crease=85); f.add("Clothing", flat(P + N * .0065 + [.012, 0, 0], N, .014, BLACK), crease=85)
    for k in (1, 3, 5, 7):
        f.add("Clothing", box((.040, .013, .008), "6E675A", euler(0, P[k, 0] * 200, 24), P[k] + N[k] * .010, .003), crease=48)
    # over it an open black mantle that falls from the shoulders, lined in dark red
    G = cloth(f, [(.04, .262, .224, .330, 0, -.010), (.34, .226, .186, .250, 0, -.006), (.62, .204, .164, .188, 0, 0), (.86, .206, .162, .166, 0, 0), (1.0, .212, .166, .160, 0, 0), (1.09, .190, .150, .140, 0, 0), (1.165, .124, .114, .104, 0, 0)], 20,
              wash(BLACK, "1D1E24", "33353E", 146, 8), 50, 8, .05, gap=([.04, .5, .9, 1.165], [62, 54, 40, 18]), lining=red_low, edge=red_low, torn=dict(count=36, length=(.02, .11), width=.030), seed=147, ragged=.02, over=True)
    f.add("Clothing", brush(G, [(.0, .6, .06, .060, 1), (.05, .75, .24, .070, -1), (.0, .55, .43, .080, 1), (.0, .62, .62, .075, -1), (.05, .7, .80, .065, 1), (.0, .6, .95, .055, -1)], "0A0A0D", 148, closed=False), crease=85)
    # a collar that stands up to the ears, grey bone cloth inside it
    collar(f, bone, bone_low, 1.245, .104, 22, .010)
    rows = refine([(1.120, .150, .136, .126, 0, 0), (1.19, .136, .118, .126, 0, -.002), (1.25, .150, .122, .145, 0, -.004), (1.30, .168, .128, .156, 0, -.006)], 9)
    g = np.interp(rows[:, 0], [1.12, 1.19, 1.30], [20, 30, 58])
    K = shell(rows, "FFFFFF", g, 360 - g, 40).G
    K[..., 1] += np.linspace(0, 1, 9)[:, None] ** 2 * (.020 * np.abs(np.cos(np.linspace(0, 2 * np.pi, 40))) ** 6 - .012)
    C = wash(BLACK, "2C2F38", "5A5F6C", 150, 7)(K)
    f.add("Clothing", grid(K, C), crease=85); f.add("Clothing", grid(K * [.965, 1, .965], wash("2A2724", "7E7666", "9A917E", 151, 7, .8)(K)), crease=85)
    f.add("Clothing", tube(np.vstack([K[::-1, 0], K[0], K[:, -1]]), .0055, BLACK, 5), crease=85)
    o = unit(K[-1] * [1, 0, 1])                        # its bone lining is turned over the edge, so that it shows from above
    wide = np.clip(np.sin(np.linspace(0, np.pi, 40)) * 1.5, .06, 1)[:, None] * (1 + .12 * noise(40, 6, 153, False)[:, None])
    F = np.array([K[-1] - o * .010, K[-1] + V3(0, .006, 0), K[-1] + o * .012 + V3(0, .001, 0), K[-1] + o * .018 - wide * V3(0, .022, 0), K[-1] + o * .017 - wide * V3(0, .050, 0)])
    fold = wash("8E8471", bone, "D8CFB8", 154, 6, .4)(F)
    f.add("Clothing", grid(F[::-1], fold[::-1]), crease=85); f.add("Clothing", grid(F, fold), crease=85)
    f.add("Clothing", brush(dyed(K, C), [(.0, .85, .14, .045, 1), (.0, .8, .38, .055, 0), (.0, .8, .62, .055, 0), (.0, .85, .86, .045, -1)], BLACK, 152, closed=False), crease=85)
    f.add("Clothing", band([(.792, .148, .142, .136, 0, 0), (.826, .147, .141, .135, 0, 0)], red_low, 40)); f.add("Clothing", box((.030, .036, .010), "6E675A", None, (0, .809, .146), .003), crease=48)
    # the folio on a thin chain from the belt; its ribbon and seal
    for x in (-.035, .352):
        f.add("Held folio", box((.036, .026, .036), "575048", None, (x, .842, .550), .006))
    r = curve([(.075, .872, .40), (.078, .876, .52), (.08, .858, .572), (.082, .79, .578), (.085, .735, .574)], 16)
    f.add("Held folio", ribbon(r, unit(curve([(0, 1, 0), (0, 1, .1), (0, .6, .8), (0, 0, 1), (0, 0, 1)], 16)), .030, red, .004)); f.add("Held folio", seal((.085, .725, .584), .034, red))
    path = curve([(.118, .800, .130), (.215, .640, .27), (.335, .640, .44), (.356, .830, .548)], 60)
    f.add("Held folio", chain(path, 15, .0125, .0045, "857C6C", "332E29"), crease=85)
    stamp(f, "6B533F", "30231A", red)


def bundle(f, page, low, tape):
    """Finished sheets with uneven edges, written on, held together by one band of string."""
    rng = np.random.default_rng(12)
    s = None
    for k in range(8):                                 # not one of them lies quite straight
        t = box((.126 - .004 * (k % 3), .178 - .007 * (k % 2), .0075), mix(page, low, rng.uniform(.0, .6)), euler(0, 0, rng.uniform(-6, 6)), (rng.uniform(-.007, .007), rng.uniform(-.008, .008), (k - 3.5) * .0084), .003)
        s = t if s is None else s + t
    e = .036
    for y in (-.004, .006):
        s = s + tube([(-.066, y, e), (.066, y, e), (.068, y, -e), (-.068, y, -e)], .0045, tape, 6, closed=True)
    for y, a, b in ((.070, -.046, .030), (.050, -.044, .044), (.030, -.046, .016), (-.026, -.044, .040), (-.046, -.046, .034), (-.066, -.044, -.004)):
        for side in (1, -1):
            x = np.linspace(a, b, 7)
            s = s + ribbon(np.c_[x * side, y + .002 * np.sin(60 * x), np.full(7, side * .0345)], (0, 0, side), .0085, SOOT, .001, [.4, 1.1, .8, 1, .7, 1, .2])
    f.add("Elbow -1", s.move(euler(-16, 14, 8), FREE + [-.018, -.040, .034]), crease=50)


def satchel(f, leather, leather_low, page, page_low, buckle):
    """A flat old bag on the hip, too full: rolled sheets look out at the top. Its strap runs over the shoulder and back to the bag."""
    R, at = euler(4, -76, 0), V3(-.262, .600, -.010)
    s = finer_bag(leather, leather_low)
    s = s + box((.020, .034, .008), buckle, None, (0, -.046, .054), .003)
    f.add("Clothing", s.move(R, at), crease=60)
    for k, (x, z, L, r, a) in enumerate(((-.066, -.004, .15, .020, 7), (-.020, .010, .20, .023, -4), (.028, -.006, .13, .018, 9), (.066, .006, .17, .021, -8))):
        roll = lathe([(0, 0), (r, 0), (r * 1.04, L * .5), (r, L), (r * .62, L), (r * .5, L - .02), (0, L - .02)], [page_low, page_low, page, page, page_low, BLACK, BLACK], 12, euler(3 * k - 5, 0, a), (x, .055, z))
        f.add("Clothing", roll.move(R, at), crease=50)


def finer_bag(leather, leather_low):
    n = 24
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    sq = lambda v, p: np.sign(v) * np.abs(v) ** p
    rows = ((-.112, .086, .026), (-.100, .106, .038), (-.050, .114, .048), (.010, .112, .046), (.060, .106, .036), (.082, .100, .028))
    G = np.array([np.stack([w * sq(np.sin(a), .45), np.full(n, y) - .008 * np.sin(2 * a + 1), d * sq(np.cos(a), .6)], -1) for y, w, d in rows])
    C = mix(leather_low, leather, np.clip(.55 + .30 * np.cos(a) + .18 * np.sin(5 * a) + np.linspace(-.35, .2, 6)[:, None], 0, 1))
    s = grid(G, C, closed=True) + fan(G[0][::-1], leather_low) + fan(G[-1], BLACK)
    x = np.linspace(-1, 1, 11)                          # the flap, bent over the front
    flap = np.array([np.stack([.110 * q * x, y - .012 * np.abs(x) ** 3 + .006 * np.sin(4 * x), z + .010 * (1 - x ** 2)], -1) for y, z, q in ((.088, -.020, .92), (.096, .014, .97), (.078, .040, 1), (.020, .050, 1.02), (-.036, .050, .95))])
    D = mix(leather, leather_low, np.clip(.15 + .75 * smooth(.6, 1, np.abs(x)) + np.linspace(-.1, .45, 5)[:, None], 0, 1))
    return s + grid(flap[::-1], D[::-1]) + grid(flap, leather_low)


def plain(f):
    """The one who walks between the regions: an old dark coat, a rain cape of oiled linen, a full bag, and a pen stuck through the hair."""
    undress(f)
    hide_legs(f, "Hip", "Knee")
    coat, coat_low, coat_light, linen, linen_low, linen_light, skin = "4C5340", "15180F", "7E8569", "6E5A3C", "2B2115", "A08A5E", "A97C5E"
    limbs(f, coat, linen, skin, "2A2622", "2A2622", "2B211B")
    arms(f, coat, coat_low, coat_light, (.064, .070, .062), (.060, .058, .056), .83, bell=.012, lining=linen_low, torn=.03, seed=161)
    calm(f, skin, "2C2421", weary=.45, open_=.70, mouth=.25, eye="2A201A")
    hair_cap(f, "4B4039", "1C1716", [(.0, .85, .07, .040, 2), (.0, .85, .21, .045, 1), (.0, .85, .79, .045, -1), (.0, .85, .93, .040, -2), (.0, .7, .5, .06, 0)], seed=162, front=.010, line=PARTED)
    f.add("Head", blob((0, 1.440, -.122), (.050, .046, .048), "3A302B", 9, 14, bump=.06), crease=85)
    for k, a in enumerate((-40, 25)):
        f.add("Head", tube(ring_path((0, 1.440, -.122), euler(0, 0, a) @ V3(0, .5, 1), .047, 14), .009, ("1C1716", "5A4D44")[k], 6, closed=True), crease=85)
    a, b = V3(-.120, 1.420, -.105), V3(.135, 1.476, -.135)      # the pen: a reed, dark where it was dipped
    f.add("Head", tube([a, a + (b - a) * .14, a + (b - a) * .2, b], [.003, .0075, .008, .007], np.array([lin(BLACK), lin(BLACK), lin("B79A62"), lin("D2BC86")]), 7), crease=60)
    ledger(f, "33251B", seed=11)
    G = cloth(f, [(.08, .262, .240, .262, 0, .012), (.36, .228, .204, .218, 0, .008), (.62, .192, .172, .178, 0, .002), (.82, .172, .156, .150, 0, 0), (1.0, .182, .158, .150, 0, 0), (1.09, .174, .146, .136, 0, 0), (1.16, .114, .106, .098, 0, 0)], 22,
              wash(coat_low, coat, coat_light, 163, 7), 60, 7, .048, torn=dict(count=34, length=(.02, .07), width=.028, tip=coat_low), seed=164, ragged=.015, trail=.02)
    f.add("Clothing", brush(G, [(.0, .62, .075, .070, 1), (.0, .55, .20, .065, -1), (.0, .66, .46, .085, 1), (.0, .58, .70, .070, -1), (.0, .60, .925, .070, -1)], "0E100B", 165), crease=85)
    at, n, c, _ = surface(G)
    h = np.linspace(1.0, .10, 18)                       # where the coat closes, a little to one side
    P, N = at(np.interp(h, G[:, 0, 1], np.arange(n)), np.interp(h, [.10, 1.0], [-2.6, -1.2]))
    f.add("Clothing", flat(P + N * .006, N, .012, coat_low), crease=85)
    f.add("Clothing", band([(.785, .184, .168, .162, 0, 0), (.828, .182, .166, .160, 0, 0)], "33251B", 40)); f.add("Clothing", box((.036, .046, .011), "8E7448", None, (.0, .806, .172), .004), crease=48)
    satchel(f, "7A5636", "2B1B12", "D8CBA8", "83734F", "8E7448")
    strap = curve([(-.268, .690, .070), (-.150, .800, .190), (-.020, .930, .186), (.080, 1.060, .160), (.112, 1.140, .040), (.060, 1.080, -.140), (-.080, .900, -.182), (-.200, .760, -.140), (-.268, .690, -.085)], 40)
    f.add("Clothing", ribbon(strap, unit(strap * [1, 0, 1] + [0, .06 * 1, 0]), .030, "4A3222", .008), crease=60)
    # a short cape of oiled linen over the shoulders
    G = cloth(f, [(.865, .262, .196, .200, 0, .004), (.98, .254, .190, .190, 0, .002), (1.075, .228, .172, .168, 0, 0), (1.130, .176, .148, .138, 0, 0), (1.178, .118, .110, .100, 0, 0)], 16,
              wash(linen_low, linen, linen_light, 166, 6, .5, .3), 60, 6, .055, gap=([.865, 1.0, 1.178], [17, 10, 5]), lining=linen_low, edge=linen_low, torn=dict(count=30, length=(.008, .035), width=.026, tip=linen_low), seed=167, ragged=.022, over=True)
    f.add("Clothing", brush(G, [(.0, .75, .13, .045, 1), (.0, .85, .36, .060, -1), (.0, .7, .60, .060, 1), (.0, .8, .86, .045, -1)], "1E170F", 168, closed=False), crease=85)
    collar(f, linen, linen_low, 1.222, .108, 20, .012)
    f.add("Clothing", blob((.0, 1.128, .150), (.014, .014, .009), "8E7448", 7, 10), crease=85)
    bundle(f, "DCCFAC", "8A7A58", "6B5230")


BUILD = dict(Frost=frost, Holy=holy, Plague=plague, Fire=fire, Sentenced=sentenced, Plain=plain)


def build(region):
    f = Figure("QuestArchivist" + ("" if region == "Plain" else "_" + region), BASE)
    BUILD[region](f)
    f.finish()
    return f


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "look":
        jobs = []
        for r in a[2:] or list(BUILD):
            f = build(r)
            print(r, f.n, "->", len(f.p.pos), "drawn", len(np.unique(f.p.tri)), "triangles", len(f.p.tri))
            jobs += [look.job(f.bank, "None_", yaw=y, pitch=p, w=420, h=560, scale=300, focus=(0, .83, 0), ss=2) for y, p in ((-20, 24), (150, 24), (-20, look.GAME))]
        im = look.shots(jobs)
        look.col([look.row(im[i:i + 3]) for i in range(0, len(im), 3)]).save(a[1])
    else:
        for r in BUILD:
            f = build(r)
            f.bank.save(f.path)
            print("wrote", f.path.name)
