# P-MAP-COLISEUM-2: the round arena with an obelisk in its middle

- **Serves:** not in the plan: owner request 2026-12-23 ("Make it rounder, taller or more complete, with the big arches
  going all the way around ... make sure it appears properly centred"), with an obelisk in the middle
- **Implementer tier:** implementer-opus (map generation, map validation, quests, bots and the server's pool: cross-crate)
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/world-merge-1223o` @ `a67eea916` (stacked: not the branch in `docs/agent/INTEGRATION_BRANCH`);
  numbers called "today" were measured on `tmp/world-merge-1223i`
- **D-rules touched:** D1 loose proof (no legacy counterpart; the legacy arena stays byte-identical) · D2 n/a ·
  D5/D6/D9 none

## 1. ID and outcome

Newly made grand maps carry a round arena, 40 x 40 tiles (60 to 99 both ways), with walls about 3 tiles deep, four gates on
the axes and an obelisk of 2 x 2 wall tiles in the exact middle. The four healing pickups stand 4.5 tiles from the middle,
one toward each gate. Everything that walks to, from or through the arena's middle uses a named floor tile inside the arena
instead. Maps already in files keep their arena, their pickups and their rules.

## 2. Dependencies

The base above. The client's drawing of the building (P-WORLD-MODELS-1 and its followers) lands together with this packet.

## 3. Facts (checked in the code of the base)

**The plan.** `crates/rh-sim/src/mapgen/coliseum_round.txt`: `#` wall, `+` gate, `O` obelisk, `.` floor, `-` outside. Checked
by script: mirrored both ways and on the diagonal (the certifier's `coliseum-footprint` asks for all three); 880 floor tiles
(848 sand, 32 in passages), 16 gate tiles, 388 wall, 4 obelisk; each free tile lies in a 2 x 2 free block and all those blocks
connect; the eight spawns of today have their 3 x 3 free; no floor tile touches the outside.

**Two arenas already exist** (`mapgen/coliseum.rs`): `fixed_layout` (legacy, 18 x 18, pinned by a digest) and `grand_layout`
(octagon, 36 x 36). Maps in files carry either. The round one is a third, `round_layout`.

**Legacy:** `packages/shared/src/coliseum.ts:17-18` has one arena, half width 9 and chamfer 13, with its centre tile kept
clear (`:29`). It walks to that centre in `packages/shared/src/planning.ts:26`, `quests.ts:354` and
`packages/server/src/bots/brain/strategy.ts:740, 819`, and starts a trader there in `packages/server/src/sim/traders.ts:29`.
Nothing in this packet changes the legacy arena.

### The middle: `centre` for directions and distances, `inside` for walks

`coliseum.centre` stays the centre of tile (80, 80), which is now stone. The second place is **the tile inside the arena**:
`FixedLayout::inside()` while a map is made, `ColiseumDef::inside()` on a finished one. Both follow one rule,
`coliseum::inside_tile(rect)`: (80, 85) for the round rectangle, the centre for every other. It is worked out from the
rectangle and stored nowhere, so no map file and no message changes.

| Place | Uses today | Belongs to |
|---|---|---|
| `mapdata/validate.rs:555` | the centre must be floor: **no round map would load** | inside |
| `mapdata/validate.rs:198` | the centre lies in the arena's ground | centre |
| `mapgen/spawns/mod.rs:224` `prepare` | start of the walk field; a start in stone is skipped, so **no spawn is ever found** | inside (`prepare_from`) |
| `mapgen/repair/mod.rs:293` `wallable` | start of a count; stone is counted too, the sum is one too high and **no pocket is ever filled, without a word** | inside |
| `mapgen/repair/mod.rs:260` | start of the flood that walls off the unreachable; works from stone by luck | inside |
| `mapgen/pipeline/mod.rs:552, 897` | kept walkable for pools; end of each spawn's measured walk | inside |
| `mapgen/style_warren/walk.rs:38` | one of the walk's starts, dropped when it is stone | inside |
| `mapgen/certify/mod.rs:339` (rules `closed-connectivity`, `coliseum-interior`, `reachability`) and `keep[centre]` | connected to the centre; no pillar on it | inside |
| `mapgen/certify/mod.rs:908`, `certify/diagnostics.rs:431, 469, 574` | the walk from each spawn, and the words for the rules above | inside |
| `mapgen/certify/mod.rs:474`, `diagnostics.rs:574` | the centre is a middle tile | centre |
| `mapgen/certify/mod.rs:802`, `zones/camps/mod.rs:441, 728`, `zones/mod.rs:53, 90`, `spawns/mod.rs:295`, `landmarks/signature/site.rs:424`, `style_rime/mouth_lake.rs:299`, `style_rime/targets.rs:173`, `style_zones/guarantee.rs:85` | distance or direction | centre |
| `quests/placement.rs:73` `home_component` | the ground that counts as home (a vote of the spawns stands behind it) | inside |
| `quests/placement.rs:462, 651`, `quests/giver.rs` | order by distance, a direction | centre |
| `traders/runtime.rs:94` | where a trader starts when no place is free | inside |
| `systems/planning/deal.rs:45` `spawn_walks` | the length of each start's walk, by which starts are dealt; from stone the lengths are **a little wrong, without a word** | inside |
| `systems/coliseum.rs:24` | which spawn lies nearest a point 5 tiles from the middle | centre |
| `rh-policy` `strategy/engine.rs:1251, 1420`, `strategy/types.rs:238` | a bot walks there | inside (new field `ColiseumDef::inside`) |
| `rh-policy` `tactics/world.rs:607` | the ring of 5 tiles on which a bot holds; each point is tried for floor | centre |
| `rh-server` `map_pool/review.rs:265` | takes the nearest floor already | leave |
| `rh-server` `map_pool/review.rs:224, 387`, `rh-mapdress` (rectangle and gates only) | directions, a rectangle | leave |
| `rh-headless` (`lib.rs:123`, `camp_bench`, `first_playable`), `sim.rs:466` | start for a map without spawns, or on the legacy arena only | leave |

The path finder moves a goal in stone to the nearest floor (`pathfind.rs:384`), so a walk that still aims at the centre
does not fail: it ends beside the obelisk, a little nearer to some spawns than to others. That is why such a place is easy
to miss.

**Client library** (`client-unity/RoguehallaNet`): nothing to do. The message carries the rectangle and the gates, not the
centre (`Protocol/MapBlob.Read.cs:96`); gates, sight and walk prediction read the tiles and the rectangle they are sent
(`Net/Ui/ColiseumGates.cs`, `Net/Vision.cs:76`). Recognising the building by its width is `Relief/ReliefArena.cs` in the
Unity project: the drawing packet's.

**Old and new maps.** The rectangle tells them apart: 18 legacy, 36 the octagon, 40 at (60, 60) round. A file keeps its
arena, its pickups (`heal_pickups::spots`) and its walks. The six saved maps in `crates/rh-server/maps/natural` are
octagons and are served as they are until they are made again (`map_atlas`, a separate step after this packet, because the
other map packets change the generator too). Only a map that a quest board refuses is made anew, with the round arena
(`map_pool.rs:266`; the question there is asked with `GRAND_DEFINITION.half` and must also know 40).

**Identities.** Content hash: unchanged. The grand arena's numbers are outside it by the row in `tests/content.rs:66`; the
plan is text and needs no row; a new number `const` would need one, so write none. Wire format, checkpoint, replay and
observation versions: unchanged. Every newly made grand map gets another map hash.

### Attempts per certified map (natural maps, release; a seed without a map counts 16)

| Seeds | Octagon, today | Plan dropped in (prototype) | Prototype, landmarks 2 tiles nearer |
|---|---|---|---|
| 1 to 300 | 914, 2 without a map | 956, 3 without | |
| 1 to 900 | 2808 (3.12 a map), 4 without | **3066 (3.41), 8 without** | 3141 (3.49), 9 without |

Paired by seed the prototype needs 0.29 more attempts a map, standard error 0.12. **So "no more attempts than before" is not
met by the plan alone, and no way to meet it is known yet.** Of 1600 single attempts (4 a seed), 500 give a map today and 475
with the plan. The refusals that grew: `Prefix` (land, camps and reserved sites) 496 to 522, the Frost lake at the cave's
mouth 30 to 47; the others moved by less than their scatter. Letting landmarks stand 2 tiles nearer to the road
(`landmark_road_margin` 2 to 0, in `spawns/mod.rs:91` and `landmarks/signature/mod.rs:237`) did not help. Not tried: what
inside `Prefix` refuses, the halo of camps (`zones/camps/mod.rs:94`), more tries inside one attempt. P-MAP-LAKE-1 changes the
lake's rule. Decided by the
coordinator (2026-12-23): up to 12 percent more attempts are accepted, because maps are made ahead and saved. The limit stands
in `world_round_arena_rate.rs`.

**Quest boards.** Of 64 boards a map, today 30 of 60 maps refuse at least one (786 boards in all), with the plan 37 of 59
(991). That may be chance. Saved maps are chosen by whether they take their boards.

## 4. New paths

- `crates/rh-sim/src/mapgen/coliseum_round.txt` (in the stub; same drawing as the test's copy)

## 5. Exclusive write scope

- `crates/rh-sim/src/mapgen/coliseum.rs`, `coliseum_round.txt`, `pipeline/mod.rs` (the two walks), `spawns/mod.rs`
  (`prepare_and_pick`), `repair/mod.rs` (two starts), `style_warren/walk.rs`, `certify/mod.rs`, `certify/diagnostics.rs`
- For the attempts only, if needed: `crates/rh-sim/src/mapgen/attempt/`, `zones/camps/`, `landmarks/signature/`; numbers there
  that the legacy arena reads stay as they are (they are in the content hash)
- `crates/rh-sim/src/mapdata/model.rs`, `mapdata/validate.rs`; `quests/placement.rs`; `traders/runtime.rs`;
  `systems/heal_pickups.rs`; `systems/planning/deal.rs`
- `crates/rh-policy/src/bots/temporal_percept/strategy/{engine,types}.rs`, `brain/{compose14,source_input}.rs`
- `crates/rh-server/src/map_pool.rs`, `map_pool/touch.rs`; `map_pool/touch_tests.rs` and `touch_guard_tests.rs` (the seed
  only, see section 7); `crates/rh-server/examples/world_survey.rs` (one more layout name)

**Overlaps, merge one at a time:** P-MAP-NATURAL-3, P-MAP-LAVA-3, P-MAP-LAKE-1, P-MAP-QUEST-LAND-1 and P-MAP-ACCEPT-1 all
change `pipeline/mod.rs`. P-MAP-LAKE-1 also changes `spawns/mod.rs` and calls `spawns::prepare(tiles)`: on a round map it
must call `prepare_from`. P-MAP-ACCEPT-1 also changes `map_pool/touch.rs` and walks to `(CX, CY)` in
`mapgen/acceptance/walks.rs`: that walk needs the tile inside. Their tests build on `grand_layout()`, which stays the
octagon; after all have landed the live arena should be the one those sweeps measure (a follow-up, not this packet).

## 6. Contracts and references

C-TICK, C-RNG (no draw added, removed or moved), C-PARITY (the legacy arena stays byte for byte), `crates/rh-sim/AGENTS.md`,
`docs/OWNER_DECISIONS.md` searched for "coliseum", "arena" and "heal": nothing on the shape. Row 91 there (generator
definitions outside the content hash) is the precedent the grand arena used.

## 7. Behaviour to preserve

- `fixed_layout()` and `grand_layout()` byte for byte (digests in `coliseum_grand_tests.rs` and in the oracle).
- The heal itself, its reach of 20 and its return after 30 s; four pickups, no draw, the same entity ids.
- An older map whose centre is stone is still refused.

**Existing tests that pin the arena**

| Test | Asserts | |
|---|---|---|
| `rh-sim` `mapgen/coliseum_grand_tests.rs` | the octagon's shape, gates, lanes, pillars, spawns; 15 of 16 seeds certify; the legacy digest | stays: the octagon stays |
| `rh-sim` `systems/heal_pickups_tests.rs`, `rh-policy` `bots/heal_prop_bots_tests.rs` | pickups on the four middle tiles of the octagon | stays: old maps |
| `rh-sim` `mapdata/tests.rs:187`, `collision/detail_*_tests.rs` | a centre outside the arena or in stone is refused | stays |
| `rh-sim` `tests/hash_coverage.rs:1517`, `tests/content.rs:66` | exemptions for the centre and for `GRAND_DEFINITION` | stays |
| `rh-sim` `tests/world_*.rs`, `mapgen_lava_field.rs`, `rh-mapdress` `tests/natural_scenery.rs` | natural land round the octagon | stays; two in `world_natural_borders.rs` are red on the base |
| `rh-server` `tests/coliseum_grand.rs:81` `the_maker_serves_the_chosen_coliseum` | the maker's arena is `grand_layout()`, 36 wide | **amended**: `round_layout()`, 40 |
| `rh-server` `src/map_pool/tests.rs:526` | a map made anew for a board has the 36 wide arena | **amended**: 40 |
| `rh-server` `tests/world_natural.rs:83` | the natural maker's tiles equal the generator's on `grand_layout()` | **amended**: `round_layout()` |
| `rh-server` `map_pool/touch_tests.rs:31`, `touch_guard_tests.rs:13` (`SEED` 10, live natural map) | touch-ups of a map that takes all its boards | **15 tests go red** on the prototype: the new map of seed 10 refuses board 2. Not amended here, because the right seed depends on the finished generator. The implementer may change the seed and the file name `10.touch` to a seed whose map takes its boards, nothing else; for the owner's approval |
| `rh-server` `map_pool/atlas_tests.rs:442` | (ignored by default) saved maps equal the generator's | goes stale until the maps are made again |

## 8. Acceptance checks

- `scripts/gate.sh --quick --base tmp/world-merge-1223o --oracle packet/P-MAP-COLISEUM-2-on-1223o` passes, apart from the two tests
  of `world_natural_borders.rs` that are red on the base.
- `cargo test --release -p rh-sim --test world_round_arena_rate` passes.

## Oracle files (read-only for implementers)

- `docs/backlog/packets/P-MAP-COLISEUM-2.md`
- `crates/rh-sim/tests/world_round_arena.rs`: the drawing, gates, lanes, road, finished maps, widths, walks, pickups, the
  sealed pocket, the older arenas
- `crates/rh-sim/tests/fixtures/round_arena_plan.txt`: the approved drawing
- `crates/rh-sim/tests/world_round_arena_rate.rs`: attempts on 900 seeds, release only
- `crates/rh-sim/src/traders/round_arena_tests.rs`: where a trader starts
- `crates/rh-sim/src/systems/planning/round_arena_tests.rs`: the walks that starts are dealt by
- `crates/rh-policy/tests/round_arena_bots.rs`: bots round the obelisk (16 of 16 fights on the prototype)
- `crates/rh-policy/src/bots/temporal_percept/brain/round_arena_tests.rs`: where a bot's way to the arena ends
- `crates/rh-server/tests/round_arena.rs`: new maps, saved maps
- Amended (`oracle-amend:`, for the owner): `crates/rh-server/tests/coliseum_grand.rs`,
  `crates/rh-server/tests/world_natural.rs`, `crates/rh-server/src/map_pool/tests.rs`

## 9. Validation commands

- `cargo test -p rh-sim --test world_round_arena`, `cargo test -p rh-sim --lib round_arena`
- `cargo test --release -p rh-sim --test world_round_arena_rate` (1800 maps, side by side;
  about 10 to 25 minutes on four cores)
- `cargo test -p rh-policy --test round_arena_bots`, `cargo test -p rh-policy --lib round_arena`
- `cargo test -p rh-server --test round_arena --test coliseum_grand --test world_natural`,
  `cargo test -p rh-server --lib map_pool`

## 10. Risk and suggested model tier

implementer-opus, reviewer-opus: three crates, map validation, and several places that fail silently. A prototype
is on `proto/P-MAP-COLISEUM-2` (a reference, not a base). It passes every new and amended test but the one on attempts, and
turns the 15 touch-up tests of section 7 red; the whole suites were not run on it.

Proposed `DEVIATIONS.md` row, unsigned: "world | Legacy's arena is an octagon 18 tiles across with open floor in the middle
and no healing pickups; the grand arena was 36 across with four pickups on the four middle tiles. | Newly made grand maps
have a round arena 40 tiles across. An obelisk of 2 x 2 wall tiles stands in the middle and stops bodies, shots and sight.
The four pickups stand 4.5 tiles from the middle, one toward each gate, so one body no longer reaches two. Fights in the
arena change: the middle gives cover and the pickups lie 6.4 tiles or more apart. | Owner request 2026-12-23 |
`world_round_arena`, `round_arena_bots` | reversible (map) | proposed".

## 11. Known traps

- The table above: four of the places do not refuse, they go quiet.
- `keep[centre]` in the certifier forbids a pillar on the centre: with the obelisk that is every map.
- `spots` compares the rectangle with `GRAND_DEFINITION.half`: a round map without its own branch simply has no pickups.
- The legacy digest is taken of the layout as JSON: a new stored field in `FixedLayout` breaks it. `inside` is a method.
- `touch.rs:355` judges a map's landmarks by `grand_layout()`: take the layout the map holds.
- Pickup order is north, east, south, west; their ids follow it.

**Not pinned by a test:** that each of the bots' three walks uses the new field (only that the field is right); that
`home_component` and the Warren walk start inside (each has a second way that gives the same answer). The reviewer reads them.
HumanBot does not look for healing pickups (P-COLISEUM-HEALS-2), so "to a pickup" is pinned as a walk, not as a bot's wish.
