#!/usr/bin/env python3
"""field.py <folder before> <folder after>: whole matches of eight Raid bots, from the reports of `elite_field --seeds N..N+1` (files seed*.json).
The same seeds, so the same maps; from the first changed blow on the matches run apart. Per elite: fights begun, camps cleared, median time from the
first hit on the elite to its death, and seats that died in a fight begun with it, per match. The bracket is the 95 % range of the change
over the matches (2000 draws with replacement, fixed start). A range that includes 0 is noise."""
import glob, json, random, statistics, sys


def load(folder):
    return {s["seed"]: s for p in glob.glob(folder + "/seed*.json") for s in json.load(open(p))["seeds"]}


old, new = map(load, sys.argv[1:3])
seeds = sorted(old.keys() & new.keys())


def band(f):
    """f(list of matches) -> number; the change in per cent, with its range"""
    a, b = f([old[s] for s in seeds]), f([new[s] for s in seeds])
    if a is None or b is None or not a:
        return "-", a, b
    rng, d = random.Random(1), []
    for _ in range(2000):
        pick = rng.choices(seeds, k=len(seeds))
        x, y = f([old[s] for s in pick]), f([new[s] for s in pick])
        if x and y is not None:
            d.append(100 * (y / x - 1))
    d.sort()
    return f"{100 * (b / a - 1):+.0f}%, {d[int(.025 * len(d))]:+.0f} to {d[int(.975 * len(d))]:+.0f}", a, b


def cell(f, unit="", digits=1):
    text, a, b = band(f)
    show = lambda v: "-" if v is None else f"{v:.{digits}f}"
    return f"{show(a)} / {show(b)}{unit}" + ("" if text == "-" else f" ({text})")


per_match = lambda g: lambda ms: sum(g(m) for m in ms) / len(ms)
median = lambda g: lambda ms: (lambda v: statistics.median(v) if v else None)([x for m in ms for x in g(m)])


def row(name, kind):
    fights = lambda m: [e for e in m["elites"] if kind in (None, e["elite_kind"])]
    kills = lambda m: [e["first_boss_to_kill_s"] for e in fights(m) if e["first_boss_to_kill_s"] is not None]
    return (
        f"| {name} | {cell(per_match(lambda m: len(fights(m))))} "
        f"| {cell(per_match(lambda m: sum(e['outcome'] == 'full_clear' for e in fights(m))))} "
        f"| {cell(median(kills), ' s')} | {cell(per_match(lambda m: sum(len(e['participant_deaths']) for e in fights(m))), digits=2)} |"
    )


print(f"{len(seeds)} matches each, seeds {seeds[0]} to {seeds[-1]}; before / after\n")
print("| elite | fights begun a match | camps cleared a match | first hit to its death, median | deaths in its fights a match |\n|---|---|---|---|---|")
print(row("all ten", None))
for k in sorted({e["elite_kind"] for s in seeds for m in (old[s], new[s]) for e in m["elites"]}):
    print(row(k, k))
clears = lambda m: [e["start_to_clear_s"] for e in m["normals"] if e["start_to_clear_s"] is not None]
print("\n| the whole match | before / after |\n|---|---|")
print(f"| ordinary camps cleared a match | {cell(per_match(lambda m: len(clears(m))))} |")
print(f"| time to clear one, median | {cell(median(clears), ' s')} |")
print(f"| length of a match | {cell(per_match(lambda m: m['ticks'] / 40), ' s', 0)} |")
