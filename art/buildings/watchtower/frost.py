"""What both watchtowers share: thick low walls of field stone, turf laid against the tower as a warm coat, and snow on everything level.

The forms are those of plain towers in cold countries from before the age of machines: heavy walls, few small openings, timber, turf.
"""
import sys
from functools import partial
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'kit'))
import numpy as np

import plain
from bits import flags, lantern, snow_ridge, tally
from clay import GRAIN, WASH, Model, Plan, X, Y, Z, noise, ramp, rot, unit
from gothic import UP, Look, ashlar, bank, basis, box, brush, facade, foot, ink, loft, oblong, posts, strip
from palette import FROST as P

L = Look(stone='1a1b21 403f45 74737a 9f9da0 c9c6c2', roof='101319 262b35 444b58 69717d 98a0aa', oak='17100b 3b2a1d 6b523c 9a7f61 c6ad8c',
         iron='0c0e12 1c2027 333943 5a626d', light='5a2408 b8581c ffab50 ffe0a6', ink='0d1119', edge='dfe6ea')
TURF = '2a1f14 5a4629 8d7443 b89c66 dcc896'
SNOW = '86a6d0 b7d0ea dcebf7 f2f8fc fffdf6'
FLOOR, JOINT = '56606d 6d7783 87919c', '252c38'
slope, batter, collar = partial(plain.slope, L=L), partial(plain.batter, L=L), partial(plain.collar, L=L)
EAVE = 2.36


def low(name, seed):
    """Walls to head height, a quiet floor, wood for the fire, snow at the foot."""
    p = Plan('watchtower')
    m = Model(name, seed, dict(P, shade='2c3646'))
    for f in p.faces():
        out = f[5] == 'out'
        ashlar(m, f, 1.45, L.stone, .22 if out else .05, .42, .92, tone=.04 if out else .10)
        if out:
            foot(m, f, L.stone)
    m.caps(p, lambda q: np.full(len(np.atleast_2d(q)), 1.51), L.stone, .16, 2.2, 0., .004, batter=.10, bevel=.03, tone=lambda q: .14)
    flags(m, p, FLOOR, JOINT, wob=.01, tone=lambda q: .04)
    for w, d in ((3.12, 1.62), (2.12, 2.62), (1.04, 3.44)):  # dark ground under the joints, up to the walls
        with m.on('Floor'):
            m.add([(-w, .008, -d), (w, .008, -d), (w, .008, d), (-w, .008, d)], [(0, 2, 1), (0, 3, 2)], ramp(JOINT + ' ' + JOINT, [.5] * 4), WASH)
    bank(m, p, SNOW, .30, vary=.42)
    posts(m, L, [(s * 1.31, f * 3.06, .58, .84) for s in (-1, 1) for f in (-1, 1)] + [(s * 2.56, f * 2.52, .62, .72) for s in (-1, 1) for f in (-1, 1)]
          + [(s * 3.56, z, .68, .54) for s in (-1, 1) for z in (-1.35, 1.35)], .06)
    for z in np.arange(-.86, .9, .215):                     # split logs, laid across the wall
        for i in range(3 if abs(z + .2) < .55 else 2):
            m.tube([(-3.88, 1.62 + i * .19, z + .1 * (i % 2)), (-3.16, 1.62 + i * .19, z + .1 * (i % 2))], .095, L.oak, 6, 2, end='c9a97c 9d7c54', tone=m.u(.12))
    for i, z in enumerate((-.12, .20)):                     # two wooden snow shovels, laid down
        m.beam((3.38 + i * .22, 1.57, z - .72), (3.38 + i * .22, 1.57, z + .30), .05, .05, L.oak, .0, 2, tone=.24)
        box(m, (3.38 + i * .22 - .13, 1.53, z + .28), (3.38 + i * .22 + .13, 1.58, z + .68), L.oak, .34, '')
    for f in (1, -1):
        with m.at((0, 0, 0), None if f > 0 else rot('y', 180)):
            for x in (-1.30, 1.30):
                lantern(m, (x, 1.62, 3.53), .13, 'ffc46a', L.iron, reach=1.9, hang=0, light='FFB464')
        m.lamp((0, 1.4, 4.0 * f), 'ffb468', 2.4)
    tally(m, (2.0, 1.12, 3.33), X, Y, 2, .24, .085, 'dfe6ea', .042)
    m.lamp((0, 2.0, 0), 'ffc888', 4.2)
    return m


def coat(m, half, neck, seed):
    """Turf laid as thick as an arm all round the foot of the tower, lifted over both doors, with snow on its back."""
    q = np.array([(3.02, 3.74), (4.24, 2.52), (4.24, -2.52), (3.02, -3.74), (-3.02, -3.74), (-4.24, -2.52), (-4.24, 2.52), (-3.02, 3.74)])
    p = np.vstack([a + (b - a) * (np.arange(k) / k)[:, None] for a, b in zip(q, np.roll(q, -1, 0)) for k in [int(round(np.linalg.norm(b - a) / .34))]])
    p = .25 * np.roll(p, 1, 0) + .5 * p + .25 * np.roll(p, -1, 0)
    k = len(p)
    door = np.where(np.abs(p[:, 1]) > 3.3, ((1.95 - np.abs(p[:, 0])) / .55).clip(0, 1), 0)
    door = door * door * (3 - 2 * door)
    out = unit(np.column_stack((p[:, 0] / 4.24, 0 * p[:, 0], p[:, 1] / 3.74)))
    y = EAVE + .30 * door + .12 * (noise(np.column_stack((p[:, 0], 0 * p[:, 0], p[:, 1])), seed, 1.6, 2) - .4)
    eave = np.column_stack((p[:, 0], y, p[:, 1]))
    top = np.column_stack((np.clip(p[:, 0] * .80, -half[0], half[0]), np.full(k, neck), np.clip(p[:, 1] * .80, -half[1], half[1])))
    T = np.array([.0, .10, .26, .44, .62, .80, 1.])
    thick = .36
    G = (eave + Y * thick)[None] + (top - eave - Y * thick)[None] * T[:, None, None] + Y * (.20 * np.sin(np.pi * T))[:, None, None]
    ring = np.concatenate(([eave - out * .55 - Y * .02 * 0, eave, eave + out * .03 + Y * thick * .5], G))
    lum = np.r_[.02, .12, .24, .60, .58, .52, .46, .40, .34, .22]
    v = ring.reshape(-1, 3)
    c = np.repeat(lum, k) + .22 * (noise(v, seed + 1, 1.5, 2) - .5) + .14 * (noise(v * [1, 5, 1], seed + 2, 2.2, 1) - .5)
    c += np.tile(np.repeat(m.r.uniform(-.09, .09, k // 2 + 1), 2)[:k], len(ring))                                       # sod beside sod, each a little different
    i, j = np.meshgrid(np.arange(len(ring) - 1), np.arange(k), indexing='ij')
    a, b = (i * k + j).ravel(), (i * k + (j + 1) % k).ravel()
    f = np.vstack((np.column_stack((a, b, b + k)), np.column_stack((a, b + k, a + k))))
    t = v[f[5 * k]]
    if np.cross(t[1] - t[0], t[2] - t[0])[1] < 0:
        f = f[:, ::-1]
    m.add(v, f, ramp(TURF, c), WASH, crease=50)
    t = m.r.uniform(.02, .24, (190, 1))                     # dry grass, lying down
    g = m.r.randint(0, k, 190)
    e = (eave[g] + Y * thick) * (1 - t) + top[g] * t + Y * (.20 * np.sin(np.pi * t) + .01) - out[g] * .06
    m.dabs(e, unit(out[g] * .5 + Y), .42, ramp(TURF, .44 + .20 * m.r.rand(190)), tilt=.10, down=(0, -1, 0), lift=.015)

    def back(t):
        t = t[:, None]
        return (eave + Y * thick) * (1 - t) + top * t + Y * .20 * np.sin(np.pi * t)
    back.count = k
    blanket(m, back, unit(out * .5 + Y), seed + 5, .30, 1., .22, .20, True, lift=.02, least=.13)
    for s in (1, -1):                                       # a heavy timber over each door
        z0, z1 = sorted((s * 3.12, s * 3.72))
        box(m, (-1.78, UP, z0), (1.78, UP + .36, z1), L.oak, .40, '')
        for x in (-1.30, 1.30):
            box(m, (x - .16, UP + .02, min(s * 2.6, s * 3.80)), (x + .16, UP + .24, max(s * 2.6, s * 3.80)), L.oak, .14, 'd')


def blanket(m, F, n, seed, lo, hi, wave=.2, thick=.16, closed=False, lift=.09, ends=True, least=0.):
    """Snow in one soft sheet. F(v): points at height v on every line that runs up the slope. It begins at a wavy edge near lo and ends at hi."""
    k = F.count
    at = F(np.full(k, .4))
    v0 = (lo + wave * 2 * (noise(at, seed, .75, 2) - .5) + wave * .5 * (noise(at, seed + 1, 2.2, 1) - .5)).clip(least, hi - .1)
    e = np.ones(k)
    if ends and not closed:
        e[[0, -1]], e[[1, -2]] = -.2, .8
    rows, c = [], []
    n = np.broadcast_to(n, (k, 3))
    for s, h, l in ((0., -.30, .22), (.05, .62, .52), (.20, 1., .80), (.50, 1.05, .86), (.82, .95, .84), (1., .35, .70)):
        v = v0 + (hi - v0) * s
        up = thick * h * (.75 + .5 * noise(at + [s * 2, 0, s], seed + 2, 1.1, 1))
        rows.append(F(v) + n * (lift + np.where(up > 0, up * e.clip(-.5, 1), up))[:, None])
        c.append(l + .10 * (noise(at + [3 * s, 0, 0], seed + 3, 1.3, 2) - .5))
    q = np.concatenate(rows)
    r = len(rows)
    i, j = np.meshgrid(np.arange(r - 1), np.arange(k if closed else k - 1), indexing='ij')
    a, b = (i * k + j).ravel(), (i * k + (j + 1) % k).ravel()
    f = np.vstack((np.column_stack((a, b, b + k)), np.column_stack((a, b + k, a + k))))
    t = q[f]
    if (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) @ n.mean(0)).sum() < 0:
        f = f[:, ::-1]
    m.add(q, f, ramp(SNOW, np.concatenate(c)), WASH, crease=180)


def snow(m, S, n, seed, lo=.3, hi=.97, wave=.2, count=15, thick=.15, lift=.09, a=.03, b=.97):
    """A blanket on a slope S(u, v), between a and b along it."""
    u = np.linspace(a, b, count)
    F = lambda v: np.asarray(S(u, v))
    F.count = count
    blanket(m, F, unit(np.asarray(n, float) + .3 * Y), seed, lo, hi, wave, thick, lift=lift)


def drift(m, x0, x1, z0, z1, y, seed, lo=.06, hi=.97, wave=.10, thick=.10):
    """Snow on a level place."""
    snow(m, lambda u, v: np.column_stack((x0 + (x1 - x0) * u, np.full(len(u), y), z1 + (z0 - z1) * v)), Y, seed, lo, hi, wave, 11, thick, .02)


def opening(m, x, y, w, h, lit=False, frame=None, deep=.12, seed=0):
    """A small square opening on a wall that faces +z here: thick sides, one long stone (or beam) over it, snow on the sill."""
    col = frame or L.stone
    m.add([(x - w, y - h, .055), (x + w, y - h, .055), (x + w, y + h, .055), (x - w, y + h, .055)], [(0, 1, 2), (0, 2, 3)],
          ramp(L.light, [.86, .86, .56, .56]) if lit else ramp(L.ink, [.5] * 4), WASH, glow=.95 if lit else 0.)
    for s in (-1, 1):
        box(m, (min(x + s * w, x + s * (w + .15)), y - h, .0), (max(x + s * w, x + s * (w + .15)), y + h, deep), col, .10, '')
    box(m, (x - w - .28, y + h, .0), (x + w + .28, y + h + .22, deep + .06), col, .20, '')
    box(m, (x - w - .22, y - h - .14, .0), (x + w + .22, y - h, deep + .10), col, .18, '')
    snow_ridge(m, [(x - w - .14, y - h + .01, deep * .75), (x + w + .16, y - h + .01, deep * .75)], [.09, .11], SNOW, 6, 4, .55, seed)
