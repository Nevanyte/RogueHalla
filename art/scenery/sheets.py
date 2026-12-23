"""Draws three sheets per region: the pieces with a fighter from the game camera, and each piece close up.
The third shows pieces 9 and 10 among some of the others.

    python3 art/scenery/sheets.py [frost-1] [frost-2] [holy-1] ... [--draft]
"""
import importlib
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from colours import *
from shape import ease, rgb
from view import Ground, Scene, crag, look


def frost_ground():
    g = Ground('DBE9F6')
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('B9D2EC', ease(.0, .7, big + .35 * mid) * .8).lay('F4E4D6', ease(.05, .75, -big + .3 * mid) * .7).lay('C9DDF0', ease(.1, .6, mid) * .5)
    # the edge of a frozen lake at the front
    d = g.Z - 2.7 - .55 * g.n(8, .42) - .09 * mid - .05 * g.X
    ice = ease(.0, .06, d)
    g.lay('8FB6DC', ease(-.35, .0, d) * .55).lay('4FA5CB', ice).lay(LAKE, ease(.2, 1.6, d + .4 * mid)).lay('7CB9E1', ice * ease(.1, .6, g.n(9, .6)) * .5)
    return g


def holy_ground():
    g = Ground(SAND)
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('D2A766', ease(.0, .7, big + .35 * mid) * .8).lay('F1DCAC', ease(.05, .75, -big + .3 * mid) * .8)
    wave = np.sin((g.Z + .22 * g.X + .7 * mid) * 5)
    g.lay('C2965A', ease(.55, 1., wave) * .30 * ease(-.3, .5, big))
    # a paved court at the front left, half under sand
    d = -(g.Z - 1.75 - .28 * g.X) + .45 * mid + .15 * small
    pave = ease(.08, -.08, d)
    bx, bz = (g.X * .96 - g.Z * .27) / 1.7, (g.Z * .96 + g.X * .27) / 1.2
    row = np.floor(bz)
    u = (bx + .5 * (row % 2)) % 1
    cell = np.sin(np.floor(bx + .5 * (row % 2)) * 12.9 + row * 78.2)
    g.lay('DDD5C4', pave).lay('CBC1AC', pave * ease(-.2, .9, cell) * .6).lay('E9E3D4', pave * ease(.0, .7, mid) * .6)
    edge = np.minimum(np.minimum(u, 1 - u) * 1.7, np.minimum(bz % 1, 1 - bz % 1) * 1.2)
    g.lay('8C8072', pave * ease(.030, .008, edge) * ease(-.5, .3, small + mid) * .75)
    return g


def plague_ground():
    g = Ground('4E6A48')
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('67835D', ease(.0, .7, big + .35 * mid) * .8).lay('38543F', ease(.0, .7, -big + .3 * mid) * .85)
    path = np.abs(g.Z - 1.25 - .35 * np.sin(g.X * .5 + 1.) - .10 * mid)
    g.lay('6D6446', ease(.95, .5, path) * .8).lay('9A8462', ease(.60, .15, path + .15 * small) * .75)
    d = -(g.Z + 1.0 + 2.5 * ease(-.6, 2.4, g.X) - .20 * np.sin(g.X * .8) - .14 * mid - .06 * small)
    d = np.maximum(d, -(np.hypot((g.X + 3.4) / 1.25, g.Z - 3.7) - 1.3 - .16 * mid))
    g.lay('2F5248', ease(-.35, .0, d) * .7).lay('0D4A4D', ease(-.02, .08, d)).lay(WATER, ease(.2, .9, d + .3 * mid)).lay('2C7470', ease(.1, .5, d) * ease(.15, .7, g.n(9, .9)) * .45)
    return g


def fire_ground():
    g = Ground('43566A')
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('33435A', ease(.0, .7, big + .35 * mid) * .85).lay('5A6F80', ease(.05, .75, -big + .3 * mid) * .7).lay('5B4A40', ease(.2, .8, g.n(9, .45)) * .55)
    d = g.Z - 3.0 - .45 * g.n(8, .5) - .12 * mid + .12 * g.X
    g.lay('6B3A2A', ease(-1.3, .0, d) * .55).lay('1F1D24', ease(-.35, -.02, d) * .85).lay('B5481F', ease(-.06, .03, d)).lay(LAVA, ease(.03, .3, d)).lay('FFB45C', ease(.3, .8, d + .5 * mid) * ease(-.2, .5, mid) * .7)
    return g


def sentenced_ground():
    g = Ground('6A583C')
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('7D6A46', ease(-.1, .6, big + .3 * mid) * .8).lay('54442E', ease(.0, .7, -big + .2 * mid) * .7)
    field = ease(-.35, -1.0, g.Z - .25 * mid - .2 * np.sin(g.X * .5))
    g.lay('8C7649', field * .8).lay('9C8553', field * ease(.0, .7, mid + .4 * big) * .6).lay('6E5A39', field * ease(.1, .8, -mid) * .6)
    row = np.sin((g.Z + .30 * big + .05 * mid) * 2 * np.pi / 1.15)
    g.lay('66532F', field * ease(.45, 1., row + .35 * small) * .45)
    path = np.abs(g.Z - 1.75 + .25 * np.sin(g.X * .5))
    g.lay('5A4A36', ease(1.0, .55, path + .10 * mid) * .8).lay('75634A', ease(.55, .1, path + .15 * small + .1 * mid) * .6)
    g.lay('5C4E66', ease(-1.2, .6, g.Z + .3 * mid) * ease(-.1, .8, -big + .3 * mid) * .38)          # the evening lies in the hollows
    g.c = np.clip(g.c * ANSWER['sentenced'], 0, 1)
    return g


def back(region):
    """Rocks behind the pieces that may only stand at a wall."""
    return dict(
        frost=lambda: crag('frost', 3, 4.6, 1.9, 1.3, tones('frost', '6E93BE', high=.5), tones('frost', SNOW, deep=.6, mid=.26), 6),
        holy=lambda: crag('holy', 5, 4.4, 1.8, 1.2, tones('holy', 'CDBFA6', mid=.4), None, 6),
        plague=lambda: crag('plague', 6, 4.4, 1.5, 1.2, tones('plague', '7E9484'), tones('plague', '6FA262'), 6),
        fire=lambda: crag('fire', 7, 4.6, 1.9, 1.3, tones('fire', BASALT, high=.35), None, 6),
        sentenced=lambda: crag('sentenced', 8, 4.2, 1.5, 1.2, rgb('1E1811 392E22 5B4B39 83715A'), None, 6),
    )[region]()


# two sheets per region. at: place of each piece in the scene; man: the fighter; mid: middle of the picture; wide: the piece shown across the full width
SCENES = dict(
    frost=dict(ground=frost_ground, rock=(-1.2, -3.3), at=((-1.7, -1.55, 0), (1.35, 1.0, 0), (2.75, -1.35, 0)), man=(-2.0, 1.0), mid=(.35, -.75), wide=1,
               names=('Figures under snow', 'Low rope and numbers', 'Stool and coat')),
    holy=dict(ground=holy_ground, rock=(3.3, -4.2), at=((-2.2, .1, 0), (2.7, .85, 0), (.75, -1.9, 0)), tag={1: (150, 0)}, man=(.35, 1.05), mid=(.35, -.75), wide=2,
              names=('Mats and sandals', 'Water jars', 'Cloths in the wind')),
    plague=dict(ground=plague_ground, rock=None, at=((-1.7, -2.0, 0), (2.3, -.1, 0), (-1.5, 1.35, 0)), man=(.8, 1.5), mid=(.2, -.75), wide=0,
                names=('Roof and boat', 'Bed under a root', 'Steps and lamp')),
    fire=dict(ground=fire_ground, rock=(-1.4, -3.3), at=((1.9, -.4, -12), (-1.6, .9, 0), (-1.4, -1.9, 0)), man=(.5, .9), mid=(.2, -.75), wide=0,
              names=('Handcart', 'A meal', 'Tally stone and bell')),
    sentenced=dict(ground=sentenced_ground, rock=(-3.9, -3.5), at=((1.15, .95, 0), (2.1, -1.5, 0), (-2.0, -1.75, 0)), man=(-1.6, 1.05), mid=(.2, -.75), wide=0,
                   names=('Iron rail', 'Wheat', 'Headstones')),
)
MORE = dict(
    frost=dict(ground=frost_ground, rock=(-2.0, -4.0), at=((2.55, -2.35, 0), (-2.35, -.20, 0), (.75, 1.60, 0), (2.60, -.35, 0), (-2.2, -2.35, 0)), man=(-3.2, 1.5), mid=(.15, -.85), wide=2,
               names=('Hearth and bowls', 'Things left in line', 'Trodden line', 'Cleared bench', 'Number board')),
    holy=dict(ground=holy_ground, rock=(2.6, -4.6), at=((-2.35, -.35, 0), (-1.3, 1.95, 0), (2.75, -.35, 0), (-2.5, -2.75, 0), (2.3, -2.75, 0)), man=(1.9, 1.9), mid=(.15, -.85), wide=1,
              names=('Straw sun', 'Row of sandals', 'Sundial', 'Well', 'Walking staffs')),
    plague=dict(ground=plague_ground, rock=None, at=((-2.45, -2.55, 0), (-2.9, .35, 0), (2.35, .15, 0), (.7, 2.45, 0), (2.5, -2.35, 0)), man=(-.75, .75), mid=(.15, -.75), wide=3,
                names=('House on old stone', 'Bedside table', 'Blankets', 'Plank walk', 'Front door')),
    fire=dict(ground=fire_ground, rock=(-2.0, -4.0), at=((1.6, 1.55, 0), (2.7, -2.45, 0), (2.4, -.55, 0), (-2.5, -2.05, 0), (-2.5, -.10, 0)), man=(-1.7, 1.75), mid=(.15, -.75), wide=2,
              names=('Spades', 'Slag heap', 'Ramp', 'Lanterns', 'Bench and barrel')),
    sentenced=dict(ground=sentenced_ground, rock=(-4.2, -4.4), at=((-1.9, -2.6, 0), (2.4, -2.4, 0), (.6, 1.8, 0), (2.65, -.35, 0), (-2.0, -.35, 0)), man=(-3.0, 1.75), mid=(.15, -.75), wide=2,
                   names=('Coat on a stake', 'Sheaves', 'Cart tracks', 'Tally sticks', 'Plough')),
)
# the third picture of a region: pieces 9 and 10 among some of the others. near: (number of the piece, x, z, yaw)
TOGETHER = dict(
    frost=dict(ground=frost_ground, at=((-1.75, -2.35, 0), (2.25, -.75, 0)), near=((1, 2.6, -3.3, 0), (4, -2.35, .35, 0), (6, 1.0, 1.55, 0)), man=(-.45, .55), mid=(.15, -.85),
               names=('House under snow', 'Snow-block shelter')),
    holy=dict(ground=holy_ground, at=((1.35, .85, 0), (-1.75, -2.35, 0)), near=((5, -2.2, .15, 0), (2, 2.7, -2.3, 0)), man=(-3.1, 1.9), mid=(.15, -.75),
              names=('Mosaic floor', 'Marble gate')),
    plague=dict(ground=plague_ground, at=((2.15, .55, 0), (1.55, -3.0, 0)), near=((4, -2.45, -2.45, 0), (7, -1.75, 2.35, 0), (5, -2.9, .45, 0)), man=(-.75, .55), mid=(.15, -.75),
                names=('Floor over floor', 'Chimney tops')),
    fire=dict(ground=fire_ground, at=((-1.75, -2.2, 0), (2.3, -.35, 0)), near=((5, 2.6, -2.75, 0), (4, -1.7, 1.15, 0), (2, .75, 1.55, 0)), man=(-.25, .35), mid=(.15, -.75),
              names=('Stone hut', 'Forge and bellows')),
    sentenced=dict(ground=sentenced_ground, at=((1.75, .75, 0), (-1.75, -2.15, 0)), near=((5, 2.0, -1.5, 0), (2, 1.6, -3.6, 0), (6, -1.9, 1.75, 0)), man=(-1.05, .30), mid=(.15, -.85),
                   names=('Scale', 'Empty barn')),
)
FONT = lambda s: ImageFont.load_default(s)


def badge(im, x, y, text, s=30):
    d = ImageDraw.Draw(im, 'RGBA')
    f = FONT(s)
    x0, y0, x1, y1 = d.textbbox((x, y), text, font=f)
    d.rounded_rectangle((x0 - 14, y0 - 10, x1 + 14, y1 + 10), 10, (250, 247, 238, 232))
    d.text((x, y), text, font=f, fill=(34, 30, 40, 255))


def framed(p, x, z, yaw, wide, high, most=330):
    """Middle and scale that show one piece whole."""
    from shape import turned
    w = p.mesh[0] @ turned(yaw).T + [x, 0, z]
    u = w @ look.UP
    ppu = min(wide * .88 / np.ptp(w[:, 0]), (high - 110) / np.ptp(u), most)
    return ((w[:, 0].min() + w[:, 0].max()) / 2, ((u.min() + u.max()) / 2 + 24 / ppu) / look.UP[2]), ppu, w, u


def sheet(region, part=1, draft=False):
    s = (SCENES, MORE, TOGETHER)[part - 1][region]
    count, first = len(s['at']), (0, 3, 8)[part - 1]
    makers = importlib.import_module(region).PIECES
    pieces = [fn() for fn in makers[first:first + count]]
    ground = s['ground']()
    sc = Scene(region, ground)
    if s.get('rock'):
        sc.put(back(region), *s['rock'])
    for p, (x, z, yaw) in zip(pieces, s['at']):
        sc.put(p, x, z, yaw)
    for k, x, z, yaw in s.get('near', ()):
        sc.put(makers[k - 1](), x, z, yaw)
    sc.fighter(*s['man'])
    ss, G = 1 if draft else 2, 10
    P, top = ((126, 1000), (116, 1120), (126, 940))[part - 1]
    wide = 'wide' in s          # one piece across the full width, the others in pairs
    rows = (count - wide) // 2
    out = Image.new('RGB', (1200, top + (G + 520) * wide + (G + 540) * rows), (250, 247, 238))
    out.paste(sc.shot(1200, top, s['mid'], P, ss), (0, 0))
    half = 0
    for i, (p, (x, z, yaw)) in enumerate(zip(pieces, s['at'])):
        if i == s.get('wide'):
            bx, by, bw, bh = 0, top + G, 1200, 520
        else:
            bx, by, bw, bh = 605 * (half % 2), top + G + (520 + G) * wide + (540 + G) * (half // 2), 595, 540
            half += 1
        c, ppu, w, u = framed(p, x, z, yaw, bw, bh)
        near = Scene(region, ground)
        near.things = sc.things[:-len(look.fighter(0, 0))]
        out.paste(near.shot(bw, bh, c, ppu, ss), (bx, by))
        badge(out, bx + 28, by + 24, f'{first + i + 1}  {s["names"][i]}', 36)
        dx, dy = s.get('tag', {}).get(i, (0, 0))
        px, py = dx + 600 + (w[:, 0].min() - s['mid'][0]) * P, dy + top / 2 - (u.max() - s['mid'][1] * look.UP[2]) * P
        badge(out, max(24, px - 10), max(24, py - 44), str(first + i + 1), 36)
    return out


if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a[0] != '-'] or [f'{r}-{k}' for r in SCENES for k in (1, 2, 3)]
    for n in names:
        region, part = n.split('-')
        im = sheet(region, int(part), '--draft' in sys.argv)
        folder = HERE / 'sheets'
        folder.mkdir(exist_ok=True)
        im.save(folder / f'{n}.webp', quality=90, method=6)
        if os.environ.get('SHEETS_PNG'):        # a second copy for looking at
            im.save(Path(os.environ['SHEETS_PNG']) / f'{n}.png')
        print(n, im.size)
