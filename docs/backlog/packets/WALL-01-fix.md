# WALL-01-fix: a terrain layer shorter than the grid reads zero, and admission never panics on it

- **Serves:** the one note of the WALL-01 review (reviewer, 2026-12-16, LAND WITH NOTES), under the same owner approval
  as WALL-01: not in the plan, owner approval 2026-12-16 (chat). See `WALL-01.md` for the owner's words.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** `coord/WALL-01` @ `768a52353` (WALL-01 merged on `origin/feature/unity-rework` @ `28aca146c`).
  This packet is stacked on that unmerged branch, so every gate call takes `--base coord/WALL-01`.
- **D-rules touched:** D1 n/a · D2 n/a · D5 and D10 as WALL-01 (new Rust inside the freeze, authorized by the owner's
  2026-12-16 request; the coordinator records it in the checkpoint) · D6/D9 none.

## 1. ID and outcome

`DetailSet::checked` and `checked_experimental` read a cell's terrain code with a direct index
(`crates/rh-sim/src/collision/detail.rs:132-134`, `layers.data().terrain[cell as usize]`). The test constructor
`TileMap::source_terrain_fixture` attaches a terrain list of any length, so a list shorter than `w * h` makes admission
panic. When this packet lands, a cell past the end of the terrain list reads terrain 0, the same reading WALL-01 pinned
for a map without layers, and no row list panics on such a map. The module stays `#[cfg(test)]`; no production
behaviour changes.

## 2. Dependencies

WALL-01 (merged on `coord/WALL-01` @ `768a52353`).

## 3. Relevant legacy paths

- `packages/shared/src/map.ts:436-448`: `mapFromTiles` defaults terrain to a zeroed layer. Zero is the legacy reading
  of "no terrain recorded for this cell" (cited by WALL-01 section 3; verified there at `28aca146c`).

Rust:

- `crates/rh-sim/src/collision/detail.rs:132-134`: the direct index.
- `crates/rh-sim/src/map.rs:433-439` `TileMap::source_terrain_fixture` and `crates/rh-sim/src/mapdata/mod.rs:144-147`
  `source_terrain_fixture`: the terrain list is stored as given; only the other grids are sized `w * h`.
- `crates/rh-sim/src/mapdata/validate.rs:151`: production admission checks the terrain length, so a short list cannot
  reach an admitted map. The panic is reachable only through the test constructor.

## 4. New paths

None.

## 5. Exclusive write scope

- `crates/rh-sim/src/collision/detail.rs` only.

## 6. Contracts and references

- C-INPUT as WALL-01 states it for this module: admission refuses with a typed error and never panics.
- WALL-01 section 8, check 9: a map without admitted layers reads terrain 0 everywhere. This packet extends the same
  reading to cells a short list does not cover.

## 7. Behaviour to preserve

- All 18 tests of WALL-01 in `crates/rh-sim/src/collision/detail_tests.rs` stay green and unchanged.
- A cell the terrain list does cover still reads its own code (the oracle pins a list of 25 codes, which covers the
  centre cell 24).
- No new error variant, no change to the order of checks, no numeric `const` or `static` (WALL-01 section 11).

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/WALL-01-fix --base coord/WALL-01` passes.
- `cargo test --locked -p rh-sim --features trusted-status-probes --lib detail_tests`: 19 tests pass. The new one,
  `a_terrain_layer_shorter_than_the_grid_reads_zero_beyond_its_end`, pins on 7 x 7 maps built by `TileMap::from_rows`
  with a terrain list attached by the test constructor:
  1. lists of 0, 3 and 24 codes (none covers cell 24): a rail on the LOW centre is `WrongTerrain { row: 0 }`, a bevel on
     the WALL centre is admitted;
  2. a list of 25 codes, all 2 (it covers cell 24): the rail is admitted, the bevel is `WrongTerrain { row: 0 }`;
  3. with the empty list, every single row over cells 0..=60 and ids 0..=8 returns through both doors without a panic.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_tests.rs` (one test added; the 18 tests of WALL-01 are unchanged)
- `docs/backlog/packets/WALL-01-fix.md`

On `coord/WALL-01` the new test is red by the defect itself: `index out of bounds: the len is 0 but the index is 24`
at `detail.rs:134`. The other 18 are green.

## 9. Validation commands

- `cargo test --locked -p rh-sim --features trusted-status-probes --lib detail_tests`
- `scripts/gate.sh --quick --oracle packet/WALL-01-fix --base coord/WALL-01`

## 10. Risk and suggested model tier

`implementer-sonnet`, the tier of WALL-01: a one-expression change in one file.

## 11. Known traps

- Read past the end as 0; do not add a refusal for it. The rows are the untrusted input here, not the map, and a typed
  "bad map" error would change the API WALL-01 fixed.
- Keep the class check before the terrain read, as WALL-01 pins.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
