#!/usr/bin/env python3
"""P-LORE-REDESIGN-1 part C: rebuild MagmaBrute.bytes from the base commit, with an old pickaxe in the shoulder rock.

    python3 stone.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb
from lore_redesign_check import BASE

WOOD, IRON, RUST, ROCK = "7D6049", "6F7276", "7A4A35", "695559"


def unit(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


class Figure:
    def __init__(self, name):
        path = sb.SCULPT / (name + ".bytes")
        self.path, self.bank = path, sb.parse(sb.base_bytes(BASE, path))
        p = self.bank.body()
        P, _ = sb.posed(self.bank)
        self.M = sb.joints(self.bank)
        self.T, self.tb = P[p.tri], p.bone[p.tri[:, 0]]
        self.rng = np.random.default_rng(7)

    def bone(self, node):
        return self.bank.info["nodes"].index(node)

    def hit(self, bone, origin, d):
        """First surface point of one bone along a ray."""
        T = self.T[self.tb == bone]
        a, e1, e2 = T[:, 0], T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]
        h = np.cross(d, e2)
        det = (e1 * h).sum(1)
        ok = np.abs(det) > 1e-10
        det = np.where(ok, det, 1)
        s = origin - a
        u = (s * h).sum(1) / det
        q = np.cross(s, e1)
        v = (q @ d) / det
        t = (e2 * q).sum(1) / det
        ok &= (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0)
        return origin + d * t[ok].min() if ok.any() else None

    def mesh(self, bone, tris, colours, outward=None):
        """Flat triangles (m,3,3) in world space at Idle with linear corner colours, stored in the bone's space."""
        tris, colours = np.array(tris, float), np.array(colours, float)
        n = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
        if outward is not None:                       # wind every face toward its outside
            flip = (n * (tris.mean(1) - outward)).sum(1) < 0
            tris[flip], colours[flip], n[flip] = tris[flip][:, ::-1], colours[flip][:, ::-1], -n[flip]
        inv = np.linalg.inv(self.M[bone])
        local = tris.reshape(-1, 3) @ inv[:3, :3].T + inv[:3, 3]
        normal = np.repeat(n, 3, axis=0) @ self.M[bone][:3, :3]
        index = self.bank.add(local, normal, np.arange(len(local)).reshape(-1, 3), bone, "000000")
        self.bank.body().set_linear(index, colours.reshape(-1, 3))

    def save(self):
        self.bank.save(self.path)
        print(f"{self.path.name}: {len(self.bank.body().pos)} vertices")


def linear(hex_colour):
    return sb.srgb_to_linear([int(hex_colour[k:k + 2], 16) for k in (0, 2, 4)])


def loft(path, radii, sides, rng, turn=0.0, flat=1.0, across=(0, 0, 1)):
    """A faceted tube through `path`; `flat` squashes it along `across`."""
    P, rings = np.array(path, float), []
    for i, p in enumerate(P):
        d = unit(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)])
        a = unit(np.asarray(across, float) - d * (d @ across))
        b = np.cross(d, a)
        ang = turn + np.arange(sides) * 2 * np.pi / sides
        rings.append(p + (np.cos(ang)[:, None] * a * flat + np.sin(ang)[:, None] * b) * radii[i])
    faces = []
    for i in range(len(P) - 1):
        tone = rng.uniform(.93, 1.07)
        for k in range(sides):
            a, b = rings[i][k], rings[i][(k + 1) % sides]
            c, d = rings[i + 1][(k + 1) % sides], rings[i + 1][k]
            shade = tone * rng.uniform(.88, 1.12)
            inside = (P[i] + P[i + 1]) / 2
            faces += [([a, b, c], inside, shade), ([a, c, d], inside, shade)]
    for i, j in ((0, 1), (-1, -2)):
        for k in range(sides):
            faces.append(([P[i], rings[i][k], rings[i][(k + 1) % sides]], P[j], 1.0))
    return faces


def solid(f, bone, faces, colour, rust=0.0):
    for tri, inside, shade in faces:
        c = RUST if rust and f.rng.random() < rust else colour
        f.mesh(bone, [tri], [[linear(c) * shade] * 3], outward=inside)


def pickaxe(f):
    bone, rng = f.bone("Basalt arm.001"), f.rng
    eye = np.array([.287, 1.386, -.065])
    haft = unit([.82, .13, -.55])                   # up, out over the shoulder and back
    view = unit([0, 1, .2])                    # the head lies broadside to the high camera
    head = unit(np.cross(view, haft))                 # from the free point to the buried point
    if head[1] > 0:
        head = -head
    view = unit(view - haft * (view @ haft))

    # Haft: worn and a little crooked, with an end knob and a darker hand-worn band.
    along = lambda t, off=0.0: eye + haft * t + head * off
    solid(f, bone, loft([along(-.035), along(.09, .006), along(.19, -.004), along(.29, .002)], [.032, .030, .028, .029], 6, rng), WOOD)
    solid(f, bone, loft([along(.285), along(.35)], [.030, .030], 6, rng), "5C4A3C")
    solid(f, bone, loft([along(.345), along(.37, -.002), along(.40, -.004)], [.032, .040, .030], 6, rng), WOOD)

    # Head: one curved iron bar, both points bent toward the haft.
    ts = np.array([-.215, -.165, -.10, -.04, .04, .10, .165, .205])
    bend = .095 * (ts / .2) ** 2
    path = [eye + head * t + haft * b for t, b in zip(ts, bend)]
    solid(f, bone, loft(path, [.006, .022, .033, .042, .042, .033, .022, .006], 4, rng, turn=np.pi / 4, flat=.8, across=view), IRON, rust=.32)
    solid(f, bone, loft([eye - haft * .045, eye + haft * .050], [.050, .046], 4, rng, turn=np.pi / 4, across=view), "787B7F", rust=.25)

    # A few chips of rock heaved up where the low point went in, long ago.
    entry = eye + head * .175 + haft * .06
    for dx, dz, size in ((.035, .035, .050), (.045, -.035, .038), (-.035, .045, .033)):
        at = f.hit(bone, np.array([entry[0] + dx, 3, entry[2] + dz]), np.array([0, -1., 0]))
        base = at - [0, size * .2, 0]
        ring = [base + size * np.array([np.cos(a), 0, np.sin(a)]) * rng.uniform(.75, 1.1) for a in np.arange(5) * 2 * np.pi / 5]
        tip = base + np.array([rng.uniform(-.012, .012), size * .85, rng.uniform(-.012, .012)])
        solid(f, bone, [([ring[i], ring[(i + 1) % 5], tip], base - [0, size * .3, 0], rng.uniform(.85, 1.25)) for i in range(5)], ROCK)


def main():
    magma = Figure("MagmaBrute")
    pickaxe(magma)
    magma.save()


if __name__ == "__main__":
    main()
