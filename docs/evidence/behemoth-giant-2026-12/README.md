# The Pox Behemoth as a giant: his camp before and after (P-MOB-BEHEMOTH-1)

Before: `842b083d1` (`cloud/server-leap`). After: `bd34c9f64`, the packet's rules (the commit with this file changes one row of the bots' table, which
these two fighters do not read). Both with

```sh
cargo run --release --locked -p rh-headless --features elite-bench --bin camp_bench -- \
  --elite --kind poxBehemoth --fighter both --seeds 10 > report.json
python3 docs/evidence/cloud-server/compare.py before.json after.json --fighter duelist --column banked_12 --by reach,weapon,faction
python3 docs/evidence/cloud-server/kind_death.py after.json
```

Every number is "before / after" over the same fights (faction, weapon, seed). The first per cent in a bracket is the change, the range behind it is where
the change lies in 95 of 100 draws of the ten seeds. `**`: moved by more than 15 %. Clear time counts fights won both times.

## Against the brief

| Duelist, 12 camps banked, 300 fights | brief, before | here, before | here, after | brief's prototype |
|---|---|---|---|---|
| clear time, fights won | 28.1 s | 28.1 s | 27.1 s (-3 %) | 27.1 s |
| health lost, all fights | 749 | 749 | 714 (-5 %) | 728 |
| died | 36 | 36 | 17 | 20 |

Both numbers stay inside the 15 % the brief allows, and so does each column of banked camps.

- **More than 15 %: the wand** (20 deaths of 50 before, none after; 27 % faster, 29 % less health lost), and with it "ranged" and Sentenced. The brief expects
  it: he walks slower, so a hero who shoots from afar is reached later. The bow stays as it was (16 and 17 of 50).
- A hero with sword, axe or shield loses 7 to 14 % more health, one who shoots loses less.
- **The bots' row** (`kind_death` in `crates/rh-policy/src/bots/raid/values.rs`: deaths at 0, 6, 12 and 18 banked camps, seeds 1 to 3, all weapons): 0.533, 0.200,
  0.144, 0.111 before, which is the row that stood there, so the method is the one the table was made with; **0.600, 0.144, 0.078, 0.067** after. With all ten
  seeds: 0.620, 0.113, 0.057, 0.047 (the brief expected about 0.62, 0.10, 0.07, 0.05).

The fighters are two scripts, not people: they stand and strike and do not step out of a warning. How often one who does is hit is measured in
`docs/evidence/cloud-server/` on the last branch.

## Tables

### The Duelist, by banked camps

duelist, all, 1500 fights each, seeds 1 to 10; before / after; ** = moved by more than 15 %

| | died | clear time | health lost, of full |
|---|---|---|---|
| all | 449 / 415 of 1500 | 31.3 / 29.9 s (-4%, -6 to -3) | 77 / 77 % (+1%, -0 to +2) |
| banked_0 | 170 / 186 of 300 | 44.3 / 44.4 s (+0%, -0 to +0) | 102 / 108 % (+6%, +4 to +8) |
| banked_12 | 36 / 17 of 300 | 28.1 / 26.5 s (-6%, -7 to -4) | 59 / 57 % (-5%, -6 to -4) |
| banked_18 | 30 / 14 of 300 | 24.1 / 21.7 s (-10%, -13 to -7) | 47 / 41 % (-12%, -14 to -10) |
| banked_6 | 55 / 34 of 300 | 32.7 / 31.3 s (-4%, -6 to -3) | 77 / 77 % (+0%, -1 to +1) |
| bot_sample | 158 / 164 of 300 | 40.8 / 40.8 s (-0%, -0 to +0) | 98 / 103 % (+5%, +3 to +7) |

### The Brawler (upper bound), by banked camps

brawler, all, 1500 fights each, seeds 1 to 10; before / after; ** = moved by more than 15 %

| | died | clear time | health lost, of full |
|---|---|---|---|
| all | 323 / 247 of 1500 | 33.3 / 32.0 s (-4%, -4 to -3) | 77 / 75 % (-2%, -3 to -2) |
| banked_0 | 167 / 130 of 300 | 48.1 / 47.0 s (-2%, -3 to -2) | 109 / 108 % (-0%, -1 to -0) |
| banked_12 | 0 / 0 of 300 | 29.4 / 27.9 s (-5%, -6 to -4) | 54 / 53 % (-2%, -5 to +0) |
| banked_18 | 0 / 0 of 300 | 24.0 / 22.7 s (-5%, -6 to -4) | 39 / 38 % (-4%, -5 to -2) |
| banked_6 | 11 / 4 of 300 | 34.8 / 33.3 s (-4%, -5 to -3) | 78 / 73 % (-6%, -7 to -4) |
| bot_sample | 145 / 113 of 300 | 44.4 / 43.3 s (-2%, -3 to -2) | 104 / 103 % (-1%, -2 to -0) |

### The Duelist with 12 camps banked, the reference

duelist, banked_12, 300 fights each, seeds 1 to 10; before / after; ** = moved by more than 15 %

| | died | clear time | health lost, of full |
|---|---|---|---|
| all | 36 / 17 of 300 | 28.1 / 26.5 s (-6%, -7 to -4) | 59 / 57 % (-5%, -6 to -4) |
| melee | 0 / 0 of 200 | 27.3 / 26.7 s (-2%, -3 to -1) | 48 / 51 % (+6%, +3 to +9) |
| ranged | 36 / 17 of 100 | 31.1 / 26.0 s (-16%, -22 to -10) | 83 / 69 % (-17%, -20 to -13) ** |
| axe | 0 / 0 of 50 | 25.6 / 25.5 s (-0%, -1 to +0) | 42 / 46 % (+10%, +4 to +17) |
| bow | 16 / 17 of 50 | 27.5 / 26.6 s (-3%, -7 to -1) | 76 / 74 % (-3%, -4 to -1) |
| fists | 0 / 0 of 50 | 31.9 / 29.9 s (-6%, -9 to -3) | 60 / 59 % (-2%, -4 to -0) |
| shield | 0 / 0 of 50 | 25.7 / 25.5 s (-1%, -2 to -0) | 47 / 50 % (+7%, +2 to +11) |
| sword | 0 / 0 of 50 | 25.9 / 25.7 s (-1%, -1 to -0) | 43 / 49 % (+14%, +9 to +19) |
| wand | 20 / 0 of 50 | 34.9 / 25.4 s (-27%, -31 to -22) | 90 / 63 % (-29%, -36 to -22) ** |
| fire | 0 / 0 of 60 | 17.2 / 16.7 s (-3%, -5 to -0) | 48 / 50 % (+4%, +2 to +6) |
| frost | 2 / 3 of 60 | 40.7 / 38.1 s (-6%, -9 to -3) | 49 / 46 % (-5%, -8 to -2) |
| holy | 17 / 7 of 60 | 33.7 / 33.3 s (-1%, -2 to -1) | 86 / 87 % (+1%, -3 to +5) |
| plague | 0 / 0 of 60 | 26.1 / 23.5 s (-10%, -12 to -8) | 54 / 51 % (-7%, -11 to -3) |
| sentenced | 17 / 7 of 60 | 26.0 / 24.3 s (-7%, -9 to -4) | 59 / 49 % (-17%, -19 to -15) ** |
