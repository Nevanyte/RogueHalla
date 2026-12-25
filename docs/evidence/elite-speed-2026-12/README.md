# The Glacial Warden at four tiles a second: his camp before and after (P-ELITE-SPEED-1)

"Before" is the packet below (`cloud/server-hitbox`: 170 u/s, with the new warning, pause and hit area), "after" is this packet (128 u/s). Nothing was tuned.

`cargo run --release -p rh-headless --features elite-bench --bin camp_bench -- --elite --kind glacialWarden --fighter both --seeds 10`

## The groups the brief asks for

Builds with 6, 12 and 18 camps together; before / after. Clear time counts fights won both times.

| Fighter, weapons | Fights | Died | Clear time | Damage taken |
|---|---|---|---|---|
| Duelist, sword, shield, axe, fists | 600 | 19.8 / 19.5 % | 37.8 / 37.7 s | 1085 / 1079 |
| Duelist, bow, wand | 300 | 31.7 / 31.7 % | 44.3 / 44.4 s | 1265 / 1273 |
| Brawler, sword, shield, axe, fists | 600 | 20.3 / 20.7 % | 38.1 / 38.0 s | 1088 / 1079 |
| Brawler, bow, wand | 300 | 41.3 / 41.3 % | 41.7 / 41.7 s | 1339 / 1339 |

Every group stays within 1 % in clear time and damage, far inside the 15 % limit. The shooters' 7 % longer clear time in the brief is gone. The new warning and pause and the new
hit areas both came in between; which of them did it was not measured apart.

By weapon and build, with the spread over the ten seeds: [Duelist](tables/duelist.md), [Brawler](tables/brawler.md). The largest single change is the shield without a
build: clear time +7 % (range +2 to +13).

## The bots' table

His `kind_death` row stays as P-ELITE-WINDUP-1 measured it. The same method on this state gives 0.822, 0.567, 0.144, 0.000 against 0.833, 0.556, 0.144, 0.000 in the table: one fight
of 90 in the first two columns, none in the others.

## What this does not show

These fighters stand and strike. A shooter alone with him on open ground who keeps stepping back lands about twice as much as before; the brief measured that and
decided against a compensation. It was not measured again here.
