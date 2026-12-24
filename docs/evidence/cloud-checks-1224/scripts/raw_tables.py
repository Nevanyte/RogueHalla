#!/usr/bin/env python3
"""raw_tables.py LL_DIR OUT_DIR: the small raw tables of the evidence folder from the leap_lab CSV files (one line per fight).
duels_by_seed.csv: a seed, fighter, weapon and faction, with and without the leap side by side.
camps_by_seed.csv: a seed, variant, faction, weapon, camp class, build and fighter."""
import csv, os, sys
from collections import defaultdict
sys.argv, (here, src, out) = ["x", "none", "none"], sys.argv
import importlib.util
spec = importlib.util.spec_from_file_location("t", os.path.join(os.path.dirname(os.path.abspath(here)), "ll_table.py"))
t = importlib.util.module_from_spec(spec); spec.loader.exec_module(t)

g = defaultdict(lambda: defaultdict(float))
for v, s in (("noleap", "without"), ("leap", "with")):
    for i in t.duel_items(t.load(f"{src}/d", v)):
        c = g[i["seed"], i["fighter"], i["weapon"], i["me"]]
        for k, x in (("fights", 1), (i["out"], 1), ("dealt", i["dealt"]), ("seconds", i["sec"]), ("leaps", i["leaps"]), ("smash_hits", i["hits"])):
            c[k, s] += x
cols = [(k, s) for k in ("fights", "won", "lost", "both", "truncated", "dealt", "seconds", "leaps", "smash_hits") for s in ("without", "with") if not (s == "without" and k in ("leaps", "smash_hits"))]
with open(f"{out}/duels_by_seed.csv", "w", newline="") as f:
    w = csv.writer(f, lineterminator="\n")
    w.writerow(["seed", "fighter", "weapon", "faction"] + [f"{k.replace('truncated', 'undecided')}_{s}" for k, s in cols])
    for k in sorted(g):
        w.writerow([*k] + [f"{g[k][c]:.10g}" if c[0] not in ("dealt", "seconds") else f"{g[k][c]:.1f}" for c in cols])
c = defaultdict(lambda: defaultdict(float))
for v, s in (("noleap", "without"), ("leap", "with")):
    for r in t.load(f"{src}/c", v):
        x = c[int(r["seed"]), s, r["faction"], r["weapon"], r["class"], int(r["banked"]), r["fighter"]]
        sec = int(r["ticks"]) / t.TICKS
        for k, y in (("fights", 1), (r["outcome"], 1), ("seconds", sec), ("clear_seconds", sec * (r["outcome"] == "cleared")), ("dealt", float(r["dealt"])), ("taken", float(r["taken"])), ("leaps", int(r["leaps"])), ("smash_hits", int(r["smash_hits"]))):
            x[k] += y
cols = ["fights", "cleared", "died", "truncated", "seconds", "clear_seconds", "dealt", "taken", "leaps", "smash_hits"]
with open(f"{out}/camps_by_seed.csv", "w", newline="") as f:
    w = csv.writer(f, lineterminator="\n")
    w.writerow(["seed", "leap", "faction", "weapon", "class", "banked", "fighter"] + [k.replace("truncated", "undecided") for k in cols])
    for k in sorted(c):
        w.writerow([*k] + [f"{c[k][x]:.1f}" if x in ("seconds", "clear_seconds", "dealt", "taken") else int(c[k][x]) for x in cols])
