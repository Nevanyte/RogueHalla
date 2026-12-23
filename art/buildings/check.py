"""Does every finished .glb stand on its floor plan? In all eight turns, below head height, nothing outside the wall tiles.

    python3 art/buildings/check.py [name.glb ...]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np

from clay import Plan, plan
from view import load

HEAD, SLACK, LIMIT = 2.2, .13, 13000                        # tiles, tiles, triangles
MOST = .16                                                  # so much may stand out over a door tile: folded leaves


def turned(q, k, flip):
    """A point (x, z) under one of the eight turns, and the same for the plan's tiles."""
    q = q * [-1, 1] if flip else q
    for _ in range(k):
        q = np.column_stack((q[:, 1], -q[:, 0]))
    return q


def tiles(rows, k, flip):
    """Middle of every tile and its letter, turned like the model."""
    h, w = len(rows), len(rows[0])
    p = np.array([(c + .5 - w / 2, r + .5 - h / 2) for r in range(h) for c in range(w)])
    return turned(p, k, flip), np.array([rows[r][c] for r in range(h) for c in range(w)])


def reach(q, mid):
    """How far points lie outside the nearest of these tiles."""
    d = np.maximum(np.abs(q[:, None] - mid[None]) - .5, 0)
    return np.sqrt((d ** 2).sum(2)).min(1)


def check(path):
    model, rows = load(path), plan(path.parent.name)
    rows = rows if isinstance(rows, (list, tuple)) else rows.split(',')
    bad, count = [], 0
    low, floor = [], []
    for part in model['parts']:
        v, f = part['v'], part['f']
        count += len(f)
        t = v[f]
        if part['mesh'] == 'Roof':
            if v[:, 1].min() < HEAD - .02:
                bad.append(f'roof hangs down to {v[:, 1].min():.2f}')
        elif part['mesh'] == 'Walls':
            low.append(np.concatenate((t.reshape(-1, 3), t.mean(1))))
            if v[:, 1].max() > HEAD + .02:
                bad.append(f'walls rise to {v[:, 1].max():.2f}')
        else:
            floor.append(v)
    low, floor = np.concatenate(low), np.concatenate(floor)
    worst = 0.
    for flip in (False, True):
        for k in range(4):
            mid, kind = tiles(rows, k, flip)
            q = turned(low[:, [0, 2]], k, flip)
            off = reach(q, mid[kind == '#'])
            worst = max(worst, off.max())
            if (off > SLACK).any():
                i = off.argmax()
                bad.append(f'turn {k}{"m" if flip else ""}: {(off > SLACK).sum()} points off the wall tiles, up to {off[i]:.2f} at x {low[i, 0]:.2f} y {low[i, 1]:.2f} z {low[i, 2]:.2f}')
            off = reach(turned(floor[:, [0, 2]], k, flip), mid[kind != '_'])
            if (off > SLACK).any():
                bad.append(f'turn {k}: floor reaches {off.max():.2f} outside')
    P = Plan(path.parent.name)
    want = sum(P.tile(r, c) == '#' != P.tile(r + a, c + b) for r in range(P.h) for c in range(P.w) for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0)))
    if abs(sum(np.linalg.norm(f[1] - f[0]) for f in P.faces()) - want) > .01:
        bad.append('the plan reader leaves out a wall face')
    if floor[:, 1].max() > .12:
        bad.append(f'floor rises to {floor[:, 1].max():.2f}')
    if count > LIMIT:
        bad.append(f'{count} triangles')
    print(f'{"FAIL" if bad else "ok  "} {path.parent.name}/{path.name}: {count} triangles, walls at most {worst:.2f} tiles off the plan')
    for b in dict.fromkeys(bad):
        print('     ', b)
    return not bad


if __name__ == '__main__':
    paths = [Path(a).resolve() for a in sys.argv[1:]] or sorted(HERE.glob('*/*.glb'))
    sys.exit(0 if all([check(p) for p in paths]) else 1)
