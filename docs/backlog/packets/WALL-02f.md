# WALL-02f: discs and the slide over fine detail shapes (test-only)

- **Serves:** not in the plan: owner approval 2026-12-18 (chat), "Please make sure the new rust engine works on much
  finer details." That request authorizes this new test-only Rust inside the D5 and D10 freeze. Second of two after
  WALL-02e (fine shapes for points, rays and boxes), on the 2026-12-17 WALL-02 row of `docs/OWNER_DECISIONS.md` and the
  study `docs/claude-rust-2d/Claude-Rust-2D.md` on `origin/docs/claude-rust-2d`, sections 06 item 3 ("Disc. A circular
  expansion has rounded corners ... vertex-circle roots in the appropriate vertex region") and item 4 ("A tangent foot
  can leave, slide or finish touching").
- **Implementer tier:** implementer-sonnet (one crate, test-only geometry; section 10)
- **Reviewer:** reviewer
- **Integration base:** stacked on `packet/WALL-02e` (WALL-02e's oracle; its implementation is not written yet). **The
  implementer starts only after WALL-02e's implementation has merged** and the coordinator has rebased this branch onto
  it: discs and slides over fine rows need `checked_fine`, the parts in `solid_at` and the support sides, which are
  stubs here. Every gate call takes `--base packet/WALL-02e` until then.
- **D-rules touched:** D1: legacy has no partial cell; the loose proof is an exact-predicate reference for discs, an
  exact rational reference slide, and hand-worked cases (section 8); the 15 frozen WALL-02c/02d tests keep the
  templates. · D2 n/a · **D5** and **D10**: new test-only Rust inside both freezes, authorized by the owner's
  2026-12-18 request above. · D6/D9: none (no wire, no auth, no production path, no identity).

## 1. ID and outcome

When this packet lands, still under `#[cfg(test)]` only, `disc_clear`, `first_disc_contact` and `slide_box` answer over
WALL-02e's fine rows (up to four convex parts per cell, cuts of any direction with coefficients up to 64, features
down to one unit) exactly as their references do: a disc of radius 12 passes between posts 24 apart and is stopped by
posts 23 apart, meets the rounded corner of a slanted vertex, is stopped by a 1-unit sliver in one long move; a box
slides along a 1:31 slope without sticking, stops in an L's inner corner and rounds its outer corner; parts across a
cell boundary behave as one surface. Every contact names its part. The templates keep their disc and slide results
bit for bit.

## 2. Dependencies

WALL-02e (oracle on `packet/WALL-02e`; its implementation must merge before this packet's implementer starts), and
through it WALL-01 and WALL-02a-d. No new crate dependency, no fixture, capture, map, record format or wire change.

## 3. Relevant legacy paths

- `packages/shared/src/geometry.ts:86-91` and `:118-127` (`circleClear`, `segmentClear`): "Tangent is not overlap";
  the sweep's correctness argument assumes "a blocked tile is a TILE-sized square". A 1-unit post fits between its
  rays; the exact disc sweep of WALL-02c has no such assumption, and this packet proves it for fine shapes.
- `packages/shared/src/walk.ts:144-155` (`moveDisc`, X then Y; a blocked axis loses its velocity): the live movement.
  The projection slide of WALL-02d is a test-only primitive; open decision 1 of the WALL-02 MIGRATION entry (projection
  vs X then Y) is unchanged here.
- `crates/rh-sim/src/collision/detail.rs` (WALL-02c, 02d): `DiscEdge` and `disc_edges` (the polygon of a solid by
  clipping each face line against the others; `unit` is 1 or √2), `first_disc_contact` (offset-edge roots
  `N . p = c + r |N|`, vertex roots, the vertex found by `edges.iter().flatten().find(|m| m.start == v)`), `slide_box`
  (projection `d - (d . n) n` with `feature.normal`).
- `crates/rh-sim/src/constants.rs:82` (`PLAYER_RADIUS: f64 = 12.0`), the disc callers use; `archetype.rs:155` the foot.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition.

## 4. New paths

- `crates/rh-sim/src/collision/detail_fine_disc_tests.rs`, `crates/rh-sim/src/collision/detail_fine_slide_tests.rs`
  (the oracle; two-line placeholders in the stub commit).

## 5. Exclusive write scope

- `crates/rh-sim/src/collision/detail.rs`: the WALL-02c disc block (`DiscEdge`, `disc_edges`, `first_disc_contact`) and,
  if needed, the WALL-02d slide block, over WALL-02e's parts. WALL-01/02 items keep their signatures, and every
  WALL-01/02/02e test stays as it is.
- `crates/rh-sim/src/collision/detail/fine.rs` only if a helper of WALL-02e's part geometry is reused.
- The `stub:` commit (oracle author) added the two `mod` lines to `crates/rh-sim/src/collision.rs` and the placeholders.

## 6. Contracts and references

C-NUM (f64, `crate::math::sqrt`, no FMA), C-INPUT (refuse nonfinite input, never panic). C-OBS, C-RNG, C-TICK and
C-PARITY untouched. ADR 0007. No `const`/`static` item in `detail.rs` (the content audit).

### The API

Unchanged: `disc_clear`, `first_disc_contact`, `slide_box`, `BodyContact`, `Slide`, `Feature` (with WALL-02e's
`part`).

### The disc rule over parts (decided here)

1. Each part of a fine row is a convex polygon (WALL-02e section 6: square sides 0-3, then cuts). Its edges are the
   faces that bound a positive length of it, walked clockwise on screen (x east, y south; the part on the walker's
   right; the tangent of face `(nx, ny)` is `(-ny, nx)`, from the edge's start to its end).
2. The disc of radius `r` at `p` overlaps a part when `dist(p, part) < r` (touching is free), WALL-02c rule 2.
3. Entry as WALL-02c rule 4, per part: offset-edge roots on `N . p = c + r |N|` with `|N| = sqrt(nx² + ny²)` (any
   integer normal), inside the edge's closed slab, moving inward; vertex-circle roots in the vertex's open region.
4. **Features.** An edge is `Feature { index: k, normal: face k's unit normal (WALL-02e's rule), part }`. A vertex is
   `Feature { index: 8 + k, normal: (p(t) - v) / r, part }`, where `k` is the **lowest** face whose edge ends at `v`
   walking clockwise (for a polygon with no duplicate face line this is the one edge arriving at `v`, WALL-02c rule 5;
   a cut repeating a square side, as `rect(0, ..)`, gives two edges on one line, and the lower face names the
   vertex). A junction is the edge (closed slab), WALL-02c rule 5.
5. **Ties:** the least `(t, cell, part, feature index)`; penetration is the least cell (`None` first).
6. Out-of-bounds cells, refusals, huge input: WALL-02c rules 6-8, unchanged.

### The slide over parts (decided here)

WALL-02d's rule, unchanged: legs of `first_contact` (now over parts, with the support sides), projection off the
contact's **unit** normal, at most four contacts, the end always clear. With general normals the projection is never
exact in f64: **a leg along a face must not stick** (section 11, second trap). Pinned by the slope case and the exact
reference (end within 1e-9).

### Decisions for the owner

- **The seam stop repeats on fine parts.** A box arriving with its corner exactly on the point where two cells' parts
  meet (a sliver split at a cell boundary), from the side where the lower cell's inner face is reported, stops at the
  seam (test 3 of the slide file: ends at (106, 106) instead of sliding to (96, 106)); the mirrored arrival slides.
  This is WALL-02 open decision 2 (the WALL-02 MIGRATION entry, "Seam stop") on fine shapes; pinned as the rule gives
  it, not fixed here.

## 7. Behaviour to preserve

- Every frozen test stays green and unchanged: WALL-01 (19), 02a (11), 02b (10), 02c (9), 02d (6), and WALL-02e's 14.
- Survey of tests that pin what this packet changes: `detail_disc_tests.rs` (9: the template disc features, `unit`
  values 1 and √2 implicitly through `t`, vertex indices 8-15, junctions) and `detail_slide_tests.rs` (6: slide ends on
  templates, the seam stop of WALL-02d test 4). This packet's tests 4 (`templates_as_fine_rows_give_the_template_disc_
  contacts`) and the slide file's test 4 compare the fine path with the template path bit for bit. No conflict.
- OWNER_DECISIONS search (disc, slide, seam, collision, WALL, fine): the 2026-12-16 and 2026-12-17 rows only; the three
  open WALL-02 decisions stay open.

## 8. Acceptance checks

Eleven tests, all in the two oracle files. Named cases on a 7 x 7 floor map, owner cell 24 at world (96, 96); local
coordinates in a cell are 0..32, `rect(x0, y0, x1, y1)` is WALL-02e's helper.

`detail_fine_disc_tests.rs` (radius 12 unless stated):

1. `one_unit_slivers_stop_a_disc`: sliver `rect(0,16,32,17)`, disc from (112,50) to (112,180): t 50/130, face 5,
   normal (0,-1). At x 133 (5 east of the end vertex): its rounded corner, t (62 - √119)/130, index 13 (8 + face 5),
   normal (5, -√119)/12. The 1:31 sliver `x - 31y <= -496`, `-x + 31y <= 527`: t (46 + y)/130 with
   y = (512 - 12√962)/31, face 4, normal (1,-31)/√962. Ending tangent is free.
2. `gaps_at_exact_disc_width`: posts `rect(3,16,4,17)` and `rect(28,16,29,17)` (gap 24): free, and `disc_clear`
   between them; gap 23 (`rect(27,..)`): part 1's corner, index 12, t (62 - √23)/130, normal (-11, -√23)/12, not
   clear. Across cells 23 and 24 (posts at world 91..92 and 116..117 / 115..116), the disc at x 104: same answers,
   cell 24 part 0.
3. `slanted_vertices_are_rounded_corners`: roof `x + 2y <= 52`, `-x + 2y <= 20` (apex (16,18)), disc moving north
   from (112,170) to (112,110): the apex circle, t 11/15, index 12, normal (0,1); the tripled cuts give the same; clear
   at distance exactly 12, not at 11.875. The vertex region of a slanted part; the exact-equality lookup trap (section
   11) is caught by test 6, whose shapes have vertices f64 does not reach from both edges.
4. `concave_corners_seams_and_cell_bounds_for_discs`: the L (parts `rect(4,20,28,28)`, `rect(4,4,12,28)`), radius 4
   from local (24,8) to (8,24): t 0.5, part 0, face 5. The sliver split at the seam of cells 23/24: t 50/130 on
   cell 23 (lower cell wins the tie), tangent along the top free. A part `x >= 30` in cell 24: a disc at (140,112) in
   the east neighbour is clear touching, at 139.875 not, and moving away is free.
5. `templates_as_fine_rows_give_the_template_disc_contacts`: each of the 7 templates as a one-part fine row equals
   the template's `first_disc_contact` for 11 x 11 starts x 25 ends x radii {12, 4} (`assert_eq!`, bit for bit).
6. `the_exact_predicate_reference_agrees_on_discs_over_random_fine_shapes`: 30 worlds of WALL-02e's generator (seed
   "WELL02f1") x 300 moves (radii 12, 6, 0.5, 3.25; half aimed at reachable part vertices), plus `disc_clear` at every
   start. Reference: exact integer predicates on a 2^-26 grid (point-in-or-near-polygon, segment-near monotone in t),
   bisection per part; production's t must lie in the least bracket (±1e-12), its (cell, part, feature) must be a
   part whose bracket can hold the least entry and a feature closest at a bracket end, its normal the face's unit
   normal (edges) or (p(t) - v)/r within 1e-6 (vertices). Floors (about half of measured): entering 1600, vertex
   features 600, general-slope edges 500, vertices after a general edge 140, later parts 380, penetrating 1800,
   free 1000.

`detail_fine_slide_tests.rs` (the foot is 10 x 6):

7. `a_slide_along_a_1_in_31_slope_keeps_moving`: slope `x - 31y <= -496` in cell 24, foot from (104,96) to (120,120):
   contact t 11/26, end exactly (96 + 11754/481, 96 + 5034/481) within 1e-9, blocked; the doubled cut gives the same;
   a move along the slope from touching (centre local (17.75, 10.25) to (25.5, 10.5)) is free and ends exactly at its
   target. The sticking trap (section 11) is caught by test 11; this case pins the exact numbers.
8. `an_l_stops_a_slide_in_its_inner_corner_and_lets_it_round_the_outer`: box 4 x 4 into the L's inner corner stops at
   (112,112) (two approaches); over the left bar's outer corner it slides to (119.5, 96).
9. `parts_across_cells_slide_without_a_snag_and_the_seam_stop_is_pinned`: the sliver split at the 23/24 seam: from
   the west (64,96) to (104,116) ends (104,106); from the east (140,96) to (100,116) ends (100,106); the corner
   arriving exactly on the seam point from the north-east stops at (106,106) (the seam stop, section 6); from the
   north-west it slides to (96,106).
10. `templates_as_fine_rows_slide_bit_for_bit`: each template as a fine row equals the template's `slide_box`.
11. `the_exact_reference_slide_agrees_over_random_fine_shapes`: 30 worlds (seed "WELL02f2") x 6 extents x 5 masks x 12
    moves = 10 800. Reference: checked i128 rationals over each part's box hull (faces plus support sides), the same
    four-contact projection on the integer normal. Production's end within 1e-9 and `blocked` equal, except where
    the reference marks a later leg a knife-edge (two faces of different normals at one exact t, or a leg that
    grazes a part: runs along a face line not parallel to the one slid on, or touches a part at one point); there,
    and on every move, the properties: `blocked` equals `first_contact` entering, a free end is `b`, the end is
    `box_clear`, no distance gained. Floors: free 1100, blocked 1900, penetrating 2100, two or more contacts 700;
    knife-edges under 5 % (measured 255 of 10 800).

### Results (stub and throwaway)

- On the stub (WALL-02e's stub: `checked_fine` admits nothing): all 11 red on assertions (named cases report `Free`
  or an unblocked end; the template comparisons differ; the sweeps disagree on 5011 disc and 4216 slide checks); the
  56 frozen tests and WALL-02e's reference test stay green.
- Throwaway (WALL-02e's throwaway plus about 60 lines: `unit` = `sqrt(nx² + ny²)`, edge links by face topology with a
  1e-9 fallback, the part in the disc's tie key and feature, a relative 1e-12 parallel test for general faces in the
  box clip, and after each projection a re-projection that removes any residual into the face): all 81
  `collision::detail` tests green (70 frozen and WALL-02e, 11 here), about 50 s in debug for the module.

### Mutations (on the throwaway; none committed)

| Mutation | Red (of 81 in `collision::detail`) |
|---|---|
| Vertex lookup by exact equality `find(\|m\| m.start == v)` (today's code) | 1: test 6 |
| `unit` kept 1 or √2 | 2: tests 1, 6 |
| General normals not normalised | 8: tests 1, 7, 6, 11 and WALL-02e's four (slivers, slopes, both sweeps) |
| Disc ignores parts after the first | 2: tests 2, 6 |
| Disc reports part 0 for every contact | 1: test 6 |
| No fix for the projection residual (slide sticks on general faces) | 1: test 11 |

The throwaway before its two slide fixes (relative parallel test, re-projection) disagreed on 44 of 10 800 sweep
moves, all a later leg entering the same general face at t 0 or scraping it.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_fine_disc_tests.rs`
- `crates/rh-sim/src/collision/detail_fine_slide_tests.rs`
- `docs/backlog/packets/WALL-02f.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base packet/WALL-02e` (until WALL-02e merges; then the integration branch)
- `scripts/gate.sh --quick --oracle packet/WALL-02f --base packet/WALL-02e`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, test-only, no state, tick, RNG, hash, wire or identity. The throwaway change was about
60 lines on top of the WALL-02e throwaway. The risk is numerical (the two traps below) under a frozen
oracle of 70 tests. Escalate to `implementer-opus` if the slide sweep shows stuck legs the implementer cannot remove
without changing a frozen result.

## 11. Known traps

- **The offset edge uses |N|.** `DiscEdge::unit` is 1 or √2 today (`m == 1.0 ? 1 : SQRT_2`); for a general cut the
  offset line is `N . p = c + r * sqrt(nx² + ny²)`. Keep the template values bit for bit (`sqrt(2.0)` is
  `SQRT_2`, `sqrt(1.0)` is 1).
- **The vertex lookup by exact equality fails for general normals.** `first_disc_contact` finds the edge leaving a
  vertex with `find(|m| m.start == v)`, comparing an end computed along one face (`p + hi * t`) with a start computed
  along another (`p' + lo' * t'`). For axis and 45° faces with the template numbers both are exact; for a 1:2 or 1:31
  cut they differ in the last bits, the lookup finds nothing and the vertex circle is skipped: a disc passes through
  a slanted part's rounded corner (test 6 goes red). Link edges by topology (the face that
  clips an edge's end is the next edge's face) or compute vertices exactly (WALL-02e's integer vertices), never by
  float equality.
- **A slide along a general face must not stick.** `d - (d . n) n` with an f64 unit normal leaves a residual of about
  1e-16 into or out of the face. The next leg starts touching (after `clear_toward`); a residual into the face makes
  `first_contact` report `Entering` at `t` 0 (or a spurious small `t`), the slide projects again and stops at the cap or
  on a zero remainder, short of the exact end. Test 11 compares the end with the exact slide within 1e-9 (red without
  a fix); test 7 pins the numbers on a 1:31 slope.
- **Normals must be unit length** for the projection (WALL-02e's rule); a raw integer normal moves the box off the
  face.
- **The tie key gains the part** in the disc's `offer` (`(t, cell, part, index)`), and the reported `Feature::part`.
- Every part keeps the square's four sides (a part never reaches outside its cell; test 4's east neighbour).
- No `const` or `static` item in `detail.rs`. Do not edit the tests or `collision.rs`.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
