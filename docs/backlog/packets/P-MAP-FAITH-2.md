# P-MAP-FAITH-2: temple and church on their new plans, and a bare place east of the church for a marker

- **Serves:** not in the plan: owner's list for the maps lane of 2026-12-24 (`docs/cloud/maps.md`, item 4); both designs are approved
- **Implementer tier:** implementer-opus (`rh-sim` map generator and quest places, `rh-mapdress`; every signature map changes)
- **Reviewer:** reviewer-opus
- **Integration base:** `cloud/maps-lava`
- **D-rules touched:** D1: no legacy counterpart (DEV-020); signature-off maps stay byte-identical · D2 n/a · D5/D6/D9 none

## 1. ID and outcome
- **Temple** (`docs/cloud/temple-plan.txt`, 37 x 37): 20 of the 32 piers go, 12 stay where they stand. Shrine, light, doors and camps are
  unchanged. 180 wall tiles become floor.
- **Church** (`docs/cloud/church-plan.txt`, 29 x 29): the fences round the graves go (32 tiles), two blocks of 3 x 3 low bench tiles come.
  Walkers go round them, shots pass over them.
- **A bare place of 7 x 7 tiles east of the church**, for a marker that comes later. It does not turn with the church. From the middle of
  the church's box, x east, z south: door south or north x 20.5 to 27.5, z 0.5 to 7.5; door west or east x 16.5 to 23.5, z 4.5 to 11.5.
  In tiles from the box's north-west one:

| Door looks | x | y |
|---|---|---|
| south or north | 35 to 41 | 15 to 21 |
| west or east | 31 to 37 | 19 to 25 |

**Open:** the coordinator adds that six tiles of this place must be **wall**, as in the plan of the marker's model, or the client does not
draw the marker. Which six is not on GitHub. Until it is known the whole place is bare floor, as `docs/cloud/maps.md` asks. Section 12
says what the walls will need.

## 2. Dependencies
- P-MAP-LAVA-3 (the branch below), whose `signature/plot.rs` holds the bare places.
- **It may land only together with the client's new models of temple and church.** The client's tests that read the two drawings turn with
  them (`HallLandmarkDrawingTests.cs`, `ChurchLandmarkDrawingTests.cs`, `LandmarkInteriorTests.cs` and the edit-mode tests beside
  them). The client's newest state is not on GitHub, so nothing there is changed or claimed here.

## 3. Relevant legacy paths
None (DEV-020).

## 4. New paths
None.

## 5. Exclusive write scope
- `docs/landmarks/blueprints/{hall,church}.txt`, their byte-equal copies in `crates/rh-sim/src/mapgen/landmarks/signature/`, the README there
- `crates/rh-sim/src/mapgen/landmarks/signature/{mod,plot,site,spec,tests,volcano}.rs`
- `crates/rh-sim/src/mapgen/certify/rules.rs`: the row of `Church` only (its benches are low)
- `crates/rh-sim/src/mapgen/geography/ruins.rs`: the pier count of its test only
- `crates/rh-sim/src/mapgen/geography/{mod,banks}.rs`, `crates/rh-sim/src/mapgen/pipeline/mod.rs`: when the rock banks run (section 11)
- the goldens of section 8, by their print commands only
- not `style_gallows/`, `style_sanctum/`, `spawns/`, `repair/`, `crates/rh-server/maps/`, any Unity file

## 6. Contracts and references
ADR 0028 G1-G10, DEV-020. No wire, protocol or content-hash change, no new feature kind. **Proposed record (coordinator):**
`DEVIATIONS.md` DEV-020: the twelve piers, the benches, the marker's place.

## 7. Behaviour to preserve
- **Draws.** None is added, removed or moved. Signature-off maps are byte-identical (`pinned_off`, the `OFF_GOLDEN` arrays, the second number
  of `maps_without_natural_mode_do_not_change`).
- **The temple's box stays 37 x 37.** Its outer columns are empty now, so the bounds of its walls are narrower. The quests
  (`pilgrims`), the certifier (`feature-whole`) and the spawn rule read the feature's box: it is recorded as the whole drawing.
- The church's box is still the building; benches lie inside it and belong to it, with the fence's terrain, so shots pass.
- The bare places of the ice hall and the volcano; the lake rule at P-MAP-LAKE-1's thresholds.

## 8. Acceptance checks
Maps: seeds 1-24 as the server's natural pool makes them (round arena), seeds 1-8 without natural geography.

| Test | Threshold |
|---|---|
| `the_blueprint_files_are_the_new_plans` | the files are the plans, the generator's copies are the files |
| `the_temple_has_twelve_piers_and_keeps_its_box` | box 37 x 37, radius 18, 12 piers, 135 wall tiles |
| `the_church_is_the_plan_with_its_benches` | exact in all four fronts; 18 low tiles of the church, no fence but the yard's |
| `a_walker_goes_round_the_benches` | two tiles wide, from the arena to both doors, the camp and round the benches |
| `the_markers_place_is_bare_floor` | no wall, water, feature, camp, chest, spawn point, crate, loot or prop |
| `the_markers_place_is_joined_to_the_main_floor` | for a walker two tiles wide, inside the church's region |
| `no_quest_stands_in_the_markers_place` | 12 dealt boards on each natural map |
| `a_map_without_the_markers_place_is_refused` | the end-of-try check sees one tile of rock in it |
| `no_map_is_lost_and_few_attempts_are_spent` | seeds 1-128: none lost, at most 322 attempts (12% over the maps from before the new buildings) |
| `rh-mapdress` `no_scenery_stands_in_the_markers_place` | 16 natural maps |

### Existing tests that change (`oracle-amend:`)
- `mapgen_signature_hall.rs`: the glyph counts (135 `#`, 1214 `.`) and 12 piers instead of 32 in `art_faults` and the feature's params.
- `mapgen_signature_church.rs`: the bench glyph; no fence but the yard's ring.
- `geography/ruins.rs` `the_temple_keeps_every_column`: 12 piers.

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
`crates/rh-server/maps/natural/` holds maps with the old buildings. They keep serving as they are. Making them again is the
coordinator's step.

## Oracle files (read-only for implementers)
- `crates/rh-sim/tests/mapgen_temple_church.rs`, `crates/rh-sim/tests/support/temple_church.rs`
- `crates/rh-mapdress/tests/church_place.rs`
- `docs/backlog/packets/P-MAP-FAITH-2.md`

## 9. Validation commands
- `cargo test --locked -p rh-sim --test mapgen_temple_church --test mapgen_signature_hall --test mapgen_signature_church`
- `cargo test --locked -p rh-mapdress --test church_place`
- `cargo test --locked -p rh-sim --test 'mapgen_*' --test 'world_*'`, `cargo test --locked -p rh-mapdress`

## 10. Risk and suggested model tier
Opus: every signature map changes and the end-of-try check gets one more reason to refuse.

## 11. Known traps
- A feature's box was the bounds of its tiles. The new temple's would be 25 x 37, and `pilgrims` would no longer find the temple.
- `+` belongs to the graveyard. A bench drawn as `+` inside the building would stretch the graveyard's box over the church.
- The certifier's row of `Church` allowed no low tile. `fence-run` (9) and `fence-detour` (10 steps) also read bench tiles, because they
  carry the fence's terrain; a block of 3 x 3 holds both.
- The place lies up to 41 tiles east of the box's west edge, so sites near the region's eastern border fall away.
- `tests/content.rs`: numbers go into a table function, not into new consts.
- **Maps with landmarks but without natural geography** (a server without `--natural-geography`, and many tests) have nothing that takes floor from a region. With
  180 more floor tiles the Holy region has up to 1.18 times the floor of the Frost one, 1.15 is the limit, and 13 of seeds 1-16
  gave a map instead of all. Such a map gets the rock banks of natural maps (`bank_walls`, no draw) when it would be refused for its floors, and
  only then.
- Records measure a feature's box by its tiles again, after the landmark wrote it: the temple's box is set once more in
  `SignatureContext::finish`.

## 12. Follow-up: the marker's six walls
A wall tile must belong to a feature (`unowned` in the certifier), and `Plot` only knows bare ground. When the six tiles are known they become
part of the church's drawing step: written as `Church` or `Graveyard` walls at fixed places of the plot for each door, left out of the bare
tiles, and checked by `intact` with the rest. The church's box must not grow by them (`Piece` can record a box of its own).
