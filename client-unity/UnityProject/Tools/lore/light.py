#!/usr/bin/env python3
"""Simulates the healing ground light (terrain kind 7) before and after its dark gold ring.

The default 3D ground is a numpy port of the `wB.r` block of Relief/Landscape.shader with GroundEdges.Terrain's
coverage and the real paint sheets of WashBook.bytes; the classic flat ground is a port of RegionGround.shader and
BakeTerrain. Neither is the shader: sun and lamps are taken as 1, the floor is a flat colour, there is no post
processing, and the shore wander uses a stand-in noise.
Usage: python3 client-unity/UnityProject/Tools/lore/light.py
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb  # noqa: E402

OUT = sb.UNITY.parents[1] / "docs/art/lore-redesign/light-before-after.png"
PALETTE = sb.UNITY / "Assets/Scripts/View/Regions/RegionPaletteGenerated.cs"
TEXELS, TIME, GW, GH = 4, 1.3, 7, 6


def palette():
    text = PALETTE.read_text().split("Color32[][] Srgb", 1)[1]
    rows = [np.array(c, float) / 255 for c in re.findall(r"new Color32\((\d+), (\d+), (\d+), 255\)", text)]
    return np.array(rows).reshape(7, 7, 3)


PAL = palette()
S = lambda region, slot: PAL[region, slot]
lin = lambda c: sb.srgb_to_linear(np.asarray(c) * 255)
mix = lambda a, b, k: a + (b - a) * k
hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255
# RegionThemes.BuildTerrain, TerrainKind.Light and TerrainKind.Lava
DEEP, LIGHT, GLOW = lin(mix(S(5, 2), S(5, 0), .35)), lin(mix(S(5, 0), S(5, 3), .5)), lin(S(5, 3)) * .9
LAVA_CRUST, LAVA_HOT, LAVA_GLOW = lin(mix(S(1, 1), S(1, 5), .55)), lin(mix(S(1, 2), np.ones(3), .30)), lin(S(1, 2)) * 2
RIM = lin(hexc("C98A12"))
stone = mix(S(5, 0), S(5, 3), .42)
TEMPLE = mix(stone, np.full(3, stone @ [.3, .59, .11]), .40)  # TempleStyle.Stone


def fract(x):
    return x - np.floor(x)


def h21(x, y):
    x, y = fract(x * 123.34), fract(y * 456.21)
    d = x * (x + 45.32) + y * (y + 45.32)
    return fract((x + d) * (y + d))


def vnoise(x, y):
    ix, iy, fx, fy = np.floor(x), np.floor(y), fract(x), fract(y)
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    return mix(mix(h21(ix, iy), h21(ix + 1, iy), fx), mix(h21(ix, iy + 1), h21(ix + 1, iy + 1), fx), fy)


def fbm(x, y):
    return (vnoise(x, y) * .5 + vnoise(x * 2.03 + 11.7, y * 2.03 + 11.7) * .28 +
            vnoise(x * 4.1 + 3.3, y * 4.1 + 3.3) * .15 + vnoise(x * 8.3 + 5.1, y * 8.3 + 5.1) * .07)


def smooth(a, b, x):
    k = np.clip((x - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


def coverage(tiles):
    """BakeTerrain: 4 texels a tile, box radius 2, two passes, clamped edges, bytes."""
    c = np.repeat(np.repeat(tiles.astype(float), TEXELS, 0), TEXELS, 1)
    for _ in range(2):
        for axis in (1, 0):
            pad = np.pad(c, [(2, 2) if a == axis else (0, 0) for a in (0, 1)], mode="edge")
            c = sum(np.take(pad, range(i, i + c.shape[axis]), axis) for i in range(5)) / 5
    return np.floor(np.clip(c, 0, 1) * 255 + .5) / 255


def bilinear(tex, x, y):
    u, v = x * TEXELS - .5, y * TEXELS - .5
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    fx, fy = u - i, v - j
    at = lambda a, b: tex[np.clip(b, 0, tex.shape[0] - 1), np.clip(a, 0, tex.shape[1] - 1)]
    return mix(mix(at(i, j), at(i + 1, j), fx), mix(at(i, j + 1), at(i + 1, j + 1), fx), fy)


def render(floor, ring, temple=0.0, px=72, lava=False):
    """A patch four tiles by three with one corner tile missing, on a floor of sRGB colour `floor`."""
    tiles = np.zeros((GH + 6, GW + 6))
    tiles[4:7, 4:8] = 1
    tiles[4, 7] = 0
    y, x = np.mgrid[0:GH * px, 0:GW * px] / px + .5 / px
    y, x = y + 2.5, x + 2.5
    base = lin(floor) * (1 + .06 * (fbm(x * 3, y * 3) - .5))[..., None]
    if temple:  # a plain inlaid line, to show what stays see-through
        line = (np.abs(fract(x) - .5) < .035) | (np.abs(fract(y) - .5) < .035)
        base = np.where(line[..., None], base * .72, base)
    s = bilinear(coverage(tiles), x, y) + (fbm(x * 1.7 + 3.1, y * 1.7 + 3.1) - .5) * .30
    m = smooth(.34, .46, s)
    inner = np.clip((s - .5) * 2.2, 0, 1)
    rim = np.zeros_like(s)
    if lava:  # only the two lava colours, not InkLavaSurface
        hot = smooth(.52, .68, fbm(x * 2.2, y * 2.2) + .12 * inner)[..., None]
        tc, te = mix(LAVA_CRUST, LAVA_HOT * .8, hot), LAVA_GLOW * hot * .25
    else:
        pulse = .5 + .5 * np.sin(np.hypot(fract(x) - .5, fract(y) - .5) * 9 - TIME * 1.6)
        tc = mix(LIGHT, DEEP, ((1 - inner) * .4 + (fbm(x * 1.3, y * 1.3) - .5) * .3)[..., None])
        te = GLOW * ((.30 + .30 * pulse) * (.6 + .4 * inner))[..., None]
        cx, cy = np.floor(x * 3), np.floor(y * 3)
        h = h21(cx, cy)
        sx = fract(x * 3) - .5 - (h - .5) * .5
        sy = fract(y * 3) - .5 - (h21(cx + h + 19.19, cy + h + 19.19) - .5) * .5
        spark = (h21(cx + 7, cy + 7) >= .55) * smooth(.16, 0, np.hypot(sx, sy)) * (.5 + .5 * np.sin(TIME * 2.4 + h * 30))
        te = te + GLOW * (spark * 1.1)[..., None]
        if ring:
            rim = 1 - smooth(.20, .42, inner)
            tc = mix(tc, RIM, rim[..., None])
            te = te * (1 - rim)[..., None]
    if not lava:
        m = m * mix(1.0, mix(.5, .95, rim) if ring else .5, temple)
    col = mix(base, tc, m[..., None])
    return Image.fromarray(np.round(sb.linear_to_srgb(col + te * m[..., None])).astype(np.uint8))


def font(size):
    try:
        return ImageFont.truetype("DejaVuSans.ttf", size)
    except OSError:
        return ImageFont.load_default(size)



# ---- the default 3D ground: Relief/Landscape.shader ------------------------------------------------------------

WASH = sb.UNITY / "Assets/Resources/Relief/WashBook.bytes"
_book = np.memmap(WASH, np.uint8, "r", offset=12)
SIDE = int(np.frombuffer(WASH.read_bytes()[4:8], np.int32)[0])


def sheets(layer):
    """One paint sheet and its mips, rgb in linear light."""
    a = np.array(_book[layer * SIDE * SIDE * 4:(layer + 1) * SIDE * SIDE * 4], float).reshape(SIDE, SIDE, 4) / 255
    a[..., :3] = lin(a[..., :3])
    mips = [a]
    while mips[-1].shape[0] > 4:
        a = mips[-1]
        mips.append((a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4)
    return mips


PAINT = {k: sheets(k) for k in (3, 9, 12)}


def ink(layer, u, v, level):
    def tap(n):
        a = PAINT[layer][n]
        side = a.shape[0]
        x, y = u * side - .5, v * side - .5
        i, j = np.floor(x).astype(int), np.floor(y).astype(int)
        fx, fy = (x - i)[..., None], (y - j)[..., None]
        at = lambda p, q: a[q % side, p % side]
        return mix(mix(at(i, j), at(i + 1, j), fx), mix(at(i, j + 1), at(i + 1, j + 1), fx), fy)
    level = min(max(level, 0), len(PAINT[layer]) - 1.001)
    return mix(tap(int(level)), tap(int(level) + 1), level % 1)


def turn(x, y, c, s):
    return x * c - y * s, x * s + y * c


def cover_3d(tiles):
    """GroundEdges.Terrain for light alone: 4 texels a tile, threshold .5, shores pushed by a wandering noise."""
    h, w = tiles.shape
    y, x = (np.mgrid[0:h * 4, 0:w * 4] + .5) / 4
    wave = lambda a, b, seed: vnoise(a + seed, b + seed * .37) - .5
    push = [wave(x * .37, y * .37, k) * .78 + wave(x * 1.15, y * 1.15, k + 12) * .44 for k in (211, 227)]
    long = np.maximum(np.hypot(*push) / .28, 1)
    x, y = x + push[0] / long, y + push[1] / long
    cx, cy = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - cx - .5, y - cy - .5
    bell = lambda at, step: .75 - at * at if step == 0 else .5 * (.5 + step * at) ** 2
    share = 0
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            near = np.maximum(0, 1 - np.abs(fx - i)) * np.maximum(0, 1 - np.abs(fy - j))
            own = tiles[np.clip(cy + j, 0, h - 1), np.clip(cx + i, 0, w - 1)]
            share = share + own * (.5 * near + .5 * bell(fx, i) * bell(fy, j))
    return np.round(np.clip(.40 + 1.3 * (share - .5), 0, 1) * 255) / 255


def patch(lone=False):
    tiles = np.zeros((11, 11))
    if lone:
        tiles[5, 5] = 1
    else:
        tiles[4:7, 4:7] = 1
    return tiles


def render_3d(floor, mode, px=70, lone=False, view=5.0):
    """mode: before, after or option (pale gold in the middle, a picture only). A 3 by 3 patch, as the maps place them."""
    n = int(round(view * px))
    y, x = (np.mgrid[0:n, 0:n] + .5) / px + 5.5 - view / 2
    level = float(np.log2(max(.06, 51.2 / px)))
    grain = ink(12, x * .152, y * .152, level + .53)
    lx, ly = turn(x, y, .835, .55)
    ribbon = ink(3, lx * .055, ly * .055, level - .65)
    bristle = (grain[..., 0] - .77) * .42
    shift_x = (ribbon[..., 3] - .42) * .9 + bristle * .38
    shift_y = (grain[..., 3] - .87) * .9 - bristle * .38
    air_y = np.cos(y * .38 + x * .25 + 1.6 * np.sin(x * .22))
    feather = np.clip(.52 + 2.1 * bristle + .24 * (ribbon[..., 3] - .38), 0, 1)
    tooth = np.clip(.064 * bristle + .071 * (ribbon[..., 3] - .4) + .045 * (feather - .5) + .024 * air_y, -.066, .066)
    sanct = bilinear(cover_3d(patch(lone)), x + tooth, y + .57 * tooth + .065 * bristle)
    col = np.broadcast_to(lin(floor), x.shape + (3,)).copy()
    u, v = turn(x + shift_x * .27, y + shift_y * .27, .9816, -.1908)
    blue = ink(9, u * .1429, v * .1429, level + .47)[..., :3]
    pool = np.array([.073, .457, .43])
    teal = mix(pool, blue, (.76 / (1 + .26 * blue.max(-1)))[..., None])  # Temper
    pale = np.array([.954, .715, .25]) * (.95 + .13 * feather)[..., None]
    wb = smooth(.12, .68, sanct + tooth)
    if mode == "before":
        light = mix(pale, teal, smooth(.26, .62, sanct + .17 * bristle)[..., None])
        alpha = wb
    else:
        inward = sanct + tooth
        middle = teal if mode == "after" else lin(S(5, 3)) * (.93 + .14 * feather)[..., None]
        light = mix(RIM * (.92 + .15 * feather)[..., None], pale, smooth(.50, .62, inward)[..., None])
        light = mix(light, middle, smooth(.68, .90, inward + .12 * bristle)[..., None])
        alpha = smooth(.13, .31, inward)
    col = mix(col, light, np.where(wb > .001, alpha, 0)[..., None])
    return Image.fromarray(np.round(sb.linear_to_srgb(col)).astype(np.uint8))


def lava_3d(floor, px=70, view=5.0):
    """Only lava's colours from Landscape.shader, in the shape of the same patch."""
    n = int(round(view * px))
    y, x = (np.mgrid[0:n, 0:n] + .5) / px + 5.5 - view / 2
    wobble = (fbm(x * 2, y * 2) - .5) * .12
    alpha = smooth(.12, .68, bilinear(cover_3d(patch()), x, y) + wobble)
    hot = smooth(.47, .60, fbm(x * 1.9 + 4, y * 1.9))
    plate, melt = np.array([.030, .020, .028]), np.array([1.0, .215, .014])
    col = mix(lin(floor), mix(plate, melt, hot[..., None]), alpha[..., None])
    return Image.fromarray(np.round(sb.linear_to_srgb(col)).astype(np.uint8))


def grey(image):
    return image.convert("L").convert("RGB")


def main():
    marble, sand = hexc("F6F2E7"), hexc("E3BE7B")
    W = 1080
    sheet = Image.new("RGB", (W, 3000), (38, 36, 34))
    d = ImageDraw.Draw(sheet)

    def text(y, words, size=26, fill="white", x=10):
        d.text((x, y), words, font=font(size), fill=fill)

    def row(y, images):
        step = (W - 20) // len(images)
        for k, image in enumerate(images):
            sheet.paste(image, (10 + k * step + (step - image.width) // 2, y))
        return y + max(i.height for i in images) + 8

    def heads(y, words):
        step = (W - 20) // len(words)
        for k, word in enumerate(words):
            text(y, word, x=14 + k * step)
        return y + 36

    text(8, "SIMULATION, not the game", 36)
    text(56, "Healing ground light. Flat floors, no sun, lamps or bloom.", fill=(200, 196, 188))
    y = 100
    text(y, "3D ground (what players see), 3 by 3 tiles", 30, (235, 220, 180))
    y += 46
    y = heads(y, ["before", "after", "option: pale middle"])
    for name, floor in (("white marble F6F2E7", marble), ("sand E3BE7B", sand)):
        text(y, name, fill=(235, 220, 180))
        y = row(y + 34, [render_3d(floor, m, px=69) for m in ("before", "after", "option")])
    y = heads(y + 8, ["lava (simplified)", "grey: lava", "grey: after"])
    y = row(y, [lava_3d(marble, 69), grey(lava_3d(marble, 69)), grey(render_3d(marble, "after", px=69))])
    text(y + 8, "game size: before, after, option (marble, then sand)", fill=(235, 220, 180))
    y += 44
    small = [render_3d(f, m, px=32, view=5.25) for f in (marble, sand) for m in ("before", "after", "option")]
    y = row(y, small)
    text(y, "greyscale", fill=(200, 196, 188))
    y = row(y + 34, [grey(i) for i in small])
    text(y + 8, "a lone tile (none in the two captured maps): after", fill=(235, 220, 180))
    y += 44
    y = row(y, [render_3d(marble, "after", px=48, lone=True, view=3), render_3d(sand, "after", px=48, lone=True, view=3)])
    text(y + 12, "Classic flat ground (art=classic only)", 30, (235, 220, 180))
    y += 58
    y = heads(y, ["marble: before", "after", "sand: before", "after"])
    y = row(y, [render(f, r, 0, 36) for f in (marble, sand) for r in (False, True)])
    y = heads(y, ["temple: before", "after", "", ""])
    y = row(y, [render(TEMPLE, r, 1.0, 36) for r in (False, True)] + [Image.new("RGB", (252, 216), (38, 36, 34))] * 2)
    sheet = sheet.crop((0, 0, W, y + 4))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(OUT, optimize=True)
    if OUT.stat().st_size > 1_000_000:
        sheet.quantize(256, dither=Image.Dither.FLOYDSTEINBERG).save(OUT, optimize=True)

    lum = lambda c: float(np.asarray(c) @ [.2126, .7152, .0722])
    ratio = lambda a, b: (max(lum(a), lum(b)) + .05) / (min(lum(a), lum(b)) + .05)
    for name, floor in (("white marble", marble), ("sand", sand)):
        print(f"ring against {name}: {ratio(RIM, lin(floor)):.2f}:1")
    # straight edge of a wide patch: where the ring starts and ends at half strength
    wide = np.zeros((7, 14))
    wide[:, :7] = 1
    xs = np.linspace(4, 10, 6001)
    row_ = cover_3d(wide)
    profile = np.array([bilinear(row_, xs, np.full_like(xs, k + .5)) for k in range(1, 6)])
    widths = [xs[np.argmin(abs(p - .22))] - xs[np.argmin(abs(p - .56))] for p in profile]
    print(f"3D ring width across a straight edge: {np.mean(widths):.2f} tiles")
    print(f"3D cover at the centre of a lone tile: {cover_3d(patch(True))[22, 22]:.2f}")
    print(f"{OUT} {OUT.stat().st_size} bytes {sheet.size}")


if __name__ == "__main__":
    main()
