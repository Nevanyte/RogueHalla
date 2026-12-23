# Land archetypes: how real land forms, as rules for the map generator

Tags: a link means a source says it. **(est)** means no source found, my estimate. **(judgement)** means a game design choice.
Lengths are in tiles (1 tile = one body width). The map is 160x160; each region is about 70x70 usable.

## 0. The one idea

Natural land looks natural because a few causes act on everything at once: one slope, one rock grain, one wind.
Things made by the same cause point the same way, change size steadily with distance from the source, and leave
large quiet areas between them. Even spacing, equal sizes and random angles are what reads as artificial.

Shared fields, built once per map, before any region (judgement):

1. `height`: broad value noise (wavelength 40 to 60 tiles) plus each region's landmark high or low. Integer.
2. `grain`: one direction per region (rock strike). Neighbouring regions differ by 20 to 70 degrees.
3. `wind`: one direction per region (only desert, snow and scenery use it). Simplest: one map wind, bent 0 to 30 degrees per region.
4. `drain`: fill pits in `height` (priority flood), then give each tile a downhill neighbour and count how many tiles drain through it.
5. `edgeDist`, `rockDist`, `hazardDist`: flood-fill distances.

All integer maths, fixed iteration order, ties broken by tile index, its own RNG stream per stage.

## 1. Rock and drainage

### 1.1 What real rock does

| Fact | Source |
|---|---|
| Cracks (joints) come in sets with a shared direction and spacing. They set block size and shape. | [sediment size study](https://par.nsf.gov/servlets/purl/10342454) |
| Scarps shed blocks into talus. Big blocks roll furthest, to the foot; small ones stay high. | [Scree](https://en.wikipedia.org/wiki/Scree) |
| Talus rests at about 30 to 35 degrees, often with a concave profile. So an apron is narrow: about 1.5 times the cliff height in plan (est from the angle). | [Scree](https://en.wikipedia.org/wiki/Scree) |
| Rockfall block sizes follow a power law: many small, very few large. | [rockfall study](https://nhess.copernicus.org/articles/21/1159/2021/nhess-21-1159-2021.html) |
| Columnar basalt: polygon columns, mostly six sides (3 to 7), centimetres to 3 m across. | [NPS](https://www.nps.gov/subjects/volcanoes/columnar-jointing.htm), [Wikipedia](https://en.wikipedia.org/wiki/Columnar_jointing) |

From above, bedrock shows as a few long, uneven ridges along the strike, steep on one side and gentle on the other,
broken by cross joints into segments that stay in line. Segments step sideways, like stitches.

Never happens: equal pieces evenly spaced; every piece tilted the same odd angle to its own ridge line; loose boulders
far from any source (except glacier erratics); a talus apron on the gentle side.

```
natural (strike east-west)             what we have now
    ___####__#########___               / .  /  . /
   ....:::..::::::::::....  talus         /  .  /  .
                                        .  /  .   /
         ___######___
          .::::::::.
```

### 1.2 Drainage

Water runs to the low point and stays where it cannot get out. Streams join into a tree; they do not split, except
on fans and braided beds. A pool must be in a hollow, on a flat, behind a dam (moraine, lava, bank) or at the foot of a slope.
(General hydrology, no single source.)

### 1.3 Recipe: rock (judgement)

1. Pick 2 or 3 **formations** per region, not 20 fragments. Place them on `height` crests or along region borders.
2. Each formation is a spine: a polyline along `grain` (spread within 15 degrees), 14 to 30 tiles long, one gentle bend.
3. Width 2 to 5 tiles, widest a third of the way along, tapering to 1 at both ends. Length to width 5:1 to 10:1 (est).
4. Cut 1 or 2 gaps with cross joints at 70 to 90 degrees to the spine. Gap 4 to 6 wide (play rule). Offset the next segment 1 to 3 tiles sideways.
5. Core tiles are high rock. One side (chosen once per region, so all face the same way) is a sheer edge; the other gets a
   1 to 2 tile strip of low rock (the gentle back).
6. Talus below the sheer side only: low-rock boulders in a band 1 to 4 tiles out. Density falls with distance, size grows with distance.
7. Sizes: of 20 loose stones, about 14 are one tile (scenery or low rock), 4 are two tiles, 2 are 2x2 (est, power-law shape).
8. 70% or more of loose rock within 5 tiles of a formation (judgement).
9. Leave at least one quiet area 16 tiles across with no rock at all.

## 2. Lava

### 2.1 What real lava does

| Fact | Source |
|---|---|
| Vents and breaches feed flows; flows follow valleys and low ground. | [NPS](https://home.nps.gov/subjects/volcanoes/basaltic-lava-flows.htm) |
| Fluid channels build levees (raised banks) from their own chilled edges. | [NPS](https://home.nps.gov/subjects/volcanoes/basaltic-lava-flows.htm) |
| One Mauna Loa channel was 20 to 50 m wide in a flow reaching 25 km: hundreds of times longer than wide. | [USGS image](https://www.usgs.gov/media/images/aa-channel-1) |
| A channel flow goes: stable channel, transitional channel, spread-out flow, then toe. | [search of USGS PP 1801 and field studies](https://pubs.usgs.gov/pp/1801/downloads/pp1801_Chap9_Cashman.pdf) |
| Smooth (pahoehoe) fronts advance as small lobes breaking out of a cooled crust. Rubbly (aa) flows are thicker, faster, found further out. | [NPS](https://www.nps.gov/articles/000/lava-flow-forms.htm) |
| A stalled front does not stop the flow: new breakouts start upslope. | [USGS](https://www.usgs.gov/observatories/hvo/news/volcano-watch-why-do-lava-flows-stop-advancing) |
| Flows stop when supply ends or the lava cools too much. | [USGS](https://www.usgs.gov/observatories/hvo/news/volcano-watch-why-do-lava-flows-stop-advancing) |
| Lava wrapping round a rise leaves an island of old ground (kipuka). | [NPS](https://home.nps.gov/havo/learn/nature/kipuka.htm) |

Cheap published models: [DOWNFLOW](https://victor.ldeo.columbia.edu/sites/victor.ldeo.columbia.edu/files/content/Lava%20flow%20modeling%20for%20VICTOR%20course.pdf)
runs steepest-descent paths many times over randomly nudged terrain and counts visits. Cellular automata
([SCIARA, MAGFLOW](https://www.scitepress.org/Papers/2011/35759/35759.pdf)) move lava between cells with a
rheology and cooling; SCIARA treats lava as needing a minimum push to move (Bingham). The first idea is the one to copy.

From above: one main stream leaves the low point of the crater rim, meanders only a little, splits round rises and
rejoins, and ends in a wider, lumpy, lobed field. Flows from different eruptions overlap at different ages (bright,
crusted, cold). Never happens: several equal arms at equal angles; a flow running uphill or across the slope; a channel
widening to a round dot at its tip; constant width; a pool away from vent, hollow or dam.

```
      (##)          crater, open on the downhill side
        \\
         \\__       one channel, levees
          \  \_
          \ () \    () = kipuka (rise left standing)
           \___/\
                 %%%:          lobes, crust, breakouts
              %%%%%%::
```

### 2.2 Recipe: Fire region (judgement)

1. **Cone.** `height` = cone at the volcano (about 1 level per tile, radius 14 to 18) plus a gentle regional tilt toward one side, plus noise (wavelength 8 to 14).
2. **Breach.** Open the crater rim in one sector (60 to 90 degrees wide) facing downhill. Aim it along or across the region, not at the arena gate.
3. **Main flow.** 30 DOWNFLOW-style runs from the breach: add random noise of 1 to 2 levels, walk steepest descent, keep momentum
   (bonus for the last direction). Count visits. The most visited path is the channel. Length 30 to 50 tiles.
4. **Width.** Channel 2 to 3 tiles lava (the source ratio is far thinner than a game can show). Never wider than 4 for a walking barrier.
5. **Levees.** Low rock 1 tile wide on 40 to 60% of channel sides, mostly on the outside of bends, in runs of 4 to 10. Leave crossings.
6. **Kipuka.** Place 1 or 2 rises (radius 3 to 6) before the runs. Where the paths split and rejoin, the island stays plain or ember ground. Length along flow 1.5 to 3 times width (est).
7. **Toe field.** At the last third, spread: take the tiles with visit count over a threshold, up to 3 to 5 lobes, each 4 to 8 long, 3 to 6 wide, rounded front. Only the newest lobe is lava; the rest is ember.
8. **Breakouts.** 0 to 2 short side tongues (5 to 12 long, 1 to 2 wide) leaving the outer bank at 20 to 45 degrees, upstream of the toe. Unequal lengths.
9. **Old flows.** 1 or 2 earlier paths painted ember only, cut across by the new one. This gives age without extra harm.
10. **Crust and breaks.** Every 10 to 16 tiles of channel, a crusted crossing 3 to 4 tiles long (ember). Real reason: crust roofs a channel and makes tubes.
11. **Basalt columns.** Only where a flow edge has been cut: a colonnade strip 2 to 3 deep, 8 to 16 long, on one bank, columns on a tight offset lattice. Not scattered.
12. **Check.** Lava at most 8% and lava plus ember at most 30% of region tiles. If over, shorten the toe field first.

## 3. Bog (Plague region)

### 3.1 What real bogs do

| Fact | Source |
|---|---|
| A raised bog is a low dome, deepest in the middle, with a steeper rim. | [JNCC](https://data.jncc.gov.uk/data/20534790-bb45-4f33-9a6c-2fe795fb48ce/SSSIs-Chapter08.pdf) |
| Around the rim is the lagg, a wet moat where bog water and water from higher ground meet. | [Groundwater in peat](https://books.gw-project.org/groundwater-in-peat-and-peatlands/chapter/2-4-bogs/) |
| Pools and ridges follow the contours: rings on a centred dome, crescents on a lopsided one. Small crescent pools sit near the top. | [Maine](https://www.maine.gov/dacf/mnap/features/eco_domedbog.htm), [Foster 1990](https://harvardforest1.fas.harvard.edu/publications/pdfs/Foster_Ecology_1990.pdf) |
| On a gentle slope (about 2% in one case), wet strips (flarks) and dry ridges (strings) lie across the flow, like ribs. On flat ground they make a maze. | [Michigan patterned fen](https://mnfi.anr.msu.edu/communities/description/10669/patterned-fen), [Couwenberg](https://epub.ub.uni-greifswald.de/files/10501/Ecosphere_Couwenberg.pdf) |
| Hummocks are about 1 to 3 m across; hollows are often larger. | [search result, Wageningen](https://edepot.wur.nl/429145) |
| Many small pools, few large ones, on mature sloping fens. | [pool size study](https://agris.fao.org/search/en/records/65de36366eef00c2cea003f5) |
| Trees and shrubs get taller going from bog to the dry ground around it. | [Maine](https://www.maine.gov/dacf/mnap/features/eco_domedbog.htm) |

From above: a set of parallel curved dark slivers, bunched, all bowed the same way; a wet ring at the edge.
Dead standing trees at wet margins are a familiar sight but I found no source (est).
Never happens: round blobby pools scattered at random; pools long axis pointing downhill; a pool on a crest of a slope
(the flat dome top is the exception); a stream cutting straight over the dome.

```
   downhill v
     ___---~~~---___        string (walkable)
      ~~~~~   ~~~~~~        flark pool
    ___---~~~~---___
       ~~~~~~  ~~~~
```

### 3.2 Recipe (judgement)

1. Dome `height` centred on the stump: radius 20 to 28, rise 4 to 6 levels, plus small noise. Or a plain slope falling away from the stump (lopsided bog).
2. Stump on the dome top. Roots run downhill from it as low-rock ridges: 4 to 7, unequal (6 to 18 long), 1 to 2 wide, forking once, bunched toward downhill.
3. Pool bands follow height contours: take 3 or 4 contour levels, 6 to 9 tiles apart.
4. On each band cut segments 4 to 14 long, 1 to 3 wide (length to width 3:1 to 6:1, est). Skip 30 to 50% of the band. Offset gaps between bands so no straight walk hits them all.
5. Pools are `bog`; the deep core of 20% of them is low rock or decorative water. Sizes: many 4 to 8 tiles, one or two 30 to 60.
6. Water track: one `drain` path from dome to lagg, 2 wide, broken, with reeds.
7. Lagg: at the foot of the dome, an incomplete wet ring 2 to 4 wide, covering 40 to 60% of the circle, widest downhill.
8. Hummocks: 1 to 2 tile scenery clumps on the strings, not rocks.
9. Rock is rare here: one low outcrop outside the lagg at most.
10. Bog tiles 15 to 25% of the region.

## 4. Snow and ice (Frost region)

### 4.1 What real snow and ice do

| Fact | Source |
|---|---|
| Behind a 50% open fence of height H, the lee drift grows to about 30 to 35 H long and 1.2 H deep; an upwind drift reaches 12 H long, 0.5 H deep. Solid obstacles make shorter, blunter drifts (est). | [Tabler guide](https://www.maine.gov/mdot/mlrc/docs/technical/SnowFenceGuideSHRP-H-320.pdf) |
| Sastrugi are wind-carved snow ridges lined up with the prevailing wind. | [Wikipedia](https://en.wikipedia.org/wiki/Sastrugi) |
| Crevasses: transverse ones where the bed steepens; side ones about 45 degrees up-glacier from the wall; fanning ones near the snout run with the flow. | [NSIDC](https://nsidc.org/learn/cryosphere-glossary/marginal-crevasse), [AntarcticGlaciers](https://www.antarcticglaciers.org/glacier-processes/structural-glaciology/), [Wikipedia](https://en.wikipedia.org/wiki/Crevasse) |
| A terminal moraine is a crescent ridge across the valley at the ice's furthest reach. Lateral moraines run along the sides. | [Wikipedia](https://en.wikipedia.com/wiki/Moraine), [AntarcticGlaciers](https://www.antarcticglaciers.org/glacial-geology/glacial-landforms/glacial-depositional-landforms/moraine-types/) |
| Erratics are lone boulders of foreign rock carried by ice. | [Wikipedia](https://Www.Wikipedia.org/wiki/Glacier_erosion) |
| Wind strips exposed ground and crests and fills lee hollows (est, consistent with the drift data). | |

Lake ice cracks into long sinuous pressure ridges from shore to shore (est, no source found).
From above: long streaks all one way, smooth ice in hollows, a few arcs of rubble, a sharp side and a feathered side on
everything. Never happens: drifts on both sides equally; crevasses in random directions; ice on a slope (frozen lakes
are flat, in hollows); crescent moraines facing the wrong way (they bulge downhill).

### 4.2 Recipe (judgement)

1. `height`: a valley falling from the cave or ice hall (region's outer corner) toward the region's inner side. Valley 20 to 30 wide.
2. Ridge walls on both sides as formations (section 1.3), along the valley.
3. Glacier tongue: ice surface in the upper valley, 10 to 14 wide, 20 to 30 long, rounded snout.
4. Crevasses: low-rock or dark slits, 1 wide, 3 to 8 long, in groups of 3 to 5, parallel, 3 apart. Across the flow at the steep step; at 45 degrees on the sides. Keep a 6-wide way through.
5. Terminal moraine: an arc of low rock 8 to 14 tiles beyond the snout, 2 wide, 3 breaches of 4 or more. Bulge downhill.
6. Lateral moraines: broken low-rock lines 1 wide along the tongue sides.
7. Meltwater: from the middle breach, `drain` path to the lowest hollow. Frozen stream 2 to 3 wide.
8. Frozen ponds: fill one or two hollows. Smooth outline (it is a water line at one height, so trace a contour, do not add noise). Elongated along the valley.
9. Erratics: 6 to 12 single boulders, in a loose train down-valley.
10. Drift and scour: behind each rock, a drift streak (paint only) downwind, 3 to 8 times the rock's width; bare dark scour crescent upwind.
11. Ice (slippery) at most 15% of the region, in 2 to 4 patches.

## 5. Desert (Holy region)

### 5.1 What real deserts do

| Fact | Source |
|---|---|
| Five basic dune types: crescent (barchan and transverse, one wind), linear (two winds), star (many winds), dome, parabolic. | [USGS](https://pubs.usgs.gov/gip/deserts/dunes) |
| Barchan: horns point downwind; steep slip face about 31 to 34 degrees on the lee side; gentle windward side. | [Wikipedia](https://en.wikipedia.org/wiki/Dune), [minimal barchan](https://arxiv.org/pdf/0705.1778) |
| Barchan height is about a tenth of width. Finkel's fit: width = 10.3 x height + 4 m. | [USGS models](https://www.doi.gov/sites/default/files/usgs-dune-models.508.pdf) |
| Transverse dune height, width and spacing are tightly linked, so a field looks regular but not exact. | same |
| Sand settles in the wind shadow behind obstacles. Against a cliff facing the wind it piles as an echo dune, often with a clear gap at the cliff foot. | [Wikipedia](https://en.wikipedia.org/wiki/Dune) |
| Yardangs (wind-carved rock keels) run with the wind, length to width about 3:1 to 4:1. | [Pelletier 2018](https://wings.ldeo.columbia.edu/sites/default/files/content/publications/Jordan_pubs/Pelletier_etal_2018_Yardangs.pdf) |

Mesas are flat-topped remnants with a cliff and a talus skirt; wadis are dry branching beds with gravel bars; desert
pavement is flat closed gravel between dunes (all general knowledge, est).
Never happens: slip faces facing different ways; dunes on top of a wadi bed; sand piled evenly on all sides of a column;
identical mesas in a grid.

```
 wind -->        ) <- barchan, horns downwind       [] ]: column, scour ahead, tail behind
                 )                                   ,[]====--
```

### 5.2 Recipe (judgement)

1. One wind, blowing toward the temple's front or side.
2. `height`: gentle slope; one mesa group in a far corner as the rock source (1 large, 2 small, in a line along the wind, each smaller downwind).
3. Yardangs: 3 to 6 keels, 3:1 to 4:1, blunt end upwind, along the wind, in staggered ranks.
4. One wadi from the mesa down the `drain` field, 3 to 5 wide, braided once; floor plain, edged with low-rock cut banks on outer bends.
5. Dune field in one quadrant only: crescents spaced 10 to 14 tiles along wind, spacing jitter 20%, width 6 to 10, slip face length 60 to 80% of width. There is no sand tile, so draw dunes as ground shading; make only 1 to 3 slip faces low rock (cover).
6. Sand drift on the windward side of the temple and mesa: paint, plus a few low-rock tiles with a 2-tile clear moat at the wall.
7. Lee tails: behind each column or boulder, paint 2 to 5 tiles downwind.
8. Interdune and pavement: large clean flats. This is the region's quiet space; keep 30% or more of the region bare.
9. `light` (heals) only at the temple and one oasis in the lowest hollow of the wadi.

## 6. Old farmland and churchyard (Sentenced region)

### 6.1 What real old land does

| Fact | Source |
|---|---|
| Ridge and furrow survives as long parallel ridges, often curved in a reversed S because long plough teams began turning early; ridges up to about 0.5 m high. | [Wikipedia](https://en.wikipedia.org/wiki/Ridge_and_furrow) |
| Those curves live on in field boundaries. | same |
| Sunken lanes are cut by traffic and water, sometimes over 3 m deep, incising about 1 to 5 cm a year. | [review](https://lirias.kuleuven.be/retrieve/639197), [Wikipedia](https://en.wikipedia.org/wiki/Sunken_lane) |
| Early graves cluster on the south (some east) side of the church; the north was filled last. | [churchyard study, St Asaph diocese](https://archaeologydataservice.ac.uk/catalogue/adsdata/arch-4572-1/dissemination/Reflections_on_the_Past/Reflections_on_the_Past_22_Silvester_432-451.pdf) |
| Most ancient yews in England and Wales grow in churchyards. | [thesis](https://ueaeprints.uea.ac.uk/20521/1/2010HintonIDPhD.pdf) |

Churches stand east-west on slightly raised ground, with a walled, roughly rounded or irregular yard and a gate
on the lane side (est). Ruined walls fail in runs: standing corners, fallen middles, stones spread 1 tile to the downhill side (est).
From above: lanes curve with the land; fields are long, unequal, share edges and meet lanes at near right angles.
Never happens: fence pieces floating unconnected at equal spacing; a perfect grid; graves in even rows far from the church.

### 6.2 Recipe (judgement)

1. `height`: low church knoll (radius 12, rise 2), gentle fall to one side.
2. One lane first: a lowest-slope-cost path from the region's arena side to the church gate, continuing outward. Width 4. Where it climbs, give it banks (low rock) on both sides for 8 to 14 tiles, with gaps.
3. Churchyard: irregular oval wall around the church, 24 to 30 across, 60 to 70% standing, gate on the lane, 2 more breaches.
4. Church on the knoll, long axis along one fixed direction per map.
5. Graves: short rows on the "south" side and near the door, rows all parallel to the church, spacing 2, loosening and tilting with distance.
6. One great yew by the gate or south wall. Alone, with clear ground under it.
7. Fields: 4 to 7 strips off the lane, 8 to 12 wide, 18 to 30 long. Boundaries share edges. Each boundary is 50 to 70% present, in runs of 4 to 9 with gaps of 3 to 6.
8. Ridge and furrow inside fields: paint, ridges every 3 tiles, same gentle S in one field.
9. One farm ruin (3 walls) at a field corner on the lane. One pond in the lowest field corner.

## 7. Borders between land types

Real borders follow a cause, so make each one follow one (judgement; the causes are general geography):

| Pair | Edge made by | Draw as |
|---|---|---|
| Lava against anything | a flow front | sharp lobed edge, on top of the older ground; a kipuka or two near it |
| Bog against dry ground | water table, a contour | lagg moat, smooth line, reeds; trees taller going out |
| Snow against bog | height and shade | snow patches shrinking down slope, lingering behind rocks on the lee side; frozen pool edges |
| Desert against lava | wind drops sand on the rough flow | sand fingers running downwind into the flow, thinning |
| Desert against farmland | grazing and drying | walls half buried, sparse scrub, last furrows |
| Any two | a ridge or a stream | often the best choice: one formation or one channel carries the border for 20 to 40 tiles |

Blend width: 6 to 14 tiles with patches that get smaller and farther apart. A noisy line alone reads as paint.

## 8. Scenery that does not block

Uses only art that already exists. Only position, number, size, turn and grouping change. Numbers are (judgement) unless linked.
Scatter rules today live in `RegionThemes.cs` (`PropRule`: rate per 100 tiles, size range, near-terrain, wall clearance).
Maps that arrive "dressed" carry the server's prop list (`RegionProps.IsDressed`), so these rules must also go into whatever makes that list.

### 8.1 How plants and stones group

| Fact | Source |
|---|---|
| Competition spreads trees out; poor seed spread and patchy good ground clump them. | [spatial pattern search result](https://par.nsf.gov/servlets/purl/10420107) |
| Where old trees die, gaps open and fill slowly, leaving fine-scale clumps. | [boreal gap study](https://chaireafd.uqat.ca/publication/articlePDF/JVegSci2006_17_625-636.pdf) |
| A windstorm lays trunks roughly one way, though direction can differ between gaps. | [NPS](https://www.nps.gov/articles/000/windstorm-effects-on-forests-depo-2011.htm), [USDA](https://webharvest.gov/peth04/20041024114800/http:/www.srs.fs.usda.gov/pubs/rpc/1998-09/rpc_98sep_24.pdf) |
| Under hard wind, trees shelter in the lee of rocks, grow low, or keep branches on the lee side only. | [Krummholz](https://www.Wikipedia.org/wiki/Krumholz) |
| Big fallen blocks lie at the foot of a slope, small ones higher. | [Scree](https://en.wikipedia.org/wiki/Scree) |
| Trees get taller from wet ground to dry. | [Maine](https://www.maine.gov/dacf/mnap/features/eco_domedbog.htm) |

Rules (est): a clump is 3 to 9 trunks, big old ones near the middle, small ones at the edge, spaced 0.5 to 1 crown widths.
Between clumps leave 3 or more clump widths bare. A lone tree needs a reason: a yew by a door, one on a knoll, one in a rock's lee.
Stones gather in channels, at cliff feet and against obstacles.

### 8.2 Recipe the client can run from the finished tile map

Inputs: distance to high rock, low rock, water or bog, lava, map rim, landmark; path distance to routes and camps; one wind per region; the map seed.

1. **Suitability** per prop: a score from the distances (table below). Zero inside keep-clear areas.
2. **Seeds, not scatter.** Pick group centres by jittered grid (cell 9 to 12) weighted by suitability. Drop 30% of cells for quiet ground.
3. **Group.** 3 to 9 members, radius 2 to 4. Draw them as an uneven triangle: one large, one or two middle, the rest small. Size = max near the centre or the source, falling 40% to the edge.
4. **Turn.** Fallen and streamlined things (logs, drifts, rubble tails) face the wind within 15 degrees. Upright things may mirror.
5. **Singles.** 10 to 15% of all props stand alone, only at a named cause.
6. **Variety.** One dominant art per group, at most one accent art.

**Keep clear (play):** tile centres on routes (4 wide) and camp discs (radius 4, 6 for elites); 2 tiles round pickups, spawns and doors;
tall props 3 tiles from any route or camp; nothing but flat decals on the first tile outside lava, bog or ice, so the harmful edge stays readable.
Tall-prop cover at most 8% of a region, all props at most 15%.

| Region | Art (existing names) | Where | Group, per 100 tiles, size |
|---|---|---|---|
| Fire | `fire.stump` | outer ember, 3 to 10 from lava | 3 to 5, 1.0, 0.8 to 1.2 |
| | `fire.rocks`, `fire.spire` | scarp and flow-edge feet; spire only beside columns | 3 to 7, 2.5, size falls outward |
| | `fire.vent`, `fire.crystal` | on the eruption line through the volcano, on crust | 2 to 4, 0.6 |
| Sentenced | `sent.tomb`, `sent.cross`, `sent.slab` | churchyard rows only | rows of 3 to 6, 3.0 |
| | `sent.deadgrass` | along old fence lines and field corners | strips 1 wide, 5.0 |
| | `sent.deadtree` | hedge lines and the lane, one big at corners | 1 to 3, 0.8, 0.85 to 1.3 |
| | `sent.lantern`, `sent.urn`, `sent.gargoyle`, `sent.scarecrow` | along the lane at uneven gaps of 6 to 10; urn at graves; gargoyle at church ruin; scarecrow one per field | singles |
| Plague | `plague.tree` | dry ground outside the lagg, taller outward; dead-looking ones at wet margins | 4 to 9, 2.6 |
| | `plague.fern`, `plague.mushroom` | pool edges and root sides | 5 to 12, 6.0 |
| | `plague.bush` | strings and lagg outer side | 3 to 7, 4.0 |
| | `plague.column`, `plague.rubble` | one sunken ruin, rubble spilled downhill | one cluster each |
| Frost | `frost.pine`, `frost.pine2` | lee pockets behind ridges, treeline along the valley sides, never on ice or windward crests | 4 to 9, 2.5 |
| | `frost.drift`, `frost.drift2` | downwind of rocks and walls only, all one way | 2 to 4 in a tail, 3.0 |
| | `frost.rock`, `frost.rock2` | moraine and erratic train | 1 to 5, 2.0 |
| | `frost.reeds`, `frost.shards`, `frost.bush` | pond margins (reeds on 2 arcs, not the whole ring); shards at pressure cracks | 5 to 10 |
| Holy | `holy.palm`, `holy.shrub`, `holy.flowers`, `holy.grass` | oasis and wadi bed only, palms nearest water | palms 3 to 7; others dense inside the pocket, zero outside |
| | `holy.pillar` | fallen line continuing the temple rows | 2 to 4 |
| | `holy.rock` | mesa foot and wadi gravel | 3 to 7 |

Bones, pottery, erratics of new kinds and ash drifts have no art I found; skip them rather than invent them.
The current rates (for example `holy.grass` 14, `frost.reeds` 16 near ice) spread evenly inside their mask; grouping matters more than the rate.

## 9. Balance: nature meets play (all judgement)

### 9.1 The art direction: large, readable, calm

The theme is Fog Hill of the Five Elements with Breath of the Wild. "Realistic" means real causes and grouping, drawn as a few big forms.
Nintendo's field design talk: shapes are mostly triangles you can go over or round; big ones are landmarks, middle ones hide what is
behind, small ones set the pace; differing visibility pulls players around instead of along one line
([translated notes](https://gist.github.com/idbrii/e39fe96279aa1670319bfa521d907399), [summary](https://kotaku.com/1819119588)).
In a top-down view, height hides less. So hiding comes from high rock (blocks sight); pulling comes from size, brightness and motion (est).

| Region | These carry the picture | Leave out |
|---|---|---|
| Fire | one branching flow with its lobed end; dark cone; one long column cliff | many cracks, several vents, small rubble everywhere |
| Sentenced | the church on its knoll in an oval wall; the curving lane; long field lines | fine furrow detail, scattered fence bits, graves outside the yard |
| Plague | the great stump with bunched roots; crescent pool bands | hummock detail, random round pools, extra rock |
| Frost | two valley walls; one glacier tongue with its moraine arc; long drift streaks | dense crevasse fields, ice speckle |
| Holy | temple columns; a mesa group; a few big dune crescents on clean sand | ripples, many small rocks, greenery outside the oasis |

### 9.2 Landmarks, placed by cause

| Landmark | Stands | The land around it does |
|---|---|---|
| Volcano | high point, outer side of region | cone, one breach, flows run away from it |
| Church | low knoll with the lane to it | yard wall, graves thick by the door, fields spread from the lane |
| Great stump | top of the bog dome | roots run downhill; pools ring it; lagg at the foot |
| Ice hall | head of the valley | glacier starts there; moraine arc faces it from down-valley |
| Cave | foot of a valley wall | talus both sides, meltwater starts at the mouth |
| Temple | on rock pavement above the wadi | sand banks on the windward side with a clear moat; tails behind columns; fallen drums downwind |

Placement: landmark centre 0.55 to 0.8 of the way from arena to outer corner, with its open face turned toward the arena (within 45 degrees).
The first tile of it should be seen within one screen (32x18) of the region entrance. One large form per region, 2 or 3 middle forms
(the formations) placed as an uneven triangle round it, small things to set the pace between.

### 9.3 Play rules that override nature

| Rule | Value |
|---|---|
| Fight space | every camp has a clear disc of radius 4 (elite 6); the generator already reserves 2.5 and keeps camps 9 apart |
| Open field | each region has one clear 16x16 area and no more than 2; no 24x24 area with nothing in it |
| Route width | main routes 4 wide or more (gates are already 4); side gaps at least 3 |
| Dead ends | no walkable pocket with one mouth deeper than 8 tiles; every formation can be passed at both ends or through a gap |
| Harmful or slow ground | lava at most 8%, bog 15 to 25%, ice at most 15% of region; none within 6 of a spawn or 3 of a camp; never the only path |
| Rock share | blocking tiles 8 to 14% of each region; spread between regions no more than 4 points |
| Sight lines | no straight clear line over 28 tiles outside the open field; high rock near a spawn breaks sight to other spawns |
| Spawns and camps | keep the existing values: 10 camps a region, elites 16 apart, spawns safe distance 10 |
| Fairness | walk from arena gate to landmark and to the region's camps within 1.2x between regions (same ratio spawns already use) |

### 9.4 How to bend nature so it still looks right

- Need a gap? Make it a cross joint, a collapse, a ford, a fallen wall run or a lava crust. Never just delete a square.
- Too much hazard? Shorten from the far end (toe of the flow, outer pool band). Keep the shape's direction.
- Camp lands on a pool or ridge? Move the camp first (place camps after the large forms). If it cannot move, trim the whole segment, not a round bite.
- Unequal difficulty? Change counts of gaps and segment length, not angles.
- Order: fields, landmark, large forms, routes (A* that prefers gaps and contours), camps and spawns, small forms, scenery. After any repair, never re-scatter rock.
- Variety between seeds comes from grain, wind, breach side and formation positions. Proportions stay fixed.
- There is no sand, snow-drift, furrow or dune tile. Those need ground paint driven by the wind and height fields (the client would need them sent or derived from the seed).

## 10. Checks: natural or artificial on a finished map

"Piece" = a connected group of rock tiles; long axis and elongation from its second moments. Ranges are starting points; tune after rendering eight seeds.

| # | Check | Suggested range | How sure |
|---|---|---|---|
| 1 | Long-axis spread of pieces with length/width over 2, inside a region (circular std, axes mod 180) | 10 to 25 degrees | high |
| 2 | Difference of mean rock axis between neighbouring regions | 20 to 70 degrees | medium |
| 3 | Share of region rock in the 3 largest pieces | 50 to 75% | medium |
| 4 | Piece area: median to largest ratio | 0.02 to 0.15 (many small, few large) | medium |
| 5 | Share of 1 to 4 tile rocks within 5 tiles of a formation | 70% or more | high |
| 6 | Share of talus on the sheer side of its spine | 80% or more | medium |
| 7 | Nearest-neighbour spacing of pieces or prop groups: coefficient of variation (even grid is near 0, random near 0.5) | above 0.6 | medium |
| 8 | Bog pool long axis against the height contour | 70% within 25 degrees | high |
| 9 | Pool elongation | median 2.5:1 to 6:1 | medium |
| 10 | Pools and ponds lying below their surroundings (mean height inside less than ring outside) | 90% or more (dome top excepted) | high |
| 11 | Lava: connected to vent; share of channel steps going uphill | 100% connected; under 5% uphill | high |
| 12 | Lava: angle and length symmetry of branches | branch lengths differ by 30% or more; no two at mirrored angles | high |
| 13 | Dune, drift, tail and fallen-trunk directions against region wind | 90% within 15 degrees | high |
| 14 | Dune crest spacing coefficient of variation | 0.15 to 0.35 | low |
| 15 | Largest rock-free, hazard-free square per region | 16 to 23 tiles | medium |

## 11. Not established

- No source for: lagg width and water-track size, flark and string dimensions, dead trees at bog edges, lake ice pressure ridges,
  wadi and desert pavement proportions, obstacle wind scoops, ruined wall collapse, hedge banks, churchyard wall shape.
- Lava lobe, kipuka and ridge proportions are estimates.
- Drift lengths come from porous fences, not solid rocks.
- I did not check the art behind each prop name, only the names and scatter rules.
- None of the recipes or ranges has been run or rendered.
- Most links come from search result summaries, not a full read. Treat the pairing of a fact with one link as likely, not proven.
