# Maps lane: hand-over

Newest first. Each branch stands on the one below it. Base of all: `integration/cloud-1224` @ 7d9c85dbd.

## Open questions to the coordinator

The cloud session cannot write to the local one, so they stand here. An answer in `docs/cloud/maps.md` is enough.

1. **Marker beside the church: which six of its 7 x 7 tiles are wall?** The client draws the marker only where the walls stand, and
   the plan of its model is not on GitHub. Needed: column and row of each, from the north-west tile of the place, x to the east,
   z to the south; one list, or one for a door south or north and one for a door west or east. Must the other 43 stay bare?
2. **Marker beside the ice hall:** does it need walls too, and is its place fixed? In force until answered: columns 30 to 34 and
   rows 20 to 24 of the hall's plan, turned with the hall, not mirrored, bare floor.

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
`world_natural_borders.rs`, `world_quest_land.rs`.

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
`rh-sim` suite with `trusted-status-probes`, was still running when the branch was pushed; its result stands in the next branch's
copy of this file. The same suite without that feature is among the 327 above.
