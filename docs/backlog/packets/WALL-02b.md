# WALL-02b: axis-aligned box bodies against half-plane solids: clearance and first contact (test-only)

- **Serves:** not in the plan: owner approval 2026-12-17 (chat), "Start WALL-02" and "Keep going through WALL-02c without
  stopping". It continues the 2026-12-16 direction recorded in `docs/OWNER_DECISIONS.md` ("2D collision detail study
  (WALL-01), inside the D5 and D10 freeze"). The plan is the owner's design study `docs/claude-rust-2d/Claude-Rust-2D.md`
  on `origin/docs/claude-rust-2d`, sections 05 (API roles: "earliest body contact ... Distinguish touching, initial
  penetration and no contact"), 06 ("Continuous collision", items 2 "Box" and 4 "Body boundaries") and 14 (concrete
  cases), with `Geometry-cases.json` beside it (`wall_02_segments`, `"body": "box"` rows). Second of the WALL-02 split
  (02a rays, 02b boxes, 02c discs and sliding).
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** stacked on `packet/WALL-02a` @ `74bb82408` (WALL-02a's oracle; its implementation is in progress
  in parallel). The coordinator rebases this packet's commits onto the integration branch once WALL-02a merges. Every
  gate call takes `--base packet/WALL-02a` until then.
- **D-rules touched:** D1: legacy has no box body (only the disc, `circleClear`/`segmentClear`). The oracle for cells
  without detail is the Rust ADR 0024 foot box `crate::geometry::box_clear`, which follows legacy's "tangent is not
  overlap" (section 7). · D2 n/a · **D5** and **D10**: new Rust work inside both freezes, authorized by the owner's
  2026-12-17 request above (as WALL-02a). · D6/D9: none (no wire, no auth, no production path).

## 1. ID and outcome

When this packet lands, still under `#[cfg(test)]` only:

- **Box clearance with detail.** `box_clear(map, details, p, hx, hy, mask)` answers whether the axis-aligned box of
  half-extents `(hx, hy)` centred at `p` overlaps the interior of no solid that blocks `mask`. With an empty table it is
  exactly `crate::geometry::box_clear`.
- **The first contact of a moving box.** `first_contact(map, details, a, b, hx, hy, mask)` returns one of three
  outcomes for the box whose centre moves from `a` to `b`: `Free` (touching and sliding allowed), `Entering { t, cell,
  feature }` (the earliest `t` at which the box's interior enters a solid's interior, and the face of the expanded hull
  it enters through), or `Penetrating { cell }` (the box at `a` already overlaps a solid's interior: never free).
- **Which cells are considered** is pinned by results only: an exhaustive exact reference over every solid of a tiny map
  and the out-of-bounds region agrees with `first_contact` on every move of a deterministic sweep.

## 2. Dependencies

WALL-01 (on `coord/WALL-01`) and WALL-02a (`packet/WALL-02a`; reuses its `Feature`, its face table and its tie key). No
new crate dependency. No fixture, capture, map or wire change.

## 3. Relevant legacy paths

- Legacy has no box body. `packages/shared/src/geometry.ts:88-123`, `circleClear`: "Tangent is not overlap" (`:89`), the
  strict `< r2` (`:120`); out of bounds blocks (`:89`); nonfinite input "is never clear" (`:91`, `:98`); a zero radius
  is the point rule with floor ownership (`:104`).
- `packages/shared/src/geometry.ts:124-147`, `segmentClear`: end discs plus the centre ray and offset rays, which "errs
  on the blocked side only for exact grazes" (`:126-129`): legacy's own intent is that a graze is clear.
- `crates/rh-sim/src/geometry.rs:439-461`, `box_clear` (ADR 0024, Rust only): a tile counts only when it overlaps the
  box's open interior (`:439-440`); nonfinite is not clear (`:442`); `hx <= 0 || hy <= 0` is the point rule (`:445`).
- `crates/rh-sim/src/geometry.rs:463-498`, `segment_box_clear` / `segment_box_rays_clear`: end boxes plus three rays
  (centre and two silhouette corners). Valid only for whole tiles ("because the box diagonal is shorter than a tile",
  `:465`); a post 8 wide fits between the rays (study section 14, "Post").
- `crates/rh-sim/src/archetype.rs:155` (`FOOT: Half { x: 10.0, y: 6.0 }`): the caller dimensions; `geometry.rs:376-437`
  `Footprint::Box { hx, hy }`.
- `crates/rh-sim/src/collision/detail.rs` (WALL-01 + WALL-02a): `Template::blocks_as`, `DetailSet::shape_at`,
  `point_blocked`, `Feature`, `NonFinite`, the face table of `docs/backlog/packets/WALL-02a.md` section 6.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition.

## 4. New paths

- `crates/rh-sim/src/collision/detail_box_tests.rs` (the oracle; a two-line placeholder in the stub commit).

## 5. Exclusive write scope

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`, and inside it only the WALL-02b block
  appended at the end of the file (it may add private helpers there, and may call WALL-02a's items; it does not change
  WALL-02a's items, so the two packets merge without conflict).
- The `stub:` commit (oracle author) appended the WALL-02b types and stub functions to `detail.rs` and the module line
  `#[cfg(test)] mod detail_box_tests;` to `crates/rh-sim/src/collision.rs`.

## Notes for the WALL-02 split
<!-- filled below once the oracle is written -->
