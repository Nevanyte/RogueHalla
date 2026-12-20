# WORLD-04 — Remove rectangular rock remnants and measure real maps

- Owner-directed Rust world work outside the original plan, 2026-12-20. Base WORLD-03 fb3a1bcb4.
- Medium risk. Suggested implementer-opus and reviewer-opus.
- D1 preserves default parity. D2 uses a shape sample and paired generated maps.
  D5/D10 covered by the owner's geography direction. No D6 or D9 changes.

## 1. ID and outcome

WORLD-04. A sweep of the first draft found 149 rectangular groups among 2,989 new outcrops on 300
Grand maps. Prevent a weathered rock from ending as a rectangle. Prefer open contacts that place
backing nearer ordinary packs. Provide a repeatable Rust comparison across seeds and coliseum layouts.

## 2. Dependencies

WORLD-01 through 03. Preserve the team's frozen Grand-Draft01 and work on this as a separate revision.

## 3. Relevant legacy paths

- `packages/shared/src/mapgen.ts:309-324,388,464-478,567-579` for tile ownership, repair and certification.
- `crates/rh-sim/src/mapgen/geography/erosion.rs` is opt-in and has no legacy equivalent.

## 4. New paths

This packet, `crates/rh-sim/src/mapgen/geography/shape_tests.rs` and
`crates/rh-server/examples/world_survey.rs`.

## 5. Exclusive write scope

Those files plus `crates/rh-sim/src/mapgen/geography/{mod,erosion}.rs`. Same proposed DEV-045,
no extra gameplay rule, format, dependency or server option.

## 6. Contracts and references

C-MAP, C-RNG, C-PARITY. WORLD-01 through 03 retain their acceptance oracles. Only optional geography
is in scope. The terrain, camp, strict certificate and wire budget remain authoritative.

## 7. Behaviour to preserve

Small cardinally connected lenses, one rock per ordered pair and up to two groups per zone.
The whole group or none. No clipping around prior sites. No new random stream. Keep original elite
spawns, minimum spawn margins and sanctuary. The geometry does not encode private board outcomes.

## 8. Acceptance checks

Check all ten profiles, both orientations and a range of salts. No solid rectangular bounding box,
separated cells, remote tendril, missing core, repeated index, orientation bias from iteration, or
change on repeated invocation. Compare matched attempts on both layouts, check all ten pairings,
actual walk paths, occupied spawn positions, cover counts, public bytes and independent hard gates.

## Oracle files (read-only for implementers)

`crates/rh-sim/src/mapgen/geography/shape_tests.rs`

## 9. Validation commands

`cargo test --locked -p rh-sim --lib mapgen::geography::shape_tests` on stub and implementation.
`cargo run --release --locked -p rh-server --example world_survey -- grand 1 300` and
`cargo run --release --locked -p rh-server --example world_survey -- classic 1 120`.
`scripts/gate.sh --quick --base fb3a1bcb4 --oracle packet/WORLD-04` then the combined gate.

## 10. Risk and suggested model tier

Medium. Any changed silhouette can alter the admitted attempt. Keep handoffs versioned separately.

## 11. Known traps

Compare to the same attempt. Report missing pairs separately. Do not include private match data in
the offline report. Do not claim renderer fidelity from collision tests.
