"""Draws every picture of the bog trees from the finished GLB files, with the camera of the game.

    python3 art/bog-tree/pictures.py [split] [lean] [banyan] [gentle] [deep] [twisted] [open] [three] [ideas] [court] [roots]
    (no names: all but the picture sets of gentle, deep and twisted, which are not kept in the repository)
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
from PIL import Image

from look import grid, label, load, save, shot

NAMES = dict(split='1  The Split King', lean='2  The Leaning Giant', banyan='3  The Banyan Court', cypress='4  The Drowned Cathedral', mangrove='5  The Tree on Stilts',
             gentle='Court 2  Gentle lean', deep='Court 3  Deep lean', twisted='Court 4  Twisted', open='Court 5  Open crown')
COURT = ('banyan', 'gentle', 'deep', 'twisted', 'open')
UNDER = dict(split=(7, 0), lean=(7, 3), banyan=(7, 2), gentle=(7, 1), deep=(6, 1), twisted=(7, 5), open=(7, 1))    # a tile where only leaves hide the fighter


def home(name):
    return next(p for p in (HERE / name, HERE / 'court' / name, HERE / 'ideas' / name) if p.exists())


def find(name):
    return load(home(name) / f'{name}.glb')


def one(name):
    t, d = find(name), home(name)
    save(label(shot(t, (1300, 1560), (0, 4.4), 43, men=[(3, 9.6)]), NAMES[name]), d / f'{name}-1-game.webp')
    save(label(shot(t, (1400, 1120), (0, -.6), 88, men=[(2.3, 8.3)]), 'Trunk and roots'), d / f'{name}-2-trunk.webp')
    pair = [label(shot(t, (760, 900), (0, 1.9), 30, men=[UNDER[name]], veil=v), s) for v, s in ((None, 'Fighter behind the leaves'), (.25, 'Crown at 25%'))]
    save(grid(pair, 2), d / f'{name}-3-see-through.webp')
    turns = [label(shot(t, (620, 760), (0, 5.2), 20, k=k, flip=f, ss=2), f'Turn {k + 1}' + (' mirrored' if f else ''), 26) for k in range(4) for f in (0, 1)]
    save(grid(turns, 2), d / f'{name}-4-turns.webp')


def three():
    save(grid([label(shot(find(n), (800, 1000), (0, 4.4), 27, men=[(3, 9.6)]), NAMES[n], 34) for n in ('split', 'lean', 'banyan')], 3), HERE / 'three.webp')


def ideas():
    save(grid([label(shot(find(n), (640, 800), (0, 4.4), 21.5, men=[(3, 9.6)], ss=2), NAMES[n], 27) for n in ('split', 'lean', 'banyan', 'cypress', 'mangrove')], 5), HERE / 'ideas' / 'five-ideas.webp')


def court():
    save(grid([label(shot(find(n), (640, 800), (0, 4.4), 21.5, men=[(3, 9.6)], ss=2), 'Court 1  The original' if n == 'banyan' else NAMES[n], 27) for n in COURT], 5), HERE / 'court' / 'court.webp')


def roots():
    t = find('open')
    spots = ((0, (5.4, -5.6), (3.4, 11.5), 'Front'), (1, (10.4, -3.2), (7.4, 9.2), 'Turn 2'), (3, (-10.6, -2.6), (-7.4, 9.), 'Turn 4'))
    save(grid([label(shot(t, (620, 900), c, 66, k=k, men=[m]), s) for k, c, m, s in spots], 3), home('open') / 'open-5-roots.webp')


if __name__ == '__main__':
    for n in sys.argv[1:] or ('split', 'lean', 'banyan', 'open', 'three', 'ideas', 'court', 'roots'):
        dict(three=three, ideas=ideas, court=court, roots=roots).get(n, lambda: one(n))()
