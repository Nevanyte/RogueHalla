"""Snow and ice scenery: figures under snow, a low rope with numbered stakes, a stool with a coat, a small stove with bowls,
bundles set down in a line, a trodden way, a bench with cleared seats, a board with numbers.

    python3 art/scenery/frost.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp, turned, worn
from wild import boots

COLD = (1.10, 1.06, 1.0)
T = lambda c, **k: tones('frost', c, **k)
BONE_F, DARK_F, WARM_F = THINGS['frost']
OAK, DRIFT = '5C5250', 'C4D6E8'
PATHS = ('8FB2DA', 'BFD7EE')        # pressed snow, and the snow round it


def digits(p, text, at, turn, size, colour, width=.03):
    """Numbers as brush strokes on a small board. at: the middle of its face."""
    S = {'1': [[(-.2, .6), (.1, 1), (.1, 0)]], '4': [[(.15, 1), (-.4, .35), (.45, .35)], [(.2, .7), (.2, 0)]], '7': [[(-.4, 1), (.4, 1), (-.05, 0)]],
         '2': [[(-.38, .8), (0, 1), (.36, .72), (-.35, 0), (.42, 0)]], '3': [[(-.35, .95), (.3, .85), (-.05, .55), (.38, .25), (-.35, .03)]],
         '5': [[(.35, 1), (-.28, 1), (-.3, .58), (.36, .4), (.1, .0), (-.36, .1)]], '6': [[(.25, 1), (-.32, .4), (0, 0), (.34, .25), (0, .5), (-.3, .3)]],
         '8': [[(.25, .8), (0, 1), (-.27, .78), (.32, .25), (0, 0), (-.34, .22), (.25, .8)]], '9': [[(.3, .7), (0, .5), (-.3, .75), (0, 1), (.3, .75), (.1, 0)]],
         '0': [[(0, 1), (-.33, .6), (-.25, .1), (.1, 0), (.34, .4), (.22, .9), (0, 1)]]}
    R = turned(*turn)
    for i, ch in enumerate(text):
        for line in S[ch]:
            q = np.array([((x + (i - (len(text) - 1) / 2) * 1.15) * size * .62, (y - .5) * size, 0) for x, y in line])
            t = np.linspace(0, len(q) - 1, 2 * len(q) - 1)
            q = np.column_stack([np.interp(t, np.arange(len(q)), q[:, a]) for a in range(3)])
            p.stroke(q @ R.T + at, R[:, 2], width, colour, .006, .7, .2)


SNOW_T = np.stack([col('8FACD0'), col('BFD4E8'), col('E2EAEF'), col('F3EDE4')])
FRESH = ('EDF2F4', 'CFE1F2')        # fresh snow, and where it thins out


def swept(p, strokes, y=.016):
    """Fresh snow blown against a foot: pale dry strokes (x0, x1, z, width)."""
    for k, (x0, x1, z, w) in enumerate(strokes):
        p.drag((x0, z), (x1, z + .02), w, *FRESH, 200 + k, y + .002 * k, 4)


def standing(p, x, z, high, bow, seed, wide=1.):
    """One figure in a long hooded cloak, head bent, frozen over. Snow lies on the weather side."""
    k = high / 1.66
    y = np.array([0, .16, .55, .95, 1.22, 1.36, 1.44, 1.56, 1.64, 1.67]) * k
    lean = bow * np.array([0, 0, .02, .10, .28, .48, .70, .95, 1.08, 1.10])
    rx = np.array([.31, .275, .225, .200, .185, .125, .120, .122, .085, .03]) * k * wide
    rz = np.array([.27, .245, .215, .220, .215, .130, .118, .118, .082, .03]) * k * wide
    fold = np.array([1, .9, .55, .25, .05, 0, 0, 0, 0, 0])
    ice = np.stack([col('27375C'), col('4C6B98'), col('86A6C8'), col('BCD2E4')])
    snow = SNOW_T

    def paint(v, n):
        L = p.light(n)
        c = ramp(ice, .40 + .46 * L - .16 * (1 - np.clip(v[:, 1] / high, 0, 1)) + .05 * noise(v, seed, 2.2, 1))
        t = ease(.02, .42, L + .26 * noise(v, seed + 4, 2.4, 2)) + ease(.30 * k, .02, v[:, 1]) * .8
        return mix(c, ramp(snow, .42 + .45 * L), np.clip(t, 0, 1))
    rings = np.column_stack([x + lean, y, np.full(10, z), rx, rz, fold])
    seam = np.radians(18)
    at = p.loft(rings, 14, paint, .07, 4, .4, seam)
    A = lambda j: seam + j * np.pi / 5
    line = lambda t, a, w, s, **q: (lambda o: p.ink(o[0], o[1], w * k, seed * 10 + s, **q))(at(np.asarray(t, float), np.asarray(a, float), .010))
    line((4.1, 3., 2., 1.), (A(1),) * 4, .060, 1, dry=3)          # the long folds, on the side away from the sun
    line((3.2, 2., .7), (A(2),) * 3, .046, 2, dry=3)
    line((2.6, 1.6, .5), (A(0),) * 3, .050, 3, dry=2)
    line((5.6, 6.6, 7.6, 8.2), (A(1), A(1), A(1), A(1)), .046, 4, dry=0)        # the edge of the hood
    line((4.6, 4.0, 3.3), (A(3), A(2.4), A(1.6)), .034, 5, dry=2)          # the arm under the cloth


def figures():
    """Three people in long cloaks one behind the other, one of them a child, heads bent, under old snow."""
    p = Piece('frost', 'FrostFigures', 11, True, COLD)
    standing(p, -1.02, .02, 1.60, .10, 1)
    standing(p, -.42, .10, 1.02, .07, 2, 1.06)
    standing(p, .86, -.02, 1.48, .17, 3, 1.03)
    swept(p, ((-1.75, .35, .10, .46), (.25, 1.70, .06, .40), (-1.45, 1.1, .32, .22), (-.9, 1.9, -.16, .20)))
    p.drag((-1.5, .54), (1.8, .58), .18, *PATHS, 1, .012)
    p.drag((-.7, .56), (1.3, .60), .08, '7FA3D0', PATHS[0], 2, .015)
    return p.done()


def lane():
    """A trodden way between low stakes. A dark rope runs from one to the next; three small boards carry numbers."""
    p = Piece('frost', 'FrostLane', 12, sides=COLD)
    for k, (z, a, b, w) in enumerate(((.02, -1.85, 1.75, .30), (.20, -1.5, 1.9, .16), (-.16, -1.6, 1.4, .13))):
        p.drag((a, z), (b, z + .03), w, *PATHS, k, .010 + .002 * k)
    p.drag((-1.2, .05), (1.1, .06), .09, '7297C8', PATHS[0], 5, .017)
    for k in range(8):
        p.foot(-1.35 + k * .36, .05 + (.09 if k % 2 else -.09), 0, '6D93C6' if k % 2 else '7DA0CE', .25, .020, k % 2 == 0)
    post = (-1.45, .0, 1.45)
    wood = T(OAK)
    for i, x in enumerate(post):
        p.plank((x, .25, -.52), (.036, .27, .036), None, wood, .010, .15, '-y', 0)
        p.ink([(x + .022, .50, -.483), (x + .020, .25, -.483), (x + .022, .03, -.483)], (0, 0, 1), .030, i, dry=2)
        p.loft([(x, .515, -.52, .040, .040), (x - .004, .530, -.52, .040, .038), (x - .006, .540, -.52, .020, .018)], 6, lambda v, n: ramp(np.stack([col('9DB6D6'), col('D3E0EC'), col('F0EDE6')]), .5 + .5 * p.light(n)), start=False)
        p.rope([(x - .042, .425, -.52, .013), (x, .425, -.478, .013), (x + .042, .425, -.52, .013)], .013, '20232E 4B4C58', 4, .05, caps=False)
    for a, b in zip(post[:-1], post[1:]):          # low, and made fast at both ends
        t = np.linspace(0, 1, 7)
        p.rope(np.column_stack([a + (b - a) * t, .425 - .15 * 4 * t * (1 - t), np.full(7, -.48)]), .014, '1A1E2B 43485A 7E879A', 5, .16, caps=False)
    for x, n, h in ((-.98, '41', .43), (.06, '42', .41), (1.06, '43', .43)):
        p.plank((x, h / 2, .52), (.014, h / 2, .014), None, wood, .004, .1, '-y', 0)
        p.plank((x, h, .54), (.125, .075, .012), None, T('A8A49C', deep=.6), .008, .12, '-y -z', 0)
        digits(p, n, (x, h, .556), (0, 0, 0), .085, INK['frost'], .020)
        p.stroke(np.array([(x - .125, h + .080, .54), (x, h + .088, .54), (x + .125, h + .080, .54)]), (0, 1, .2), .034, 'DCE5EC', .002, .02, .3)
        p.ink([(x + .118, h + .06, .554), (x + .117, h - .06, .554)], (0, 0, 1), .014, 40 + int(n), dry=0)
    swept(p, ((-1.95, -.95, -.50, .20), (-.45, .60, -.50, .19), (1.05, 2.0, -.50, .20), (-1.3, -.55, .55, .12), (-.25, .55, .54, .11), (.75, 1.6, .55, .12)))
    return p.done()


def place():
    """A plain stool in the snow with a folded dark coat on it and a small numbered board against it."""
    p = Piece('frost', 'FrostPlace', 13, sides=COLD)
    p.drag((-.75, .36), (.95, .42), .26, *PATHS, 1)
    p.drag((-.5, .22), (1.05, .26), .16, '7FA3D0', PATHS[1], 2, .014)
    wood = T(OAK)
    p.plank((0, .43, 0), (.26, .020, .17), None, wood, .008, .1, '-y', 0)
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.plank((sx * .215, .21, sz * .13), (.022, .21, .022), None, wood, .006, .1, '-y', 0)
    p.plank((0, .15, .13), (.19, .015, .012), None, wood, .004, .1, '-y -z', 0)
    p.ink([(.225, .40, .154), (.222, .20, .154), (.226, .02, .154)], (0, 0, 1), .024, 9, dry=2)
    cloth = np.stack([col('10172A'), col('1F2A45'), col('35456B'), col('70839F')])
    # folded twice; the lower half hangs over the front edge
    c = Clay(.022, .03, (.006, 5., 2))
    c.block((-.01, .478, -.02), (.215, .032, .150), .030, (2, 0, 0)).block((-.02, .530, -.03), (.190, .026, .125), .025, (4, 0, 0), .014)
    p.clay(c, 170, lambda v, n: ramp(cloth, .36 + .50 * p.light(n) + .16 * c.crest(v)[0]))

    def fall(u, v):
        y = np.interp(v, [0, .22, .36, 1.], [.506, .496, .455, .185])
        z = np.interp(v, [0, .22, .36, 1.], [.02, .155, .190, .215])
        w = np.sin(u * 9.5 + .6) * .5 + np.sin(u * 17) * .3
        return np.stack([-.205 + u * .40 + .012 * w * v, y - .02 * np.sin(u * 5) * v, z + .022 * w * v], -1)
    p.sheet(fall, 9, 6, lambda u, v, n: ramp(cloth, .34 + .42 * p.light(n) - .10 * v))
    f = lambda u, v: fall(np.array(u), np.array(v)) + [0, .003, .008]
    for k, (u, v0, v1) in enumerate(((.24, .34, .98), (.60, .30, .99), (.86, .36, .96))):
        p.ink([f(u, v0), f(u + .01, (v0 + v1) / 2), f(u + .015, v1)], (0, .3, 1), .036, k, dry=3)
    p.ink([(-.20, .500, .108), (.0, .502, .112), (.17, .500, .106)], (0, .3, 1), .018, 6, dry=0)
    p.loft([(-.06, .548, -.05, .15, .10), (-.065, .572, -.055, .12, .075), (-.07, .585, -.055, .05, .035)], 14, lambda v, n: ramp(SNOW_T, .50 + .3 * p.light(n)), .10, 3, 1.)
    m = p.mark()
    p.plank((0, .075, 0), (.125, .075, .012), None, T('A8A49C', deep=.6), .008, .12, '-y -z', 0)
    digits(p, '7', (0, .078, .016), (0, 0, 0), .095, INK['frost'], .022)
    p.move(m, (-.42, .005, .16), (8, -20, 0))
    swept(p, ((-.85, .30, .10, .24), (.05, 1.0, .06, .22), (-.7, .8, -.18, .22)))
    return p.done()


IRON = np.stack([col('10131D'), col('222838'), col('3D475C'), col('8391A6')])
WOOL = dict(dark=np.stack([col('10172A'), col('1F2A45'), col('35456B'), col('70839F')]), warm=np.stack([col('33293A'), col('654C50'), col('A0725F'), col('D6A88A')]),
            pale=np.stack([col('45587C'), col('8094B0'), col('BAC6D2'), col('E8E6E0')]))
SOUP = np.stack([col('8A5A3C'), col('C98A4C'), col('E8B968'), col('F6DDA4')])


def snow_on(p, clay, triangles, where=.55, lift=.03, seed=0):
    """Snow that stays on whatever lies flat enough."""
    p.skin(clay, lambda v, n: n[:, 1] - where + .16 * noise(v, seed, 5., 2), triangles, lambda v, n: ramp(SNOW_T, .48 + .45 * p.light(n)), lift, .004)


def stove():
    """A small iron stove with a pot on it. Beside it, on a plank, four bowls stand filled. The snow around has melted."""
    p = Piece('frost', 'FrostStove', 14, sides=COLD)
    p.drag((-1.35, .34), (1.25, .40), .30, *PATHS, 1)
    p.drag((-1.05, .16), (.45, .20), .40, '6C90BE', PATHS[0], 2, .014)
    p.pool(-.44, .36, .46, .17, 'D9BFA6', '7D9BC4', .017, 16, .05, 3, rings=2)          # the light of the fire on the ground
    x, z = -.45, -.04
    iron = lambda v, n: ramp(IRON, .36 + .46 * p.light(n) + .3 * (v[:, 1] > .372))
    for a in (.8, 2.35, 3.9, 5.4):
        p.rope([(x + .16 * np.cos(a), .10, z + .16 * np.sin(a), .020), (x + .20 * np.cos(a), 0, z + .20 * np.sin(a), .014)], .02, IRON, 5, .2, caps=False, twist=False)
    p.loft([(x, .075, z, .150, .150), (x, .10, z, .200, .200), (x, .22, z, .212, .212), (x, .345, z, .202, .202), (x, .352, z, .228, .228), (x, .378, z, .228, .228), (x, .384, z, .15, .15)], 14, iron, cap=True)
    p.plank((x + .01, .215, z + .212), (.112, .082, .012), None, IRON, .008, .1, '-y -z', 0)
    k0 = p.mark()
    q = worn([(-.078, .165), (.098, .165), (.098, .268), (-.078, .268)], 1, .2)          # its open door
    p.add(np.column_stack([x + q[:, 0], q[:, 1], np.full(len(q), z + .226)]), (0, .6, .8), ramp(np.stack([col('E8892E'), col(LIGHT), col('FBE3A0')]), (q[:, 1] - .165) / .103), [(0, j, j + 1) for j in range(1, len(q) - 1)])
    p.calm(k0, 0)
    p.ink([(x - .074, .206, z + .229), (x + .01, .205, z + .229), (x + .094, .206, z + .229)], (0, 0, 1), .018, 70, dry=0, start=.8)
    p.ink([(x - .155, .33, z + .135), (x - .162, .22, z + .140), (x - .155, .12, z + .135)], (-.7, 0, .7), .040, 1, dry=2)
    p.lathe([(.105, .384, IRON[1]), (.148, .415, IRON[2]), (.156, .490, IRON[2]), (.168, .502, IRON[3]), (.150, .502, IRON[2]), (.146, .478, SOUP[1]), (.146, .478, SOUP[1]), (0, .482, SOUP[2])], 12, (x, 0, z))
    for s in (-1, 1):
        p.rope([(x + s * .150, .478, z + .03), (x + s * .195, .468, z + .02), (x + s * .150, .445, z + .03)], .010, IRON, 4, .06, caps=False, twist=False)
    wood = T(OAK)
    p.rope([(x + .03, .485, z + .02), (x + .10, .55, z - .02), (x + .19, .600, z - .06)], .010, wood, 5, .3, twist=False)          # the ladle
    for bx in (.20, 1.02):
        p.plank((bx, .09, .02), (.045, .09, .12), None, wood, .010, .12, '-y', 0)
    p.plank((.61, .195, .02), (.60, .018, .155), None, wood, .008, .1, '-y', 0)
    p.ink([(.05, .194, .176), (.6, .190, .176), (1.16, .195, .176)], (0, 0, 1), .022, 5, dry=3)
    p.ink([(.10, .214, .06), (.42, .214, .07), (.80, .214, .065)], (0, 1, 0), .016, 6, dry=3)
    for i, bx in enumerate((.17, .45, .73, 1.02)):
        q = np.stack([col('4A3338'), col('7C5548'), col('B27F62'), col('DDB08E')]) if i % 2 == 0 else WOOL['pale']
        p.lathe([(.040, .213, q[0]), (.066, .238, q[1]), (.080, .274, q[2]), (.084, .280, q[3]), (.072, .280, q[2]), (.070, .268, SOUP[1]), (.070, .268, SOUP[1]), (0, .270, SOUP[2])], 11, (bx, 0, .01 + .02 * (i % 2)))
    swept(p, ((-1.5, -.60, -.26, .26), (.0, 1.5, -.22, .24), (.75, 1.65, .30, .16)))
    return p.done()


def bundle(p, x, z, s, tone, seed):
    """A square cloth tied crosswise over a load: flat sides, two long ears where it is knotted. Snow lies on the weather side."""
    c = Clay(.024, .05, (.007, 4., seed))
    c.block((x, .13 * s, z), (.26 * s, .15 * s, .19 * s), .11 * s, (12, 0, 4)).limb((x - .10 * s, .26 * s, z), (x + .02 * s, .33 * s, z), .10 * s, .06 * s, .08)
    c.limb((x + .02 * s, .33 * s, z), (x + .22 * s, .37 * s, z + .05), .040 * s, .022 * s, .02).limb((x + .02 * s, .33 * s, z), (x - .09 * s, .43 * s, z + .02), .040 * s, .018 * s, .02)
    c.build(-.01)
    p.clay(c, 150, lambda v, n: ramp(tone, .38 + .46 * p.light(n) + .18 * c.crest(v)[0] - .10 * ease(.12, .0, v[:, 1])))
    for k, (x0, y0, x1, y1, w) in enumerate(((.03, .30, .20, .10, .050), (-.02, .29, -.10, .06, .036), (-.05, .28, -.24, .14, .030))):          # pulled folds, from the knot down
        p.ink_on(c, [(x + x0 * s, y0 * s, z + .10 * s), (x + x1 * s, y1 * s, z + .24 * s)], w * s, seed * 10 + k, dry=3)
    p.ink_on(c, [(x - .02 * s, .33 * s, z + .07 * s), (x + .05 * s, .33 * s, z + .07 * s)], .036 * s, seed * 10 + 5, dry=0)
    p.skin(c, lambda v, n: n[:, 1] - .60 - 2.2 * (v[:, 0] - x + .06) + .3 * noise(v, seed, 5., 2) - 9 * np.maximum(v[:, 1] - .33 * s, 0), 50, lambda v, n: ramp(SNOW_T, .48 + .45 * p.light(n)), .026, .004)


def pack(p, x, z, yaw):
    """A tall pack of stiff cloth with a flap and two straps, set down upright."""
    m, cloth = p.mark(), WOOL['warm']
    c = Clay(.024, .03, (.004, 4., 2))
    c.block((0, .20, 0), (.19, .22, .145), .06, (0, 0, 2)).block((0, .335, .030), (.198, .085, .145), .045, (0, 0, 2), .012).block((.0, .15, .150), (.105, .075, .045), .030, None, .014)
    c.build(-.01)
    p.clay(c, 190, lambda v, n: ramp(cloth, .34 + .46 * p.light(n) + .20 * c.crest(v)[0]))
    for k, xx in enumerate((-.10, .10)):
        p.ink_on(c, [(xx, .40, .19), (xx + .003, .32, .19), (xx + .002, .24, .19)], .030, 60 + k, dry=0)
    p.ink_on(c, [(-.18, .245, .18), (.0, .243, .19), (.18, .250, .18)], .020, 62, dry=2)
    p.ink_on(c, [(.175, .20, .16), (.172, .02, .15)], .040, 63, dry=3)
    p.skin(c, lambda v, n: n[:, 1] - .62 - 1.6 * (v[:, 0] - .02) - .9 * v[:, 2] + .30 * noise(v, 5, 5., 2), 60, lambda v, n: ramp(SNOW_T, .46 + .45 * p.light(n)), .022, .004)
    p.move(m, (x, 0, z), (yaw, 0, 0))


def bundles():
    """Things set down one behind the other on a trodden line: a pack, boots, a rolled blanket, a tied cloth. Old snow lies on them."""
    p = Piece('frost', 'FrostBundles', 15, sides=COLD)
    for k, (z, a, b, w) in enumerate(((.10, -1.9, 1.8, .34), (.30, -1.5, 2.0, .18), (-.14, -1.6, 1.5, .14))):
        p.drag((a, z), (b, z + .03), w, *PATHS, k, .010 + .002 * k)
    pack(p, -1.36, .0, 14)
    leather = np.stack([col('241F28'), col('46393C'), col('77605A'), col('B79A86')])
    boots(p, (-.52, .012, .02), -38, leather, .27, 1.30, .080, 80)
    m, wool = p.mark(), WOOL['pale']
    yaw = -24
    p.loft([(0, 0, 0, .125, .125), (0, .02, 0, .140, .140), (0, .32, 0, .145, .140), (0, .62, 0, .140, .140), (0, .64, 0, .125, .125)], 12, lambda v, n: ramp(wool, .40 + .42 * p.light(n @ turned(0, 0, 90).T)), .02, 3, .3, start=True)
    a = np.radians(yaw)
    o, d = np.array([.78, .134, -.08]), np.array([-np.cos(a), 0, np.sin(a)])
    p.move(m, turn=(0, 0, 90)).move(m, o, (yaw, 0, 0))
    e = np.array([-d[2], 0, d[0]])
    for t in (.14, .50):          # two cords round it
        th = np.linspace(-.4, 3.5, 9)
        p.rope(o + d * t + (e * np.cos(th)[:, None] + np.array([0, 1., 0]) * np.sin(th)[:, None]) * .147, .013, WOOL['dark'][1:], 4, .1, caps=False)
    c = o + d * .30 + [0, .128, -.02]
    p.loft([(*c, .15, .080), (*(c + [0, .024, -.01]), .12, .062), (*(c + [0, .036, -.01]), .05, .025)], 12, lambda v, n: ramp(SNOW_T, .52 + .3 * p.light(n)), .12, 3, 1.)
    bundle(p, 1.42, .02, 1.0, WOOL['dark'], 2)
    swept(p, ((-1.95, -1.0, -.10, .26), (-.85, -.1, -.12, .18), (.1, 1.0, -.24, .22), (1.05, 1.95, -.12, .22), (-1.7, .2, .44, .13)))
    return p.done()


def tread():
    """A long trodden way between low banks of shovelled snow. All prints run one way. In two places someone has stood long enough to melt down to the ice."""
    p = Piece('frost', 'FrostTread', 16, sides=COLD)
    for k, (z, a, b, w) in enumerate(((.02, -2.3, 2.15, .46), (.20, -2.0, 2.4, .20), (-.20, -2.1, 1.9, .16))):
        p.drag((a, z), (b, z + .02), w, *PATHS, k, .010 + .002 * k)
    p.drag((-1.7, .02), (1.6, .03), .13, '7398C9', PATHS[0], 5, .017)
    r = np.random.RandomState(4)
    for s in (-1, 1):
        spots = [(x + r.uniform(-.1, .1), s * (.54 + r.uniform(-.03, .03)), r.uniform(.42, .56), r.uniform(.15, .20), r.uniform(.10, .17)) for x in (-1.75, -1.0, -.25, .55, 1.3, 1.85)]
        p.mound(spots, 230, lambda v, n: ramp(SNOW_T, .46 + .50 * p.light(n) + .8 * (v[:, 1] - .06)), .045, .12, (.014, 2.4, 8 + s))
    for k, (x0, x1, z) in enumerate(((-2.2, -1.1, .74), (.2, 1.3, .76), (-.8, .4, -.76), (1.1, 2.2, -.74))):
        p.drag((x0, z), (x1, z + .02), .15, *FRESH, 30 + k, .016, 4)
    stood = (-.72, .86)
    for x in stood:
        p.pool(x, .02, .23, .19, '4E7FB4', '86ACD8', .019, 16, .06, int(x * 10), rings=3, soft=1.2)
        for s in (-1, 1):
            p.foot(x - .04, .02 + s * .085, 0, '33598C', .27, .024, s < 0)
    for k in range(12):
        x = -2.0 + k * .36
        if min(abs(x + .08 - q) for q in stood) > .26:
            p.foot(x, .02 + (.09 if k % 2 else -.09), 0, '688FC3' if k % 2 else '7A9DCC', .25, .021, k % 2 == 0)
    return p.done()


def bench():
    """A long plain bench under snow. Three places on it have been wiped clear; a folded blanket lies on one."""
    p = Piece('frost', 'FrostBench', 17, sides=COLD)
    p.drag((-1.45, .44), (1.5, .50), .28, *PATHS, 1)
    p.drag((-1.0, .36), (1.2, .39), .13, '7FA3D0', PATHS[0], 2, .014)
    wood = T(OAK)
    p.plank((0, .385, 0), (1.45, .030, .20), None, wood, .012, .12, '-y', 0)
    for x in (-1.15, 0, 1.15):
        p.plank((x, .18, 0), (.035, .18, .16), None, wood, .010, .1, '-y', 0)
        p.ink([(x + .018, .33, .162), (x + .016, .18, .163), (x + .02, .03, .162)], (0, 0, 1), .034, int(x * 10) + 20, dry=2)
    p.ink([(-1.42, .378, .202), (-.2, .372, .202), (1.40, .380, .202)], (0, 0, 1), .026, 3, dry=4)
    seats = (-.80, .02, .84)
    for k, x in enumerate(seats):          # the bare wood of each place, worn a little pale
        p.ink([(x - .20, .416, .03), (x, .416, .04), (x + .20, .416, .03)], (0, 1, 0), .24, 10 + k, '7E7A84', '5A5E70', 5, .003, soft_in=True)
    edges = (-1.46, *[q for x in seats for q in (x - .25, x + .25)], 1.46)
    for k in range(4):
        a, b = edges[2 * k], edges[2 * k + 1]
        c = Clay(.026, .05, (.014, 3.2, k + 3))
        c.block(((a + b) / 2, .420, .0), ((b - a) / 2, .058, .215), .050).ball(((a + b) / 2 - .03, .455, -.05), ((b - a) * .42, .055, .13), .06)
        c.ball((a + (b - a) * (.35, .62, .4, .6)[k], .385, .200), (.10, .060, .045), .05)
        p.clay(c, 90, lambda v, n: ramp(SNOW_T, .44 + .50 * p.light(n) + .08 * c.crest(v)[0]))
    p.ink([(-1.2, .419, -.155), (.0, .419, -.150), (1.3, .419, -.155)], (0, 1, 0), .085, 12, FRESH[0], FRESH[1], 5, .004, start=.7)          # a rest of snow along the back
    c = Clay(.022, .03, (.005, 5., 2))
    c.block((.84, .445, .0), (.17, .028, .13), .026, (6, 0, 0)).block((.835, .490, -.005), (.155, .024, .118), .022, (3, 0, 0), .012)
    cloth = WOOL['warm']
    p.clay(c, 110, lambda v, n: ramp(cloth, .38 + .46 * p.light(n) + .16 * c.crest(v)[0]))
    p.ink([(.69, .468, .128), (.84, .470, .132), (.98, .467, .118)], (0, .2, 1), .016, 15, dry=0)
    p.ink([(.75, .517, .10), (.74, .518, .0), (.75, .517, -.09)], (0, 1, 0), .018, 16, dry=2)
    for s in (-1, 1):          # where the feet were
        p.foot(-.80 + s * .08, .46, -90, '7398C9', .25, .020, s < 0)
        p.foot(.02 + s * .08, .48, -90, '7C9FCE', .25, .020, s < 0)
    swept(p, ((-1.7, -.7, -.16, .26), (-.3, 1.1, -.18, .26), (.7, 1.8, -.12, .20)))
    return p.done()


def board():
    """A board between two posts under a small roof, with rows of numbered plates on it. Some places are empty; one plate has dropped into the snow."""
    p = Piece('frost', 'FrostBoard', 18, True, COLD)
    wood, pale = T(OAK), T('A8A49C', deep=.6)
    p.drag((-1.1, .30), (1.2, .36), .26, *PATHS, 1)
    for x in (-.78, .78):
        p.plank((x, .86, 0), (.050, .88, .050), None, wood, .012, .1, '-y', 0)
        p.ink([(x + .030, 1.62, .052), (x + .026, .9, .053), (x + .032, .08, .052)], (0, 0, 1), .040, int(x * 10), dry=3)
    for k in range(4):
        p.plank((0, .72 + k * .20, .03), (.74, .096, .018), None, wood, .006, .1, '-y -z', 0)
    p.ink([(-.70, .82, .050), (.0, .823, .050), (.70, .818, .050)], (0, 0, 1), .018, 3, dry=3).ink([(.70, 1.22, .050), (.1, 1.217, .050), (-.60, 1.222, .050)], (0, 0, 1), .016, 4, dry=3)
    p.plank((0, 1.70, .05), (.96, .024, .19), (0, 14, 0), wood, .010, .1, '-y', 0)
    c = Clay(.032, .05, (.012, 2.6, 3))
    c.block((0, 1.765, .045), (.93, .050, .175), .045, (0, 14, 0)).ball((-.35, 1.77, .10), (.34, .075, .15)).ball((.52, 1.77, .10), (.28, .070, .14))
    p.clay(c, 190, lambda v, n: ramp(SNOW_T, .40 + .46 * p.light(n) + .10 * c.crest(v)[0]))
    gone, n = (2, 6, 7, 11, 13), 21
    for i in range(15):
        x, y = -.56 + (i % 5) * .28, 1.30 - (i // 5) * .235
        p.lathe([(.010, 0, IRON[1]), (.012, .028, IRON[3]), (0, .030, IRON[3])], 5, (x, y + .055, .046), (0, 90, 0))
        if i not in gone:
            p.plank((x, y, .062), (.098, .070, .010), (0, 0, (i * 7 % 5) - 2), pale, .006, .1, '-y -z', 0)
            digits(p, str(n + i), (x, y + .012, .075), (0, 0, (i * 7 % 5) - 2), .080, INK['frost'], .016)
    m = p.mark()
    p.plank((0, .066, 0), (.098, .070, .010), None, pale, .006, .1, '-y -z', 0)
    digits(p, str(n + 13), (0, .078, .013), (0, 0, 0), .080, INK['frost'], .016)
    p.move(m, (.36, .0, .26), (-14, -52, 0))
    swept(p, ((-1.3, -.3, .02, .26), (.3, 1.35, .04, .26), (.12, .75, .30, .13)))
    return p.done()


PIECES = (figures, lane, place, stove, bundles, tread, bench, board)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
