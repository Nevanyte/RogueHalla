# Maps lane: hand-over

Newest first. Each branch stands on the one below it. Base of all: `integration/cloud-1224` @ 7d9c85dbd.

## Open questions to the coordinator

The cloud session cannot write to the local one, so they stand here. An answer in `docs/cloud/maps.md` is enough.

1. **Marker beside the church: which six of its 7 x 7 tiles are wall?** The client draws the marker only where the walls stand, and
   the plan of its model is not on GitHub. Needed: column and row of each, from the north-west tile of the place, x to the east,
   z to the south; one list, or one for a door south or north and one for a door west or east. Must the other 43 stay bare?
2. **Marker beside the ice hall:** does it need walls too, and is its place fixed? In force until answered: columns 30 to 34 and
   rows 20 to 24 of the hall's plan, turned with the hall, not mirrored, bare floor.

## Open work, stopped on 2026-12-25 (branch `cloud/maps-open`)

Stopped on the coordinator's word. The branch compiles with all its tests (`cargo check --all-targets` for `rh-sim`, `rh-mapdress`,
`rh-server`). **Nothing on this branch above `cloud/maps-lake` is ready to land**: no packet has its full checks,
none was reviewed. The packets lie on top of each other, in the order below, each as brief, tests and generator commits.

| Packet | State |
|---|---|
| P-MAP-ICEHALL-1 | built and measured; two older test files still to be settled |
| P-MAP-LAVA-3 | built; its tests passed in debug; release, clippy and scenery test not run |
| P-MAP-FAITH-2 | built; eight older test files red; pinned values not renewed; six wall tiles unknown |
| P-MAP-ACCEPT-1 | the prototype moved onto these maps; its tests were never run |

The first three may land **only together with the client's new models** (not on GitHub). The saved maps in
`crates/rh-server/maps/natural/` hold the old buildings and were not made again.

### P-MAP-ICEHALL-1

Seeds 1 to 640, release (`lakeprobe`); the lake packet's figures for comparison:

| | Lake packet | Ice hall |
|---|---|---|
| maps kept | 640 | 640 |
| attempts a map (worst) | 2.21 (9) | 2.24 (13) |
| whole lake rule | 92.0% | 92.3% |
| two watchtowers | 99.7% | 99.8% |
| every quest accepted | 98.0% | 97.7% |
| nobody starts in Frost | 0 | 4 maps (314, 315, 515, 539) |
| a start walks more than 1080 permille round rock | 1.2% | 1.4% |

Its ten tests pass in release. Maps 1 to 6: ![Maps 1 to 6 with the ice hall](icehall-after.png)

- **Maps with landmarks but without natural geography** (a server without `--natural-geography`, and many tests) got worse, because the
  30 opened tiles give Frost more floor. Seeds 1 to 512, round arena: 507 maps in 1896 attempts before, 500 in 2240 with the hall. With the
  rock banks of natural maps on maps that would be refused for it: 508 in 1735. This repair stands in the P-MAP-FAITH-2 commit
  (`geography::uneven`, `pipeline/mod.rs`). **It belongs in the ice hall's commit**, and the pinned values have to be renewed there after it.
- **Two older test files were red** without that repair, and were not run again with it. The proposed changes are in the last commit, with
  the reasons in section 8 of the brief. **They change limits, so please judge them:**
  - `mapgen_land_frost.rs`: lakes behind the mouth are counted over 512 seeds at the same rate (9 of 128 against a ceiling of 8; over 512
    seeds 15 with the hall, 21 before it). The posts are left out where the lake lies wholly behind the mouth. Seed 110 took attempt 13
    of 12 allowed; nothing is changed for that.
  - `world_natural_borders.rs`: rock against the hall's outer wall, at least 15 tiles instead of 50 (37 now). This is a real loss, 3.5
    tiles a map against 8.4: the wall between two notches is too short for most banks.
- Of the older map tests only eight files were run: the two above, and six green ones (`world_natural_{rates,lake,formations}`,
  `mapgen_signature_hall`, `mapgen_land_fire`, `rh-policy`'s library tests). Clippy was not run.

### P-MAP-LAVA-3

Seeds 1 to 200, with the ice hall: 200 maps, 411 attempts (worst 9), whole lake rule 94.5%, towers 100%, every quest 99.5% (seed 70 refuses
one), three maps with a walk over 1080 permille (worst 1091). `mapgen_volcano_mine`, `mapgen_signature_volcano`, `mapgen_lava_field` and
`mapgen_signature_fire` passed in debug. Pinned values renewed by their commands. Not run: `rh-mapdress` `mine_yard`, release, clippy, the
rest of the suite, the client's tests.

### P-MAP-FAITH-2

Seeds 1 to 200, with both others: 200 maps, 450 attempts (worst 9), whole lake rule 94.0%, towers 100%, every quest 99.0% (seeds 70 and 99
refuse one). Eight of its nine tests pass; the ninth took 297 attempts on seeds 1 to 128 against a limit of 280, now 322 (12% over the lake
packet's 288). That new limit was not run.

Red in older files (debug run on this packet):
- `mapgen_land_plague` (11), `mapgen_land_fire` (1), `mapgen_signature_hall` (1): **seeds 85, 98 and 121 find no map** without
  natural geography (all three in the fire and hall tests).
- `mapgen_signature_hall`: 123 attempts of 121 allowed; and a pier without its middle is no longer refused as `feature-whole`, because the
  temple's box is now the whole drawing. **The second one is a check that got weaker** and needs a repair in the certifier, not in the test.
- `mapgen_signature_core`: asks for wall where the benches are low. `mapgen_landmark_frame`: scans the edge for the mouth and counts the
  hall's notches; this one probably belongs to the ice hall.
- `mapgen_land_sentenced`: fences 0.719 of before, at least 0.75 (the fences round the graves are gone).
- `mapgen_signature_reserve`: Fire's camps 17.0 tiles apart on average. `mapgen_land_frost`: as above, and 149 lakes of 340 to 460 tiles on
  512 seeds, at least 160.

Not renewed: `signature_pins.rs`, `pinned_labels`, the goldens of `rh-mapdress`, the first number in `world_natural_borders.rs`. The place
beside the church is bare floor; the six wall tiles are question 1 above.

### P-MAP-ACCEPT-1

The task's commits and the prototype stand on the maps of the three packets. One measure of the borders is left (`acceptance::border_runs`);
the table of `map_atlas` has the new column `rock_way`. Open: run its tests; renew the guard's digest by its print command; a new seed
instead of 1027 and new pass rates in the brief; one shared count of hazard tiles. The old saved maps will be named `signature-intact`.

### A trap for the next one

Separate checkouts must not share one `CARGO_TARGET_DIR`: cargo takes them for the same package and may hand back the other tree's build.
It happened here with comparisons on maps without natural geography; every figure above was taken again or comes from a build whose files had just changed.

## P-MAP-LAKE-1

```
PACKET:          P-MAP-LAKE-1 — not in the plan: owner request 2026-12-23 (named in the brief)
BRANCH:          cloud/maps-lake
GATE:            quick: every step green but `readability`, red on the base too; its last step was still running at the push
                 (see Checks) [skipped: Unity, C# (no .NET here), Postgres suites]
CHANGED:         crates/rh-sim/src/mapgen: style_rime/{bed.rs, bed/walks.rs, bed/water.rs, mod, mouth_lake, shape}.rs,
                 pipeline/mod.rs, spawns/mod.rs, geography/{mod,pools}.rs, landmarks/recipes/{mod, direct_family/rime}.rs;
                 crates/rh-sim/examples/lakeprobe.rs; crates/rh-sim/tests/content.rs (one row)
                 oracle-amend: tests of the served arena (step 0); every quest's place, the watchtowers too
D-RULES:         D1: no legacy counterpart; maps without the natural option byte-identical (digest test green) · D2 n/a ·
                 D5/D6/D9 none
DEVIATIONS:      none
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: how the maps look and play in the client; walks of real players round the lake
RISKS:           one try of the generator costs a fifth more time; a map costs less, because fewer tries are needed
```

**Step 0.** The five test files that made the octagon now make the round arena that is served, and walk from its gathering
place (its middle tile is stone). On the untouched base they pass. Every rule in them was switched off once by a fault in the
generator, and each time its test turned red. Left on the octagon, because no packet names them: `world_natural_formations.rs`,
`world_natural_borders.rs`, `world_quest_land.rs`. The step also holds the repair of
`map_pool::touch_guard_tests::a_chest_spawn_or_camp_may_not_move_onto_a_bush` (`rh-server`), red on the base: it now looks through more
seeds until the bush rule itself has refused a chest and a camp. The rule is alive.

**The brief's table anew**, seeds 1 to 640 on the round arena (`cargo run --release -p rh-sim --example lakeprobe -- 1 640`):

| | Before | Now |
|---|---|---|
| maps kept | 640 | 640 |
| attempts a map (worst) | 2.91 (16) | 2.21 (9) |
| mouth lake as ruled | 1.1% | 92.0% |
| dry way / second lake | 70.2% / 65.8% | 100% / 99.5% |
| **whole rule** | **0.3%** | **92.0%** |
| two watchtowers one can walk to | 73.1% | 99.7% |
| **rule and towers** | **0%** | **91.7%** |
| mouth lake, median tiles | 190 | 394 |
| share outside its ellipse / longest straight shore, median | 0.084 / 9 | 0.078 / 12 |
| lakes that ring dry ground | 29.8% | 0.8% |
| ice share of the Frost floor, median | 0.081 | 0.151 |
| spawns / of them in Frost | 25.2 / 4.5 | 25.6 / 3.4 |
| maps where nobody starts in Frost | 0 | 0 (the prototype: 7 of 199) |
| weapon crates a map | 24.8 | 25.0 |
| a start walks more than 1080 permille round rock | 0.6% | 1.2% |
| **every quest accepted, the watchtowers too** | **71.4%** | **98.0%** |
| time of one thread for a map, its reading included | 2.50 s | 2.32 s |

The 13 maps of 640 that refuse a quest now: no barrow on 8, no detached shrine on 3, no watchtower on 2.

The oracle's own seeds 1 to 256: none lost, 547 attempts (before: 716; the limit of 748 can stay), mouth lake 236, way 256,
second lake 255, rule 236, two towers 256, rule and towers 236.

`map_atlas candidates 1 128`: every one of the 64 boards fits on 124 maps (before: 92). Spread of the walks, median / 90% / worst:
camps 466 / 576 / 705 (before 483 / 584 / 726), chests 857 / 1172 / 1600 (before 805 / 1179 / 1647), centre 992 / 1120 / 1216
(before 992 / 1088 / 1184). So the walks to the centre are about as even as before.

![Maps 1 to 6 before](lake-before.png)
![Maps 1 to 6 now](lake-after.png)

**What differs from the prototype.** The walks from every tile to the arena are computed once, not once per outline. The lake is
tried in two sizes and at three distances from the camps, and it may land beside a camp that stands before the mouth. The second
tower is tried again where the first one took its ground. Frost starts are seated on Frost's own ground without a new draw, and
no lake is kept that leaves the region without one. The dry way is given its ground back where a rock was heaped on it. A last
try that let walks cross any water is left out when an even pool was found, because it cut lakes in two.

**The maps that still miss the rule** (8 in 100): on seeds 1 to 128 the lake lies more than four tiles off the line before the
mouth on five maps and does not come within the gap on three. The size always holds. Camps stand in the way, and camps stay
where the plain map has them. No map is refused for it.

**Checks.** `cargo fmt --check`; clippy with all features and targets on `rh-sim`, `rh-mapdress`, `rh-server`, `rh-policy`,
`rh-parity`, `rh-headless`; the packet's tests in debug and release; all 327 test programs of these six crates in debug (the
Postgres tests report themselves as skipped without a database). `scripts/gate.sh --quick --keep-going --oracle
cloud-task/P-MAP-LAKE-1`: paths, oracle files, format, clippy and tests of `rh-mapdress` and `rh-server`, clippy and content registry
of `rh-sim` green. `readability` is red, on the base too: `art/` has no README and no row in the root README. The last step, the
`rh-sim` suite with `trusted-status-probes`, was still running when the branch was pushed. **It did not pass: it broke off on a full disk
and was not run again.** The same suite without that feature is among the 327 above.
