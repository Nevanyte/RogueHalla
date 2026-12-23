#!/usr/bin/env python3
"""P-LORE-REDESIGN-1 part D: Moss's woven pack, a separate piece carried by the chest joint.

Writes Resources/Sculpture/Details/MossPack.bytes. Moss's own bank is not changed.
Modelled in world space on the idle pose (y up, the figure faces +z), then stored in the chest joint's space.

    python3 pack.py
"""
import json, struct, sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb

OUT = sb.SCULPT / "Details/MossPack.bytes"
TAU = 2 * np.pi
INK, ROPE, WITHE, LEAF = "2E2010", "B18B4C", "B08A49", "6E9444"


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def ease(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def quads(rows, cols):
    i, j = np.meshgrid(np.arange(rows - 1), np.arange(cols), indexing="ij")
    a, b = (i * cols + j).ravel(), (i * cols + (j + 1) % cols).ravel()
    return np.concatenate([np.stack([a, b, b + cols], 1), np.stack([a, b + cols, a + cols], 1)])


class Model:
    def __init__(self):
        self.v, self.n, self.c, self.g, self.t, self.count = [], [], [], [], [], 0

    def add(self, mesh, glow=None):
        v, n, c, t = mesh
        self.v.append(v), self.n.append(n), self.c.append(np.clip(c, 0, 255)), self.t.append(t + self.count)
        self.g.append(np.zeros_like(v) if glow is None else glow)
        self.count += len(v)


def lathe(profile, colours, sides=10):
    a = np.arange(sides) * TAU / sides
    r, y = np.array(profile, float).T
    v = np.stack([np.outer(r, np.cos(a)), np.repeat(y[:, None], sides, 1), np.outer(r, np.sin(a))], -1).reshape(-1, 3)
    slope = np.gradient(r, edge_order=1), np.gradient(y, edge_order=1)
    n = np.stack([np.outer(slope[1], np.cos(a)), np.repeat(-slope[0][:, None], sides, 1), np.outer(slope[1], np.sin(a))], -1).reshape(-1, 3)
    return v, n + 1e-6, np.repeat(np.array([rgb(h) for h in colours]), sides, 0), quads(len(r), sides)


def place(mesh, at, scale=1.0, turn=None):
    v, n, c, t = mesh
    turn = np.eye(3) if turn is None else turn
    return v @ turn.T * scale + at, n @ turn.T, c, t


def tilt(x=0.0, z=0.0):
    cx, sx, cz, sz = np.cos(x), np.sin(x), np.cos(z), np.sin(z)
    return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1.]]) @ np.array([[1., 0, 0], [0, cx, -sx], [0, sx, cx]])


def rope(path, radius, turns, sides=10):
    """Two thick strands. The rings turn with the twist, so the ink between the strands is one unbroken bold line."""
    path = np.array(path, float)
    n, tangent = len(path), np.gradient(path, axis=0)
    tangent /= np.linalg.norm(tangent, axis=1, keepdims=True)
    side = np.cross(tangent[0], [0, 0, 1.] if abs(tangent[0][2]) < .9 else [1., 0, 0])
    v, m, c = [], [], []
    for i in range(n):
        side = side - tangent[i] * (side @ tangent[i])
        side /= np.linalg.norm(side)
        a = np.arange(sides) * TAU / sides - i / (n - 1) * TAU * turns
        out = np.outer(np.cos(a), side) + np.outer(np.sin(a), np.cross(tangent[i], side))
        hump = np.sin(np.pi * ((np.arange(sides) * 2 / sides) % 1)) ** .6
        v.append(path[i] + out * (radius * (.86 + .2 * hump))[:, None])
        m.append(out)
        k = ease(hump, .2, .6)[:, None]
        c.append(rgb(INK) * (1 - k) + k * (rgb(ROPE) * .98 + 34 * ease(hump, .8, 1.)[:, None]))
    return np.concatenate(v), np.concatenate(m), np.concatenate(c), quads(n, sides)


def curve(points, n):
    p = np.array(points, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    q = np.stack([np.interp(np.linspace(0, d[-1], n), d, p[:, i]) for i in range(3)], 1)
    for _ in range(3):
        q[1:-1] = (q[:-2] + 2 * q[1:-1] + q[2:]) / 4
    return q


def mushroom(cap, edge):
    mesh = lathe([(0, -.12), (.016, -.12), (.013, -.02), (.018, 0), (.056, -.004), (.060, .006), (.050, .028), (.028, .044), (0, .050)],
                 ["D9CBA8", "D9CBA8", "EFE3C4", edge, edge, cap, cap, cap, cap])
    mesh[2][(mesh[0][:, 1] > .02) & (np.arange(len(mesh[0])) % 5 == 0)] = rgb("FFF4D0")
    return mesh


def bottle():
    return lathe([(0, -.085), (.030, -.085), (.036, -.070), (.034, -.030), (.018, -.012), (.018, .004), (.024, .004), (.024, .020), (0, .022)],
                 ["8FC21C", "8FC21C", "C8F028", "C8F028", "5FBFA8", "2C6B5C", "C99A58", "E0B878", "E0B878"], 9)


def surface(bank):
    """Points on Moss's collar and short cape, for the straps to lie on."""
    p = bank.body()
    pos, _ = sb.posed(bank)
    names = np.array(bank.info["names"])[p.skin["b"][:, 0]]
    tri = p.tri[~np.isin(names, ["Head", "Neck", "Locks"])[p.tri].any(1)]
    a, b, c = (pos[tri[:, i]] for i in range(3))
    area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
    rng = np.random.default_rng(2)
    k, u, v = rng.choice(len(tri), 60000, p=area / area.sum()), *rng.random((2, 60000))
    flip = u + v > 1
    u[flip], v[flip] = 1 - u[flip], 1 - v[flip]
    q = a[k] * (1 - u - v)[:, None] + b[k] * u[:, None] + c[k] * v[:, None]
    return q[q[:, 1] < 1.215]


def build(bank):
    m = Model()
    zc, y0, y1, corner = -.355, .715, 1.125, .55

    def wall(t, a, k=1.0):
        a = np.asarray(a, float)
        bulge = 1 + .10 * np.sin(np.pi * t)
        x, z = (.175 + .040 * t ** .8) * bulge, (.100 + .022 * t ** .8) * bulge
        c, s = np.cos(a), np.sin(a)
        return np.stack([x * k * np.sign(c) * np.abs(c) ** corner, np.broadcast_to(y0 + (y1 - y0) * t, c.shape),
                         zc + z * k * np.sign(s) * np.abs(s) ** corner], -1)

    # the weave: broad withes over and under upright ribs, ink in the gaps
    rows, cols, bands, ribs = 40, 104, 13, 26
    a = np.arange(cols) * TAU / cols
    v, c = [], []
    for i in range(rows):
        t = i / (rows - 1)
        band, across = int(t * bands), (t * bands) % 1
        over = np.sin(np.pi * (a / TAU * ribs + band + .25))
        lift = np.sin(np.pi * across) ** .5 * (.5 + .5 * np.sign(over) * np.abs(over) ** .5)
        v.append(wall(t, a, 1 + .045 * (lift - .4)))
        k = ease(lift, .10, .34)[:, None]
        c.append(rgb("3A2A14") * (1 - k) + k * rgb(LEAF if band in (4, 5) else WITHE) * (.84 + .3 * lift)[:, None])
    normal = np.tile(np.stack([np.cos(a), np.full(cols, .12), np.sin(a)], 1), (rows, 1))
    m.add((np.concatenate(v), normal, np.concatenate(c), quads(rows, cols)))
    ring = np.linspace(0, TAU, 109)
    m.add(rope(wall(1., ring, 1.02), .023, 12))
    m.add(rope(wall(.02, ring[::2]), .016, 6, 6))

    # what it carries: moss, mushrooms, a rolled map
    edge = wall(.93, a[::4], .96)
    n = len(edge)
    m.add((np.vstack([edge, [[0, y1 + .03, zc]]]), np.tile([0, 1., 0], (n + 1, 1)),
           np.vstack([np.tile(rgb("4F7A36"), (n, 1)), rgb("7DA34C")]), np.array([[i, (i + 1) % n, n] for i in range(n)])))
    gold, red = ("F2C420", "C98A12"), ("B5482F", "7A2A1E")
    for x, z, h, size, tx, tz, kind in ((-.11, -.02, .155, 1.35, -.1, .25, gold), (-.03, -.05, .115, 1., -.25, .05, gold),
                                        (-.165, .03, .10, .85, 0, .5, gold), (.055, -.045, .10, .85, -.3, -.15, red),
                                        (.10, -.02, .075, .65, -.1, -.4, red)):
        m.add(place(mushroom(*kind), [x, y1 + h, zc + z], size, tilt(tx, tz)))
    m.add(place(lathe([(0, -.11), (.026, -.11), (.026, .11), (.012, .112), (0, .10)], ["CDBB8E", "E6D7AE", "F0E4C2", "8A6A3A", "5A4320"]),
                [.155, y1 + .10, zc - .01], 1, tilt(0, -.38)))

    # a small lantern on one side, four bottles clipped under the rim at the back
    lamp = place(lathe([(0, -.075), (.034, -.075), (.034, -.060), (.028, -.055), (.034, -.030), (.030, 0), (.036, .006), (.020, .026), (.006, .032), (.006, .05), (0, .05)],
                       ["3A2E20", "3A2E20", "5A4320", "FFB43C", "FFD98A", "FFB43C", "5A4320", "3A2E20", ROPE, ROPE, ROPE]), wall(.62, 0.) + [.045, -.02, 0], 1.15)
    lit = np.zeros_like(lamp[0])
    lit[30:60] = [78, 56, 22]
    m.add(lamp, lit)
    for deg in (238, 259, 281, 302):
        at = wall(.80, np.radians(deg), 1.10) + [0, -.02, -.018]
        mesh = place(bottle(), at, 1.12)
        lit = np.zeros_like(mesh[0])
        lit[9:36] = [34, 44, 10]
        m.add(mesh, lit)
        m.add(rope(curve([at + [0, .02, 0], at + [0, .05, .008], wall(.99, np.radians(deg), 1.05)], 6), .008, 1, 6))

    # a bedroll below, held by two turns of cord
    half, at = .215, np.array([0, y0 - .055, zc - .005])
    roll = lathe([(0, -half), (.030, -half), (.050, .006 - half), (.062, .02 - half), (.062, half - .02), (.050, half - .006), (.030, half), (0, half)],
                 ["7A3E30", "D9BC7C", "7A3E30", "96553F", "96553F", "7A3E30", "D9BC7C", "7A3E30"], 14)
    m.add(place(roll, at, 1, np.array([[0, 1., 0], [-1., 0, 0], [0, 0, 1.]])))
    for x in (-.115, .115):
        m.add(rope([at + [x, .066 * np.cos(q), .066 * np.sin(q)] for q in np.linspace(0, TAU, 22)], .013, 2, 6))

    # shoulder straps: over the collar beside the hood, down the front of the short cape, ends turned under
    cloth = surface(bank)
    for s in (-1, 1):
        near = lambda x: cloth[np.abs(cloth[:, 0] - x) < .02]
        path, wide = [wall(.86, np.pi / 2 - s * .78)], .245
        for z in np.linspace(-.20, .20, 13):
            q = near(s * wide)
            q = q[np.abs(q[:, 2] - z) < .02]
            if len(q):
                path.append([s * wide, np.percentile(q[:, 1], 97) + .020, z])
        for y in np.linspace(1.08, .90, 7):
            x = s * (wide - .055 * (1.08 - y) / .18)
            q = near(x)
            q = q[(np.abs(q[:, 1] - y) < .018) & (q[:, 2] > .05)]
            if len(q):
                path.append([x, y, np.percentile(q[:, 2], 97) + .014])
        path.append(np.array(path[-1]) + [s * .02, -.035, -.035])
        m.add(rope(curve(path, 76), .027, 6))
    return m


def main():
    bank = sb.parse(sb.base_bytes("100993e41", sb.SCULPT / "Moss.bytes"))
    m = build(bank)
    v, n, c, g, t = (np.concatenate(x) for x in (m.v, m.n, m.c, m.g, m.t))
    chest = np.linalg.inv(sb.joints(bank)[bank.info["names"].index("Chest")])
    v, n = v @ chest[:3, :3].T + chest[:3, 3], n @ chest[:3, :3].T
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    head = json.dumps({"id": "MossPack", "nodes": ["Origin"], "parents": [-1], "vertices": len(v), "indices": int(t.size),
                       "clips": [{"key": "Idle", "frames": 1, "first": 0, "sourceStart": 0, "duration": 0}]}, separators=(",", ":")).encode()
    colour = np.round(np.sqrt(sb.srgb_to_linear(c)) * 255).astype("u1")
    OUT.write_bytes(b"RH01" + struct.pack("<i", len(head)) + head + v.astype("<f4").tobytes() + np.round(n * 127).astype("i1").tobytes()
                    + bytes(len(v)) + colour.tobytes() + g.astype("u1").tobytes() + t.astype("<u2").tobytes()
                    + np.array([0, 0, 0, 0, 0, 0, 1, 1, 1, 1], "<f4").tobytes())
    print(f"{OUT.name}: {len(v)} vertices, {len(t)} triangles")


if __name__ == "__main__":
    main()
