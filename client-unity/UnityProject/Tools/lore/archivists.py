#!/usr/bin/env python3
"""The five region archivists: one build function each, from the base commit.

    archivists.py                 write the five banks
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


# ---------------------------------------------------------------- the five
def frost(f):
    undress(f)
    hide_legs(f, "Hip")
    tuck(f, .24)
    coat, coat_low, coat_light, fur, fur_low, rime = "303E5C", "0F1524", "61718F", "7E5C44", "2A1D17", "B9CBD3"
    limbs(f, coat, fur, "C08E72", coat_low, "4A3426", "2E2219")
    arms(f, coat, coat_low, coat_light, (.068, .076, .066), (.062, .060, .058), .82, bell=.006, lining=fur_low, torn=None, seed=61)
    for s, wrist in ((1, V3(.177, .838, .312)), (-1, V3(-.180, .752, .232))):
        way = V3(-.03 * s, -.03, .23)
        f.add(f"Elbow {s}", fray(ring_path(wrist, way, .058, 14), fur, fur_low, 18, (.030, .060), .034, 62 + s, centre=wrist, down=unit(way), flare=.35), crease=85)
        f.add(f"Elbow {s}", fluff(ring_path(wrist, way, .054, 12), .020, fur, fur_low, seed=20 + s, sides=7), crease=85)
    calm(f, "C08E72", "3B2A22", weary=.55, open_=.66, mouth=.15)
    ledger(f, "2A3552", seed=3)
    G = cloth(f, [(.15, .272, .240, .262, 0, .014), (.42, .238, .206, .222, 0, .008), (.66, .204, .178, .184, 0, .002), (.82, .188, .166, .164, 0, 0), (1.0, .200, .172, .164, 0, 0), (1.10, .190, .158, .148, 0, 0), (1.17, .125, .112, .106, 0, 0)], 22,
              wash(coat_low, coat, coat_light, 63, 8), 64, 8, .045, torn=dict(count=40, length=(.02, .09), width=.030, tip=coat_low), seed=64, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .55, .07, .070, 1), (.0, .62, .22, .065, -1), (.0, .5, .36, .080, 1), (.02, .6, .55, .075, -1), (.0, .55, .74, .070, 1), (.0, .6, .91, .060, -1)], BLACK, 65), crease=85)
    f.add("Clothing", brush(G, [(.0, .20, .02, .060, .4), (.0, .16, .15, .070, -.4), (.0, .22, .30, .060, .4), (.0, .18, .47, .080, 0), (.0, .2, .65, .070, .3), (.0, .17, .83, .070, -.3), (.0, .15, .97, .050, 0)], rime, 66, lift=.008), crease=85)
    f.add("Clothing", band([(.775, .206, .182, .178, 0, 0), (.825, .204, .180, .176, 0, 0)], LEATHER_LOW))
    # fur over the shoulders in two rows of brush points
    for y, w, z, n, L, lay in ((1.040, .272, .204, 46, (.07, .15), 0), (1.110, .236, .182, 38, (.06, .13), .012)):
        ring = loop(w, z, z * .95, y, 0, 36, tilt=-.02)
        f.add("Clothing", fray(ring + [0, lay, 0], fur if lay else mix(fur, fur_low, .35), fur_low, n, L, .044, 67 + n, centre=(0, y, 0), flare=.35), crease=85)
    cape = shell(refine([(1.01, .280, .208, .198, 0, 0), (1.09, .258, .188, .180, 0, 0), (1.145, .205, .160, .148, 0, 0), (1.185, .140, .130, .118, 0, 0)], 8), "FFFFFF", columns=48).G
    f.add("Clothing", grid(cape, wash(fur_low, fur, "A98668", 68, 11, .5, .5)(cape), closed=True), crease=85)
    f.add("Clothing", brush(cape, [(.0, .9, v, .045, .4) for v in (.06, .2, .36, .52, .67, .82, .95)], fur_low, 69), crease=85)
    # a deep hood with fur round the face
    H = hood(f, coat_low, coat, coat_light, "141A2A", [(.05, .85, .12, .055, 1), (.0, .8, .33, .070, -1), (.0, .85, .60, .075, 1), (.05, .85, .86, .055, -1)], 70, line=(-62, -60, -56, -26, 40), lift=(.034, .030, .028, .036))
    face_ = np.r_[H[0, 35:], H[0, :10]]
    mid = V3(0, 1.335, .06)
    out = unit((face_ - mid) * [1, 1, .2])
    f.add("Head", fray(face_ + out * .014 + [0, 0, -.006], fur, mix(fur, fur_low, .8), 44, (.030, .070), .034, 71, centre=mid, down=out, flare=0, closed=False), crease=85)
    f.add("Head", fluff(face_, .023, "A98668", fur_low, seed=5, sides=7, closed=False), crease=85)
    cowl(f, fur, fur_low, "A98668", 73, .140, 1.135, 1.225)
    # a broad strap across the chest with number tags, one tag in the free hand
    x = np.linspace(-.165, .165, 16)
    y = np.interp(x, [-.165, .165], [1.02, .835])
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
    hair_cap(f, "7E6A54", "3E3026", [(.0, .85, .5, .07, 0), (.0, .8, .40, .05, 1), (.0, .8, .60, .05, -1)], seed=102, front=.010, line=PARTED)
    for s in (1, -1):                                   # long loose hair, not combed today
        for k, (a, e, x, z, L, w) in enumerate(((52, 8, .108, .100, .27, .050), (74, 2, .128, .070, .33, .056), (98, -4, .136, .030, .30, .056), (30, 24, .100, .112, .17, .036))):
            q = V3(s * x, 1.300, z)
            lock(f, [(s * 3, 50 + 8 * k), (s * a * .55, 44 + 4 * k), (s * a, e)], [q + V3(s * .004, -.3 * L, .012), q + V3(s * .010, -.65 * L, .040), q + V3(-s * .004, -L, .052)],
                 w, ("9A866C", "7E6A54", "6B5746", "A8957A")[k], "2E231C", seed=7 * k + s + 2)
    f.hide(f.hair)
    # a long linen shirt
    G = cloth(f, [(.12, .245, .232, .225, 0, .015), (.38, .216, .198, .196, 0, .008), (.64, .190, .172, .172, 0, .002), (.82, .176, .160, .154, 0, 0), (1.0, .182, .160, .152, 0, 0), (1.10, .175, .148, .138, 0, 0), (1.17, .118, .108, .100, 0, 0)], 20,
              wash(linen_low, linen, "E6DAB2", 103, 8), 56, 8, .045, torn=dict(count=34, length=(.01, .06), width=.030, tip="4A4028"), seed=104, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .45, .04, .065, 1), (.0, .36, .13, .045, -1), (.0, .42, .93, .070, -1)], "4A3E2A", 105), crease=85)
    # the blanket: old wool, mended more than once, dragging behind
    G = cloth(f, [(.24, .330, .262, .330, 0, -.01), (.50, .312, .240, .284, 0, -.006), (.80, .296, .212, .224, 0, 0), (.98, .294, .204, .200, 0, 0), (1.085, .278, .192, .184, 0, 0), (1.135, .236, .170, .160, 0, 0), (1.172, .150, .138, .130, 0, 0)], 22,
              wash(wool_low, wool, wool_light, 106, 8), 58, 8, .05, gap=([.24, .8, 1.0, 1.17], [54, 44, 30, 16]), lining="6B5A40", edge=wool_low, torn=dict(count=44, length=(.02, .11), width=.032, tip=wool_low), seed=107, ragged=.03, trail=.15)
    f.add("Clothing", brush(G, [(.0, .6, .06, .075, 1), (.0, .7, .22, .070, -1), (.0, .55, .42, .090, 1), (.0, .65, .60, .080, -1), (.0, .6, .78, .075, 1), (.0, .65, .95, .065, -1)], BLACK, 108, closed=False), crease=85)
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
    cowl(f, wool, wool_low, wool_light, 109, .160, 1.125, 1.210)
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
    coat, coat_low, coat_light, bone, bone_low, red, red_low = "464B58", "121318", "7A8090", "C4BAA2", "6E675A", "6E1A25", "2C0A11"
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
        f.add("Clothing", box((.040, .013, .008), IRON, euler(0, P[k, 0] * 200, 24), P[k] + N[k] * .010, .003), crease=48)
    # over it an open black mantle that falls from the shoulders, lined in dark red
    G = cloth(f, [(.04, .262, .224, .330, 0, -.010), (.34, .226, .186, .250, 0, -.006), (.62, .204, .164, .188, 0, 0), (.86, .206, .162, .166, 0, 0), (1.0, .212, .166, .160, 0, 0), (1.09, .190, .150, .140, 0, 0), (1.165, .124, .114, .104, 0, 0)], 20,
              wash(BLACK, "2A2C34", "535764", 146, 8), 50, 8, .05, gap=([.04, .5, .9, 1.165], [62, 54, 40, 18]), lining=red_low, edge=red_low, torn=dict(count=36, length=(.02, .11), width=.030), seed=147, ragged=.02)
    f.add("Clothing", brush(G, [(.0, .6, .06, .060, 1), (.05, .75, .24, .070, -1), (.0, .55, .43, .080, 1), (.0, .62, .62, .075, -1), (.05, .7, .80, .065, 1), (.0, .6, .95, .055, -1)], "0A0A0D", 148, closed=False), crease=85)
    f.add("Clothing", brush(G, [(.55, .92, .15, .040, .5), (.6, .95, .37, .040, 0), (.55, .92, .85, .040, -.5)], "5E6370", 149, closed=False, lift=.007), crease=85)
    # a collar that stands up to the ears, grey bone cloth inside it
    collar(f, bone, bone_low, 1.245, .104, 22, .010)
    rows = refine([(1.120, .150, .136, .126, 0, 0), (1.19, .136, .118, .126, 0, -.002), (1.27, .158, .124, .158, 0, -.006), (1.335, .178, .130, .178, 0, -.010)], 9)
    g = np.interp(rows[:, 0], [1.12, 1.19, 1.335], [20, 30, 58])
    K = shell(rows, "FFFFFF", g, 360 - g, 40).G
    K[..., 1] += np.linspace(0, 1, 9)[:, None] ** 2 * (.055 * np.abs(np.cos(np.linspace(0, 2 * np.pi, 40))) ** 6 - .012)
    f.add("Clothing", grid(K, wash(BLACK, "2C2F38", "5A5F6C", 150, 7)(K)), crease=85); f.add("Clothing", grid(K * [.965, 1, .965], wash("2A2724", "7E7666", "9A917E", 151, 7, .8)(K)), crease=85)
    f.add("Clothing", tube(np.vstack([K[::-1, 0], K[0], K[:, -1], K[-1, ::-1]]), .0055, BLACK, 5), crease=85)
    f.add("Clothing", brush(K, [(.0, .85, .14, .045, 1), (.0, .8, .38, .055, 0), (.0, .8, .62, .055, 0), (.0, .85, .86, .045, -1)], BLACK, 152, closed=False), crease=85)
    f.add("Clothing", band([(.792, .148, .142, .136, 0, 0), (.826, .147, .141, .135, 0, 0)], red_low, 40)); f.add("Clothing", box((.030, .036, .010), IRON, None, (0, .809, .146), .003), crease=48)
    # the folio on a thin chain from the belt; its ribbon and seal
    for x in (-.035, .352):
        f.add("Held folio", box((.036, .026, .036), IRON, None, (x, .842, .550), .006))
    r = curve([(.075, .872, .40), (.078, .876, .52), (.08, .858, .572), (.082, .79, .578), (.085, .735, .574)], 16)
    f.add("Held folio", ribbon(r, unit(curve([(0, 1, 0), (0, 1, .1), (0, .6, .8), (0, 0, 1), (0, 0, 1)], 16)), .030, red, .004)); f.add("Held folio", seal((.085, .725, .584), .034, red))
    path = curve([(.118, .800, .130), (.215, .640, .27), (.335, .640, .44), (.356, .830, .548)], 60)
    f.add("Held folio", chain(path, 15, .0125, .0045, "9A968E", "55534F"), crease=85)
    stamp(f, "5E4430", "2A1C14", red)


BUILD = dict(Frost=frost, Holy=holy, Plague=plague, Fire=fire, Sentenced=sentenced)


def build(region):
    f = Figure("QuestArchivist_" + region, BASE)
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
