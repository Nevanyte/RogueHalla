# P-SCULPTED-COURT-1

## ID and outcome

P-SCULPTED-COURT-1 serves phase 3 items 16 and 16a under D10.
Replace the high-frequency field of brick in the 3D training room with a slate and ochre wash. Distinguish the eight low cells, ordinary columns and two target variants. Preserve the public floor, contacts, openings and actor rigs.

## Dependencies

codex/sculpted-register at 3af014467. Use the existing relief and sculpture paths, training flag, shared pigment atlas and paper contact masks.

## Relevant legacy paths

The collision-only practice floor in crates/rh-sim/src/arenas.rs and its selection in crates/rh-server/src/runtime.rs. The server is the sole source of map and training mode. Legacy presentation under packages/client/src is read-only.

## New paths

One RegionRelief partial beside the existing relief graphics and two editor test sources.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/View/ArenaView.cs, ArenaView.Relief.cs and ArenaView.Build.cs
- Scripts/View/Regions/Relief/ReliefCourt.cs
- Resources/Relief/Landscape.shader and Stone.shader
- Resources/Sculpture/TrainingDummy.bytes and TrainingDummy_Shield.bytes
- Tests/Editor/SculptedCourtOracleTests.cs (frozen)
- Tests/Editor/SculptedCourtTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Room selection, visibility, all 1,536 cells, position, presentation size, offsets, shape, attack and response timing, render order and existing texture banks. Use existing materials with no extra draws. The standard style must remain available on room and mode changes.

## Acceptance checks

Require the room and training context and default-off material options. Exercise all single-cell substitutions and repeated room changes. Check screen captures for all five champions at play and study scales. Reconcile bar positions separately from physical geometry. Compare regional control views, measure the floor's spatial detail and verify identical dummy mesh, palette bounds, anchors, poses and memory size. Build the WebGL player and visit practice and all five environments.

## Validation commands

- scripts/gate.sh --quick --base 3af014467 on the packet branch
- scripts/gate.sh --quick --base 3af014467 --oracle packet/P-SCULPTED-COURT-1
- scripts/gate.sh --base 3af014467 --oracle packet/P-SCULPTED-COURT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Material updates must follow both map and session changes, including public terrain changes. Unity graphics and client tier.

## Known traps

The target positions come from Rust. Avoid permanent ground circles or decorative objects in combat space. Two dummy models share a target design but the second has its own fitted shield inset. A match may supply the same dimensions. Training cannot be inferred from dimensions.
