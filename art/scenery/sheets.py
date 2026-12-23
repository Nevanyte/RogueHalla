"""Draws one sheet per region: three pieces with a fighter from the game camera, and each piece close up.

    python3 art/scenery/sheets.py [frost] [holy] [plague] [fire] [sentenced] [--draft]
"""
import importlib
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

from colours import *
from shape import ease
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
    g = Ground(FIELD)
    big, mid, small = g.n(3, .22), g.n(4, .7), g.n(5, 2.4, 2)
    g.lay('857A55', ease(-.1, .6, big + .3 * mid) * .8).lay('57523F', ease(.0, .7, -big + .2 * mid) * .7)
    field = ease(-.35, -1.0, g.Z - .25 * mid - .2 * np.sin(g.X * .5))
    g.lay('A3925F', field * .85).lay('B7A36B', field * ease(.0, .7, mid + .4 * big) * .7).lay('80734C', field * ease(.1, .8, -mid) * .6)
    row = np.sin((g.Z + .30 * big + .05 * mid) * 2 * np.pi / 1.15)
    g.lay('7A6D48', field * ease(.45, 1., row + .35 * small) * .45)
    path = np.abs(g.Z - 1.75 + .25 * np.sin(g.X * .5))
    g.lay('6B6A66', ease(1.0, .55, path + .10 * mid) * .75).lay('83827E', ease(.55, .1, path + .15 * small + .1 * mid) * .55)
    g.c = np.clip(g.c * ANSWER['sentenced'], 0, 1)
    return g


def back(region):
    """Rocks behind the pieces that may only stand at a wall."""
    return dict(
        frost=lambda: crag('frost', 3, 4.6, 1.9, 1.3, tones('frost', '6E93BE', high=.5), tones('frost', SNOW, deep=.6, mid=.26), 6),
        holy=lambda: crag('holy', 5, 4.4, 1.8, 1.2, tones('holy', 'CDBFA6', mid=.4), None, 6),
        plague=lambda: crag('plague', 6, 4.4, 1.5, 1.2, tones('plague', '7E9484'), tones('plague', '6FA262'), 6),
        fire=lambda: crag('fire', 7, 4.6, 1.9, 1.3, tones('fire', BASALT, high=.35), None, 6),
        sentenced=lambda: crag('sentenced', 8, 4.2, 1.5, 1.2, tones('sentenced', WALL_S, high=.4), None, 6),
    )[region]()


# piece number -> place in the scene; the fighter; middle of the picture; close-ups: middle and how near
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


def sheet(region, draft=False):
    s = SCENES[region]
    pieces = [fn() for fn in importlib.import_module(region).PIECES[:3]]
    for p in pieces:
        print(' ', p.report())
    ground = s['ground']()
    sc = Scene(region, ground)
    if s.get('rock'):
        sc.put(back(region), *s['rock'])
    for p, (x, z, yaw) in zip(pieces, s['at']):
        sc.put(p, x, z, yaw)
    sc.fighter(*s['man'])
    ss = 1 if draft else 2
    P, G = 126, 10
    top = sc.shot(1200, 1000, s['mid'], P, ss)
    out = Image.new('RGB', (1200, 1000 + G + 520 + G + 540), (250, 247, 238))
    out.paste(top, (0, 0))
    wide = s.get('wide', 1)        # the piece that gets the full width
    boxes, half = {}, 0
    for i in range(3):
        if i == wide:
            boxes[i] = (0, 1000 + G, 1200, 520)
        else:
            boxes[i] = (605 * half, 1000 + 2 * G + 520, 595, 540)
            half += 1
    for i, (p, (x, z, yaw)) in enumerate(zip(pieces, s['at'])):
        bx, by, bw, bh = boxes[i]
        c, ppu, _, _ = framed(p, x, z, yaw, bw, bh)
        near = Scene(region, ground)
        near.things = sc.things[:-len(look.fighter(0, 0))]
        out.paste(near.shot(bw, bh, c, ppu, ss), (bx, by))
        badge(out, bx + 28, by + 24, f'{i + 1}  {s["names"][i]}', 36)
        _, _, w, u = framed(p, x, z, yaw, 100, 200)
        dx, dy = s.get('tag', {}).get(i, (0, 0))
        px, py = dx + 600 + (w[:, 0].min() - s['mid'][0]) * P, dy + 500 - (u.max() - s['mid'][1] * look.UP[2]) * P
        badge(out, max(24, px - 10), max(24, py - 44), str(i + 1), 36)
    return out


if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a[0] != '-'] or list(SCENES)
    for n in names:
        im = sheet(n, '--draft' in sys.argv)
        folder = HERE / 'sheets'
        folder.mkdir(exist_ok=True)
        im.save(folder / f'{n}.webp', quality=90, method=6)
        if os.environ.get('SHEETS_PNG'):        # a second copy for looking at
            im.save(Path(os.environ['SHEETS_PNG']) / f'{n}.png')
        print(n, im.size)
