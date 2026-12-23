#!/usr/bin/env python3
"""Oracle for P-LORE-REDESIGN-1. Usage: lore_redesign_check.py {varr|holy|stone|moss|light|all}. No Unity needed."""
import hashlib, json, re, sys
import numpy as np
import sculpt_bank as sb

BASE = "100993e415ac7c24b0bcb293f658e2383b3de7c2"
WARDROBE = sb.UNITY / "Assets/Resources/Wardrobe"
SHADER = sb.UNITY / "Assets/Resources/Regions/RegionGround.shader"
HOLY = ["Acolyte", "Penitent", "SeraphShard", "Zealot", "Archon"]
bad = []


def check(ok, text):
    print(("ok    " if ok else "FAIL  ") + text)
    if not ok:
        bad.append(text)


def pair(name):
    path = sb.SCULPT / (name + ".bytes")
    return sb.parse(sb.base_bytes(BASE, path)), sb.load(path)


def area(P, tri):
    return .5 * np.linalg.norm(np.cross(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]]), axis=1)


def rope(part):
    L, C, h = sb.lch(part.linear())
    return (h > 62) & (h < 92) & (C > .05) & (C < .13) & (L > .42) & (L < .80)


def red(linear):
    L, C, h = sb.lch(linear)
    return ((h > 350) | (h < 40)) & (C > .10) & (L > .22) & (L < .60)


def hero(name, need):
    old, new = pair(name)
    a, b = old.body(), new.body()
    check(old.head == new.head and old.keys == new.keys, f"{name}: skeleton and every animation byte unchanged")
    check(all(len(x.pos) == len(y.pos) and x.key == y.key for x, y in zip(old.parts, new.parts)), f"{name}: vertex counts unchanged (dye masks depend on them)")
    check(all(all(getattr(x, k).tobytes() == getattr(y, k).tobytes() for k in ("pos", "nrm", "tri", "tag", "scale")) and x.socket == y.socket
              and (name == "Varr" or x.col.tobytes() == y.col.tobytes()) for x, y in zip(old.parts[1:], new.parts[1:])),
          f"{name}: weapon shapes, grips and tags unchanged")
    if len(a.pos) != len(b.pos):
        return
    check(a.skin.tobytes() == b.skin.tobytes() and a.bind.tobytes() == b.bind.tobytes(), f"{name}: skin weights unchanged")
    touched = (a.pos != b.pos).any(1) if name == "Varr" else (a.col != b.col).any(1) | (a.pos != b.pos).any(1)
    fresh = rope(b) & (a.col != b.col).any(1)
    check(fresh.sum() >= need, f"{name}: rope-gold vertices painted: {fresh.sum()} (need {need})")
    check(touched.mean() < .12, f"{name}: only a small part of the body changed ({touched.mean():.1%})")
    moved = np.linalg.norm(a.pos - b.pos, axis=1).max()
    check(0 < moved < .12, f"{name}: the shape changed a little, no vertex by more than 0.12 ({moved:.3f})")
    mask = (WARDROBE / f"Masks/{name}.bytes").read_bytes()
    check(len(mask) == sum(len(p.pos) for p in new.parts), f"{name}: dye mask length matches")
    dyed = (np.frombuffer(mask, "u1")[:len(b.pos)][fresh] & 3) != 0
    check(fresh.any() and dyed.mean() < .02, f"{name}: a cosmetic dye does not cover the rope")
    fit = next(f for f in json.loads((WARDROBE / "Fits.json").read_text())["figures"] if f["name"] == name)
    check(fit["runtimeSha256"] == hashlib.sha256((sb.SCULPT / f"{name}.bytes").read_bytes()).hexdigest()
          and fit["maskSha256"] == hashlib.sha256(mask).hexdigest(), f"{name}: Fits.json digests match the files")


def varr():
    hero("Varr", 150)
    b = sb.load(sb.SCULPT / "Varr.bytes").body()
    w = area(b.pos.astype(float), b.tri)
    L, C, h = (x[b.tri].mean(1) for x in sb.lch(b.linear()))
    part = lambda m: w[m].sum() / w.sum()
    violet, teal, ink = part((h > 275) & (h < 345) & (C > .035)), part((h > 170) & (h < 215) & (C > .04)), part((L < .36) & (C < .035))
    for p in sb.load(sb.SCULPT / "Varr.bytes").parts[1:]:
        L_, C_, h_ = sb.lch(p.linear())
        pink = (((h_ > 275) | (h_ < 45)) & (C_ > .03)).mean()
        check(pink < .01, f"Varr {p.key}: no pink or plum ({pink:.1%})")
    check(violet < .01, f"Varr: no violet left on the body ({violet:.1%})")
    check(.02 < teal < .15, f"Varr: turquoise is an accent ({teal:.1%}, 2 to 15)")
    check(ink > .45, f"Varr: most of the figure is near-black cloth ({ink:.1%})")


def moss():
    old, new = pair("Moss")
    check(old.tobytes() == new.tobytes(), "Moss: the hero's own bank is the original")
    fit = next(f for f in json.loads((WARDROBE / "Fits.json").read_text())["figures"] if f["name"] == "Moss")
    mask = (WARDROBE / "Masks/Moss.bytes").read_bytes()
    check(fit["runtimeSha256"] == hashlib.sha256(new.tobytes()).hexdigest() and fit["maskSha256"] == hashlib.sha256(mask).hexdigest(),
          "Moss: Fits.json digests match the files")
    path = sb.SCULPT / "Details/MossPack.bytes"
    check(path.exists() and path.with_suffix(".bytes.meta").exists(), "MossPack: the piece and its meta file exist")
    if not path.exists():
        return
    bank = sb.load(path)
    p = bank.body()
    check(bank.info["id"] == "MossPack" and bank.info["parents"] == [-1] and len(bank.keys) == 40, "MossPack: one joint, one pose, like the other details")
    check(len(p.pos) <= 9000 and p.tri.max() < len(p.pos) and not p.bone.any(), f"MossPack: geometry budget ({len(p.pos)} vertices)")
    chest = sb.joints(new)[new.info["names"].index("Chest")]
    P = p.pos @ chest[:3, :3].T + chest[:3, 3]
    body = sb.posed(new)[0]
    check(P[:, 1].min() > .55 and P[:, 1].max() < body[:, 1].max(), f"MossPack: sits on the back, lower than the hood ({P[:, 1].min():.2f} to {P[:, 1].max():.2f})")
    check(np.abs(P[:, 0]).max() < .32 and P[:, 2].min() > -.58, "MossPack: stays within the cloak's width and close to the back")
    near = P[(P[:, 1] > 1.0) & (P[:, 2] > -.18)]      # in front of the pack: straps only
    check(len(near) and np.abs(near[:, 0]).min() > .17, "MossPack: the straps keep clear of the neck")
    check(rope(p).sum() > 300, "MossPack: rope straps and rim in the shared rope colour")
    code = (sb.UNITY / "Assets/Scripts/Presentation/Sculpture/SculptedActor.cs").read_text()
    check('id == "Moss"' in code and '"MossPack"' in code, "SculptedActor attaches the pack to Moss's chest joint")


def creature(name):
    old, new = pair(name)
    a, b, n = old.body(), new.body(), len(old.body().pos)
    i, j = dict(old.info), dict(new.info)
    for k in ("vertices", "indices"):
        i.pop(k), j.pop(k)
    check(i == j and old.keys == new.keys, f"{name}: skeleton, clips and every animation byte unchanged")
    keep = len(b.pos) >= n and (a.bone == b.bone[:n]).all() and np.abs(a.pos - b.pos[:n]).max() < .08
    check(keep, f"{name}: the original vertices keep their order and bone, and move less than 0.08")
    check((a.glow == b.glow[:n]).all() if len(b.pos) >= n else False, f"{name}: original glow unchanged (attack warnings)")
    P, Q = sb.posed(old)[0], sb.posed(new)[0]
    for clip in ("Idle", "Walk", "Attack"):
        if any(c["key"] == clip for c in old.info["clips"]):
            P, Q = np.vstack([P, sb.posed(old, clip=clip, at=.5)[0]]), np.vstack([Q, sb.posed(new, clip=clip, at=.5)[0]])
    so, sn = P.max(0) - P.min(0), Q.max(0) - Q.min(0)
    check((sn <= so * 1.06 + .02).all(), f"{name}: the figure is not bigger ({np.round(sn / so, 3)})")
    check(len(b.pos) < n * 1.6 and b.tri.max() < len(b.pos), f"{name}: geometry budget ({n} -> {len(b.pos)})")
    return a, b, n, Q


def holy():
    creature("BloodSaint")
    for name in HOLY:
        a, b, n, _ = creature(name)
        P, N = sb.posed(sb.load(sb.SCULPT / (name + ".bytes")))
        face = b.tri
        w = area(P, face)
        r = red(b.linear())[face].mean(1) > .5
        share = w[r].sum() / w.sum()
        check(.08 <= share <= .45, f"{name}: red lining share of the surface {share:.1%} (8 to 45)")
        up = N[face].mean(1)[:, 1] > .5
        top = w[r & up].sum() / max(w[up].sum(), 1e-9)
        check(top < share, f"{name}: the red sits underneath, not on top (top {top:.1%})")
        L = sb.lch(b.linear())[0][face].mean(1)
        dark = w[L < .60].sum() / w.sum()
        print(f"      {name}: dark or red share against white marble {dark:.1%}")
        if name == "Acolyte":
            check(dark >= .30, "Acolyte: at least 30% of it is clearly darker than white marble")


def stone():
    for name, least in (("IceGolem", 250), ("MagmaBrute", 120)):
        a, b, n, _ = creature(name)
        check(len(b.pos) - n >= least, f"{name}: new geometry ({len(b.pos) - n} vertices, need {least})")
        if len(b.pos) > n:
            L0, L1 = sb.lch(a.linear())[0].mean(), sb.lch(b.linear()[n:])[0]
            check(np.abs(L1 - L0).max() > .15, f"{name}: the new part contrasts in brightness with the body")


def light():
    text = SHADER.read_text()
    m = re.search(r"HEAL_RIM\s*=\s*float3\(([^)]*)\)", text)
    check(bool(m), "RegionGround.shader names the ring colour: static const float3 HEAL_RIM = float3(...)")
    if m:
        v = np.array([float(x.rstrip("fh ")) for x in m.group(1).split(",")])
        check(np.abs(v - sb.srgb_to_linear([0xC9, 0x8A, 0x12])).max() < .01, f"HEAL_RIM is C98A12 in linear light ({v})")
    i = text.find("else if (kd == 7)")
    block = text[i:text.find("// crevasse: deep", i)]
    check("HEAL_RIM" in block and "inner" in block, "the healing light branch draws the ring from its own edge")
    outside = (text[:i] + text[i + len(block):]).replace("static const float3 HEAL_RIM", "")
    base = sb.base_bytes(BASE, SHADER).decode()
    old = base[:base.find("else if (kd == 7)")] + base[base.find("// crevasse: deep"):]
    gone = [l for l in old.splitlines() if l.strip() and l not in outside]
    check(len(gone) <= 1, f"no other terrain changed ({len(gone)} old lines edited outside the branch)")
    check(text.count("SAMPLE_TEXTURE2D") == base.count("SAMPLE_TEXTURE2D"), "no extra texture reads")


    land = sb.UNITY / "Assets/Resources/Relief/Landscape.shader"
    text, base = land.read_text(), sb.base_bytes(BASE, land).decode()
    m = re.search(r"HEAL_RIM\s*=\s*float3\(([^)]*)\)", text)
    check(bool(m) and np.abs(np.array([float(x.rstrip("fh ")) for x in m.group(1).split(",")]) - sb.srgb_to_linear([0xC9, 0x8A, 0x12])).max() < .01,
          "Landscape.shader (the default 3D ground) names HEAL_RIM as C98A12 in linear light")
    cut = lambda t: (t[:t.find("if(wB.r>.001)")], t[t.find("if(wB.r>.001)"):t.find("if(wB.g>.001)")], t[t.find("if(wB.g>.001)"):])
    a, b = cut(base), cut(text)
    check("HEAL_RIM" in b[1], "the 3D healing light draws the ring")
    rest = "\n".join(l for l in b[0].splitlines() if "HEAL_RIM" not in l)
    check(rest.split() == a[0].split() and a[2] == b[2], "nothing else in Landscape.shader changed")
    check(text.count("SAMPLE_TEXTURE2D") == base.count("SAMPLE_TEXTURE2D") and b[1].count("Ink(") == a[1].count("Ink("), "no extra texture reads in the 3D ground")


def run(which):
    dict(varr=varr, moss=moss, holy=holy, stone=stone, light=light)[which]()


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for w in (["varr", "holy", "stone", "moss", "light"] if which == "all" else [which]):
        print("==", w)
        run(w)
    print("PASS" if not bad else f"RED: {len(bad)} failed")
    sys.exit(bool(bad))
