# WALL-02a: shapes as half-plane data, and the first ray hit against them (test-only)

- **Serves:** not in the plan: owner approval 2026-12-17 (chat), "Start WALL-02". It continues the 2026-12-16 direction
  recorded in `docs/OWNER_DECISIONS.md` ("2D collision detail study (WALL-01), inside the D5 and D10 freeze"). That row
  says the study returns to the owner before WALL-02, and this request is the owner's answer. The plan is the owner's
  design study `docs/claude-rust-2d/Claude-Rust-2D.md` on `origin/docs/claude-rust-2d`, sections 05 (shape vocabulary,
  API roles), 06 (continuous collision: "Point and ray", "Reference before optimization") and 14 (concrete cases), with
  `Geometry-cases.json` beside it. The owner asked for WALL-02 ("pure math: point, ray, body, sweep, sliding") to be split
  into small packets. This packet is the first of them.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** `coord/WALL-01` @ `24239dd85`. WALL-01 is merged there and is not yet on the integration
  branch. Every gate call takes `--base coord/WALL-01`.
- **D-rules touched:** D1: legacy `raycast` is the oracle for every cell without detail (section 7). Partial cells are a
  new extension. · D2 n/a · **D5** (design freeze, OWNER_DECISIONS row "D5 design freeze", 2026-11-07) and **D10**
  (Rust frozen, row "D10 Unity rework", 2026-11-09): this is new Rust work inside both, authorized by the owner's
  2026-12-17 request above. The coordinator records that in the checkpoint. This packet edits neither
  `docs/MIGRATION.md`, `docs/OWNER_DECISIONS.md` nor the backlog README table. · D6/D9: none (no wire, no auth, no
  production path).

## 1. ID and outcome

When this packet lands, still under `#[cfg(test)]` only:

- **Every solid is data.** Each solid is a fixed-order list of integer half-planes in local cell coordinates. This
  covers each template 1-7, a cell without a row (the whole square) and an out-of-bounds cell (the whole square). The
  WALL-01 point rule and the new ray query both read that list. The private per-variant `Template::contains` is
  replaced (WALL-01 review).
- **The first ray hit.** `first_ray_hit(map, details, a, b, mask)` returns the earliest contact of the closed segment
  `a -> b` with a solid that blocks `mask`. The contact gives `t`, the owner cell, and the face entered with its
  outward unit normal.
- **Legacy where no detail intervenes.** With an empty table the answer is the legacy `raycast` on every segment:
  the same hit/no-hit and the same hit point, grid lines and corners included.

## 2. Dependencies

WALL-01 (merged on `coord/WALL-01`). No new crate dependency. No fixture, capture, map or wire change.

## 3. Relevant legacy paths

- `packages/shared/src/geometry.ts:39-80`, `raycast`. A nonfinite input is hit at the origin (`:41`). The start tile is
  `floor(x0 / TILE)` and a blocked start tile is hit at the origin with dist 0 (`:45-47`). A zero length is no hit
  (`:52`). The DDA uses `tMax` per axis (`:57-58`) and steps on `t > 1` (`:62`). Equal `tMax` on both axes is a corner
  crossing, where the two orthogonal neighbours are tested first: the corner squeeze (`:67`). Each entered tile is
  tested, and the hit point is the crossing point (`:65-66`, `:78`). `:36` says the ray is symmetric under swapping its
  endpoints only "for endpoints off the grid lines", which is the asymmetry of section 7.
- `crates/rh-sim/src/geometry.rs:19-124`: `raycast`, an operation-for-operation port of the above. `:132-215` is
  `ray_blocked` (the same decisions, verdict only).
- `crates/rh-sim/src/map.rs:253-258`: `TileMap::blocked`. Out of bounds blocks every mask, mask 0 included.
- `crates/rh-sim/src/collision/detail.rs` (WALL-01): `Template`, `DetailSet::shape_at`, `Template::blocks_as`,
  `point_blocked`.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition is
involved.

## 4. New paths

- `crates/rh-sim/src/collision/detail_ray_tests.rs` (the oracle; a two-line placeholder in the stub commit).

## 5. Exclusive write scope

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`.
- The `stub:` commit (oracle author) added the types and the stub function to `detail.rs` and the module line
  `#[cfg(test)] mod detail_ray_tests;` to `crates/rh-sim/src/collision.rs`. The implementer touches neither the tests
  nor `collision.rs`. Promoting the module out of `#[cfg(test)]` is a later packet.

## 6. Contracts and references

C-NUM (f64, `crate::math`, no FMA), C-INPUT (refuse nonfinite input, never panic). C-OBS, C-RNG, C-TICK and C-PARITY
are untouched: nothing in the module is reachable from a tick, an observation or the wire. ADR 0007: no
`HashMap`/`HashSet`.

### The API this packet fixes

```rust
// crates/rh-sim/src/collision/detail.rs, #[cfg(test)] for now
pub(crate) struct RayContact {
    pub(crate) t: f64,                    // in [0, 1]; the contact point is a + t * (b - a)
    pub(crate) cell: Option<u32>,         // owner cell row * w + column; None for a cell outside the map
    pub(crate) feature: Option<Feature>,  // the face entered at t; None: see "start inside" below
}
pub(crate) struct Feature { pub(crate) index: u8, pub(crate) normal: Vec2 } // fixed face index, outward unit normal
pub(crate) struct NonFinite;
pub(crate) fn first_ray_hit(map: &TileMap, details: &DetailSet, a: Vec2, b: Vec2, mask: u8)
    -> Result<Option<RayContact>, NonFinite>;
```

`RayContact` was chosen over `Contact` because `crate::systems::signatures::Contact` already exists. The study's
`first_contact` is the name WALL-02b keeps for a swept body.

### Faces: the fixed order (observable through `Feature::index` and `normal`)

Local coordinates run over the closed square [0,32]^2, x east, y south. Each face is written `nx * x + ny * y <= c`
with small integers. Every solid lists the cell square's four sides first:

| index | face | outward normal |
|---|---|---|
| 0 | west side, x >= 0 | (-1, 0) |
| 1 | north side, y >= 0 | (0, -1) |
| 2 | east side, x <= 32 | (1, 0) |
| 3 | south side, y <= 32 | (0, 1) |

Then the template's own cuts follow, from index 4 (west, north, east, south order where several):

| template | 4 | 5 | 6 | 7 |
|---|---|---|---|---|
| 1 horizontal rail | y >= 12, (0,-1) | y <= 20, (0,1) | | |
| 2 vertical rail | x >= 12, (-1,0) | x <= 20, (1,0) | | |
| 3 bevel NW | x + y >= 12, (-1,-1)/sqrt2 | | | |
| 4 bevel NE | (32-x) + y >= 12, (1,-1)/sqrt2 | | | |
| 5 bevel SE | (32-x) + (32-y) >= 12, (1,1)/sqrt2 | | | |
| 6 bevel SW | x + (32-y) >= 12, (-1,1)/sqrt2 | | | |
| 7 post | x >= 12, (-1,0) | y >= 12, (0,-1) | x <= 20, (1,0) | y <= 20, (0,1) |

A cell without a row, and a cell out of bounds, has faces 0-3 only. A solid blocks a query when its class meets the
mask: the cell's tile class for a whole cell, `Template::blocks_as` for a detail cell (LOW for 1, 2 and 7, WALL for
3-6), and every mask, 0 included, out of bounds. The point rule is unchanged: a point is blocked when every face of the
solid of its containing cell (`world_to_tile`) holds, closed, and the class meets the mask.

### The ray rule (decided here)

1. **Which cells are visited is legacy's.** These are the cells the legacy DDA visits, in its order: the start cell
   `floor(a / 32)`, every cell entered at a crossing, and at a corner crossing (equal `tMax`) the two orthogonal
   neighbours, at that instant. A cell's solid can be met only while that cell is visited. Off the grid lines this is
   the same as "every closed solid the segment touches". On a grid line it reproduces legacy's floor ownership (section
   7).
2. **Inside a visited cell, solids are closed.** The contact is the first parameter at which the segment lies in the
   closed solid, by Cyrus-Beck clipping against its faces. For each face, `den = n . d` and
   `num = c - n . (a - origin)`. A parallel face (`den == 0`) with `num < 0` excludes the solid. An entering face
   (`den < 0`) raises the lower bound to `num / den`. A leaving face (`den > 0`) lowers the upper bound. The contact
   exists when `max(0, entry) <= min(1, exit)`. Touching counts: a single point of contact (a vertex graze, a corner)
   blocks, as the study says ("closed contact blocks point rays").
3. **The feature** is the lowest-index face among those whose entry parameter equals the contact `t`.
4. **Start inside.** If the start already lies in a solid, `t = 0`. The feature is a face only when the segment enters
   through it at exactly `t = 0` (the start is on that face and moving in). Otherwise it is `None`: strictly inside,
   on a face moving out or along it, or zero length. Why: for a ray, every caller (sight, melee reach) reads only
   whether there is a contact and its `t`. `None` is the one case with no meaningful face, and the struct stays a
   single shape. The body states of the study (touching, initial penetration, no contact) belong to WALL-02b, whose
   expanded solids need them.
5. **Zero length** (`a == b`) is the point rule: `Some { t: 0, cell: the containing cell, feature: None }` exactly
   where `point_blocked(map, details, a, mask)` is true.
6. **Ties** go to the smallest `(t, cell, feature index)`. `cell` is ordered as `Option<u32>`: out of bounds (`None`)
   before every in-map cell.
7. **Nonfinite input** (any coordinate NaN or infinite) returns `Err(NonFinite)` and never panics. Legacy treats it as
   a hit at the origin, so a caller that needs legacy's verdict maps `Err` to "blocked". A Result was chosen over
   `None` because `None` would read as "clear". Huge finite coordinates are valid input: the query must terminate and
   return a contact with `t` in [0, 1].

## 7. Behaviour to preserve

- **The empty table is legacy.** For every segment and mask (0 included), `first_ray_hit(..).is_some()` equals
  `raycast(..).hit`, and when there is a hit, `a + t * (b - a)` is the hit point (within 1e-9). This holds on grid
  lines, at corners, at boundary starts and for zero length.
- **Legacy doubt, kept (flagged for the owner).** Legacy owns a grid line by `floor`. A segment running along x = 32k
  or y = 32k visits only the cells on the high side, and a segment starting on a boundary does not see a blocked cell
  on the side it moves away from (`geometry.ts:36` concedes this). A closed-solid rule would meet those cells, so the
  two rules disagree only on grid-line travel and boundary starts. This packet keeps legacy, extends the same visit
  rule to detail cells (test 2: a rail's end on x 128 is not met from column 4), and takes the closed rule inside
  visited cells. Changing this is a behaviour change with a `DEVIATIONS.md` row, in its own packet.
- **Every frozen WALL-01 test stays green unedited** (`collision/detail_tests.rs`, 19 tests): `point_blocked` keeps its
  answers when it reads the half-plane data.
- Survey of existing tests that pin what this packet touches. None conflicts, and nothing in them changes:
  - `crates/rh-sim/src/collision/detail_tests.rs` (WALL-01, 19 tests): admission, `shape_at`, and the closed point rule
    per template with its class masks. This packet re-implements the point rule over the half-plane data, and those
    answers must not move.
  - `crates/rh-sim/tests/kernel.rs::ray_blocked_equals_raycast_hit_on_a_million_segments_per_map` (`:106`) and
    `ray_blocked_equals_raycast_hit_for_every_mask_including_zero` (`:974`) pin the legacy raycast this packet uses as
    its oracle. Untouched.
  - `crates/rh-sim/tests/hitbox_geometry.rs`, `crates/rh-sim/src/collision_tests.rs`: whole-tile queries. Untouched.
- OWNER_DECISIONS search (collision, ray, sight, raycast, detail, WALL): the only row on the subject is the 2026-12-16
  WALL-01 row cited above. No row decides ray semantics for partial cells.

## 8. Acceptance checks

`cargo test --locked -p rh-sim --lib detail_ray_tests`: 11 tests. What they pin:

1. `the_planning_point_rays_p24_to_p41_and_the_warren_cut`: the 18 point-body segments of
   `Geometry-cases.json` `wall_02_segments` (P24-P41). These are rails and the post under sight (clear) and melee (hit
   at t 0.4375), the four bevels hit at t 0.375 on face 4, cut corners passable diagonally, and starts on a diagonal at
   t 0 with no feature. They also include the study's Warren ray (-14,22) -> (22,-14) local, clear for sight and
   movement. Each case was re-derived from the geometry. The planning file gives no feature; the features asserted are
   this packet's.
2. `grid_line_travel_keeps_the_legacy_floor_ownership`. Along x 96 (the owner's west edge, column 3 visited) the rail is
   met at y 108 (face 4) or, northbound, at y 116 (face 5). Along x 128 it is not met (column 4 only). The vertical
   rail gives the same result along y 96 (met at x 108) and y 128 (not met).
3. `travel_along_a_rail_edge_touches_it`: along y 108 and y 116, the owner is entered through its west side (face 0) or
   east side (face 2) at t 12/56. Half a unit outside the rail, the segment is clear.
4. `shared_corners_and_ties`. Two whole walls squeeze corner (96,96): cell 17, the lower index, wins, with face 0. A
   whole square entered at its corner reports face 0 (west before north). With the NW bevel the corner is cut, and the
   face is met at (102,102), t 0.875.
5. `grazing_a_bevel`. Along the NW diagonal from the cell above: face 1 at t 1/3. Through the vertex (12,0) only: face
   4 at t 0.5. Half a unit away: clear.
6. `a_start_in_a_solid_is_t_zero_and_names_a_face_only_when_entering_through_it`: strictly inside gives `None`. On the
   rail's face moving in gives face 4, at t 0. Moving out, moving along it or zero length gives `None`.
7. `out_of_bounds_blocks_every_mask`. A start outside the map gives `cell None`, t 0, for every mask including 0. Mask
   0 leaving the map enters the out-of-bounds cell through its north side (face 1).
8. `nonfinite_input_is_refused_and_huge_input_does_not_panic`: NaN, +inf and -inf in each coordinate give
   `Err(NonFinite)`. The segments (112.5,100.5) -> (1e300,1e300), (-1e300,5) -> (5,5) and to
   (f64::MAX, -f64::MAX) give a contact with t in [0,1].
9. `control_an_empty_table_is_the_legacy_raycast` (section 7) runs on three maps for four masks, over more than 100 000
   segments.
10. `zero_length_rays_are_the_point_rule_and_the_point_rule_is_the_half_planes`. On an 8 x 8 map holding every template
    and whole WALL/LOW cells, on a half-unit lattice that includes every grid line, three things agree:
    `point_blocked`, the test's own half-plane table, and zero-length `first_ray_hit`.
11. `the_exact_reference_agrees_on_every_general_segment`. An exhaustive reference written in the test file clips every
    solid of the 8 x 8 map and its out-of-bounds ring as integer half-planes, in exact i128 rationals, with no DDA and
    no f64 decision. It is compared with `first_ray_hit` on more than 100 000 segment/mask pairs for the boolean, `t`
    (1e-12), cell, feature index and normal (1e-12). The segments are a lattice of starts in 15 directions, plus
    segments through every grid corner, shape vertex and face midpoint in 13 directions. Those segments start or end
    on faces and pass through corners and vertices. Every segment is in general position (no endpoint on a grid line),
    where rule 1 and the closed rule coincide. Coverage floors: every cut face of every template is reached, and more
    than 1 000 contacts start inside a solid.

**On the stub** (whole tiles through `raycast`, `cell` and `feature` always `None`): 10 tests are red, each on an
assertion. The first red is `the_planning_point_rays_p24_to_p41_and_the_warren_cut`: "P25 melee meets the rail's north
face at y 108: t = 0.25 (expected 0.4375)". One test is green and pins what must not move:
`control_an_empty_table_is_the_legacy_raycast`. The oracle author ran all 11, with the 19 WALL-01 tests, green against a
throwaway implementation of `detail.rs` (not committed). Two mutations of it went red: the last face winning a tie went
red in tests 4 and 11, and dropping the corner squeeze went red in 4, 9 and 11. The oracle is satisfiable as written and
sensitive to both.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_ray_tests.rs`
- `docs/backlog/packets/WALL-02a.md`

(The two-line placeholder of `detail_ray_tests.rs` is in the `stub:` commit, as WALL-01 did. The test file declares no
`const`, so `tests/content.rs` needs no `NON_GAMEPLAY` entry.)

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail` (both WALL-01 and WALL-02a modules)
- `scripts/gate.sh --quick --base coord/WALL-01`
- `scripts/gate.sh --quick --oracle packet/WALL-02a --base coord/WALL-01`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, pure arithmetic over immutable data, no state, tick, RNG, hash, checkpoint or wire. The
risk is in the edge rules (visit set, ties, start inside, termination), and the oracle pins each of them. Escalate if
the oracle seems to need any file other than `detail.rs`.

## 11. Known traps

- **Port the legacy DDA for the visit set, do not invent one.** The decisions must equal `raycast`: the `tMax`
  formulas `(edge - a) / d` computed afresh per crossing, `t > 1` to stop, `<=` for crossing on each axis, the squeeze
  neighbours at equal `tMax`. A clean "all closed solids touched" rule fails test 2 and the empty-table control on grid
  lines.
- **Do not stop at the first blocking cell visited.** A detail cell visited first may have no contact at all. Keep
  walking until the next crossing `t` exceeds the best contact's `t`, and keep visiting cells at equal `t` (squeeze and
  diagonal) so ties resolve by `(t, cell, feature)`.
- **Terminate on huge input.** Starting at x = -1e300, every crossing `t` rounds to the same value, and a loop that
  only stops on `t > best.t` steps about 2^63 cells. The oracle author's throwaway hung exactly there. Once an
  out-of-bounds cell has been considered, nothing visited after it can win (`None` sorts first and the walk only
  leaves the map further), so it can stop. Choose any rule that terminates. The oracle requires only a contact with
  `t` in [0,1].
- **Keep ties exact.** Compute entry parameters from the integer face coefficients (`n` in {-1,0,1}, `c` an integer)
  as `num / den`, and not from normalized normals. The oracle's inputs are multiples of 0.5, so equal rationals are
  equal f64 and tie as the reference does. Normalize only the reported normal (`crate::math::sqrt`, or
  `FRAC_1_SQRT_2`).
- **Feature selection:** use a strict `>` when raising the entry bound while iterating faces in index order, so the
  lowest index wins a tie. Report a face only when the entry bound is `>= 0`. A `-0.0` from `0 / negative` counts as an
  entry at 0, and the reported `t` should then be `+0.0` (the oracle compares within 1e-12, so the sign is not pinned).
- **A post sits on FLOOR**, so `map.blocked` says clear there. Ask the detail set first (`shape_at`, then
  `blocks_as`).
- **No `const` or `static` item in `detail.rs`** (the content audit, as in WALL-01). Write the face tables as literal
  slices returned by a function or a `match`, use `TILE` for the cell size, and leave the numbers for the promotion
  packet to register.
- Do not edit the tests or `collision.rs`. Make `point_blocked` read the same half-plane data. A second, separate
  shape description defeats the packet.

## Notes for the WALL-02 split

- The visit-set rule (section 6, rule 1) is the ray's. A swept body (WALL-02b) needs a conservative corridor walk with
  a footprint stencil (study section 06, "Optimized traversal"). Whether a body's grid-line contacts keep the legacy
  floor ownership is a separate decision for WALL-02b, made against legacy `circleClear`/`segmentClear` rather than
  `raycast`.
- WALL-02b reuses the face table and the tie key. Its body states (touching, initial penetration, no contact) can be
  an enum around `RayContact`'s fields, and do not need to change this packet's API.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
