# Measurements of the server lane, December 2026

Seven packets in a row: P-FIRE-LEAP-3, P-MOB-BEHEMOTH-1, P-ELITE-WINDUP-1, P-HITBOX-NEW-MODELS-1, P-ELITE-SPEED-1, P-ZOMBIE-RISE-1 and P-ZOMBIE-RISE-2. **Nothing was
tuned.** "Before" is `cloud/server-leap` (`842b083d1`: the leap changes no fight of a creature), "after" is the end of the row, P-ZOMBIE-RISE-2 (on `cloud/server-lane-open`). The hand-off reports are in [HANDOFF.md](HANDOFF.md).

## Can a hero walk out of a warning?

Before: no. Every melee elite hit in 100 % of the cases, whatever the hero did. After, at 90 u from the elite (share of blows that hit, 90 blows a number):

| Elite | Stands still | Straight out after 0.25 s | after 0.40 s | after 0.55 s | Sideways after 0.40 s | after 0.60 s |
|---|---|---|---|---|---|---|
| Wyrmling | 100 % | 0 % | 0 % | 73 % | 93 % | 100 % |
| Executioner | 100 % | 0 % | 0 % | 93 % | 100 % | 100 % |
| Gaoler | 100 % | 0 % | 0 % | 40 % | 87 % | 100 % |
| Archon | 100 % | 0 % | 0 % | 33 % | 93 % | 100 % |
| Pox Behemoth | 100 % | 0 % | 0 % | 0 % | 80 % | 100 % |
| Glacial Warden | 100 % | 0 % | 0 % | 0 % | 26 % | 86 % |
| Avalanche Troll | 100 % | 0 % | 0 % | 0 % | 57 % | 93 % |

The three that shoot, where they like to stand (300 u, 63 to 66 shots a number):

| Elite | Stands still | Straight out after 0.25 s | after 0.40 s | after 0.55 s | Sideways after 0.40 s | after 0.60 s | after 0.75 s |
|---|---|---|---|---|---|---|---|
| Ash Drake (wand) | 100 % | 27 % | 77 % | 64 % | 32 % | 9 % | 9 % |
| Rat Ogre (bow) | 100 % | 95 % | 91 % | 91 % | 59 % | 9 % | 0 % |
| Blood Saint (wand) | 100 % | 24 % | 48 % | 67 % | 56 % | 10 % | 10 % |

- **From a melee blow: straight away, and within 0.40 s.** After 0.55 s it is too late for the four with the shorter warnings.
- **Sideways hardly helps against a melee blow.** Its direction follows him for two thirds of the warning, and the blow is wide. Only an early step saves him often, and only from
  the Glacial Warden (26 % hit after 0.40 s) and the Avalanche Troll (57 %).
- **From a shot: sideways, and late.** Early in the warning the aim still follows him. From 0.60 s on only 0 to 10 % hit.
- For the Rat Ogre this is new: before, a sideways step did nothing against him (96 to 100 % hit). The two with a wand could be dodged sideways before as well (0 to 14 %).
- The Rat Ogre's warning is not announced to other players' clients (see HANDOFF.md, P-ELITE-WINDUP-1), so today nobody can see when to step.

All numbers, the shooters at 90 u and the state after the wind-ups alone: [walk-out.md](tables/walk-out.md).

## `camp_bench`: fighters who stand and strike

| | Before | After | Change and its range |
|---|---|---|---|
| Ten elite camps, Duelist, 12 camps banked, 1200 fights: died | 222 | 186 | |
| clear time | 29.9 s | 29.7 s | -1 %, -2 to +1 |
| health lost, of full | 82 % | 80 % | -2 %, -3 to -1 |
| Ordinary camps, no build, 600 fights: won, died | 514, 83 | 514, 80 | |
| clear time | 21.9 s | 22.2 s | +1 %, 0 to +3 |
| health lost | 681 | 684 | 0 %, -1 to +2 |

The ranges are 95 % of 2000 draws, over the four seeds for the elites and over the twenty kinds of camp for the ordinary ones. With four seeds that is little more than
the lowest and the highest seed.

One elite moves by more than 15 %: the **Rat Ogre**, health lost 75 to 61 % of full (-18 %, range -21 to -16). No faction and no weapon does.
Tables: [elite-camps.md](tables/elite-camps.md), [ordinary-camps.md](tables/ordinary-camps.md). By packet:

| Packet | Result | Where |
|---|---|---|
| P-MOB-BEHEMOTH-1 | the giant's camp stays within 15 % | [behemoth-giant-2026-12](../behemoth-giant-2026-12/README.md) |
| P-ELITE-WINDUP-1 | only the Rat Ogre over 15 %; in twelve whole matches of Raid bots 20 deaths in elite fights instead of 29, a hint and no proof (p = 0.09) | [elite-windup-2026-12](../elite-windup-2026-12/README.md) |
| P-HITBOX-NEW-MODELS-1 | ordinary camps won, died and clear time as in its brief (514 / 514, 83 / 80, 21.9 / 22.2 s). Health lost is not: the brief says 597 / 601, I measure 681 / 684 and could not find how the brief counted. No elite moves by more than 6 % | [hit-areas.md](tables/hit-areas.md) |
| P-ELITE-SPEED-1 | the Glacial Warden's groups within 1 % | [elite-speed-2026-12](../elite-speed-2026-12/README.md) |

## `raid_sustain`: a Raid bot against one ordinary camp

40 seeds instead of the test's 8 and 14. Cleared camps are the same in every scene. The camp of four creatures takes 24.3 s instead of 22.7 s, and the new hit areas are the only packet that can do that: the camp has no elite
and no companion, and the wind-ups leave ordinary creatures unchanged to the bit. With potions against four creatures
6 of 40 bots die instead of 3 when the bot chooses its fights carefully, and 5 and 5 when it does not; with 40 fights that is within chance. Table: [raid-sustain.md](tables/raid-sustain.md).

## How to run it again

Reports are not kept here (3 MB each); every program is deterministic for a commit and a seed.

| Table | Command, on the state before and after |
|---|---|
| elite camps | `cargo run --release -p rh-headless --features elite-bench --bin camp_bench -- --elite --fighter duelist --seeds 4 > a.json`, then `python3 compare.py a.json b.json` |
| hit areas | the same with `--seeds 3` and also `--fighter brawler` |
| ordinary camps | `camp_bench --seed 1`, then `python3 ordinary.py a.json b.json` |
| the bots' table | `python3 kind_death.py b.json` |
| whole matches | `elite_field --seeds N..N+1 --out folder/seedN.json` for each seed, then `python3 field.py before after` |
| walking out, `raid_sustain` | the head of `walk_out.rs` and of `sustain_numbers.rs` |

## What this does not show

How it feels, and what people make of it. The bench's fighters never step out of a warning and the bots hardly do, so the deaths above are those of heroes who take every blow. The column
`bot_sample` of `camp_bench` is left out: its sample of builds (`minute5_builds.json`) was out of date then.
