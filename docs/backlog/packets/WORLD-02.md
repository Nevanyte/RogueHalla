# WORLD-02 — Compact outcrops where the five regions meet

- Serves owner-approved Rust work outside the original plan, 2026-12-20 (compact geography and structures).
- Suggested implementer-opus and reviewer-opus. Local base WORLD-01 b9c9a56f7 on feature/unity-rework b4595dd70.
- D1 preserves legacy pins. D2 uses generated-map comparisons with an independent hard certificate.
  Owner request covers D5/D10 for Rust geography. No D6 or D9 changes.

## 1. ID and outcome

WORLD-02. Add an opt-in natural style to the existing styled, signed generator. Model the mix of adjacent
regions without moving their boundaries. Grow small asymmetric stone formations on existing plain ground
near open boundaries, using integer weathering and slope. Leave crossings and sight around starts usable.

## 2. Dependencies

WORLD-01, existing Grand and classic layouts, the signature generator and repair pipeline.

## 3. Relevant legacy paths

- `packages/shared/src/mapgen.ts:309-324,332-343,388,464-478` protects lanes, clearings and gear, repairs
  the map and numbers a zone's infill.
- `packages/shared/src/mapgen.ts:567-579` places elite bushes and gates final walks. Keep that order.

## 4. New paths

`crates/rh-sim/src/mapgen/geography/{mod,erosion}.rs`, `crates/rh-sim/tests/world_geography.rs` and this brief.

## 5. Exclusive write scope

Those paths plus `crates/rh-sim/src/mapgen/{mod.rs,pipeline/mod.rs}` and the proposed DEV-045 row
in `docs/DEVIATIONS.md`. No client or map format change.

## 6. Contracts and references

C-MAP, C-RNG, C-OBS, C-NUM, C-PARITY, ADRs 0003, 0015, 0016. Default pipeline and repair tests pin
ownership and draw order. `mapgen_signature_aprons` covers protected sites. `mapgen_guarantees` covers
styler postconditions. Strict certification recomputes final connectivity, placement and fairness.

## 7. Behaviour to preserve

Scope to decor-off styled signature maps, the server path. Leave other invocations bit-identical.
No new mutable RNG stream, client-only generator, height physics, hazard, settlement, camp quota, map
growth, landmark alteration, special collision class or bypass of existing checks. Prefer open ground
near camp approaches. Keep one tile clear on each side of a boundary. Never write into protected areas,
hazards or existing owners. Fit the current Infill record. The added obstacles can affect later loot,
path and attempt selection. All accepted maps must still pass the normal strict gates.

## 8. Acceptance checks

A straight boundary has complementary, monotone transition weights. All ten pairs have a repeatable
geological rule with symmetric lookup. Mixed weights never create another owner or a band through
the arena. On actual Grand maps compare controls at equal seed and attempt, require successful strict
certification, new compact wall groups, five-region representation, preserved landmarks and no tile
increase beyond 100 per map. Use paired samples for incidence. A plain or non-signature map must be
unaffected. Follow with a large sample before handoff.

## Oracle files (read-only for implementers)

`crates/rh-sim/tests/world_geography.rs`

## 9. Validation commands

`cargo test --locked -p rh-sim --test world_geography`. Verify red on packet/WORLD-02 and green against
it with `scripts/gate.sh --quick --base b9c9a56f7 --oracle packet/WORLD-02` and the full combined gate.

## 10. Risk and suggested model tier

High. Every additional solid participates in placement and visibility. Keep selection sparse and reversible.

## 11. Known traps

Zone slots are randomized and differ from region codes. Preserve roads, original pool pads, crates,
landmark aprons and the centre. Keep narrow-boundary candidates optional. A different accepted attempt
does not establish changes caused by one outcrop. Never use private encounter or reward data.
