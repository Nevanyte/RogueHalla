#!/usr/bin/env python3
"""P-LORE-REDESIGN-1, Varr's weapons: dark iron, old gold and small turquoise details. Only colour bytes change.

Run after heroes.py. Every separate piece of a weapon gets one material; its painted light and dark stay.

    python3 weapons.py
"""
import hashlib, re, sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb

STEPS = [.16, .30, .40, .53, .71, .88]          # lightness of the old paint, then the new colour at each step
RAMP = {
    "iron": ["15171C", "2B2E36", "383C46", "4A4F5C", "7C8594", "BAC4CE"],
    "wrap": ["15171C", "23262D", "2B2E36", "383C46", "4A4F5C", "5A606E"],
    "gold": ["33250F", "5A4320", "775A2B", "967140", "B18B4C", "D8BB7E"],
    "teal": ["06383B", "095A5D", "0A7072", "0E9C9A", "3EC2BE", "9CEFE8"],
    "cord": ["8F8874", "9F9883", "AFA892", "C2BBA5", "D6CFBA", "E6E0CF"],
}


def pieces(p):
    """A label per vertex: which connected piece it belongs to."""
    _, key = np.unique(np.round(p.pos, 5), axis=0, return_inverse=True)
    key, root = key.ravel(), None
    root = np.arange(key.max() + 1)

    def find(x):
        while root[x] != x:
            root[x] = root[root[x]]
            x = root[x]
        return x
    for a, b, c in key[p.tri]:
        root[find(b)] = find(a)
        root[find(c)] = find(a)
    return np.array([find(x) for x in key])


def material(weapon, n, old, L, y):
    """Material by the weapon, the piece's vertex count, its old middle colour, lightness and mean height."""
    if weapon == "String":
        return "cord"
    if weapon == "Arrow":
        return {36: "iron", 24: "iron", 15: "gold", 8: "teal"}[n]
    if weapon == "Fists":
        return "teal" if n < 100 else "iron" if L < .3 else "gold"
    if n == 210 or old in ("10101F", "741A42"):
        return "wrap"                                       # grip
    if n in (100, 196) or old in ("D58585", "A64966") or (weapon == "Wand" and n == 528):
        return "gold"                                       # collars and guards
    if weapon == "Shield":
        if n in (392, 24) or (n == 60 and L > .5):
            return "gold"                                   # hub, studs
        return "teal" if n in (12, 6, 3) else "iron"        # the sign
    if n in (15, 3) or old in ("771A42", "A85165", "E4ACA1", "B3757E"):
        return "teal"                                       # stones
    return "gold" if n == 24 and L > .4 else "iron"         # settings and pommels; blades, limbs, shafts


def main():
    path = sb.SCULPT / "Varr.bytes"
    bank = sb.load(path)
    base = sb.parse(sb.base_bytes("100993e41", path))
    for p, was in zip(bank.parts[1:], base.parts[1:]):
        L, label = sb.lch(was.linear())[0], pieces(was)
        for k in np.unique(label):
            i = np.where(label == k)[0]
            old = "%02X%02X%02X" % tuple(int(v) for v in np.median(was.col[i], 0))
            ramp = RAMP[material(p.key, len(i), old, np.median(L[i]), was.pos[i, 1].mean())]
            colours = sb.srgb_to_linear([[int(h[j:j + 2], 16) for j in (0, 2, 4)] for h in ramp])
            p.set_linear(i, np.stack([np.interp(L[i], STEPS, colours[:, c]) for c in range(3)], 1))
    before = hashlib.sha256(path.read_bytes()).hexdigest()
    bank.save(path)
    fits = sb.UNITY / "Assets/Resources/Wardrobe/Fits.json"
    text = fits.read_text()
    assert text.count(before) == 1
    fits.write_text(text.replace(before, hashlib.sha256(path.read_bytes()).hexdigest()))


if __name__ == "__main__":
    main()
