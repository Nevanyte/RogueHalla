# P-SCULPTED-LAMPLIGHT-1

## ID and outcome

P-SCULPTED-LAMPLIGHT-1 serves phase 3 items 16 and 16a under D10.
Let sculpted stone, living figures and moving surfaces receive the
same lamps and region lighting. Keep cast shadows and gloss in their
existing tiers. Preserve silhouette, impact ink and the lava pigment.

## Dependencies

codex/sculpted-currents at 01d70a735. Keep the public light planner and budgets. Use the existing shadow
atlas, palette table and closed, presented FX sources.

## Relevant legacy paths

Existing RegionAtmosphere, RegionShadowMap, RhLocalLights and Figure,
Stone and Landscape presentation. Map and visibility remain authoritative.

## New paths

A compact camera-local light list, one common shader include and
focused editor checks.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Relief/{Landscape.shader,Stone.shader,SculptedLight.hlsl}
- Resources/Sculpture/Figure.shader
- Scripts/View/Atmosphere/{LocalLightField,SculptedLightGrid}.cs
- Tests/Editor/SculptedLamplight{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

No gameplay lights or additional observations. Keep toggles and the
2D light path, suppress idle uploads and invalidate stale lists.

## Acceptance checks

- Verify WebGL compilation for all receivers and the compact list,
  pan, idle, disabled, fallback, pressure and capacity behaviours.
- Trace a moving projectile past five champions. Compare full lighting
  to the same camera without lamps, wall shadows or reflections. Sample
  a held lamp and native lava, then run the WebGL routes.

## Validation commands

- scripts/gate.sh --quick --base 01d70a735 on the packet branch
- scripts/gate.sh --quick --base 01d70a735 --oracle packet/P-SCULPTED-LAMPLIGHT-1
- scripts/gate.sh --base 01d70a735 --oracle packet/P-SCULPTED-LAMPLIGHT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Overlapping fragments can be expensive, especially at high
density. Keep a hard local ceiling and quality controls. Unity graphics and client tier.

## Known traps

The scene and character rigs tilt in opposite directions. Undo each
pitch before applying the room light. A camera Z offset is not a height.
Leave ink inversions and special emblems independent of room lighting.
