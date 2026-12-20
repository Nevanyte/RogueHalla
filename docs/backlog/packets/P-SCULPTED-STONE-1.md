# P-SCULPTED-STONE-1

## ID and outcome

P-SCULPTED-STONE-1 serves phase 3 items 16 and 16a, D10.
Clear an observed cut right through the bottom edge of a joined wall and make
the exposed faces legible against the local ground wash.

## Dependencies

codex/sculpted-environs at 3ae84ae60. The terrain openings texture, RHG1
templates and retained face pool already exist. No changes to public geometry.

## Relevant legacy paths

- packages/shared/src and crates/rh-sim/src for ordinary terrain destruction
- client-unity/RoguehallaNet/Protocol/MapBlob.cs for WithDestroyedTerrain
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief for joined cells
- client-unity/UnityProject/Assets/Resources/Relief/Stone.shader for the old bottom strip

## New paths

Encode the owning tile in the existing, previously empty wall brush channel.
Keep the normal brush tags on all other meshes. Retain the low ground exception
for unrelated architecture. Vary the mineral colour of exposed natural material
in larger patches, with a quiet base and a readable top.

## Exclusive write scope

Under client-unity/UnityProject/Assets including generated metadata.

- Scripts/View/Regions/Relief/ReliefWalls.cs, ReliefLibrary.cs, ReliefBreaches.cs
- Resources/Relief/Stone.shader
- Tests/Editor/SculptedStone*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-TICK, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10, ADR 0024.
No collision, prediction, combat, pathfinding, protocol or server changes.

## Behaviour to preserve

Never displace a cell at ground level. Keep public entrances, the original mesh
boundaries, existing encounter visibility, and the reveal pool. A new cut removes
only the observed geometry. No client detection of damage or destruction.

## Acceptance checks

- All three vertices agree on one exact cell, including sides and bottoms.
  Cover mixed heights across chunk boundaries and partial removals.
- No hairline from a removed wall survives on the ground. Compare against an
  unoccupied surface using the same shader, ground, view and cut mask.
- Inspect public Fire, Plague and Frost maps plus a labelled synthetic sandstone
  fixture. Compare repeated opens and restoration, foliage and lock states.
- Compile for the browser and verify active movement through public terrain.

## Validation commands

- scripts/gate.sh --quick --base 3ae84ae60 on the packet branch
- scripts/gate.sh --quick --base 3ae84ae60 --oracle packet/P-SCULPTED-STONE-1
- scripts/gate.sh --base 3ae84ae60 --oracle packet/P-SCULPTED-STONE-1 with local Postgres

## Risk and suggested model tier

High. Artist review and graphics device checks in addition to CPU regressions.

## Known traps

A normal-based bias is ambiguous where a shared cap and a wall toe meet.
An opened face belongs to the surviving neighbour. Keep that return visible
even at an exact shared edge. The template brush channel must be preserved on
non-wall meshes so their motion and lighting remain stable.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedStoneOracleTests.cs and its generated meta
