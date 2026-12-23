"""Builds every piece and writes one .glb per region into models/, then reads the files back and checks them.

    python3 art/scenery/build.py [frost] [holy] [plague] [fire] [sentenced] [--check]

--check only reads the files that are there.
"""
import importlib
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE / 'kit')]
os.environ.setdefault('NUMBA_NUM_THREADS', '1')
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import glb
from shape import KNEE

REGIONS = ('frost', 'holy', 'plague', 'fire', 'sentenced')
FEW, MANY = 100, 1500


def build(job):
    region, i = job
    return importlib.import_module(region).PIECES[i]()


def faults(tall, v, n, c, f):
    """What is wrong with a piece, in words. Empty when it is fine."""
    out = []
    if not FEW <= len(f) <= MANY:
        out.append(f'{len(f)} triangles')
    if not all(np.isfinite(a).all() for a in (v, n, c)):
        out.append('a number is missing')
    if f.max() >= len(v):
        out.append('a triangle points past the end')
    if v[:, 1].max() > KNEE + .005 and not tall:
        out.append(f'{v[:, 1].max():.2f} high, but it stands where people walk')
    if v[:, 1].min() < -.30:
        out.append(f'reaches {-v[:, 1].min():.2f} into the ground')
    if np.abs(np.linalg.norm(n, axis=1) - 1).max() > .01:
        out.append('a normal is not of length one')
    if np.abs(v[:, [0, 2]].max(0) + v[:, [0, 2]].min(0)).max() > 1.6:
        out.append('far off its own middle')
    return out


if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a[0] != '-'] or REGIONS
    folder = HERE / 'models'
    if '--check' not in sys.argv:
        folder.mkdir(exist_ok=True)
        jobs = [(r, i) for r in names for i in range(len(importlib.import_module(r).PIECES))]
        with ProcessPoolExecutor(os.cpu_count()) as pool:
            done = list(pool.map(build, jobs))
        for r in names:
            glb.write(folder / f'{r}.glb', r.capitalize(), [p for p, job in zip(done, jobs) if job[0] == r])
    bad = 0
    for r in names:
        path = folder / f'{r}.glb'
        pieces = glb.read(path)
        print(f'{path.relative_to(HERE)}: {len(pieces)} pieces, {sum(len(p[5]) for p in pieces)} triangles, {path.stat().st_size // 1024} KB')
        for name, tall, v, n, c, f in pieces:
            wrong, size = faults(tall, v, n, c, f), v.max(0) - v.min(0)
            bad += bool(wrong)
            print(f'  {name:<18}{len(f):>5} triangles  {size[0]:.2f} x {size[2]:.2f}, {v[:, 1].max():.2f} high{"  at walls only" if tall else ""}{"  WRONG: " + ", ".join(wrong) if wrong else ""}')
        if len({p[0] for p in pieces}) != 8:
            bad += 1
            print('  WRONG: not eight different names')
    sys.exit(bad > 0)
