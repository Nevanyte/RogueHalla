"""Snow and ice scenery: standing figures under snow, a low rope with numbered stakes, a stool with a coat on it.

    python3 art/scenery/frost.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from colours import *
from shape import Clay, Piece, col, ease, mix, noise, ramp

COLD = (1.10, 1.06, 1.0)
T = lambda c, **k: tones('frost', c, **k)
BONE_F, DARK_F, WARM_F = THINGS['frost']
OAK, DRIFT = '5C5250', 'C4D6E8'
PATHS = ('8FB2DA', 'BFD7EE')        # pressed snow, and the snow round it


def digits(p, text, at, turn, size, colour, width=.03):
    """Numbers as brush strokes on a small board. at: the middle of its face."""
    from shape import turned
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


def tag(p, at, turn, text, wide=.15, high=.12, snow=True):
    from shape import turned
    R = turned(*turn)
    p.plank(at, (wide, high, .018), turn, T('FBF3E6', deep=.6), .014, .5, '-z', 0)
    digits(p, text, np.asarray(at) + R @ [0, -.004, .019], turn, high * 1.3, SHADOW, .034)
    if snow:
        c = Clay(.022, .03)
        c.limb(np.asarray(at) + R @ [-wide * .8, high * 1.02, 0], np.asarray(at) + R @ [wide * .75, high * 1.0, 0], .034, .026)
        p.clay(c, 40, lambda v, n: ramp(SNOWS, .55 + .4 * n[:, 1]))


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


PIECES = (figures, lane, place)

if __name__ == '__main__':
    for fn in PIECES:
        print(fn().report())
