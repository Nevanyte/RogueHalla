# WORLD-POOL — Reuse the public layout during room preparation

- Owner-directed Rust world draft outside the original plan. Base WORLD-04 2c292d43f, 2026-12-20.
- Medium risk. Suggested implementer-opus and reviewer-opus.
- D1 unchanged, D2 compare to a full fresh selection with the same public geometry and private
  inputs. D5/D10 scoped to the local geography draft. No D6 or D9 changes.

## 1. ID and outcome

WORLD-POOL. Avoid regenerating a certified natural layout from its seed whenever admission needs
an extra encounter or lighted nave. Preserve the exact selected public layers, all private outcomes
and the fixed and random startup modes. Keep the new work away from live ticks.

## 2. Dependencies

WORLD-03 pool and WORLD-04 signed geography. No integration with the separately assembled quest work.

## 3. Relevant legacy paths

- `packages/server/src/mapPool.ts`, `packages/server/src/mapWorker.ts` make maps before a player joins.
- `crates/rh-server/src/map_pool.rs` is the reference for board preparation and repeated attempts.
- `crates/rh-sim/src/quests/board/map_admission.rs` governs the actual preparation and legal retries.

## 4. New paths

This packet and `crates/rh-server/src/map_pool/natural_tests.rs`.

## 5. Exclusive write scope

Above files and `crates/rh-server/src/{map_pool,map_pool/natural,director/spawn}.rs`.
Do not touch the client, quest planner, control API, wire, simulation or fixtures.

## 6. Contracts and references

C-MAP, C-OBS, C-RNG, C-INPUT, C-PARITY. The generator seed is independent of all private draws.
The map pool does not retain a player's selections or any encounter-specific map. Consider both a
warm worker and the ready-at-startup fallback.

## 7. Behaviour to preserve

The first acceptable layout is already known. Recover the original export from the validated
layers, tiles and its own five anchors. Run normal preparation on a copy. If unsuitable, continue
the identical public attempt sequence without retrying an already rejected layout. Preserve the
24-attempt board limit. No cache of a board, quest sites or secrets. Keep other modes unchanged.

## 8. Acceptance checks

A fixed and a queued candidate each reconstruct their original signed map, including anchors.
For a source needing repair, the result of preparation matches the prior regeneration path,
including serialized public decoration, map tiles, layers and spawns. A subsequent room reuses
the original map unchanged. Compare actual loopback joins. Keep legacy pool tests green.

## Oracle files (read-only for implementers)

`crates/rh-server/src/map_pool/natural_tests.rs`

## 9. Validation commands

`cargo test --locked -p rh-server --lib map_pool::natural_tests` red on stub then green.
`cargo test --locked -p rh-server --lib map_pool::` and existing world tests.
`scripts/gate.sh --quick --base 2c292d43f --oracle packet/WORLD-POOL` then the combined gate.

## 10. Risk and suggested model tier

Medium. Never join private data to a seed-keyed cache. Any drift in gameplay or the selected map is
a regression. This packet intentionally changes no outcomes and adds no deviation row.

## 11. Known traps

Gameplay layers omit the anchors. One map's anchors must never be paired with a different map, even
when a seed is reused. Do not hold a pool lock during admission. Keep the production fallback for
makers that cannot supply the original anchors.
