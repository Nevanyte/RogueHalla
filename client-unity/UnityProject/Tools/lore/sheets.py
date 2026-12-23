#!/usr/bin/env python3
"""Before-and-after sheets.   sheets.py archivists OUT | choice OUT | palette OUT | poses OUT | traders OUT [NAME...]"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(Path(__file__).resolve().parent))
import archivists as A
import look
import sculpt_bank as sb

ORDER = ["Frost", "Holy", "Plague", "Fire", "Sentenced"]
PAPER, WORD = (250, 247, 240), (32, 30, 36)


def font(size, bold=True):
    for p in (f"/usr/share/fonts/opentype/inter/Inter-{'SemiBold' if bold else 'Regular'}.otf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"):
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default(size)


def tag(im, text, size=26, at=(12, 10)):
    d = ImageDraw.Draw(im, "RGBA")
    f = font(size)
    x0, y0, x1, y1 = d.textbbox((at[0] + 10, at[1] + 5), text, font=f)
    d.rounded_rectangle((at[0], at[1], x1 + 10, y1 + 8), 9, fill=(250, 247, 240, 225))
    d.text((at[0] + 10, at[1] + 5), text, font=f, fill=WORD)
    return im


def old(name):
    return sb.parse(sb.base_bytes(A.BASE, sb.SCULPT / (name + ".bytes")))


def small(bank, region, w, h, zoom=2, yaw=-20):
    """70 pixels high, as in a match, then simply enlarged."""
    return look.job(bank, region, yaw=yaw, w=w // zoom, h=h // zoom, scale=70 / 1.62, ss=4)


def archivists(out):
    W, H = 440, 560
    jobs = []
    for r in ORDER:
        a, b = old("QuestArchivist_" + r), A.build(r).bank
        jobs += [look.job(a, r, yaw=-20, pitch=26, w=W, h=H, scale=300, ss=2), look.job(b, r, yaw=-20, pitch=26, w=W, h=H, scale=300, ss=2), small(a, r, 280, H // 2), small(b, r, 280, H // 2)]
    im = look.shots(jobs)
    rows = []
    for k, r in enumerate(ORDER):
        a, b, c, d = im[4 * k:4 * k + 4]
        c, d = (tag(q.resize((280, H // 2), Image.BICUBIC), t, 20, (8, 8)) for q, t in ((c, "game size, today"), (d, "game size, new")))
        rows.append(look.row([tag(a, f"{r}, today"), tag(b, f"{r}, new"), look.col([c, d], 4, PAPER)], 4, PAPER))
    look.col(rows, 10, PAPER).save(out, quality=90)


def choice(out):
    W, H = 380, 470
    jobs = [look.job(A.build(r, way, world=False).bank, r, yaw=-20, pitch=26, w=W, h=H, scale=262, ss=2) for r in ORDER for way in (False, True)]
    jobs += [small(A.build(r, way, world=False).bank, r, 200, 200) for r in ORDER for way in (False, True)]
    im = look.shots(jobs)
    rows = []
    for k, r in enumerate(ORDER):
        a, b = im[2 * k], im[2 * k + 1]
        c, d = (q.resize((200, 200), Image.BICUBIC) for q in im[10 + 2 * k:12 + 2 * k])
        left, right = Image.new("RGB", (W + 204, H), PAPER), Image.new("RGB", (W + 204, H), PAPER)
        for side, big, tiny in ((left, a, c), (right, b, d)):
            side.paste(big, (0, 0)); side.paste(tiny, (W + 4, (H - 200) // 2))
        rows.append(look.row([tag(left, "A"), tag(right, "B")], 14, PAPER))
    look.col(rows, 8, PAPER).save(out, quality=90)


def palette(out):
    """Left the first colours, right the same clothes in the palette of the world, which the banks have."""
    W, H, S = 350, 470, 150
    figures = [(r, A.build(r, world=w).bank) for r in ORDER for w in (False, True)]
    im = look.shots([look.job(b, r, yaw=-20, pitch=26, w=W, h=H, scale=262, ss=2) for r, b in figures] + [small(b, r, S, H) for r, b in figures])
    cells = [look.row([tag(im[k], str(1 + k % 2), 34), im[10 + k].resize((S, H), Image.BICUBIC)], 0) for k in range(10)]
    look.col([look.row(cells[k:k + 2], 12, PAPER) for k in range(0, 10, 2)], 8, PAPER).save(out, quality=90)


TRADERS = dict(WanderingVillager=("Wandering villager", "Holy", ORDER), SoulBroker=("Soul broker", "Sentenced", ORDER), Apothecary=("Apothecary", "Plague", ["Plague"]),
               BargainHag=("Bargain hag", "Fire", ORDER), CoatScout=("Coat scout", "Frost", ORDER))


def traders(out, *names):
    """Today and new: large on one ground, below at game size on every ground where the figure stands."""
    import traders as T
    W, H, S, GAP = 470, 620, 186, 4
    jobs = []
    for n in names or TRADERS:
        _, ground, all_grounds = TRADERS[n]
        pair = old(n), T.build(n).bank
        jobs += [look.job(b, ground, yaw=19, pitch=26, w=W, h=H, scale=325, focus=(0, .85, 0), ss=2) for b in pair]
        jobs += [small(b, g, S, S, yaw=19) for b in pair for g in all_grounds]
    im, rows = iter(look.shots(jobs)), []
    for n in names or TRADERS:
        name, _, all_grounds = TRADERS[n]
        large = look.row([tag(next(im), f"{name}, today"), tag(next(im), f"{name}, new")], GAP, PAPER)
        strips = [look.row([next(im).resize((S, S), Image.BICUBIC) for _ in all_grounds], GAP, PAPER) for _ in range(2)]
        for strip, text in zip(strips, ("game size, today", "game size, new")):
            tag(strip, text, 18, (6, 4))
        rows.append(look.col([large, *strips] if len(all_grounds) > 1 else [large, look.row(strips, GAP, PAPER)], GAP, PAPER))
    look.col(rows, 20, PAPER).save(out, quality=90)


def poses(out):
    jobs = []
    for r in ORDER:
        b = A.build(r).bank
        jobs += [look.job(b, r, yaw=-20, pitch=26, w=230, h=300, scale=150, clip=c, at=t, focus=(0, .75, .1), ss=2) for c, t in (("Idle", .5), ("Offer", .45), ("Receive", .5), ("Return", .45), ("Turn", .5), ("Walk", .25), ("Walk", .75))]
    im = look.shots(jobs)
    look.col([look.row(im[7 * k:7 * k + 7]) for k in range(5)]).save(out)


if __name__ == "__main__":
    globals()[sys.argv[1]](*sys.argv[2:])
