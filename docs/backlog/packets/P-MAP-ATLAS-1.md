# P-MAP-ATLAS-1: natural matches play saved maps

- **Serves:** not in the plan: owner approval 2026-12-22 (chat): "Instead of generating a new "perfect map" each game,
  just make 50 perfected maps right now and save them." Confirmed 2026-12-23 (chat): "Ideally I just want 50 curated
  random maps that can be saved and picked at random at the start of each lobby".
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer-opus (room-open path, a new committed data format)
- **Integration base:** tmp/world-merge-1222c
- **D-rules touched:** D1 loose proof · D2 n/a · D5/D6/D9 none (no rh-sim, wire or client change)

## 1. ID and outcome
The natural generator becomes an offline tool. A server started with `--natural-geography` takes each match's map from
files committed in `crates/rh-server/maps/natural/` and built into the binary. It does not run the generator for a
match, at start or when a quest board does not fit. This packet commits a provisional set of 6 maps from today's
generator; the coordinator picks the final 50 after P-MAP-NATURAL-2, -3 and P-MAP-LAVA-1 are merged. Everything here
holds for 6 to 200 maps.

## 2. Dependencies
None for the implementation. The final 50 wait for the map shape packets above.

## 3. Relevant legacy paths
- `packages/server/src/mapPool.ts:217` `take()` and `:128` `freshSeed()`: legacy generates a fresh map per match on a
  worker and keeps a queue. It has no saved maps: this packet is an intentional difference (DEV row below).
- `packages/server/src/mapPool.ts:232` `takeForTraining()`: not affected.

## 4. New paths
- `crates/rh-server/maps/natural/manifest.json` and one file per map (6 provisional maps)
- `crates/rh-server/build.rs` (embeds the folder)
- `crates/rh-server/examples/map_atlas.rs` (the tool)

The signatures are already stubbed in `map_pool/atlas.rs` and `map_pool/review.rs`.

## 5. Exclusive write scope
- `crates/rh-server/src/map_pool.rs`, `map_pool/{atlas,natural,review}.rs` (and new files under `map_pool/`)
- `crates/rh-server/src/{main,runtime}.rs`
- the new paths above; `crates/rh-server/README.md`; `.gitattributes` (mark the map files binary)
- `docs/DEVIATIONS.md` (the proposed row)

Not `rh-sim`. Nothing needed from it has to become public. Not `hosting/` or `.github/`.

## 6. Contracts and references
- C-RNG: the order of maps comes from server entropy (`map_pool::fresh_seed`), never from a match's `Secrets`.
- Chests, camps, spawns and quest boards keep coming from the match secrets, as today.
- R-AUTH: unchanged.

## 7. Behaviour to preserve
- `--natural-seed N` (`MapPool::start_natural(Some(n))`) generates live, as today, including its board retries.
- Without `--natural-geography`: unchanged (the P-MAP-3 worker pool, `--map`, training).
- For the same seed a client gets byte for byte the Welcome map the live natural maker sends.

## 8. Design and measurements

### Behaviour
- `start_natural(None)` is `start_atlas(Atlas::embedded()?, fresh entropy)`. Any load failure is a start failure
  naming the file (`main.rs` already prints it and exits 2). Every map is loaded, dressed and admitted at start.
- `Deck`: each saved map once in shuffled order before any repeats; never the same index twice in a row across a
  reshuffle (two or more maps).
- Quest board: `take_for_board` tries up to **min(len, 8) different maps** (by index, not by content). For each:
  `map_admission::needs_repair` false: serve it; true: `map_admission::prepare` on a copy, dress and admit that copy;
  an error from either: draw the next. All fail: `Err` (the room is not opened, the same error path as today). No call
  to `map_admission::generate` or the pipeline.
- `--natural-live` (development only; needs `--natural-geography`) keeps today's live generating pool. `main.rs` says
  in its start line which one runs, and for the saved one how many maps.

### Format and embedding
- `manifest.json`: `{"format": 1, "maps": [{number, seed, attempt, commit, mapHash, file, sha256}]}`. `open` verifies
  the format number, each file's SHA-256 and that the map's seed, attempt and hash match its row.
- A map file holds the whole `MapExport`, anchors included, in at most 80,000 bytes. Measured on 120 seeds: JSON is
  320 KB per map (16 MB for 50). Run-length coding the five 160x160 grids and keeping the rest as JSON gives 55 KB
  (2.8 MB for 50 in the binary; 12.6 KB each, about 0.63 MB for 50, as git stores them). No dependency is needed, so
  prefer that. `miniz_oxide` (13 KB each) is in `Cargo.lock`, but a new edge to it edits `Cargo.lock`, which is the
  coordinator's.
- Embedded, not read from disk: a deploy is one binary and cannot lose its maps. `hosting/Dockerfile` already copies
  `crates/`, so no hosting change. `build.rs` must print `rerun-if-changed` for the folder and fail on a listed file
  that is absent.
- Decoration is **computed at load**, not saved. `dress_natural` takes 51 ms a map (max 192 ms, release) and about 1,200
  props; saving it would go stale on every dressing change. Load per map: parse 4 ms, validate 1.5 ms, dress 51 ms,
  admit 2 ms, so about 3 s for 50 and 12 s for 200 on one thread. Use a few threads.

### Board refusals today (120 seeds x 200 boards, today's generator)
- 21.7% of (map, board) pairs are refused; 56 of 120 maps refuse at least one board; the worst refuses 154 of 200.
- All are placement refusals ("missing reachable required landmark" for Watchtowers and BarrowRun, "missing detached
  shrine beside the signature hall" for PilgrimsPath). `prepare` itself never failed.
- Today each refusal regenerates attempts `attempt+1..24` while the room opens (0.6 s mean, 2.8 s max per attempt).
- So the tool must reject candidates that refuse any of 64 boards. 64 of the 120 refused none of 200.
  Seeds 4, 5, 8, 10, 11 and 13 refuse none of the first 16 (`Secrets::from_seed(0..16)`) and can be the provisional 6.

### The tool (`cargo run --release -p rh-server --example map_atlas -- ...`)
- `candidates <first-seed> <count> <out-dir>`: parallel over seeds. Writes `scores.csv`, one top-down picture per
  candidate (regions, rock, anchors, camps, chests, spawns) and contact sheets with each map's number and main scores.
  Write PNG by hand (stored deflate blocks); no image dependency.
- Hard limits: certified, and `board_refusals(map, 64) == 0`. Print every other measure and keep any further limit as a
  named constant with no rejection until the coordinator has looked at the sheets.
- Measures (`review::Measures`): floor share; each region's share; best-to-worst spawn spread of the walk to camps, to
  chests and to the centre; longest straight border between regions; add rock formations per region.
- Frost lake, for the owner's lake rule (OWNER_DECISIONS 2026-11-14): tiles of the ice lake nearest the Frost mouth
  anchor, dry tiles between them, number and size of the other lakes, and one column "lake rule met" (340 to 460 tiles,
  3 dry tiles, one second lake of 60 to 200). Port the measure from `crates/rh-sim/tests/mapgen_land_frost.rs`
  (`size_rule`, `gap_rule`, `second_rule`); the dry way may be left out. A column, not a rejection: the coordinator
  picks only maps that meet it for the final 50, so expect about one candidate in five to pass and make several
  hundred candidates practical (print the time per seed).
- `review::likeness` in 0..=1 from the order of the regions round the centre, landmark places and rock overlap.
  `pick_spread` uses score and likeness; the tool prints its suggested 50.
- `save <dir> <seed>...`: writes the folder; `commit` is `git rev-parse --short HEAD`, with `-dirty` if the tree is.
- `check [dir]`: `Atlas::open` only (checksums against the manifest), generating nothing.

### Remaking the saved maps
`candidates` over a few hundred seeds, look at the sheets, `save crates/rh-server/maps/natural <chosen seeds>`, `check`,
run `cargo test -p rh-server`, commit the folder.

### Stale maps after a generator change
The saved maps keep serving as saved. `saved_maps_match_the_generator` is `#[ignore]`d, so the gate never blocks on it:
`cargo test --release -p rh-server --lib saved_maps_match_the_generator -- --ignored` lists the stale maps and says how
to remake them. Two tests stay blocking on purpose, because they are what players would meet: a saved map that no longer
loads or validates, and one that refuses one of 16 boards under the current board rules.

## Existing tests that pin what this changes
- `crates/rh-server/tests/world_natural.rs` `fixed_takes_are_cached_and_random_start_never_drops_back_to_a_plain_map`:
  asserted that a random start's map equals a **fresh generation** of its seed. That would block every generator change.
  **Changed (`oracle-amend:`, for the owner):** it now equals the saved map of that seed. The fixed-seed half is kept.
- Same file: the flag test and `actual_natural_maps_keep_their_terrain_and_dress_open_floor`: unchanged.
- `src/map_pool/natural_tests.rs`: live maker anchors, fixed-seed board preparation: unchanged.
- `src/map_pool/tests.rs`: worker pool and `for_quest_board`: unchanged.
- `examples/world_export.rs` uses `start_natural(Some)`: unchanged.

## Acceptance checks
- `scripts/gate.sh --oracle packet/P-MAP-ATLAS-1` passes (full).
- `map_atlas -- check crates/rh-server/maps/natural` passes.
- `map_atlas -- candidates 1 24 <scratch dir>` produces the table, pictures and sheets; the hand-off says how long.
- A server started with `--natural-geography` logs the saved count and opens a match.

## Oracle files (read-only for implementers)
- `crates/rh-server/src/map_pool/atlas_tests.rs`
- `crates/rh-server/tests/world_natural.rs` (the `oracle-amend:` commit)
- `docs/backlog/packets/P-MAP-ATLAS-1.md`

## 9. Validation commands
- `scripts/gate.sh --quick`; `cargo test -p rh-server --lib map_pool::atlas_tests`
- the tool commands above (created by this packet)

## 10. Risk and suggested model tier
implementer-sonnet: one crate, no sim state, tick, wire or secrets change. The care is in the pool's `target == 0`
branch and the bounded board search. The tool's pictures and scores are the larger part of the work.

## 11. Known traps
- With `target` 0, `take_selected` calls `fallback()`, which **generates on the caller**. The saved pool must branch
  before it.
- Bound the board search by map index: two saved maps with the same content must not loop it.
- A saved map must never be altered by a board: repair a copy.
- A room's `Served` seed and hash name the saved map picked, not the repaired copy.
- `Settings::from_args` rejects unknown `--natural*` options: add `--natural-live` to that list.
- A test build reads the folder through `build.rs`; `save` in tests writes only to temporary folders.

## Proposed DEVIATIONS row
`DEV-049 | world | legacy generates a fresh map per match | natural matches play a committed set of generated maps |
owner direction 2026-12-22`.

## Later, outside this packet (owner approval)
Nothing in `hosting/` or `.github/` changes now. Turning natural geography on in hosted launch flags, and a
non-blocking CI step for the stale-map test, would each be a protected-path edit.

## Notes from previous attempts
