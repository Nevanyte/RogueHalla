# WALL-02c: disc bodies against half-plane solids: clearance and first contact (test-only)

- **Serves:** not in the plan: owner approval 2026-12-17 (chat), "Start WALL-02" and "Keep going through WALL-02c without
  stopping". It continues the 2026-12-16 direction recorded in `docs/OWNER_DECISIONS.md` ("2D collision detail study
  (WALL-01), inside the D5 and D10 freeze"). The plan is the owner's design study `docs/claude-rust-2d/Claude-Rust-2D.md`
  on `origin/docs/claude-rust-2d`, sections 05 (API roles: "earliest body contact ... Distinguish touching, initial
  penetration and no contact"), 06 ("Continuous collision", items 3 "Disc" and 4 "Body boundaries") and 14 (concrete
  cases), with `Geometry-cases.json` beside it (`wall_02_segments`, the 25 `"body": "disc"` rows). Third of the WALL-02
  split. The brief that started it asked for discs and sliding in one packet; it is split in two here (this packet,
  discs; `WALL-02d`, stacked on it, sliding) so that each fits one Sonnet implementer.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** stacked on `packet/WALL-02b` @ `f22dd846a` (WALL-02b's oracle; its implementation is in progress
  in parallel). The coordinator rebases this packet's commits onto the integration branch once WALL-02b merges. Every
  gate call takes `--base packet/WALL-02b` until then.
- **D-rules touched:** D1: legacy has the disc (`circleClear`, `segmentClear`) on whole tiles only; the loose proof is
  the study's disc rows and agreement with the existing Rust `circle_clear` on an empty table (section 7). · D2 n/a ·
  **D5** and **D10**: new Rust work inside both freezes, authorized by the owner's 2026-12-17 request above. · D6/D9:
  none (no wire, no auth, no production path).

## 1. ID and outcome

When this packet lands, still under `#[cfg(test)]` only:

- **Disc clearance with detail.** `disc_clear(map, details, p, r, mask)` answers whether the disc of radius `r` centred
  at `p` overlaps the interior of no solid that blocks `mask`. With an empty table it is exactly
  `crate::geometry::circle_clear` for every positive radius.
- **The first contact of a moving disc.** `first_disc_contact(map, details, a, b, r, mask)` returns WALL-02b's
  `BodyContact`: `Free`, `Entering { t, cell, feature }` (the earliest `t` at which the disc's interior enters a solid's
  interior, with the edge or the vertex of the solid it meets), or `Penetrating { cell }`.
- The disc's expansion is rounded: an entry is an offset-edge root inside the edge's slab or a vertex-circle root in
  the vertex's region. Half-planes alone over-block the corners (study section 06 item 3).

## 2. Dependencies

WALL-01 (on `coord/WALL-01`), WALL-02a (`Feature`, the face table and tie key) and WALL-02b (`BodyContact`,
`BodyError`, the interiors rule). No new crate dependency. No fixture, capture, map or wire change.

## 3. Relevant legacy paths

- `packages/shared/src/geometry.ts:87-116`, `circleClear`: "an exact circle-vs-tile-rect test over the tiles the disc
  can reach (out-of-bounds blocks). Tangent is not overlap" (`:88-90`); nonfinite input is never clear (`:96`); "A
  zero-radius disc is a point, clear iff its tile is not blocked" (`:90`, `:102`); the strict `< r2` (`:112`).
- `packages/shared/src/geometry.ts:118-146`, `segmentClear`: the end discs, the centre ray and the side rays at the
  radius, which "errs on the blocked side only for exact grazes (a ray touching a tile edge or vertex)" (`:126`): legacy's
  intent is that a graze is clear. It is a whole-tile argument ("a blocked tile is a TILE-sized square", `:123`).
- `crates/rh-sim/src/geometry.rs:287-327` `circle_clear` and `:330-367` `segment_clear` / `segment_rays_clear`: the Rust
  port (same strict test, same zero-radius point rule at `:295-297`, plus a 3 x 3 floor fast path at `:299-307`).
- `crates/rh-sim/src/systems/terrain/walk.rs:57-177`: the live per-axis sweeps. `sweep_disc` stops the disc tangent to
  the first solid tile it would overlap (`c = face - dr`, `:160`): touching is the resting state, as here.
- `packages/shared/src/constants.ts:62`, `PLAYER_RADIUS = 12` (the study's disc radius, `Geometry-cases.json`
  `conventions.disc_radius`).
- `crates/rh-sim/src/collision/detail.rs` (WALL-01, 02a, 02b): `Solid::of`, the face table, `solid_at`, `Feature`,
  `BodyContact`, `BodyError`.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition.

## 4. New paths

- `crates/rh-sim/src/collision/detail_disc_tests.rs` (the oracle; a two-line placeholder in the stub commit).

## 5. Exclusive write scope

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`, and inside it only the WALL-02c block
  appended at the end of the file (private helpers allowed there; WALL-01, 02a and 02b items may be called, not changed).
- The `stub:` commit (oracle author) appended the WALL-02c stub functions to `detail.rs` and the module line
  `#[cfg(test)] mod detail_disc_tests;` to `crates/rh-sim/src/collision.rs`.

## 6. Contracts and references

C-NUM (f64, `crate::math` for `sqrt`, no FMA), C-INPUT (refuse nonfinite input, never panic). C-OBS, C-RNG, C-TICK and
C-PARITY untouched: nothing here is reachable from a tick, an observation or the wire. ADR 0007: no `HashMap`/`HashSet`.

### The API this packet fixes

```rust
// crates/rh-sim/src/collision/detail.rs, appended after WALL-02b's items, #[cfg(test)] for now
pub(crate) fn disc_clear(map: &TileMap, details: &DetailSet, p: Vec2, r: f64, mask: u8)
    -> Result<bool, BodyError>;
pub(crate) fn first_disc_contact(map: &TileMap, details: &DetailSet, a: Vec2, b: Vec2, r: f64, mask: u8)
    -> Result<BodyContact, BodyError>;
```

`BodyContact`, `BodyError` and `Feature` are WALL-02b's and WALL-02a's, unchanged: a vertex contact fits `Feature`
(below), so no variant is added.

### The disc rule (decided here)

1. **Solids are polygons.** Every solid is WALL-02a's list of half-planes (faces 0-3 the square, cuts from 4), with
   WALL-02a's masks and out-of-bounds cells (`cell: None`, faces 0-3, every mask). For a disc the faces that do not
   bound the polygon are dropped: the post's faces 0-3 and a rail's faces 1 and 3 (horizontal) or 0 and 2 (vertical)
   have no edge. The polygon of each template, walked clockwise on screen (x east, y south; the solid on the walker's
   right), with each edge's face index:

   | Solid | Vertices, clockwise, from the first; `face` of the edge leaving each vertex |
   |---|---|
   | whole square (no row, outside) | (0,0) 1 · (32,0) 2 · (32,32) 3 · (0,32) 0 |
   | 1 horizontal rail | (0,12) 4 · (32,12) 2 · (32,20) 5 · (0,20) 0 |
   | 2 vertical rail | (12,0) 1 · (20,0) 5 · (20,32) 3 · (12,32) 4 |
   | 3 NW bevel | (12,0) 1 · (32,0) 2 · (32,32) 3 · (0,32) 0 · (0,12) 4 |
   | 4 NE bevel | (0,0) 1 · (20,0) 4 · (32,12) 2 · (32,32) 3 · (0,32) 0 |
   | 5 SE bevel | (0,0) 1 · (32,0) 2 · (32,20) 4 · (20,32) 3 · (0,32) 0 |
   | 6 SW bevel | (0,0) 1 · (32,0) 2 · (32,32) 3 · (12,32) 4 · (0,20) 0 |
   | 7 post | (12,12) 5 · (20,12) 6 · (20,20) 7 · (12,20) 4 |

2. **Interiors, not closed sets.** The disc at `p` is blocked by a solid when `dist(p, S) < r` (the open disc meets the
   solid's interior). Touching (`dist == r`) is clear: legacy `circleClear` "Tangent is not overlap", WALL-02b rule 1.
3. **`disc_clear`** is true when no blocking solid is at distance `< r` from `p`, the out-of-bounds cells included (a
   disc reaching past the map rectangle, `p.x < r`, `p.x > 32 w - r` and the same in y, is not clear).
4. **`first_disc_contact`.** Along the centre path `p(t) = a + t (b - a)`, `d(t) = dist(p(t), S)` is convex, so the set
   where `d < r` is one open interval `(lo, hi)` or empty.
   - **Penetrating:** some blocking solid has `d(0) < r`. The result is `Penetrating { cell }` with the least such owner
     (`None` before every in-map cell), whatever the move, zero-length included. Never `Free`.
   - Otherwise a solid is **entered** at `t = lo` when the interval is not empty and `lo < 1` (then `lo >= 0`). A move
     that only touches (a tangent graze of a corner, sliding along an offset edge), finishes touching or starts touching
     and leaves is free; a move entering from touching is `t = 0`, reported as `+0.0`.
   - **Entering** is the least `(t, cell, feature index)` over entered solids, `cell` ordered as `Option<u32>` (`None`
     first). With no entered solid the result is `Free`.
5. **The feature.** At the entry the closest point `q` of the solid to the centre `p(lo)` is unique.
   - **Edge:** `q` lies on the closed edge `k` and `p(lo) - q` is along face `k`'s outward normal (the centre is in the
     edge's closed slab): `Feature { index: k, normal: face k's outward unit normal }`, as WALL-02a and 02b.
   - **Vertex:** otherwise `q` is a vertex, the centre in the vertex's open region between the two edges' slabs:
     `Feature { index: 8 + k, normal: (p(lo) - q) / r }`, where `k` is the face of the edge that **ends** at `q` walking
     clockwise (the edge arriving at `q` in the table above). Example: the NW bevel's vertex (0,12) ends face 0 and is
     index 8; the post's vertex (12,12) ends face 4 and is 12; its vertex (20,12) ends face 5 and is 13. Indices 8-15 are
     never a face index (a solid has at most 8 faces), so an edge and a vertex never share an index.
   - **The junction** where an offset edge meets a vertex arc (the centre on the slab's boundary) is the edge: the lower
     index wins, as every tie in WALL-02a and 02b. Example: a disc moving south at the post's local x = 12 meets vertex
     (12,12) from straight above and reports face 5, normal (0, -1).
6. **Out of bounds** is the set of whole cells outside the map, each a whole square with `cell: None` and its own
   rounded corners. A disc leaving the map enters an outside cell through the side facing the map (west edge: face 2,
   north 3, east 0, south 1); at a grid line between two outside cells, both are entered at one `t` by the same face.
7. **Refusals.** Any of `a.x, a.y, b.x, b.y, r` (or `p.x, p.y, r`) NaN or infinite: `Err(NonFinite)`, checked first.
   A radius `<= 0` (`-0.0` included): `Err(Extent)`. Legacy and `geometry::circle_clear` treat `r <= 0` as the point
   rule (`geometry.ts:102`, `geometry.rs:295`); this packet refuses it as WALL-02b refuses a zero box extent: a body has
   a size, the point rule is `point_blocked` and `first_ray_hit` (closed, not interiors), and no caller passes a
   degenerate disc (every disc caller uses `PLAYER_RADIUS` 12 or a positive content radius).
8. **Huge finite input is valid.** The query terminates without panic; an entry has `t` in [0, 1). Starting outside
   the map, or a radius of 1e300 or `f64::MAX`, is penetration with `cell: None`.

### Which cells (pinned by results only)

The set of solids considered is free; it must give the same answer as every solid of the map and every outside cell. A
conservative choice: every cell whose closed square meets `[min(a.x, b.x) - r, max(a.x, b.x) + r]` x (the same in y),
column and row clamped to `-1..=w` and `-1..=h` (WALL-02b's argument: the ring cell beside an outer cell is met first),
plus the rule 3 penetration check against the map rectangle. Traversal optimisation is a later packet.

## 7. Behaviour to preserve

- **The empty table is `geometry::circle_clear`** for every positive radius, point and mask (0 included), on grid lines,
  touching positions and outside the map.
- **On whole tiles the exact sweep blocks only where the existing three-ray sweep blocks**: for radii up to 16,
  `first_disc_contact != Free` implies `!geometry::segment_clear` (legacy's sweep is conservative; it also blocks exact
  grazes, which the exact sweep lets slide). The reverse difference is not counted. See LEGACY DOUBTS below.
- **Every frozen test stays green**: WALL-01 (`detail_tests.rs`, 19), WALL-02a (`detail_ray_tests.rs`, 11) and WALL-02b
  (`detail_box_tests.rs`, 10, red until WALL-02b's implementation lands) are untouched: this packet adds items only.
- Survey of existing tests on the disc predicates. None conflicts, and nothing in them changes:
  - `crates/rh-sim/tests/kernel.rs:201` `segment_and_circle_clear_equal_the_legacy_formulation` and `:992`
    `circle_clear_matches_the_legacy_loop_on_every_tile_and_sub_tile_offset` pin `geometry::circle_clear` and
    `segment_clear` to the legacy loops (`legacy_circle_clear` `:171`, `legacy_segment_clear` `:140`). This packet uses
    `circle_clear` as its empty-table control and calls none of them differently.
  - The live callers of `circle_clear` / `segment_clear` (barriers, pathfind, placement, quests, checkpoint) are not
    touched: the new functions are test-only.
- OWNER_DECISIONS search (collision, disc, radius, WALL): the 2026-12-16 WALL-01 row only. None decides the disc rule for
  partial cells.

### LEGACY DOUBTS

- `packages/shared/src/geometry.ts:128-146` `segmentClear` blocks exact grazes (its rays are closed); the exact sweep
  lets a disc slide along a wall at exactly `r` and pass a corner at exactly `r`. Pinned as a one-way implication
  (section 7), as WALL-02b did for the box.
- `packages/shared/src/geometry.ts:102`: a zero radius is the point rule there; refused here (rule 7).

## 8. Acceptance checks

Filled in by the oracle commit.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_disc_tests.rs`
- `docs/backlog/packets/WALL-02c.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base packet/WALL-02b`
- `scripts/gate.sh --quick --oracle packet/WALL-02c --base packet/WALL-02b`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, pure arithmetic over immutable data, no state, tick, RNG, hash, checkpoint or wire.

## 11. Known traps

Filled in by the oracle commit.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
