# P-ELITE-SPEED-1: the Glacial Warden carries his ice at four tiles a second

- **Serves:** not in the plan: coordinator 2026-12-23 from the owner's direction that weight must be felt; the figure carries about 80 kg of ice
- **Implementer tier:** implementer-opus (`rh-sim` combat numbers) · **Reviewer:** reviewer-opus
- **Integration base:** the merge of P-HITBOX-NEW-MODELS-1 (branch `packet/P-ELITE-SPEED-1-v2`, stacked on `packet/P-HITBOX-NEW-MODELS-1-v2`)
- **D-rules touched:** D1 loose proof · D2 `camp_bench --elite` · D5 owner-directed · D6/D9 none

## 1. ID and outcome

Under `HitboxMode::Archetypes` the Glacial Warden walks 128 u/s, 4.0 tiles a second, instead of 170 (5.3). Only he: the Executioner, the
Avalanche Troll and the Gaoler keep their pace, the Pox Behemoth has his own. Nothing else about him changes.

## 2. Dependencies

P-ELITE-WINDUP-1: his row in `manner.rs` exists. This packet fills its optional `move_mult`.

## 3. Relevant paths and what was measured

- Legacy: `packages/shared/src/mobs.ts:104-110` (role `grunt`, move x 1.0), `:123-170` the elites. No creature has a pace of its own: deliberate difference.
- `crates/rh-sim/src/systems/mobs.rs` `role_move` reads `Manner::move_mult` since P-MOB-BEHEMOTH-1. His role is Grunt, his weapon the shield (reach 96 u).

**His camp, fighters who stand.** `camp_bench --elite --kind glacialWarden --seeds 10`, builds with 6, 12 and 18 camps, today's pace / 4.0 tiles:

| Fighter, weapons | fights | died | clear time | damage taken |
|---|---|---|---|---|
| Duelist, sword shield axe fists | 600 | 18.2 / 18.0% | 37.8 / 37.7 s | 1074 / 1069 |
| Duelist, bow wand | 300 | 34.0 / 32.0% | 42.2 / 44.9 s (+7%) | 1266 / 1259 |
| Brawler, sword shield axe fists | 600 | 20.2 / 19.8% | 38.0 / 37.8 s | 1087 / 1074 |
| Brawler, bow wand | 300 | 43.0 / 43.0% | 41.9 / 42.0 s | 1335 / 1333 |

**His camp, a shooter who steps back** (throwaway fighter: away inside 260 u, shoots to 400 u; 6 seeds, 180 fights with a build): died 168 / 170, cleared 9 / 8, damage taken
1270 / 1270. The rest of his camp decides that fight.

**Alone on open ground, a shooter who steps back** (no build, 60 s, 20 fights a cell; damage dealt to him / taken from him):

| He | bow, back at 150 u | bow, 200 u | wand, 150 u | wand, 200 u |
|---|---|---|---|---|
| 5.3 tiles | 337 / 25 | 234 / 18 | 356 / 0 | 208 / 0 |
| 4.9 tiles | 433 / 40 | 323 / 23 | 527 / 4 | 297 / 0 |
| 4.5 tiles | 578 / 54 | 437 / 28 | 665 / 43 | 376 / 0 |
| **4.0 tiles** | 655 / 61 | 380 / 28 | 776 / 43 | 485 / 0 |
| 4.0, reach 112 u | 707 / 90 | 458 / 31 | 799 / 81 | 466 / 0 |
| 4.0, reach 128 u | 957 / 322 | 513 / 42 | 1182 / 249 | 466 / 0 |

**Decision: no compensation.** In every group of his camp he stays within 15% of today with the pace alone, so there is nothing to give back there. What he loses
is one case: a shooter alone with him on open ground lands about twice as much. In 60 s nobody without a build brought him down there at any of these paces (0 of 20 in each cell); only the reach of 128 u brought him close enough to die, 4 of 20.
Three cures were tried and none closes that gap:

| Tried | Result |
|---|---|
| longer reach | does not slow the shooter's damage; at 128 u he hits up to 13 times as hard as today and stands farther off than his shield shows |
| shield held up while he walks (a share of a frontal shot is stopped) | half stopped: 6 to 16% less damage; even a perfect shield, 15 to 41% less. Many shots meet him when he raises a blow, stands, or has turned for home |
| a pace between | the gap grows evenly from 4.9 tiles down; there is no pace at which it closes |

If the owner wants the lone shooter answered, that is a new ability (a rush, a thrown shard), for his balance update.

**Measure this first:** the numbers above were taken with a warning of 0.65 s and a pause of 1.39 s (the camp and the reach lines) before P-ELITE-WINDUP-1 went to 0.99 and 1.98 s. The lone
chase was tried again with the new timing: 5.3 / 4.0 tiles gave 304 / 768, 255 / 396, 300 / 923, 223 / 508 dealt, the same picture.
Run the command of section 8 on the merge below this packet and with it. A group that moves by more than 15% goes to the coordinator before anything is tuned.

## 4. New paths

`docs/evidence/elite-speed-2026-12/` (bench tables).

## 5. Exclusive write scope

- `crates/rh-sim/src/manner.rs` (his row), `constants.rs` (one row, `GLACIAL_WARDEN_MOVE_MULT` 0.753)
- `crates/rh-sim/tests/content.rs`: golden hash only; what `scripts/regolden-content.sh` rewrites
- `crates/rh-policy/src/bots/raid/values.rs`: his `kind_death` row, if the bench moves it
- the evidence folder

## 6. Contracts and references

Content hash changes. No save, state hash layout or wire format changes. **Proposed DEVIATIONS row (unsigned):** balance: the legacy Glacial Warden walks 170 u/s (`mobs.ts`, role
grunt). Under `HitboxMode::Archetypes` he walks 128 u/s. Legacy circle unchanged. Reversal: drop `move_mult` from his row.

## 7. Behaviour to preserve

`LegacyCircle`, every other creature and every hero: bit for bit. Chill, slow and haste work on his new pace as on any other. No RNG draw, no allocation.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-ELITE-SPEED-1-v2 --regen-fixtures --allow-artefacts`; `scripts/regolden-content.sh --check`
- `cargo run --release -p rh-headless --features elite-bench --bin camp_bench -- --elite --kind glacialWarden --fighter both --seeds 10`, before and after:
  deaths, clear time and damage taken, melee and ranged fighters apart, within 15%.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/glacial_warden_pace.rs`: his pace at 50 and 25 ms, the content row; every other elite and the legacy circle as they were (a fence)
- `docs/backlog/packets/P-ELITE-SPEED-1.md`, `docs/backlog/packets/P-ELITE-SPEED-1.prototype.patch` (applies on the three prototypes below it)

Existing tests that pin what changes: the content hash and its copies, as in P-MOB-BEHEMOTH-1. None pins his pace.

## 9. Validation commands

`cargo test -p rh-sim --test glacial_warden_pace`

## 10. Risk and suggested model tier

Small: two rows of data.

## 11. Known traps

- The constant is a registered content row, so the hash moves; do not write 0.753 into the table by hand.

## 12. The client packet that goes with it (not here)

His walk is drawn for 5.3 tiles a second; at 4.0 his feet would slide. The figure's walk cycle for 128 u/s lands in the same release.
