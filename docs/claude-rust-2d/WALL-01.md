# WALL-01

## ID and outcome

`WALL-01` is a proposed packet for the owner’s fine-grained 2D collision request. Define the typed, bounded detail list and a point-occupancy query under test compilation only. Demonstrate that a declared horizontal LOW rail releases its shoulders while its center still blocks movement. An empty list must preserve the full base tile. No production behavior changes in this packet.

## Dependencies

Reconfirm packet ID availability, branch, local rules and phase with the coordinator. Read `crates/rh-sim/src/map.rs` and its sibling `geometry.rs`. The packet needs no new dependency, global fixture change, Unity build or map regeneration. Use the repository’s normal Rust test toolchain.

## Relevant legacy paths

Under `packages/shared/src/` read `map.ts:13–18` for classes and masks, `map.ts:281–295` for solid and coordinate queries, `geometry.ts:39–147` for rays and sweeps and `pathfind.ts:158–235` for snap and route order. These are the source of the bare behavior. Partial cells are an intentional extension. Keep the legacy tree frozen.

## New paths

Relative to `crates/rh-sim/src/`, propose `collision/detail.rs` and `collision/detail_tests.rs`. Register both privately in the existing `collision.rs` with test compilation. The packet brief goes in `docs/backlog/packets/WALL-01.md` through the coordinator’s normal process.

## Exclusive write scope

- The oracle author adds minimal compiling signatures and module wiring in a `stub:` commit. Its point query delegates to the existing full-cell behavior. Ensure the stub is lint-clean and exercises its inputs.
- In a separate oracle commit, add the brief and the frozen `detail_tests.rs` only. This filename follows the gate’s in-crate test rule. No editable implementation source goes in that commit.
- The implementer may change only `collision/detail.rs`. Keep the module gates, tests, canonical maps, shared files and protected captures untouched. Later promotion of the module is a separate packet.

Use the private sibling module pattern already exercised by `collision_tests.rs`. Use `super::detail` in the test and expose only what it needs to the parent. The first packet must keep the existing collision tests and their fixtures untouched.

## Contracts and references

Observe C-NUM, C-INPUT, C-OBS, C-RNG, C-TICK, C-PARITY and ADR 0007. Create an in-memory 7 × 7 map with a WALL perimeter, FLOOR interior and LOW center at (3,3), cell 24, origin (96,96). Provide terrain code 2 to the test constructor. Do not bypass production layer validation. Test only structural eligibility here.

## Behaviour to preserve

The fixture’s only row is (24,1). Its strip spans local y = 12…20. Without this row the entire center cell blocks movement and melee. LOW passes sight in both versions. Preserve the original tile bytes and every cell outside this owner.

## Acceptance checks

- **First red assertion.** At world (112,100), movement must be clear with the strip. A whole-cell stub reports blocked. Test the same point without detail first to establish the control. Require an assertion failure, not a missing symbol.
- At (112,112), movement and melee block while sight passes. Both y = 108 and 116 touch the closed shape in the point query. A body’s tangency rules belong to WALL-02.
- Reject unknown or zero IDs, wrong class or terrain, out-of-range and perimeter indices, duplicates, descending order and excessive row counts. Ensure untrusted input cannot panic. Keep post ID 7 out of production.

## Validation commands

Oracle author runs `scripts/gate.sh --oracle-check` on `packet/WALL-01` and reads the actual failure. Implementer runs `cargo test --locked -p rh-sim --lib detail_tests`, `scripts/gate.sh --quick` and `scripts/gate.sh --quick --oracle packet/WALL-01`. The named test module is created by this packet. Follow the coordinator’s full-gate rules on page 16.

## Risk and suggested model tier

Use the repository’s single-area route for this isolated test module. Escalate state, determinism, cross-crate, protocol and shared identity work under CLAUDE.md. Confirm the working branch has no competing owner.

## Known traps

A test-only seam must exercise the same code promoted later. A fake always-green test or a second permanent solver defeats the purpose. Keep the red log and the implementation diff. No admitted maps yet.
