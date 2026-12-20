# WALL-02a-fix: a ray that starts far outside the map is a contact at t = 0 and never panics

- **Serves:** not in the plan: owner approval 2026-12-17 (chat, "Start WALL-02"; "Keep going through WALL-02c without
  stopping"). Review note 1 of WALL-02a (reviewer, LAND WITH NOTES).
- **Implementer tier:** implementer-sonnet · **Reviewer:** reviewer
- **Integration base:** `coord/WALL-01` @ `89d92100b` (WALL-02a merged). Gate with `--base coord/WALL-01`.
- **D-rules:** as WALL-02a (D1: legacy `raycast` returns a hit at the origin for an out-of-bounds start; D5/D10 under
  the owner's request; no wire, no production path).

## Defect

`first_ray_hit` (`crates/rh-sim/src/collision/detail.rs`) with a start far outside the map: `floor_i64` saturates,
the local start coordinate is garbage, the start cell's clip returns no contact, so the out-of-bounds early return never
fires and the walk steps from a saturated index; `edge` computes `t + 1` and overflows (a panic in a debug build, a
wrapped index in release). Observed: (1e300,5)->(1.5e300,5) panics; (-1e300,5)->(-1.5e300,5) returns `Ok(None)`
(clear); (1e300,1e300)->(5,5) returns t = 1. Packet WALL-02a section 7 says an out-of-bounds start is a contact at
t = 0; C-INPUT says untrusted finite input never panics.

## Oracle

`crates/rh-sim/src/collision/detail_ray_tests.rs`, test
`a_far_out_of_bounds_start_is_an_immediate_contact_and_never_panics` (appended; the rest of the file is unchanged):
ten far starts, every mask: no panic, `Ok(Some(c))` with `c.t == 0.0` and `c.cell == None`. The face is not pinned for
these (the local start is not representable).

## Write scope

`crates/rh-sim/src/collision/detail.rs` only. Suggested fix (reviewer): after computing the start cell, if it is out of
the map return the t = 0 out-of-bounds contact at once (face from the clip only when the local start is representable,
otherwise `None`), and make the index stepping in `edge` saturating or i128 so no path can overflow.

## Acceptance

`cargo test --locked -p rh-sim --lib detail` green (all WALL-01, WALL-02a and this test);
`scripts/gate.sh --quick --oracle packet/WALL-02a-fix --base coord/WALL-01` passes.
