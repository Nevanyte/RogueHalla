#!/usr/bin/env python3
"""Reads one balance_lab report per seed and variant (DIR/leap-N.json, DIR/noleap-N.json) and prints the per-faction
comparison: python3 lab_table.py DIR [seat-csv]. Spread: 95% interval of a bootstrap over seeds (whole matches), paired by seed."""
import csv, glob, json, os, random, re, sys
D = sys.argv[1]; FACTIONS = ["fire", "sentenced", "plague", "frost", "holy"]; STEP = 0.05 / 60
runs = {}
for p in glob.glob(f"{D}/*leap-*.json"):
    v, s = re.match(r"(noleap|leap)-(\d+)\.json", os.path.basename(p)).groups(); runs[v, int(s)] = json.load(open(p))
for run in runs.values():
    for r in run["seats"]: r["faction"] = r["faction"].lower()
seeds = sorted({s for _, s in runs if ("leap", s) in runs and ("noleap", s) in runs})
def cell(v, s, f):
    """Sums over the seats of one faction (or of the four others, f = 'others') in one match."""
    out = dict(seats=0, live=0., camp=0., camps=0, deaths=0, elites=0, quests=0, player=0.)
    for r in runs[v, s]["seats"]:
        if (r["faction"] == f) or (f == "others" and r["faction"] != "fire"):
            b = r["buckets"]
            out["seats"] += 1; out["live"] += (r["steps"] - b["dead"]) * STEP; out["camp"] += b["camp"] * STEP
            out["player"] += b["player"] * STEP
            out["camps"] += r["camps_normal"]; out["deaths"] += r["deaths"]; out["elites"] += r["elite_kills"]; out["quests"] += r["quests_completed"]
    return out
C = {(v, s, f): cell(v, s, f) for v in ("leap", "noleap") for s in seeds for f in FACTIONS + ["others"]}
METRICS = {"camps per living minute": ("camps", "live"), "camps per minute of camp fight": ("camps", "camp"), "deaths per living 10 min": ("deaths", "live10"),
           "deaths per seat": ("deaths", "seats"), "elite kills per seat": ("elites", "seats"), "living minutes per seat": ("live", "seats")}
def ratio(v, ss, f, num, den):
    n = sum(C[v, s, f][num] for s in ss); d = sum(C[v, s, f][den.replace("10", "")] for s in ss) / (10 if den.endswith("10") else 1)
    return n / d if d else float("nan")
rng = random.Random(1)
boot = [[rng.choice(seeds) for _ in seeds] for _ in range(4000)]
def ci(fn):
    xs = sorted(x for x in (fn(b) for b in boot) if x == x)
    if not xs: return float("nan"), float("nan")
    return xs[int(.025 * len(xs))], xs[int(.975 * len(xs))]
print(f"seeds: {len(seeds)} pairs ({seeds[0]}..{seeds[-1]}); content {runs['leap', seeds[0]]['content_hash']}")
same = sum(runs["leap", s]["seeds"][0]["state_hash"] == runs["noleap", s]["seeds"][0]["state_hash"] for s in seeds)
print(f"matches whose end state is the same in both variants: {same}")
for name, (num, den) in METRICS.items():
    print(f"\n{name}\n| faction | leap | no leap | change | 95% of the change |\n|---|---|---|---|---|")
    for f in FACTIONS + ["others"]:
        a, b = ratio("leap", seeds, f, num, den), ratio("noleap", seeds, f, num, den)
        lo, hi = ci(lambda ss: ratio("leap", ss, f, num, den) / (ratio("noleap", ss, f, num, den) or float("nan")) - 1)
        print(f"| {f} | {a:.2f} | {b:.2f} | {100*(a/b-1) if b else float('nan'):+.1f}% | {100*lo:+.0f}% to {100*hi:+.0f}% |")
    g = lambda ss, v: ratio(v, ss, "fire", num, den) / (ratio(v, ss, "others", num, den) or float("nan"))
    lo, hi = ci(lambda ss: g(ss, "leap") / g(ss, "noleap") - 1); a, b = g(seeds, "leap"), g(seeds, "noleap")
    print(f"| fire / others | {a:.2f} | {b:.2f} | {100*(a/b-1) if b else float('nan'):+.1f}% | {100*lo:+.0f}% to {100*hi:+.0f}% |")
print("\nnormal camp clears, seconds from first hit to clear, all factions (the lab does not split them by faction)\n| raid minute | leap median (n) | no leap median (n) |\n|---|---|---|")
def samples(v):
    out = {}
    for s in seeds:
        for m, x in runs[v, s]["world"]["normal_clear_secs_by_minute"].items(): out.setdefault(int(m), []).extend(x["samples"])
    return out
A, B = samples("leap"), samples("noleap"); med = lambda x: sorted(x)[len(x) // 2] if x else float("nan")
for m in sorted(set(A) | set(B)): print(f"| {m}+ | {med(A.get(m, [])):.2f} ({len(A.get(m, []))}) | {med(B.get(m, [])):.2f} ({len(B.get(m, []))}) |")
if len(sys.argv) > 2:
    with open(sys.argv[2], "w", newline="") as fh:
        w = csv.writer(fh); w.writerow("variant seed seat faction weapon steps dead_steps camp_steps player_steps camps_normal camps_elite deaths elite_kills quests_completed".split())
        for (v, s), d in sorted(runs.items()):
            if s in seeds:
                for r in d["seats"]:
                    b = r["buckets"]; w.writerow([v, s, r["seat"], r["faction"], r["weapon"], r["steps"], b["dead"], b["camp"], b["player"], r["camps_normal"], r["camps_elite"], r["deaths"], r["elite_kills"], r["quests_completed"]])
