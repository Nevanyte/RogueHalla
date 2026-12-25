#!/usr/bin/env python3
"""ordinary.py <before.json> <after.json>: two reports of `camp_bench --seed 1`, the ordinary camps only (600 fights without a build), in the live
hit areas (mode `archetypes`), fight by fight. One seed: the bracket is the 95 % range over the 20 kinds of camp (2000 draws with
replacement, fixed start). Clear time counts fights won both times."""
import json, random, sys

KEY = ("faction", "weapon", "kind")
load = lambda p: {
    tuple(c[k] for k in KEY): c for c in json.load(open(p))["cells"] if c["mode"] == "archetypes" and not c["elite"]
}
old, new = map(load, sys.argv[1:3])
pairs = [(old[k], new[k]) for k in sorted(old.keys() & new.keys())]
mean = lambda v: sum(v) / len(v) if v else float("nan")
count = lambda ps, i, o: sum(p[i]["outcome"] == o for p in ps)
change = lambda ps, f: 100 * (mean([f(b) for _, b in ps]) / mean([f(a) for a, _ in ps]) - 1)


def band(ps, f):
    kinds = sorted({a["kind"] for a, _ in ps})
    if len(kinds) < 3:
        return "30 fights"
    by = {k: [p for p in ps if p[0]["kind"] == k] for k in kinds}
    rng = random.Random(1)
    d = sorted(change([p for k in rng.choices(kinds, k=len(kinds)) for p in by[k]], f) for _ in range(2000))
    return f"{d[50]:+.0f} to {d[1949]:+.0f}"


def row(name, ps):
    won = [p for p in ps if p[0]["outcome"] == p[1]["outcome"] == "cleared"]
    secs, lost = (lambda c: c["ticks_to_clear"] / 20), (lambda c: c["damage_taken"])
    t = [mean([secs(p[i]) for p in won]) for i in (0, 1)]
    h = [mean([lost(p[i]) for p in ps]) for i in (0, 1)]
    return (
        f"| {name}, {len(ps)} | {count(ps, 0, 'cleared')} / {count(ps, 1, 'cleared')} | {count(ps, 0, 'died')} / {count(ps, 1, 'died')} "
        f"| {t[0]:.1f} / {t[1]:.1f} s ({change(won, secs):+.0f}%, {band(won, secs)}) | {h[0]:.0f} / {h[1]:.0f} ({change(ps, lost):+.0f}%, {band(ps, lost)}) |"
    )


print("| fights | won | died | clear time | health lost |\n|---|---|---|---|---|")
print(row("all", pairs))
for by in ("faction", "weapon", "kind"):
    for v in dict.fromkeys(a[by] for a, _ in pairs):
        print(row(v, [p for p in pairs if p[0][by] == v]))
