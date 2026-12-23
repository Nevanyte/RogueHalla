"""What must hold for the library after the church and temple pieces go in."""
from pathlib import Path

import numpy as np

import library
import signs
from sculpt import color
from church import ACCOUNTS, CAMP, SIGN_TOP
from temple import RING
from walls import CUT

PLANS = Path(__file__).resolve().parents[3] / 'crates/rh-sim/src/mapgen/landmarks/signature'
KERB, HEAD, OVER = .12, 1.8, .1
# Above this the wall runs on over a doorway, so a door tile there has wall over it.
LINTEL = 4.
# The bare crown of the white tree opens over the floor, well above any head.
CROWN = 2.7


def floor(name, solid='#PG+'):
    """True where a fighter can stand, by [row][column]. Comments in the plan start with a semicolon."""
    rows = [r for r in (PLANS / name).read_text().splitlines() if r and r[0] != ';']
    return np.array([[c not in solid for c in r] for r in rows])


def over_floor(points, plan, over):
    """Points that lie over a walkable tile, further than over from everything solid."""
    n = len(plan)
    grid = np.pad(plan, 1, constant_values=True)
    out = np.ones(len(points), bool)
    for dx in (-over, 0, over):
        for dz in (-over, 0, over):
            i = np.clip(np.floor(points[:, 0] + dx + n / 2).astype(int) + 1, 0, n + 1)
            j = np.clip(np.floor(points[:, 2] + dz + n / 2).astype(int) + 1, 0, n + 1)
            out &= grid[j, i]
    return out


def shape(points, at, right, up, height):
    """Points of a sign back on its 4 by 6 grid."""
    d = points - np.asarray(at, float)
    return {(round(float(2 + p @ right * 6 / height), 1) + 0., round(float(3 + p @ up * 6 / height), 1) + 0.) for p in d}


def signs_match(pieces):
    """Reads the drawn signs back from the packed meshes and compares each with the temple's, turned half round."""
    def read(name, church, at, right, up, height):
        points, _, c, a, _ = pieces[name]
        # The middle line of a stroke is the brightest cut in the church and the crest, in the palest gold, in the temple.
        bright = np.where((a[:, 1] > .5) & (a[:, 1] < .77), a[:, 1], 0) if church else -np.abs(c - color('fff0b0')).sum(1)
        d = points - at
        near = (np.abs(d @ right) < height / 3 + .02) & (np.abs(d @ up) < height / 2 + .02) & (np.abs(d @ np.cross(right, up)) < .16)
        points, bright = points[near], bright[near]
        return shape(points[bright > bright.max() - .012], at, right, up, height)

    def ringed(church, centre, name):
        out = {}
        for i, sign in enumerate(signs.NAMES):
            a = np.pi - (i + .5) * np.pi / 12
            away = np.array([np.cos(a), 0, np.sin(a)])
            at = np.array([centre[0], .09, centre[1]]) + away * signs.RADIUS * (-1 if church else 1)
            out[sign] = read(name, church, at, np.array([away[2], 0, -away[0]]), -away, signs.RING_SIGN)
        return out
    given, owed = ringed(False, RING, 'Sanctum/NoonRing'), ringed(True, CAMP, 'Gallows/Dial')
    turned = {k: {(round(4 - x, 1) + 0., round(6 - y, 1) + 0.) for x, y in v} for k, v in given.items()}
    for k in signs.NAMES:
        want = {(float(x), float(y)) for s in signs.STROKES[k] for x, y in (s[:2], s[2:])}
        assert given[k] == want, ('temple sign', k, given[k])
        assert owed[k] == turned[k], ('church sign is not the temple sign turned', k, owed[k])
    x, y = np.eye(3)[:2]
    flat = np.array([1., 0, 0]), np.array([0, 0, -1.])
    single = [('Gallows/Accounts', (px, SIGN_TOP[kind], pz), *flat, 1.10, k) for (px, pz), (k, kind) in ACCOUNTS.items()]
    single += [('Gallows/Dial', (0, .09, CAMP[1]), *flat, 2., 'Due')]
    single += [('Gallows/DoorSigns', (0, .09, z), *flat, .68, 'Gate') for z in (2., -11.)]
    single += [('Gallows/SideRear', (0, 5.28, -10.42), x, y, .80, 'Gate'), ('Gallows/SideFront', (0, 5.28, 1.41), -x, y, .80, 'Gate')]
    for name, at, right, up, height, k in single:
        assert read(name, True, np.array(at), right, up, height) == turned[k], (name, k)
    return 12 + len(single)


def dial_open(pieces):
    """Nothing that stands in the room may come between the camera and the plate under the last sign, from any turn."""
    for n in ('Gallows/InteriorTree', 'Gallows/Accounts'):
        p = pieces[n][0]
        x, z = p[:, 0] - CAMP[0], p[:, 2] - CAMP[1]
        for turn in range(4):
            # A point of height h covers the floor .80228 h further from the camera, as in ReliefCover.cs.
            near = np.hypot(x, z - .80228 * p[:, 1])[p[:, 1] > KERB].min()
            assert near > 1.36, (n, 'covers the last sign at turn', turn, round(float(near), 2))
            x, z = -z, x


def run(before, after, names):
    old, new = library.read(before), library.read(after)
    for name, (a, b) in old.items():
        assert name in names or after[slice(*new[name])] == before[a:b], ('changed by accident', name)
    assert set(new) == set(old) | set(names)
    pieces = {n: library.decode(after[slice(*new[n])]) for n in names}

    # Shapes these scripts added, not the ones they kept from the shipped pieces.
    leaning = []
    for group, plan in (('Gallows', 'church.txt'), ('Sanctum', 'hall.txt')):
        kept = np.concatenate([library.decode(before[slice(*old[n])])[0] for n in old if n.startswith(group + '/')])
        kept = {tuple(p) for p in np.unique(np.round(kept, 2), axis=0)}
        for n in names:
            if not n.startswith(group + '/'):
                continue
            p = pieces[n][0]
            tall = p[(p[:, 1] > KERB) & (np.abs(p[:, 1] - CUT) > .01)]
            # The shipped inner wall faces lean .06 over the floor already, so what is fixed to them gets the canopy's margin.
            low = OVER if n.startswith(('Gallows/Side', 'Gallows/LastRecord')) else .001
            over = np.select([tall[:, 1] > LINTEL, tall[:, 1] > HEAD],
                             [over_floor(tall, floor(plan, '#PG+DR'), OVER), over_floor(tall, floor(plan), OVER)], over_floor(tall, floor(plan), low))
            if n == 'Gallows/InteriorTree':
                over &= tall[:, 1] < CROWN
            bad = [q for q in tall[over]
                   if not any((round(q[0] + i * .01, 2), round(q[1] + j * .01, 2), round(q[2] + k * .01, 2)) in kept
                              for i in (-1, 0, 1) for j in (-1, 0, 1) for k in (-1, 0, 1))]
            if bad:
                leaning.append((n, len(bad), [round(float(v), 3) for v in bad[0]], [round(float(v), 3) for v in bad[-1]]))
    assert not leaning, ('vertices over the floor', leaning)
    dial_open(pieces)
    count = signs_match(pieces)
    size = lambda raw, at, group: sum(len(library.decode(raw[slice(*r)])[4]) for n, r in at.items() if n.startswith(group))
    print(f"{len(old) - len(set(names) & set(old))} pieces unchanged, {len(names)} new or changed, {count} church signs turned from the temple's")
    for group in ('Gallows/', 'Sanctum/'):
        print(group[:-1], 'triangles', size(before, old, group), '->', size(after, new, group))
