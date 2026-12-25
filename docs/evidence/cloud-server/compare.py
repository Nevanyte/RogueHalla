#!/usr/bin/env python3
"""compare.py <before.json> <after.json> [--column banked_12] [--by kind,faction,weapon,reach] [--fighter duelist]

Two reports of `camp_bench --elite`, fight by fight: the same elite, faction, weapon, seed, build column and fighter before and
after a change. Prints a Markdown table per grouping: died, clear time (fights cleared both times, so that a death does not blur
it) and health lost in shares of full health. The brackets hold the 95 % range of the paired change over the seeds (2000 draws with
replacement, fixed start), so it covers the spread from seed to seed. A range that includes 0 is noise."""
import json, random, sys

args = sys.argv[1:]
opt = lambda n, d: args[args.index(n) + 1] if n in args else d
before, after = (json.load(open(p))["cells"] for p in args[:2])
column, fighter = opt("--column", "banked_12"), opt("--fighter", "duelist")
KEY = ("kind", "faction", "weapon", "seed", "column", "fighter")
key = lambda c: tuple(c[k] for k in KEY)
old, new = {key(c): c for c in before}, {key(c): c for c in after}
pairs = [
    (old[k], new[k])
    for k in sorted(old.keys() & new.keys(), key=str)
    if (column == "all" or k[4] == column) and k[5] == fighter
]
for _, c in pairs:
    c["reach"] = "ranged" if c["weapon"] in ("bow", "wand") else "melee"
for c, d in pairs:
    c["reach"] = d["reach"]
seconds = lambda c: c["ticks"] / 20
lost = lambda c: c["damage_taken"] / c["hp_start"]
dead = lambda c: c["outcome"] == "died"
mean = lambda v: sum(v) / len(v) if v else float("nan")


def rel(ps, f):
    a, b = mean([f(x) for x, _ in ps]), mean([f(y) for _, y in ps])
    return 100 * (b / a - 1) if ps and a else float("nan")


def band(ps, f):
    seeds = sorted({x["seed"] for x, _ in ps})
    by = {s: [p for p in ps if p[0]["seed"] == s] for s in seeds}
    if len(seeds) < 2:
        return "one seed"
    rng, draws = random.Random(1), []
    for _ in range(2000):
        draws.append(rel([p for s in rng.choices(seeds, k=len(seeds)) for p in by[s]], f))
    draws = sorted(d for d in draws if d == d)
    return f"{draws[int(.025 * len(draws))]:+.0f} to {draws[int(.975 * len(draws))]:+.0f}" if draws else "-"


def row(name, ps):
    both = [p for p in ps if all(c["outcome"] == "cleared" for c in p)]
    t, h = rel(both, seconds), rel(ps, lost)
    flag = " **" if max(abs(t), abs(h)) > 15 else ""
    return (
        f"| {name} | {sum(dead(x) for x, _ in ps)} / {sum(dead(y) for _, y in ps)} of {len(ps)} "
        + (f"| {mean([seconds(x) for x, _ in both]):.1f} / {mean([seconds(y) for _, y in both]):.1f} s ({t:+.0f}%, {band(both, seconds)}) " if both else "| - ")
        + f"| {100 * mean([lost(x) for x, _ in ps]):.0f} / {100 * mean([lost(y) for _, y in ps]):.0f} % ({h:+.0f}%, {band(ps, lost)}){flag} |"
    )


seeds = sorted({x["seed"] for x, _ in pairs})
print(f"{fighter}, {column}, {len(pairs)} fights each, seeds {seeds[0]} to {seeds[-1]}; before / after; ** = moved by more than 15 %\n")
print("| | died | clear time | health lost, of full |\n|---|---|---|---|")
print(row("all", pairs))
for by in opt("--by", "kind,faction,weapon").split(","):
    for v in dict.fromkeys(x[by] for x, _ in pairs):
        print(row(v, [p for p in pairs if p[0][by] == v]))
