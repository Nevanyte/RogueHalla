"""Grows a leaning banyan court. The four variations share this file and differ in the numbers they hand to it.

A court is a trunk of fused columns, limbs that walk away from it on pillar roots, one great crown and some young ones.
The foot stands still on the tile plan; everything above it is carried sideways by the lean.
"""
import math

import numpy as np

from paint import Tree
from wood import ease, inside, spline, unit

# x, z of the foot, half spread, height of the limb it carries, strands
PILLARS = dict(east=(8.5, 3.0, .55, 1.05, 8.6, 6), south=(5.5, 11.0, .55, 1.05, 9.0, 6), southwest=(-7.5, 10.0, .55, 1.05, 8.8, 6),
               northwest=(-4.7, -6.6, .8, .7, 9.0, 5), northeast=(4.8, -6.7, .8, .7, 9.0, 5), west=(-7.6, 4.3, .8, .6, 8.4, 5))
ROOTS = dict(northwest=((-2.4, -3.), (-3.4, -4.6), (-4.6, -6.6), (-5.4, -8.4), (-5.6, -9.3)), northeast=((2.4, -3.), (3.4, -4.6), (4.7, -6.6), (5.4, -8.4), (5.6, -9.3)),
             west=((-3.4, 1.8), (-5.4, 3.), (-7.4, 4.2), (-9.0, 5.6), (-9.7, 6.3)))
SLACK_ROOT, TAUT_ROOT = (1.6, 1.3, 1.0, .5, .0), (4.3, 2.9, 1.9, 1.0, .0)


def stray(r, pts, sway, every=1.7, swell=.2, hold=(1., 1.), up=.6):
    """A root never grows straight: walk along pts in uneven steps, push each step aside and change its girth.
    hold: how firmly the two ends stay where they are."""
    P = spline(pts, .25)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P[:, :3], axis=0), axis=1))]
    stops = [0.]
    while stops[-1] < s[-1] - every * .8:
        stops.append(stops[-1] + every * r.uniform(.55, 1.45))
    stops = [0., s[-1] * r.uniform(.4, .6), s[-1]] if len(stops) < 3 else stops[:-1] + [s[-1]]
    Q = np.array([np.interp(stops, s, P[:, a]) for a in range(4)]).T
    T = unit(np.gradient(Q[:, :3], axis=0))
    turn = r.uniform(0, 6.28)
    for i in range(len(Q)):
        a = np.cross(T[i], [.3, .9, .3])
        a /= max(1e-6, np.linalg.norm(a))
        b = np.cross(T[i], a)
        turn += r.uniform(1.4, 3.6)
        q = i / max(1, len(Q) - 1)
        free = min(1., (1 - hold[0]) + 3.5 * q, (1 - hold[1]) + 3.5 * (1 - q))
        d = (a * math.cos(turn) + b * math.sin(turn)) * sway * r.uniform(.45, 1.15) * free
        Q[i, :3] += d * [1, up, 1]
        Q[i, 3] *= 1 + swell * r.uniform(-.8, 1.3) * (0 < i < len(Q) - 1)
    return [tuple(q) for q in Q]


def dangle(w, r, top, low, thick, seed, sides=4, foot=None):
    """A hanging root from top down to the height low. It drifts, kinks and now and then forks; near the ground it keeps to the wall tiles."""
    x, y, z = top
    fx, fz = foot if foot else (x + r.normal() * .25, z + r.normal() * .25)
    for sway in (.34, .22, .12, .05):
        pts = stray(r, [(x, y, z, thick), ((x + fx) / 2, (y + low) / 2, (z + fz) / 2, thick * .72), (fx, low, fz, thick * (.3 if low > 1 else 1.5))], sway, 2.1, .25, (1., .4), .2)
        P = spline(pts, .5)
        P = P[P[:, 1] < 6.2]
        if not len(P) or (inside(P[:, 0], P[:, 2]) > .12 + P[:, 3]).all():
            break
    else:
        return
    w.tube(pts, sides, 0, seed, .65)
    if low > 5.9 and r.rand() < .5:         # a loose end splits in two
        q = pts[-2]
        w.tube([(*q[:3], q[3] * .8), (q[0] + r.normal() * .3, (q[1] + low) / 2, q[2] + r.normal() * .3, .04), (q[0] + r.normal() * .5, max(6.05, low + r.uniform(-.5, .9)), q[2] + r.normal() * .5, .02)], 4, 0, seed, .6)


def court(name, seed, lean=(0., 0.), twist=0., columns=13, girth=1., pillars=tuple(PILLARS), limbs=(), young=(), crown=(), taut=(), props=(),
          curtain=15, moss=.03, stem=14.6, fork=10.6, snags=(), full=1.):
    """lean: how far (x, z) the trunk has moved at ten tiles up.  twist: how far the columns wind round it, in radians.
    limbs: (pillar or None, radius, tip) or (point, radius, tip).  young, crown: leaf masses.  taut: roots pulled tight.
    props: (degrees from the front, height) of straight struts under the lean.  full: size of every leaf mass."""
    t = Tree(name, seed, leaf='round', moss_amount=moss)
    w, c = t.wood, t.crown
    w.batter = .06              # the pillars need the whole width of their tiles to wind in
    c.DIM = (133, 96, 133)       # these crowns stand taller than the box of the kit
    r = np.random.RandomState(seed)

    def at(x, y, z, *rest):
        q = (y - .8) / 9.2
        q = max(0., q) ** 1.15 if q < 1 else 1 + .5 * (q - 1)
        return (x + lean[0] * (q - .07), y, z + lean[1] * (q - .07), *rest)

    w.add([at(0, -.7, 0, 2.6), at(0, 2, 0, 2.2), at(.1, 5, -.1, 1.9), at(0, 8, 0, 1.8 * girth), at(.1, 11, -.1, 1.45 * girth), at(0, stem, 0, .7)], k=.5, flute=.2, lobes=8, twist=.12 + .1 * twist, seed=3)
    # The columns: roots of a strangler that swallowed its host long ago.
    for i in range(columns):
        a = i * 2 * math.pi / columns + r.uniform(-.14, .14)
        R = 4.35 + r.uniform(-.5, .35)
        tw = twist + r.uniform(-.5, .5) * (1 - min(1, abs(twist)) * .7)
        rad = r.uniform(.36, .84) * (1 + .25 * min(1, abs(twist))) * math.sqrt(13 / columns)
        pts = []
        for y, rr, u, thick in ((-.5, 1.06, 0, 1.5), (.7, 1., .02, 1.1), (2.6, .84, .35, 1.), (5., .66, .75, .95), (7.6, 1.6 / R, 1.05, 1.05), (9.4, 1.0 / R, 1.25, 1.)):
            b = a + tw * u
            pts.append(at(R * rr * math.sin(b), y, R * rr * math.cos(b), rad * thick))
        w.add(stray(r, pts, .42, 1.9, .24, (.8, 1.), .4), k=.2, flute=.16, lobes=5, twist=.3 + .5 * twist, seed=10 + i, wiggle=.12)
    # Younger roots that grew over the columns later, slanting across them and into the mud where they like.
    for i in range(9):
        a, y1 = i * 6.283 / 9 + r.uniform(-.3, .3), r.uniform(6.4, 8.8)
        slant = r.choice((-1, 1)) * r.uniform(.35, 1.15) + .5 * twist
        rad = r.uniform(.17, .32)
        pts = []
        for y, u in ((-.4, 0), (.6, .04), (2.2, .3), (y1 * .62, .68), (y1, 1.)):
            b, R = a + slant * u, np.interp(y, (0, .7, 2.6, 5., 7.6, 9.4), (4.7, 4.5, 3.85, 3.0, 1.75, 1.0))
            pts.append(at(R * math.sin(b), y, R * math.cos(b), rad * (1.5 if y < 0 else 1.2 if y < 1 else 1)))
        w.add(stray(r, pts, .34, 1.6, .28, (.9, .8), .4), k=.16, flute=.14, lobes=5, twist=.3, seed=220 + i, wiggle=.08)
    for i in range(5 if not twist else 3):      # cross braces that weld the columns
        a, y = r.uniform(0, 6.28), r.uniform(1.2, 5.6)
        R = 3.9 - .30 * y
        b = a + r.uniform(.5, .9) * (1 if i % 2 else -1)
        w.add([at(R * math.sin(a), y, R * math.cos(a), .34), at(R * 1.04 * math.sin((a + b) / 2), y + .5, R * 1.04 * math.cos((a + b) / 2), .30), at(R * .96 * math.sin(b), y + 1.3, R * .96 * math.cos(b), .34)], k=.35, flute=.1, lobes=4, seed=30 + i)
    # Struts under the lean: straight, thick, planted on the rim of the trunk.
    for i, (deg, y, rad) in enumerate(props):
        a = math.radians(deg)
        s, k = math.sin(a), math.cos(a)
        top = at(1.3 * s, y, 1.3 * k)
        foot = np.array([4.75 * s, 0, 4.75 * k])
        w.add([(*top, rad), (top[0] * .5 + foot[0] * .5 + .25 * s, y * .5, top[2] * .5 + foot[2] * .5 + .25 * k, rad * .85), (foot[0], .8, foot[2], rad), (foot[0] * 1.03, -.4, foot[2] * 1.03, rad * 1.5)],
              k=.35, flute=.16, lobes=6, seed=40 + i, wiggle=.12)
    # Low roots join trunk and pillars along the plan. On the far side of the lean they are pulled tight and stand high.
    for i, key in enumerate(ROOTS):
        tight = key in taut
        main = [(x, y, z) for (x, z), y in zip(ROOTS[key], TAUT_ROOT if tight else SLACK_ROOT)]
        if tight:
            x, y, z = main[0]
            main.insert(0, at(x * .42, 6.4, z * .42)[:3])
        for s in (-1, 0, 1, .4):
            q = np.array(main, float)
            d = np.gradient(q, axis=0)
            side = np.column_stack((-d[:, 2], 0 * d[:, 0], d[:, 0]))
            side /= np.linalg.norm(side, axis=1)[:, None]
            q = q * [1, 1 if s == 0 else .65, 1] + s * side * np.linspace(.6, .8, len(q))[:, None]
            thick = (.66 if tight and s == 0 else .46) * r.uniform(.75, 1.15)
            w.add(stray(r, [(*p, thick * (1 - .1 * j)) for j, p in enumerate(q)], .42, 1.5, .28, (1., .6), .5), k=.3, fin=.08, seed=int(90 + i * 4 + 2 * s), flute=.14, lobes=5, wiggle=.12)
    w.toes(500)
    # Limbs: low and long, each to its pillar and beyond. They climb, sag and turn on the way, and most split and join again.
    carried = {}
    for i, (key, r0, e) in enumerate(limbs):
        p = (PILLARS[key][0], PILLARS[key][4] + .2, PILLARS[key][1]) if isinstance(key, str) else key
        y0 = p[1] - 1.4
        o = np.array(at(0, y0, 0)[:3])
        a = math.atan2(p[0] - o[0], p[2] - o[2])
        s, k = math.sin(a), math.cos(a)
        far = math.hypot(p[0] - o[0], p[2] - o[2])
        near = min(2.6, .3 * far)
        bow = r.choice((-1, 1)) * r.uniform(.5, 1.1)
        rough = stray(r, [(o[0] + .6 * s, y0, o[2] + .6 * k, r0 * 1.15), (o[0] + near * s, y0 + .9, o[2] + near * k, r0), (o[0] + .62 * far * s + bow * k, p[1] - .1, o[2] + .62 * far * k - bow * s, r0 * .74), (*p, r0 * .6), (*e, .14)],
                      .72, 2.3, .2, (1., .8), .75)
        path = w.add([(x, max(y, 7.2 + g if math.hypot(x, z) > 4.5 else y), z, g) for x, y, z, g in rough], k=.5, flute=.16, lobes=6, seed=120 + i, wiggle=.12)
        carried[key] = path
        n = len(path)
        # A second strand leaves the limb and comes back to it.
        q0, q1 = path[int(n * r.uniform(.2, .36))], path[int(n * r.uniform(.6, .76))]
        side = r.choice((-1, 1)) * r.uniform(1.1, 1.6)
        mid = (q0 + q1) / 2 + [side * k, r.uniform(-.2, .8), -side * s, 0]
        w.add([(x, max(y, 7.), z, g) for x, y, z, g in stray(r, [(*q0[:3], r0 * .36), (*mid[:3], r0 * .24), (*q1[:3], r0 * .3)], .4, 1.6, .25)], k=.3, flute=.14, lobes=5, seed=200 + i, wiggle=.1)
        for j in range(6):
            q = path[int(n * (.34 + .11 * j))]
            g = a + (1 if j % 2 else -1) * r.uniform(.4, 1.4)
            L = r.uniform(1.9, 3.6)
            t0 = r.uniform(.09, .15)
            twig = stray(r, [(*q[:3], t0), (q[0] + .5 * L * math.sin(g), q[1] + r.uniform(.3, 1.1), q[2] + .5 * L * math.cos(g), t0 * .7), (q[0] + L * math.sin(g + .3), q[1] + r.uniform(1., 2.4), q[2] + L * math.cos(g + .3), .03)], .3, 1.1, .1)
            w.tube(twig, 4, 0, 0, .6)
            b = twig[len(twig) // 2]
            w.tube(stray(r, [(*b[:3], b[3] * .8), (b[0] + .45 * L * math.sin(g - 1.), b[1] + r.uniform(.3, 1.), b[2] + .45 * L * math.cos(g - 1.), .025)], .15, .8, .1), 3, 0, 0, .6)
            # Hanging roots in uneven groups; only over wall tiles do they reach the mud.
            if j % 2 == 0:
                for m in range(r.randint(2, 6)):
                    x, z = q[0] + r.normal() * .5, q[2] + r.normal() * .5
                    low = -.1 if inside(x, z) > .35 and r.rand() < .6 else 6.1 + r.uniform(0, 1.7)
                    if q[1] - .2 - low > .5:
                        dangle(w, r, (x, q[1] - .2, z), low, r.uniform(.06, .13), 900 + i * 50 + j * 7 + m)
    # Pillars: roots that came down from a limb, each by its own way. They stand on wall tiles, cross, grow together and part again; the three that stand free are broken stumps if not named.
    for k, key in enumerate(PILLARS):
        x, z, sx, sz, top, n = PILLARS[key]
        if key not in pillars:
            if k > 2:
                continue
            for j in range(5):
                a = k * 1.9 + j * 1.05
                h = (2.7, 1.9, 1.2, 1.0, 2.2)[j] * (1.05, .9, 1.1)[k]
                dx, dz = .42 * math.sin(a), .82 * math.cos(a)
                w.add([(x + dx * 1.15, -.5, z + dz * 1.15, .52), (x + dx, h * .5, z + dz, .36), (x + dx * .95, h * .82, z + dz * .95, .26), (x + dx * .8, h, z + dz * .8, .05)], k=.3, flute=.2, lobes=5, seed=50 + k * 7 + j)
            continue
        # Its roots wind round each other, some left, some right, so that they cross, touch and leave gaps.
        path = carried.get(key)
        waist = r.uniform(2.2, 3.8)
        for j in range(n + 6):
            thin = j >= n
            rad = r.uniform(.07, .12) if thin else (.36, .29, .24, .20, .17, .15)[j] * r.uniform(.9, 1.15)
            a, wind = j * 6.283 * .382 + k + r.uniform(-.3, .3), (1 if j % 2 else -1) * r.uniform(.12, .62)
            pts = []
            for y, loose in ((-.4, 1.35), (.45, 1.15), (1.5, .9), (waist, .5), (4.7, .95), (6.3, 1.25)):
                y += r.uniform(-.25, .25) * (y > 1)
                b = a + wind * y
                loose *= r.uniform(.75, 1.2) if y > 1 else 1
                pts.append((x + sx * loose * math.sin(b), y, z + sz * loose * math.cos(b), rad * (1.6 if y < 0 else 1.25 if y < 1 else r.uniform(.85, 1.15))))
            if path is None:
                pts.append((x, top, z, rad))
            else:                   # up into the limb, spread along it
                c0 = int(np.argmin(np.linalg.norm(path[:, [0, 2]] - [x, z], axis=1)))
                q = path[min(len(path) - 5, max(int(len(path) * .45), c0 + r.randint(-7, 8)))]
                pts.append((*q[:3], rad))
            if not thin:
                w.add(stray(r, pts, .12, 1.5, .3, (1., 1.), .3), k=.14, flute=.16, lobes=5, twist=.35, seed=50 + k * 9 + j, wiggle=.06)
                continue
            P = spline(pts, .5)
            low = P[P[:, 1] < 6.2]
            if (inside(low[:, 0], low[:, 2]) > .02 + low[:, 3]).all():
                w.tube(pts, 5, 0, 0, .6)
    for i, (x, y, z, rx, ry, rz, turn) in enumerate(young):
        rx, ry, rz = rx * full, ry * full, rz * full
        c.cloud(x, y, z, rx, ry, rz, puffs=14, puff=(.7, 1.3) if rx > 1.65 else (.45, .9), flat=.55, yaw=turn, low=-.1, k=.4)
    # A curtain of roots round the trunk: groups of thin ones, some already in the ground, some still reaching.
    for g in range(curtain):
        a = g * 6.283 / curtain + r.uniform(-.15, .15)
        R = r.uniform(3.3, 4.9)
        for m in range(r.randint(2, 6)):
            x, z = R * math.sin(a) + r.normal() * .38, R * math.cos(a) + r.normal() * .38
            if inside(x, z) < .3:
                continue
            y = r.uniform(8.0, 9.2)
            tx, _, tz = at(x * .45, y, z * .45)
            if math.hypot(tx - x, tz - z) > 4.2:        # too far from the leaning trunk to hang from it
                continue
            low = -.1 if r.rand() < .6 else r.uniform(2.4, 5.6)
            dangle(w, r, (tx, y, tz), low, r.uniform(.07, .15), 3000 + g * 9 + m, 4, (x, z))
    # The mountain: one great crown in steps, far above the young ones.
    o = at(0, fork, 0)
    for i, (x, y, z, a, b) in enumerate(crown):
        a, b = a * full, b * full
        c.cloud(x, y, z, a, b, a * .88, puffs=17, puff=(.95, 1.75) if a > 2.4 else (.26 * a, .56 * a), flat=.5, low=-.12, k=.35)
        if a < 1.5:             # a side puff of its neighbour needs no limb
            continue
        w.add([(o[0], fork, o[2], 1.0 * girth), (o[0] * .5 + x * .5, (fork - .4 + y) / 2, o[2] * .5 + z * .5, .6), (x, y - .3, z, .18)], k=.5, flute=.12, lobes=5, seed=150 + i, wiggle=.25)
    # Dead tops that reach out of the leaves.
    for i, (x, y, z) in enumerate(snags):
        path = w.add([(o[0], fork, o[2], .7), (o[0] * .45 + x * .55, fork * .45 + y * .55 + .4, o[2] * .45 + z * .55, .42), (x, y, z, .08)], k=.45, flute=.12, lobes=5, seed=180 + i, wiggle=.35)
        for j in range(5):
            q = path[int(len(path) * (.5 + .1 * j))]
            g, L = r.uniform(0, 6.28), r.uniform(1.2, 2.6)
            w.tube([(*q[:3], max(.09, q[3] * .6)), (q[0] + .5 * L * math.sin(g), q[1] + .4 * L, q[2] + .5 * L * math.cos(g), .09), (q[0] + .8 * L * math.sin(g + .5), q[1] + .95 * L, q[2] + .8 * L * math.cos(g + .5), .03)], 5, .14, 400 + i * 9 + j)
    return t


def finish(t, shelves=((-14, 4.4, 4, .85), (70, 3.6, 3, .8), (128, 5.0, 4, .85), (215, 4.4, 4, .9), (-80, 5.2, 3, .8)), wood=20000, moss=80, long=5.6, leaves=1.):
    t.make_wood(wood)
    t.ink(dry=1)
    # Dry light strokes: on the broad backs only, a thin branch end would turn into a pale plank.
    t.strokes(170, (1.2, 3.4), (.10, .22), lambda p, n: np.minimum(1, t.wood_colour(p, n) * 1.13 + .035),
              lambda p, n: ease(.0, .5, t.wood.at(t.wood.near, p) * 3.4) * ease(.62, .34, t.wood.at(t.wood.far, p)) * ease(.4, 1.2, p[:, 1]) * (1 - .9 * t.moss_mask(p, n)), .5, 4, .03)
    t.moss_dabs(380)
    t.shelves(shelves)
    t.make_leaves(*(int(n * leaves) for n in (2300, 4600, 2300)), shell=int(3600 * leaves))
    t.hang_moss(moss, length=(1.4, long), wood=22, power=1.2, each=(8, 13))
    return t
