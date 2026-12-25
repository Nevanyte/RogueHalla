# P-MAP-ICEHALL-1: the ice hall on its new plan, and a bare place beside it for a marker

- **Serves:** not in the plan: owner's list for the maps lane of 2026-12-24 (`docs/cloud/maps.md`, item 2); announced in
  `P-MAP-LAKE-1.md`, section 12
- **Implementer tier:** implementer-opus (`rh-sim` map generator and quest places, `rh-mapdress`; every signature map changes)
- **Reviewer:** reviewer-opus
- **Integration base:** `cloud/maps-lake`
- **D-rules touched:** D1: no legacy counterpart (DEV-020); signature-off maps stay byte-identical · D2 n/a · D5/D6/D9 none

## 1. ID and outcome
Every map carries the ice hall on the plan of `docs/cloud/icehall-plan.txt`: 29 x 29 as before, the same chamber, mouth and camp, but
30 wall tiles of the edge are gone. The four corners and five notches (three tiles wide or two) are open snow. They are not mouths:
the chamber is still closed but for the three tiles `D`.

Beside the hall 5 x 5 tiles are bare floor on every map, for a marker that comes later. The lane's list gives no position. **Chosen
here:** columns 30 to 34 and rows 20 to 24 of the plan, one tile off the wall, on the left hand of who looks out of the mouth. The
place turns with the hall; the mirror does not move it, because the hand is drawn after the site is chosen. Another position is one
table row (`landmarks/signature/spec.rs`, `ice_hall_plot`) and one line of the test's own table.

| Front of the hall | x from the box's north-west tile | y |
|---|---|---|
| south | 30 to 34 | 20 to 24 |
| west | 4 to 8 | 30 to 34 |
| north | -6 to -2 | 4 to 8 |
| east | 20 to 24 | -6 to -2 |

## 2. Dependencies
- P-MAP-LAKE-1 (the branch below).
- **It may land only together with the client's new model of the hall.** The client places its model where all tiles of the box match
  the plan it knows. With only the generator changed it finds no hall. Its tests that read `cave.txt` turn with the drawing
  (`LandmarkInteriorTests.cs`, `StormInkFrostCaveTests.cs` and the edit-mode tests beside them); the client's newest state is not on
  GitHub, so nothing there is changed or claimed here.

## 3. Relevant legacy paths
None (DEV-020).

## 4. New paths
- `crates/rh-sim/src/mapgen/landmarks/signature/plot.rs`

## 5. Exclusive write scope
- `docs/landmarks/blueprints/cave.txt`, its byte-equal copy `crates/rh-sim/src/mapgen/landmarks/signature/cave.txt`, and the README there
- `crates/rh-sim/src/mapgen/landmarks/signature/{mod,definition,spec,site,plot,tests}.rs`, `landmarks/stage/mod.rs`, `attempt/mod.rs`:
  the bare place, reserved with the site
- `crates/rh-sim/src/mapgen/geography/{mod,banks,borders,pools}.rs`, `pipeline/mod.rs`: the mouth is the drawing's own; the lake, the
  banks, the borders and the crates keep off the place; when the rock banks run (section 11)
- `crates/rh-sim/src/quests/board/placement.rs`, `crates/rh-mapdress/src/mask.rs`: no quest and no scenery there
- the goldens of section 8, by their print commands only
- not `style_rime/`, `spawns/`, `repair/`, `certify/`, `crates/rh-server/maps/`, any Unity file

## 6. Contracts and references
ADR 0028 G1-G10, DEV-020, DEV-046. No wire, protocol or content-hash change, no new feature kind. **Proposed record (coordinator):**
`DEVIATIONS.md` DEV-020: the hall's open edge and the marker's place.

## 7. Behaviour to preserve
- **Draws.** None is added, removed or moved. The place only takes candidates out of the Frost site's list and closes ground to the
  camps, so signature maps differ from the reservation on. Signature-off maps are byte-identical (`pinned_off`, the `OFF_GOLDEN`
  arrays, the second number of `maps_without_natural_mode_do_not_change`).
- The lake rule and the watchtowers of P-MAP-LAKE-1, at that packet's thresholds.
- The place is not a feature and owns no tile. A reader finds it from the finished map: the `Cave` feature's box, and the way its walls
  fit. The sim's map (`LayerData`) has no anchors, so the function does without them.

## 8. Acceptance checks
Maps: seeds 1-24 as the server's natural pool makes them (round arena), seeds 1-8 without natural geography.

| Test | Threshold | Before |
|---|---|---|
| `the_blueprint_file_is_the_new_plan` | the file is the plan, the generator's copy is the file | no |
| `every_map_carries_the_plan_in_one_of_its_turns` | exact, every map; at least six of the eight ways occur | no |
| `the_notches_are_open_ground` | each notch is nobody's, and is reached without going through the hall | plan missing |
| `the_mouth_is_the_only_way_in` | with its three tiles shut, no floor leads out of the chamber | plan missing |
| `banks_lean_on_the_wall_beside_the_notches` | rock beside a notch on half of the maps (0 if notches counted as mouths) | plan missing |
| `the_markers_place_is_bare_floor` | no wall, water, feature, camp, chest, spawn point, crate, loot or prop | bare on 108 of 200 maps |
| `the_markers_place_is_joined_to_the_main_floor` | for a walker two tiles wide, inside Frost | |
| `no_quest_stands_in_the_markers_place` | 12 dealt boards on each natural map | |
| `a_map_without_the_markers_place_is_refused` | the end-of-try check sees one tile of rock in it | passes it |
| `no_map_is_lost_and_few_attempts_are_spent` | seeds 1-128: none lost, at most 12% over the 288 attempts of the lake packet | 0; 288 |
| `rh-mapdress` `no_scenery_stands_in_the_markers_place` | 16 natural maps | |

### Existing tests that change (`oracle-amend:`)
- `mapgen_land_frost.rs`, on maps with landmarks but without natural geography:
  - `known_gap_the_mouth_lake_reaches_behind_the_mouths_front`: the same rates, asked over seeds 1-512 instead of 1-128. A count of 5 to 9
    in 128 is chance: over 512 seeds the lake's middle lies behind the mouth on 21 maps before this packet and on 15 after it.
  - `breaking_a_target_refuses_no_map`: the posts are only set where the lake ends beyond the ground they leave bare round the mouth. A
    lake that lies wholly behind the mouth has its dry way inside that ground, so the fault breaks nothing there.
- `world_natural_borders.rs` `long_walls_are_banked_unevenly`: at least 15 tiles of rock against the halls' outer walls on the sweep, not 50.
  The new wall is open on 30 of its tiles, and what stands between two notches is 4 to 13 tiles long: a bank across a notch would shut
  it, so the longer pieces fall away (a mean of 3.5 tiles a map over 200 maps, 8.4 before). Deeper banks and banks that end at the
  notches were tried and laid no more. The outer wall of the map keeps its limits.

### Goldens, with their command (never by hand)
- `crates/rh-sim/tests/support/signature_pins.rs`, `pinned_on_maps` and `pinned_landmarks`:
  `cargo test --locked -p rh-sim --test mapgen_signature_blueprint -- --ignored --nocapture print_signature_pins`
- `crates/rh-sim/tests/mapgen_guarantees.rs`, `pinned_labels`:
  `cargo test --locked -p rh-sim --features trusted-status-probes --test mapgen_guarantees print_pinned_labels -- --ignored --nocapture`
- `crates/rh-mapdress/tests/`: `anchor.rs`, `sentenced_rings.rs`, `marsh.rs`:
  `cargo test --locked -p rh-mapdress --test anchor --test sentenced_rings --test marsh -- --ignored --nocapture print_goldens`
- `crates/rh-sim/tests/world_natural_borders.rs` `maps_without_natural_mode_do_not_change`: the failure prints the pair. Renew the
  **first** number only; the second (signature off) must not change.

### Saved maps
`crates/rh-server/maps/natural/` holds maps with the old hall. They keep serving as they are. Making them again is the coordinator's
step.

## Oracle files (read-only for implementers)
- `crates/rh-sim/tests/mapgen_ice_hall.rs`, `crates/rh-sim/tests/support/ice_hall.rs`
- `crates/rh-mapdress/tests/marker_place.rs`
- `docs/backlog/packets/P-MAP-ICEHALL-1.md`

## 9. Validation commands
- `cargo test --locked -p rh-sim --test mapgen_ice_hall --test world_natural_lake`
- `cargo test --locked -p rh-mapdress --test marker_place`
- `cargo test --locked -p rh-sim --test 'mapgen_*' --test 'world_*'`, `cargo test --locked -p rh-mapdress`

## 10. Risk and suggested model tier
Opus: every signature map changes and the end-of-try check gets a new reason to refuse.

## 11. Known traps
- `geography::banks` took every floor gap in the edge of the hall's box for its mouth, and the ponds' shores asked it too.
- Rock is heaped on the ground just outside the hall although it is a landmark's: it would grow into the place.
- The lake's bed is laid on a bare copy of the stage, before the masks are read: it must be told of the place.
- A place that is only checked at the end of the try costs whole tries. Kept free from the reservation on it costs none.
- `tests/content.rs`: numbers go into a table function, not into new consts.
- **Maps with landmarks but without natural geography** (a server without `--natural-geography`, and many tests) have nothing that takes
  floor from a region. The 30 opened tiles alone doubled the tries that end over uneven floors (92 to 210 on seeds 1-512). Such a map now
  gets the rock banks of natural maps (`bank_walls`, no draw) when it would be refused for its floors, and only then.
