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

## 6. Contracts and references

C-NUM (f64, `crate::math`, no FMA), C-INPUT (refuse nonfinite input, never panic). C-OBS, C-RNG, C-TICK and C-PARITY
are untouched: nothing in the module is reachable from a tick, an observation or the wire. ADR 0007: no
`HashMap`/`HashSet`. ADR 0024: the foot box `Footprint::Box { hx, hy }`, ordinarily 10 x 6.

### The API this packet fixes

```rust
// crates/rh-sim/src/collision/detail.rs, appended after WALL-02a's items, #[cfg(test)] for now
pub(crate) enum BodyError { NonFinite, Extent }
pub(crate) enum BodyContact {
    Free,
    Entering { t: f64, cell: Option<u32>, feature: Feature },   // t in [0, 1)
    Penetrating { cell: Option<u32> },
}
pub(crate) fn box_clear(map: &TileMap, details: &DetailSet, p: Vec2, hx: f64, hy: f64, mask: u8)
    -> Result<bool, BodyError>;
pub(crate) fn first_contact(map: &TileMap, details: &DetailSet, a: Vec2, b: Vec2, hx: f64, hy: f64, mask: u8)
    -> Result<BodyContact, BodyError>;
```

`first_contact` is the study's name (section 05). `BodyError` replaces WALL-02a's `NonFinite` here because a body also
has a size to validate; WALL-02a's `NonFinite` and `RayContact` are unchanged. `BodyContact` is an enum, not
`Option<RayContact>`, because the study asks to "distinguish touching, initial penetration and no contact" and a
penetrating start has neither a `t` of entry nor a face.

### Solids, masks and the out-of-bounds region (WALL-02a's, unchanged)

Every solid is WALL-02a's list of integer half-planes `nx * x + ny * y <= c` in local cell coordinates: faces 0-3 the
cell square's west, north, east, south sides, then the template's cuts from index 4 (WALL-02a section 6 table). A cell
without a row, and every cell outside the map, is the whole square (faces 0-3). A solid blocks `mask` as in WALL-02a:
the tile class of a whole cell, `Template::blocks_as` for a detail cell, and every mask (0 included) outside the map.

### The body rule (decided here)

1. **Interiors, not closed sets.** The box `[x - hx, x + hx] x [y - hy, y + hy]` is blocked by a solid when the box's
   interior meets the solid's interior. Touching (a shared edge or corner) is clear. This is the rule of
   `geometry::box_clear` ("a box touching a wall face is clear", `geometry.rs:439-440`) and of legacy `circleClear`
   ("Tangent is not overlap"), and the study's "Require an interval inside the expanded interior to block motion".
2. **The expanded hull.** For a solid with faces `n . p <= c` (local origin `o` = the cell's north-west corner), the
   box centre is blocked exactly where `n . (p - o) < c + hx |nx| + hy |ny|` holds for every face, strictly. Because
   faces 0-3 are the box's own axes, the intersection of the shifted faces is exactly the Minkowski sum of the solid and
   the box (the study's "include the two box axes and all polygon edge normals"). Expanded face `k` keeps solid face
   `k`'s index and outward unit normal: the expanded hull adds no face and renumbers none. Example: the NW bevel
   `x + y >= 12` under the 10 x 6 box is `x + y > -4`; the horizontal rail `12 <= y <= 20` is `6 < y < 26`.
3. **`box_clear`** is true when no blocking solid's expanded hull contains `p` strictly.
4. **`first_contact`** clips the centre segment `a + t (b - a)` against each blocking solid's expanded hull (Cyrus-Beck
   with strict inequalities). Per face: `den = n . (b - a)`, `num = c + hx |nx| + hy |ny| - n . (a - o)`.
   - **Penetrating:** some blocking solid has `num > 0` on every face (the box at `a` overlaps its interior). The result
     is `Penetrating { cell }` with the least such owner (`None`, outside the map, before every in-map cell), whatever
     the move, zero-length included, and whatever other solid would be entered. Never `Free`.
   - Otherwise, per solid: a parallel face (`den == 0`) with `num <= 0` excludes the solid (moving along an expanded
     face, i.e. sliding, does not block). `lo` = the largest `num / den` over entering faces (`den < 0`), `hi` = the
     smallest over leaving faces (`den > 0`). The solid is **entered** at `t = lo` when `0 <= lo < hi` and `lo < 1`:
     the centre then lies strictly inside over the interval `(lo, min(hi, 1))`. So a move that only touches (a vertex
     graze, `lo == hi`), finishes touching (`lo == 1`) or starts touching and leaves is free, and a move entering from
     touching is `t = 0`.
   - **The feature** is the lowest-index face among the entering faces whose `num / den` equals `lo`.
   - **Entering** is the least `(t, cell, feature index)` over entered solids, `cell` ordered as `Option<u32>` (WALL-02a
     rule 6). With no entered solid the result is `Free`.
5. **Out of bounds** is the set of whole cells outside the map, each with faces 0-3 and `cell: None`. A box at `a`
   reaching outside the map rectangle is `Penetrating { cell: None }`. A box leaving the map enters an outside cell
   through the side facing the map (west edge: face 2, north: 3, east: 0, south: 1). Ties among outside cells go to the
   lowest face index: when a box corner crosses a grid corner of the outside row at the instant it leaves, an outside
   cell is entered at its corner and face 2 (or 0) wins over the 3 (or 1) of its neighbour. The reference found this
   (a model of the outside as four half-plane strips disagreed on 15 of 176 666 moves); it is a consequence of WALL-02a's
   cell definition and tie key, kept for consistency.
6. **Refusals.** Any of `a.x, a.y, b.x, b.y, hx, hy` (or `p.x, p.y, hx, hy`) NaN or infinite: `Err(NonFinite)`, checked
   first. A half-extent `<= 0` (`-0.0` included): `Err(Extent)`. `geometry::box_clear` treats `hx <= 0 || hy <= 0` as
   the point rule with floor ownership (`geometry.rs:445`); this packet refuses it instead, because a body has a size
   and the point rule is `point_blocked`. No caller passes a degenerate box (`archetype::FOOT` is 10 x 6).
7. **Huge finite input is valid.** The query terminates and returns a result; an entry has `t` in [0, 1). Starting
   outside the map (e.g. at x = -1e300) is penetration; a box of half-extent 1e300 or `f64::MAX` reaches outside the
   map and is penetration.

### Which cells (pinned by results only)

The set of solids considered is free. It must give the same answer as considering every solid of the map and every
outside cell. A conservative choice: every cell whose closed square meets the closed bounding box of the swept box
(`[min(a.x, b.x) - hx, max(a.x, b.x) + hx]` and the same in y), with column and row indices clamped to `-1..=w` and
`-1..=h` (an outside cell beyond the ring cannot be met first: the ring cell beside it is met strictly earlier,
because a box has a positive width), plus the rule 5 penetration check. Traversal optimisation is a later packet.

## 7. Behaviour to preserve

- **The empty table is `geometry::box_clear`.** For every point and mask (0 included) and positive extents,
  `box_clear(map, empty, p, hx, hy, mask) == Ok(geometry::box_clear(map, p, hx, hy, mask))`, on grid lines, touching
  positions and outside the map.
- **On whole tiles the exact sweep blocks only where the existing three-ray sweep blocks.** For extents whose diagonal
  is shorter than a tile, `first_contact != Free` implies `!geometry::segment_box_clear` (the three-ray sweep is
  conservative; it also blocks some grazes, because its rays are closed, which the exact sweep lets slide). The reverse
  difference was not counted.
- **Every frozen WALL-01 test stays green** (`collision/detail_tests.rs`, 19 tests) and WALL-02a's oracle
  (`collision/detail_ray_tests.rs`, 11 tests) is untouched: this packet adds items and changes none.
- Survey of existing tests that pin what this packet touches. None conflicts, and nothing in them changes:
  - `crates/rh-sim/tests/hitbox_geometry.rs` (20 references to `box_clear` / `segment_box_clear`):
    `box_clear_equals_a_dense_sample_of_the_open_box` (`:81`), `a_box_touching_a_wall_is_clear_and_one_overlapping_it_is_not`
    (`:123`), `segment_box_clear_is_sound_against_dense_sampling` (`:169`) pin the whole-tile box this packet uses as its
    control. Untouched.
  - `crates/rh-sim/tests/frost_wall_held_key.rs` (one `box_clear` use): untouched.
  - `crates/rh-sim/src/collision/detail_tests.rs`, `detail_ray_tests.rs`: untouched.
- OWNER_DECISIONS search (collision, footprint, foot box, hitbox, WALL): the 2026-12-16 WALL-01 row and the 2026-11-10
  "Decision 1: Archetype hitboxes" / DEV-009 rows (the 10 x 6 foot box). None decides the body rule for partial cells.

## 8. Acceptance checks

`cargo test --locked -p rh-sim --lib detail_box_tests`: 10 tests.

1. `the_planning_box_segments_and_the_studys_post_and_sealed_rail`: the 28 `"body": "box"` rows of `Geometry-cases.json`
   `wall_02_segments` (P01-P10, P21-P23, P42, P45-P58) with their blocked flag and first-touch `t`, plus this packet's
   cell and feature; the study's post at local x 10.5 (the three-ray sweep passes, the box enters at local y 6); the
   Warren box along (-14,22) -> (22,-14) enters through face 0 at t 1/9 (the ray clears, the box collides); the sealed
   rail (centres (16,4) and (16,28) legal, direct travel entered at t 1/12, clear once the owner is opened). Each case
   was re-derived from the geometry; the planning file gives no feature.
2. `touching_and_sliding_are_free_and_only_an_interval_inside_blocks`: sliding along the border wall and the expanded
   bevel face; a vertex graze of the post's hull (free) and the same path half a unit inside (face 4 at t 7.5/16); the
   rail's released shoulder in the sealed map (the box fits the 32-unit gap tangent to both whole neighbours, finishes
   touching the rail, enters the rail at t 0.8 or the east neighbour at t 0.96).
3. `penetration_is_reported_never_free`: inside the rail's hull moving out, along or not at all; the released half of
   the rail's cell is clear and the whole square without the row is not; sight passes the rail, melee does not; two
   walls overlapped at once report the lower cell.
4. `expanded_hull_faces_and_ties`: faces 0-3 of a whole square from each side; each bevel head-on (face 4, t 14/32);
   a hull corner (face 0 before 1); two cells at one t (the lower cell); the NW bevel releasing the corner.
5. `out_of_bounds_blocks_every_mask`: reaching outside is `Penetrating { cell: None }` for every mask; leaving under a
   mask the border does not block enters through faces 2, 3, 0, 1; leaving through the map corner gives face 2.
6. `nonfinite_and_bad_extents_are_refused_and_huge_input_terminates`.
7. `control_an_empty_table_is_the_existing_box_clear` (section 7): three maps, six extents, five masks, more than
   200 000 points on grid lines, cut lines and touching positions.
8. `box_clear_is_the_expanded_hulls_and_the_zero_length_move`: on the 8 x 8 map with every template, `box_clear`
   equals the exact reference and the zero-length `first_contact` (`Free` or `Penetrating`).
9. `the_exact_reference_agrees_on_every_move`: an exhaustive reference written in the test file expands every solid of
   the 8 x 8 map and every outside cell within two cells of it as integer half-planes and clips the centre segment in
   exact i128 rationals, with no traversal and no f64 decision. It is compared with `first_contact` on 176 666 moves
   (six extents: 10 x 6, 6 x 10, 0.5 x 0.5, 15.5 x 3, 16 x 16, 24 x 4.5; five masks) for the outcome, `t` (1e-12),
   cell, feature index and normal (1e-12). Moves run between coordinates that put a box edge on a grid line, a cut line
   or a bevel vertex and half a unit either side; three in ten along a row or column (sliding), one in five diagonal
   (through hull vertices), one in twenty zero-length. Coverage floors: every face of every kind entered (whole squares
   0-3, every template cut, outside cells 0-3), and floors on entries at t 0, penetrations, free moves that touch, exits
   from the map, cell ties and face ties.
10. `on_whole_tiles_the_exact_sweep_blocks_only_where_the_three_ray_sweep_does` (section 7), 120 000 moves.

**On the stub** (whole tiles through `geometry::box_clear` and `segment_box_clear`; entries at t 0, face 0, no cell; no
refusal): 8 tests are red, each on an assertion. The first red is
`the_planning_box_segments_and_the_studys_post_and_sealed_rail`: "P01 whole LOW: t = 0 (expected 0.15625)". Two are
green and pin what must not move: tests 7 and 10. The oracle author ran all 10, with the 19 WALL-01 tests, green against
a throwaway implementation of the WALL-02b block (not committed; WALL-02a's stub left as it is). Three mutations of it
went red: touching blocks (`lo <= hi`, `lo <= 1`) in tests 1, 2, 9, 10; the last face winning a tie in 4 and 9; a
corridor of the centre path only (no `± hx`, `± hy`) in 2, 3, 4, 5, 7, 8, 9. Modelling the outside as four strips went
red in 9 (rule 5). Debug run time of the module: about 25 s, most of it test 9.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_box_tests.rs`
- `docs/backlog/packets/WALL-02b.md`

(The two-line placeholder of `detail_box_tests.rs` is in the `stub:` commit, as WALL-01 and WALL-02a did. The test file
declares no `const`.)

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail` (WALL-01, WALL-02a and WALL-02b modules; WALL-02a's are red
  until its implementation lands)
- `scripts/gate.sh --quick --base packet/WALL-02a`
- `scripts/gate.sh --quick --oracle packet/WALL-02b --base packet/WALL-02a`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, pure arithmetic over immutable data, no state, tick, RNG, hash, checkpoint or wire. The
edge rules (strict versus closed, ties, penetration, the outside cells, termination) are each pinned. Escalate if the
oracle seems to need any file other than `detail.rs`, or any change to WALL-02a's items.

## 11. Known traps

- **Strict, everywhere.** Penetration is `num > 0` on every face; a parallel face excludes on `num <= 0`; entry needs
  `lo < hi` and `lo < 1`. One closed comparison turns sliding or a finishing touch into a block (tests 1, 2, 9).
- **Keep ties exact.** Compute `num` and `den` from the integer face coefficients, the cell origin and the extents, not
  from normalized normals; the oracle's inputs are multiples of 0.5 and its extents too, so equal rationals are equal
  f64. Raise `lo` with a strict `>` while iterating faces in index order so the lowest index wins; report `t` as `+0.0`
  for an entry at 0 (`-0.0` from `0 / negative`).
- **Penetration first, over all solids.** Do not return the first entry found while a later solid is penetrated at `a`.
- **The outside is cells, not strips** (rule 5): consider the ring of outside cells in the corridor as whole squares
  with `cell: None`, and decide "reaching outside" at `a` against the map rectangle. Do not iterate outside cells over a
  huge corridor: clamp to the ring.
- **A post sits on FLOOR**, so `map.tiles` says clear there: ask `details.shape_at` first, then `blocks_as`.
- **No `const` or `static` item in `detail.rs`** (the content audit, as WALL-01 and WALL-02a). Return face tables as
  literal slices from a function or a `match`. Once WALL-02a lands, use its face table rather than a second copy.
- **Huge input.** `b - a` can overflow to infinity (`-f64::MAX` to `f64::MAX`) and `num / den` can be NaN: make every
  decision false on NaN, and convert corridor bounds to cell indices only after clamping them in f64.
- Do not edit the tests or `collision.rs`.

## Notes for the WALL-02 split (WALL-02c: discs and sliding)

- `BodyContact`, `BodyError` and the strict/interval rule carry over to the disc. The disc's expanded hull is rounded:
  entry roots on vertex circles are irrational, so its exact reference needs a different oracle (the study suggests
  high-precision roots); the rational reference here does not extend.
- Legacy has a disc (`circleClear`, `segmentClear`), unlike the box: the disc's empty-table control is the legacy
  `circle_clear`, whose zero radius is the point rule (`geometry.ts:104`). This packet refuses a zero box extent; WALL-02c
  must decide whether a zero-radius disc is refused the same way (then `circle_clear`'s `r <= 0` branch is not
  mirrored) or is the point rule.
- At a hull vertex the reported feature is one face (lowest index). A sliding response that needs both faces at a
  corner (a contact manifold) would add to `BodyContact`, not change this packet's fields.
- The outside-cell tie of rule 5 makes the reported face at a map corner depend on grid alignment; a sliding response
  that reads the face should treat any face of an outside cell as "the map edge".

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
