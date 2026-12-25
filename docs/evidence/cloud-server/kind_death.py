#!/usr/bin/env python3
"""kind_death.py <report.json> [fighter]: the `kind_death` rows of crates/rh-policy/src/bots/raid/values.rs from a report of
`camp_bench --elite`: the share of engaged fights that end in death, for 0, 6, 12 and 18 banked camps. The table was made with the
bench's three default seeds, so only seeds 1 to 3 of the report count."""
import json, sys

cells = [c for c in json.load(open(sys.argv[1]))["cells"] if c["seed"] <= 3 and c["engaged"]]
who = sys.argv[2] if len(sys.argv) > 2 else "duelist"
for k in dict.fromkeys(c["kind"] for c in cells):
    out = []
    for n in (0, 6, 12, 18):
        cs = [c for c in cells if (c["kind"], c["fighter"], c["camps"]) == (k, who, n)]
        out.append(f'{sum(c["outcome"] == "died" for c in cs) / max(1, len(cs)):.3f}')
    print(f'("{k}", [{", ".join(out)}]),  // {len(cs)} fights a column')
