# P-MAP-ATLAS-2: small hand touch-ups to saved maps

- **Serves:** not in the plan: owner approval 2026-12-22 (chat): "Generate a LOT of maps then choose 50 of the absolute
  best then change minor details about them where needed. Please have a sub agent rigorously review each one."
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer-opus (changes what the server serves; new committed data format)
- **Integration base:** agent/sonnet/P-MAP-ATLAS-1 @ 1e8fa43b0 (stacked)
- **D-rules touched:** D1 loose proof · D2 n/a · D5/D6/D9 none (no rh-sim, wire or client change)
- **OWNER_DECISIONS:** searched (atlas, saved map, touch); no row. Legacy has no saved maps (DEV-049 covers the whole
  saved-map path), so there is no legacy behaviour to port.

## 1. ID and outcome
A person can change a few tiles of a chosen saved map with a small text file. `save` replays it, the server serves the
touched map, and a touch-up that would break the map is refused with the line that broke it.

## 2. Facts (measured 2026-12-23 on seeds 1, 4, 5, 8, 10, 11, 13; a throwaway probe)
- An untouched natural map passes, with no failure: `MapExport::validate`, `certify` (styled, zone, `Strict::All`),
  `terrain_gate::validate` (styled), `tail::shape_gate`, `style_zones::guarantees` of each anchor's zone. These are
  `rh-sim`'s own acceptance list (`mapgen/pipeline/mod.rs:738-793`); all are public. Together they cost about 20 ms.
- Camps cut off, floor pockets, unreachable chests and spawns: the certifier's `open-connectivity`,
  `closed-connectivity`, `territory-connectivity`, `reachability`. It has **no** minimum passage width beyond gate
  lanes, camp clearings and `fence-detour`, so "no narrower than the generator allows" means these rules.
- Every non-floor tile and every hazard floor tile in a zone is owned by a feature (`certify/features.rs`,
  `feature-unowned`, `feature-hazards`). Records that must move with a tile: the owner's `tiles` count and `bbox`; a
  `Mere`'s `p[1]` (its ice count, `features.rs` `K::Mere`); camp `area` and `radius` (`certify/mod.rs` `camp-area-radius`);
  region `area`; `territory_grid` on a region change; a moved camp's `mobCamps` view; a moved chest's `regions[].chest_spots`
  and `crate_spots`; a moved spawn's `spawn_pool`, `regions[].spawns` and interleaved `spawns` (`mapdata/validate.rs`).
- Natural maps have LOW tiles only as fence or lava; no plain LOW and no crevasse. Every lava and ember tile belongs to
  the volcano.
- Some generated maps refuse a board with no touch-up at all (seed 1 refuses board 2 of the 64). `apply` requires 64,
  like `candidates`, so only maps that pass `candidates` can be touched.
- The oracle was run once against a throwaway prototype (not committed): 9 of 9 passed, so it is satisfiable as written.
- About 85% of single wall tiles beside rock pass. Ice, bog, fence additions and removals, region edits and moves of a
  chest, spawn or camp by 1 to 2 tiles all have passing candidates. Fire camps with a crater cannot move (the crater
  is pinned to the camp centre); the refusal says so.
- **The decoration seed alone does not keep the decoration still.** With `dress_natural` seeded by the untouched hash,
  most one-wall edits change no prop, but some move whole groups: seed 1, wall at 120,61 changes 23 props, up to 19
  tiles away (groups are chosen with spacing and by distance to rock).

## 3. Design

### The file
`maps/natural/<seed>.touch`, committed beside the maps. Keyed by seed, since numbers change with the order.
```
# seed 4: tidy the Sentenced lane
map 4 3f9a1c0b77d2e845
wall 130,17 : close a one-tile slot beside the rock
floor 42,86 2x1 : open the pinch at the crater
fence 71,90 71,91 : finish the row
bog 55,120 3x2 : round off the pool
region 80,44 holy : straighten a jagged border
move chest 40,52 to 42,52 : chest sat behind a boulder
move camp sentenced-3 to 96,70 : more room to fight
move spawn 12,140 to 13,139 : out of the corner
```
- Blank lines and `#` lines are comments. The first other line is `map <seed> <hash>`: the first 16 hex digits of
  `atlas::content_hash` of the **untouched** map. Another seed or hash refuses the whole file, so no change needs its own
  "expect".
- A change is `<verb> <place> : <reason>`; the reason is required. A place is `x,y`, `x,y WxH`, or a list `x,y x,y ...`.
- `floor`, `wall`: set the collision class. Both clear terrain. `wall` gives the tile to its zone's `Infill` feature
  (every natural map has one per zone); `floor` takes it from its owner.
- `fence`, `bog`, `ice`, `light`: the tile gets the class and terrain of that kind and joins the feature of a 4-neighbour
  of the same kind and region; with no such neighbour it is refused (a touch-up grows a patch, it does not make a
  landmark). `floor` removes terrain.
- `lava`, `ember`, `crevasse` are refused by name (only the volcano has the first two; the third is on no natural map).
- `region x,y [WxH] <fire|sentenced|plague|frost|holy>`: floor without terrain or feature; `territory_grid` follows a
  neighbour of the new region.
- `move <camp <id>|chest x,y|spawn x,y> to x,y`: at most `MAX_MOVE` = 4 tiles (Chebyshev) from where the untouched map
  has it. A camp takes its chest and mob spots with it.
- Errors name the file line as `line N`.

### Limits and protection
- `MAX_CHANGED_TILES` = 40 per map: tiles whose class, terrain or region differ from the untouched map. 40 is 0.16% of
  the map: room for a 6x6 patch, or for a ring round a camp (32) so the checks, not the limit, refuse that; far below
  anything that reshapes a region. A change that sets a tile to what it already is counts nothing.
- Never changed, tiles or moves: the coliseum rectangle and 3 tiles round it (gate lanes); each anchor's footprint and
  1 tile round it; 3 tiles round each anchor entrance; any tile owned by a `signature::landmark_kind` or `Hall` feature
  (lava streams leave the footprint). The refusal contains `coliseum` or `landmark`.

### Checks and refusals
`TouchUp::apply(untouched)` returns the touched export (hash recomputed with `map_hash::map_hash`) or an error. The
final map must pass the whole list in section 2, plus `signature::SignatureContext::intact`, `into_arena` + `admit`, and
`review::first_refused_board(map, 64) == None`. When it does not, apply the changes one more at a time, name the first
line after which a check fails, and list **every** failing rule of that prefix by its rule name (`open-connectivity`,
...). Intermediate states that fail but end in a passing map are allowed. The Frost lake rule is reported by the tool,
not refused (the generator's own `lake-at-mouth` guarantee is refused).

### Save, row and stale maps
- `Atlas::save(dir, commit, maps)` takes **untouched** exports, as today. For each it reads `dir/<seed>.touch` if present
  and applies it. All files are applied before anything is written: one refusal leaves the folder as it was. `.touch`
  files are never removed or rewritten.
- Row: unchanged for an untouched map (no new key; same bytes, also with a file that holds no change). A touched row adds
  `"touched": <number of change lines>` and `"decorationSeed": "<the untouched map hash, 8 hex>"`. `mapHash` and `sha256`
  are the touched map's. Format stays 1. `SavedMap::touched` is that number, 0 when untouched.
- A row keeps its `commit` when a re-save's untouched map is the one it was made from; only new or remade maps get the
  given commit.
- `Atlas::stale(dir)`: the numbers of saved maps that differ from regenerate(seed) + `dir/<seed>.touch`. The ignored
  `saved_maps_match_the_generator` calls it.

### Decoration (differs from the brief: a seed is not enough)
`SavedMap::dressing()` is what `assets()` sends. For a touched map: the untouched map's props farther than 1 tile from
every changed spot, plus the touched map's props within 1 tile of one, both seeded with `decorationSeed`; ground variants
likewise. A changed spot is a changed tile, the old and new tile of a moved chest or spawn, or the clearing (3 tiles
round the centre) of a moved camp. This needs the untouched map at load, so `save` keeps it too (about 60 KB per touched
map). Give the extra file its own `"file"` key in the manifest: `build.rs` embeds every such key, and `save`'s clean-up
must keep it. Storage is the implementer's choice; the behaviour is pinned. Untouched maps are dressed as today, byte for
byte. A board-repaired copy of a touched map must keep the touch-up.

### Tool
`map_atlas touch <candidates-dir> <seed> <file>`: regenerate the seed, refuse if its content hash differs from
`scores.csv`, print the measures (lake rule included) and check result before and after, and write
`<candidates-dir>/touched/<seed>.png`: before and after side by side, at least 6 px a tile, changed spots outlined in a
colour the map does not use, each labelled with its line number. On refusal print the error and still write the picture
of the attempted map. `save` refuses a `.touch` file whose seed it was not given (amended after review: a warning let a touch-up vanish).

## 4. New paths
`crates/rh-server/src/map_pool/touch.rs`, `map_pool/touch_tests.rs` (signatures stubbed).

## 5. Exclusive write scope
- `crates/rh-server/src/map_pool.rs`, `map_pool/{atlas,touch}.rs` (and new non-test files under `map_pool/`)
- `crates/rh-server/examples/map_atlas.rs`, `build.rs` if needed, `README.md`
- `.gitattributes` (`crates/rh-server/maps/natural/*.touch text eol=lf`)

Not `rh-sim`, `rh-mapdress`, `rh-protocol`, `Cargo.lock`, `hosting/`, `.github/`. No map is touched up in this packet.

## 6. Contracts and references
No wire change. C-RNG: nothing here draws from match secrets. R-AUTH unchanged.

## 7. Behaviour to preserve
Untouched maps: same files, rows, dressing and Welcome bytes. Servers without `--natural-geography` and with
`--natural-seed` / `--natural-live`: unchanged.

## Existing tests that pin what this changes
- `map_pool/atlas_tests.rs` `saved_maps_match_the_generator` (ignored): asserts every saved export equals a fresh
  generation, so it would list touched maps for ever. **Changed (`oracle-amend:`, for the owner):** it asserts
  `Atlas::stale` is empty, which is the same comparison with the touch-up replayed.
- Same file, `a_saved_map_gives_a_client_the_bytes_the_live_maker_gives` (commit and export equal what was saved) and
  `every_shipped_map_is_sound_and_takes_its_boards` (hash equals `map_hash`; rebuild equal): unchanged, still hold.
- `tests/world_natural.rs`: equals the saved map of the seed: unchanged.

## Acceptance checks
- `scripts/gate.sh --quick --oracle packet/P-MAP-ATLAS-2 --base agent/sonnet/P-MAP-ATLAS-1` passes.
- On a scratch candidates folder, `map_atlas touch` with a one-wall file prints both check results and writes a picture
  that shows the marked tile; the hand-off gives its path. `map_atlas check crates/rh-server/maps/natural` passes.

## Oracle files (read-only for implementers)
- `crates/rh-server/src/map_pool/touch_tests.rs`
- `crates/rh-server/src/map_pool/atlas_tests.rs` (the `oracle-amend:` commit)
- `docs/backlog/packets/P-MAP-ATLAS-2.md`

## 9. Validation commands
`cargo test -p rh-server --lib map_pool::touch_tests`; `scripts/gate.sh --quick`.

## 10. Risk and suggested model tier
implementer-sonnet: one crate; no sim state, tick, wire or secrets. The care is in keeping the derived records right
(the certifier and `validate` catch a miss) and in the decoration rule.

## 11. Known traps
- Do not re-derive acceptance rules; call the public checks.
- `certify`'s `Failure::subject` is often empty; report `rule` and `subject`.
- `Atlas::save` removes `.rhmap` files it did not list.
- A moved camp with `Crater` feature, or a bush's camp: see `mapdata/validate.rs` `feature_params`.
- The map hash leaves out anchors and props; the header uses the content hash.

## Notes from previous attempts
