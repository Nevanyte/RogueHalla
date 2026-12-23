"""The inside of the Sentenced church (docs/LORE.md, section 6). Origin: middle of the 29 x 29 plan, z toward the front
door. The floor between the walls is x -10.5..10.5, z -10.5..1.5 and the camp stands at (0, -7)."""
import numpy as np

import signs
from sculpt import *

CAMP = 0., -7.
TREE = 5.5, -7.
# Hour and shape of each account. The first three greet you by the door, the last four stand against the walls. The empty
# one, across from the tree, was Osric's.
ACCOUNTS = {(5.5, -2.): ('Sill', 'gabled'), (-5.5, -2.): ('Cup', 'stacked'), (-5.5, -7.): ('Name', 'empty'),
            (9.5, -2.): ('Witness', 'stacked'), (-9.5, -2.): ('Link', 'spired'), (-9.5, -7.): ('Gate', 'gabled'),
            (9.5, -7.): ('Due', 'spired')}
SIGN_TOP = {'gabled': 3.13, 'spired': 3.13, 'stacked': 3.40, 'empty': 2.79}
EMBER = np.array([5.54, 1.40, -6.64])

paving = 'b3a389 d1bfa2 e6d5b8 f6e9cf'
grout = '2b2830'
slate = '15131d'
stone = '2d3246 515b76 8690a8 cdd3dc'
iron = '14141b 262731 474a57'
cover = '22222d 31313e 454554'
page = '6f675f a79c8c d2c6b2'
bark = '332c4e 857fa0 ded9e2 fffcf6'
violet = '9676ff'


def indoors(p, n):
    """The sun never reaches this room, so its shapes carry their own light: tops full, long sides, then short ones."""
    top, side = np.clip(n[:, 1], 0, 1), np.abs(n[:, 2])
    under = np.clip(-n[:, 1], 0, 1)
    light = .60 + .40 * top + .12 * side * (1 - top) - .18 * under
    foot = np.clip(p[:, 1] / 1.5, 0, 1)
    return light * (1 - (1 - top) * .34 * (1 - foot) ** 2)


# --- floor -----------------------------------------------------------------------------------------------------------

def ember_pool(ink, p):
    """The ember's light on a flag, painted, so that it is there without lamps too."""
    d = sqrt((p[0] - TREE[0]) ** 2 + (p[2] - TREE[1]) ** 2)
    k = .85 * smooth((4.6 - d) / 3.6)
    return color(ink) * (1 - k) + np.minimum(1, color(ink) * vec(1.30, 1.00, .56) + vec(.10, .02, 0)) * k


def paving_stone(x0, x1, z0, z1, worn):
    """One flag: a rubbed top, a chipped edge that catches the light, corners that never quite meet."""
    g = .035
    lift = u(.040, .068)
    lean = u(-.010, .010), u(-.010, .010)
    corners = []
    for x, z, sx, sz in ((x0, z0, 1, 1), (x1, z0, -1, 1), (x1, z1, -1, -1), (x0, z1, 1, -1)):
        k = u(.03, .10) if R.random() < .8 else u(.14, .26)
        corners += [(x + sx * g, z + sz * (g + k)), (x + sx * (g + k), z + sz * g)] if sx * sz > 0 else \
            [(x + sx * (g + k), z + sz * g), (x + sx * g, z + sz * (g + k))]
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
    level = u(-.16, .16) + worn
    ink = tone(ramp(paving, .42 + level), .03)
    outer, inner = [], []
    for x, z in corners:
        y = lift + lean[0] * (x - mx) + lean[1] * (z - mz)
        outer.append((x, y - .024, z))
        inner.append((mx + (x - mx) * .93, y, mz + (z - mz) * .92))
    warm = R.random() < .3
    face = [ember_pool(mix(ink * u(.94, 1.04), 'b39a86' if warm else 'a3a4a2', .16), q) for q in inner[::-1]]
    rows = [outer[::-1], inner[::-1]]
    sections(rows, np.array([[color(ink) * .58] * 8, face]), cap='top')
    if R.random() < .10:
        a, b = (x0 + u(.2, .8) * (x1 - x0), z0 + g * 2), (x0 + u(.2, .8) * (x1 - x0), z1 - g * 2)
        m = (a[0] + b[0]) / 2 + u(-.16, .16), mz + u(-.2, .2)
        for p, q in ((a, m), (m, b)):
            w = u(.012, .024)
            flat([(p[0] - w, p[1]), (p[0] + w, p[1]), (q[0] + w, q[1]), (q[0] - w, q[1])], lift + .010, '332f36')


def courses(wide, deep):
    """A random fit of large and small flags on a coarse grid, so that no direction reads as rows of brick."""
    free = np.ones((deep, wide), bool)
    sizes = [(3, 2), (2, 3), (3, 3), (2, 2), (2, 2), (4, 2), (2, 4), (1, 2), (2, 1), (1, 1)]
    for j in range(deep):
        for i in range(wide):
            if not free[j, i]:
                continue
            first = R.randrange(5)
            for w, d in sizes[first:7] + sizes[7:]:
                if i + w <= wide and j + d <= deep and free[j:j + d, i:i + w].all() and wide - i - w != 1:
                    break
            free[j:j + d, i:i + w] = False
            yield i, j, w, d


def nave():
    """Uneven flags, rubbed pale where the accused walk, dark along the walls."""
    part('Gallows/Nave')
    flat([(-10.5, -10.5), (10.5, -10.5), (10.5, 1.5), (-10.5, 1.5)], .018, grout)
    g = .75
    for i, j, w, d in courses(28, 16):
        x0, x1, z0, z1 = -10.5 + i * g, -10.5 + (i + w) * g, -10.5 + j * g, -10.5 + (j + d) * g
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        path = .26 * smooth((3.0 - abs(mx)) / 1.6) * smooth((mz + 7.5) / 3)
        dirt = .22 * smooth((abs(mx) - 7.2) / 3) + .16 * smooth((-9.2 - mz) / 1.2) + .1 * smooth(mz - .2)
        paving_stone(x0, x1, z0, z1, path - dirt)


def dial():
    """The Dusk half of the clock: twelve plates of black slate with one hour cut in each, the Due under the camp."""
    part('Gallows/Dial')
    cx, cz = CAMP
    y = .084
    outer, inner = 3.16, 2.24
    # The half that is there, and the thin empty outline of the half that is not.
    band(CAMP, (outer + .09 + inner) / 2, outer - inner + .22, y - .006, '0c0b12', (-pi - .012, .012), 48)
    for r, w in ((outer + .02, .10), (inner, .055)):
        band(CAMP, r, w, y - .004, ['3a3742', '4d4954'], (.10, pi - .10), 40)
    for i in range(12):
        a, b = -pi + i * pi / 12 + .013, -pi + (i + 1) * pi / 12 - .013
        k = .5 + .5 * sin(i * 2.7)
        band(CAMP, (outer + inner) / 2, outer - inner, y, [mix('1b1925', '262433', k), mix('2b2938', '35323f', k)], (a, b), 4)
    # Hour cuts run inward from the rim, never to the centre.
    for i in range(13):
        a = -pi + i * pi / 12
        way = np.array([cos(a), 0, sin(a)])
        c = np.array([cx, 0, cz])
        long = i in (0, 6, 12)
        signs.cut([(c + way * (outer + .07), c + way * (outer - (.02 if long else -.02)))], Y, .055, y + .004, .55, .03, slate)
    # The bed of the last sign, level with the horizon of the dial.
    flat([(cx + r * cos(t), cz + r * sin(t)) for r, t in ((1.36, j * tau / 24) for j in range(24))], y - .004, '0f0e16')
    flat([(cx + r * cos(t), cz + r * sin(t)) for r, t in ((1.26, j * tau / 24) for j in range(24))], y - .001,
         [mix('201e2b', '2a2836', .5 + .5 * sin(j)) for j in range(24)])
    for s in (-1, 1):
        flat([(s * 1.36, cz - .045), (s * (outer + .12), cz - .045), (s * (outer + .12), cz + .045), (s * 1.36, cz + .045)],
             y + .001, '0c0b12')
    for name, strokes in signs.ring(True, CAMP):
        signs.cut(strokes, Y, .078, y + .006, .80, .06, '221f2d')
    signs.cut(signs.lines('Due', True, (cx, 0, cz), height=2., **signs.FLOOR), Y, .125, y + .008, 1., .12, '1c1a26')


def long_shadow():
    """What you owe at each hour: a black strip from the last sign to the front door, twelve cuts along it."""
    part('Gallows/LongShadow')
    y = .080
    a, b = CAMP[1] + 1.04, 1.5
    n = 12
    for i in range(n):
        p, q = a + (b - a) * i / n, a + (b - a) * (i + 1) / n
        ink = [mix('0b0a10', '15131c', u(0, 1)) for _ in range(4)]
        flat([(-.5, p + .008), (.5, p + .008), (.5, q - .008), (-.5, q - .008)], y, ink)
    flat([(-.56, a - .03), (.56, a - .03), (.56, b), (-.56, b)], y - .004, '08070c')
    for s in (-1, 1):
        signs.cut([(vec(s * .46, 0, a + .10), vec(s * .46, 0, b - .03))], Y, .05, y + .004, .38, .05, slate)
    for i in range(n):
        z = a + (b - a) * (i + .5) / n
        s = 1 if i % 2 else -1
        w = .40 if i % 3 == 2 else .24
        signs.cut([(vec(s * .42, 0, z), vec(s * (.42 - w), 0, z))], Y, .05, y + .006, .50, .03, slate)


def door_signs():
    """Gate again in each sill. The signs over the doors are on the walls (walls.py), and one of those always has its back
    to the eye."""
    part('Gallows/DoorSigns')
    for z, face in ((1.5, -1), (-10.5, 1)):
        flat([(-1.46, z - face * .02), (1.46, z - face * .02), (1.46, z - face * .98), (-1.46, z - face * .98)], .072, '0c0b12')
        flat([(-1.38, z - face * .08), (1.38, z - face * .08), (1.38, z - face * .92), (-1.38, z - face * .92)], .076,
             ['2a2834', '23212d', '2e2b38', '25232f'])
        signs.cut(signs.lines('Gate', True, (0, 0, z - face * .5), height=.68, **signs.FLOOR), Y, .072, .086, .85, .06, '23212d')


# --- the closed accounts ---------------------------------------------------------------------------------------------

def spine(x, z, w, h, turn, ink):
    """The back of a tall ledger, facing out: three broad planes and two raised cords."""
    with local((x, .54, z), y=turn):
        q = w / 2
        rows = [[(-q, y, 0), (-q, y, .08), (-q * .46, y, .17), (q * .46, y, .17), (q, y, .08), (q, y, 0)] for y in (0, h)]
        sections(rows, [ramp(ink, .15), ramp(ink, 1)], cap='top')
        for k in (.24, .74):
            block((0, h * k, .14), (w * .90, .11, .12), mix(ramp(ink, 1), 'a4a4aa', .34))


def chain(points, size=.24):
    """Heavy iron links, by turns flat and on edge."""
    p = curve(points, 4)
    step = np.linalg.norm(np.diff(p, axis=0), axis=1)
    at = np.concatenate(([0], np.cumsum(step)))
    for i in range(int(at[-1] / size)):
        d = (i + .5) * size
        k = min(len(p) - 2, int(np.searchsorted(at, d) - 1))
        with local(p[k] + (p[k + 1] - p[k]) * (d - at[k]) / max(1e-6, step[k]), basis=upright(p[k + 1] - p[k])):
            block(O, (.15, size * 1.1, .05) if i % 2 else (.05, size * 1.1, .15), '14151c 5a5d6b' if i % 2 else '2a2c36 868a98')


def gable(w, h, d):
    """A pointed canopy in a few planes: a steep gable over a dark arch, two heavy slopes and a finial."""
    q = w / 2
    front = [(-q, 0), (-q * .72, 0)] + [(x, y) for x, y in contour(q * .72, h * .66, 6, .6)][1:-1] + [(q * .72, 0), (q, 0), (0, h)]
    n = len(front)
    mesh([(x, y, d / 2) for x, y in front], [(n - 1, j, j + 1) for j in range(n - 2)], [ramp(stone, .30 + .5 * y / h) for _, y in front])
    for s in (-1, 1):
        beam((s * (q + .03), -.03, 0), (0, h + .06, 0), .17, d + .04, '4b556e ccd2dc')
    gem((0, h + .16, 0), .20, .44, .20, '5b6478 d6dbe2')


INKS = '343a52 6f789c', '43283a 94607a', '24404a 5a8890'


def shaft(sx, sz, top):
    """A corner of the case: a stout column and its spire. top: how high the spire goes, 0 for a broken stub."""
    with local((sx * .70, 0, sz * 1.19)):
        lathe(O, [(.27, .54), (.27, .70), (.175, .84), (.165, 2.22), (.27, 2.42), (.27, 2.60)],
              ['2c3348', '5f6a86', '3c465f', '5f6a86', '99a3ba', 'd3d9e2'], 8, phase=pi / 8, cap='top')
        if top:
            lathe(O, [(.18, 2.58), (.17, 3.02), (.21, 3.06), (.012, top)], ['3c4358', '6b748c', 'b9c0cc', 'eef1f4'], shape=square(0), cap=False)
        else:
            sections([[(x * .18, 2.58, z * .18) for x, z in square(0)], [(x * .17, 2.86 + .16 * (x + z), z * .17) for x, z in square(0)]],
                     ['3c4358', '8690a8'], cap='top')


def great_book(y, s, w=1.22, d=1.86):
    """A ledger lying shut, its spine toward the wall. The hour is cut in the cover."""
    block((0, y - .38, 0), (w, .09, d), cover)
    block((-s * .03, y - .22, 0), (w - .16, .26, d - .18), 'a39782 d8ccb6 f0e8d8')
    block((-s * .03, y - .22, 0), (w - .15, .045, d - .17), '4c453c')
    block((0, y - .055, 0), (w, .11, d), '23263a 454c66', bevel=.05)
    with local((s * (w / 2 - .06), y - .21, 0), x=pi / 2):
        lathe(O, [(.21, -d / 2), (.21, d / 2)], '2c3149 5a6382', 8)


def account(x, z, name, kind):
    """One account in its case, 2 by 3 tiles. gabled: tall ledgers under one canopy a side. spired: two steep canopies and
    one high spire. stacked: ledgers lying flat under a heavy lid, chains crossed over them. empty: nothing in it."""
    s = -1 if x < 0 else 1
    inks = [INKS[(k + int(abs(x) + z)) % 3] for k in range(3)]
    pale = '4b556e d3d9e2'
    with local((x, 0, z)):
        block((0, .18, 0), (2., .36, 3.), '161926 4a536b', .05, .06)
        block((0, .46, 0), (1.76, .22, 2.76), '232a3d 828ca4', .07, .06)
        block((0, 1.55, 0), (1.16, 2.05, 2.16), '0d0d14 1d1e29' if kind != 'empty' else '06060a 0c0c12')
        tops = {'gabled': (3.86,) * 4, 'spired': (4.46, 3.40, 3.40, 3.40), 'stacked': (3.50, 4.05, 4.05, 3.50), 'empty': (3.86, 3.86, 0, 3.86)}[kind]
        for (sx, sz), top in zip(((-1, -1), (-1, 1), (1, -1), (1, 1)), tops):
            shaft(sx * s, sz, top)
        if kind in ('gabled', 'spired'):
            for sx in (-1, 1):
                for k, dz in enumerate((-.66, 0, .66)):
                    spine(sx * .58, dz, .62, 1.52 + .16 * ((k + (sx > 0)) % 2), sx * pi / 2, inks[k])
            for sz in (-1, 1):
                for k, dx in enumerate((-.29, .29)):
                    spine(dx, sz * 1.08, .56, 1.52 + .16 * ((k + (sz > 0)) % 2), 0 if sz > 0 else pi, inks[k + (sz > 0)])
            chain([(-.84, 1.66, -1.27), (0, 1.36, -1.38), (.84, 1.66, -1.27), (.86, 1.30, 0), (.84, 1.66, 1.27), (0, 1.36, 1.38),
                   (-.84, 1.66, 1.27), (-.86, 1.30, 0), (-.84, 1.66, -1.27)])
        if kind == 'stacked':
            y = .57
            for k in range(5):
                h = (.40, .30, .36, .28, .32)[k]
                w, d = 1.46 - .10 * (k % 2), 2.30 - .16 * ((k * 2) % 3)
                dx, dz = .05 * (-1) ** k, (.07, -.06, .03, -.08, .05)[k]
                block((dx, y + h / 2, dz), (w - .10, h - .10, d - .08), 'a39782 d8ccb6 f0e8d8')
                for q in (.045, h - .045):
                    block((dx, y + q, dz), (w, .085, d), inks[k % 3])
                y += h + .012
            for sx in (-1, 1):
                for a in (-1, 1):
                    chain([(sx * .84, 2.20, -a * .92), (sx * .86, 1.50, 0), (sx * .84, .80, a * .92)])
            for sz in (-1, 1):
                chain([(-.52, 2.16, sz * 1.32), (0, 1.62, sz * 1.36), (.52, 2.16, sz * 1.32)])
        if kind == 'empty':
            # One slate leans on each side where the ledgers stood: a name, struck out in gold. The chains hang open.
            for turn, out, wide in ((pi / 2, .60, 1.10), (-pi / 2, .60, 1.10), (0, 1.10, .84), (pi, 1.10, .84)):
                with local((sin(turn) * out, .58, cos(turn) * out), y=turn):
                    block((0, .38, .06), (wide, .76, .08), '232637 4a516b', bevel=.02)
                    for row, w in ((.54, .72), (.26, .50)):
                        block((-.05 * wide, row, .105), (wide * w, .11, .02), '8b93aa b9c0cf')
                    with local((-.05 * wide, .54, .122), z=.07):
                        block(O, (wide * .90, .085, .02), 'ffd56a')
            for sx in (-1, 1):
                chain([(sx * .84, 2.24, -1.05), (sx * .87, 1.60, -1.00), (sx * .86, 1.02, -.92)])
                chain([(sx * .84, 2.24, 1.05), (sx * .87, 1.84, .98), (sx * .86, 1.46, .96)])
        for sx in (-1, 1):
            if kind == 'spired':
                for dz in (-.56, .56):
                    with local((sx * .86, 2.34, dz), y=sx * pi / 2):
                        gable(.98, 1.02, .17)
            elif kind != 'stacked':
                with local((sx * .86, 2.34, 0), y=sx * pi / 2):
                    gable(1.96, .86, .17)
        for sz in (-1, 1):
            if kind != 'stacked':
                with local((0, 2.34, sz * 1.36), y=0 if sz > 0 else pi):
                    gable(1.02, .74, .17)
        top = SIGN_TOP[kind]
        if kind == 'stacked':
            block((0, 2.50, 0), (1.86, .26, 2.86), pale, .10, .07)
            block((0, 2.76, 0), (1.60, .28, 2.44), '343c54 aab3c6', .08, .07)
            block((0, 2.95, 0), (1.42, .10, 2.10), '11121a 20222e')
        elif kind == 'empty':
            block((0, 2.62, 0), (1.62, .32, 2.52), pale, .08, .06)
            flat([(-.62, -.86), (.62, -.86), (.62, .86), (-.62, .86)], top - .004, '3b4158')
        else:
            block((0, 2.60, 0), (1.62, .26, 2.52), pale, .08, .06)
        if kind != 'empty':
            great_book(top, s)
            for dz in (-.74, .74):
                block((-s * .04, top - .21, dz), (1.30, .46, .17), '14151c 7b829a', bevel=.03)
        signs.cut(signs.lines(name, True, (0, top, 0), height=1.10, **signs.FLOOR), Y, .11, .002, .80, .08, '2c3046')


def accounts():
    part('Gallows/Accounts', indoors)
    for (x, z), (name, kind) in ACCOUNTS.items():
        account(x, z, name, kind)


# --- the white tree --------------------------------------------------------------------------------------------------

def tree():
    """The white tree, in brush strokes from thick to thin: roots that grip the broken stones of a pier, a trunk that
    parts around the ember and closes over it, six bare limbs. A seated man on the second look: two roots like knees, the
    ember in the lap, the crown bowed. It leans away from the dial, so that no limb ever stands between the camera and the
    last sign (check.py)."""
    part('Gallows/InteriorTree')
    cx, cz = TREE
    heart = EMBER - vec(cx, 0, cz)

    def skin(p, out):
        """Three tones of a loaded brush: white on top, violet grey as it turns, ink beneath. The ember warms what faces
        it. The tree can stand any way round to the camera, so the sides differ only a little."""
        lit = .5 + .5 * out[1] + .12 * out[2] - .09 * out[0]
        c = ramp(bark, sat((lit - .06) / .62) + u(-.08, .06))
        near = heart - p
        d = sqrt(near @ near)
        warm = sat(1.22 - d / 1.9) * sat(.12 + .9 * (near @ out) / max(.05, d))
        return c * (1 - .72 * warm) + color('ffac3c') * (.95 * warm)

    def stroke(points, radii, n=6, s=3):
        """One brush stroke: thick to thin, in hard planes, each plane one tone."""
        path = curve(np.column_stack((np.array(points, float), radii)), s)
        rows, dx = [], None
        for j, (*v, r) in enumerate(path):
            dy = unit(path[min(len(path) - 1, j + 1), :3] - path[max(0, j - 1), :3])
            dx = upright(dy)[:, 0] if dx is None else unit(dx - (dx @ dy) * dy)
            dz = np.cross(dx, dy)
            rows.append([np.array(v) + (dx * a + dz * b) * max(.004, r) * (.82 if k % 2 else 1.08) for k, (a, b) in enumerate(ring2(n, .3))])
        for low, high in zip(rows, rows[1:]):
            for k in range(n):
                m = (k + 1) % n
                quad = [low[k], high[k], high[m], low[m]]
                out = np.cross(high[k] - low[m], high[m] - low[k])
                size = sqrt(out @ out)
                if size < 1e-9:
                    continue
                out = out / size
                middle = sum(quad) / 4
                axis = (sum(low) + sum(high)) / (2 * n)
                if out @ (middle - axis) < 0:
                    out, quad = -out, quad[::-1]
                mesh(quad, [(0, 1, 2), (0, 2, 3)], [skin(middle, out)] * 4)

    with local((cx, 0, cz)):
        # Broken stones where the pier stood.
        flat([(-1, -1.5), (1, -1.5), (1, 1.5), (-1, 1.5)], .075, '15151e')
        for x, z, w, d, h, turn in ((-.44, .78, .86, 1.06, .30, .10), (.46, .70, .80, 1.10, .36, -.07), (-.40, -.36, .84, .94, .40, -.06),
                                    (.42, -.50, .88, .98, .34, .08), (.02, -1.14, 1.40, .52, .26, -.03)):
            with local((x, h / 2, z), y=turn):
                block(O, (w, h, d), '14151f 3d3f4c', .06, .07)
        # The two great roots in front bend up and down again like knees, one higher than the other. The rest lie low.
        stroke([(.12, .86, .02), (.44, 1.02, .24), (.68, 1.20, .56), (.74, .92, .88), (.66, .46, 1.10), (.84, .10, 1.45)], [.31, .24, .19, .15, .12, .01], 7)
        stroke([(-.12, .88, .02), (-.42, 1.18, .20), (-.64, 1.50, .52), (-.72, 1.06, .80), (-.60, .48, .98), (-.78, .10, 1.36)], [.31, .24, .185, .145, .115, .01], 7)
        stroke([(-.10, .72, -.16), (-.44, .56, -.54), (-.62, .46, -.94), (-.90, .10, -1.40)], [.25, .16, .10, .01], 6)
        stroke([(.14, .70, -.14), (.54, .56, -.36), (.78, .44, -.62), (.95, .10, -1.00)], [.25, .16, .10, .01], 6)
        stroke([(.06, .62, .26), (-.08, .48, .80), (.10, .10, 1.44)], [.20, .11, .01], 6)
        stroke([(-.02, .66, -.26), (.10, .46, -.90), (.24, .10, -1.46)], [.16, .09, .01], 5)
        # The trunk parts above the lap, where the ember rests, and closes over it. It is open to the front and has a slit
        # behind, so the ember shows to all four cameras.
        stroke([(.00, .30, -.04), (.00, .62, -.06), (.02, .98, -.10), (.03, 1.24, -.12)], [.60, .43, .36, .30], 8)
        for start, thick in ((3.20, 1.1), (5.45, 1.), (2.35, .62)):
            way = lambda k, r, y: (.06 + r * cos(start + k), y, -.06 + r * sin(start + k))
            stroke([way(-.2, .16, 1.06), way(.05, .29, 1.40), way(.35, .34, 1.78), way(.70, .26, 2.16), way(1.0, .10, 2.50)],
                   [k * thick for k in (.22, .155, .125, .155, .21)], 6)
        stroke([(.07, 2.30, -.05), (.10, 2.72, -.05), (.26, 3.12, -.03), (.58, 3.46, .04)], [.27, .28, .25, .16], 8)
        gem(tuple(heart), .64, .80, .64, 'ff9d28 ffc648 fff6d0', 6, fx=signs.glow(1))
        # Six limbs, no two alike, each leaving at its own height: out first, then up, as a brush is dragged and lifted.
        # The higher they reach, the further they bow to one side.
        for path, thick, fork in (
                ([(.24, 2.86, .00), (.74, 3.06, .16), (1.34, 3.38, .22), (1.78, 4.02, .10), (1.90, 4.76, .22), (2.44, 5.40, .34)], .20,
                 [(1.40, 3.44, .21), (1.98, 3.72, .52), (2.42, 4.24, .62), (2.62, 4.86, .92)]),
                ([(.30, 3.30, -.10), (.66, 3.74, -.50), (1.10, 4.18, -.92), (1.16, 4.86, -1.34), (1.52, 5.50, -1.80)], .17, None),
                ([(.14, 3.00, -.14), (-.02, 3.30, -.68), (-.16, 3.68, -1.26), (.02, 4.34, -1.72), (-.24, 5.02, -2.28)], .18,
                 [(-.15, 3.64, -1.20), (-.52, 4.02, -1.70), (-.56, 4.60, -2.14)]),
                ([(.06, 2.70, -.04), (-.44, 2.96, -.30), (-.98, 3.22, -.76), (-1.34, 3.74, -1.24), (-1.50, 4.38, -1.52), (-2.02, 4.90, -1.70)], .19, None),
                ([(.12, 3.08, .06), (-.24, 3.34, .48), (-.56, 3.56, 1.02), (-1.02, 4.02, 1.44), (-1.10, 4.60, 1.80), (-1.60, 5.04, 2.06)], .17, None),
                ([(.36, 3.44, .00), (.62, 3.88, .40), (.98, 4.22, .90), (1.02, 4.86, 1.26), (1.34, 5.44, 1.72)], .16,
                 [(.40, 3.50, -.04), (.62, 4.20, -.16), (.88, 4.88, -.10), (.86, 5.60, -.32)])):
            path, fork = ([(x + .13 * max(0, y - 2.7), y, z) for x, y, z in q] if q else None for q in (path, fork))
            stroke(path, [thick * k for k in np.interp(np.linspace(0, 1, len(path)), (0, .25, .5, .75, 1), (1.1, .86, .62, .38, .02))], 6, 4)
            if fork:
                stroke(fork, [thick * k for k in np.interp(np.linspace(0, 1, len(fork)), (0, .5, 1), (.62, .40, .02))], 5)


# --- walls -----------------------------------------------------------------------------------------------------------

def shallow(z, face=1):
    """A frame on the inside of a wall that squeezes depth: nothing on a wall may lean out over the floor."""
    return local((0, 0, z), basis=rot(0, 0 if face > 0 else pi, 0) @ np.diag([1, 1, .42]))


def candles(xs):
    """Low violet flames on the ledge of the rear wall."""
    for x in xs:
        for j in range(7):
            a = x + (j - 3) * .20 + u(-.03, .03)
            h = .92 + .26 * (1 - abs(j - 3) / 3) + u(0, .22)
            post((a, .78, .08), .055, h - .78, '6f6a78 b9b2ba', 5)
            lozenge((a, h + .10, .15), .12, .26, violet, fx=signs.glow(.62))


def record():
    """The Last Record. The banner over the rear door is torn down the middle, the four last hours on its halves, and the
    names of the book are cut in the slates between the windows. One of them is struck out in gold."""
    part('Gallows/LastRecord', indoors)
    ash, silver = '2f3448 626b84 8d96ac', '4a526a 8f98ae d3d9e2'
    with shallow(-10.47):
        for s in (-1, 1):
            block((s * 6, .38, .06), (8.94, .72, .12), ash)
            block((s * 6, .76, .08), (8.98, .07, .16), silver)
        block((0, 5.92, .07), (20.9, .24, .14), silver)
        for s in (-1, 1):
            for dx in (3, 6, 9):
                with local((s * dx, 1.72, 0)):
                    arch_panel((0, 0, .02), .80, 2.30, 1.40, '0e0d14', .42, 8)
                    arch_panel((0, .10, .04), .56, 2.16, 1.12, '2c2160 4a3894 7d67c8', .42, 8, fx=signs.glow(.78))
                    arch((0, 2.30, .08), .80, 1.40, .13, .14, ash, .42, 8)
                    for q in (-1, 1):
                        block((q * .865, 1.15, .08), (.13, 2.30, .14), ash)
                    block((0, 1.50, .06), (.07, 2.90, .05), iron)
                    block((0, 1.44, .06), (1.12, .07, .05), iron)
                    block((0, -.05, .08), (1.86, .16, .16), '8f98ae eef1f4')
            for x in (1.76, 4.5, 7.5, 10.32):
                with local((s * x, 0, .07)):
                    block((0, 3, 0), (.22, 5.66, .14), ash)
                    for y in (.96, 4.5, 5.62):
                        block((0, y, .01), (.34, .12, .15), silver)
        # Slates with names between the sills and the ledge. One name, by the door, is struck out in gold.
        for i, x in enumerate((-9, -6, -3, 3, 6, 9)):
            block((x, 1.22, .06), (1.64, .70, .08), '15161f 262938')
            for row in range(2):
                y, at = 1.36 - row * .27, -.68
                while at < .4:
                    w = u(.22, .44)
                    block((x + at + w / 2, y, .105), (w, .11, .012), '6b7288 9aa2b8')
                    at += w + .09
            if x == 3:
                with local((x, 1.36, .122), z=.035):
                    block(O, (1.50, .085, .016), 'ffd56a')
        candles((-9, -6, 6, 9))
        for s in (-1, 1):
            torn = [(-.36, 0), (-.34, -1.36), (-.22, -1.24), (-.14, -1.46), (.02, -1.30), (.14, -1.52), (.24, -1.34), (.33, -1.42), (.36, 0)]
            with local((s * 1.02, 5.80, .10)):
                pts = [(s * x, y, .02 * (i % 2)) for i, (x, y) in enumerate(torn)]
                mesh([(0, 0, 0)] + pts, [(0, i, i + 1) if s > 0 else (0, i + 1, i) for i in range(1, len(pts))],
                     ['7a3750'] + [mix('4a1e33', '7a3750', .5 + .5 * sin(i * 2)) for i in range(len(pts))])
                block((0, .02, .02), (.80, .07, .08), '7d5a35 c79a54')
                for k, name in enumerate(('Witness', 'Link') if s < 0 else ('Gate', 'Due')):
                    signs.cut(signs.lines(name, True, (0, -.34 - .62 * k, .05), X, Y, .46), Z, .062, .002, .75, .02, '2c1322')


def make():
    reset(1971)
    nave()
    dial()
    long_shadow()
    door_signs()
    accounts()
    tree()
    record()
    return finish()
