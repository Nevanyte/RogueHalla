# P-SCULPTED-IMPRESSIONS-1

## ID and outcome

P-SCULPTED-IMPRESSIONS-1 serves phase 3 items 16 and 16a under D10.
Show the pressure of a step on grass, sand, mud, bog and shallow
water. Give each contact its own settling motion while preserving the
existing mesh, voice, fade and event budgets.

## Dependencies

codex/sculpted-skills at 436061b00. Use the sculpted surface batches, public floor selector
and existing footprint clocks.

## Relevant legacy paths

packages/client surface effects. The portable FootTracker and its
public water and print styles remain the timing references in this step.

## New paths

One pressure geometry unit, one packed shader motion channel and
the isolated contact checks.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch{,.Pressure}.cs
- Resources/Shaders/RhSurfaceStroke.shader
- Tests/Editor/SculptedImpressions{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Published steps, actor identity, wet transfer, material and shoreline
support, legacy display mode, cap fallback, audio, static mark lifetime
and reduced motion. No physics scene or new gameplay input.

## Acceptance checks

- Confirm an old sand mark has no independent flight and that the
  same test finds a bounded arc after adding the packed channel.
- Sample mark trajectories across a narrow bank. Check the vertex
  budgets, idle case and two pooled detailed meshes.
- Compare seven walks and stops in the real projected client, including
  snow and basalt controls. Exercise five WebGL approaches.

## Validation commands

- scripts/gate.sh --quick --base 436061b00 on the packet branch
- scripts/gate.sh --quick --base 436061b00 --oracle packet/P-SCULPTED-IMPRESSIONS-1
- scripts/gate.sh --base 436061b00 --oracle packet/P-SCULPTED-IMPRESSIONS-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Ballistic points might leave the supporting tile or persist
after the dry impression should be all that remains. Unity graphics and client tier.

## Known traps

A damped blade can overshoot its rest position. Check both the base
and the swept footprint, keeping the ink rib anchored to the floor.
