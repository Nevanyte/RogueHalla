# P-SCULPTED-PORTICO-1

## ID and outcome

P-SCULPTED-PORTICO-1 serves phase 3 items 16 and 16a under D10.
Make the sanctuary floor readable next to Solvi and the other champions. Attach the raised courses to each of the 32 piers and leave the painted, sun-marked ground course visible. Reveal the actual floor along its projected rim.

## Dependencies

codex/sculpted-brushwork at 157f7f553. Build on the native environmental bank from Terrain and the existing pier visibility rules. Preserve support at all 32 columns.

## Relevant legacy paths

Read-only reference to delivered public Sanctum footprints, public walkable floor and the original overhead visibility treatment. Remain in the Unity presentation layer.

## New paths

Three editor checks for ownership of the material property, projected extent of the surviving step and all four rotations. The sun inlay uses the two previously empty brush bytes on the ground courses.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Relief/Relief.bytes and Stone.shader
- Scripts/View/Regions/Relief/RegionRelief.cs
- Tests/Editor/SculptedPorticoOracleTests.cs and SculptedPorticoPlanOracleTests.cs (frozen)
- Tests/Editor/SculptedPorticoTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the map, pathfinding, server positions, masks, collider count, shader treatment of other surfaces, mesh names, triangle budget, normal and pigment assignments. Preserve the full exterior, approaches and all 2,257 unrelated bank records. The expanded projected shape can start exposing a pier slightly sooner. Keep the lower step and the whole gate visible throughout.

## Acceptance checks

Measure the projected lip against player radius on all four outer approaches. Test that the property is applied to the shared step alone and that each pillar responds to a visible actor without disturbing the floor mask. Compare four real rotated maps at five stations and two scales, a crossing in both versions and five local WebGL routes.

## Validation commands

- scripts/gate.sh --quick --base 157f7f553 on the packet branch
- scripts/gate.sh --quick --base 157f7f553 --oracle packet/P-SCULPTED-PORTICO-1
- scripts/gate.sh --base 157f7f553 --oracle packet/P-SCULPTED-PORTICO-1 with local PostgreSQL

## Risk and suggested model tier

Medium. An exposed marble block can read as a platform if it extends behind a visible player. Preserve the base and expose only the projection over public floor. Unity graphics and client tier.

## Known traps

A single taper of the full base would remove support from the pier. Using the former wall dither would leave a stippled edge. The step must retain an unbroken outline and no exit through it. A controlled actor on a recorded map does not establish a live traversal.
