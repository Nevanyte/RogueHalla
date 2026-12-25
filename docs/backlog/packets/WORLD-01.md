# WORLD-01 — Place ordinary packs against existing cover

- Serves work outside the original plan, owner approval 2026-12-20 in chat for Rust generation and tests.
- Implementer tier and reviewer suggested by risk are implementer-opus and reviewer-opus.
- Integration base is feature/unity-rework at b4595dd70 (local base by SHA, checkout behind origin).
- D1 keeps the original parity pins. D2 uses the independent strict certificate plus paired generation.
  D5/D10 cover this explicitly requested opt-in Rust work only. D6 and D9 are untouched.

## 1. ID and outcome

WORLD-01. Orient an existing normal pack towards nearby natural shelter when that strictly improves cover.
Keep every camp's clearing, roster slots, distances from its chest, pairwise spacing and elite setups.
The standard generator stays available unchanged. No new concealment, aggro or AI rule.

## 2. Dependencies

PR #105. Generation runs once per map, before the quest board and dressing. No client dependency.

## 3. Relevant legacy paths

- `packages/shared/src/mapgen.ts:350-360,388,941,961,1036` selects the formation, protects crates,
  writes both camp views and hashes the spots.
- `packages/server/src/sim/mobs.ts:151` and `mobLife.ts:98` use these slots at birth and respawn.

## 4. New paths

`crates/rh-sim/src/mapgen/pipeline/shelter.rs`, the integration test below and this packet.

## 5. Exclusive write scope

Those paths, `crates/rh-sim/src/mapgen/pipeline/mod.rs` and the proposed DEV-044 in `docs/DEVIATIONS.md`.

## 6. Contracts and references

R-AUTH, R-GAME, C-MAP, C-RNG, C-DET, C-PARITY. ADRs 0003, 0007, 0016. Existing
`spots` tests pin legacy draws and placement. `mapgen_signature_core` and pipeline pins cover default-off.
`certify/mod.rs:649-764` requires a flat cleared halo, unique slots and nearest elite.
`systems/mobs.rs:185-207` consumes the ordered slots.

## 7. Behaviour to preserve

Keep the 160 by 160 board, all existing tile, loot, feature, landmark and spawn records, existing map
streams, tick, wire and content identity. The authored map is already hashed including the positions.
Enable only on explicitly selected styled signature generation. Exclude elite packs and avoid worsening
the nearest distance to a pack for nearby spawns. Preserve the original on ties or unsuitable placements.

## 8. Acceptance checks

An unmodified pack is the negative control. On paired Grand maps observe a measurable increase in
normal mobs near real terrain walls, without any distance or non-spot metadata drift.
Verify deterministic output, both camp views, post-placement hard certification and legacy controls.

## Oracle files (read-only for implementers)

`crates/rh-sim/tests/world_shelter.rs`

## 9. Validation commands

`cargo test --locked -p rh-sim --test world_shelter`, `scripts/gate.sh --oracle-check --base b4595dd70`
on the stub, then `scripts/gate.sh --quick --oracle packet/WORLD-01 --base b4595dd70` and full integration gate.

## 10. Risk and suggested model tier

High. A different set of positions may change pulls in combat. Keep opt-in until playtesting and owner review.

## 11. Known traps

Rotating an elite or a reserved encounter changes its staging. Floor hazards, crate buffers and spawn
proximity must still be checked. A wall is physical shelter. LOW does not block sight. No private quest input.
