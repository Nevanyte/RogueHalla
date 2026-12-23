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
    g = Ground(SNOW)
    big, mid, small = g.n(3, .30), g.n(4, .9), g.n(5, 3., 2)
    g.lay('C3DBF1', ease(.0, .7, big + .3 * mid) * .9).lay('FFE6D0', ease(.0, .7, -big + .2 * mid) * .8)
    g.lay('D3E4F4', ease(.2, .7, mid + .2 * small) * .5)
    g.dabs('FFFBF4 BFD8EF D6E7F5', 1500, (.12, .5), 1, None, .42, 25, .5, .22)
    # the edge of a frozen lake at the front
    d = g.Z - 2.5 - .55 * g.n(8, .42) - .09 * mid - .05 * g.X
    ice = ease(.0, .05, d)
    g.lay('FFFBF4', ease(-.22, -.02, d) * .8).lay('9CC3E4', ease(-.05, .0, d))
    g.lay('57B1D2', ice).lay(LAKE, ease(.25, 1.6, d + .3 * mid)).lay('7CB9E1', ice * ease(.15, .6, g.n(9, .8)) * .55)
    g.dabs('A9D9EC 7CC6DE D4EEF6', 240, (.2, .9), 2, ease(.1, .3, d), .35, 12, .25, .07)
    return g


def holy_ground():
    g = Ground(SAND)
    big, mid, small = g.n(3, .30), g.n(4, .9), g.n(5, 3., 2)
    g.lay('D9AF69', ease(.0, .7, big + .3 * mid) * .8).lay('F3DCA6', ease(.05, .8, -big + .2 * mid) * .8)
    wave = np.sin((g.Z * 1.0 + .25 * g.X + .5 * mid) * 9)
    g.lay('F8E5B6', ease(.5, 1., wave) * .35 * ease(-.3, .5, big)).lay('CFA25C', ease(.6, 1., -wave) * .30 * ease(-.3, .5, big))
    g.dabs('FFF0C8 DDB673 EFD08F', 1300, (.12, .5), 1, None, .40, 12, .3, .2)
    # a paved court at the front left, half under sand
    d = -(g.Z - 1.55 - .28 * g.X) + .35 * mid + .12 * small
    pave = ease(.03, -.03, d)
    bx, bz = (g.X * .96 - g.Z * .27) / 1.5, (g.Z * .96 + g.X * .27) / 1.05
    joint = np.minimum(np.abs((bx + .5 * (np.floor(bz) % 2)) % 1 - .5) * 1.5, np.abs(bz % 1 - .5) * 1.05)
    cell = np.sin(np.floor(bx + .5 * (np.floor(bz) % 2) + .5) * 12.9 + np.floor(bz + .5) * 78.2)
    g.lay('EFE8D8', pave).lay('DDD2BE', pave * ease(.0, .8, cell) * .6).lay('F1EBDD', pave * ease(.0, .8, -cell) * .8)
    g.lay('B3A48C', pave * ease(.045, .015, .5 - np.maximum(np.abs((bx + .5 * (np.floor(bz) % 2)) % 1 - .5), np.abs(bz % 1 - .5))) * .8)
    g.lay('C9A469', ease(.16, .0, np.abs(d + .08)) * .35)
    return g


def plague_ground():
    g = Ground(GRASS)
    big, mid, small = g.n(3, .30), g.n(4, .9), g.n(5, 3., 2)
    g.lay('6C9457', ease(.0, .6, big + .3 * mid) * .9).lay('44683F', ease(.05, .7, -big + .2 * mid) * .9).lay('86AD72', ease(.4, .8, mid + .3 * small) * .5)
    g.dabs('7DA365 456B3E 94B878 5F8A50', 1700, (.10, .36), 1, None, .45, 70, .5, .25)
    path = np.abs(g.Z - 1.15 - .35 * np.sin(g.X * .55 + 1.) - .06 * mid)
    g.lay('9C7650', ease(.78, .55, path) * .9).lay(CLAY, ease(.60, .35, path) * .9).lay('CDA67E', ease(.4, .1, path + .3 * small) * .6)
    d = -(g.Z + 3.75 - .22 * np.sin(g.X * .8) - .10 * mid - .06 * small)
    d = np.maximum(d, -(np.hypot((g.X + 3.4) / 1.25, g.Z - 3.6) - 1.3 - .14 * mid))
    g.lay('9DBE80', ease(-.24, -.05, d) * .8).lay('5E8F78', ease(-.03, .02, d)).lay('0F6468', ease(.02, .22, d)).lay(WATER, ease(.2, .9, d + .2 * mid))
    g.dabs('2B7A76 3F8F86 176066', 900, (.10, .55), 3, ease(.15, .4, d), .5, 3, .10, .10)
    return g


def fire_ground():
    g = Ground(SLATE)
    big, mid, small = g.n(3, .30), g.n(4, .9), g.n(5, 3., 2)
    g.lay('455467', ease(.0, .6, big + .3 * mid) * .9).lay('6D7D8D', ease(.05, .7, -big + .2 * mid) * .8).lay('7A6A66', ease(.3, .8, g.n(9, .5)) * .45)
    crack = np.abs(g.n(6, .75, 2) + .15 * small)
    g.lay('3F4F64', ease(.035, .008, crack) * .6 * ease(-.2, .3, g.n(12, .7)))
    g.dabs('7F8F9D 46566A 66778A', 1300, (.10, .4), 1, None, .40, 15, .5, .25)
    d = g.Z - 3.0 - .45 * g.n(8, .5) - .12 * mid + .12 * g.X        # lava far enough away
    g.lay('2A3447', ease(-.55, -.05, d) * .9).lay('B5481F', ease(-.06, .03, d)).lay(LAVA, ease(.03, .22, d)).lay('FFC068', ease(.3, .7, d + .5 * mid) * ease(-.2, .5, small + mid) * .8)
    return g


def sentenced_ground():
    g = Ground(FIELD)
    big, mid, small = g.n(3, .30), g.n(4, .9), g.n(5, 3., 2)
    g.lay('7F7552', ease(.0, .6, big + .3 * mid) * .9).lay('5B5648', ease(.05, .7, -big + .2 * mid) * .8)
    g.dabs('8A8060 625C48 958A62 565144', 1900, (.10, .30), 1, None, .42, 78, .4, .22)
    path = np.abs(g.Z - 1.25 + .22 * np.sin(g.X * .6))
    field = ease(-.55, -.80, g.Z - .10 * mid - .15 * np.sin(g.X * .8))
    row = np.sin((g.Z + .09 * mid + .04 * small) * 2 * np.pi / .52)
    g.lay('9C8A58', field * .9).lay('B09C62', field * ease(.0, .9, row + .8 * small + .5 * mid) * .45).lay('83754E', field * ease(.2, 1., -row + .6 * small - .5 * mid) * .55)
    g.dabs('BFAE78 8A7A50 CBBB86 7C7050', 2600, (.06, .20), 2, field, .5, 84, .3, .18)
    g.lay('62635F', ease(.80, .62, path + .06 * small) * .85).lay('85857F', ease(.66, .45, path + .08 * mid)).lay('94938B', ease(.0, .7, big + .4 * small) * ease(.60, .40, path) * .6)
    g.dabs('8F8F88 74756F 9D9C94', 500, (.08, .30), 4, ease(.6, .4, path), .4, 5, .3, .25)
    g.c = np.clip(g.c * ANSWER['sentenced'], 0, 1)
    return g


def back(region):
    """Rocks behind the pieces that may only stand at a wall."""
    return dict(
        frost=lambda: crag('frost', 3, 4.6, 1.9, 1.3, tones('frost', '6E93BE', high=.5), tones('frost', SNOW, deep=.6, mid=.26), 6),
        holy=lambda: crag('holy', 5, 4.4, 1.8, 1.2, tones('holy', WALL_H, mid=.4), None, 6),
        plague=lambda: crag('plague', 6, 4.4, 1.5, 1.2, tones('plague', '7E9484'), tones('plague', '6FA262'), 6),
        fire=lambda: crag('fire', 7, 4.6, 1.9, 1.3, tones('fire', BASALT, high=.35), None, 6),
        sentenced=lambda: crag('sentenced', 8, 4.2, 1.5, 1.2, tones('sentenced', WALL_S, high=.4), None, 6),
    )[region]()


# piece number -> place in the scene; the fighter; middle of the picture; close-ups: middle and how near
SCENES = dict(
    frost=dict(ground=frost_ground, rock=(-1.2, -3.3), at=((-1.7, -1.55, 0), (1.35, 1.0, 0), (2.75, -1.35, 0)), man=(-2.0, 1.0), mid=(.35, -.75), wide=1,
               names=('Figures of snow', 'Ropes and numbers', 'A stool with a coat')),
    holy=dict(ground=holy_ground, rock=(2.2, -3.6), at=((-1.9, .1, 0), (2.5, .85, 0), (1.9, -2.0, 0)), man=(.25, .9), mid=(.35, -.75), wide=2,
              names=('Mats and sandals', 'Water jars', 'Cloth and a twig sun')),
    plague=dict(ground=plague_ground, rock=None, at=((-1.5, -1.9, 0), (2.3, .2, 0), (-1.5, 1.2, 0)), man=(.6, 1.2), mid=(.2, -.75), wide=0,
                names=('A roof with a boat', 'A bed between roots', 'Doorsteps')),
    fire=dict(ground=fire_ground, rock=(-1.4, -3.3), at=((1.9, -.4, -12), (-1.6, .9, 0), (-1.4, -1.9, 0)), man=(.5, .9), mid=(.2, -.75), wide=0,
              names=('Handcart', 'Lunch', 'Tally stone and bell')),
    sentenced=dict(ground=sentenced_ground, rock=None, at=((.75, .50, 0), (2.05, -2.0, 0), (-2.0, -1.9, 0)), man=(-2.3, 1.15), mid=(.2, -.75), wide=0,
                   names=('Low fence', 'Harvest', 'Headstones')),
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
        px, py = 600 + (w[:, 0].min() - s['mid'][0]) * P, 500 - (u.max() - s['mid'][1] * look.UP[2]) * P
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
