# Ten elites that warn by their size: the camps before and after (P-ELITE-WINDUP-1)

Nothing was tuned. "Before / after" always means the same faction, weapon, elite and seed.

| Program | Before | After | Table |
|---|---|---|---|
| `camp_bench --elite --fighter duelist --seeds 4` | `842b083d1` (`cloud/server-leap`) | `19be19b93`, the ten rows | [12 camps banked](tables/bench-12-camps.md), [other builds](tables/bench-other-builds.md) |
| `elite_field --seeds 1..13`, whole matches of eight Raid bots at 40 Hz | `9439de9c8` (`cloud/server-behemoth`) | this commit, the ten rows and the bots' new table | [field](tables/field.md) |
| `balance_lab --human-seats --seeds 1..13 --max-ticks 6000`, all seats Raid bots | the same | the same | below |

The bench starts before the giant's packet, because the brief's own table does. The giant's packet gives numbers to him alone (one row in the table of
`manner.rs`), so for the other nine this should be the effect of this packet alone. That follows from the code; the nine were not benched in between. The giant alone is in `docs/evidence/behemoth-giant-2026-12/`.

## The bench (1200 fights each way)

- **All together:** 222 deaths before, 190 after (the brief's prototype: 197); clear time 30.0 and 29.8 s; health lost 82 and 80 %.
- **More than 15 %: one, the Rat Ogre**, health lost 75 to 63 % (-16 %, range -18 to -14). His clear time holds (+2 %). The brief's prototype showed the same (-14 %).
  A likely reason, not tested apart: he shoots with a bow, and his direction now stands for the last 0.35 s while he walks backwards.
- No faction and no weapon moves by more than 15 %. The largest is the wand, 50 deaths to 30 of 200; 8 of those 20 are the giant's (8 to 0).
- The other builds say the same: again only the Rat Ogre, with 18 camps banked (-17 %).

## The bots' table

`kind_death` in `crates/rh-policy/src/bots/raid/values.rs`, all ten rows: the share of fights that end in death at 0, 6, 12 and 18 banked camps, seeds 1 to 3, all
weapons, by `docs/evidence/cloud-server/kind_death.py`. The same method on the state before gives the ten old rows digit for digit.
`weapon_factor` in the same file was measured with the old warnings as well. The brief does not name it, so it stands; refresh it with the balance update.

## Whole matches

Twelve matches each way, about 26 elite fights in each. Over all ten elites, fights begun, camps cleared and the time to bring one down stay within the noise, and so do
ordinary camps and the length of a match. Deaths in elite fights fall from 29 to 20 (2.4 to 1.7 a match, -31 %, range -53 to -3). That is a hint, no proof: a sign-flip
test over the twelve pairs gives p = 0.09. For a single elite twelve matches are too few to say anything. No Blood Saint fight was begun in either state.

The balance lab gives the same picture over the first five minutes of twelve matches with eight Raid bots each (6000 ticks at 20 Hz):

| | Before | After |
|---|---|---|
| camps cleared, ordinary / elite | 211 / 15 | 205 / 15 |
| mean time to clear, ordinary / elite | 13.1 / 31.4 s | 13.7 / 24.0 s |
| fights begun with an elite, won by the one who began | 52, 18 | 51, 22 |
| deaths, all by whom | 1 (a player) | 2 (a player, a creature) |
| share of living time in elite fights | 3.9 % | 3.8 % |

Fifteen elite camps each way are too few to read the shorter time as an effect.

## What this does not show

The bench's fighter stands and strikes and never steps out of a warning, and the bots hardly do. So this proves that the danger over time stays, not how the blows feel. How often
a hero who does walk out is hit is in `docs/evidence/cloud-server/` on the last branch.
