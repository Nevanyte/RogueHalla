# P-MAP-LAKE-1: the Frost lake keeps the owner's rule by the way it is laid

- **Serves:** not in the plan: owner request 2026-12-23, verbatim: "Maybe just change the way frost lake is generated to
  meet standards instead of randomly generating 3000+ maps?"
- **Implementer tier:** implementer-opus (`rh-sim` map generator, changes generated maps)
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/maps-1223b` @ 49115186e
- **D-rules touched:** D1: no legacy counterpart (DEV-020, DEV-046); maps without the natural option stay byte-identical · D2
  n/a · D5/D6/D9 none

## 1. ID and outcome
On natural maps the Frost lake is no longer grown on whatever ground the camps, routes, towers and rock leave over. Its
ground is settled right after the camps, before anything else stands: the lake before the cave's mouth, the dry way round
it, and later one smaller second lake. The towers, the spawns and the rock then keep off it. The owner's whole lake rule
(`docs/OWNER_DECISIONS.md`, row 2026-11-14 "Frost lake"; numbers in `style_rime::lake_rule`) holds on more than nine maps in
ten, and both watchtowers that the Watchtowers quest needs stand and can be walked to on nearly every map.

The rule stays a set of targets (that row): no attempt is refused for missing it.

A working prototype is on `proto/P-MAP-LAKE-1b` @ b4a55a0a4: read it, and take from it what is good. It is not reviewed.
`crates/rh-sim/examples/lakeprobe.rs` there prints every measure of this brief for a range of seeds.

### Why the rule failed (seeds 1-512 of natural maps before, unless said otherwise)
The whole rule held on 13 maps (2.5%), both towers on 77%, both together on 1.6%.
1. **Too little ground is left before the mouth** (size held on 19% of maps, median 218 tiles). Of 839 tiles in front of the
   mouth about 174 are camp and road ground, 26 are rock and 138 are the lanes of spawn routes; about 325 stay open, and the
   piece that hangs together with the near shore grows to a median of 282 tiles. The shelves then take some 45 more.
2. **The pond step breaks the gap.** `geography::pools` redraws each frozen pond's shore; the three dry tiles held on 99% of
   160 maps before it and on 51% after it.
3. **Rock laid later closes the dry way** (held on 74%) and splits the second lake (held on 65%).
4. **Towers:** the recipe looks for ground beside a lake's middle, stops after six refused walls, and gives up; the second
   tower had no second try.

### What the prototype does
- `style_rime/bed.rs` (new): `Bed::plan` lays the lake from a landing exactly four steps from the mouth, as the deepest 396
  tiles of an ellipse bent by hashed noise, on ground that is off the camps, the road and the borders; it moves the outline
  back when the middle strays off the line, and tries twelve outlines and three distances from the camps until the rule holds
  and no dry ground is shut in. The cave is landed on a bare copy of the landmark stage to read its mouth.
- `rime.rs` `apply_beside`: both towers through the whole-zone search (`LandmarkSearch::best`), one between lake and arena,
  one far from the lake; a try on ground of two camps is ranked last, since its walls would cut a territory.
- The spawns are picked on ground whose walk crosses at most 8 tiles of the lake (the spawn gate's own limit) and the pool is
  packed fuller (`spawns::fill_pool`: a free place, or two for one, by the same distance rules). At least two players start
  in Frost: two maps of the first trial had none, and refused every quest board.
- Then the dry way is laid again on the finished ground, and the second lake on open ground clear of the spawns' lanes.
- The styler takes the bed as it is, handed over as marks of the cave's frame; the pond step skips it and only freezes the
  lanes the styler had left dry; rock banked against the cave is cleared from the dry way.

### The maps that still fail
About 7 in 100. On most of them a camp stands 7 tiles straight before the mouth (the Prefix gave up the cave's soft fan, by
the owner's decision, so that the camp could be placed), and its protected ground covers the only tiles four steps from the
mouth. On the others the camps push the lake more than four tiles off the line. Camps must stay where the plain map has them
(`natural_land_draws_nothing_and_moves_no_site`), so this is left as it is.

## 2. Dependencies
P-MAP-NATURAL-3 and P-MAP-LAVA-1, both in the base.

## 3. Relevant legacy paths
None for the lake rule. The legacy Frost zone grows its lakes in `packages/shared/src/zoneStyle/rime.ts`; that code path is
unchanged for every map without the natural option.

## 4. New paths
- `crates/rh-sim/src/mapgen/style_rime/bed.rs`

## 5. Exclusive write scope
- `crates/rh-sim/src/mapgen/style_rime/**`
- `crates/rh-sim/src/mapgen/geography/pools.rs`; `geography/mod.rs` for the visibility of `field` only
- `crates/rh-sim/src/mapgen/landmarks/recipes/direct_family/rime.rs` and `direct_family/tests.rs`; `recipes/mod.rs` for one
  forwarding function (the tower recipe itself changes for natural maps, as the coordinator allowed)
- `crates/rh-sim/src/mapgen/spawns/mod.rs`: new functions beside the picker; the picker's draws and results stay
- `crates/rh-sim/src/mapgen/pipeline/mod.rs`: the bed's calls in `build_attempt`
- `crates/rh-sim/tests/content.rs`: one `NON_GAMEPLAY` row if `bed.rs` declares a `const`
- not `geography/{banks,borders,corners,formations,ruins}.rs`, `landmarks/signature/`, `style_scorch/`, any Unity file

## 6. Contracts and references
- Determinism: hashed noise and `crate::math` only, ordered iteration, no clock. ADR 0028, DEV-020, DEV-046.
- No wire, protocol or content-hash change. No new feature kind.

## 7. Behaviour to preserve
- Maps without the natural option: byte for byte.
- Natural maps: the main stream after the Prefix and Landmarks phases, the anchors, the camps and their sites are those of the
  plain map on the same attempt. The Spawns phase may draw more: the stream differs from there on.
- The spawn rules themselves (distance, sight, ring, walks at most 1.2 apart, at most 8 tiles of hazard).

## 8. Acceptance checks
`scripts/gate.sh --quick --oracle packet/P-MAP-LAKE-1 --base tmp/maps-1223b`. The oracle runs on seeds 1-256, made as the
server's natural pool makes them.

| Test | Threshold (of 256 maps) | Today | Prototype |
|---|---|---|---|
| `the_whole_lake_rule_holds_on_nine_maps_in_ten` | mouth lake 231, dry way 250, second lake 250, whole rule 231 | 8, 191, 160, 7 | 237, 256, 256, 237 |
| `both_watchtowers_stand_and_can_be_reached` | two towers 250; rule and towers 231 | 188; 5 | 256; 237 |
| `the_shore_is_not_a_drawn_figure` | median share outside the lake's own ellipse at least 0.05 (a drawn ellipse: 0.01 at most); median longest straight shore at most 13; no dry ground ringed on 246 | 0.08; 9; 157 | 0.07; 11; 253 |
| `the_ice_share_stays_within_a_fifth_of_option_off` | 0.8 to 1.2 | 0.69 (0.091 against 0.132) | 1.14 (0.151) |
| `players_still_start_in_frost` (guard) | 250 | 256 | 253 |
| `no_map_is_lost_and_few_attempts_are_spent` (guard) | none lost, at most 748 attempts | 0; 748 | 0; 593 |

Measured with the prototype, before and after (report the same table for the implementation):

| | Before | Prototype |
|---|---|---|
| Seeds 1-512: maps kept | 512 | 512 |
| attempts a map (worst) | 3.00 (12) | 2.36 (15) |
| mouth lake, median tiles | 218 | 394 |
| size / gap / line at most 4 off | 19% / 50% / 60% | 100% / 100% / 98% |
| mouth-lake target (all of these) | 3% | 93.6% |
| dry way / second lake | 74% / 65% | 100% / 100% |
| **whole rule** | **2.5%** | **93.6%** |
| two reachable watchtowers | 77% | 100% |
| **rule and towers** | **1.6%** | **93.6%** |
| spawns / of them in Frost | 25.2 / 4.5 | 25.6 / 3.4 |
| maps where nobody starts in Frost | 0 | 6 |
| chests / camps | 25.1 / 50 | 25.0 / 50 |
| Seeds 1-128, `map_atlas candidates`: pass all 64 boards | 68 | 91 |
| camp spread, median / 90% / worst | 313 / 416 / 580 | 326 / 431 / 640 |
| chest spread | 742 / 1031 / 1383 | 720 / 1056 / 1445 |
| centre spread | 672 / 800 / 832 | 736 / 832 / 992 |
| Seeds 1-120 x 12 boards: refused for Watchtowers | 136 | 0 |
| refused for want of a Frost spawn | 0 | 12 (seed 39) |

**Two costs.** (1) The walks to the centre are less even: the spread's median grows by 64 units, two tiles. Fewer players fit in
a ring of even walks once the lake lies in it. With an evener ring (1.12 only below 24 places instead of 26) the centre spread
is 704 / 800 / 928, but the rule holds on 89.1% and an attempt more is refused on every third map. (2) Frost has one spawn fewer
on average, and on 6 of 512 maps none. The implementer should try to bring that to 0; the oracle allows 6 in 256.

### Existing tests and what they pin
Run with the prototype: all `mapgen` library tests, `content.rs`, `mapgen_land_frost.rs`, `mapgen_lava_field.rs`,
`mapgen_signature_frost.rs`, `mapgen_signature_frost_lake.rs`, `world_geography.rs`, `world_natural_borders.rs`,
`world_natural_formations.rs`, `rh-mapdress` `natural_scenery.rs`, `rh-server` library `map_pool` and `world_natural.rs`. The
other test files were not run.

**Contradicted by this packet; to be cleared by the coordinator before an implementer starts:**
- `crates/rh-server/src/map_pool/touch_tests.rs` and `touch_guard_tests.rs`: 15 tests touch up the map of one fixed seed, 10, and
  need it to take every quest board. The prototype's map of seed 10 refuses board 0 (Barrow Run, the Plague mounds). They assert
  nothing about the lake. They need a seed whose new map passes; the implementer's maps decide which. An `oracle-amend:` of the
  seed alone.

**Red on the base already** (run there on 2026-12-23), not caused here:
- `world_natural_borders.rs` `maps_without_natural_mode_do_not_change`: the digest of the signed maps is 9136451023446724223 on
  the base and with the prototype alike, the pin says 13613833313160557032. The pin is older than the base. Until it is renewed
  this guard cannot protect this packet: compare the digest with the base's by hand. It and the next two also stop
  `scripts/gate.sh --oracle-check` ("red outside the oracle"), which is otherwise clean on this branch.
- `world_natural_borders.rs` `the_land_certifies_and_walks_as_before` and `world_natural_formations.rs`
  `the_formations_certify_and_leave_room`: red on the base, green with the prototype.
- `natural_scenery.rs`: `scenery_stands_in_groups` and `every_region_has_calm_ground` red on the base; with the prototype only the
  first (seed 4, Plague: 25 props, wanted 30). Eight fixed seeds at the edge of their limits: any new map moves them.

**Kept, green with the prototype:** `mapgen_land_frost.rs` (the lake rule's floors on maps that are not natural),
`natural_land_draws_nothing_and_moves_no_site` (the stream after Prefix and Landmarks, anchors, camps), `world_geography.rs`.

## Oracle files (read-only for implementers)
- `crates/rh-sim/tests/world_natural_lake.rs`
- `crates/rh-sim/tests/support/natural_lake.rs`
- `docs/backlog/packets/P-MAP-LAKE-1.md`

## 9. Validation commands
- `cargo test --locked -p rh-sim --test world_natural_lake`
- `cargo run --release -p rh-server --example map_atlas -- candidates 1 128 <dir>`: board pass rate and fairness walks

## 10. Risk and suggested model tier
Opus: the change crosses five stages of one attempt, and each reads what the last one left. A small change moves every natural
map, so single-seed tests elsewhere can turn red by chance.

## 11. Known traps
- `StyleRuntime::surface` refuses ice on a spawn's lane, so a lake across a lane is cut in two. The prototype freezes the lanes
  afterwards, in `shape_pools`; ice on protected ground (spawn pads, camps) is a `StyleBreach`.
- A dry way over ground that already carries terrain (lava, ember of another region) is a `StyleBreach` too once protected.
- `bank_walls` lays rock against the cave on protected ground. Clear the way again after it.
- Quest boards need a player who starts in Frost.
- Closing too much ground to spawns costs maps; an even, tight ring of spawns costs the lake. See the table of ring widths.
- The committed saved maps (`maps/natural`) do not change by this packet; making them again is the coordinator's step.

## 12. The new ice hall comes after this packet
The final hall plan (`.agent-runs/lore-20261223/deliver/icehall/cave.txt`: 30 wall tiles at four corners and five notches become
open ground) is a packet of its own, right after this one. It changes signed maps that are not natural, their pins and goldens,
and `docs/landmarks/blueprints/cave.txt`, all of which this packet keeps. Checked here: the prototype with that plan, seeds
1-128, keeps every map at 2.30 attempts; the rule and both towers hold on 90.6% (89.8% with today's plan); no lake tile lies in
the hall's 29 x 29 box, because the bed keeps off the whole core band. Two things for that packet: `geography::banks::cave` reads
every floor gap in the edge of the hall's box as mouth, so the notches would count as mouths; and the sundial's 5 x 5 place is
wholly free on 104 of 128 prototype maps (99 before), so it needs a reservation of its own.
