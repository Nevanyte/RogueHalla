# P-MAP-NATURAL-2: natural maps get borders, outer walls and pools that look formed

- **Serves:** not in the plan: owner direction 2026-12-22 (natural shapes for the whole map; art theme "Fog Hill of the
  Five Elements x Breath of the Wild"), relayed by the coordinator. Follows WORLD-02 to WORLD-04.
- **Implementer tier:** implementer-opus
- **Reviewer:** reviewer-opus
- **Integration base:** `lay/P-MAP-NATURAL` (one commit, `cbbb22102`, on `agent/claude/WORLD-1` @ `48ab78863`). Gate
  commands take `--base lay/P-MAP-NATURAL`.
- **D-rules touched:** D1 natural mode has no legacy counterpart, default maps keep parity · D2 generated-map sweep ·
  D5/D6/D9 none

## 1. ID and outcome

Only in natural mode (`Pipeline::with_natural_geography`, the server's `--natural-geography`), decor-free signature maps:

1. Region borders wander: smooth contours with bays and tongues, no long ruler-straight stretch.
2. The outer wall and the outside of Frost's cave are banked with rock, one to four tiles thick, unevenly, with bare
   stretches between.
3. Each bog pool becomes one to three thin crescents along the contour round the great stump; frozen ponds get one smooth
   shore.
4. Ordinary walls that meet only at a corner are joined.

The maps certify, walk and draw as before. Rock formations are the stacked packet P-MAP-NATURAL-3.

## 2. Dependencies

- WORLD-01 to WORLD-04 (in the base).
- `lay: ...` @ `cbbb22102` on `lay/P-MAP-NATURAL`: `signature::wind_dir16(front, zone)`, shared with the scenery packet
  (`rh-mapdress`) and the client. It has its own branch because the gate takes no source file in a packet commit that is
  not `stub:`. This packet does not use the wind; P-MAP-NATURAL-3 does.

## 3. Relevant legacy paths

Natural mode has none. The rules it must keep come from:

- `packages/shared/src/mapgen.ts:309-324,388,464-478`: styling, repair, certification order.
- `crates/rh-sim/src/mapgen/zones.rs` and `growth.rs` (`balance_repair`, `peel`): the port of the partition. **Its balancer
  peels whole rows in index order and is itself what makes the borders straight**: a warped border that starts at 13 to 28%
  straight comes out at 36 to 50%. The new pass must balance areas its own way.

## 4. New paths

- `crates/rh-sim/src/mapgen/geography/{borders,banks,corners,pools}.rs` (stubs in place)
- one more file under `geography/` for the shared noise and distance fields, if wanted

## 5. Exclusive write scope

- `crates/rh-sim/src/mapgen/geography/{mod,borders,banks,corners,pools}.rs`, plus the new field file
- `crates/rh-sim/src/mapgen/pipeline/mod.rs`: the hooks are in place; change them only if a signature must change
- `crates/rh-sim/tests/content.rs`: rows for new `const` items only (`every_const_in_the_source_tree_is_registered_or_explained`)

## 6. Contracts and references

C-MAP, C-RNG, C-PARITY. DEV-045 covers outcrops only; this packet proposes DEV-048 (section 10). Owner decisions kept:
Holy's 3 x 3 pier grid, Haunted's fence rows, the cave, the volcano and the great stump (docs/OWNER_DECISIONS.md, rows of
2026-11-10 to 2026-11-15).

**Where the border pass runs, and why.** Right after the Prefix, before the landmark stage. The Prefix has drawn for and
fixed the camps, the reserved sites and their fans, so the main stream is untouched; no reader of the zones has run yet, so
landmarks, spawns, stylers and repair all see the final border. Inside `partition_zones` it would move camps and draws.
After the stylers it would leave features in the wrong region.

## 7. Behaviour to preserve

- Natural mode off: every map byte-identical.
- No gameplay draw added, removed or reordered: choices are hashes of seed, attempt and coordinates.
- Landmarks, camp centres and chests stand where the same attempt puts them without natural mode.
- Every certify gate, spawn walk ratio at most 1.2, at most 8 hazard tiles on a spawn's walk, zone areas within 8 tiles of
  each other, ring contact at least 24, slivers at most 100, floor share max/min at most 1.15.
- Built things stay regular.

## 8. Acceptance checks

`crates/rh-sim/tests/world_natural_borders.rs`, seeds 1 to 8, on finished maps. "Trial" is the prototype (section 11).

| Check | Today | Trial | Floor | Why this floor |
|---|---|---|---|---|
| Corner-only joins, sweep / one map | 371 / 57 | 16 / 5 | 40 / 10 | Some joins have no fillable tile (reserved ground). Room for twice the trial. |
| Border in straight runs of 6+, sweep / one map | 51.8% / 65% | 28.2% / 34% | 36% / 42% | A smooth line with no favoured direction has about 21%. Half-way between the trial and today would already look ruled, so the slack is a third of that gap. |
| Longest straight run of border | 57 | 32 | 40 | The trial's 32 is on seed 8, where reserved ground pins the border. |
| Outer wall banked, sweep / one map | 0% / 0% | 32% / 21% | 22% / 12% | Bare stretches are wanted: also at least 40% stays one thick. |
| Outer wall two thick / three thick | 0% / 0% | 15% / 11% | 5% / 5% | Rules out one even second layer. |
| Longest even stretch of outer wall, mean | 148 | 102 | 120 | **Guess.** One map of the trial still has 148. |
| Bank tiles against the cave, sweep | 0 | 113 | 50 | **Guess**: under half the trial; on two maps the cave has no room. |
| Bog pools of 10+ tiles: count, along the contour, twice as long as wide | 14, 50%, 93% | 33, 100%, 100% | 22, 85%, 85% | Chance alone puts a third within 30 degrees. |

Guards, green today: 10 attempts for the sweep, at most 14; every map certifies; floor at least 84.5% (today 87.0, trial
85.2); walk stretch from natural rock at most 1080 permille on any spawn and 1010 on average (today 1063 and 1004); main
stream at the Prefix and after the landmarks, anchors, camps and repeatability; digest of natural-off maps.

The brief's stretch limit of 1030/1050 is the stylers' own guard, checked before the later zones build. Finished maps
already reach 1063 today, so the test uses finished-map numbers.

- `scripts/gate.sh --quick --base lay/P-MAP-NATURAL --oracle packet/P-MAP-NATURAL-2` passes.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/world_natural_borders.rs`
- `crates/rh-sim/tests/support/natural_shape.rs`
- `crates/rh-sim/tests/world_geography.rs` (amended, below)
- `docs/backlog/packets/P-MAP-NATURAL-2.md`

### Existing tests that pin what this changes

- `crates/rh-sim/tests/world_geography.rs` `compact_outcrops_do_not_replace_landmarks_or_close_borders`: compares natural maps
  with plain ones and asserts every extra wall is an outcrop. **Conflict**: banks and moved borders also add walls.
  **Amended for the owner to approve** (`oracle-amend:` commit): both sides now have this packet's steps and only one has
  outcrops, so it still pins the outcrops alone. No number changed.
- Same file, `unsigned_and_plain_paths_still_match`, `every_pair_has_its_own_geology_and_a_gradual_normalized_contact`: stay.
- `crates/rh-sim/src/mapgen/geography/shape_tests.rs`: `weather` stays as it is.
- `crates/rh-sim/tests/world_shelter.rs`: sheltered camps without natural mode, unaffected.
- `crates/rh-server/tests/world_natural.rs`, `crates/rh-server/src/map_pool/natural_tests.rs`: compare natural mode with itself,
  no pinned bytes. Not run on the trial.

### Pinned files natural maps could feed

None is generated in natural mode, so nothing is regenerated. A change in any of them is a defect of the implementation.

| File | What it is |
|---|---|
| `maps/first-playable.json` | hand-authored |
| `crates/rh-sim/src/mapgen/fixtures/*.json`, `parity/**` maps | captured legacy or natural-off (`parity/README.md`) |
| `crates/rh-sim/tests/support/signature_pins.rs` | digests of natural-off signature maps |
| server map pool | built at start-up in memory; natural maps change with this packet, no file holds them |
| content hash `cb811d19ebed6dfe` (`parity/abilities/hash-tape.json`, `protocol/fixtures/archetypes_v1.json`, `BakedContent.cs`, browser proof scripts, hosting release files) | folds the rule tables (`visit_content`): keep natural tunables out of any `Definition` it visits |

## 9. Validation commands

- `cargo test --locked -p rh-sim --test world_natural_borders --test world_geography --test content`
- `cargo test --locked -p rh-server --test world_natural`
- `scripts/gate.sh --quick --base lay/P-MAP-NATURAL --oracle packet/P-MAP-NATURAL-2`

## 10. Risk and suggested model tier

Opus: a change to region shape reaches spawns, repair and every certify gate. Proposed DEV-048 (world, Proposed): natural
mode redraws region borders, banks long walls and lays bog pools along contours.

**More attempts on a wide sweep.** Seeds 1 to 40: today 105 attempts and a map for every seed; trial 145 and one seed gets
none in 16. The eight-seed guard does not see this. The extra refusals are spawn walk ratio, discarded signature and Frost's
lake at the cave mouth. Worth fixing here: refuse a border try that lengthens a spawn's walk, and hold the shore at the
mouth. Report attempts on seeds 1 to 40 in the hand-off.

## 11. Known traps

- The prototype is on `proto/P-MAP-NATURAL` (`0ba71158a`; never merge it): `geography/{borders,corners,field,shapes}.rs`,
  it passes this oracle; probe `cargo run -p rh-sim --example natprobe -- bckop 1 8`, pictures in `docs/evidence/map-natural-proto/`. Its knobs are
  environment variables and it prints; the simulation may do neither.
- Border: retry the noise up to 24 times and keep the old border when no try holds the limits. Clean spurs too thin for a
  camp's clearing before balancing, or slivers refuse the map.
- Banks: never split a camp's territory or a passage (radius refusals); keep off the cave's mouth.
- Pools: a pool touching another feature must leave that feature tiles of its own (`feature ... counts 0 tiles`); stay two
  tiles from landmark boxes or the signature is discarded.
- Ice needs floor on all eight sides.
- `f64` trigonometry only through `crate::math`; no platform libm, no hash-ordered collections.

### Follow-ups outside this packet

- `crates/rh-server/examples/world_survey.rs` `Pairs.compare` assumes natural mode only adds outcrops and will stop on its own
  assertion. One line: compare with `with_natural_parts(Parts { outcrops: false, ..Parts::land() })`.
- One-tile-wide straight walls: the count is dominated by fences and the cave's own walls, both built. The outer-wall
  thickness check covers the natural case.
- The spread of shore width was tried as a measure and dropped: 60 today, 61 in the trial.
- "Wet ground near water" is dressing (`rh-mapdress`): the simulation's only wet ground is the slowing bog.

## Notes from previous attempts
