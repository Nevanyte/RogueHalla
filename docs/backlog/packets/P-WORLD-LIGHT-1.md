# P-WORLD-LIGHT-1

## ID and outcome

P-WORLD-LIGHT-1 serves phase 3 items 16 and 16a under D10 (owner direction 2026-12-22: a full visual upgrade of the
lighting, and models, ground and light that read as one world).

One sun lights the whole match. Its shadows come from the real shapes of the walls, landmarks and scenery, and the ground,
the stone and the fighters all read the same picture of them. Today every caster throws the same short blur (a wall and a
temple pier both reach about .85 tile), and stone never receives a shadow, so buildings look pasted on.

## Dependencies

agent/claude/WORLD-1 at 48ab78863. Keep the public light planner, its budgets and the region palette table.

## Relevant legacy paths

None. The legacy client has no cast light. Presentation only.

## New paths

- One height picture of the assembled scenery and the sun shadow swept from it, on the graphics card, when the map is
  built and when a wall opens or a gate moves. Nothing runs per frame.
- One shared function that turns sun, sky and that shadow into the light on any surface.

## Exclusive write scope

Within client-unity/UnityProject/Assets, including matching editor-generated metadata.

- Resources/Relief/{Landscape.shader,Stone.shader,SculptedLight.hlsl,StoneShape.hlsl,WorldShade.shader}
- Resources/Sculpture/{Figure.shader,ProjectedFigureShadow.shader}
- Scripts/View/Regions/Relief/{RegionRelief,ReliefArena,ReliefBreaches,ReliefLibrary,ReliefShade}.cs
- Scripts/View/{ArenaView.Relief,ArenaView.Build}.cs
- Scripts/View/Atmosphere/{RegionAtmosphere,RegionAtmosphereTable}.cs
- Editor/Look/WorldShots.cs (the before and after pictures)
- Tests/Editor/WorldShade{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, D9, D10, ADR 0008. docs/art/STORM_INK_LIGHT_AND_MOTION.md, docs/VISUAL_DIRECTION.md.
The shadow uses only the public map and the scenery already drawn for this viewer. It names no hidden actor.

## Behaviour to preserve

- Shadow never hides a visible fighter: a figure keeps at least .72 of its painted brightness in full shade.
- The 2D art path (`?art=classic`) keeps its own shadow picture.
- The Shadows and SunLighting switches still turn the effect off. Reduced Motion is unaffected: nothing moves.
- Status ink, hit response and molten rock keep their colours.

## Acceptance checks

- A tall building shades the ground further than a wall does, in the direction of the sun.
- Open ground and the sunny side of a wall stay lit. A wall does not shade its own top.
- Stone standing in a building's shadow is shaded up to the height the shadow reaches.
- A destroyed wall takes its shadow with it.
- Every changed shader compiles for the web within its sampler limit.
- Before and after pictures of the five regions and the arena at the same seven places.

## Validation commands

- scripts/gate.sh --quick --base agent/claude/WORLD-1 --oracle packet/P-WORLD-LIGHT-1

## Risk and suggested model tier

Graphics-card orientation differs between the editor and the web: check a web build. Opus / high (own work of the
coordinator), reviewer-opus.
