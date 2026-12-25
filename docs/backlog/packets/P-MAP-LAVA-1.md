# P-MAP-LAVA-1: the volcano's lava flows like lava, not along three rulers

- **Serves:** not in the plan: owner request 2026-12-22, verbatim: "Please also rework the volcano in fire region on the
  lava spawns more naturally and feels like it actually carves the ground and not just 3 directional flows."
- **Implementer tier:** implementer-opus (`rh-sim` map generator, changes generated maps)
- **Reviewer:** reviewer-opus
- **Integration base:** `agent/claude/WORLD-1`
- **D-rules touched:** D1: no legacy counterpart (DEV-020); signature-off maps stay byte-identical · D2 n/a · D5/D6/D9 none

## 1. ID and outcome
Below the drawn cone, the Fire volcano's lava becomes one lava field that reads as carved ground: one main flow that is
clearly the longest and widest, up to two shorter ones, winding along the hollows of a height field, swelling and
pinching, parting round rock that is left standing, closing again or running into each other, ending in lobed ponds that
differ in number from map to map. Where a flow has cooled a crust of ember crosses it, so it never cuts a route. The
scorch round it is patchy, with older, cold lobes and one old flow in ember only.

This packet is the flows only. The cone, its crater and its breaches are `P-MAP-LAVA-2`, stacked on this one: until it
lands the flows still leave through the drawing's three outlets. The tests here name no number of outlets.

Rules of thumb from `.agent-runs/land-20261222/LAND_ARCHETYPES.md` section 2.2 that were adopted: one dominant channel,
islands (kipuka), unequal lobed ends, only the newest lobe hot, old flows as ember, crusted crossings, unequal branches
with no mirrored pair, lava at most 8% of the region. Not adopted: low-rock levees beside a channel. A levee tile would be
a LOW tile that is not lava, which neither `LavaStream` nor `LavaPool` may own (`certify/rules.rs` `SIGNATURE_KINDS`,
`volcano::owned`), and every reader of those kinds takes a LOW tile for lava. It would need a new feature kind on the
wire; it can be a later packet.

## 2. Dependencies
None. Runs beside P-MAP-NATURAL-2 (`mapgen/geography/`), which this packet does not touch.

## 3. Relevant legacy paths
None for the volcano. The legacy Fire zone's lava is a river of 107 to 158 tiles (DEVIATIONS DEV-038).

## 4. New paths
- `crates/rh-sim/src/mapgen/landmarks/signature/flow.rs`: the lava field (free to be named or split otherwise)

## 5. Exclusive write scope
- `crates/rh-sim/src/mapgen/landmarks/signature/{volcano,flow,definition,mod}.rs`; `tests.rs` there for the cases named
  below, after the owner or coordinator has cleared them
- `crates/rh-sim/tests/support/signature_pins.rs` and the golden constants listed in section 8, by their print commands only
- not `mapgen/geography/`, `style_scorch/`, `spawns/`, `repair/`, `certify/`, any drawing, any Unity file

## 6. Contracts and references
- C-TICK does not apply; determinism does: integer or `crate::math` arithmetic, ordered iteration, no clock.
- ADR 0028 G1-G10, DEV-020, DEV-038. Owner decisions that touch the subject (`docs/OWNER_DECISIONS.md`): 2026-11-12 L4
  "volcano with exactly three streams" (still true here, given up by P-MAP-LAVA-2); 2026-11-14 volcano row: "streams
  7-10 / 10-14 / 7-10, the fan", **superseded by the request above**; 2026-11-13 "volcano streams should fan outward".
- **Proposed DEVIATIONS edit (coordinator, owner signs):** DEV-038 (2) "Exactly three streams of 7 to 10, 10 to 14 and 7
  to 10 path tiles, each ending in a pool" becomes: "one flow per outlet, one of them the main one; their course, width,
  islands, ponds and crusts come from a height field keyed on the seed".

## 7. Behaviour to preserve
- **Draws.** The volcano's stream keeps its four draws in their order: the mirror (`stamp`), then one length per outlet
  run in grid order from `outlet_len`, before anything can refuse (`volcano::streams`). No draw is added, removed or moved;
  the prototype uses the three lengths as how far the main flow reaches. All other variation comes from
  `hash_seed(key, ..)` with `key = hash_seed(seed, attempt, zone slot, 0x6c61_7661)`. The attempt's main stream is
  untouched, but maps still differ in more than lava: camps, spawn points and stylers read the layers the lava is in.
- Signature-off maps are byte-identical.
- Feature kinds and order: `Volcano`, then for each outlet its `LavaStream` followed by that flow's `LavaPool`s (none, one or
  several). Streams and pools own LOW lava and ember floor and nothing else, so these readers need no change:
  `style_scorch/{craters,guarantees}.rs`, `signature/{mod,spec,definition}.rs`, `repair/`, `certify/`, Unity
  `StormBoundCurrent*.cs`, `RegionProps`, `ReliefGlowSites`.
- Rock islands are not written by this step: a floor pocket shut in by lava is turned to rock by `repair::safety_nets`
  and owned by `Infill`. The step must count such pockets as solid when it checks that it does not split the zone's floor,
  and flood pockets of under 6 tiles (the certifier's smallest wall piece).
- Every flow and pond has at least 6 lava tiles (certifier `feature-size`).
- Lava keeps off camp halos, off everything solid but the cone, and off the zone's edge.

## 8. Acceptance checks
`scripts/gate.sh --oracle packet/P-MAP-LAVA-1` with `--base agent/claude/WORLD-1`. The oracle runs on seeds 1-32 made as
the server's natural pool makes them. "Today" and "prototype" are measured with the same test binary (`print_the_measures`).

| Test | Threshold | Today | Prototype |
|---|---|---|---|
| `three_rulers_do_not_cover_the_lava` | share of the lava under the best three straight strips: median at most 0.70, and at most 0.74 on 28 maps | median 0.84, never under 0.75 | median 0.58, over 0.74 on 1 map |
| `the_field_has_no_mirror_line` | share of the lava with a mirror image: median at most 0.50, at most 0.65 on 30 maps | median 0.86, 0.71 to 0.96 | median 0.30, 0.15 to 0.65 |
| `one_flow_is_the_main_one` | longest flow at least 1.25 times the next, every map | 1.00 to 1.26 (at least 1.25 on 2 maps) | 1.34 or more |
| `the_banks_do_not_run_parallel` | parallel banks for at most 7 tiles, every map | 10 to 14 | 2 to 5 |
| `the_flows_swell_and_pinch` | at least 0.07 of the lava where the flow is 4 or more wide, every map | 0.02 to 0.05 | 0.14 to 0.62 |
| `lava_leaves_islands_standing` | an island on 10 maps | 0 maps | 22 maps |
| `the_ponds_differ_in_number_and_are_no_discs` | the commonest number of ponds on at most 26 maps; the middle pond shares at most 0.92 with a disc | 3 ponds on all 32; 1.00 | 2, 3 or 4 on 13, 12 and 7 maps; 0.81 |
| `a_cooled_crust_crosses_the_flow` | lava beyond a walkable crust on 12 maps | 0 maps | 18 maps |
| `the_scorch_is_uneven` | median share of the first ring scorched at most 0.90; of the second at least 0.12 on every map | 1.00; 0.00 | 0.76; 0.20 to 0.67 |
| `spawn_points_keep_six_tiles_off_the_lava` | 6.0 tiles, every map | from 4.0 | from 6.0 |

Guards (hold today, must still hold): lava fed by an outlet over crusts of at most 5 tiles; 200 to 310 lava tiles with the
cone's, at most 8% of the zone, 4 tiles off camps; a way round of at most 55 steps; strict certification without a failure;
at most 75 refused attempts on the 32 seeds, 14 on one.

**New number to approve: `lava_budget` (200, 270) becomes (200, 310).** Measured on seeds 1-40 of the server's maps: today 220 to 246 tiles,
prototype 219 to 310 (its own cap). Today's cap of 270 leaves the flows no room for width: the cone alone holds 136.

**Spawn points.** Today spawn points stand as near as 4.0 tiles to lava. The oracle asks for 6 (the land research's play
rule). The prototype marks `near1` 5 tiles round every lava tile of the volcano instead of 2; on 40 seeds this cost no map.

### Existing tests this packet contradicts (owner or coordinator clears them before an implementer starts)
Measured: a full run of the `rh-sim` library tests and every `map*` test file with the prototype. These fail because they
state the old shape; each needs an `oracle-amend:` commit or removal.
- `crates/rh-sim/tests/mapgen_signature_volcano.rs`
  - `exactly_three_streams_one_per_outlet_each_ending_in_its_pool`: three streams, three pools, two tiles wide, no ford, no two
    bodies touching.
  - `the_middle_stream_is_10_to_14_and_the_longest_the_sides_7_to_10`: the lengths of 2026-11-14.
  - `the_streams_fan_toward_the_coliseum_each_on_its_own_side`: pools ascend left, middle, right in front of the cone.
  - `the_fire_frame_lands_the_drawing_and_writes_the_streams_in_outlet_order`: one pool per stream, in order.
  - `the_fire_lava_lies_in_the_provisional_window`: `lava_budget` is (200, 270) and every map's lava lies in it.
- `crates/rh-sim/tests/mapgen_signature_fire_bands.rs`: `streams_are_two_tiles_wide_on_the_maps`,
  `streams_are_two_tiles_wide_at_the_landmarks_phase`.
- `crates/rh-sim/tests/mapgen_land_fire.rs`: `the_volcano_keeps_its_three_streams_and_pools`: features are the cone, then
  stream and pool three times.
- `crates/rh-sim/src/mapgen/landmarks/signature/volcano.rs`, unit test `landmarks_phase_streams_keep_the_volcano_guarantees`: the
  same order.
- **Not about the shape, and not to be amended:** `crates/rh-sim/tests/mapgen_land_frost.rs`
  `every_seed_keeps_a_map_with_a_lake_at_the_mouth_and_no_stray_ice` failed on one of 128 seeds (seed 122: a second Frost lake
  of 39 tiles). The new maps meet a rare fault of the Frost lake rule by chance. The implementer's maps will differ: if a seed
  still fails, report it to the coordinator (a Frost packet), do not loosen the test.

These stayed green with the prototype and stay so: `mapgen_signature_fire.rs` (all, with the lava river, reachability and
crater band tests), the crater share, crater count and attempt bounds of `mapgen_land_fire.rs`, the anchor, drawing and
attempt tests of `mapgen_signature_volcano.rs`, `mapgen_signature_{reserve,scale,site_rules,table}.rs`.

Not run with the prototype: `rh-server`, `rh-policy` and `rh-parity` tests (a search found no map-hash constant in them).


### Goldens that change, with their command (never by hand)
- `crates/rh-sim/tests/support/signature_pins.rs`, `pinned_on_maps` and `pinned_landmarks` (read by
  `option_on_maps_match_current_blueprint_pins` and `the_landmarks_phase_matches_current_blueprint_pins`):
  `cargo test --locked -p rh-sim --test mapgen_signature_blueprint -- --ignored --nocapture print_signature_pins`.
  `pinned_off` must not change.
- `crates/rh-sim/tests/mapgen_guarantees.rs`, `pinned_labels` (`the_refusal_labels_of_seeds_1_to_32_are_todays_relabelled`):
  `cargo test --locked -p rh-sim --features trusted-status-probes --test mapgen_guarantees print_pinned_labels -- --ignored --nocapture`
- `crates/rh-mapdress/tests/` (measured; each with the command its own comment gives):
  - `anchor.rs` `NO_ANCHOR_GOLDEN`, `sentenced_rings.rs` `NO_ORIGIN_GOLDEN`, `marsh.rs` `SIG_GOLDEN`:
    `cargo test --locked -p rh-mapdress --test anchor --test sentenced_rings --test marsh -- --ignored --nocapture print_goldens`.
    The `OFF_GOLDEN` arrays there must not change.
- None under `parity/**` or `protocol/fixtures/**`: no file there names the volcano or a signature map (searched, not run).


## Oracle files (read-only for implementers)
- `crates/rh-sim/tests/mapgen_lava_field.rs`

## 9. Validation commands
- `cargo test --locked -p rh-sim --test mapgen_lava_field`; the measures:
  `cargo test --locked -p rh-sim --test mapgen_lava_field -- --ignored --nocapture print_the_measures`
- `cargo test --locked -p rh-sim --test 'mapgen_*' --lib mapgen::`
- `scripts/gate.sh --quick --oracle packet/P-MAP-LAVA-1`

## 10. Risk and suggested model tier
Opus: every signature map changes, and lava that splits the floor or shuts a camp in costs attempts. The prototype shows
it can be done: `.agent-runs/map-lava-20261222/prototype.patch` (main checkout, not committed; throwaway code, 32 tries per
attempt, a reference and not a base) with the pictures in `before-after.png` beside it.

Certification with the prototype (strict, styled, zone): 0 failures on every seed, a map on every seed.

| Seeds 1-64 | refused attempts, total and worst | craters of 640 | lava tiles |
|---|---|---|---|
| server's maps, today | 115, 9 | 599 | 220 to 246 |
| server's maps, prototype | 112, 10 | 606 | 219 to 310 |
| classic layout, today | 118, 10 | 622 | 223 to 244 |
| classic layout, prototype | 92, 7 | 622 | 223 to 310 |

The eight-seed pool (seeds 1-8) certifies on attempts 1, 0, 0, 2, 0, 0, 1, 1 (today 1, 0, 0, 1, 0, 0, 0, 0).

## 11. Known traps
- `intact` and `doors_intact` read the outlets as LOW lava owned by the volcano: do not open or cool an outlet tile.
- A crust near an outlet leaves a breach with no flow. The crust stays 5 steps from both ends.
- A diagonal step of a one-tile channel is a ford that no one planned: close it.
- `tests/content.rs` `every_const_in_the_source_tree_is_registered_or_explained`: a new `const` with a number in `src/` fails it
  (the prototype's `CAMP`, `D4`, `D8` do). Tunables go into `Definition`, as today.
- `y as usize * W` with a negative `y` overflows; use `at`.
- The Fire crater rule needs lava clear of a camp's crater: 4 tiles off the halo kept the crater count at today's level.
- Lava in front of the site's fan (18 tiles from the cone) is not held free by the Prefix: camps may stand there.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
