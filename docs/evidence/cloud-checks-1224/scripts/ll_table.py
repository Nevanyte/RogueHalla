#!/usr/bin/env python3
"""Tables from the leap_lab CSV files: `ll_table.py duels DIR` or `ll_table.py camps DIR`.

DIR holds leap-*.csv and noleap-*.csv. A cell is a mean over fights; its spread is a 95 % interval from resampling whole
seeds (2000 times), because the fights of one seed share their rolls. The change compares the same fights with and without."""
import csv, glob, random, statistics as st, sys
from collections import defaultdict

FACTIONS = ["fire", "frost", "holy", "plague", "sentenced"]
TICKS = 20.0


def load(d, variant):
    rows = []
    for f in sorted(glob.glob(f"{d}/{variant}-*.csv")):
        rows += list(csv.DictReader(open(f)))
    return rows


def boot(by_seed, stat, n=2000):
    """`by_seed`: seed -> list of items; `stat` takes the pooled list. Returns value, low, high."""
    seeds = sorted(by_seed)
    pooled = [x for s in seeds for x in by_seed[s]]
    r = random.Random(7)
    vals = []
    for _ in range(n):
        pick = [x for _ in seeds for x in by_seed[r.choice(seeds)]]
        v = stat(pick)
        if v is not None:
            vals.append(v)
    vals.sort()
    return stat(pooled), vals[int(0.025 * len(vals))], vals[int(0.975 * len(vals)) - 1]


def show(t, d=1, sign=False):
    f = f"{{:{'+' if sign else ''}.{d}f}}"
    return f"{f.format(t[0])} ({f.format(t[1])} to {f.format(t[2])})"


def duel_items(rows):
    """One item per fighter and fight, seen from that fighter's side; mirror fights are left out."""
    for r in rows:
        if r["a"] == r["b"]:
            continue
        flip = {"won": "lost", "lost": "won"}
        for me, foe, out in (("a", "b", r["outcome_a"]), ("b", "a", flip.get(r["outcome_a"], r["outcome_a"]))):
            yield dict(me=r[me], foe=r[foe], side=me, weapon=r["weapon"], fighter=r["fighter"], seed=int(r["seed"]), out=out,
                       sec=int(r["ticks"]) / TICKS, dealt=float(r[me + "_dealt"]), burst=float(r[me + "_burst"]),
                       leaps=int(r[me + "_leaps"]), hits=int(r[me + "_smash_hits"]))


def group(items, key):
    g = defaultdict(lambda: defaultdict(list))
    for i in items:
        g[key(i)][i["seed"]].append(i)
    return g


rate = lambda out: lambda xs: 100 * sum(x["out"] == out for x in xs) / len(xs)
dps = lambda xs: sum(x["dealt"] for x in xs) / max(1e-9, sum(x["sec"] for x in xs))
mean = lambda k: lambda xs: sum(x[k] for x in xs) / len(xs)


def paired(a, b, stat):
    """Change of `stat` from b to a over the same seeds."""
    both = {s: [(a[s], b[s])] for s in a if s in b}
    pool = lambda ps, i: [x for p in ps for x in p[i]]
    return boot(both, lambda ps: stat(pool(ps, 0)) - stat(pool(ps, 1)))


def won_decided(xs):
    d = [x for x in xs if x["out"] != "truncated"]
    return 100 * sum(x["out"] == "won" for x in d) / len(d) if d else None


def duels(d):
    items = {v: list(duel_items(load(d, v))) for v in ("leap", "noleap")}
    state = {v: {(i["me"], i["foe"], i["side"], i["weapon"], i["fighter"], i["seed"]): i["out"] for i in items[v]} for v in items}
    for v in items:
        for i in items[v]:
            k = (i["me"], i["foe"], i["side"], i["weapon"], i["fighter"], i["seed"])
            i["both"] = "truncated" not in (state["leap"][k], state["noleap"][k])
    for fighter in ("human", "stander"):
        for weapon in ("axe", "sword"):
            sel = {v: [i for i in items[v] if i["fighter"] == fighter and i["weapon"] == weapon] for v in items}
            g = {v: group(sel[v], lambda i: i["me"]) for v in items}
            print(f"\n== duels, {fighter}, {weapon}: each faction against the other four")
            print("faction\tvariant\tseeds\tfights\twon %\tlost (died) %\tboth died %\tundecided %\twon of the decided %\tdamage/s\tlength s")
            for f in FACTIONS:
                for v in ("noleap", "leap"):
                    x = g[v][f]
                    print("\t".join([f, {"leap": "with", "noleap": "without"}[v], str(len(x)), str(sum(len(y) for y in x.values()))]
                                    + [show(boot(x, s)) for s in (rate("won"), rate("lost"), rate("both"), rate("truncated"), won_decided, dps, mean("sec"))]))
            a, b = g["leap"]["fire"], g["noleap"]["fire"]
            keep = lambda y: {s: [i for i in q if i["both"]] for s, q in y.items() if any(i["both"] for i in q)}
            print("   Fire, with minus without: won " + show(paired(a, b, rate("won")), 1, True) + " points; lost " + show(paired(a, b, rate("lost")), 1, True)
                  + "; undecided " + show(paired(a, b, rate("truncated")), 1, True) + "; damage/s " + show(paired(a, b, dps), 1, True) + "; length " + show(paired(a, b, mean("sec")), 1, True) + " s")
            ka, kb = keep(a), keep(b)
            print(f"   only fights decided in both variants ({sum(len(q) for q in ka.values())}): won " + show(paired(ka, kb, rate("won")), 1, True) + " points; lost " + show(paired(ka, kb, rate("lost")), 1, True)
                  + "; damage/s " + show(boot(kb, dps)) + " -> " + show(boot(ka, dps)) + ", " + show(paired(ka, kb, dps), 1, True) + "; length " + show(paired(ka, kb, mean("sec")), 1, True) + " s")
            fi, fo = [i for i in sel["leap"] if i["me"] == "fire"], [i for i in sel["noleap"] if i["me"] == "fire"]
            L = sum(i["leaps"] for i in fi); H = sum(i["hits"] for i in fi)
            many = sum(i["leaps"] >= 5 for i in fi)
            print(f"   Fire's leaps {L}, a fight {L/len(fi):.2f}, median {st.median(i['leaps'] for i in fi):.0f}, most {max(i['leaps'] for i in fi)}, fights with 5 or more {100*many/len(fi):.1f} %; smash hits {H} "
                  f"({100*H/max(1,L):.0f} % of leaps); burst damage a fight {sum(i['burst'] for i in fo)/len(fo):.1f} -> {sum(i['burst'] for i in fi)/len(fi):.1f}")
            for o in FACTIONS[1:]:
                A, B = [group([i for i in q if i["foe"] == o], lambda i: 0)[0] for q in (fi, fo)]
                print(f"   against {o}: won {show(boot(B, rate('won')))} -> {show(boot(A, rate('won')))}, change {show(paired(A, B, rate('won')), 1, True)}; "
                      f"lost {rate('lost')([i for i in fo if i['foe'] == o]):.0f} -> {rate('lost')([i for i in fi if i['foe'] == o]):.0f} %; "
                      f"undecided {rate('truncated')([i for i in fo if i['foe'] == o]):.0f} -> {rate('truncated')([i for i in fi if i['foe'] == o]):.0f} %")
    print("\n== the live bot by temperament (four personas, 24 to 26 seeds each): undecided % without / with, Fire's fights and the others' fights; Fire won of the decided")
    for p in range(4):
        r = lambda v, fire: [i for i in items[v] if i["fighter"] == "human" and i["seed"] // 2 % 4 == p and ("fire" in (i["me"], i["foe"])) == fire]
        me = lambda v: [i for i in r(v, True) if i["me"] == "fire"]
        print(f"persona {p}\tFire {rate('truncated')(me('noleap')):.0f} / {rate('truncated')(me('leap')):.0f}\tothers {rate('truncated')(r('noleap', False)):.0f} / {rate('truncated')(r('leap', False)):.0f}"
              f"\tFire won of the decided {won_decided(me('noleap')):.0f} / {won_decided(me('leap')):.0f}\tFire won {rate('won')(me('noleap')):.0f} / {rate('won')(me('leap')):.0f}")


def camps(d):
    rows = {v: load(d, v) for v in ("leap", "noleap")}
    for v in rows:
        for r in rows[v]:
            r["seed"] = int(r["seed"]); r["sec"] = int(r["ticks"]) / TICKS; r["dealt"] = float(r["dealt"]); r["taken"] = float(r["taken"]); r["out"] = r["outcome"]
            r["leaps"] = int(r["leaps"]); r["hits"] = int(r["smash_hits"]); r["burst"] = float(r["burst"])
    groups = [("normal", "0", "duelist"), ("normal", "0", "brawler"), ("normal", "6", "duelist"), ("elite", "12", "duelist")]
    for cls, banked, fighter in groups:
        for weapon in ("axe", "sword"):
            sel = {v: [r for r in rows[v] if (r["class"], r["banked"], r["fighter"], r["weapon"]) == (cls, banked, fighter, weapon)] for v in rows}
            g = {v: group(sel[v], lambda i: i["faction"]) for v in rows}
            print(f"\n== {cls} camps, {banked} banked, {fighter}, {weapon}")
            print("faction\tvariant\tseeds\tfights\tcleared %\tdeaths %\tclear time s\tdamage/s\tdamage taken")
            clear = lambda xs: (lambda c: sum(c) / len(c) if c else None)([x["sec"] for x in xs if x["out"] == "cleared"])
            for f in FACTIONS:
                for v in (("noleap", "leap") if f == "fire" else ("leap",)):
                    a = g[v][f]
                    if not a: continue
                    n = sum(len(x) for x in a.values())
                    print("\t".join([f, {"leap": "with", "noleap": "without"}[v] if f == "fire" else "same", str(len(a)), str(n)] + [show(boot(a, s), k) for s, k in
                          ((rate("cleared"), 1), (rate("died"), 1), (clear, 2), (dps, 1), (mean("taken"), 0))]))
            a, b = g["leap"]["fire"], g["noleap"]["fire"]
            if a and b:
                print("   Fire, with minus without: clear time " + show(paired(a, b, clear), 2, True) + " s; damage/s " + show(paired(a, b, dps), 1, True)
                      + "; taken " + show(paired(a, b, mean("taken")), 0, True))
                fi = [x for s in a.values() for x in s]
                L, H = sum(x["leaps"] for x in fi), sum(x["hits"] for x in fi)
                print(f"   leaps a fight {L/len(fi):.2f} (most {max(x['leaps'] for x in fi)}), smash hits {H} of {L} leaps, fights with no leap {100*sum(x['leaps']==0 for x in fi)/len(fi):.0f} %")

    print("\n== Fire against the others, the same seeds and camps cleared by both: clear time of the other faction divided by Fire's (above 1: Fire is faster)")
    print("camps\tweapon\tfaction\tseeds\tfights\twithout\twith\tchange %")
    key = lambda r: (r["kind"], r["weapon"], r["banked"], r["fighter"], r["seed"])
    fire = {v: {key(r): r for r in rows[v] if r["faction"] == "fire"} for v in rows}
    for cls, banked, fighter in groups:
        for weapon in ("axe", "sword"):
            for f in FACTIONS[1:]:
                by = defaultdict(list)
                for r in rows["leap"]:
                    if (r["class"], r["banked"], r["fighter"], r["weapon"], r["faction"]) != (cls, banked, fighter, weapon, f): continue
                    a, b = fire["leap"].get(key(r)), fire["noleap"].get(key(r))
                    if a and b and r["out"] == a["out"] == b["out"] == "cleared":
                        by[r["seed"]].append((r["sec"], b["sec"], a["sec"]))
                q = lambda i, j: lambda xs: sum(x[i] for x in xs) / sum(x[j] for x in xs)
                print("\t".join([f"{cls} {banked} banked {fighter}", weapon, f, str(len(by)), str(sum(map(len, by.values()))), show(boot(by, q(0, 1)), 2), show(boot(by, q(0, 2)), 2),
                                 show(boot(by, lambda xs: 100 * (q(1, 2)(xs) - 1)), 1, True)]))


if __name__ == "__main__":
    {"duels": duels, "camps": camps}[sys.argv[1]](sys.argv[2])
