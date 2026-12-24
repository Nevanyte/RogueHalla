# Hand-off: cloud checks and the Fire hero's leap

```
PACKET:          none (task of docs/cloud/checks.md): not in the plan; asked for by the owner on 2026-12-24
BRANCH:          cloud/checks-1224, measured on fc142594f (the evidence is in the commits on top)
GATE:            FAIL as a list, by design: every check ran on its own. Red: see "What failed" in README.md
                 [skipped: Unity, 96 Docker source witnesses, arm64]
CHANGED:         docs/evidence/cloud-checks-1224/ only; no game code, no fixture, no dial
D-RULES:         D1: existing parity fixtures all MATCH; D2: determinism sweep passes on x86-64; D5/D6/D9: not touched
DEVIATIONS:      none
SHARED RECORDS:  none edited. Proposed for docs/MIGRATION.md: `camp_bench --pvp --check` is red since P-AUG-HITS-1
                 (first contact to down 4.175 s, at least 4.75 s asked); `minute5_builds.json` is out of date
LEGACY DOUBTS:   none
NOT ESTABLISHED: why the leap clears elite camps faster (its burst is unchanged); how the leap plays between people (all
                 fighters are bots or scripts); any effect in whole matches (balance_lab, 12 seeds: noise only);
                 determinism on arm64; the state after fc142594f, apart from the three repaired hash pins
RISKS:           a leap whose smash misses keeps the burst charged, so leaps can follow each other until one hits (most seen: 26 in one duel);
                 Fire already led in elite camps, and the leap adds 11 % (axe) and 8 % (sword)
```

The failures with cause, the numbers with their ranges and the list of what could not run are in [README.md](README.md).
