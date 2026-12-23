# P-WORLD-DEPTH-1: the ground has depth

- **Serves:** ORDER_OF_OPERATIONS phase 3, items 16 and 16a, under D10 (owner direction 2026-12-22, below)
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** feature/unity-rework; stacked on `tmp/world-merge-1222b` (6b6fa4eed), so gates take `--base tmp/world-merge-1222b`
- **D-rules touched:** D1 n/a (no legacy behaviour) · D2 n/a · D5/D6/D9 none: a picture only, D10 art

## 1. ID and outcome

Owner, 2026-12-22: "The ground reads as flat, because it is … giving ground some texture variance etc that is still
compliment with rust 2D engine? Work on making lava more in-depth. Proper sand and snow texture hills, make the bog more
variance in depth for puddles etc." Then, on sand and snow: "use the generated sand and snow ground assets to then use to
generate the physical ground itself, where the drawn snow and sand lie so should the physical dunes and snow bluffs."

When this lands the ground is carved down from the plane the game is played on, never raised above it:

- **Lava** lies in a cut channel: a lit far bank of broken columns, crust plates, a hot middle, dark margins.
- **Sand and snow** lie in hills whose height is the alpha of the painted sheet itself (wash book sheet 8 sand, sheet 6
  snow), read at the place, turn and scale the shader paints it. The drawn crest is the crest. Each dark face hangs on a crest.
- **Bog** has a mud shelf, a middle and black holes, with tussocks; its bank is moss, mud and roots, not an outline.
- **Ice** lies lower than the snow. **Ash** lies in old flows and cracked slabs. **Sentenced** fields have furrows and a worn lane.
- **Drifts** are mounds of the ground and draw no mesh: kinds `frost.drift` (35), `frost.snowbank` (39), `frost.flurry` (40)
  and `fire.ashheap` (10), and the art `frost.drift2`.

The ray from a plane point P meets ground of depth d at P − (0, .8023·d) tiles. Depth 0 stops it at once, so feet,
telegraphs and every hazard edge keep their place on screen.

## 2. Dependencies

P-WORLD-LIGHT-1, P-WORLD-DRIFT-1, P-WORLD-ROCK-1 (all in the base).

## 3. Relevant legacy paths

None. Presentation only; the server's map stays flat.

## 4. New paths

Under `client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/`:

- `GroundDepth.cs`: bakes slope, depth, lava-bank distance, shaded faces and bed depth, 4 texels to a tile, once per map.
- `WashHeights.cs`: the heights in the alpha of the painted sheets.

Both exist as compiling stubs. A working prototype is `docs/backlog/packets/P-WORLD-DEPTH-1.prototype.patch`: apply it with
`git apply docs/backlog/packets/P-WORLD-DEPTH-1.prototype.patch` (it replaces the stubs), then review it as your own code.

## 5. Exclusive write scope

Within `client-unity/UnityProject/Assets`, with matching editor-made `.meta` files:

- `Scripts/View/Regions/Relief/{GroundDepth,WashHeights,WindGround,RegionGround.Relief,ReliefGarden}.cs`
- `Scripts/Presentation/AtmosphereQuality.cs` (`GroundSteps`)
- `Scripts/View/Atmosphere/RegionAtmosphere.cs` (the global `_RhGroundSteps`)
- `Resources/Relief/Landscape.shader`

## 6. Contracts and references

R-AUTH, C-OBS, D9, D10, ADR 0008. Nothing here is reported to the game or read by movement, aim, prediction or hits.

## 7. Behaviour to preserve

- No change under `crates/`, `packages/` or `RoguehallaNet`.
- Every tile, wall foot, telegraph and hazard edge stays where it is on screen.
- The Coliseum floor, gates and landmark paving stay flat.
- WebGL2: `Landscape.shader` already uses 16 textures. `_Drift` becomes a two-slice array in the same slot; no new texture.
- The march is at most 12 steps on High, 7 on Medium and none on Low, and fades out where a pixel covers over .05 tile.
- The 2D art path does not use any of this.

Existing tests that pin what this packet touches. All stay unchanged and green (all pass with the prototype, section 8):

| Test | What it pins |
|---|---|
| `WorldDriftTests` | `WindGround.Bake` with four arguments: wind table, lee and scour, steeper dune lee, furrow rows, flat bog and arena, border fade, 160² tiles under 900 ms, at most 16 textures |
| `WorldRockTests` | `#define CARVED`, `float sink=CARVED*saturate(`, the contact line |
| `WorldShadeOracleTests` | the scenery's shadow picture |
| `SculptedTerrainOracleTests`, `SculptedTerrainTests` | SnowSkim origin (-.36, .638, .05) on `Prop/frost.drift` and its height over the mesh |
| `SculptedConfluenceOracleTests` | `river=LavaPigment(` then `col=lerp(col,river,` with no `river+=` between |
| `SculptedInletsOracleTests`, `SculptedShorelineTests`, `SculptedShorelineOracleTests` | one `_Reeds` sample; the `poolCover`, `openBank`, `wetSurface`, `bank` and `clayGloss` lines |
| `SculptedMarshTests`, `SculptedMarshOracleTests` | `MarshBed`, `WakeSample` and `WaterWash` called twice each |
| `SculptedLampsTests` | `SculptedLights(float3(t,0.),lampNormal,gloss,1.,` and `wake*wetBloom` |
| `SculptedReflectionTests`, `SculptedReflectionOracleTests` | no sample or loop between `float3 WaterSunReflection(` and `float4 Wash(`, so new helpers go above it |
| `DressedMapEditModeTests` | the authored `frost.drift` prop still loads |

The two SnowSkim origins in `ReliefAmbience.Specs.cs` (`frost.drift`, `frost.drift2`) stay as they are, with their mesh and
tests. No drift mesh is drawn in a match any more, so that effect no longer shows on drifts. Removing it is a later packet.

## 8. Acceptance checks

- `scripts/gate.sh --quick --base tmp/world-merge-1222b --oracle packet/P-WORLD-DEPTH-1` passes.
- The existing tests above stay green with no edit.
- Before and after pictures of lava, sand, snow, bog and drifts looked at by eye, on High and on Low.

Measured on the prototype (editor, Metal, a Mac under heavy load; "today" is the flat ground on the base, where every depth is 0):

| What | Prototype | Floor or limit in the test |
|---|---|---|
| Existing and new tests in the filter of section 9 | 1144 of 1144 pass | all |
| Hollows less tops, sand / snow | .173 / .171 tile | .11 / .10 |
| Fit of the hill to the drawing, sand / snow | .96 / .95 | .8 |
| Sand nearly flat / tall | 38% / 49% | 15 to 65% / 12% |
| Bog: tussock / shelf / middle / black | 2% / 13% / 27% / 53% | .4 to 20% / 8% / 8% / 5% |
| Drawn shore from the tile border, bog / lava / ice | .25 / .25 / .5 tile (the drift GroundEdges already has) | .55 |
| Depth of the bank beside it | .01 / .016 / .027 tile | .05 |
| Snow drift: crest / ground round it | .006 / .090 | .04 apart |
| Ash heap: crest / ground round it | .014 / .088 | .015 apart |
| Carving 160 × 160 tiles, sand / snow / bog | 999 / 1008 / 768 ms at a load over 100; the existing wind picture took 456 ms beside it | 4 × the wind picture, or 600 ms |
| Frame at 1920 × 1080, High, five places | 6.3 to 10.9 ms; the base 4.7 to 9.1 ms at the same places, so .9 to 1.8 ms more, of which the march is .7 or less | not in a test |
| Building the whole arena, one run each | 4857 ms; the base 4059 ms | not in a test |

Frame times are the best of 6 × 40 frames in the editor with other work running. A WebGL build and a laptop GPU are not measured.

## Oracle files (read-only for implementers)

- `client-unity/UnityProject/Assets/Tests/Editor/WorldDepthTests.cs` (and its `.meta`)
- `docs/backlog/packets/P-WORLD-DEPTH-1.md`
- `docs/backlog/packets/P-WORLD-DEPTH-1.prototype.patch`

## 9. Validation commands

- Unity EditMode with `-testFilter "WorldDepthTests|WorldDriftTests|WorldLight|WorldShade|WorldRock|Sculpted|Dressed"`
- `-executeMethod Roguehalla.Editor.WorldShots.Run` for the pictures
- `scripts/gate.sh --quick --base tmp/world-merge-1222b`

## 10. Risk and suggested model tier

Sonnet: one area, engine-side C# and one shader, with a working prototype. The risk is the look, not the logic.

## 11. Known traps

- `WashHeights.Drawn` and `DrawnHill` in `Landscape.shader` are the same function twice. Change one and the hills leave the drawing.
- Mixing the heights of the sheet's two turned copies gives ghost hills. One copy wins, over a narrow edge, for colour and height alike.
- A dark patch that is wide, short or away from a crest reads as a stain. `GroundDepth.Hills` drops them.
- The far (north) bank of a hazard shows its face inside the hazard's tiles; the near bank is only an edge.
- Unity rewrites the Nunito, Coliseum art and LiberationSans assets. `git checkout --` them before committing.

## Notes from previous attempts
