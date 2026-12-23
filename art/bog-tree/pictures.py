"""Draws every picture of the bog trees from the finished GLB files, with the camera of the game.

    python3 art/bog-tree/pictures.py [split] [lean] [banyan] [three] [ideas]     (no names: all of them)
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
from PIL import Image

from look import grid, label, load, save, shot

NAMES = dict(split='1  The Split King', lean='2  The Leaning Giant', banyan='3  The Banyan Court', cypress='4  The Drowned Cathedral', mangrove='5  The Tree on Stilts')
UNDER = dict(split=(7, 0), lean=(7, 3), banyan=(7, 2))    # a tile where only leaves hide the fighter


def find(name):
    return load(next(p for p in (HERE / name / f'{name}.glb', HERE / 'ideas' / name / f'{name}.glb') if p.exists()))


def one(name):
    t, d = find(name), HERE / name
    save(label(shot(t, (1300, 1560), (0, 4.4), 43, men=[(3, 9.6)]), NAMES[name]), d / f'{name}-1-game.webp')
    save(label(shot(t, (1400, 1120), (0, -.6), 88, men=[(2.3, 8.3)]), 'Trunk and roots'), d / f'{name}-2-trunk.webp')
    pair = [label(shot(t, (760, 900), (0, 1.9), 30, men=[UNDER[name]], veil=v), s) for v, s in ((None, 'Fighter behind the leaves'), (.25, 'Crown at 25%'))]
    save(grid(pair, 2), d / f'{name}-3-see-through.webp')
    turns = [label(shot(t, (620, 760), (0, 5.2), 20, k=k, flip=f, ss=2), f'Turn {k + 1}' + (' mirrored' if f else ''), 26) for k in range(4) for f in (0, 1)]
    save(grid(turns, 2), d / f'{name}-4-turns.webp')


def three():
    save(grid([label(shot(find(n), (800, 1000), (0, 4.4), 27, men=[(3, 9.6)]), NAMES[n], 34) for n in ('split', 'lean', 'banyan')], 3), HERE / 'three.webp')


def ideas():
    save(grid([label(shot(find(n), (640, 800), (0, 4.4), 21.5, men=[(3, 9.6)], ss=2), NAMES[n], 27) for n in NAMES], 5), HERE / 'ideas' / 'five-ideas.webp')


if __name__ == '__main__':
    for n in sys.argv[1:] or ('split', 'lean', 'banyan', 'three', 'ideas'):
        dict(three=three, ideas=ideas).get(n, lambda: one(n))()
