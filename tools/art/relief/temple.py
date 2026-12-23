"""What the temple shows of the same story (docs/LORE.md, section 6). Origin: middle of the 37 x 37 plan, z toward the
door. The healing light covers x -1.5..1.5, z -15.5..-12.5 and the steps of the shrine end at z -9.1."""
import numpy as np

import signs
from sculpt import *

RING = 0., -8.42
marble = '9b948f cfc6ba efe6d6 fbf5e8'
slate = '121118'


def noon_ring():
    """The other half of the clock, raised in gold on white marble, open toward the shrine."""
    part('Sanctum/NoonRing')
    y, outer, inner = .080, 3.04, 2.34
    band(RING, (outer + inner) / 2, outer - inner + .10, y - .004, '7a6648', (-.012, pi + .012), 48)
    for i in range(12):
        a, b = i * pi / 12 + .010, (i + 1) * pi / 12 - .010
        band(RING, (outer + inner) / 2, outer - inner, y, [tone(ramp(marble, .78), .03), tone(ramp(marble, .95), .03)], (a, b), 4)
    for r, w in ((outer, .05), (inner, .04)):
        band(RING, r, w, y + .006, ['b98636', 'f3cf74'], (0, pi), 48)
    for i in range(13):
        way = np.array([cos(i * pi / 12), 0, sin(i * pi / 12)])
        c = np.array([RING[0], 0, RING[1]])
        signs.raise_gold([(c + way * (outer - .02), c + way * (outer - .10))], Y, .05, y + .004, .024)
    for name, strokes in signs.ring(False, RING):
        signs.raise_gold(strokes, Y, .070, y + .004)
    # Noon itself, at the end of the shadow.
    n = 24
    c = 0, RING[1] + 1.55
    flat([(c[0] + .86 * cos(j * tau / n), c[1] + .86 * sin(j * tau / n)) for j in range(n)], y - .004, '7a6648')
    flat([(c[0] + .82 * cos(j * tau / n), c[1] + .82 * sin(j * tau / n)) for j in range(n)], y, [tone(ramp(marble, .9), .03) for _ in range(n)])
    signs.raise_gold(signs.lines('Noon', False, (c[0], 0, c[1]), height=1.24, **signs.FLOOR), Y, .105, y + .004)


def short_shadow():
    """At noon: the church's black strip, one tile of it, no light in it."""
    part('Sanctum/ShortShadow')
    a, b, y = RING[1] - .36, RING[1] + .64, .084
    flat([(-.55, a), (.55, a), (.55, b), (-.55, b)], y - .003, '4a4038')
    flat([(-.5, a + .03), (.5, a + .03), (.5, b - .02), (-.5, b - .02)], y, [slate, '1c1a23', '16141c', '1f1d27'])


def last_shadow():
    """A man's shadow with no man: one slab of black slate across the healing light, inside its rim."""
    part('Sanctum/LastShadow')
    half = [(0, -1.30), (.13, -1.27), (.20, -1.14), (.19, -1.00), (.11, -.88), (.12, -.80), (.30, -.73), (.44, -.62), (.50, -.42),
            (.49, .02), (.44, .30), (.36, .34), (.33, .10), (.31, .42), (.29, .84), (.25, 1.24), (.10, 1.30), (0, 1.29)]
    ring = half + [(-x, z) for x, z in half[-2:0:-1]]
    y, cz = .118, -14.
    n = len(ring)

    def fill(scale, y, ink, grow=0):
        # Skinned between the left and the right outline, so the hollow at the neck stays open.
        pts = [(s * (x * scale + grow), y, cz + z * (1 + grow / 1.3)) for x, z in half for s in (-1, 1)]
        faces = []
        for i in range(len(half) - 1):
            a, b, c, d = 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 3
            faces += [(a, c, b), (b, c, d)]
        mesh(pts, faces, [ink(x, z) for x, z in half for _ in (0, 1)])
    fill(1, y - .0022, lambda x, z: color('5a4a34'), .035)
    fill(1, y, lambda x, z: mix('0d0c12', '1d1b25', .5 + .5 * sin(z * 5)))


def door_sign():
    """Gate, over the shrine door and on its lintel, where it can be read once the dome has lifted."""
    part('Sanctum/DoorSign')
    signs.raise_gold(signs.lines('Gate', False, (0, 6.142, -11.24), height=.54, **signs.FLOOR), Y, .085, .002, .05)


def light(piece):
    """The healing light, with its three thin rings let down so that the slab can lie over the inner two."""
    p, n, c, a, t = piece
    p = p.copy()
    p[p[:, 1] > .13, 1] = .1140
    return np.column_stack((p, n, c, a)), t


def nave(piece):
    """The aisle floor without the two small seals that lay where the ring is now."""
    p, n, c, a, t = piece
    m = p[t]
    seal = (np.abs(m[:, :, 0]).max(1) < 2.7) & (np.abs(m[:, :, 0]).min(1) > 1.3) & (m[:, :, 2].min(1) > -8.7) & \
        (m[:, :, 2].max(1) < -7.3) & (m[:, :, 1].min(1) > .11)
    keep = t[~seal]
    used, index = np.unique(keep, return_inverse=True)
    return np.column_stack((p, n, c, a))[used], index.reshape(-1, 3)


MARKS = {(5, 17): 'Sill', (-5, 17): 'Cup', (5, 10): 'Hand', (-5, 10): 'Name', (5, 3): 'Step', (-5, 3): 'Noon', (5, -4): 'Turn', (-5, -4): 'Scale'}


def pier_mark(x, z, name):
    """A small marble tablet low on each face of the shaft, the same sign on all four."""
    with local((x, 0, z)):
        for k in range(4):
            with local((0, 1.62, 0), y=k * pi / 2):
                block((0, .36, 1.15), (.86, 1.16, .16), 'c4b9aa fffaf0', .12, .03)
        for k in range(4):
            way = np.array([sin(k * pi / 2), 0, cos(k * pi / 2)])
            right = np.array([cos(k * pi / 2), 0, -sin(k * pi / 2)])
            signs.raise_gold(signs.lines(name, False, way * 1.23 + np.array([0, 1.98, 0]), right, Y, .80), way, .10, .003, .035)


def make(old):
    """old(name): the shipped piece of that name."""
    reset(1212)
    noon_ring()
    short_shadow()
    last_shadow()
    door_sign()
    for (x, z), name in MARKS.items():
        part(f'Sanctum/Pier_{x}_{z}')
        pier_mark(x, z, name)
    out = finish()
    for name in out:
        if name.startswith('Sanctum/Pier_'):
            p, n, c, a, t = old(name)
            v, extra = out[name]
            out[name] = np.concatenate((np.column_stack((p, n, c, a)), v)), np.concatenate((t, extra + len(p)))
    out['Sanctum/Light'] = light(old('Sanctum/Light'))
    out['Sanctum/Nave'] = nave(old('Sanctum/Nave'))
    return out
