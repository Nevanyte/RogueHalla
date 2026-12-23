"""Reads the finished GLB files and tests them against the tile plan and the limits of the brief.

    python3 art/bog-tree/check.py [name ...]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np
from scipy import ndimage

import look
from wood import CLEAR, HEAD, PLAN, WALL

TREES = ('split', 'lean', 'banyan', 'gentle', 'deep', 'twisted', 'open')
SLACK = .10             # paint may stand this far over the edge of a wall tile
S = 16                  # samples per tile
wide = np.kron(WALL, np.ones((S, S), bool))
PAST = ndimage.distance_transform_edt(~wide) / S        # distance to the nearest wall tile


def past(p):
    i = np.floor((p[:, [2, 0]] + 14.5) * S).astype(int)
    ok = ((i >= 0) & (i < len(PAST))).all(1)
    return np.where(ok, PAST[tuple(np.clip(i, 0, len(PAST) - 1).T)], 9.)


def points(part, step=.08):
    """Even points over every triangle; for painted cards only where the paint is."""
    v, uv, f = part['v'], part['uv'], part['f']
    a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    n = np.maximum(1, np.ceil(np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2 / step ** 2)).astype(int)
    i = np.repeat(np.arange(len(f)), n)
    r = np.random.RandomState(1)
    s, t = np.sqrt(r.rand(len(i))), r.rand(len(i))
    w = np.stack((1 - s, s * (1 - t), s * t), 1)[:, :, None]
    return (v[f[i]] * w).sum(1), (uv[f[i]] * w).sum(1)


def painted(uv, tex):
    h, w = tex.shape[:2]
    return tex[np.clip((uv[:, 1] * h).astype(int), 0, h - 1), np.clip((uv[:, 0] * w).astype(int), 0, w - 1), 3] > .5


def covered(tree):
    """Share of the floor tiles where a fighter is mostly behind wood, or behind leaves, over the four turns."""
    floor = np.array([(c - 14, 0, r - 14) for r in range(29) for c in range(29) if PLAN[r][c] in '.:%' and np.hypot(c - 14, r - 14) < 14], float)
    body = np.array([(d, h, 0) for d in (-.4, 0, .4) for h in (.1, .9, 1.7)])
    share = []
    for k in range(4):
        for leaf in (False, True):
            s = look.Shot(1000, 1100, (0, 2), 26, 1)
            s.ground(lambda x, z: np.zeros(x.shape + (3,)))
            for p in look.placed(tree, k):
                if look.leafy(p) == leaf:
                    s.draw(p['v'], p['n'], p['c'], p['f'], p['uv'], p['tex'], tree['tex'], 1)
            q = s.project(look.turn(floor, k, False)[:, None] + body)[..., :2].astype(int)
            hid = s.tag[q[..., 1].clip(0, 1099), q[..., 0].clip(0, 999)] == 1
            share.append((hid.mean(1) > .6).mean())
    return f'a fighter is hidden by wood on {np.mean(share[::2]):.0%} of the floor tiles, by leaves (which fade) on {np.mean(share[1::2]):.0%}'


def check(name):
    path = next(p for p in (HERE / d / name / f'{name}.glb' for d in ('.', 'court', 'ideas')) if p.exists())
    tree = look.load(path)
    wood = [p for p in tree['parts'] if p['mesh'] == 'Wood']
    leaves = [p for p in tree['parts'] if p['mesh'] == 'Leaves']
    out, tri = [], sum(len(p['f']) for p in tree['parts'])
    out.append((tri < 60000, f'{tri:,} triangles (limit 60,000)'))
    out.append((len(wood) == 2 and len(leaves) == 1 and len(tree['parts']) == 3, 'wood and leaves are separate meshes'))
    W = []
    for p in wood:
        q, uv = points(p)
        W.append(q[painted(uv, tree['tex'][p['tex']])])
    w = np.concatenate(W)
    low = w[(w[:, 1] < HEAD) & (w[:, 1] > .02)]
    mid = w[(w[:, 1] >= HEAD) & (w[:, 1] < CLEAR)]
    out.append((past(low).max() <= SLACK, f'below head height wood reaches at most {past(low).max():.2f} tiles past the wall tiles'))
    out.append((past(mid).max() <= SLACK * 2.5, f'from there to 6 tiles up, at most {past(mid).max():.2f}'))
    ij = np.floor(w[w[:, 1] > .05][:, [2, 0]] + 14.5).astype(int)
    ij = ij[((ij >= 0) & (ij < 29)).all(1)]
    fine = np.zeros((29 * 8, 29 * 8), bool)
    g = np.floor((w[w[:, 1] > .05][:, [2, 0]] + 14.5) * 8).astype(int)
    g = g[((g >= 0) & (g < 232)).all(1)]
    fine[g[:, 0], g[:, 1]] = True
    part = fine.reshape(29, 8, 29, 8).mean((1, 3))[WALL]
    out.append((part.min() > .5, f'all {WALL.sum()} wall tiles show wood; the barest is {part.min():.0%} covered'))
    p = leaves[0]
    q, uv = points(p)
    keep = painted(uv, tree['tex'][p['tex']])
    q, uv = q[keep], uv[keep]
    hang = (uv[:, 1] > .75) & (uv[:, 0] < 480 / 512)
    out.append((q[~hang, 1].min() >= CLEAR, f'leaves start {q[~hang, 1].min():.2f} tiles up'))
    m = q[hang]
    loose = m[past(m) > .35]
    out.append((loose[:, 1].min() >= CLEAR - .05, f'moss over open ground ends {loose[:, 1].min():.2f} tiles up, over wood {m[:, 1].min():.2f}'))
    seen = []
    for k in range(4):
        s = look.Shot(560, 620, (0, 3.4), 18, 1)
        pieces = look.placed(tree, k)
        near = [np.linalg.norm(a['v'][a['f']].mean(1)[:, [0, 2]], axis=1) < 5.6 for a in pieces[:2]]
        for a, n in zip(pieces, near):
            s.draw(a['v'], a['n'], a['c'], a['f'][n & (a['v'][a['f']].mean(1)[:, 1] < 10)], a['uv'], a['tex'], tree['tex'], 1)
        whole = (s.tag == 1).sum()
        s.draw(pieces[2]['v'], pieces[2]['n'], pieces[2]['c'], pieces[2]['f'], pieces[2]['uv'], pieces[2]['tex'], tree['tex'], 2)
        seen.append((s.tag == 1).sum() / whole)
    out.append((min(seen) > .3, 'trunk in view, four turns: ' + ', '.join(f'{x:.0%}' for x in seen)))
    out.append((True, covered(tree)))
    print(name)
    for ok, text in out:
        print('  ok  ' if ok else '  BAD ', text)
    return all(ok for ok, _ in out)


if __name__ == '__main__':
    sys.exit(0 if all([check(n) for n in (sys.argv[1:] or TREES)]) else 1)
