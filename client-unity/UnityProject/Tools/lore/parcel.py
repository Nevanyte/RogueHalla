#!/usr/bin/env python3
"""The parcel people carry about: the one that lies on the ground and the one in a hero's arms, from the same shape.

parcel.py            write both: the record QuestParcel in Fieldwork/Fieldbook.bytes and Sculpture/Details/CarryParcel.bytes
Every other record of the field book stays byte for byte as it is, so after a merge simply take the other side's file and run this again."""
import struct
import subprocess
import sys
from things import *
from kit import facets
import look
import sculpt_bank as sb

BOOK, CARRY = sb.UNITY / "Assets/Resources/Fieldwork/Fieldbook.bytes", sb.SCULPT / "Details/CarryParcel.bytes"
AIM = euler(-look.GAME, 0, 0) @ euler(0, 164, 0)      # how FieldObjects.Item lays a quest item down
BROWN, BROWN_LOW, BROWN_HIGH, CORD, CARD, CARD_LOW = "653F20", "180D07", "B98F58", "E2D2A4", "E2D2A6", "8F7747"
SIZE = V3(.350, .200, .262)
CORDS = (-.082, .070)
BASE = "100993e415ac7c24b0bcb293f658e2383b3de7c2"
FACING = V3(-1, 1, -1)                                # the front of the shape in the space of the carried one


def body(P):
    """From a unit box to a full, handled parcel: soft sides, and the paper pulled in where the string sits."""
    x, y, z = P.T
    full = 1 + .050 * np.cos(np.pi * y) * np.cos(np.pi * z * .8)
    top = 1 + .060 * np.cos(np.pi * x * .9) * np.cos(np.pi * z * .8)
    V = P * SIZE * np.stack([full, top, full], 1)
    bite = sum(np.exp(-((V[:, 0] - c) / .017) ** 2) for c in CORDS)
    V[:, 1:] *= (1 - .055 * bite)[:, None]
    V += .0045 * np.stack([waves(P, 11 + k, 5) for k in range(3)], -1)
    return V


def on(x, z=None, y=None, lift=.0):
    """A place on the top (x, z) or on the front (x, y) of the parcel."""
    x = np.asarray(x, float)
    q = np.stack([x / SIZE[0], np.full_like(x, .5) if y is None else np.asarray(y, float) / SIZE[1], np.full_like(x, .5) if z is None else np.asarray(z, float) / SIZE[2]], -1)
    return body(q.reshape(-1, 3)).reshape(q.shape) + np.asarray(lift, float)[..., None] * (V3(0, 1, 0) if y is None else V3(0, 0, 1))


def shapes(card=True):
    """[(shape, crease)], the middle at the origin, the front towards +z. card: with the label that is tucked under the string."""
    raw = finer(box((1, 1, 1), BROWN, bevel=.10), .13)
    P = raw.V
    V = body(P)
    wet = smooth(-.12, -.50, P[:, 1] + .10 * waves(P, 5, 7))
    C = mix(BROWN, BROWN_HIGH, smooth(.36, .5, P[:, 1] + .03 * waves(P, 7, 9)) * (.86 + .14 * waves(P, 9, 6)))      # paper faded where the light falls
    C = mix(C, BROWN_LOW, np.clip(.30 * np.clip(waves(P, 3, 8), 0, 1) + .85 * wet, 0, .92))
    out = [(Shape(V, raw.T, C), 60)]
    # paper: the long overlap on top, folded corners in front and at the ends
    def line(P, N, w, seed, dry=.35, colour=BROWN_LOW):
        out.append((stroke(P, np.broadcast_to(np.asarray(N, float), P.shape).copy(), w, colour, seed, dry), 80))
    t = np.linspace(0, 1, 9)
    line(on(-.150 + .300 * t, z=-.052 + .012 * np.sin(4 * t), lift=.002), (0, 1, 0), .011, 3, .5, mix(BROWN, BROWN_LOW, .6))
    line(on(-.160 + .075 * t, y=.085 - .080 * t, lift=.002), (0, 0, 1), .012, 4)
    line(on(.160 - .080 * t, y=.080 - .070 * t, lift=.002), (0, 0, 1), .012, 6)
    # two strings round the short side, no crossing
    a = np.linspace(0, 2 * np.pi, 33)[:-1]
    sq = lambda v: np.sign(v) * np.abs(v) ** .30
    for k, c in enumerate(CORDS):
        q = np.stack([np.full_like(a, c / SIZE[0]), .5 * sq(np.sin(a)), .5 * sq(np.cos(a))], -1)
        R = body(q)
        R += unit(R * [0, 1, 1]) * .0035 + V3(1, 0, 0) * (.004 * np.sin(2 * a + k))[:, None]
        out.append((tube(R, .0078, mix(CORD, "6E5836", .55 * np.clip(-np.sin(a), 0, 1)), 6, closed=True), 85))
    # the knot, with two short ends that lie flat
    k = on(np.array([CORDS[0]]), z=np.array([.035]), lift=.007)[0]
    out.append((stone(k, (.017, .011, .014), CORD, "7A6340", seed=2, rows=6, sides=9), 85))
    for dx, dz in ((-.042, .034), (.030, .046)):
        t = np.linspace(0, 1, 5)
        e = on(k[0] + dx * t, z=.035 + dz * t, lift=.006)
        out.append((tube(e, [.0066, .0064, .006, .0056, .003], CORD, 6), 85))
    if not card:
        return out
    # a card under the second string, written on once
    u, v = np.meshgrid(np.linspace(0, 1, 6), np.linspace(0, 1, 9), indexing="ij")
    cut = np.interp(v, [0, .16, 1], [.55, 1, 1])
    x, z = (v - .5) * .164, (u - .5) * .104 * cut
    r = np.radians(-13)
    x, z = np.cos(r) * x - np.sin(r) * z + .058, np.sin(r) * x + np.cos(r) * z + .012
    G = on(x, z=z, lift=.009 + .004 * np.abs(2 * v - 1) ** 2)
    card = Sheet(G, mix(CARD, CARD_LOW, np.clip(.55 * smooth(.6, 1, np.abs(2 * u - 1)) + .45 * smooth(.25, 0, v) + .40 * waves(G.reshape(-1, 3), 4, 30).reshape(u.shape), 0, .8)), .005)
    out.append((card.shape, 50))
    if card.N[..., 1].mean() < 0:
        card.N = -card.N
    out.append((card.ink([(.30, .54), (.37, .74), (.28, .95)], .024, BLACK, 5, .3), 80))
    out.append((card.ink([(.70, .58), (.62, .76), (.72, .92)], .024, RED, 8, .3), 80))
    return out


def lying():
    """The record for the field book: light and shade are laid into the colours, as for all quest objects."""
    t = Thing()
    for s, crease in shapes():
        t.add(s.move(None, (0, SIZE[1] / 2 + .016, 0)), crease=crease)
    f = t.form()
    turn = np.diag([-1., 1, -1])                       # in this file the front looks along +z
    f.P, f.N, f.shell = f.P @ turn, f.N @ turn, f.shell @ turn
    return light.tidy(light.paint(f, h=.03, R=AIM, gain=1.12, edge=.55))


def splice(data, key, form):
    """The field book with one record replaced."""
    o, count = 8, struct.unpack_from("<i", data, 4)[0]
    for _ in range(count):
        at = o
        name = data[o + 1:o + 1 + data[o]].decode(); o += 1 + data[o]
        v, i = struct.unpack_from("<Hi", data, o); o += 6 + 36
        o += 2 + 4 * struct.unpack_from("<H", data, o)[0]
        o += 1 + (16 if data[o] else 13) * v + 2 * i
        if name == key:
            return data[:at] + fieldform.write({key: form})[8:] + data[o:]
    raise KeyError(key)


def carried():
    """The one in the arms, shaded by the game like the hero who holds it. Same middle, same width as before, so it stays between the palms."""
    bank = sb.parse(sb.base_bytes(BASE, CARRY))
    p = bank.body()
    lo, hi = p.pos.min(0), p.pos.max(0)
    for k in ("pos", "nrm", "bone", "col", "glow", "tri"):
        setattr(p, k, getattr(p, k)[:0])
    size = (hi - lo)[0] / SIZE[0] * .95
    for s, crease in shapes():
        at, nrm, tri = facets(s, crease)
        i = bank.add(s.V[at] * FACING * size + (lo + hi) / 2, nrm * FACING, tri, 0, "FFFFFF")
        p.set_linear(i, s.C[at])
    return bank


if __name__ == "__main__":
    BOOK.write_bytes(splice(BOOK.read_bytes(), "QuestParcel", lying()))
    carried().save(CARRY)
