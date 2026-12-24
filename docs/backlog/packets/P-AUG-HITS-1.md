# P-AUG-HITS-1 — Apply the weapon hit multiplier on a real attack

## 1. ID and outcome

P-AUG-HITS-1 serves phase 2 item 13, the approved augment rework and the
owner's request to check the awards in play. Make the sword swing, draw
and spell projectile use the attacker's folded hit multiplier exactly once.

A controlled duel reproduced the issue after real grants and attack inputs.
At the same range, Here Comes the Boom slowed the sword from 10 ticks per
hit to 20, yet both hits dealt 36.14. Machine Gun shortened the interval to
5 ticks but the per-hit reduction was absent. The card tests multiplied
the folded value by hand. The actual attack never received that factor.

## 2. Dependencies

The chest review at fc71cafda and the existing P-AUG-CONTENT-1 tables.
See docs/OWNER_DECISIONS.md, Elite and augment rework (2026-11-18), and
docs/backlog/AUGMENT_ELITE_REWORK.md, Appendix A, decisions 2 and 4.

## 3. Relevant legacy paths

- packages/server/src/sim/weapons.ts:99–117 applies hitMultOf to the
  complete packet, including weapon scaling, without altering its shares.
  The result feeds startAttack at line 332.
- packages/server/src/sim/mods.ts:677–690 counts the baked multiplier
  against the outgoing row ceiling.
- packages/server/src/sim/onHit.ts:57–68 strips that multiplier for
  on-hit applications. The block path at cardHooks.ts:210 uses packetFor.

## 4. New paths

A Rust test module under cards for actual landed damage and its consumers.

## 5. Exclusive write scope

- This packet document.
- crates/rh-sim/src/cards/mod.rs (test declaration only) and
  crates/rh-sim/src/cards/weapon_hit_tests.rs.
- crates/rh-sim/src/modifiers/mod.rs, crates/rh-sim/src/build_summary.rs
  and crates/rh-sim/src/cards/on_hit.rs.

## 6. Contracts and references

C-PARITY, C-NUM, C-RNG, C-TICK, C-INPUT, C-OBS, C-DET and R-AUTH.
Use the existing folded rows selected by Tuning. D1 uses the original
packet calculation with the approved live values. The 2026-11-18 owner
decision covers the augment work after D10. No new design or balance
numbers, simulation fields, client prediction or protocol change.

## 7. Behaviour to preserve

Preserve weapon timing, damage shares, Plant Your Feet, the outgoing
ceiling, NPC attacks, spell rules, UI figures and on-hit effects. Keep
the existing legacy fixtures green. A player without either card has
the same damage packet as before. The turret retains its existing
fraction of the owner's weapon damage per second.

## 8. Acceptance checks

- In a live-rule duel, a single sword attack and a ranged attack pay
  the declared multiplier after attack-speed timing and mitigation.
  Check both the base and scaled damage paths and compare the panel.
- Bleed and block damage use the multiplier once as in legacy. Cover
  the combined cards, a planted attack at the cap and a restored shot.
- A legitimate projectile fits the bounded checkpoint envelope, and
  excessive values remain invalid. Retain allocation and parity checks.

## 9. Validation commands

Run scripts/gate.sh --oracle-check --base fc71cafda on the test branch.
On the implementation run cargo test --locked -p rh-sim --lib weapon_hit_tests,
then scripts/gate.sh --quick --base fc71cafda --oracle packet/P-AUG-HITS-1
and scripts/gate.sh --base fc71cafda --oracle packet/P-AUG-HITS-1 with
PostgreSQL enabled.

## 10. Risk and suggested model tier

High. This affects actual combat outcomes. Use the current development
model. Preserve the separate integration review for combat changes.

## 11. Known traps

The panel and Best Offense used to multiply an unadjusted packet locally.
Do not multiply twice. Compare an attack against the same cadence, since
a fast weapon can reach its minimum interval. PvP scaling depends on
the attacker's build, so isolate the card in the duel. Exercise a hit
through validate and submit instead of multiplying two reported numbers.
