# P-MAP-SCENERY-1: scenery that grows where it would

Serves: ORDER_OF_OPERATIONS client look / natural maps (owner direction 2026-12-22: "have rock formations, tree bunches and
other assets occur somewhat naturally but still sticking on the art theme"; theme: Fog Hill of the Five Elements x Zelda
Breath of the Wild).
Tier: `implementer-sonnet` (single crate, cosmetic, no sim state). Review: `reviewer`.
Reading: `crates/rh-mapdress/README.md`; the land research `.agent-runs/land-20261222/LAND_ARCHETYPES.md`, section 8 and
checks 7 and 13 (its numbers are starting points; pictures decide).

## Goal
On natural maps (`dress_natural`) scenery stands in groups with a cause and leaves calm ground between them. Today every
tile rolls on its own, so props lie as an even sprinkle.

## Scope
- Write: `crates/rh-mapdress/src/**`, a new rule file `crates/rh-mapdress/rules/natural.json`, `crates/rh-mapdress/tests/**`,
  `crates/rh-mapdress/README.md`, one call-site line in `crates/rh-server/src/map_pool.rs` only if the signature must change,
  `crates/rh-server/examples/world_survey.rs` (it asserts `dress` and `dress_natural` give the same prop count) and
  `crates/rh-server/tests/world_natural.rs` (WORLD-03's even border scatter, which this packet replaces).
- Not: `rules/zones.json`, `dress` and its pinned output, the wire format (kind, x, y, variant 0..3, flags 1 and 2 stay as they
  are), `rh-sim`, Unity.
- No new art: kinds that exist in `zones.json`.

## Behaviour
Every step is seeded from the map hash and a stage name by the crate's hash noise; integer or basic arithmetic only.
1. **Facts per tile**, from the finished map: distance to high rock, low rock, bog, ice, lava or ember, map rim, landmark box,
   camp, route corridor; which side of the nearest rock the tile lies on, measured against the region's wind.
2. **Wind** per region: DIR16 step `(front + K) mod 16`, `front` from the region's `ZoneAnchor` (4 when there is none),
   K = Fire 3, Sentenced 14, Plague 1, Frost 15, Holy 2. `DIR16[step]` is the direction the wind blows TOWARD (`recipe_support::DIR16`). If `rh-sim` already offers `wind_dir16`, use it; otherwise a private
   copy with a comment naming the rule.
3. **Group centres**, not single rolls: a jittered grid (cell 9 to 12 tiles); a cell's best tile by suitability becomes a
   centre; about 30% of the cells stay empty on purpose.
4. **Groups** of 3 to 9 members within 2 to 4 tiles of the centre, uneven spacing, one leading kind and at most one accent kind.
   Members nearer the centre come first in the list. The wire sorts props by place, so the client
   reads the groups again from closeness (P-WORLD-GROVES-1).
5. **Causes** (kind: where):
   - Fire: `fire.rocks`, `fire.boulder` at rock feet, most on the side away from the volcano; `fire.stump` is not a server kind;
     `fire.spire`, `fire.basalt` only beside high rock; `fire.vent`, `fire.crystal`, `fire.crust` near lava or ember;
     `fire.ash`, `fire.ashheap` in a tail downwind of rock.
   - Sentenced: `sent.tomb`, `sent.cross`, `sent.slab`, `sent.grave` in short rows inside the church's near and mid bands, all rows
     one way; `sent.deadtree`, `sent.stump` and `sent.deadgrass` along low walls (old field lines); `sent.lantern`, `sent.lamp` along the
     line from landmark gate to arena at uneven gaps of 6 to 10 tiles.
   - Plague: `plague.tree` groves on dry ground 3 to 9 tiles from bog, never in it; `plague.fern`, `plague.reed`, `plague.sedge`,
     `plague.mushroom` within 2 tiles of bog or of the stump's roots; `plague.bush` between; `plague.column`, `plague.rubble` one ruin cluster.
   - Frost: `frost.pine`, `frost.pine2` groves on the lee side of high rock and along the rim, never on ice; `frost.drift`,
     `frost.snowbank`, `frost.flurry` downwind of rock only; `frost.rock`, `frost.rock2`, `frost.crag` near rock or as rare single
     erratics; `frost.shards`, `frost.shelf` at ice edges.
   - Holy: `holy.palm`, `holy.shrub`, `holy.flowers`, `holy.grass`, `holy.hedge`, `holy.turf` in one or two green pockets (the region's most
     sheltered ground, or healing light), almost none outside; `holy.rock` at rock feet; `holy.pillar` and `holy.paver` in line with the temple.
6. **Singles**: at most 15% of placed props stand alone.
7. **Keep clear** as `dress` does today, and: tall kinds at least 3 tiles from camp discs and route corridors; nothing on the
   first floor tile beside lava, bog or ice except low flat kinds.
8. Ground variants stay as `dress` lays them. The **core and near** band ring props of the landmarks stay exactly as they
   are. The **mid and far** band ring props are not laid on natural maps: they are individual rolls over the whole region
   (the sprinkle this packet removes, and they would put drifts, ash and sedge with no cause). The groups may reuse their
   kinds. The cap `MAX_PROPS` stays; total props per map between 60% and 110% of today's.

## Oracle (`tests/natural_scenery.rs`)
Eight natural maps (seeds 1..=8: grand layout, natural geography, signature, no decor). "Scenery" is a rule-placed prop in
the mid or far band of its region (`signature::band`, over 6 tiles from the anchor's footprint). Per region, on every map:

| Test | Bound | Today | Prototype |
|---|---|---|---|
| `scenery_stands_in_groups`: Clark-Evans ratio (mean nearest-neighbour distance over that of a random scatter of the same density); at least 30 scenery props | <= .65 | .83 to 1.04 | .33 to .48 |
| `every_region_has_calm_ground`: share of scenery floor with no prop within 4 tiles | >= .22 | .05 to .19 | .27 to .54 |
| `few_props_stand_alone`: no other prop within 3 tiles (lanterns and lamps exempt: they stand in a spaced line) | <= .15 | .10 to .34 | .00 to .01 |
| `tall_things_stand_in_groves`: two more of the family within 4 tiles; tall scenery on >= 6 maps per region | >= .70 | .00 to .79 | .67 to 1.00 |
| `snow_lies_in_the_lee_of_rock`: rock within 5 tiles upwind (45 degrees); >= 3 such props on >= 6 maps | >= .80 | .30 to .60 | 1.00 |
| `ash_lies_in_the_lee_of_rock`: same | >= .80 | .42 to .55 | 1.00 |
| `wet_plants_stay_at_the_water`: reed, fern, sedge scenery within 2 tiles of bog; >= 3 on >= 6 maps | >= .90 | .00 to .06 | 1.00 |
| `the_count_stays_near_todays`: against `dress` on the same map | .60 to 1.10 | 1.00 | .82 to .89 |
| `tall_things_keep_off_camps_and_routes`: 3 tiles from camp discs and `tall_corridor` tiles | none inside | 323 inside | none |
| `only_flat_things_lie_at_a_harmful_edge`: scenery on plain floor touching lava, ember, bog or ice is from the flat list in the test | none | 18 region-maps | none |

`no_tree_stands_on_bog_or_ice` also fails today (7 region-maps: the mid ring's `frost.spire` on ice).
Guards (pass today): `keep_clear_and_the_wire_shape_hold`,
`landmark_rings_and_ground_stay_as_they_are`, `dressing_a_natural_map_is_deterministic`. The pinned `dress` tests
(`marsh.rs`, `properties.rs`, `sentenced_rings.rs`, `landmark_rules.rs`, `anchor.rs`) stay as they are.

Two measures of the first brief were replaced after the prototype:
- "coefficient of variation of nearest-neighbour distance above .6" points the wrong way: today's sprinkle scores .44 to
  .73 and grouped scenery .25 to .41 (members of a group all have close neighbours, so distances vary less). Replaced by
  the Clark-Evans ratio.
- "one empty 12 x 12 square per region" does not separate (today has one in most regions) and some Fire regions have room
  for only one such square even with no props. Replaced by the calm-ground share.

Not pinned (judge on pictures): grave rows and their direction, field lines along walls, the lantern line's gaps, the Holy
green pockets, the leading-kind and member-order rules, where the Plague groves stand relative to bog.

## Prototype
Eight seeds, throwaway, not in git; run through the test file it passes every test except determinism (the check swapped
`dress_natural`'s output for the prototype's, which that test then compares). 12-tile jittered cells, 30% empty, groups of 3 to 8, core and near rings kept, mid and
far ring props dropped. Core and near ring props are about 60% of today's total, so the groups have 300 to 550 props a map.
Pictures (terrain colours, a dot per prop): `before.png` and `after.png` in the coordinator session's scratchpad `scene/`.

## Oracle files
- `crates/rh-mapdress/tests/natural_scenery.rs`
- `docs/backlog/packets/P-MAP-SCENERY-1.md`

## Routing
Serves: as above. Tier: `implementer-sonnet`. Reviewer: `reviewer`. D-rules: D1 n/a (cosmetic, no legacy behaviour:
legacy has no natural maps), D2 n/a, nothing touching D5, D6 or D9. Write scope: as under Scope. Base:
`agent/claude/WORLD-1`.
