# WALL-02e: fine detail shapes (any edge direction, 1-unit features, up to four convex parts per cell) for points, rays and boxes (test-only)

- **Serves:** not in the plan: owner approval 2026-12-18 (chat), "Please make sure the new rust engine works on much
  finer details." That request authorizes this new test-only Rust inside the D5 and D10 freeze. It continues the
  2026-12-17 WALL-02 row of `docs/OWNER_DECISIONS.md` and the study `docs/claude-rust-2d/Claude-Rust-2D.md` on
  `origin/docs/claude-rust-2d`, sections 01 ("Walk close to a thin rail ... Stop at the visible base of a small post"),
  05 (shape vocabulary, "Raw rows are untrusted until all applicable checks pass"), 06 ("Include the two box axes and
  all polygon edge normals") and 14 (concrete cases). First of two: WALL-02e (data, admission, point, ray, box), then
  WALL-02f (disc and slide), stacked on this packet.
- **Implementer tier:** implementer-sonnet (one crate, test-only geometry, as WALL-02a-d; section 10)
- **Reviewer:** reviewer
- **Integration base:** `coord/WALL-01` @ `abb9b9c8b` (the WALL-02 integration; `docs/agent/INTEGRATION_BRANCH` still
  names `feature/unity-rework`, which does not hold WALL-01/02). Every gate call takes `--base coord/WALL-01`.
- **D-rules touched:** D1: legacy has no partial cell at all; the loose proof is an exact rational reference over random
  fine shapes plus hand-worked cases (section 8), and the 56 frozen WALL-01/02 tests on the seven templates. · D2 n/a ·
  **D5** and **D10**: new test-only Rust inside both freezes, authorized by the owner's 2026-12-18 request above. ·
  D6/D9: none (no wire, no auth, no production path, no identity).

## 1. ID and outcome

Today a detailed cell holds exactly one convex solid from 7 fixed templates whose cut normals are axis-aligned or 45°
and whose coordinates are 12 and 20. When this packet lands, still under `#[cfg(test)]` only, a second, test-only
admission door `DetailSet::checked_fine` admits **fine rows**: a cell holds one to four convex parts, each the closed
cell square cut by up to four integer half-planes `nx*x + ny*y <= c` (local units, 32 per cell, x east, y south) with
`|nx|, |ny| <= 64` and `|c| <= 4096`. Edges may take any direction (a 1:31 slope is legal), features go down to one
world unit (a 1-unit sliver, a 1 x 1 post, a 1-unit gap) and concave shapes are unions of parts (an L, a rail plus a
post, a notched block, two posts with a gap). `point_blocked`, `first_ray_hit`, `box_clear` and `first_contact` answer
over fine rows exactly as the exact reference does, and every contact names the part it hit. The seven templates keep
their face order, indices and normals bit for bit: every WALL-01/02 test stays green unchanged.

## 2. Dependencies

WALL-01, WALL-02a-d and their fixes, merged on `coord/WALL-01` @ `abb9b9c8b`. No new crate dependency. No fixture,
capture, map, record format or wire change. WALL-02f (discs, slide) stacks on this packet.

## 3. Relevant legacy paths

Legacy has no partial cell: every solid is a whole 32 x 32 tile. What fine detail has to keep from it:

- `packages/shared/src/geometry.ts:39-48` (`raycast`): the start tile is `floor(x0 / TILE)` (high-side ownership of a
  grid line), nonfinite input is blocked at the origin. Kept by WALL-02a for every solid; unchanged here.
- `packages/shared/src/geometry.ts:86-91` (`circleClear`): "Tangent is not overlap", the rule WALL-02b took for boxes
  (touching is free, only interiors block). Fine shapes keep it: a box exactly as wide as a gap passes.
- `packages/shared/src/geometry.ts:118-127` (`segmentClear`): "a blocked tile is a TILE-sized square, so any tile
  intersecting the swept strip must cross one of the offset rays": legacy's sweep is only valid for whole tiles. A
  1-unit sliver or post fits between its rays (study section 06, "A small post can fit entirely between the rays"); the
  exact sweeps of WALL-02b have no such assumption, and this packet proves it at 1 unit.
- `crates/rh-sim/src/collision/detail.rs:152-223` (`Face`, `Solid`, `Face::normal`): faces are `i8` with |n| 1 or
  √2 (`:212-222`); `Solid` holds at most 8 faces, square sides 0-3 then cuts. `:225-235` (`solid_at`): one solid per
  cell. `:379-384` (`contact_key_less`): ties `(t, cell, face)`. `:548-571` (WALL-02b clip): each face shifted by
  `hx|nx| + hy|ny|`, which is the box's Minkowski hull only when the face list holds the part's tight axis sides (true
  for every template, false for a general part; section 11). `:593-599`: the contact normal is looked up through
  `details.shape_at`, which knows only templates.
- `crates/rh-sim/src/archetype.rs:155` (`FOOT: Half { x: 10.0, y: 6.0 }`): the caller's box, used in the named cases.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition.

## 4. New paths

- `crates/rh-sim/src/collision/detail/fine.rs`: the fine row data and its admission (`mod fine;` of `detail.rs`; the
  stub commit creates it).
- `crates/rh-sim/src/collision/detail_fine_tests.rs`: the oracle, named cases.
- `crates/rh-sim/src/collision/detail_fine_ref_tests.rs`: the oracle, exact reference and seeded sweep.

## 5. Exclusive write scope

- `crates/rh-sim/src/collision/detail/fine.rs` (replace the stub admission; the data types' shape is pinned, below).
- `crates/rh-sim/src/collision/detail.rs`: the fine-part solid lookup, the four queries over parts, the part in
  `Feature`, the general normal. WALL-01/02 items keep their signatures, and every WALL-01/02 test stays as it is.
- The `stub:` commit (oracle author) added `mod fine;`, the `part` field of `Feature` (0 everywhere), the stub types and
  `checked_fine` (admits nothing), and the two `mod` lines in `crates/rh-sim/src/collision.rs`.

## 6. Contracts and references

C-NUM (f64, `crate::math::sqrt`, no FMA), C-INPUT (refuse untrusted rows by name, never panic). C-OBS, C-RNG, C-TICK
and C-PARITY untouched: nothing here is reachable from a tick, an observation, a record or the wire. ADR 0007: no
`HashMap`/`HashSet`; no `const`/`static` item in `detail.rs` or `fine.rs` (the content audit).

### The API this packet fixes

```rust
// crates/rh-sim/src/collision/detail/fine.rs, #[cfg(test)] through detail.rs
pub(crate) struct FineRow {                 // Clone, Debug, PartialEq, Eq
    pub(crate) cell: u32,                   // row * w + column
    pub(crate) blocks_as: u8,               // TILE_WALL or TILE_LOW: the class every part blocks with
    pub(crate) parts: Vec<Vec<(i32, i32, i32)>>, // per part, its cuts (nx, ny, c): nx*x + ny*y <= c, local units
}
pub(crate) enum FineError {                 // Clone, Copy, Debug, PartialEq, Eq; `row` = position in the input slice
    TooManyRows { count: usize },
    OutOfRange { row: usize },
    Perimeter { row: usize },
    Class { row: usize },
    PartCount { row: usize },
    CutCount { row: usize, part: usize },
    Coefficient { row: usize, part: usize, cut: usize },
    EmptyPart { row: usize, part: usize },
    Duplicate { row: usize },
    Descending { row: usize },
}
impl DetailSet {
    pub(crate) fn checked_fine(map: &TileMap, rows: &[FineRow]) -> Result<DetailSet, FineError>;
}
// crates/rh-sim/src/collision/detail.rs
pub(crate) struct Feature { pub(crate) index: u8, pub(crate) normal: Vec2, pub(crate) part: u8 } // `part` is new
```

`RayContact`, `BodyContact`, `BodyError`, `NonFinite` and every query signature are unchanged. `DetailSet::shape_at`
answers `None` on a fine cell (it has no template).

### Admission (decided here)

Checks run row by row in input order; the first failing check of the first failing row is the error. Within a row:

1. `TooManyRows { count }` before any row: more rows than `w * h`.
2. `OutOfRange`: `cell >= w * h`. 3. `Perimeter`: a border cell (as templates). 4. `Class`: `blocks_as` is neither
   `TILE_WALL` (1) nor `TILE_LOW` (2). The base tile class and terrain are not checked: a fine row supersedes its whole
   base square (study section 05, "A replacement supersedes its full base square"), on FLOOR, LOW or WALL alike.
5. `PartCount`: zero parts or more than **4**.
6. For each part in order: `CutCount` (more than **4** cuts), then each cut in order `Coefficient` (`nx` or `ny`
   outside `-64..=64`, both zero, or `c` outside `-4096..=4096`; any `i32`, `i32::MIN` included, is refused without
   overflow), then `EmptyPart`: the part (the closed square intersected with its cuts) has no positive area (empty, a
   segment or a point). Zero cuts is a part: the whole square.
7. `Duplicate` / `Descending` against the previous admitted row, as templates.

**Why 4 cuts per part, not 8.** A part is then at most an octagon (4 square sides + 4 cuts), so `Solid`'s fixed
`[Face; 8]` storage holds a part unchanged and the feature indices stay disjoint: faces 0-7, disc vertices `8 + k`
(WALL-02c rule 5, used by WALL-02f), box support sides 16-19 (below). With 8 cuts a face index would reach 11 and
collide with the vertex range. Concave or many-sided outlines use more parts (4 per cell).

**Every part stays inside its cell.** The square's four sides are always faces 0-3 of every part, so a part is a subset
of its closed cell square whatever its cuts say; a cut list describing a region outside the square leaves an empty
part, refused as `EmptyPart`. The WALL-02 corridor and stencil arguments (a body meets only solids of the cells its
swept bounding box meets, plus the outside ring) therefore still hold. Test 7 would catch a part that leaked out.

### The solid of a fine cell (decided here)

- A fine cell's solid is the union of its parts; each part `p` has faces in the fixed order: square sides 0 west
  `(-1,0,0)`, 1 north `(0,-1,0)`, 2 east `(1,0,32)`, 3 south `(0,1,32)`, then its cuts `4..` in row order. Redundant
  faces are kept (they never change a point, ray or box answer, only the tie rules below see them).
- `blocks_as & mask != 0` decides whether the cell blocks; out-of-bounds cells and cells without a row are as today.
- **Normal of a face** `(nx, ny)`: axis-aligned → `(signum, 0)` / `(0, signum)`; `|nx| == |ny|` →
  `(signum(nx), signum(ny)) * FRAC_1_SQRT_2` (bit-identical to today's templates, also for `(2, 2)`); otherwise
  `(nx / L, ny / L)` with `L = crate::math::sqrt(nx*nx + ny*ny)`.
- **Point:** blocked when the owner cell (`world_to_tile`, high side, as today) blocks the mask and some part contains
  the local point (closed).
- **Ray:** each part is clipped as today's closed Cyrus-Beck; the result is the least `(t, cell, part, feature index)`
  over all parts of all visited cells, with `cell` as `Option<u32>` (`None` first) and a missing feature (start inside
  the part) before any feature. A start inside a part and on another part's face therefore reports the lower part.
- **Box:** a part `P` blocks the open box when the centre lies in the open Minkowski hull `P ⊕ box`. Its half-planes
  are every face of `P` shifted by `hx|nx| + hy|ny|` (as WALL-02b) **plus the four support sides** 16 west, 17 north,
  18 east, 19 south: `x >= xmin(P) - hx`, `y >= ymin(P) - hy`, `x <= xmax(P) + hx`, `y <= ymax(P) + hy`, where
  `xmin(P)` etc. are the extreme vertex coordinates of `P`. Their normals are the axis units. Entering is the least
  `(t, cell, part, face index)`; on a tie inside one part the lowest index wins, so a support side is reported only
  where no real face of the part lies on that side (a part whose extreme in that direction is a vertex). For every
  template the support sides coincide with a real face, so template contacts are unchanged. Penetration is the least
  cell, as today.
- **Feature `part`** is the part's position in its row (0 for every template, every whole square and every outside
  cell).

## 7. Behaviour to preserve

- Every frozen test stays green and unchanged: WALL-01 `detail_tests.rs` (19), WALL-02a `detail_ray_tests.rs` (11),
  WALL-02b `detail_box_tests.rs` (10), WALL-02c `detail_disc_tests.rs` (9), WALL-02d `detail_slide_tests.rs` (6): the
  regression guard for the templates (face order, indices, normals bit for bit, tie keys, refusals).
- Survey of existing tests that pin what this packet changes:
  - `detail_tests.rs:250` `shape_at_names_exactly_the_admitted_rows` and `:362` pin `shape_at` on template sets;
    `checked`/`checked_experimental` refusals (`DetailError`) are pinned throughout `detail_tests.rs`. Neither door
    changes; `checked_fine` is a third door with its own error type.
  - Ray, box, disc and slide tests read `Feature::index` and `Feature::normal` and construct `RayContact { .., feature:
    None }` (`detail_ray_tests.rs:989`), never a `Feature` literal: adding `part` compiles under them. No existing test
    compares a whole `Feature` with `==` against a constructed value.
  - `detail_box_tests.rs:511-517`, `detail_ray_tests.rs:366-372`: normals within 1e-12 of `n / |n|`; the exact 45°
    value is pinned by the rule above and by this packet's test 2 (bit equality of a template and its fine row).
  - Nothing outside `collision/detail*` calls these items (`#[cfg(test)]` module).
- OWNER_DECISIONS search (collision, detail, WALL, fine, shape, slope): the 2026-12-16 WALL-01 row and the 2026-12-17
  WALL-02 row. Neither decides fine shapes; the three open WALL-02 decisions (projection slide, seam stop, legacy doubts)
  are kept as they are.

## 8. Acceptance checks

To be completed with the oracle commit.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_fine_tests.rs`
- `crates/rh-sim/src/collision/detail_fine_ref_tests.rs`
- `docs/backlog/packets/WALL-02e.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base coord/WALL-01`
- `scripts/gate.sh --quick --oracle packet/WALL-02e --base coord/WALL-01`

## 10. Risk and suggested model tier

To be completed with the oracle commit.

## 11. Known traps

To be completed with the oracle commit.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
