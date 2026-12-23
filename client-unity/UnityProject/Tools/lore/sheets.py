#!/usr/bin/env python3
"""Before-and-after sheets.   sheets.py archivists OUT [COMMIT WORD] | poses OUT | traders OUT [NAME...] | sentenced OUT [COMMIT WORD] | objects FOLDER | plain OUT | everyone OUT | archer OUT [BEFORE.bytes] | clearer OUT COMMIT NAME... | parcel OUT"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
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


def old(name, rev=A.BASE):
    return sb.parse(sb.base_bytes(rev, sb.SCULPT / (name + ".bytes")))


def small(bank, region, w, h, zoom=2, yaw=-20):
    """70 pixels high, as in a match, then simply enlarged."""
    return look.job(bank, region, yaw=yaw, w=w // zoom, h=h // zoom, scale=70 / 1.62, ss=4)


def archivists(out, before=A.BASE, word="today"):
    """Before and after on their own ground, large and at game size. before: the commit to compare with."""
    W, H = 440, 560
    jobs = []
    for r in ORDER:
        a, b = old("QuestArchivist_" + r, before), A.build(r).bank
        jobs += [look.job(q, r, yaw=-20, pitch=26, w=W, h=H, scale=300, ss=2) for q in (a, b)] + [small(q, r, 280, H // 2) for q in (a, b)]
    im = look.shots(jobs)
    rows = []
    for k, r in enumerate(ORDER):
        a, b, c, d = im[4 * k:4 * k + 4]
        c, d = (tag(q.resize((280, H // 2), Image.BICUBIC), "game size, " + t, 20, (8, 8)) for q, t in ((c, word), (d, "new")))
        rows.append(look.row([tag(a, f"{r}, {word}"), tag(b, f"{r}, new"), look.col([c, d], 4, PAPER)], 4, PAPER))
    look.col(rows, 10, PAPER).save(out, quality=90)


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


SENTENCED = dict(wheat="B39C66", grass="90794A", tiles="7B6448", earth="4A3B2A")


def sentenced(out, before=A.BASE, word="today"):
    """The Sentenced figure on each of its ground colours, seen from the front and from behind."""
    base = look.REGION["Sentenced"][2:]
    look.REGION.update({k: (v, v) + base for k, v in SENTENCED.items()} | {"field": (SENTENCED["wheat"], SENTENCED["earth"]) + base})
    a, b = old("QuestArchivist_Sentenced", before), A.build("Sentenced").bank
    im = look.shots([look.job(q, "field", yaw=y, pitch=26, w=440, h=560, scale=300, ss=2) for q, y in ((a, -20), (b, -20), (b, 150))]
                    + [small(q, g, 330, 280, yaw=y) for g in SENTENCED for q, y in ((a, -20), (b, -20), (a, 160), (b, 160))])
    rows = [look.row([tag(q, t) for q, t in zip(im, ("Sentenced, " + word, "Sentenced, new", "new, from behind"))], 4, PAPER)]
    for k, g in enumerate(SENTENCED):
        rows.append(look.row([tag(q.resize((330, 280), Image.BICUBIC), f"{g}, {t}", 20, (8, 8)) for q, t in zip(im[3 + 4 * k:7 + 4 * k], (word, "new", word, "new"))], 4, PAPER))
    look.col(rows, 6, PAPER).save(out, quality=90)


def objects(folder, rev=None, word="today", name="objects"):
    """Every quest object, one picture for each region: above as it is today, below the new one, each with its size in a match. Then the rewards and the small marks.
    rev: another commit to compare with."""
    import check_things as K
    import fieldform as F
    import things as T
    K.REV = rev or K.REV
    Q, GAP, PER = 330, 5, 4
    folder = Path(folder)
    was = motions_before(K.REV)

    def cell(parts, region):                           # large, and beside it the size it has in a match, enlarged twice
        return [F.job(parts, region, Q, Q, ss=2), F.job(parts, region, Q // 4, Q // 2, scale=F.GAME)]

    def join(a, b):
        return look.row([a, b.resize((Q // 2, Q), Image.BICUBIC)], 0, PAPER)

    for region, names in K.GROUND.items():
        names = names.split()
        jobs = []
        for n in names:
            jobs += cell(F.placed(*F.read(K.before(n + ".bytes")).values(), was[n], .25, before=True), region) + cell(F.placed(*F.read((F.ART / (n + ".bytes")).read_bytes()).values(), T.MOTION[n], .25), region)
        im = F.shots(jobs)
        cells = [look.col([tag(join(*im[4 * k:4 * k + 2]), n.replace("_", " ") + ", " + word, 20, (6, 6)), tag(join(*im[4 * k + 2:4 * k + 4]), "new", 20, (6, 6))], GAP, PAPER) for k, n in enumerate(names)]
        per = 3 if len(cells) in (5, 6) else PER
        look.col([look.row(cells[k:k + per], 14, PAPER) for k in range(0, len(cells), per)], 14, PAPER).save(folder / f"{name}-{region.lower()}.jpg", quality=90, subsampling=0)
    lean = F.READING @ F.euler(14, 0, 0)
    a = F.shots([F.job(F.placed(next(iter(F.read(d).values())), root=lean), "Holy", 290, 290, ss=2) for n in T.AWARD for d in (K.before(n + ".bytes"), (F.ART / (n + ".bytes")).read_bytes())])
    look.row([look.col([tag(a[2 * k], T.AWARD[n][0] + ", " + word, 17, (5, 5)), tag(a[2 * k + 1], "new", 17, (5, 5))], GAP, PAPER) for k, n in enumerate(T.AWARD)], GAP, PAPER).save(folder / f"{name}-rewards.jpg", quality=90, subsampling=0)
    import io
    marks = []
    for im in (Image.open(io.BytesIO(K.before("Illustrations.png"))), Image.open(F.ART / "Illustrations.png")):
        ground = Image.new("RGBA", im.size, (244, 236, 216, 255))
        ground.alpha_composite(im.convert("RGBA"))
        marks.append(ground.convert("RGB").resize((1024, 512), Image.LANCZOS))
    look.row([tag(q, w) for q, w in zip(marks, (word, "new"))], GAP, PAPER).save(folder / f"{name}-marks.jpg", quality=90, subsampling=0)


def motions_before(rev):
    """The motion each object had in that commit."""
    import re
    import subprocess
    code = subprocess.check_output(["git", "show", rev + ":client-unity/UnityProject/Assets/Scripts/Presentation/Fieldwork/QuestCarving.Enamel.cs"], cwd=Path(__file__).parent, text=True)
    return {k: kind for names, kind in re.findall(r'((?:"[a-z_]+"(?:\s+or\s+)?)+)\s*=>\s*Motion\.(\w+)', code) for k in re.findall(r'"([a-z_]+)"', names)}


def poses(out):
    jobs = []
    for r in ORDER:
        b = A.build(r).bank
        jobs += [look.job(b, r, yaw=-20, pitch=26, w=230, h=300, scale=150, clip=c, at=t, focus=(0, .80, .1), ss=2) for c, t in (("Idle", .5), ("Offer", .45), ("Receive", .5), ("Return", .45), ("Turn", .5), ("Walk", .25), ("Walk", .75))]
    im = look.shots(jobs)
    look.col([look.row(im[7 * k:7 * k + 7]) for k in range(5)]).save(out)


def clearer(out, rev, *names):
    """A few objects in three states, large and at game size: in the game today, in that commit, and now."""
    import check_things as K
    import fieldform as F
    import things as T
    base, Q, rows = K.REV, 420, []
    states = [("today", base), ("before", rev), ("new", None)]
    for n in names:
        region, jobs = next(r for r, v in K.GROUND.items() if n in v.split()), []
        for w, r in states:
            K.REV = r or base
            data = K.before(n + ".bytes") if r else (F.ART / (n + ".bytes")).read_bytes()
            parts = F.placed(*F.read(data).values(), motions_before(base)[n] if w == "today" else T.MOTION[n], .25, before=w == "today")
            jobs += [F.job(parts, region, Q, Q, ss=2), F.job(parts, region, Q // 2, Q // 4 + 8, scale=F.GAME)]
        im = F.shots(jobs)
        rows.append(look.row([look.col([tag(im[2 * k], w, 30), im[2 * k + 1].resize((Q, Q // 2 + 16), Image.BICUBIC)], 0, PAPER) for k, (w, _) in enumerate(states)], 6, PAPER))
    look.col(rows, 14, PAPER).convert("RGB").save(out, quality=90, subsampling=0)


def plain(out):
    """The archivist of the ground between the regions: today and new, large from three sides and at game size on both of its grounds."""
    from PIL import Image
    both = sb.parse(sb.base_bytes(A.BASE, sb.SCULPT / "QuestArchivist.bytes")), sb.load(sb.SCULPT / "QuestArchivist.bytes")
    turns = ((-20, 24), (150, 24), (-20, look.GAME))
    im = look.shots([look.job(b, "Coliseum", yaw=y, pitch=p, w=420, h=520, scale=290, focus=(0, .80, 0), ss=2) for b in both for y, p in turns]
                    + [look.job(b, g, yaw=y, w=70, h=80, scale=43, focus=(0, .78, 0), ss=4) for b in both for g in ("Coliseum", "None_") for y in (-20, 35, 160)])
    small = lambda k: look.row([q.resize((210, 240), Image.BICUBIC) for q in im[6 + 6 * k:12 + 6 * k]], 5, PAPER)
    look.col([tag(look.row(im[:3], 6, PAPER), "today", 30), tag(look.row(im[3:6], 6, PAPER), "new", 30), tag(small(0), "game size, today", 20), tag(small(1), "game size, new", 20)], 8, PAPER).convert("RGB").save(out, quality=90, subsampling=0)


def everyone(out):
    """All the people of this set on one picture: six archivists above, five traders and the named archer below, each with the size they have in a match."""
    from PIL import Image
    import archer as B
    who = [(("QuestArchivist_" + r), r) for r in ORDER] + [("QuestArchivist", "Coliseum")] + [(n, "Coliseum") for n in ("WanderingVillager", "BargainHag", "CoatScout", "Apothecary", "SoulBroker")]
    banks = [(sb.load(sb.SCULPT / (n + ".bytes")), g) for n, g in who] + [(sb.load(B.OUT), "Plague")]
    tall = [float(np.ptp(sb.posed(b)[0][np.unique(b.body().tri)][:, 1])) for b, _ in banks]
    im = look.shots([look.job(b, g, yaw=-20, pitch=24, w=330, h=420, scale=370 / max(h, 1.5) * .86, focus=(0, h * .5, 0), ss=2) for (b, g), h in zip(banks, tall)]
                    + [look.job(b, g, yaw=-20, w=110, h=60, scale=43 if h < 2.2 else 26, focus=(0, h * .5, 0), ss=4) for (b, g), h in zip(banks, tall)])
    cells = [look.col([im[k], im[12 + k].resize((330, 180), Image.BICUBIC)], 0, PAPER) for k in range(12)]
    look.col([look.row(cells[:6], 6, PAPER), look.row(cells[6:], 6, PAPER)], 10, PAPER).convert("RGB").save(out, quality=90, subsampling=0)


def archer(out, before=None):
    """The named archer: large, aiming, from behind and at game size. before: a bank of the earlier figure, which only code used to build."""
    import archer as B
    new = sb.load(B.OUT)
    q = [(sb.load(before), "today"), (new, "new")] if before else [(new, "new")]
    big = look.shots([look.job(b, "Plague", yaw=-25, pitch=24, w=640, h=640, scale=400, focus=(0, .66, .16), ss=2) for b, _ in q])
    rest = [("shooting", "AttackFirst", .45, -35, 24), ("walking", "Move", .25, 40, 24), ("from behind", "Idle", 0, 150, 30)]
    more = look.shots([look.job(new, "Plague", yaw=y, pitch=p, w=424, h=400, scale=225, focus=(0, .62, .12), clip=c, at=t, ss=2) for _, c, t, y, p in rest])
    game = look.shots([small(b, "Plague", 640, 340, 3, y) for b, _ in q for y in (-25,)])
    look.col([look.row([tag(i, w, 34) for i, (_, w) in zip(big, q)], 6, PAPER), look.row([tag(i.resize((640, 340), Image.BICUBIC), "game size, " + w) for i, (_, w) in zip(game, q)], 6, PAPER),
              look.row([tag(i, r[0]) for i, r in zip(more, rest)], 6, PAPER)], 6, PAPER).convert("RGB").save(out, quality=90)


def parcel(out):
    """The parcel that is carried about: on the ground large and at game size on all five grounds, and in the hands of three heroes. Today above, new below."""
    import fieldform as F
    import holding as H
    import parcel as P
    from PIL import Image
    today = F.read(sb.base_bytes(P.BASE, P.BOOK))["QuestParcel"], sb.parse(sb.base_bytes(P.BASE, P.CARRY))
    new = F.read(P.BOOK.read_bytes())["QuestParcel"], sb.load(P.CARRY)
    lay = lambda f, r, w, h, scale, ss: F.job([(f, P.AIM, 1., np.zeros(3), 1.04, .13)], r, w, h, scale=scale, ss=ss)
    both = (today[0], new[0])
    im = F.shots([lay(f, "Sentenced", 640, 460, 860, 2) for f in both] + [lay(f, r, 84, 60, 60 * 1.23, 4) for f in both for r in ("Sentenced", "Plague", "Fire", "Frost", "Holy")])
    small = lambda k: look.row([q.resize((252, 180), Image.BICUBIC) for q in im[2 + 5 * k:7 + 5 * k]], 5, PAPER)
    hold = look.shots([H.job(H.scene(n, b), r, yaw=30, pitch=38, w=424, h=440, scale=235, focus=(0, .86, .05), ss=2)
                       for b in (today[1], new[1]) for n, r in (("Moss", "Plague"), ("Torven", "Fire"), ("Eldra", "Frost"))])
    look.col([look.row([tag(im[0], "today", 34), tag(im[1], "new", 34)], 6, PAPER), tag(small(0), "game size, today", 22), tag(small(1), "game size, new", 22),
              tag(look.row(hold[:3], 6, PAPER), "carried, today", 28), tag(look.row(hold[3:], 6, PAPER), "carried, new", 28)], 8, PAPER).convert("RGB").save(out, quality=90, subsampling=0)


if __name__ == "__main__":
    globals()[sys.argv[1]](*sys.argv[2:])
