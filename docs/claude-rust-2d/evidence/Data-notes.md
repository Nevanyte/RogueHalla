# Saved map evidence • 16 December 2026

## Fixture identity

Under `crates/rh-sim/src/mapgen/fixtures/` at the integration revision, the input SHA-256 digests are

| File | SHA-256 |
|---|---|
| map-certify.json | `600267af8d96cb0078181818d445c93e9848e2f4cfdbbba6f1480ea8dcf13716` |
| map-styled-pipeline.json | `1ac5736d074fee6557ecf645bcd084e73f8eff0ee4b1d68738e4a3a09c45d398` |

The 200 strict cases match the 200 styled pins by backbone case and seed. Decoration supplies the ordered props. Across seeds 0 to 199 the stored maps have the 18 × 18 center and an attempt of zero. This sample cannot estimate retry rates. One tile spans 32 server units. X increases east and Y south. Tile coordinates are zero-based. Cell index is 160 × row + column on these maps.

## Map measurements

**Map-sample.csv** has one row per map. Counts are cells unless stated otherwise.

- `floor`, `wall` and `low` sum to 25,600. `interior_solid_edge` counts a nonfloor cell next to cardinal floor, excluding the perimeter. `region_` restricts this to the five faction regions. The wall, low and fence columns split those cases. Fence is terrain 2.
- `region_wall_corner` requires a perpendicular pair of open cardinal neighbors. `region_corner_terrain0` also requires ordinary terrain. `bevel_prefilter` requires an open diagonal between a qualifying pair on ordinary wall. `bevel_warren` restricts the prefilter to the Warren.
- `one_corner_barrow` requires a Warren barrow owner and exactly one such open corner. `fence_h` and `fence_v` require clear flanks and two collinear fence neighbors. `same_owner_fence` also requires the same Gallows fence-row owner. `initial_choice_pool` adds these last two owner-based filters. Counts precede every exclusion for gameplay, privacy and clearances.
- `single_axis_slot` is a floor cell with two opposite solid neighbors along at least one axis. `floor_empty3x3` counts centers with an all-floor 3 × 3 patch fully inside the map. `cells_in_region_edge_halo` counts distinct cells at most one king move from a faction solid edge, including the edge. `features` and `props` count source entries.

**Map-zones.csv** has one row per seed and region. Fire, Sentenced, Plague, Frost and Holy correspond to Scorch, Gallows, Warren, Rime and Sanctum. A wall component is eight-connected within one region. Edge and slot meanings follow the map table. Membership uses regionGrid. The generation code also has ownership and certification criteria which must be run separately.

**Map-gain.csv** gives hypothetical box-center clearance in square world units. Horizontal and vertical runs count maximal consecutive selected interiors with square ends. Rails use [12,20]. Barrow cuts have leg 12. The total applies every initial candidate together. Open gates, no dynamic walls. `of_base_pct` is the gain over original eligible center area. `of_board_pct` divides by the full 5,120² board. The CSV stores percentage points. The overall gain of 0.78% uses the ratio of sums. A horizontal run of n cells adds 24 × (32n − 20) square units. A vertical run adds 24 × (32n − 12). Each isolated eligible bevel adds 72. These totals were also checked from the union of expanded solid areas. Reachability is a separate condition.

**Spawn-sight.csv** contains the 18 unordered spawn-pool pairs closer than 320 units. Each original blocker gives column.row, owner and a closed segment interval from A to B. Identical endpoints of an interval mean tangency. A flag of 1 means the segment became clear after the hypothetical cuts. All 37 original blocking cells are landmark-owned. Barrow-only cuts cannot exercise a positive sight change here. Run the additional seed 0 barrow ray on page 14. Results come from rational geometry, prior to engine traversal.
