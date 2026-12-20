# P-SCULPTED-FOOTPRINTS-1

## ID and outcome

P-SCULPTED-FOOTPRINTS-1 serves phase 3 items 16 and 16a under D10.
Make a walking character leave a broken brush impression in soft ground
and broken crescents in water. Keep the lightest values and sharp edges on
the figure. Reuse the current per-actor foot event and the existing limits
on visible effects. Retain the classic presentation switch.

## Dependencies

codex/sculpted-greetings at 375b71747 including sculpted-footwork and
the delivered geometry, observation and quality controls used by SurfaceFx.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts and MobView.ts ground feedback
- packages/client/src/render/zoneArt/terrainFeedback.ts
- client-unity/RoguehallaNet/Net/SurfaceFxModel.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/

## New paths

SurfaceStrokeBatch.cs, RhSurfaceStroke.shader and their editor checks.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- Scripts/Presentation/SurfaceFx/SurfaceFxMesh.cs
- Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.cs
- Resources/Shaders/RhSurfaceStroke.shader
- Tests/Editor/SculptedFootprints*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
The client consumes visible observations. Do not introduce movement, physics,
prediction, hidden actor reconstruction, server effects, renderer-dependent
outcomes, persistence or protocol changes.

## Behaviour to preserve

- Use the active camera projection, actual directional stride, foot side,
  delivered size, region tile and wetness. Preserve event timing, surface
  sounds, quality caps, lifetime, fade and the existing water interface.
- Draw each supported mark once. If a detailed slot is unavailable, use
  the existing atlas within the same capacity. A reset invalidates every
  slot. A bank must clip growing triangles to the resolved surface.
- Keep reduced motion, explicit effect overrides, silent terrain and the
  rollback path. Keep combat cues in front of ground marks.

## Acceptance checks

- Freeze the regression for a delivered player walking on sand, snow,
  bog or shallow water. Observe the missing material on the prior revision.
- Test mesh and atlas lifetime, saturation, recycling, death, disappearance,
  quality changes, bank boundaries, classic mode and inert surfaces.
- Compare old and new at two scales in the same saved environments.
  Inspect a local WebGL match for every champion.

## Validation commands

- scripts/gate.sh --quick --base 375b71747 on the packet branch
- scripts/gate.sh --quick --base 375b71747 --oracle packet/P-SCULPTED-FOOTPRINTS-1
- scripts/gate.sh --base 375b71747 --oracle packet/P-SCULPTED-FOOTPRINTS-1 with local PostgreSQL

## Risk and suggested model tier

Low relief can read as screen noise. Overlap and stale marks are most
likely at a shoreline or during pool churn. Unity graphics and client tier.

## Known traps

Renderer geometry is optional on a headless device. Observe vertices on
a graphics device and inspect both the shared lifetime and the classic
fallback. A steady walk through the middle of a field does not test a bank.
