# WORLD-03 — Playable natural Grand maps

- Owner-directed local demo outside the original plan, 2026-12-20. Base WORLD-02 13fe3d32b.
- High risk. Suggested implementer-opus and reviewer-opus.
- D1 default parity. D2 use the actual server pool, admitted map bytes and an explicit local join.
  Owner direction covers D5/D10 for the Rust draft. D6 and D9 interfaces unchanged.

## 1. ID and outcome

WORLD-03. Serve the compact geography in a local, opt-in server run. Support a fixed public map for
reproduction and a randomly filled pool for ordinary matches. Mix scattered ground props across real
region contacts. Keep every existing wire and gameplay admission check.

## 2. Dependencies

WORLD-01, WORLD-02, the server's normal Grand landmark maps, shipped dressing, Top 25 map admission,
production tile collision. The separately supplied quest patch is a private assembly input only.

## 3. Relevant legacy paths

- `packages/shared/src/mapgen.ts:309-324,388,464-478` and `567-579` define baseline certification.
- Existing `crates/rh-server/src/map_pool.rs` selects a ready map, and prepares that map for a board.
- Existing `crates/rh-mapdress/src/lib.rs` builds sparsely distributed filler after landmarks and clusters.

## 4. New paths

This packet, `crates/rh-server/tests/world_natural.rs`, `crates/rh-server/examples/world_export.rs`
and `crates/rh-server/src/map_pool/natural.rs`.

## 5. Exclusive write scope

Above files, `crates/rh-server/src/{runtime,main,map_pool,director/spawn}.rs`,
`crates/rh-mapdress/src/lib.rs` and proposed DEV-046 in `docs/DEVIATIONS.md`.
No client, quest implementation, fixtures, dependency or deployment changes.

## 6. Contracts and references

C-MAP, C-RNG, C-OBS, C-PARITY, C-INPUT. Existing map_anchors, coliseum_grand and dress_bake tests
check signed and legacy maps. Existing map pool tests cover private board retries and worker faults.

## 7. Behaviour to preserve

Opt in only on source-arena with --map-pool and --signature-landmarks. Keep the normal --map input.
Pre-admit a natural replacement fallback and keep the same mode through worker generation and board
repair. Fail startup on an unusable fixed seed. Never fix private streams, expose rewards or bypass
admission. Keep normal CLI defaults and admission unchanged. Blend only approved, small floor props,
without adding painted layers, new kinds, network fields or billboards. No work on the tick path.

## 8. Acceptance checks

Require exact opt-in, reject inappropriate and malformed flags, compare both modes to production
generation. Check two fixed takes, an empty-pool take, hashes, anchors, and a real mixed contact.
Compare decoration to standard dressing on the identical map. Preserve count, ground, position, tall
props, terrain, legacy kinds, variants, and flags. Repeat public exports byte for byte. Check /info,
a controlled local connection and variable play. Coordinate the separate paired Web review.

## Oracle files (read-only for implementers)

`crates/rh-server/tests/world_natural.rs`

## 9. Validation commands

`cargo test --locked -p rh-server --test world_natural`, red on packet/WORLD-03 then green, and
`scripts/gate.sh --quick --base 13fe3d32b --oracle packet/WORLD-03` followed by the full combined gate.
`cargo run --locked --release -p rh-server --example world_export -- 1 OUT_DIRECTORY` writes public
pre-board evidence for the team.

## 10. Risk and suggested model tier

High. A cold pool, board regeneration or plain --map fallback can silently yield a different profile.
Freeze a real executable and identify exactly which layer was captured.

## 11. Known traps

The generator carries anchors the arena drops. Dress before dropping the anchors. A fixed public seed
is a selection aid. A legal private board can still require repair or a different attempt. Keep full
collision tiles in the paired build and any subcell work out of production.
