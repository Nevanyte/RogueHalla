# P-SCULPTED-CURRENTS-1

## ID and outcome

P-SCULPTED-CURRENTS-1 serves phase 3 items 16 and 16a under D10.
Continue one bed of fractured molten pigment from the crater across all
three falls and move water with its channel. Let visible steps generate
short, interacting, bank-aware waves within a small WebGL budget.

## Dependencies

codex/sculpted-footplant at 49298554a. Keep the existing effective terrain, map flow graph, posed
foot sampling and compact surface batches.

## Relevant legacy paths

packages/client ground and surface presentation. Follow the public
terrain and Plague layers. Reuse the existing directional stream builder.

## New paths

A byte current map, two shared paint includes, an active local wave
sheet and focused editor checks.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Relief/{Landscape,Stone}.shader
- Resources/Relief/{LiquidPigment,WaterWash}.hlsl
- Scripts/View/Regions/StormBoundCurrent{,.Relief}.cs
- Scripts/View/Regions/Relief/{RegionGround.Relief,RegionRelief}.cs
- Scripts/Presentation/SurfaceFx/{SurfaceFx,SurfaceWaves}.cs
- Tests/Editor/SculptedCurrents{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Public terrain classification, shore positions, ground contact, room
ownership, recipe and movement. Keep waves out of hidden observations.
Let lower presets use existing stroke feedback. Honour reduced motion.

## Acceptance checks

- Require the same current domain on stone and floor. Check WebGL
  compilation, current paths and material identity on an actual map.
- Check pool separation, advancing and damping, short stalls, position
  under panning, cuts, texture limits, idle uploads and low settings.
- Compare native close and wide views, including the three lower lips,
  two fluid walks and quiet states. Exercise WebGL inside the client.

## Validation commands

- scripts/gate.sh --quick --base 49298554a on the packet branch
- scripts/gate.sh --quick --base 49298554a --oracle packet/P-SCULPTED-CURRENTS-1
- scripts/gate.sh --base 49298554a --oracle packet/P-SCULPTED-CURRENTS-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Per-fragment sampling, patch seams and stale bindings can be
costly or distracting on the WebGL player. Unity graphics and client tier.

## Known traps

An outlet and its continuation must use the same phase and scale.
Never interpolate two remote stream coordinates or propagate across
a diagonal dry corner. The Holy floor is a separate gameplay surface.
