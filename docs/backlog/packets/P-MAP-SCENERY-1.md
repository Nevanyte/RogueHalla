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
  `crates/rh-mapdress/README.md`, one call-site line in `crates/rh-server/src/map_pool.rs` only if the signature must change.
- Not: `rules/zones.json`, `dress` and its pinned output, the wire format (kind, x, y, variant 0..3, flags 1 and 2 stay as they
  are), `rh-sim`, Unity.
- No new art: kinds that exist in `zones.json`.

## Behaviour
Every step is seeded from the map hash and a stage name by the crate's hash noise; integer or basic arithmetic only.
1. **Facts per tile**, from the finished map: distance to high rock, low rock, bog, ice, lava or ember, map rim, landmark box,
   camp, route corridor; which side of the nearest rock the tile lies on, measured against the region's wind.
2. **Wind** per region: DIR16 step `(front + K) mod 16`, `front` from the region's `ZoneAnchor` (4 when there is none),
   K = Fire 3, Sentenced 14, Plague 1, Frost 15, Holy 2. If `rh-sim` already offers `wind_dir16`, use it; otherwise a private
   copy with a comment naming the rule.
3. **Group centres**, not single rolls: a jittered grid (cell 9 to 12 tiles); a cell's best tile by suitability becomes a
   centre; about 30% of the cells stay empty on purpose.
4. **Groups** of 3 to 9 members within 2 to 4 tiles of the centre, uneven spacing, one leading kind and at most one accent kind.
   Members nearer the centre come first in the list (the client draws the first ones larger).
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
8. Landmark rings of `zones.json` stay as they are. The cap `MAX_PROPS` stays; total props per map between 60% and 110% of today's.

## Oracle (`tests/natural_scenery.rs`)
Measures over at least four generated natural maps (use the maps the crate's tests or `rh-server`'s natural fixtures already build;
do not commit large files). They must fail today on assertions:
- grouping: the coefficient of variation of nearest-neighbour distance among cluster, edge and filler props is above .6 in each region;
- calm ground: each region has at least one square of 12 x 12 floor tiles without a prop outside landmarks;
- lee: at least 80% of `frost.drift`, `frost.snowbank`, `frost.flurry`, `fire.ash` and `fire.ashheap` have rock within 5 tiles upwind (within 45 degrees);
- groves: at least 70% of tall kinds have two more of their own family within 4 tiles;
- wet edge: at least 90% of reeds, ferns, sedge within 2 tiles of bog or inside the stump's bands; no tree on bog or ice;
- singles at most 15%; counts within the stated range; keep-clear rules hold;
- `dress` output unchanged (existing pinned tests), `dress_natural` identical on two runs.
Ranges may be adjusted once from what a throwaway prototype reaches on eight seeds, after looking at pictures; say so in the hand-off.
