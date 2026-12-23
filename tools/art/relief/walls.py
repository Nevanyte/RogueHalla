"""Cuts walls at knee height. What stands above goes into one piece for each side, so that the game can lift the
side between the camera and the floor together with the roof. The outside of the building keeps every triangle's paint."""
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

import signs
from sculpt import *
from church import indoors, iron, shallow, slate, stone, violet

CUT = .42
SIDES = 'Front', 'Rear', 'East', 'West'


def clip(rows, tri, keep_above):
    """Triangles on one side of y = CUT, with all vertex data carried to the new edge."""
    t = rows[tri]
    s = (t[:, :, 1] - CUT) * (1 if keep_above else -1)
    out = [t[(s >= 0).all(1)]]
    for k, a in zip(s[(s > 0).any(1) & (s < 0).any(1)], t[(s > 0).any(1) & (s < 0).any(1)]):
        ring = []
        for i in range(3):
            j = (i + 1) % 3
            if k[i] >= 0:
                ring.append(a[i])
            if k[i] * k[j] < 0:
                ring.append(a[i] + (a[j] - a[i]) * k[i] / (k[i] - k[j]))
        out.append(np.array([[ring[0], ring[i], ring[i + 1]] for i in range(1, len(ring) - 1)]).reshape(-1, 3, rows.shape[1]))
    return np.concatenate(out).reshape(-1, rows.shape[1])


def shells(points, tri):
    """Which connected shell each triangle belongs to."""
    _, at = np.unique(np.round(points, 3), axis=0, return_inverse=True)
    t = at.reshape(-1)[tri]
    links = coo_matrix((np.ones(2 * len(t)), (np.r_[t[:, 0], t[:, 1]], np.r_[t[:, 1], t[:, 2]])), (at.max() + 1,) * 2)
    return connected_components(links, directed=False)[1][t[:, 0]]


def lids(rows, tri):
    """Level tops for the solid shells the cut opened: dark core, pale rim, like a course laid bare."""
    solid = np.abs(rows[tri][:, :, 10]).max(1) == 0
    tri = tri[solid]
    label = shells(rows[:, :3], tri)
    for shell in np.unique(label):
        p = rows[tri[label == shell]][:, :, :3]
        if p[:, :, 1].min() > CUT - .1 or p[:, :, 1].max() < CUT + .1:
            continue
        ends = []
        for a in p:
            s = a[:, 1] - CUT
            cut = [a[i] + (a[(i + 1) % 3] - a[i]) * s[i] / (s[i] - s[(i + 1) % 3]) for i in range(3) if s[i] * s[(i + 1) % 3] < 0]
            if len(cut) == 2:
                ends += cut
        if not ends:
            continue
        q, at = np.unique(np.round(np.array(ends)[:, [0, 2]], 3), axis=0, return_inverse=True)
        at = at.reshape(-1, 2)
        # A door frame is one shell with two feet. A box round each foot is close enough: every section is one.
        foot = connected_components(coo_matrix((np.ones(len(at)), (at[:, 0], at[:, 1])), (len(q),) * 2), directed=False)[1]
        for f in np.unique(foot):
            (x0, z0), (x1, z1) = q[foot == f].min(0), q[foot == f].max(0)
            if min(x1 - x0, z1 - z0) > .12:
                yield x0, z0, x1, z1


def split(piece, group, sides):
    """The lower band of a shipped piece with lids on it, and its upper parts by side: {suffix: corner rows}.
    sides maps the middle of each upper triangle to a side number, or to 4 to leave it standing."""
    rows, tri = np.column_stack(piece[:4]), piece[4]
    low, high = clip(rows, tri, False), clip(rows, tri, True).reshape(-1, 3, rows.shape[1])
    which = sides(high[:, :, :3].mean(1))
    out = {s: [high[which == i].reshape(-1, rows.shape[1])] for i, s in enumerate(SIDES)}
    return [low, high[which == 4].reshape(-1, rows.shape[1])], out, list(lids(rows, tri))


def cover(boxes, rim, core):
    for x0, z0, x1, z1 in boxes:
        k = min(.10, (x1 - x0) * .25, (z1 - z0) * .25)
        flat([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], CUT, rim)
        flat([(x0 + k, z0 + k), (x1 - k, z0 + k), (x1 - k, z1 - k), (x0 + k, z1 - k)], CUT + .006, core)


def welded(parts):
    v, index = np.unique(np.round(np.concatenate(parts), 5), axis=0, return_inverse=True)
    return v, index.reshape(-1, 3)


def niche(x, y):
    """A small pointed recess with one low violet flame."""
    with local((x, y, 0)):
        arch_panel((0, 0, .02), .26, .50, .40, '0c0b11 17151f', .5, 6)
        arch((0, .50, .06), .26, .40, .08, .12, stone, .5, 6)
        for s in (-1, 1):
            block((s * .30, .25, .06), (.08, .50, .12), stone)
        block((0, -.03, .07), (.74, .08, .14), stone)
        post((0, .01, .08), .055, .22, '6f6a78 b9b2ba', 5)
        lozenge((0, .36, .12), .17, .36, violet, fx=signs.glow(.60))


def arcade(length, skip=()):
    """Blind pointed arches along the inside of a wall, dark between pale ribs, a niche in every second one."""
    n = int(round(length / 1.75))
    w = length / n
    inside = lambda x, m: any(a - m < x < b + m for a, b in skip)
    for i in range(n):
        x = (i + .5) * w - length / 2
        if inside(x, .5):
            continue
        with local((x, 0, 0)):
            arch_panel((0, CUT, .014), w * .42, 3.4, 1.30, '565b7e 7d83a6', .55, 8)
            arch((0, CUT + 3.4, .06), w * .42, 1.30, .12, .12, stone, .55, 8)
            if i % 2:
                niche(0, 1.75)
    for i in range(n + 1):
        x = min(length / 2 - .1, max(.1 - length / 2, i * w - length / 2))
        if inside(x, .15):
            continue
        with local((x, 0, .06)):
            block((0, (CUT + 5.75) / 2, 0), (.19, 5.75 - CUT, .12), stone)
            block((0, 3.85, .01), (.32, .16, .14), '6b748c b9c0cc')
    block((0, 5.88, .06), (length - .04, .22, .13), '4b556e b9c0cc')


def springers(side):
    """Where the vault came down on the wall piers. Two ribs still climb to the wall head, the third broke off."""
    for z in (-7., -2.):
        foot = vec(side * 10.22, 3.0, z)
        for s in (-1, 1):
            pipe([foot + Z * s * .15, vec(side * 10.24, 4.3, z + s * .50), vec(side * 10.28, 5.2, z + s * .98), vec(side * 10.32, 5.78, z + s * 1.36)],
                 [.15, .13, .12, .11], stone.split(), 6, 2)
        pipe([foot, vec(side * 10.14, 4.1, z), vec(side * 9.86, 4.75, z), vec(side * 9.62, 5.02, z + .04)], [.17, .15, .14, .10], stone.split(), 6, 2)
        block((side * 10.24, 3.02, z), (.44, .32, .70), '4b556e b9c0cc', .1, .08)


def church(vestry, widow):
    """vestry and widow: the shipped Gallows/Vestry and Gallows/WidowsWalk."""
    # The door jambs reach into the room, so everything near z 1 between the side walls belongs to the front.
    front = lambda m: (m[:, 2] > 1.3) | ((m[:, 2] > .7) & (np.abs(m[:, 0]) < 9.4))
    side = lambda m: np.select([front(m), m[:, 2] < -10.3, m[:, 0] > 0], [0, 1, 2], 3)
    low, high, boxes = split(vestry, 'Gallows', side)
    reset(711)
    part('Gallows/Vestry')
    cover(boxes, '7d7a88', '211f29')
    part('Gallows/SideFront', indoors)
    with local((0, 0, 1.424), basis=rot(0, pi, 0) @ np.diag([1, 1, .16])):
        arcade(20.8, ((-1.95, 1.95),))
    part('Gallows/SideEast', indoors)
    with local((10.44, 0, -4.5), basis=rot(0, -pi / 2, 0) @ np.diag([1, 1, .27])):
        arcade(11.8)
    springers(1)
    part('Gallows/SideWest', indoors)
    with local((-10.44, 0, -4.5), basis=rot(0, pi / 2, 0) @ np.diag([1, 1, .27])):
        arcade(11.8)
    springers(-1)
    for name, z, face in (('Front', 1.45, -1), ('Rear', -10.46, 1)):
        part('Gallows/Side' + name)
        with shallow(z, face):
            block((0, 5.28, .05), (1.06, 1.04, .08), iron, .10)
        signs.cut(signs.lines('Gate', True, (0, 5.28, z + face * .040), (face, 0, 0), Y, .80), (0, 0, face), .085, .002, .76, .07, slate)
    extra = {n: v[t.reshape(-1)] for n, (v, t) in finish().items()}
    done = {'Gallows/Vestry': welded(low + [extra['Gallows/Vestry']])}
    for s in SIDES:
        done['Gallows/Side' + s] = welded(high[s] + [extra['Gallows/Side' + s]])
    # Two crowns outside grew through the walls into the room. The roof used to hide that.
    p, t = np.column_stack(widow[:4]), widow[4]
    label = shells(p[:, :3], t)
    keep = np.ones(len(t), bool)
    for shell in np.unique(label):
        m = p[t[label == shell]][:, :, :3].reshape(-1, 3)
        inside = (np.abs(m[:, 0]) < 10.6) & (m[:, 2] > -10.6) & (m[:, 2] < 1.6)
        keep[label == shell] = not inside.any()
    done['Gallows/WidowsWalk'] = welded([p[t[keep].reshape(-1)]])
    return done
