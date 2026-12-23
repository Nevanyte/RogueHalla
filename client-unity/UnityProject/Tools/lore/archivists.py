#!/usr/bin/env python3
"""The five region archivists: one build function each, from the base commit.

    archivists.py                 write the five banks
    archivists.py look OUT [NAME...]   quick picture without writing anything; +NAME is the version with the shared dress
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
import kit, look

BASE = "100993e415ac7c24b0bcb293f658e2383b3de7c2"
BONE, BONE_DARK, INK, RED, RED_DARK, TEAL = "E9DFC9", "C9B994", "17171D", "9E1B2B", "751E26", "0E9C9A"


# ---------------------------------------------------------------- what all five share
def undress(f):
    """Keep head, arms, legs, trunk and folio. The torn cape, tails, tube and loose patches go."""
    trunk = f.find("Clothing", (-.05, .95, -.05), (.05, 1.0, .05))
    body = f.p.bone[:f.n] == f.nodes.index("Clothing")
    f.trunk = np.array([i for i in trunk if f.lab[i] == f.lab[trunk].min()]) if len(trunk) else trunk
    f.hide(np.where(body)[0])
    for j in ("Hem 1", "Hem -1"):
        f.hide(f.find(j))
    for s in (1, -1):
        patch = f.find(f"Shoulder {s}")
        size = np.bincount(f.lab[patch])
        f.hide(patch[size[f.lab[patch]] > 200])


def hide_legs(f, *joints):
    """Under a long skirt the thighs (and shins) are never seen, but they would poke through it."""
    for j in joints:
        for s in (1, -1):
            f.hide(f.find(f"{j} {s}"))


def tuck(f, high, front=False):
    """Drop what a skirt covers above this height, so that a swinging leg does not come through the cloth.
    front: only the forward half, for an apron that is open behind."""
    for s in (1, -1):
        for j in ("Hip", "Knee"):
            i = f.find(f"{j} {s}")
            f.hide(i[(f.P[i, 1] > high) & ((f.N[i, 2] > .1) | (not front))])


def sides(f, joint):
    return [f.find(f"{joint} {s}") for s in (1, -1)]


def limbs(f, sleeve, cuff, hand, trouser, boot, shoe, forearm=None):
    for s in (1, -1):
        for joint, main in ((f"Shoulder {s}", sleeve), (f"Elbow {s}", forearm or sleeve)):
            for k in np.unique(f.lab[f.find(joint)]):
                i = np.where(f.lab == k)[0]
                if f.hidden[i].all():
                    continue
                size = np.ptp(f.P[i], 0).max()
                skin = joint.startswith("Elbow") and f.P[i, 2].mean() > (.38 if s > 0 else .28)
                band = len(i) == 48
                f.paint(i, hand if skin else cuff if band else main)
        f.paint(f.find(f"Hip {s}"), trouser)
        f.paint(f.find(f"Knee {s}"), boot)
        f.paint(f.find(f"Ankle {s}"), shoe)


def face(f, skin, hair, brow=None, lids=0., smile=.5, blush="C46A55", blush_amount=.5, eye="3A2A22", keep_hair=True, brow_tilt=.25, wide=1.):
    """Repaint the head and give it an open face: round dark eyes, a soft nose, raised brows, a small smile."""
    H = "Head"
    head = f.find(H, (-.03, 1.32, -.02), (.03, 1.36, .02))
    head = head[np.bincount(f.lab[head])[f.lab[head]] > 200]
    f.head, hairs = head, []
    for k in np.unique(f.lab[f.find(H)]):
        i = np.where(f.lab == k)[0]
        n, c, s = len(i), (f.P[i].min(0) + f.P[i].max(0)) / 2, np.ptp(f.P[i], 0)
        if n == 340 or n == 48 and c[1] < 1.25 or n == 70 and s[1] < .1 or n == 42:
            f.paint(i, skin, .9)                       # head, neck, ears
        elif n in (140, 98, 70):
            f.paint(i, hair, .7)
            if n != 98:                                # the knot at the back stands apart
                hairs.append(i)
        else:
            f.hide(i)                                  # hard lines, stern brows, the old eyes and nose
    f.hair = np.concatenate(hairs)
    P = f.P[head]

    def front(x, y, up=.004):
        x, y = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float))
        return np.nan_to_num(f.cast(head, np.stack([x, y, 0 * x], -1)), nan=.09) + [0, 0, up]
    f.face = front

    def disc(cx, cy, rx, ry, colour, up, cut=None, floor=None, power=2.0):
        a = np.linspace(0, 2 * np.pi, 22, endpoint=False)
        x = cx + rx * np.sign(np.sin(a)) * np.abs(np.sin(a)) ** (2 / power)
        y = cy + ry * np.sign(np.cos(a)) * np.abs(np.cos(a)) ** (2 / power)
        if cut is not None:
            y = np.minimum(y, cut)
        if floor is not None:
            y = np.maximum(y, floor)
        r = front(x, y, up)
        m = front([cx], [min(cy, cut - .002) if cut is not None else cy], up + .001)[0] if floor is None else r.mean(0) + [0, 0, .002]
        f.add(H, Shape(np.vstack([r, m]), np.c_[(np.arange(22) + 1) % 22, np.arange(22), np.full(22, 22)][:, [1, 0, 2]], colour), crease=85)

    for s in (-1, 1):
        d = np.linalg.norm((P - V3(s * .068, 1.293, .09)) / V3(.032, .024, .05), axis=1)
        k = blush_amount * np.exp(-d ** 2)
        i = head[k > .02]
        f.p.set_linear(i, mix(f.p.linear()[i], blush, k[k > .02]))
        cx, cy = s * .052, 1.330
        top = cy + .021 * wide * (1 - 1.35 * lids)
        cut = top if lids else None
        disc(cx, cy, .0265, .0205 * wide, "F3EBDD", .0035, cut)
        disc(cx - s * .001, cy - .001, .0150, .0185 * wide, eye, .0055, cut)
        disc(cx - s * .001, cy - .003, .0085, .0105 * wide, "17131A", .0070, cut)
        if not lids:
            disc(cx + .005, cy + .007, .0042, .0048, "FFFFFF", .0085)
        if lids:                                       # heavy lids
            disc(cx, cy + .003, .0325, .0275, mix(skin, "8A5546", .20), .0082, floor=top - .001)
        x = np.linspace(cx - .031, cx + .031, 13)
        q = (x - cx) / .031
        y = top + .001 - .006 * q ** 2 if lids else cy + .0225 * wide * np.sqrt(np.clip(1.05 - q ** 2, 0, 1)) - .004 * np.abs(q)
        f.add(H, ribbon(front(x, y, .0085), [0, .1, 1], .0065, "241A18", .003, .45 + .55 * np.sin(np.linspace(.2, 2.94, 13))), crease=85)
        x = np.linspace(.020, .092, 11) * s
        y = 1.372 + .013 * np.sin(np.linspace(.3, 2.7, 11)) + brow_tilt * (.056 - np.abs(x)) * .35
        f.add(H, ribbon(front(x, y, .006), [0, .2, 1], .0125, brow or hair, .006, np.sin(np.linspace(.45, 2.8, 11)) ** .6), crease=85)
    f.add(H, blob(front([0], [1.306], .004)[0], (.0165, .0135, .017), mix(skin, blush, .22), 8, 12), crease=85)
    f.add(H, blob(front([0], [1.327], -.004)[0], (.011, .026, .013), skin, 8, 12), crease=85)
    x = np.linspace(-.032, .032, 13)
    y = 1.264 + smile * .014 * (x / .032) ** 2
    f.add(H, ribbon(front(x, y, .004), [0, 0, 1], .0075, "6A2E26", .004, np.sin(np.linspace(.4, 2.75, 13)) ** .5), crease=85)


def folio(f, cover, page="F3EAD3", line="5B4A3C", spine=None):
    for k in np.unique(f.lab[f.find("Held folio")]):
        i = np.where(f.lab == k)[0]
        n = len(i)
        f.paint(i, {720: cover, 360: page, 180: "D9C9A4", 240: spine or cover}.get(n, line), .7)


GRIP, LARGER = V3(.115, .84, .315), 1.27


def larger(q):
    return GRIP + (np.asarray(q, float) - GRIP) * LARGER


def enlarge(f):
    """The open folio and all that is on it so far, larger about the hand that carries it."""
    bone = f.nodes.index("Held folio")
    i, M = np.where(f.p.bone == bone)[0], f.M[bone]
    P = larger(f.p.pos[i] @ M[:3, :3].T + M[:3, 3])
    f.p.pos[i] = (P - M[:3, 3]) @ np.linalg.inv(M[:3, :3]).T


def fluff(path, radius, colour, dark, seed=3, sides=12, amount=.28, closed=True):
    """A rope of fleece: a tube with a restless surface, darker underneath."""
    s = tube(path, radius, colour, sides=sides, closed=closed)
    rng = np.random.default_rng(seed)
    n = len(path)
    ring = np.arange(len(s.V)) // sides
    bump = rng.normal(size=(n, sides))
    for axis, wrap in ((0, closed), (1, True)):
        bump = bump + .55 * (np.roll(bump, 1, axis) + np.roll(bump, -1, axis))
    bump = bump / bump.std() * amount * .52
    use = ring < (n + 1 if closed else n)
    P = np.asarray(path)[ring % n] if closed else np.asarray(path)[np.minimum(ring, n - 1)]
    k = 1 + np.where(use, bump[ring % n, np.arange(len(s.V)) % sides], 0)
    V = P + (s.V - P) * k[:, None]
    up = unit(s.V - P)[:, 1]
    return Shape(V, s.T, mix(dark, colour, np.clip(.74 + .34 * up + 1.1 * (k - 1), 0, 1)))


def loop(w, front, back, y, cz=0, n=40, tilt=0, wave=0):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    return np.stack([w * np.sin(a), y + tilt * np.cos(a) + wave * np.sin(5 * a), cz + np.where(np.cos(a) > 0, front, back) * np.cos(a)], -1)


def plate(w, h, colour, at, R=None, thick=.012, hole=True, edge=None):
    """A flat tag with clipped upper corners; stands in x and y, faces +z, hangs from its top."""
    c = min(w, h) * .26
    o = np.array([(-w / 2, -h), (w / 2, -h), (w / 2, -c), (w / 2 - c, 0), (-w / 2 + c, 0), (-w / 2, -c)])
    ring = lambda k, z: np.c_[o[:, 0] * k, (o[:, 1] + h / 2) * k - h / 2, np.full(6, z)]
    t = thick / 2
    G = np.stack([ring(.9, -t), ring(1, -t * .4), ring(1, t * .4), ring(.9, t)])
    s = grid(G, edge or mix(colour, "3A2E22", .35), closed=True)
    s = s + fan(ring(.9, t), colour) + fan(ring(.9, -t)[::-1], mix(colour, "3A2E22", .15))
    if hole:
        s = s + tube(loop(w * .07, w * .07, w * .07, 0, n=8) @ euler(90).T + [0, -c * .62, t], w * .035, "5A4636", sides=5, closed=True)
    return s.move(R, at)


def numbered(text, w, h, colour, ink, at, R=None, size=.55):
    p = plate(w, h, colour, (0, 0, 0))
    s = size * h
    wide = (len(text) - 1) * 1.35 * s / 1.6 + s / 1.6
    p = p + write(text, (wide / 2, -h * .88, .0065), (-1, 0, 0), (0, 1, 0), s, ink, thick=.2)
    return p.move(R, at)


# ---------------------------------------------------------------- what they hold
def frost_tags(f):
    hand = V3(-.185, .70, .335)
    f.add("Elbow -1", tube(ring_path(hand + V3(0, -.035, .015), (1, 0, .35), .05, 18), .007, "D3A868", 6, closed=True))
    for k, (text, turn) in enumerate((("4", 40), ("5", 8), ("6", -24))):
        f.add("Elbow -1", numbered(text, .09, .122, ("D8C9A8", "EADFC4", "F6EDD6")[k], INK, hand + [.032 - .032 * k, -.072, .012 + .013 * k], euler(-24, -8, turn), .62))


def frost_folio(f):
    # ice along the folio
    rng = np.random.default_rng(4)
    ice, deep = "F2FBFF", "7FC4E8"
    edge = [(x, .858, .563) for x in np.linspace(-.03, .355, 15)] + [(-.045, .866, z) for z in np.linspace(.29, .55, 9)] + [(.362, .866, z) for z in np.linspace(.29, .55, 9)]
    for x, y, z in edge:
        r = rng.uniform(.012, .022)
        f.add("Held folio", blob((x, y, z), (r * 1.2, r * .8, r), mix(deep, ice, rng.uniform(.4, 1)), 5, 6, euler(*rng.uniform(-40, 40, 3))), crease=20)
    for x in np.linspace(-.02, .345, 10):
        l = rng.uniform(.035, .085)
        f.add("Held folio", lathe([(0, -l), (.007, -l * .5), (.013, 0), (0, .006)], [ice, "C9ECFA", deep, ice], 6, None, (x, .842, .566)), crease=20)


def holy_tray(f):
    ivory, wine, teal, teal_dark = "F5ECD9", "8A2B34", TEAL, "0A6968"
    # the tray of small gifts on the free hand
    c = V3(-.255, .765, .385)
    f.add("Elbow -1", lathe([(0, 0), (.14, 0), (.168, .012), (.176, .034), (.166, .036), (.156, .018), (0, .016)], ["6B4630", "6B4630", teal_dark, teal, "7DD6CF", "C99A66", "D9AE78"], 30, None, c), crease=40)
    top = c + [0, .016, 0]
    f.add("Elbow -1", parcel((.10, .062, .085), top + [.055, .032, -.055], ivory, wine, 18))
    f.add("Elbow -1", parcel((.075, .085, .07), top + [-.07, .043, -.05], teal, "F5ECD9", -14))
    f.add("Elbow -1", apple(top + [-.055, .036, .065], .040))
    f.add("Elbow -1", parcel((.07, .045, .06), top + [.05, .024, .062], "D98C6A", ivory, -20))
    f.add("Elbow -1", blob(top + [.115, .02, .01], (.024, .02, .024), "E7B877", 6, 9))


def plague_folio(f):
    # a damp folio: swollen wavy leaves, green edges, a few drops
    rng = np.random.default_rng(9)
    for side in (0, 1):
        x0, x1 = ((-.035, .150), (.158, .345))[side]
        for k in range(5):
            u, v = np.linspace(0, 1, 11), np.linspace(0, 1, 9)
            U, V = np.meshgrid(u, v, indexing="ij")
            X = x0 + (x1 - x0) * U + rng.uniform(-.008, .008)
            Z = .275 + .275 * V + rng.uniform(-.008, .008)
            out = U if side else 1 - U
            Y = .850 + .010 * k * (.35 + out) + .012 * np.sin(5.2 * V + k * .9 + side) * out + .008 * np.sin(6 * U + k)
            stain = np.clip(1.25 * np.maximum(np.abs(V - .5) * 2, out) ** 4 + .25 * np.sin(4 * U + 3 * V + k), 0, 1)
            C = mix(mix("EFE6C6", "B7BF8C", .75 * stain), "6F8F7C", .5 * smooth(.8, 1, stain))
            f.add("Held folio", grid(np.stack([X, Y, Z], -1)[:, ::-1], C[:, ::-1]), crease=85)
            if k == 4:
                for row in range(4):
                    v = np.linspace(.2, .8, 8)
                    pts = np.stack([x0 + (x1 - x0) * (.22 + .17 * row) + 0 * v, 0 * v, .275 + .275 * v], -1)
                    pts[:, 0], pts[:, 2] = x0 + (x1 - x0) * v, .275 + .275 * (.2 + .19 * row)
                    q = (v if side else 1 - v)
                    pts[:, 1] = .850 + .04 * (.35 + q) + .012 * np.sin(5.2 * (.2 + .19 * row) + 3.6 + side) * q + .008 * np.sin(6 * v + 4) + .005
                    f.add("Held folio", ribbon(pts, (0, 1, 0), .010 * (.6 + .4 * np.sin(v * 9 + row)), mix("5F7F86", "B7BF8C", .35), .002))
    for x, y in ((.02, .035), (.12, .055), (.23, .03), (.31, .05)):
        f.add("Held folio", lathe([(0, -.022), (.011, -.010), (.008, .002), (0, .02)], ["9FD3D6", "7FBFC6", "BFE6E4", "BFE6E4"], 8, None, (x, .842 - y * .8, .562)), crease=85)

    # a string bow on a finger
    f.add("Elbow -1", bow((-.200, .735, .335), .062, "D8504A", (-.25, .5, .85), .9), crease=70)


def fire_board(f):
    # the tally board on the free arm
    R = euler(-32, -10, -4)
    w, h = .27, .335
    at = V3(-.250, .800, .345)
    slate = box((w, h, .016), "262C36", None, (0, 0, 0), .004)
    for s in (1, -1):
        slate = slate + box((.030, h + .03, .034), "D69A58", None, (s * w / 2, 0, .002), .007) + box((w + .03, .030, .034), "E0A968", None, (0, s * h / 2, .002), .007)
    for k in range(6):
        r, c = divmod(k, 2)
        slate = slate + write("tally" if k < 5 else "tally3", (w * .38 - c * w * .43, h * .19 - r * h * .295, .009), (-1, 0, 0), (0, 1, 0), h * .235, "F6EFDD", .105)
    f.add("Elbow -1", slate.move(R, at), crease=40)
    f.add("Elbow -1", tube(curve([at + R @ V3(-.06, h / 2, 0), at + R @ V3(0, h / 2 + .06, -.01), at + R @ V3(.06, h / 2, 0)], 9), .008, "8A4E2A", 6), crease=85)


def sentenced_folio(f):
    wax = RED
    # corner fittings, a ribbon and the dark red seal
    for x in (-.035, .352):
        f.add("Held folio", box((.05, .03, .05), "CFC7B4", None, (x, .842, .545), .008))
    r = curve([(.075, .872, .40), (.078, .876, .52), (.08, .858, .575), (.082, .78, .582), (.085, .70, .575)], 18)
    f.add("Held folio", ribbon(r, unit(curve([(0, 1, 0), (0, 1, .1), (0, .6, .8), (0, 0, 1), (0, 0, 1)], 18)), .042, RED_DARK, .006))
    f.add("Held folio", seal((.085, .690, .590), .058, wax))

    # the stamp in the free hand
    hand = V3(-.18, .71, .325)
    st = lathe([(0, .0), (.05, 0), (.052, .018), (.03, .032), (.019, .055), (.022, .10), (.036, .125), (.040, .150), (.028, .172), (0, .178)],
               ["2B2A31", "2B2A31", "3E3C45", "8C7A5E", "B69B72", "C7AC80", "D8BE92", "E3CB9F", "EAD5AC", "EAD5AC"], 16)
    st = st + box((.135, .034, .10), "E3CB9F", None, (0, -.016, 0), .008) + box((.125, .016, .09), wax, None, (0, -.040, 0), .005)
    st = Shape(st.V * 1.18, st.T, st.C)
    f.add("Elbow -1", st.move(euler(-14, 20, 10), hand + [-.018, -.085, .035]), crease=50)


# ---------------------------------------------------------------- the five
def sleeves(f, colour, r=(.078, .088, .076), fore=(.07, .066, .058), end=.80, bell=0, lining=None, shade="000000", cut=None, tone=None):
    """New round sleeves. end: how far the lower sleeve goes to the wrist. bell: extra width at the mouth. cut: upper sleeve only."""
    for s in (1, -1):
        for j in ("Shoulder", "Elbow"):
            for k in np.unique(f.lab[f.find(f"{j} {s}")]):
                i = np.where(f.lab == k)[0]
                skin = j == "Elbow" and f.P[i, 2].mean() > (.38 if s > 0 else .28)
                if not skin and not (cut and j == "Elbow" and len(i) != 48):
                    f.hide(i)
        top, elbow = V3(.150 * s, 1.105, .0), V3(.205 * s, .87, .115 if s > 0 else .07)
        wrist = V3(.17, .835, .345) if s > 0 else V3(-.175, .735, .255)
        up = curve([top, (top + elbow) / 2 + V3(.022 * s, .012, -.012), elbow + V3(.004 * s, -.012, 0)], 12)
        n = 12
        t = np.linspace(0, 1, n)
        crease = 1 + .05 * np.sin(t * 17 + s) * smooth(.35, 1, t)
        rad = np.interp(t, [0, .5, 1], r) * crease
        dye = lambda t, base: np.array([mix(base, shade, .16 * (.5 + .5 * np.sin(17 * x + s))) for x in t])
        f.add(f"Shoulder {s}", tube(up, rad, dye(t, tone or colour), 14), crease=85)
        f.add(f"Shoulder {s}", blob(top + V3(0, -.012, 0), (r[0] * 1.02, r[0] * .98, r[0] * 1.02), tone or colour, 8, 14), crease=85)
        if cut:
            q = curve([up[-2], elbow + (wrist - elbow) * .16], 5)
            for m, k in ((0, .96), (2, 1.0)):
                f.add(f"Shoulder {s}", ring_round(q[m], q[4] - q[0], r[2] * k, .024, cut), crease=85)
            continue
        tip = elbow + (wrist - elbow) * end
        low = curve([elbow + V3(0, -.004, -.008), (elbow + tip) / 2 + V3(0, -.012 - .25 * bell, 0), tip], n)
        rad = np.interp(t, [0, .5, 1], fore) + bell * smooth(.25, 1, t)
        s2 = tube(low, rad, dye(t, colour), 16, caps=False)
        f.add(f"Elbow {s}", s2, crease=85)
        f.add(f"Elbow {s}", blob(elbow, (fore[0] * 1.03,) * 3, colour, 7, 12), crease=85)
        if lining:
            f.add(f"Elbow {s}", tube(low, np.maximum(rad - .006, .01), lining, 16, caps=False), crease=85)
            f.add(f"Elbow {s}", ring_round(low[-1], low[-1] - low[-3], rad[-1], .013, lining), crease=85)


def ring_round(centre, axis, radius, thick, colour, n=18):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    t = unit(axis)
    u = unit(np.cross(t, [0, 1, .2]))
    w = np.cross(t, u)
    return tube(np.asarray(centre) + radius * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w), thick, colour, 8, closed=True, up=t)


def coat_dye(low, base, light, folds=9, wobble=1.2, hi=1.0, depth=.55):
    def dye(G):
        y = G[..., 1]
        a = np.arctan2(G[..., 0], G[..., 2])
        k = np.sin(folds * a + wobble * np.sin(2 * a)) * smooth(.95, .4, y)
        C = mix(low, base, smooth(.15, .72, y))
        C = mix(C, light, .4 * np.clip(k, 0, 1) + .5 * smooth(hi, hi + .17, y))
        return mix(C, low, depth * np.clip(-k, 0, 1))
    return dye


def bow(at, size, colour, normal=(0, 0, 1), tails=.9):
    """A tied bow facing +z before it is turned."""
    loops = [tube(curve([(0, 0, 0), (s * .55, .42, .12), (s * .95, .1, .05), (s * .5, -.18, .12), (0, 0, 0)], 14), .13, colour, 6, flat=.5) for s in (-1, 1)]
    ends = [tube(curve([(0, 0, 0), (s * .28, -.5, .1), (s * .42, -tails, .04)], 7), .11, colour, 6, flat=.5) for s in (-1, 1)]
    k = join(*loops, *ends, blob((0, 0, .06), (.17, .17, .15), colour, 6, 8))
    z = unit(normal)
    x = unit(np.cross([0, 1, 0], z)) if abs(z[1]) < .95 else V3(1, 0, 0)
    return Shape(k.V * size, k.T, k.C).move(np.stack([x, np.cross(z, x), z], 1), at)


def parcel(size, at, paper, string, turn=0):
    w, h, d = size
    p = box(size, paper, bevel=.008, top=mix(paper, "FFFFFF", .18))
    e = .004
    for path in ([(0, -h / 2, d / 2 + e), (0, h / 2 + e, d / 2 + e), (0, h / 2 + e, -d / 2 - e), (0, -h / 2, -d / 2 - e)],
                 [(w / 2 + e, -h / 2, 0), (w / 2 + e, h / 2 + e, 0), (-w / 2 - e, h / 2 + e, 0), (-w / 2 - e, -h / 2, 0)]):
        p = p + tube(path, .008, string, 6)
    p = p + bow((0, h / 2 + .012, 0), min(w, d) * .42, string, (0, .97, .25))
    return p.move(euler(0, turn, 0), at)


def frost(f):
    undress(f)
    tuck(f, .36)
    coat, coat_low, coat_light, fleece, wool, scarf = "7A4931", "482B20", "97633F", "DFC79C", "9A7B52", "BC552C"
    limbs(f, coat, fleece, "A44B2A", "33241F", "4A3228", "2C2020")
    sleeves(f, coat, (.082, .094, .082), (.078, .074, .066), .84, shade="2A1812", tone="855237")
    for s, wrist in ((1, V3(.176, .838, .318)), (-1, V3(-.178, .745, .232))):
        way = V3(-.03 * s, -.03, .23)
        f.add(f"Elbow {s}", fluff(ring_path(wrist, way, .062, 16), .026, fleece, wool, seed=20 + s, sides=8), crease=85)
    face(f, "DDA98A", "3B2A22", smile=.8, blush="D2503C", blush_amount=.8)
    folio(f, "35546E", page="F6F2E4")
    f.hide(f.find("Head", (-.09, 1.30, -.30), (.09, 1.5, -.12)))

    fold = lambda a, t: .035 * t ** 1.5 * np.sin(9 * a + 1.2 * np.sin(2 * a))
    rows = refine([(.27, .285, .235, .255, 0, .02), (.45, .262, .215, .225, 0, .015), (.66, .228, .19, .195, 0, .005),
                   (.82, .205, .175, .175, 0, 0), (.98, .208, .178, .17, 0, 0), (1.10, .195, .162, .15, 0, 0),
                   (1.17, .13, .115, .11, 0, 0)], 22)
    f.add("Clothing", shell(rows, coat_dye(coat_low, coat, coat_light), columns=72, fold=fold), crease=85)
    f.add("Clothing", fluff(loop(.292, .245, .262, .275, .02, 56), .038, fleece, wool), crease=85)
    # a woven border above the hem
    n = 72
    band = shell(refine([(.335, .284, .234, .250, 0, .02), (.43, .271, .223, .236, 0, .016)], 5), "FFFFFF", columns=n, fold=lambda a, t: .035 * .8 * np.sin(9 * a + 1.2 * np.sin(2 * a)) + .012).G
    C = np.zeros((4, n, 3))
    for r in range(4):
        for c in range(n):
            C[r, c] = lin(fleece) if r in (0, 3) else lin("2F5F7A") if (c // 2 + r) % 3 == 0 else lin(scarf)
    f.add("Clothing", patches(band, C, True), crease=85)
    y = np.linspace(.32, 1.08, 14)
    z = np.interp(y, rows[:, 0], rows[:, 2] + rows[:, 5]) + .012
    f.add("Clothing", fluff(np.c_[-.055 + 0 * y, y, z], .024, fleece, wool, seed=8, closed=False), crease=85)
    for h in (.70, .56):
        q = np.interp(h, y, z) + .022
        f.add("Clothing", tube([(-.055, h, q), (.0, h + .004, q + .004), (.05, h, q - .006)], .013, "E2C28C", 7))
    f.add("Clothing", shell([(.775, .224, .194, .194, 0, 0), (.835, .220, .190, .188, 0, 0)], "2B1C18", columns=40))

    knit = lambda path, r: tube(path, r, np.array([lin(scarf) * (1.14 if k % 4 < 2 else .84) for k in range(len(path))]), 10, closed=True)
    f.add("Clothing", knit(loop(.158, .158, .14, 1.135, .012, 44, tilt=-.03), .046), crease=85)
    f.add("Clothing", knit(loop(.128, .128, .118, 1.185, .008, 40, tilt=-.025), .038), crease=85)
    end = curve([(-.09, 1.14, .17), (-.125, 1.06, .222), (-.145, .96, .232), (-.15, .85, .228)], 16)
    f.add("Clothing", ribbon(end, (-.15, .15, 1), np.linspace(.07, .11, 16), np.array([lin("EBCFA2") if k in (12, 13) else lin(scarf) * (1.12 if k % 4 < 2 else .86) for k in range(16)]), .024))

    # fur hat with ear flaps
    f.add("Head", lathe([(.150, 1.395), (.160, 1.44), (.152, 1.49), (.122, 1.53), (.06, 1.552), (.0, 1.557)], ["3E281F", "5B3A2A", "6A4431", "7A5038", "875A3F", "875A3F"], 22, None, (0, 0, -.012)), crease=85)
    f.add("Head", fluff(loop(.146, .142, .154, 1.425, -.010, 30, tilt=.012), .040, fleece, wool, seed=5), crease=85)
    for s in (-1, 1):
        f.add("Head", blob((s * .150, 1.33, -.02), (.03, .085, .06), "6A4431", 9, 12, euler(0, 0, s * 8)), crease=85)
        f.add("Head", tube(curve([(s * .15, 1.26, -.01), (s * .165, 1.2, .05), (s * .15, 1.13, .12)], 7), .008, fleece, 6))
    f.add("Head", numbered("10", .098, .115, "F6EDD6", INK, (-.095, 1.512, .118), euler(-22, -34, 10), .62))

    # tags on a cord across the coat, and a ring of them in the free hand
    cord = curve([(-.155, 1.10, .13), (-.075, 1.035, .195), (.03, 1.0, .205), (.12, 1.035, .185), (.17, 1.10, .125)], 24)
    f.add("Clothing", tube(cord, .006, "3A2A22", 6))
    for k, text, turn in ((17, "7", -9), (11, "8", 2)):
        f.add("Clothing", numbered(text, .095, .118, "F3E8CF", INK, cord[k] + [0, .006, .018], euler(-24, cord[k][0] * 130, turn), .62))
    frost_tags(f)
    frost_folio(f)
    enlarge(f)


def ring_path(centre, axis, radius, n=18):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    t = unit(axis)
    u = unit(np.cross(t, [0, 1, .2]))
    return np.asarray(centre, float) + radius * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * np.cross(t, u))


def holy(f):
    undress(f)
    hide_legs(f, "Hip", "Knee")
    ivory, shade, wine, wine_dark, teal, teal_dark = "F5ECD9", "BFAE93", "8A2B34", "5C1C25", TEAL, "0A6968"
    limbs(f, wine, wine, "8A5B43", wine_dark, wine_dark, "5A2A22")
    sleeves(f, wine, (.074, .084, .076), (.072, .072, .068), .80, bell=.010, lining=ivory, shade=wine_dark, tone="96333C")
    face(f, "9A664A", "2B1D1A", smile=1.3, blush="B4483A", blush_amount=.5, brow_tilt=.1)
    folio(f, wine, page="F7EFDB")
    # the bun stays, with a teal ribbon round the head
    az = np.linspace(0, 360, 36, endpoint=False)
    band = f.around(f.hair, (0, 1.345, -.01), np.c_[az, 38 - 10 * np.cos(np.radians(az)) * -1], .004)
    f.add("Head", tube(band, .015, teal, 8, flat=1.35, closed=True), crease=85)
    f.add("Head", bow(band[29] + [-.012, .006, .004], .085, teal, (-.75, .3, .65), .75), crease=70)
    f.add("Head", tube(ring_path((.002, 1.383, -.112), (0, .25, -1), .050, 16), .013, teal, 7, closed=True), crease=85)

    # teal dress inside, wine lining, ivory coat outside
    base = [(.13, .285, .235, .255, 0, .025), (.38, .258, .208, .225, 0, .018), (.64, .220, .182, .19, 0, .006),
            (.82, .196, .168, .17, 0, 0), (.98, .202, .172, .165, 0, 0), (1.10, .192, .158, .148, 0, 0), (1.17, .125, .112, .108, 0, 0)]
    inner = refine([(y, w - .022, a - .02, b - .02, x, z) for y, w, a, b, x, z in base], 16)
    fold = lambda a, t: .04 * t ** 1.4 * np.sin(8 * a + 1.1 * np.sin(2 * a) + .6)
    f.add("Clothing", shell(inner, coat_dye(teal_dark, teal, "35B5AF", 8), columns=56, fold=fold), crease=85)
    outer = refine([(y - .03 * (i == 0) + .05 * (i == 0), w + .006, a + .008, b + .006, x, z) for i, (y, w, a, b, x, z) in enumerate(base)], 24)
    gap = np.interp(outer[:, 0], [.1, .5, .82, 1.0, 1.17], [38, 30, 20, 17, 26])
    n = 72
    cloth = shell(outer, "FFFFFF", gap, 360 - gap, n, fold)
    dye = coat_dye(shade, ivory, "FFFBF0", 8, 1.1, depth=.4)(cloth.G)
    y = cloth.G[..., 1]
    dye = np.where((y < .36)[..., None], mix(wine_dark, wine, smooth(.12, .3, y)), dye)       # the deep hem
    f.add("Clothing", grid(cloth.G, dye), crease=85)
    f.add("Clothing", shell(outer - [0, .008, .008, .008, 0, 0], wine_dark, gap, 360 - gap, 40, fold), crease=85)
    for s in (1, -1):                                   # the lining turned out as broad lapels
        G = cloth.G[1:, :11] if s > 0 else cloth.G[1:, :-12:-1]
        out = unit(G * [1, 0, 1])
        y = G[:, :1, 1]
        reach = np.interp(y, [.15, .5, .85, 1.05, 1.17], [.62, .56, .60, .92, .80])
        t = np.linspace(0, 1, 11)[None] * reach
        L = np.stack([[np.interp(t[r] * 10, np.arange(11), G[r, :, j]) for j in range(3)] for r in range(len(G))]).transpose(0, 2, 1)
        L = L + out * (.006 + .012 * np.sin(np.linspace(0, np.pi, 11)))[None, :, None]
        shade_ = np.tile(np.linspace(.7, 1.2, 11), (len(G), 1))
        f.add("Clothing", grid(L if s > 0 else L[:, ::-1], mix(wine_dark, wine, shade_ if s > 0 else shade_[:, ::-1])), crease=85)
        low_ = L[:, -1, 1] < .74
        f.add("Clothing", tube((L[:, -1] + out[:, 8] * .004)[low_], .0065, "E8CFA0", 6), crease=85)
    # belt cloth and a round clasp
    f.add("Clothing", shell([(.775, .205, .186, .19, 0, 0), (.80, .209, .19, .194, 0, 0), (.845, .205, .184, .19, 0, 0)], wine, columns=44), crease=85)
    # collar, standing open
    f.add("Clothing", tube(loop(.128, .13, .115, 1.165, .006, 36, tilt=-.03), .026, wine, 9, closed=True), crease=85)
    f.add("Clothing", tube(loop(.15, .152, .132, 1.142, .006, 36, tilt=-.034), .020, ivory, 9, closed=True), crease=85)

    holy_tray(f)
    enlarge(f)


def apple(at, r, colour="C8402F", leaf="5E8B3A"):
    s = lathe([(0, -.82), (.45, -.92), (.86, -.45), (1.0, .1), (.88, .62), (.5, .88), (.16, .78), (0, .6)],
              [mix(colour, "E8B24A", k) for k in (.5, .45, .2, .05, 0, .1, .3, .35)], 14)
    s = Shape(s.V * r, s.T, s.C)
    return (s + tube([(0, .6 * r, 0), (.08 * r, 1.0 * r, 0), (.22 * r, 1.4 * r, 0)], r * .09, "4A3526", 5)
            + blob((.5 * r, 1.25 * r, .05 * r), (.42 * r, .08 * r, .2 * r), leaf, 5, 7, euler(0, 0, 18))).move(None, at)


def plague(f):
    undress(f)
    tuck(f, .33)
    cream, oat, rose, blue, shade = "EFE3C8", "D9A95F", "B5525A", "33507F", "9C8B72"
    limbs(f, cream, rose, "D2A587", "B9A88C", "C9A08A", rose)
    sleeves(f, "E3D9C4", (.074, .082, .072), (.068, .064, .058), .86, lining=rose, shade="8C8068")
    face(f, "D9AE90", "8A6A4E", smile=.55, blush="CF7A68", blush_amount=.7, lids=1.0, brow_tilt=-.35)
    folio(f, "5E6B4A", page="E4DDBB", line="6E7F78")
    f.hide(f.find("Head", (-.09, 1.30, -.30), (.09, 1.5, -.12)))
    base = [(.20, .270, .262, .225, 0, .02), (.45, .248, .252, .205, 0, .012), (.70, .21, .182, .18, 0, 0),
            (.98, .195, .168, .16, 0, 0), (1.10, .185, .155, .145, 0, 0), (1.17, .12, .11, .105, 0, 0)]
    fold = lambda a, t: .035 * t ** 1.4 * np.sin(8 * a + np.sin(2 * a))
    shirt = shell(refine(base, 18), coat_dye("B7AC95", "E8DFCB", "F7F0DF", 8), columns=56, fold=fold)
    f.add("Clothing", shirt, crease=85)
    f.add("Clothing", tube(loop(.255, .215, .225, .205, .02, 40), .012, rose, 7, closed=True), crease=85)
    for h in (1.05, .97, .70, .58):
        q = f.front(shirt, 0, h)
        f.add("Clothing", blob((0, h, q + .006), (.014, .014, .008), "8A6A4E", 5, 8))

    # the quilt round the shoulders
    n, m = 48, 21
    quilt = refine([(.40, .345, .27, .30, 0, .0), (.60, .335, .265, .285, 0, 0), (.82, .335, .26, .27, 0, 0), (1.0, .325, .245, .245, 0, 0),
                    (1.10, .285, .21, .205, 0, 0), (1.17, .20, .165, .15, 0, 0), (1.215, .150, .155, .125, 0, .004)], m)
    gap = np.interp(quilt[:, 0], [.4, .62, .82, .95, 1.08, 1.21], [52, 52, 50, 42, 24, 12])
    wave = lambda a, t: .045 * t ** 1.1 * np.sin(7 * a + 1.6 * np.sin(a)) + .012 * np.sin(13 * a + 5 * t)
    G = shell(quilt, "FFFFFF", gap, 360 - gap, n + 1, wave).G
    rng = np.random.default_rng(12)
    palette = [blue, "26365C", rose, blue, "26365C", "7A3550", "3F6596", cream]
    C = np.zeros((m - 1, n, 3))
    pick = {}
    for r in range(m - 1):
        for c in range(n):
            cell = (r // 4, (c + 3 * (r // 4)) // 5)
            if cell not in pick:
                near = [pick.get((cell[0], cell[1] - 1)), pick.get((cell[0] - 1, cell[1])), pick.get((cell[0] - 1, cell[1] + 1))]
                pick[cell] = rng.choice([k for k in range(len(palette)) if palette[k] not in [palette[x] for x in near if x is not None]])
            seam = r % 4 == 0 or (c + 3 * (r // 4)) % 5 == 0
            C[r, c] = mix(palette[pick[cell]], "EFE3C8", .22 if seam else 0) * (.86 + .14 * (r / m)) * (1 + .05 * np.sin(c * 1.9 + r))
    f.add("Clothing", patches(G, C), crease=85)
    f.add("Clothing", grid(G * [.975, 1, .975], "8A3F4A"), crease=85)
    f.add("Clothing", fluff(G[0], .020, "E9D9B8", "9C8A68", sides=8, closed=False, amount=.12), crease=85)
    for e in (0, -1):
        f.add("Clothing", tube(G[:, e], .017, "F6EDDA", 8), crease=85)
    f.add("Clothing", tube(curve([G[-1, 0], G[-1, 0] * [.4, 1, 1] + [0, .01, .02], G[-1, -1] * [.4, 1, 1] + [0, .01, .02], G[-1, -1]], 12), .020, "F6EDDA", 8), crease=85)
    f.add("Clothing", fluff(G[-1], .024, "E9D9B8", "9C8A68", sides=8, closed=False, amount=.12), crease=85)

    # a long soft cap that has slipped to one side
    path = curve([(0, 1.40, -.012), (.005, 1.49, -.02), (.045, 1.565, -.03), (.125, 1.575, -.03), (.195, 1.50, -.015), (.225, 1.39, .01)], 26)
    r = np.interp(np.linspace(0, 1, 26), [0, .16, .35, .6, .85, 1], [.150, .142, .108, .070, .040, .024])
    C = np.array([lin("34548A") * 1.05 if (k // 3) % 2 else lin("EADCC0") for k in range(26)])
    seg = tube(path, r, "FFFFFF", 18, up=(0, 0, 1))
    G = seg.V[:26 * 18].reshape(26, 18, 3)
    f.add("Head", patches(G, np.repeat(C[:-1, None], 18, 1), True) + fan(G[-1], C[-1]), crease=85)
    f.add("Head", fluff(loop(.150, .144, .158, 1.405, -.012, 28, tilt=.006), .030, "F6EDDA", "B5A488", seed=6, sides=9, amount=.14), crease=85)
    f.add("Head", blob((.228, 1.355, .014), (.046, .044, .046), "F6EDDA", 9, 12, bump=.12), crease=85)

    # slippers
    for s, x, z in ((1, .097, .075), (-1, -.097, .02)):
        f.add(f"Ankle {s}", blob((x, .048, z), (.082, .052, .128), rose, 9, 16), crease=85)
        f.add(f"Ankle {s}", blob((x, .016, z), (.088, .016, .134), "6E4A44", 7, 18), crease=85)
        f.add(f"Ankle {s}", fluff(ring_path((x, .098, z - .035), (0, 1, .12), .062, 16), .028, "F6EDDA", "B5A488", seed=30 + s, sides=8, amount=.16), crease=85)
        f.add(f"Ankle {s}", blob((x, .098, z + .082), (.026, .022, .026), "F6EDDA", 6, 9, bump=.1), crease=85)

    plague_folio(f)
    enlarge(f)


def fire(f):
    undress(f)
    tuck(f, .40, front=True)
    linen, linen_low, leather, leather_low, cloth, soot = "F0DFC0", "B39A78", "C9793F", "7C4425", "D9622B", "2A211F"
    skin = "B07A58"
    limbs(f, linen, linen, skin, "4A3A38", "5A3B2C", "3A2822", forearm=skin)
    sleeves(f, linen, (.080, .096, .088), cut="F7EAD0", shade="8A6F52")
    face(f, skin, "2E201C", smile=.55, blush="A83E2A", blush_amount=.5, brow_tilt=.05)
    folio(f, "6A3B24", page="F2E3C2")
    for s in (1, -1):                                   # soot up the forearms and on the hands
        i = f.find(f"Elbow {s}")
        i = i[~f.hidden[i]]
        k = np.clip(.5 + .5 * np.sin(f.P[i] @ V3(60, 47, 38) + s), 0, 1) * smooth(.12, .40, f.P[i, 2]) * .85
        f.p.set_linear(i, mix(f.p.linear()[i], soot, k))
    front = lambda x, y: f.cast(f.head, np.stack([x, y, 0 * x], -1)) + [0, 0, .005]
    x = np.linspace(-.098, -.052, 7)
    f.add("Head", ribbon(front(x, 1.292 + .25 * (x + .075)), (0, 0, 1), .022, mix(skin, soot, .72), .002, np.sin(np.linspace(.4, 2.7, 7))))
    x = np.linspace(.02, .062, 6)
    f.add("Head", ribbon(front(x, 1.405 - .2 * (x - .04)), (0, 0, 1), .016, mix(skin, soot, .6), .002, np.sin(np.linspace(.4, 2.7, 6))))

    # shirt, open at the neck
    base = [(.56, .235, .19, .20, 0, .008), (.70, .212, .176, .182, 0, 0), (.82, .198, .168, .17, 0, 0), (.98, .204, .172, .165, 0, 0), (1.10, .192, .156, .148, 0, 0), (1.165, .118, .108, .105, 0, 0)]
    shirt = shell(refine(base, 16), coat_dye(linen_low, linen, "FFF6E2", 10), columns=56, fold=lambda a, t: .03 * t * np.sin(10 * a))
    f.add("Clothing", shirt, crease=85)
    f.add("Clothing", tube(loop(.118, .118, .108, 1.165, .008, 30, tilt=-.03), .022, "FFF6E2", 8, closed=True), crease=85)
    # leather apron: bib, skirt and straps
    skirt = refine([(.33, .278, .285, .235, 0, .02), (.50, .258, .272, .22, 0, .014), (.68, .228, .206, .20, 0, .004), (.82, .212, .184, .184, 0, 0)], 14)
    half = np.interp(skirt[:, 0], [.33, .5, .82], [88, 98, 112])
    G = shell(skirt, "FFFFFF", -half, half, 45, lambda a, t: .03 * t ** 1.3 * np.sin(6 * a)).G
    y, a = G[..., 1], np.arctan2(G[..., 0], G[..., 2])
    C = mix(leather_low, leather, smooth(.28, .68, y))
    C = mix(C, "E09A5C", .35 * np.clip(np.sin(6 * a), 0, 1))
    C = mix(C, soot, .55 * smooth(.62, .30, y) * np.clip(.6 + .4 * np.sin(5 * a + 9 * y), 0, 1))
    f.add("Clothing", grid(G, C), crease=85)
    f.add("Clothing", tube(np.vstack([G[::-1, 0], G[0], G[:, -1]]), .009, "5A3220", 6), crease=85)
    bib = refine([(.80, .215, .186, .18, 0, 0), (.95, .214, .184, .18, 0, 0), (1.06, .206, .172, .16, 0, 0)], 7)
    half = np.interp(bib[:, 0], [.8, 1.06], [58, 40])
    B = shell(bib, "FFFFFF", -half, half, 21).G
    f.add("Clothing", grid(B, mix(leather, "E09A5C", .4 * smooth(.85, 1.06, B[..., 1]))), crease=85)
    f.add("Clothing", tube(np.vstack([B[::-1, 0], B[0], B[:, -1], B[-1, ::-1]]), .008, "5A3220", 6), crease=85)
    for s in (1, -1):
        e = B[-1, -1 if s > 0 else 0]
        f.add("Clothing", ribbon(curve([e, (s * .125, 1.135, .10), (s * .11, 1.165, .0), (s * .10, 1.09, -.14), (s * .06, .84, -.185)], 18), unit(curve([(0, .3, 1), (0, 1, .5), (0, 1, 0), (0, .3, -1), (0, 0, -1)], 18)), .034, "8A4E2A", .010))
    f.add("Clothing", shell([(.79, .219, .192, .192, 0, 0), (.84, .216, .189, .19, 0, 0)], "5A3220", columns=44))
    f.add("Clothing", bow((0, .81, -.20), .10, "5A3220", (0, .1, -1), 1.3), crease=70)

    # head cloth, tied behind
    f.hide(f.find("Head", (-.09, 1.30, -.30), (.09, 1.5, -.12)))
    both = np.concatenate([f.head, f.hair])
    az = np.linspace(0, 360, 40, endpoint=False)
    rows = []
    for t in np.linspace(0, 1, 9):
        low = 6 + 27 * (.5 + .5 * np.cos(np.radians(az))) ** .8
        e = low + (88 - low) * t
        fold = .013 + .007 * np.sin(np.radians(az) * 7 + 2.5 * t) * (1 - t) * (.35 + .65 * (np.cos(np.radians(az)) < .2)) + .012 * np.sin(np.pi * t)
        rows.append(f.around(both, (0, 1.352, -.012), np.c_[az, e], fold))
    G = np.array(rows)
    k = np.sin(np.radians(az) * 7 + 2.5 * np.linspace(0, 1, 9)[:, None])
    C = mix(mix("B04A1C", cloth, smooth(1.36, 1.46, G[..., 1])), "F39A58", np.clip(.35 * k, 0, 1) + .35 * smooth(1.46, 1.52, G[..., 1]))
    f.add("Head", grid(G, C, closed=True), crease=85)
    f.add("Head", tube(G[0], .012, "B84E20", 8, closed=True), crease=85)
    knot = G[0, 20] + [0, .012, -.012]
    f.add("Head", blob(knot, (.034, .028, .024), "B84E20", 7, 10), crease=85)
    for s in (1, -1):
        f.add("Head", ribbon(curve([knot, knot + [s * .055, -.02, -.035], knot + [s * .10, -.11, -.03]], 10), (0, .35, -1), np.linspace(.032, .075, 10), cloth, .010), crease=60)
    # the pencil behind the ear
    a, b = V3(-.146, 1.352, -.10), V3(-.150, 1.378, .125)
    d = unit(b - a)
    f.add("Head", tube([a, b], .0165, "E6B36A", 6), crease=30)
    f.add("Head", tube([b, b + d * .042], [.0165, .006], "F7E3BC", 6), crease=30)
    f.add("Head", tube([b + d * .036, b + d * .058], [.0075, .001], INK, 6), crease=30)
    f.add("Head", tube([a + d * .012, a + d * .036], .0175, "4A3A38", 6), crease=30)

    fire_board(f)
    enlarge(f)


def sentenced(f):
    undress(f)
    hide_legs(f, "Hip", "Knee")
    coal, coal_low, coal_light, bone, wax = "3E3C45", "201F26", "5A5863", "EFE6D2", RED
    limbs(f, coal, bone, "C6AB97", coal_low, coal_low, "26242B")
    sleeves(f, coal, (.078, .086, .076), (.074, .074, .07), .80, bell=.010, lining=bone, shade=coal_low)
    face(f, "CDB3A0", "B9B4AB", smile=.45, blush="B07A6C", blush_amount=.4, brow="8F8A84", brow_tilt=-.05)
    folio(f, "4A4750", page="F1E8D4", spine=RED_DARK)
    f.hide(f.find("Head", (-.09, 1.30, -.30), (.09, 1.5, -.12)))
    base = [(.09, .272, .228, .245, 0, .025), (.38, .246, .204, .216, 0, .016), (.64, .216, .182, .186, 0, .004),
            (.82, .198, .17, .17, 0, 0), (.98, .204, .174, .166, 0, 0), (1.10, .194, .158, .148, 0, 0), (1.17, .126, .112, .108, 0, 0)]
    rows = refine(base, 24)
    pleat = lambda a, t: .028 * t ** .8 * np.sign(np.sin(14 * a)) * np.abs(np.sin(14 * a)) ** .6
    f.add("Clothing", shell(rows, coat_dye(coal_low, coal, coal_light, 14, 0), columns=112, fold=pleat), crease=70)
    # short bone cape over the shoulders
    yoke = refine([(1.00, .262, .222, .215, 0, 0), (1.07, .240, .200, .19, 0, 0), (1.135, .180, .156, .145, 0, 0), (1.185, .122, .118, .108, 0, .004)], 9)
    Y = shell(yoke, "FFFFFF", 9, 351, 56, lambda a, t: .02 * t * np.sin(11 * a)).G
    yy = Y[..., 1]
    f.add("Clothing", grid(Y, np.where((yy < 1.045)[..., None], lin(bone) * .92, mix(coal_low, coal_light, smooth(.99, 1.14, yy)))), crease=85)
    f.add("Clothing", tube(np.vstack([Y[::-1, 0], Y[0], Y[:, -1]]), .012, coal_low, 6), crease=85)
    f.add("Clothing", tube(loop(.122, .122, .108, 1.182, .004, 30, tilt=-.02), .022, "6E6B76", 8, closed=True), crease=85)
    # a lighter front with a row of buttons
    n = 9
    y = rows[:, 0]
    F = np.stack([np.stack([np.sin(q) * np.interp(y, y, rows[:, 1]) * 1.03, y, rows[:, 5] + np.cos(q) * rows[:, 2] * 1.045 + .004], -1) for q in np.radians(np.linspace(-1, 1, n) * 20)], 1)
    keep = y < 1.12
    f.add("Clothing", grid(F[keep], mix("B3A78E", "F3EAD6", smooth(.15, .8, F[keep][..., 1]))), crease=85)
    for e in (0, -1):
        f.add("Clothing", tube(F[keep][:, e] + [0, 0, .002], .010, "8C8676", 6), crease=85)
    for h in (.95, .70, .58, .46, .34, .22):
        f.add("Clothing", blob((0, h, np.interp(h, y, rows[:, 5] + rows[:, 2] * 1.045) + .010), (.017, .017, .010), coal, 6, 10), crease=85)
    # belt with a ring
    f.add("Clothing", shell([(.785, .224, .204, .194, 0, 0), (.835, .221, .201, .191, 0, 0)], "2B2A31", columns=44))
    ringat = V3(.165, .80, .165)
    f.add("Clothing", tube(ring_path(ringat, (.4, 0, 1), .026, 14), .007, "CFC7B4", 6, closed=True))

    # soft cap with a bone band over grey hair, round glasses
    tilt = euler(3, 0, -7)
    f.add("Head", lathe([(.139, -.01), (.146, .012), (.146, .034), (.139, .05)], bone, 28, tilt, (0, 1.395, -.012)), crease=85)
    f.add("Head", lathe([(.137, .046), (.176, .062), (.192, .086), (.176, .112), (.115, .128), (.03, .131), (0, .131)], ["17171D", "17171D", coal_low, coal, coal, coal, coal], 28, tilt, (.012, 1.395, -.016)).warp(lambda V: V + np.stack([0 * V[:, 0], -.10 * np.clip(V[:, 0] - .05, 0, 1) * (V[:, 1] > 1.44), 0 * V[:, 0]], -1)), crease=85)
    for s in (1, -1):
        q = f.cast(f.head, [(s * .054, 1.334, 0)])[0] + [0, 0, .022]
        f.add("Head", tube(ring_path(q, (s * .28, .05, 1), .036, 18), .0055, "2B2A31", 6, closed=True))
        f.add("Head", tube([q + [s * .036, .004, -.006], (s * .125, 1.345, .02)], .0045, "2B2A31", 5))
    f.add("Head", tube(curve([(-.02, 1.342, .150), (0, 1.35, .158), (.02, 1.342, .150)], 6), .005, "2B2A31", 5))

    # chain from the folio to the belt
    sentenced_folio(f)
    enlarge(f)
    path = curve([ringat + [.012, -.02, .012], (.30, .665, .31), (.40, .655, .46), larger((.356, .812, .550))], 60)
    f.add("Held folio", chain(path, 13, .021, .0085), crease=85)
    # the same chain goes up across the chest to the shoulder
    x = np.linspace(.170, -.150, 26)
    y = np.interp(x, [-.150, .170], [1.055, .815])
    z = np.interp(y, rows[:, 0], rows[:, 2]) * np.sqrt(np.clip(1 - (x / .30) ** 2, 0, 1)) + .030
    z = z + .022 * smooth(.98, 1.04, y)
    f.add("Clothing", chain(np.c_[x, y, z], 13, .021, .0085), crease=85)
    f.add("Clothing", tube(ring_path((-.152, 1.062, z[-1]), (-.5, .3, 1), .024, 14), .008, "8B8578", 6, closed=True), crease=85)


def chain(path, links, width, thick, light="E2DAC6", dark="A79F8E"):
    step = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
    point = lambda d: np.array([np.interp(d, step, path[:, j]) for j in range(3)])
    out = []
    for k in range(links):
        d = step[-1] * (k + .5) / links
        c, t = point(d), unit(point(d + .01) - point(d - .01))
        side = unit(np.cross(t, [.1, .2, 1]))
        u = side if k % 2 else unit(np.cross(side, t))
        a = np.linspace(0, 2 * np.pi, 12, endpoint=False)
        reach = step[-1] / links * .74
        out.append(tube(c + np.cos(a)[:, None] * t * reach + np.sin(a)[:, None] * u * width, thick, light if k % 2 else dark, 6, closed=True))
    return join(*out)


def seal(at, r, colour, R=None):
    """Pressed wax: an uneven disc with a raised rim and a plain cross-cut mark."""
    a = np.linspace(0, 2 * np.pi, 22, endpoint=False)
    k = 1 + .07 * np.sin(5 * a + .5) + .05 * np.sin(3 * a)
    ring = lambda q, z: np.stack([r * q * k * np.sin(a), r * q * k * np.cos(a), np.full(22, z)], -1)
    G = np.stack([ring(.96, -.006), ring(1, .0), ring(.9, .010), ring(.72, .010), ring(.66, .004)])
    s = grid(G, np.repeat(np.stack([lin(colour) * v for v in (.6, .8, 1.35, 1.1, .7)])[:, None], 22, 1), closed=True) + fan(ring(.66, .004), lin(colour) * .95)
    mark = join(*(tube([(-np.cos(q) * r * .42, -np.sin(q) * r * .42, .006), (np.cos(q) * r * .42, np.sin(q) * r * .42, .006)], r * .075, lin(colour) * 1.5, 5) for q in (.5, 1.55, 2.6)))
    return (s + mark).move(euler(-18) if R is None else R, at)


# ---------------------------------------------------------------- second version: one dress for all, a shawl for the region
SHAWL = dict(Frost=("2F6291", "1B3C60", "F4E8CE"), Holy=("0E8E8C", "07504F", "F5ECD9"), Plague=("F0E2C2", "B59F78", "C9756E"),
             Fire=("E8743A", "9C3F1A", "F7E3BC"), Sentenced=("8A222E", "4C141D", "EFE6D2"))
SKINS = dict(Frost=("DDA98A", "3B2A22"), Holy=("9A664A", "2B1D1A"), Plague=("D9AE90", "7A5C44"), Fire=("B07A58", "2E201C"), Sentenced=("CDB3A0", "A9A49C"))


def shared(region):
    def dress(f):
        main, low, edge = SHAWL[region]
        ink, ink_low, ink_light, bone = "34323D", "1B1A22", "55525F", "EFE6D2"
        undress(f)
        hide_legs(f, "Hip", "Knee")
        skin, hair = SKINS[region]
        limbs(f, ink, bone, skin, ink_low, ink_low, "4A3428")
        sleeves(f, ink, (.078, .086, .076), (.074, .072, .066), .80, bell=.004, lining=bone, shade=ink_low)
        face(f, skin, hair, smile=.8, blush="C4503E", blush_amount=.55, lids=1. if region == "Plague" else 0, brow_tilt=.05)
        folio(f, main if region not in ("Plague", "Sentenced") else "5E6B4A" if region == "Plague" else "4A4750", page="F6EFDC")
        base = [(.13, .275, .23, .25, 0, .025), (.38, .25, .206, .22, 0, .018), (.64, .218, .182, .19, 0, .006), (.82, .198, .17, .17, 0, 0),
                (.98, .204, .174, .166, 0, 0), (1.10, .194, .158, .148, 0, 0), (1.17, .126, .112, .108, 0, 0)]
        rows = refine(base, 28)
        cloth = shell(rows, "FFFFFF", columns=72, fold=lambda a, t: .035 * t ** 1.4 * np.sin(9 * a + np.sin(2 * a)))
        y = cloth.G[..., 1]
        C = coat_dye(ink_low, ink, ink_light, 9, 1.0)(cloth.G)
        C = np.where(((y > .20) & (y < .275))[..., None], lin(bone), C)
        f.add("Clothing", grid(cloth.G, C, closed=True), crease=85)
        yy = np.linspace(.30, 1.0, 12)
        z = np.interp(yy, rows[:, 0], rows[:, 2] + rows[:, 5]) + .008
        for h in (.95, .70, .58, .46, .34):
            f.add("Clothing", blob((0, h, np.interp(h, yy, z) + .008), (.017, .017, .010), bone, 6, 10), crease=85)
        f.add("Clothing", shell([(.775, .222, .196, .194, 0, 0), (.835, .218, .192, .189, 0, 0)], "6B4630", columns=44))
        # the shawl
        G = shell(refine([(.86, .315, .255, .26, 0, 0), (.95, .318, .25, .25, 0, 0), (1.05, .318, .235, .232, 0, 0), (1.125, .285, .208, .20, 0, 0), (1.172, .195, .165, .15, 0, 0), (1.20, .135, .138, .12, 0, .004)], 16),
                  "FFFFFF", np.interp(np.linspace(0, 1, 16), [0, .5, 1], [46, 28, 8]), 360 - np.interp(np.linspace(0, 1, 16), [0, .5, 1], [46, 28, 8]), 72,
                  lambda a, t: .035 * t * np.sin(9 * a + np.sin(a))).G
        a = np.arctan2(G[..., 0], G[..., 2])
        t = np.linspace(0, 1, 16)[:, None]
        C = mix(low, main, np.clip(.62 + .5 * t + .28 * np.sin(9 * a + np.sin(a)) * (1 - t), 0, 1))
        C = np.where(((t > .10) & (t < .24))[..., None], lin(edge), C)
        if region == "Plague":                         # patchwork
            cell = (np.arange(15)[:, None] // 3 * 3 + np.arange(71)[None] // 6)
            C = np.array([lin(k) for k in ("33507F", "26365C", "B5525A", "EFE3C8")])[(cell * 7 + np.arange(15)[:, None] // 3) % 4]
            seam = (np.arange(15)[:, None] % 3 == 0) | (np.arange(71)[None] % 6 == 0)
            f.add("Clothing", patches(G, np.where(seam[..., None], C * .72, C)), crease=85)
        else:
            f.add("Clothing", grid(G, C), crease=85)
        if region == "Frost":
            f.add("Clothing", fluff(np.vstack([G[::-1, 0], G[0], G[:, -1]]), .024, "F4E8CE", "B2966F", sides=8, closed=False, amount=.2), crease=85)
        f.add("Clothing", tube(np.vstack([G[::-1, 0], G[0], G[:, -1]]), .010, low, 6), crease=85)
        f.add("Clothing", tube(loop(.132, .134, .116, 1.195, .006, 34, tilt=-.03), .032, edge if region == "Frost" else mix(low, main, .9), 9, closed=True), crease=85)
        f.add("Clothing", blob((0, 1.135, .168), (.026, .026, .018), edge, 7, 12), crease=85)
        az = np.linspace(0, 360, 36, endpoint=False)
        f.add("Head", tube(f.around(f.hair, (0, 1.345, -.01), np.c_[az, 38 + 10 * np.cos(np.radians(az))], .004), .015, main, 8, flat=1.35, closed=True), crease=85)
        {"Frost": lambda: (frost_tags(f), frost_folio(f)), "Holy": lambda: holy_tray(f), "Plague": lambda: plague_folio(f),
         "Fire": lambda: fire_board(f), "Sentenced": lambda: sentenced_folio(f)}[region]()
    return dress


BUILD = dict(Frost=frost, Holy=holy, Plague=plague, Fire=fire, Sentenced=sentenced)


def dyes(text):
    return dict(pair.split(">") for pair in text.split())


# the same clothes in the palette of the whole world: bone, shadow and one accent for each region
WORLD = dict(
    Frost=dyes("7A4931>22305A 482B20>121A36 97633F>3A4B7E 855237>2A3A69 2A1812>0D1328 DFC79C>E8DECB 9A7B52>A39A8C BC552C>7E5C44 A44B2A>C0836A 2F5F7A>C0836A "
               "2B1C18>10172E 3E281F>4A3426 5B3A2A>67493A 6A4431>7E5C44 7A5038>8C6A50 875A3F>9A775B 33241F>1B2338 4A3228>5A4132 2C2020>2E2219 "
               "E2C28C>E8DECB EBCFA2>C0836A 35546E>22305A"),
    Holy=dyes("F5ECD9>EFE7D8 BFAE93>B9AC9A 0E9C9A>279FA4 0A6968>176A6E 35B5AF>50BABE D98C6A>8A2B34 7DD6CF>8ED3D4"),
    Plague=dyes("EFE3C8>DCCB9A E3D9C4>DCCB9A 8C8068>857550 B7AC95>A8966A E8DFCB>DCCB9A F7F0DF>EBDFB8 33507F>3B2F24 26365C>291F18 B5525A>B8794E 7A3550>5B4433 "
                "3F6596>E9DD8C 8A3F4A>33291F E9D9B8>EBDFB8 9C8A68>857550 F6EDDA>F1E7C9 B5A488>A8966A 34548A>4A3A2C EADCC0>EBDFB8 D8504A>6BB797 6E4A44>241C15 5E6B4A>33291F B7BF8C>D2D2A6 6F8F7C>9DB096 EFE6C6>F3EBCF"),
    Fire=dyes("F0DFC0>D8CDB6 F7EAD0>E4DAC6 FFF6E2>EBE3D2 B39A78>8F8570 8A6F52>6E6454 C9793F>8A5A38 7C4425>4F3220 E09A5C>A97450 5A3220>1C1A1C 8A4E2A>3A2A20 "
              "4A3A38>1C1A1C 5A3B2C>2A2422 3A2822>1C1A1C D9622B>D8CDB6 B04A1C>8F8570 F39A58>EBE3D2 B84E20>B0A48C D69A58>8A5A38 E0A968>A97450 262C36>1C1A1C 6A3B24>8A5A38"),
    Sentenced=dyes("EFE6D2>E4DACA F3EAD6>EDE4D6 3E3C45>24282F 201F26>14171C 5A5863>434A55 26242B>14171C 6E6B76>535B67 2B2A31>14171C 9E1B2B>751E26 4A4750>751E26"))


def build(region, one_dress=False, world=True):
    f = Figure("QuestArchivist_" + region, BASE)
    kit.DYES.update(WORLD[region] if world else {})
    (shared(region) if one_dress else BUILD[region])(f)
    kit.DYES.clear()
    f.finish()
    return f


def views(region, bank=None):
    b = bank or build(region).bank
    return [look.job(b, region, yaw=-25, pitch=16, w=560, h=720, ss=2), look.job(b, region, yaw=150, pitch=16, w=560, h=720, ss=2), look.job(b, region, yaw=-20, w=470, h=720, ss=2), look.job(b, region, yaw=-20, w=130, h=140, scale=70 / 1.62)]


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "look":
        names = a[2:] or list(BUILD)
        jobs = []
        for r in names:
            f = build(r.lstrip('+'), r[0] == '+')
            r = r.lstrip('+')
            print(r, f.n, "->", len(f.p.pos), "triangles", len(f.p.tri))
            jobs += views(r, f.bank)
        im = look.shots(jobs)
        look.col([look.row(im[i:i + 4]) for i in range(0, len(im), 4)]).save(a[1])
    else:
        for r in BUILD:
            f = build(r)
            f.bank.save(f.path)
            print("wrote", f.path.name)
