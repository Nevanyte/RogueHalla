# P-MAP-ACCEPT-1: one answer to "is this finished map good enough to be saved"

- **Serves:** not in the plan: owner approval 2026-12-22 and 2026-12-23 (chat; OWNER_DECISIONS "Matches use 50 saved
  maps"): "Generate a LOT of maps then choose 50 of the absolute best then change minor details about them where
  needed. Please have a sub agent rigorously review each one."
- **Implementer tier:** implementer-opus (two crates, the generator's last gates)
- **Reviewer:** reviewer-opus
- **Integration base:** tmp/world-merge-1223i @ 2e63e55a2
- **D-rules touched:** D1 loose proof · D2 n/a · D5/D6/D9 none (no tick, state, wire or client change)

## 1. ID and outcome
`rh_sim::mapgen::acceptance::judge(&MapExport) -> Report` lists everything that is wrong with a finished natural map, in
plain words, with the tiles that are the trouble where a few tiles are. An empty list means the map may be one of the 50.
The generator's last gates, `touch::check` and `TouchUp::apply`, and `map_atlas candidates`, `sheet`, `touch`, `save` and
`check` all ask it. `map_atlas export` writes a saved map for `balance_lab --map`. No generated map, refusal, draw or state
hash changes.

## 2. Facts (checked 2026-12-23)
- The generator's last gates are inline in `Pipeline::build_attempt` (`crates/rh-sim/src/mapgen/pipeline/mod.rs:817-855`).
  `spawn_gate` (`:932`) runs before them and is private.
- `touch::check` (`crates/rh-server/src/map_pool/touch.rs:330-402`) is a copy kept by hand ("A gate added there must be
  added here"). It has no `spawn_gate`: a moved spawn, or ground that makes a way worse, is not checked again.
- `map_atlas` `judge` (`crates/rh-server/examples/map_atlas.rs:996`) asks only: certified, loads, 64 boards. It stops at
  the first refused board and writes `refuses board 2`: neither the quest nor any other fault is named.
- Boards: `quests/board/placement.rs` draws 2 of 5 quests per region. A quest without a place refuses every board that
  holds it. The 64 board seeds hold every quest, but not every ordered pair of one region; 20 boards can hold all.
- Frost lake rule: `style_rime::{mouth_lake_holds, dry_way_holds, second_lake_holds}`, public.
- Way round the lava: `signature/flow.rs:1096` `detour` holds the field to 50 steps when it is laid; nothing asks again
  after later steps put rock beside it. The owner's limit is 50 (OWNER_DECISIONS, "The volcano and its lava").
- Borders: `scores.csv` has `longest_border` and no limit. P-MAP-NATURAL-2 asks for at most 42% of a map's border in
  straight runs of 6 or more; the map review asks for no straight run over 16.
- Legacy has no saved maps and no such function (DEV-049): there is no legacy behaviour to port.
- `tests/content.rs` reads every `const` under `rh-sim/src` as a tunable of the match: limits and tables here are functions
  that return literals, as `style_rime::lake_rule` is.
- Two tests of `crates/rh-sim/tests/world_natural_borders.rs` (`maps_without_natural_mode_do_not_change`,
  `the_land_certifies_and_walks_as_before`) are red on this base. Not this packet's.

### How many maps pass today (seeds 1001 to 1400, 395 maps; 5 seeds gave none)
| Rule | Maps that pass | |
|---|---|---|
| `loads`, `generator`, `lava-way` | 395, 395, 395 | 100% (longest way 50 steps) |
| `quests` | 214 | 54% (missing: Watchtowers 103, PilgrimsPath 75, BarrowRun 45) |
| `frost-lake` | 6 | 1.5% (size 332, gap 265, line 155, second lake 132, dry way 118) |
| `borders` | 255 | 65% (a run over 16 tiles: 140; share over 42%: 3) |
| `dials` | 182 | 46% (church facing west 146, church without room 38, volcano 39, cave 14, tree 0) |
| all | 2 | 0.5%; 10 more fail only in small things |
| all but the lake | 59 | 15% |
| all but the lake and the quests | 117 | 30% |

P-MAP-LAKE-1 and P-MAP-QUEST-LAND-1 raise the first two; P-MAP-NATURAL-3 the borders. The church is what stays: it faces
west on 37% of the maps.

## 3. Behaviour
**Rules, in this order.** `Report::problems` is sorted by them; nothing stops at the first fault.
1. `loads`: the grids have their size, `MapExport::validate`, `into_arena`; in the server also `admit`.
2. `generator` (what `build_attempt` promises): `tail::shape_gate`, `terrain_gate::validate`, `SignatureContext::intact`,
   `certify` (strict, all zones; each failure under its own rule name), each anchor's `style_zones::guarantees`, every
   reserved zone has its anchor, and `spawn-walks`: each start has a way to the middle, crosses at most 8 tiles of hazard,
   and the longest way is at most 1.2 times the shortest (`spawns::DEFAULT_DEFINITION`); it names the start's tile.
3. `quests`: each of the 25 quests finds its places and its giver on the map alone (`quest-Watchtowers`, ...); when all do,
   the 20 boards that hold every ordered pair of every region; then the 64 board seeds as a room fits them (`board`).
4. `frost-lake`: `lake-size`, `lake-gap`, `lake-line` (together exactly `mouth_lake_holds`), `lake-way`, `lake-second`.
5. `lava-way`: at most 50 steps, on the finished map.
6. `borders`: at most 42% in straight runs of six or more (`border-share`); each run over 16 tiles is one `border-run`.
7. `dials`: section 4.

**Hard and soft.** `loads`, `generator` and `quests` must hold (`Rule::must_hold`): a touch-up may neither start from a map
that breaks one nor end in one, as today. The other four say whether a sound map is good enough. A soft problem with tiles
is `small`: `touchable` is a map whose every problem is small. A touch-up may start from a map with soft problems and may
not add one (compared by problem name); today `apply` does not look.

**Tiles.** Named for: a start; the run of a straight border (one side of it); the lake's shore when its size is at most 30
tiles off; ice too near the mouth and the scraps of a third lake, up to 30 tiles; the two ends of a long way round the
lava; what stands on a dial's mark. Empty where no small change helps.

**The table.** `status` is `ok`, `touch` (only small things) or `rejected`; `reason` holds every problem, without commas;
new columns `lava_way`, `border_share`, `dial_marks`. Cards and pictures for `ok` and `touch`. `save` refuses a map that is
not accepted after its touch-up; `--provisional` saves one that breaks no hard rule (the six maps shipped today).

## 4. Dials
A landmark will carry a tall pointed part, the pointer, and a mark on the ground where the end of the pointer's shadow
lies. A region's shadows always fall the same way, whichever way the landmark is turned. So the front decides whether the
mark finds ground. The map keeps that ground free.

- The end of the shadow: the pointer's place + direction x reach x counted height. Heights count in full up to 8 tiles
  and a quarter above that. Places are in tiles from the middle of the anchor's `footprint`, x east, y south.
- The front is the anchor's `front` as one of four directions, as `signature::axis` reads it for the drawing.

| Landmark | Shadow, degrees south of east, tiles per tile of height | Pointer (x, y, height) | Mark: free tiles round it, farthest back |
|---|---|---|---|
| Fire, front east | 26, 1.25 | 1.0, 7.8, 11.4 | 1, 4 tiles |
| Fire, other fronts | same | 7.0, -2.75, 12.8 | same |
| Sentenced | 14, 1.55 | right 4.3, front 0.4, 30 (turns with the building; fronts south, east); left instead of right for fronts east, north | 3, 2.5 tiles |
| Plague | 38, 0.95 | -18.5, 9.0, 14 | 1, 4 tiles |
| Frost, front north | 62, 1.6 | 13.0, -5.0, 12 | 1, 4 tiles |
| Frost, other fronts | same | 5.0, 7.0, 15 | same |

- **The church facing west has no dial:** the shadow lies on its own roof. No tiles: no touch-up can mend it.
- **The temple asks for nothing:** its shadow ends on its own columns whichever way it faces.
- The mark may lie at the end of the shadow or back along it in half-tile steps. The first place that is free is taken
  and reported (`Report::dials`: tile and margin; these tiles have to stay free).
- Free: floor of any region without healing light, on the mark's tile and round it; the mark's own tile lies in the
  landmark's region, outside the arena and outside the box of a roofed feature (`Church`, `Cave`).
- When no place is free, the place with the fewest tiles in the way is named. A place blocked by a landmark's own tiles or
  the arena, in another region or off the map, never becomes free: no tiles.
- Only the table is fixed. It is one function (`acceptance::pointers`); a new landmark plan changes a line there and in the
  oracle's `DIALS`, and nothing else: boxes, fronts, roofs and ground are read from the map.
- Checked against the designers' script on the same 395 maps: the same verdict on every landmark of every map.

## 5. What the implementer does
The branch `proto/P-MAP-ACCEPT-1` is a working prototype (oracle green, existing map tests green). Use it as a reference.
1. `mapgen/acceptance/`: the stubbed module, split by rule. `Promises::broken(map, first)` holds the generator's own gates;
   `build_attempt` asks it for the first broken gate and maps it to today's `Refusal`, with today's test seam
   (`with_guarantees`) and frames. Never a second copy of the list.
2. Leave `spawn_walks` where it is, visible to `mapgen` (three other packets edit its callers); share the hazard count.
3. `signature::way_round_lava` over the finished map, on `flow::detour`. P-MAP-LAVA-2 (on hold) has a function of that name:
   one of them stays. `geography::border_runs` of P-MAP-NATURAL-3 measures the same as `acceptance::border_runs`: when
   both are in the tree, keep one.
4. `quests/board`: `placement` tries each quest and the 20 pair boards on one `Sites`; `map_admission` adds the 64 seeds.
5. `style_rime`: the lake's faults by name, from the same facts as the three `_holds` checks.
6. `rh-server`: `review::{judge, verdict, reasons}`, `touch::{check, apply}`, `SavedMap::rh_map`, the tool, README lines.

## 6. Exclusive write scope
- `crates/rh-sim/src/mapgen/acceptance/**`, `mapgen/mod.rs`, `mapgen/pipeline/mod.rs`,
  `mapgen/landmarks/signature/{mod,definition,flow,volcano}.rs`, `mapgen/style_rime/{mod,targets}.rs`
- `crates/rh-sim/src/quests/board/{map_admission,placement}.rs`
- `crates/rh-server/src/map_pool/{atlas,review,touch}.rs`, `map_pool.rs`, `examples/map_atlas.rs`, `README.md`

Not: any generator step, limit or guarantee; landmark drawings; `content.rs`; wire; client; the saved maps themselves.

## 7. Behaviour to preserve
- Every generated map and every named refusal (the digest guard), attempts, draws, state hashes, content hash.
- Untouched and touched saved maps, their rows, dressing and Welcome bytes; the board search of a room.

## Existing tests that pin what this touches (none changes)
- `pipeline/mod.rs` `guarantee_tests`: the first failing guarantee in frame order names the refusal; plain maps run none.
- `pipeline/style_refusal_tests.rs`, `styled_tests.rs`, `tests/mapgen_guarantees.rs`, `tests/mapgen_land_plague.rs`,
  `tests/mapgen_signature_fire.rs`: refusal names and their order.
- `map_pool/touch_guard_tests.rs` `a_fire_crater_beside_stream_lava_is_refused`: `check` is empty on seed 10 and holds the
  bare name `crater-clear-of-lava`. So `check` returns names only and leaves the soft rules out.
- `map_pool/touch_tests.rs`: refusals name the line and rule (`open-connectivity`, `coliseum`, `landmark`, ...).
- `map_pool/atlas_tests.rs` `the_review_measures_the_land_and_counts_refused_boards`: `measure`, `board_refusals`.
- `quests/board/placement.rs` tests: the ten draws of a board.
- `tests/mapgen_lava_field.rs` `guard_no_flow_forces_a_long_way_round`: 55 steps on the finished map; the limit here is 50.
- `tests/mapgen_land_frost.rs`: the three lake checks.

## 8. Acceptance checks
- `scripts/gate.sh --quick --oracle packet/P-MAP-ACCEPT-1 --base tmp/world-merge-1223i` passes but for the two red tests
  named in section 2.
- `map_atlas candidates 1198 4 <dir>`: seed 1200 is `ok`, each other row lists all its problems.
- `map_atlas save <dir> <atlas> 1200`, then `map_atlas export <atlas> 1200 <file>.json`, then
  `cargo run -p rh-headless --bin balance_lab -- --seeds 1..1 --map <file>.json` plays a match.
- The hand-off gives the time of one `judge` and of one generated attempt before and after.

## Oracle files (read-only for implementers)
- `crates/rh-sim/tests/mapgen_acceptance.rs` (red on the stub)
- `crates/rh-sim/tests/mapgen_acceptance_guard.rs` (green before and after: 36 attempts each of natural maps, maps with
  landmarks and maps without). A generator packet that is merged first or later makes it red on purpose; the coordinator
  takes the new numbers with the command in its head, in an `oracle-amend:` commit.
- `crates/rh-server/src/map_pool/acceptance_tests.rs` (red on the stub)
- `docs/backlog/packets/P-MAP-ACCEPT-1.md`

## 9. Validation commands
- `cargo test --locked -p rh-sim --features trusted-status-probes --test mapgen_acceptance --test mapgen_acceptance_guard`
- `cargo test --locked -p rh-server --lib map_pool`

## 10. Risk and suggested model tier
implementer-opus: the last gates of the generator decide which attempt a seed keeps; a changed order moves maps.

## 11. Known traps
- In the generator the first broken gate ends the attempt: do not run the certifier before the cheap gates there.
- `frames` rebuilt from a finished map carry only the anchor and the LOW lava; the generator passes its own.
- A map that does not load is not asked for its quests; its other faults are still listed. A wrong grid size ends early.
- `certify` and `intact` index by the full 160 x 160 grid and by `feature_grid`: check both sizes first.
- `judge` costs most on a map that takes every board (about 84 boards). Share `Sites` where the board does not repair.
- Seed 10 must stay playable for the existing touch-up tests.

## Open for the coordinator
- Frost's shadow reach is 1.6 here (the binding table); the sun packet in work still has 1.5. Both must end up the same.
- A straight run of at most 16 tiles is taken from the map review and refuses 35% of the maps; P-MAP-NATURAL-2 allows 40.
- The church faces west on 37% of the maps, and nothing in work changes that.

## Notes from previous attempts
