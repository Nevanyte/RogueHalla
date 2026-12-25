# P-MAP-QUEST-LAND-1: every natural map holds the places its quests visit

- **Serves:** not in the plan: owner direction 2026-12-22 and 2026-12-23 (50 saved maps, "perfected", built right rather
  than picked out of thousands; docs/OWNER_DECISIONS.md, row "Matches use 50 saved maps"), relayed by the coordinator.
- **Implementer tier:** implementer-opus
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/maps-1223b` @ 49115186e (combined world 1223i with P-MAP-NATURAL-3, original volcano). Gate commands
  take `--base tmp/maps-1223b`. The coordinator may name a later base: rebase, then measure again.
- **D-rules touched:** D1 natural mode has no legacy counterpart, default maps keep parity · D2 generated-map sweep ·
  D5/D6/D9 none

## 1. ID and outcome

A natural map is thrown away when a quest finds no place on it. After this packet, in natural mode only:

1. Holy has one pilgrims' shrine besides the temple's own. It stands beside the way from the arena to the temple's front,
   its door to the way, on open sand.
2. Plague has a village of three to five old barrows round a small green. The largest is bored through and opens on the
   green.

Every quest then finds its place on at least 95 of 100 maps, the Watchtowers not counted (P-MAP-LAKE-1 does those).

## 2. Dependencies

P-MAP-NATURAL-2 and -3 (in the base). P-MAP-LAKE-1 edits the same call in `pipeline/mod.rs` (`self.landmarks.apply`), for the
Frost zone: whoever merges second keeps both arms.

## 3. Relevant paths, and why the places were missing

No quest rule changes: `crates/rh-sim/src/quests/board/placement.rs` (`features`, `pilgrims`, `objectives`) and
`map_admission.rs` are read only.

- **Shrine: looked for in the wrong place.** The recipe (`landmarks/recipes/direct_family/sanctum.rs`, `Recipe::apply`; legacy
  `packages/shared/src/zoneStyle/`) guesses where the legacy styler would build its round hall and tries 256 spots on a
  ring round that guess. A natural map builds no such hall: the 41-tile site of the temple is reserved first, and it covers
  most of the ring. The room is there:
  with the same clearances, a search over the whole region finds a place on all 639 maps of the trial. A fifth of the maps got
  none before, and more than two fifths got two.
- **Barrows: laid for another map, then lifted.** The styler (`style_warren/shape.rs`, `site_all`) puts one barrow on each
  road between two camps and drops those that lengthen a spawn's walk (`prune_route`), so some maps get fewer than two solid
  ones. P-MAP-NATURAL-3 then lifts loose rock and keeps three of them (`geography/ruins.rs`, `quest_mounds`), which cannot keep
  what was never laid. They also stand along a road, in a row.

## 4. New paths

- `crates/rh-sim/src/mapgen/geography/mounds.rs` (stub in place)

## 5. Exclusive write scope

- `crates/rh-sim/src/mapgen/geography/{mod,mounds,formations,ruins}.rs`
- `crates/rh-sim/src/mapgen/landmarks/recipes/mod.rs`, `.../direct_family/sanctum.rs`
- `crates/rh-sim/src/mapgen/pipeline/mod.rs`: the hooks are in place; change them only if a signature must change
- `crates/rh-sim/tests/content.rs`: rows for new `const` items only

## 6. Contracts and references

C-MAP, C-RNG, C-PARITY. Owner decisions kept: the original volcano with room at its foot for the mine (nothing of this
packet within 4 tiles of its box), Holy's temple, the great stump.

**Where they run, and why.** The shrine is a landmark, so it is sited in the landmark stage, before spawns, camps' loot and
rock: they all keep clear of it. The temple's reserved site is known by then. The village is rock, so it is laid with the
formations, before them: a ridge finds a place round a village, a mound finds none between ridges.

## 7. Behaviour to preserve

- Natural mode off: every map byte-identical, content hash unchanged.
- `Parts { places: false, ..Parts::all() }`: the map as it was before this packet.
- No draw added, removed or reordered up to the landmarks. After them the spawns are picked on ground that has the shrine on
  it, so the later draws of a natural attempt differ from before. No fixture pins a natural map.
- Every certify gate, and all tests of P-MAP-NATURAL-2 and -3.

## 8. Acceptance checks

`crates/rh-sim/tests/world_quest_land.rs`, on finished maps, asking the quest rules themselves.

"Before" is this base, "trial" the prototype; seeds 1 to 32 unless said otherwise.

| Check | Before | Trial | Floor | Why this floor |
|---|---|---|---|---|
| `natural_maps_hold_every_place_a_quest_visits` | 21 of 32 | 32 of 32 | 93% of at least 30 maps | Two may fail: the goal is 95 of 100. |
| `ninety_five_of_a_hundred_natural_maps_hold_every_place` (release only), seeds 1 to 100 | 74 | 99 of 99 | 95, of at least 98 maps | The owner's goal. |
| `the_shrine_stands_by_the_way_to_the_temple`: shrines besides the temple's | 0 to 2 | 1 | exactly 1 | One stop on the way reads as a pilgrims' shrine. |
| the same: within 24 tiles of the line from the arena to the temple's front | 10 of 41 | 23 of 32 | 55% | On some maps camps hold all the ground before the temple. Half-way between is 48%. |
| the same: two tiles of plain floor before the door | not measured | all | all | On open sand. |
| `the_barrows_are_a_village_and_one_is_a_tunnel`: barrows, tunnels | 2 to 4, one | 3 to 5, one | 3 to 5, one, open at both ends | Three serve the quest. |
| the same: every barrow within 9 tiles of another | 13 of 32 | 31 of 32 | 80% | A village, with room for a crowded swamp. |
| the same: breadth over length of the group at least 0.35 | 11 of 32 | 32 of 32 | 80% | Not in a row. |
| `nothing_is_put_at_the_volcanos_foot`: gap to the volcano's box | 12 | 16 | 4 | Guard. The mine comes there. |
| `the_places_draw_nothing_and_move_no_landmark` | | holds | equal | Guard: draws up to the landmarks, anchors, camps. |

Measured on seeds 1 to 640 with the prototype:

| | Before | Trial |
|---|---|---|
| Maps, attempts used | 640, 1934 | 639 (seed 46 has none in 16 attempts), 1827 |
| Maps that accept every quest, Watchtowers not counted | 438 (68%) | 635 (99%) |
| Refused: Pilgrims' Path | 132 | 0 |
| Refused: Barrow Run | 86 | 3 (seeds 383, 488, 513: no room for three mounds) |
| Refused: The Warden | 0 | 1 (seed 135: no fence with both sides free; not this packet's) |
| Refused: Watchtowers (P-MAP-LAKE-1's) | 150 | 149 |
| Time a map, both ways in turn on a busy Mac | 4.98 s | 4.70 s |
| Least floor of a map | 82.5% | 82.5% |
| Maps with a spawn's walk over 1080 permille | 12 | 12 |

Every map was asked twenty boards that deal each ordered pair of each region's quests, and 64 private boards through
`map_admission`. No other quest was refused.

- `scripts/gate.sh --quick --base tmp/maps-1223b --oracle packet/P-MAP-QUEST-LAND-1` passes.
- Render seeds 1 to 8 and put the pictures in the hand-off: the picture decides, the numbers only hold it.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/world_quest_land.rs`
- `docs/backlog/packets/P-MAP-QUEST-LAND-1.md`

### Existing tests that pin what this changes

None is changed here. **Five are red on the base already, before this packet does anything:**

- `world_natural_borders.rs` `maps_without_natural_mode_do_not_change`: the digest of the signed maps is out of date (left
  9136451023446724223 on the base, on the stub and on the trial, so this packet does not move it).
- `world_natural_borders.rs` `the_land_certifies_and_walks_as_before`: 17 attempts for seeds 1 to 8, at most 14.
- `world_natural_formations.rs` `the_formations_certify_and_leave_room`: 24 attempts, at most 14. The trial needs 11, then fails
  on seed 6: a walk of 1092 permille, at most 1080. That walk goes round Fire's crater and infill, not round a barrow. Over
  640 seeds 12 maps are above 1080 both before and after.
- `crates/rh-mapdress/tests/natural_scenery.rs` `every_region_has_calm_ground` (stub: seeds 4 and 8, Frost; trial: five
  regions, among them Holy on seeds 5 and 6) and `scenery_stands_in_groups` (stub: seed 4, Holy; trial: seed 5, Frost).

**One is green on the base and red on the trial:**

- `world_natural_formations.rs` `fences_jog_and_old_huts_are_broken`: wants at least 40 fences on seeds 1 to 8 and finds 36; the
  share of straight ones holds. Another attempt wins on some seeds, so the sweep has other maps. Over 640 seeds a map has
  5.3 fences before and after, and 26 of 80 such sweeps have fewer than 40 before, 28 of 79 after.

The coordinator settles these six before an implementer starts; nothing is loosened here.

Others that read natural maps or these places, and stay:

- `world_geography.rs`: `Parts::land()` against itself; green on the trial.
- `mapgen_lava_field.rs` and `crates/rh-server/tests/world_natural.rs`: natural maps; green on the trial.
- `content.rs` `every_const_in_the_source_tree_is_registered_or_explained`: wants a row for each new `const` (two in the
  trial).
- `mapgen_land_plague.rs` (barrows), `mapgen_signature_hall.rs`, `style_warren/tests.rs`,
  `style_sanctum/tests.rs`, `direct_family/tests.rs`: natural mode off.
- `quests/board/placement.rs` and `map_admission.rs` unit tests: natural mode off.
- `crates/rh-server/src/map_pool/{natural,atlas,touch,touch_guard}_tests.rs`: natural maps against themselves. Not run on
  the trial.

## 9. Validation commands

- `cargo test --locked -p rh-sim --test world_quest_land --test world_natural_formations --test world_natural_borders --test world_geography --test content`
- `cargo test --release --locked -p rh-sim --test world_quest_land` (adds the hundred maps)
- `cargo test --locked -p rh-server --test world_natural`

## 10. Risk and suggested model tier

Opus: a landmark before the spawns changes every later step of a natural attempt. No DEVIATIONS row of its own: natural mode's
rows cover it. The saved maps must be made again after this lands.

## 11. Known traps

- The prototype is on `proto/P-MAP-QUEST-LAND-1b` (never merge it).
- Certification wants a zone's landmarks before its other features (`certify/features.rs`, "feature-order"): the shrine cannot
  be added after the temple.
- A mound's rock and its tunnel's floor carry the mound's feature id; rock without an owner becomes infill or fails
  certification.
- Each half of the bored mound needs six tiles or more, and floor all round it, or the tunnel is a dead end.
- Mounds stand in a row as soon as only distances are checked, because the free ground is often a strip along a border: check
  the breadth of the whole village.
- Leave the ridge its floor: with the original volcano Fire has the least floor, and the 1.15 floor-share gate holds every
  other region to it.
- A shrine wall across the border of two camps' ground can be refused by the landmark runtime, and it has only a few checks
  to spend: rank such spots lower.

## Notes from previous attempts
