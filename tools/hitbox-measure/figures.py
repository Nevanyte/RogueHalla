#!/usr/bin/env python3
"""Fits the hit box of every creature to its sculpted figure as the game's camera draws it (P-HITBOX-NEW-MODELS-1).

    python3 tools/hitbox-measure/figures.py              # the measured table and the proposed rows
    python3 tools/hitbox-measure/figures.py --fixture    # also writes crates/rh-sim/tests/fixtures/creature-bodies.json

Reads client-unity/UnityProject/Assets/Resources/Sculpture/*.bytes through Tools/sculpt_bank.py. Needs numpy and scipy.

A figure stands on the ground plane; the camera's ground squash (.78, ArenaView.GroundSquash) and the figure's tilt
(SculptedActor.Pitch = asin .78) put a point h tiles above the feet and z tiles north of them at 32 z + 25.7 h units north.
For 2 standing and 4 walking pictures in 8 directions the body is drawn, unit by unit. Weapons, wings, tails, loose cloth, hair,
effects (by joint name) and everything thinner than a quarter tile do not count. The share of pictures that show body in a unit
square is the map P. The box, even to both sides, is the one with the largest sum of (P - 0.3): each strip it takes in is
body in more than three pictures of ten. It is never narrower than the feet (10) and starts between 0 and 10 south of them. It
never ends below 30: a hero's shot flies 30 above its ground line, and bots aim at the ground a creature stands on. The
0.3 comes from the giant's row, which it meets within 5 units. Creatures whose boxes differ by 3 or less share a row.
"""
import itertools, json, math, re, sys
from pathlib import Path
import numpy as np
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
UNITY = ROOT / "client-unity/UnityProject"
sys.path.insert(0, str(UNITY / "Tools"))
import sculpt_bank as sb  # noqa: E402

SQUASH = .78
LIFT = 32 * math.cos(math.asin(SQUASH)) / SQUASH
WEST, EAST, SOUTH, NORTH = -140, 140, -70, 190
SHARE, FEET, SHOT = .3, 10, 30
THIN = 4
OUT = re.compile(r"grip$|Firebrand|Brand flame|bow |Bow string|recurve|Draw string|arrow|[Ll]auncher|court emblem|Herbal staff|"
                 r"Gothic arch|Gate shield|Lantern|censer|Loose end|[Ww]ing hinge|[Tt]ail|Scarf|Coat tail|^Hem|^Train|^Locks|^Halo|"
                 r"^Bell|^Fire$|Apron|moss|Sheet|mantle|^Skirt|[Ss]eal|flecks|dissolution|defeat emblem|Dragging chain|"
                 r"Burden halo|Incense|Coal flare|^Origin|Caps|Growth|Red pearl")
KEEP = re.compile(r"Sword arm")
MOBS = """EmberImp CinderHound MagmaBrute FlameCaller Wyrmling AshDrake Bailiff ChainWarden Inquisitor Pardoner Executioner Gaoler
PlagueRat Bloatfly RotMonk MiasmaWitch RatOgre FrostWisp IceGolem RimeStalker FrostbowSentry GlacialWarden AvalancheTroll Acolyte
SeraphShard Penitent Zealot BloodSaint Archon""".split()
STAGES = [((), 1.), (("shoulder", "arm", "leg", "hips"), 1.06), (("shoulder", "arm", "leg", "hips", "crest", "back", "head"), 1.12)]


def drawn(points, tri):
    w, h = EAST - WEST, NORTH - SOUTH
    a, b, c = (points[tri[:, k]] for k in range(3))
    area = .5 * abs((b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (b[:, 1] - a[:, 1]))
    i = np.repeat(np.arange(len(tri)), np.minimum(np.ceil(area * 5 + 3), 4000).astype(int))
    g = np.random.default_rng(1)
    u, v = g.random(len(i)), g.random(len(i))
    f = u + v > 1
    u[f], v[f] = 1 - u[f], 1 - v[f]
    q = a[i] + u[:, None] * (b - a)[i] + v[:, None] * (c - a)[i]
    x, y = (q[:, 0] - WEST).astype(int), (q[:, 1] - SOUTH).astype(int)
    ok = (x >= 0) & (x < w) & (y >= 0) & (y < h)
    m = np.zeros((h, w), bool)
    m[y[ok], x[ok]] = True
    return nd.binary_closing(m)


def body_map(bank):
    names, p = bank.info.get("nodes") or bank.info["names"], bank.body()
    bone = p.skin["b"][np.arange(len(p.pos)), p.skin["w"].argmax(1)] if bank.kind == "CH01" else p.bone
    good = np.array([bool(KEEP.search(s)) or not OUT.search(s) for s in names])[bone]
    tri = p.tri[good[p.tri].all(1)]
    clips = [m["name"] for m in bank.info["moves"]] if bank.kind == "CH01" else [c["key"] for c in bank.info["clips"]]
    walk = "Walk" if "Walk" in clips else "Move"
    y, x = np.mgrid[-THIN:THIN + 1, -THIN:THIN + 1]
    total, k = 0., 0
    for clip, at in [("Idle", 0.), ("Idle", .5)] + [(walk, t / 4) for t in range(4)]:
        at_rest, _ = sb.posed(bank, p, clip, at)
        for t in np.arange(8) * math.pi / 4:
            c, s = math.cos(t), math.sin(t)
            q = np.c_[32 * (at_rest[:, 0] * c + at_rest[:, 2] * s), 32 * (-at_rest[:, 0] * s + at_rest[:, 2] * c) + LIFT * at_rest[:, 1]]
            total = total + nd.binary_opening(drawn(q, tri), x * x + y * y <= THIN * THIN)
            k += 1
    return total / k


def companion(stage):
    bank = sb.load(sb.SCULPT / "Zombie.bytes")
    nodes = bank.info["nodes"]
    parts, size = STAGES[stage]
    keys = np.frombuffer(bank.keys, "<f4").copy().reshape(-1, len(nodes), 10)
    for s in parts:
        keys[:, nodes.index("Growth " + s), 7:] = 1
    keys[:, 1, 7:] *= size
    bank.keys = keys.tobytes()
    return body_map(bank)


def fit(m):
    """(half width, south edge, north edge) seen from the feet; whole numbers, whole centre."""
    m = m.copy()
    m[:-10 - SOUTH] = 0
    mid = m.shape[1] // 2
    g = m - SHARE
    c = np.cumsum(g[:, mid:] + g[:, :mid][:, ::-1], 1)
    top = None
    for half in range(6, mid):
        col = np.r_[0, np.cumsum(c[:, half - 1])]
        low = np.minimum.accumulate(col)
        j = int((col - low).argmax())
        if top is None or col[j] - low[j] > top[0]:
            top = (col[j] - low[j], half, int(np.where(col[:j + 1] == low[j])[0][-1]) + SOUTH, j + SOUTH)
    _, half, s, n = top
    s, n = min(s, 0), max(n, SHOT)
    return max(half, FEET), s, n + (n - s) % 2


def groups(one):
    far = lambda a, b: max(abs(a[0] - b[0]) * 1.3, abs(a[1] - b[1]) * .8, abs(a[2] - b[2]))
    g = [[n] for n in one]
    while True:
        d, i, j = min((max(far(one[a], one[b]) for a in x for b in y), i, j)
                      for (i, x), (j, y) in itertools.combinations(enumerate(g), 2))
        if d > 3:
            return g
        g[i] += g.pop(j)


def main():
    maps = {n: body_map(sb.load(sb.SCULPT / (n + ".bytes"))) for n in MOBS}
    maps["companion"] = sum(companion(s) for s in range(3)) / 3
    one = {n: fit(maps[n]) for n in MOBS}
    print("boxes(id, key, half width, half height, centre): the creatures of the row")
    for g in sorted(groups(one), key=lambda g: one[g[0]][2]) + [["companion"]]:
        half, s, n = fit(sum(maps[k] for k in g) / len(g))
        print(f"{half:.1f}, {(n - s) / 2:.1f}, {(n + s) / 2:.1f}   {' '.join(g)}")
    if "--fixture" in sys.argv:
        rows = []
        for n, m in maps.items():
            m = m[-24 - SOUTH:104 - SOUTH, -68 - WEST:68 - WEST].reshape(32, 4, 34, 4).mean((1, 3))
            grid = np.floor((m + m[:, ::-1]) / 2 * 9.999).astype(int)[::-1]
            rows.append(json.dumps(n[0].lower() + n[1:]) + ":" + json.dumps(["".join(map(str, r)) for r in grid], separators=(",", ":")))
        out = ROOT / "crates/rh-sim/tests/fixtures/creature-bodies.json"
        out.write_text('{"cell":4,"west":-68,"south":-24,"bodies":{\n' + ",\n".join(rows) + "\n}}\n")


if __name__ == "__main__":
    main()
