# P-SCULPTED-TERRAIN-1

## ID and outcome

P-SCULPTED-TERRAIN-1 serves phase 3 items 16 and 16a under D10.
Replace thirteen high-use pieces of terrain in the 3D model bank. Break up the snow lip and basalt joints, open the acacia, limit attention-grabbing plants, and keep atmospheric strokes fitted to the revised shapes.

## Dependencies

codex/sculpted-stride at adb34f6ae. Build on current native terrain and environmental fittings. Leave the original generation of the playable field and all placement selectors untouched.

## Relevant legacy paths

Read-only reference to the existing public decoration labels, 3D relief reader and legacy regional treatments. The world geometry is presentation only.

## New paths

Two editor checks. All thirteen models retain their existing identity and family in the relief bank.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Relief/Relief.bytes
- Scripts/View/Regions/Relief/ReliefAmbience.Specs.cs
- Tests/Editor/SculptedTerrainOracleTests.cs (frozen) and SculptedTerrainTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the number, identifiers, physical bounds and placement of all native entries. Do not change routes, game entities, culling rules, marker meanings, reveals, gate collision, visibility, room data or entrance geometry. Preserve all unaffected templates byte for byte.

## Acceptance checks

Require the new local anchors for the snow skim and vent breath and measure their clearance over the actual triangles. Compare 64 public maps, both render scales and all 13 updated pieces in Unity. Capture the paired shots at matching coordinates, check cover, rotation and wind and repeat five local browser journeys.

## Validation commands

- scripts/gate.sh --quick --base adb34f6ae on the packet branch
- scripts/gate.sh --quick --base adb34f6ae --oracle packet/P-SCULPTED-TERRAIN-1
- scripts/gate.sh --base adb34f6ae --oracle packet/P-SCULPTED-TERRAIN-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A small silhouette can lose its meaning at the normal zoom. Keep plants, paving and rocks quiet without hiding the character. Unity graphics and client tier.

## Known traps

The local scale includes the existing flip. Static roof cover and grouped openings are not to be widened. A world placement implies only that an entry was drawn by the scene builder. A foreground rock may still cover it.
