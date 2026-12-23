# P-WORLD-GROVES-1

## ID and outcome

P-WORLD-GROVES-1 serves phase 3 items 16 and 16a under D10 (owner direction 2026-12-22: "have rock formations, tree bunches
and other assets occur somewhat naturally but still sticking on the art theme").

P-MAP-SCENERY-1 makes the server lay trees, rocks and plants in groups with a cause. The client still drops props one by one
at random (19% of tall ones, 42% of the rest) and gives each a random size and turn, which breaks the groups again. After
this packet a group is drawn whole: tall and large in the middle, smaller toward its rim, drifts lying along the wind and
grave rows straight. Around a landmark, where the server still scatters evenly, the client keeps patches and clears patches.

## Dependencies

P-WORLD-DRIFT-1 (`WindGround.Way`). Works with maps from before P-MAP-SCENERY-1 too.

## Relevant legacy paths

None. Presentation only: props never collide, and concealment bushes, landmark and coliseum pieces are left as they are.

## New paths

`SceneryGroups` (new, `Scripts/View/Regions/Relief/`): reads groups from closeness, because the wire sorts props by position
and the server's group order does not arrive. Links are Chebyshev distance `Link` (2 tiles) between prop tiles; a group is
`Least` to `Most` (3 to 14) members. Work happens once, when the map is built; it may allocate then and never per frame.

`RegionRelief.Dress` (`ReliefGarden.cs`), in this order:
1. The cues and fixed pieces that `Quiet` returns early for today keep their rules (bushes, gates, site cells, col., temple.,
   terrain, walls, camp clearings).
2. A shipped prop within `Near` (6 tiles, Chebyshev, from the footprint rectangle) of a landmark anchor stays only where
   `Patch` says so, with today's shares (.81 tall, .58 other). Grave kinds (sent.tomb, sent.cross, sent.slab, sent.grave)
   are always kept there.
3. Groups are read from what is left. Members of a group are all drawn. Outside the ring, a prop alone, in a pair or in a
   carpet larger than `Most` is thinned by today's hash rule.
4. Size comes from `Size`, turn from `Turn`. `HidesApproach`, `FittedDetail` and the shade stamp stay as they are.

A map without anchors has no ring, so step 2 does nothing there.

## Exclusive write scope

- `client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefGarden.cs`
- `client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/SceneryGroups.cs` (and .meta)

## Failing oracle

`WorldGrovesTests` (EditMode, graphics device needed for the two that build the scene). The stub returns "alone" for every
prop, keeps everything and turns nothing, so the tests fail on assertions.

## Oracle files

- `client-unity/UnityProject/Assets/Tests/Editor/WorldGrovesTests.cs`
- `docs/backlog/packets/P-WORLD-GROVES-1.md`

## Done

The oracle passes, the EditMode suite shows no new failure, and pictures of the real maps show groups that read as groups
from the play camera without hiding a fighter. No wire, rule or server change. D1 n/a, D2 n/a.
