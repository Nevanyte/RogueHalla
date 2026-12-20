# P-CARD-SPLASH-PARITY-1 — Choose the nearest valid rival for Overkill

## 1. ID and outcome

P-CARD-SPLASH-PARITY-1 serves phase 2 item 13. Complete the deferred
target selection work identified during the quest and augment sync.
A player with the same faction is still an opponent. In a duel with
two bystanders, Overkill passed over one at 201 units for one at 224.
In a generated arena with only the first kind of rival nearby, a
lethal attack after a chest choice produced no splash at 200 units.

## 2. Dependencies

P-SYNC-ORIGIN-3-fix, the approved augment rework and P-AUG-HITS-1.
See docs/MIGRATION.md at the protocol 24 quest sync and the matching
packet row in docs/backlog/AUGMENT_ELITE_REWORK.md.

## 3. Relevant legacy paths

- packages/server/src/sim/cardHooks.ts:247–265 scans standing combatants,
  skips the victim and immune or untargetable candidates, and pays the
  nearest hostile. Distances within 1e-9 use the tick rank.
- packages/server/src/sim/combatant.ts:132–159 defines standing and
  hostility, including neutral givers and an owner's zombie. Returning
  mobs remain targetable. The evasion predicate always returns false.
- packages/server/src/sim/world.ts:1082–1086 gives the original tie rank.
  The Rust origin helper maps a retained actor to the source id.

## 4. New paths

One Rust test module for the target and next-tick damage of the splash.

## 5. Exclusive write scope

- This document.
- crates/rh-sim/src/cards/mod.rs (test declaration only).
- crates/rh-sim/src/cards/overkill_target_tests.rs.
- crates/rh-sim/src/cards/after_damage.rs (Overkill resolution only).

## 6. Contracts and references

C-INPUT, C-NUM, C-RNG, C-TICK, C-DET, C-PARITY, C-OBS and R-AUTH.
Use the original selection rule with the configured card radius.
The approved rework in the 2026-11-18 owner decision sets that radius
to 260 for live games. Keep the historical tuning available for parity.
D10 and the combat integration review still apply to the final branch.

## 7. Behaviour to preserve

Leave the request, overflow formula, source shares, damage ordering,
immunity, visibility, derived flags, save format and tuning intact.
Keep streak selection separate. No additional RNG draws, exposure of
the server salt, or changes to the reward options or client.

## 8. Acceptance checks

- A sword kill selects the nearer same-faction rival. Only the excess
  lands on the next tick. Without the card both bystanders keep their HP.
- Include 260 units, exclude 261 and prevent a second splash kill
  from chaining to a third target.
- Skip dead and immune players, the holder's zombie and quest givers.
- When two opponents stand at equal distances, demonstrate two distinct
  winners under different seeded tick ranks. Preserve the ability hash
  tape, current parity fixtures and allocation checks.

## 9. Validation commands

Use the P-AUG-HITS-1 implementation as BASE. Run scripts/gate.sh
--oracle-check --base "$BASE" on the test branch. On the implementation
run cargo test --locked -p rh-sim --lib -- overkill_target_tests
splash_giver_tests ability_hash_tape_matches_the_base, then run
scripts/gate.sh --quick --base "$BASE" --oracle packet/P-CARD-SPLASH-PARITY-1
and scripts/gate.sh --base "$BASE" --oracle packet/P-CARD-SPLASH-PARITY-1
with PostgreSQL enabled. Compare the same three fights in muted Unity.

## 10. Risk and suggested model tier

High. This affects who takes damage in both tunings. Use the current
development model and retain separate integration review for combat.

## 11. Known traps

A player's faction is a character choice. It confers no team immunity.
Already dead actors can remain in the roster. Actor ids differ from
display names. The legacy tie tolerance applies only after the inclusive
radius test. Preserve all existing hook tests and captured expectations.
