"""One sheet for a building: each design with its roof on and with the roof at 20 percent, and today's building under it."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from multiprocessing import get_context
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from PIL import Image

from view import Scene, label, load, save, today

BACK = (238, 236, 228)
# region, game name, turn that brings a door to the front, fighter tiles (outside, inside), path, picture centre y, tallest point
SITES = dict(
    forge=('fire', 'Forge', 2, (-3.2, 5.6), (2., -1.5), ((( .5, 3, 1.0), (.2, 16, 1.3)), ((-4, -1.5, 1.), (-16, -2, 1.3)))),
    guardhouse=('sentenced', 'GuardHouse', 2, (-2.8, 5.4), (1.5, -.6), (((0, 3, 1.), (0, 16, 1.3)), ((-3.5, -1.5, 1.), (-16, -2.4, 1.2)))),
    burrow=('plague', 'Burrow', 1, (-3.4, 6.2), (1.2, -.6), (((.5, 4, 1.), (.2, 16, 1.2)), ((.5, -4, 1.), (.5, -16, 1.2)))),
    watchtower=('frost', 'Watchtower', 0, (-3.2, 5.4), (1.4, -.4), (((0, 3, 1.), (.4, 16, 1.2)), ((0, -3, 1.), (0, -16, 1.2)))),
    shrine=('holy', 'Shrine', 0, (-3.4, 5.4), (1.6, -1.2), (((0, 3, 1.5), (0, 16, 1.7)),)))


def one(job):
    """One picture. job: (glb path or name of today's building, site, size, ppu, lift, roof, supersampling, turn, mirrored)."""
    what, site, size, ppu, lift, roof, ss, k, flip = job
    region, _, turn, out, inn, path = SITES[site]
    model = load(what) if str(what).endswith('.glb') else today(what)
    return Scene(model, region, turn if k is None else k, flip, [out if roof == 1 else inn], path).picture(*size, (0, lift), ppu, roof, ss)


def many(jobs):
    """Several pictures at once, each on its own core."""
    os.environ['NUMBA_NUM_THREADS'] = '1'
    with ProcessPoolExecutor(min(4, len(jobs)), mp_context=get_context('spawn')) as pool:
        return list(pool.map(one, jobs))


def shots(glb, site, size, ppu, lift, ss=2, k=None, flip=False):
    return many([(glb, site, size, ppu, lift, r, ss, k, flip) for r in (1., .2)])


def sheet(site, designs, path, ppu=72, size=(1000, 960), lift=1.2, small=(1000, 640), quick=False):
    """designs: (title, glb path)."""
    ss = 1 if quick else 2
    gap = 14
    jobs = [(glb, site, size, ppu, lift, r, ss, None, False) for _, glb in designs for r in (1., .2)]
    jobs += [(SITES[site][1], site, small, ppu * .8, .2, r, ss, None, False) for r in (1., .2)]
    im = many(jobs)
    names = [t for title, _ in designs for t in (title, 'Roof at 20%')] + ['Today', 'Today, roof at 20%']
    im = [label(i, t, 34 if '20%' in t else 46) for i, t in zip(im, names)]
    if len(designs) == 2:                                   # siblings next to each other, first with the roof on
        im[1], im[2] = im[2], im[1]
    rows = list(zip(im[::2], im[1::2]))
    w = 2 * size[0] + 3 * gap
    out = Image.new('RGB', (w, sum(r[0].height for r in rows) + gap * (len(rows) + 1)), BACK)
    y = gap
    for a, b in rows:
        out.paste(a, (gap, y))
        out.paste(b, (2 * gap + size[0], y))
        y += a.height + gap
    save(out, path, 86)
    return out
