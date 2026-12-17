# WALL-01: a test-only table of per-cell detail shapes, and a point query that reads it

- **Serves:** not in the plan: owner approval 2026-12-16 (chat). The owner's words: "Please use a mix of opus and sonnet
  sub agents to follow this plan" and "Please run the new rust changes and test them locally. Please use Opus and Sonnet
  sub agents to implement". The plan is the owner's design study `docs/claude-rust-2d/Claude-Rust-2D.md` on
  `origin/docs/claude-rust-2d` (5567996b0), sections 03 and 04 (this packet), 05 (shape dictionary and API roles) and
  14 (concrete cases).
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** feature/unity-rework @ `28aca146c` (`origin/feature/unity-rework`; the local branch of that name
  in the main checkout is stale, so every gate call takes `--base origin/feature/unity-rework`)
- **D-rules touched:** D1 n/a (partial cells are a new extension; legacy has whole tiles only, cited below as the bare
  behaviour the empty table must keep) · D2 n/a · **D5** (design freeze to 2027-01-02, OWNER_DECISIONS row "D5 design
  freeze", 2026-11-07) and **D10** (Rust frozen except the items it names, OWNER_DECISIONS row "D10 Unity rework",
  2026-11-09): this is new Rust work inside both, authorized by the owner's 2026-12-16 request above. The coordinator
  records that in the checkpoint; this packet edits neither `docs/MIGRATION.md`, `docs/OWNER_DECISIONS.md` nor the
  backlog README table. · D6/D9 none (no wire, no auth, no production path).

## 1. ID and outcome

The owner wants finer 2D collision on the existing 32-unit grid (thin rails, bevelled wall corners, small posts; no Z
axis). WALL-01 is its first, deliberately small step. When it lands there is, under `#[cfg(test)]` only:

- a typed, bounded, validated table of per-cell detail shapes (`DetailSet`), built from untrusted rows
  `(cell index, template id)` by `DetailSet::checked`, which refuses malformed rows with a typed error and never panics;
- a lookup `DetailSet::shape_at(cell)`;
- a point query `point_blocked(map, details, p, mask)`: a cell with a detail shape blocks a point exactly when the point
  lies in the shape's closed region and the shape's class meets the mask; every other cell answers as today's whole
  tile (`TileMap::blocked`).

The demonstration: a horizontal LOW rail (template 1) on the centre cell of a 7 x 7 map releases its shoulders (world
(112,100) is clear for movement) while its centre (112,112) still blocks movement and melee and passes sight. An empty
table leaves every tile exactly as it is. No production behaviour changes: nothing outside the test build can reach the
module.

## 2. Dependencies

None. Base `28aca146c`. No new crate dependency, no fixture or capture change, no Unity build, no map regeneration.

## 3. Relevant legacy paths

Legacy has whole tiles only. These are the bare behaviour an empty table and every cell without detail must keep
(verified at `28aca146c`):

- `packages/shared/src/map.ts:9-22`: the classes `TILE_FLOOR = 0`, `TILE_WALL = 1`, `TILE_LOW = 2` and the masks
  `MASK_SIGHT = TILE_WALL`, `MASK_MOVE = 0xff`, `MASK_MELEE = TILE_WALL | TILE_LOW`.
- `packages/shared/src/map.ts:280-293`: `isSolidTile` (out of bounds is solid; `tiles[i] & MASK_MOVE`), `isSolidAt`
  (world point to tile by `worldToTile`), `worldToTile = Math.floor(v / TILE)`.
- `packages/shared/src/geometry.ts:25-28`: the mask helper `blocked` (out of bounds blocks every query).
- `packages/shared/src/terrain.ts:62-71`: `TERRAINS`; code 2 is `fence` (a LOW kind), 1 `lava`, 3 `crevasse`; 4-7 are
  floor kinds. `terrain.ts:104-107`: T2-T4 (class agreement, LOW kinds on LOW or WALL, border ring WALL).
- `packages/shared/src/map.ts:436-448`: `mapFromTiles` defaults terrain to a zeroed layer (the reading this packet
  adopts for a map without admitted layers, section 8).

Rust counterparts (the code the stub delegates to and the fixture goes through):

- `crates/rh-sim/src/map.rs:11-17` classes and mask re-export; `crates/rh-sim/src/constants.rs:200-202` `MASK_SIGHT =
  0b01`, `MASK_MOVE = 0xff`, `MASK_MELEE = 0b11`.
- `crates/rh-sim/src/map.rs:111-132` `TileMap::new` (shape validation), `:135-150` `with_layers` (production layer
  admission through `MapLayers::validate_for_tiles`), `:215-240` `from_rows` (`#` wall, `~` low, `.` floor),
  `:253-258` `blocked` (out of bounds blocks every mask), `:326-328` `world_to_tile`.
- `crates/rh-sim/src/mapdata/validate.rs:504-546` collision/layer agreement: tiles <= 2, border ring plain WALL with
  terrain 0 (`:516-526`), terrain 1..=3 only on WALL or LOW, 4..=7 only on FLOOR (`:535-546`); `:551-555` the coliseum
  centre must be floor.
- `crates/rh-sim/src/mapdata/mod.rs:145-180` `source_terrain_fixture` (test-only layers: the given terrain, an empty
  coliseum whose centre is (16,16), no regions) and `crates/rh-sim/src/map.rs:434-439` `TileMap::source_terrain_fixture`
  (the test constructor that attaches them). It attaches them without validation, so the oracle's fixture then runs
  production's per-cell admission itself (section 6).
- `crates/rh-sim/src/mapdata/validate.rs:138-330` metadata admission (`validate::metadata`) requires a coliseum
  rectangle, four gates, `MAX_PLAYERS` (8) inner spawns and five faction regions: a 7 x 7 map cannot satisfy it, so
  full `MapExport::validate`/`with_layers` admission is not available for this fixture (see section 6).
- `crates/rh-sim/src/collision.rs:54-56` the private sibling test module pattern (`#[cfg(test)] #[path =
  "collision_tests.rs"]`), `:65` the existing `collision/` submodule directory (`mod terrain;`).

Legacy questions from the checklist: no tick, RNG draw, inventory or death is involved (a pure read-only query over
immutable data). Same-tick competition: none.

## 4. New paths

- `crates/rh-sim/src/collision/detail.rs` (stub, then the implementation)
- `crates/rh-sim/src/collision/detail_tests.rs` (the frozen oracle)

## 5. Exclusive write scope

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`.
- The `stub:` commit (oracle author) adds that file and two private, test-only module lines in
  `crates/rh-sim/src/collision.rs`. The implementer does not touch `collision.rs`, the tests, maps, fixtures, captures,
  shared files or anything else. Promoting the module out of `#[cfg(test)]` is a later packet.

## 6. Contracts and references

- C-NUM (f64, `crate::math`, no FMA), C-INPUT (rows are untrusted until checked; refusal never panics), C-OBS, C-RNG,
  C-TICK, C-PARITY: untouched, the module is not reachable from a tick, an observation or the wire. ADR 0007
  (determinism; `clippy.toml` bans `HashMap`/`HashSet`: keep the table a sorted `Vec`).
- Plan section 05 (dictionary version 1), as this packet adopts it. Local coordinates are relative to the cell's
  north-west corner, x east, y south, in the closed square [0,32] x [0,32]; cell index = row * w + column:

  | id | template | tile class | terrain | keeps (closed) |
  |---|---|---|---|---|
  | 0 | illegal on a record | | | |
  | 1 | horizontal LOW rail | LOW | 2 (fence) | 12 <= y <= 20, full x |
  | 2 | vertical LOW rail | LOW | 2 (fence) | 12 <= x <= 20, full y |
  | 3 | WALL bevel NW | WALL | 0 | x + y >= 12 |
  | 4 | WALL bevel NE | WALL | 0 | (32 - x) + y >= 12 |
  | 5 | WALL bevel SE | WALL | 0 | (32 - x) + (32 - y) >= 12 |
  | 6 | WALL bevel SW | WALL | 0 | x + (32 - y) >= 12 |
  | 7 | experimental LOW post (test only) | FLOOR | 0 | 12 <= x <= 20 and 12 <= y <= 20 |
  | 8..=255 | unknown | | | |

  The class a shape blocks with is the cell's tile class (LOW for 1 and 2, WALL for 3-6) and LOW for the post 7 (its
  base tile is FLOOR). A shape replaces its whole base square: a point of the cell outside the shape blocks nothing.
- Masks: `MASK_MOVE = 0xff`, `MASK_MELEE = 3`, `MASK_SIGHT = 1` (`constants.rs:200-202`). Shape flags never go into
  tile bytes.
- Structural admission only ("test only structural eligibility here"): class, terrain, bounds, perimeter, order,
  count. Generator-only checks (Warren barrow ownership, one exposed corner, straight FenceRow runs) belong to a later
  packet; a unit-test map has none.
- The fixture: `TileMap::new(7, 7, tiles)` (production shape check and derived tables), terrain through the test
  constructor `.source_terrain_fixture(terrain)` (terrain code 2 on the fence cells), then production's tile/terrain
  agreement `MapLayers::validate_for_tiles` (`validate.rs:504-555`) is run on it and must refuse ONLY the coliseum
  centre ("gameplay destination must be floor", the fixture's empty coliseum centre (16,16) is on the border wall).
  That rule is judged after the per-cell loop (class <= 2, plain WALL border with terrain 0, terrain on its class), so
  every fixture is a tile/terrain plane production admits. Full metadata admission is not possible on 7 x 7 (section
  3); a larger admitted map is for the later packet that admits real maps.

### The API this packet fixes (the seam later packets promote)

```rust
// crates/rh-sim/src/collision/detail.rs, compiled only under #[cfg(test)] for now
pub(crate) enum Template { HorizontalRail = 1, VerticalRail = 2, BevelNw = 3, BevelNe = 4, BevelSe = 5, BevelSw = 6, Post = 7 }
pub(crate) enum DetailError {
    TooManyRows { count: usize },  // rows.len() > w * h, judged before any row is read or anything is allocated
    UnknownTemplate { row: usize }, // id 0, or id 8..=255
    Experimental { row: usize },    // id 7 through `checked` (production admission)
    OutOfRange { row: usize },      // cell >= w * h
    Perimeter { row: usize },       // cell on the border ring
    WrongClass { row: usize },      // tile class is not the template's
    WrongTerrain { row: usize },    // terrain code is not the template's
    Duplicate { row: usize },       // cell equal to the previous row's
    Descending { row: usize },      // cell below the previous row's
}
pub(crate) struct DetailSet { .. }
impl DetailSet {
    pub(crate) fn checked(map: &TileMap, rows: &[(u32, u8)]) -> Result<DetailSet, DetailError>;
    pub(crate) fn checked_experimental(map: &TileMap, rows: &[(u32, u8)]) -> Result<DetailSet, DetailError>;
    pub(crate) fn shape_at(&self, cell: u32) -> Option<Template>;
}
pub(crate) fn point_blocked(map: &TileMap, details: &DetailSet, p: Vec2, mask: u8) -> bool;
```

`row` is the position of the refused row in the input slice. `checked_experimental` is `checked` that also admits
template 7; it exists for tests only and stays `#[cfg(test)]` when the module is promoted (that is how post 7 is kept
out of anything production can reach; the oracle pins that `checked` refuses it). `point_blocked` is the one point rule
later queries (`first_contact`, rays, footprints) derive from; there is no second solver.

## 7. Behaviour to preserve

- Every existing test and capture: the module is test-only and no existing file changes but `collision.rs` (two module
  lines) and `crates/rh-sim/tests/content.rs` (six `NON_GAMEPLAY` entries naming the oracle's fixture consts; see
  "Oracle files"). `TileMap`, its bytes, its derived tables, `layer_hash` and serialization are untouched.
- An empty table: `point_blocked` equals `TileMap::blocked` of the containing tile for every point and every mask,
  including out of bounds (blocked).
- With a table: every point of a cell without a row answers as its whole base tile.
- Survey of existing tests that pin what this packet touches (none conflicts; nothing in them changes):
  - `crates/rh-sim/src/collision_tests.rs::source_open_and_locked_gate_geometry_share_only_static_metadata`: open and
    locked maps share layers; `circle_clear`, `segment_clear`, `has_line_of_sight` and paths on the arena source equal
    the reconstructed expectations. Untouched (no production query changes).
  - `crates/rh-sim/tests/hitbox_geometry.rs` (`point_blocked` helper at `:60-62`, the whole-tile point rule with
    `MASK_SIGHT`, `MASK_MOVE`, `MASK_MELEE`): box/disc clearance against dense sampling of whole tiles. Its helper is the
    same whole-tile rule this packet's empty table must equal.
  - `crates/rh-sim/tests/kernel.rs::ray_blocked_equals_raycast_hit_for_every_mask_including_zero` (`:974`),
    `segment_and_circle_clear_equal_the_legacy_formulation` (`:201`), `the_nav_mask_is_the_legacy_neighbour_test`
    (`:896`), `world_to_tile_round_trips_tile_centres` (`:929`): the whole-tile kernel. Untouched.
  - `crates/rh-sim/src/mapdata/tests.rs` (layer admission: border, terrain/class agreement): this packet relies on that
    validation and does not change it.
  - `crates/rh-sim/tests/content.rs` (content hash includes `MASK_*` rows): no constant changes.
- OWNER_DECISIONS search (collision, fence, rail, bevel, hitbox, tile, freeze): no row decides sub-tile collision. Rows
  that bound it: "D10 Unity rework" (2026-11-09) and "D5 design freeze" (2026-11-07), cited in the routing block;
  "Decision 4: client fixes" (2026-11-10) says "Props never block movement": template 7 (a post on plain floor) is a
  new blocker and stays test-only here; the plan reserves posts for a separate go/no-go decision (section 16). "DEV-032
  Sentenced fence rows" (signed 2026-11-13): fence rows are generated straight; rails here do not change generation.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/WALL-01 --base origin/feature/unity-rework` passes (the coordinator runs the
  full gate on the merge).
- `cargo test --locked -p rh-sim --lib detail_tests`: every test in the oracle passes. What they pin:
  1. **Control, then the first red assertion.** On the plain map (cell 24 LOW, terrain 2, no rows) world (112,100) is
     blocked for movement. With the single row `(24, 1)` the same point is clear.
  2. (112,112) blocks movement and melee and passes sight, with and without the rail.
  3. The closed shape: y = 108 and y = 116 (local 12 and 20) block movement; 107.5 and 117 do not; 92 (the floor cell
     above) does not. The nine `wall_01_point_checks` of `Geometry-cases.json` are transcribed verbatim.
  4. An empty list keeps every base tile (a sweep over the map and one tile beyond, all three masks); with the rail,
     every point outside cell 24 keeps its base tile.
  5. `shape_at` names exactly the admitted rows (a five-row sealed rail admits and names all five).
  6. Each template answers its own half-planes, closed, with its class's masks (one inside, one boundary and one cut
     point per template; bevels block sight inside, rails and the post do not).
  7. Refusals, each with its exact error: id 0 and 255 (`UnknownTemplate`); template 3 on a LOW fence cell and on a
     FLOOR cell (`WrongClass`); template 1 on LOW with terrain 0 and with terrain 1 (`WrongTerrain`); template 3 on an
     interior WALL with terrain 2 (`WrongTerrain`); post 7 on FLOOR with terrain 5 through `checked_experimental`
     (`WrongTerrain`); cells 49 and `u32::MAX` (`OutOfRange`); cell 0 with template 3 (`Perimeter`); `(24,1),(24,1)`
     (`Duplicate { row: 1 }`); `(24,1),(23,1)` (`Descending { row: 1 }`); 50 rows and 100 000 rows on a 49-cell map
     (`TooManyRows`, judged before any row, so the 50 rows starting on a perimeter cell report the count); post 7 on
     FLOOR through `checked` (`Experimental`).
  8. Exhaustive single rows (cells 0..=60, 2^31 and `u32::MAX`, ids 0..=255) never panic and are admitted exactly where
     their template fits: on the rail map `(24,1)` and `(24,2)` only (plus `(c,7)` for the 24 interior floor cells
     through `checked_experimental`); on the bevel map (cell 24 an interior WALL, terrain 0) `(24,3..=6)` only.
  9. A map without admitted layers reads terrain 0 everywhere (legacy `mapFromTiles`): a rail on its LOW cell is
     `WrongTerrain`, a bevel on its interior WALL is admitted.
- Order of checks this packet pins (the rest is the implementer's): the row count first; rows in input order, the first
  refused row reported; within a row, the tile class before the terrain (the only multi-fault case pinned is template 3
  on the fence cell, which is `WrongClass`).

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_tests.rs`
- `docs/backlog/packets/WALL-01.md`
- `crates/rh-sim/tests/content.rs`: six `NON_GAMEPLAY` entries only, one per fixture const of `detail_tests.rs` (`W`,
  `OWNER`, `ORIGIN`, `LOW_IN`, `WALL_IN`, `OUT`). `every_const_in_the_source_tree_is_registered_or_explained` audits
  every `const` under `crates/rh-sim/src`, test modules included; the first oracle check was red there. No expectation
  of that test changes. Added by the coordinator after the oracle author's commits; listed here for the owner because
  the list's own comment calls an addition a review decision.

On the stub (18 tests): 13 red, each on its own assertion (the first: "with the row (24,1) the strip is local y 12..20
(world 108..116): (112,100) is local y 4, clear for movement"); 5 green and pinning what must not move
(`control_without_detail_the_whole_low_cell_blocks_112_100`, `the_rail_centre_blocks_movement_and_melee_and_passes_sight_at_112_112`,
`the_rail_edges_are_closed_at_y_108_and_y_116`, `an_empty_list_keeps_every_base_tile`,
`cells_outside_the_owner_keep_their_base_tile`). The oracle author ran all 18 green against a throwaway reference
implementation of `detail.rs` (not committed) to confirm the set is satisfiable as written.

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib detail_tests` (the module is created by this packet)
- `scripts/gate.sh --quick --base origin/feature/unity-rework`
- `scripts/gate.sh --quick --oracle packet/WALL-01 --base origin/feature/unity-rework`

## 10. Risk and suggested model tier

`implementer-sonnet`: one new file, pure integer/f64 comparisons over immutable data, no state, tick, RNG, hash,
checkpoint or wire. The risk is in scope, not difficulty: an implementation that grows a second movement API, reaches
production code, or sorts/allocates per query. Escalate if the oracle seems to need a change to any file but
`detail.rs`.

## 11. Known traps

- Do not edit the tests to fit; do not touch `collision.rs` (the module lines are the stub's). A fake always-green
  path or a second permanent solver defeats the purpose: `point_blocked` is the rule later packets derive from.
- Closed shapes: the boundary blocks (local y = 12 and y = 20 for the rail; x + y = 12 for the NW bevel).
- Local coordinates are relative to the containing tile (`world_to_tile`), so a point on a cell's east or south edge
  belongs to the next cell; out of bounds is blocked for every mask, as `TileMap::blocked`.
- The shape's class, not the mask, decides: a rail never blocks sight; a bevel blocks sight inside its shape and
  nothing in its cut.
- Count before reading rows, and no per-row allocation beyond the table itself: a hostile row count must be refused
  before allocation. No `HashMap`/`HashSet` (`clippy.toml`).
- No numeric `const` or `static` in `detail.rs` in this packet. `crates/rh-sim/tests/content.rs`
  (`every_const_in_the_source_tree_is_registered_or_explained`) refuses a const under `src/` that is neither in the
  `content!` registry nor in `NON_GAMEPLAY`, and both are outside the write scope. The template numbers (12, 20, the
  bevel bound) are gameplay numbers once the module is promoted: registering them changes the content hash, which is
  the promotion packet's identity change, not this one's. Write them as literals here and use the registered `TILE`
  (`constants.rs:76`) for the cell size; the hand-off says so, so the promotion packet moves them into the registry.
- `checked` refuses template 7 everywhere; `checked_experimental` is the only door and stays test-only.
- Cell indices are `u32` from untrusted input: compare against `w * h` in a wide type, never index before the bound.

## Planning data not adopted verbatim

`Geometry-cases.json` (planning data, `origin/docs/claude-rust-2d`, not committed, not loaded): all nine
`wall_01_point_checks` were re-derived from the geometry (owner cell (3,3), origin (96,96), rail local 12..20 = world
108..116) and adopted. Of `wall_01_invalid_inputs` (ten):
- "explicit zero" and "unsupported ID" share one error, `UnknownTemplate`: the plan says only that both are refused.
- "wrong tile class" `(24,3)` on the fence cell has two faults (LOW, not WALL; terrain 2, not 0). Adopted as
  `WrongClass` by the class-before-terrain rule, with a single-fault case (template 3 on a FLOOR cell) beside it.
- "declared row count above board size before allocation" (50 rows): this packet has no decoder, so the "declared count"
  is the slice length; the bound adopted is `w * h`. A tighter absolute cap (the plan mentions 1 024 records as a stress
  size) is left to the packet that adds the wire form.
- "experimental template 7, mode pilot": adopted as `checked` (production admission) refusing it with `Experimental`.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
