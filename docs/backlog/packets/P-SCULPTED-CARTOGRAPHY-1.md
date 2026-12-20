# P-SCULPTED-CARTOGRAPHY-1

## ID and outcome

P-SCULPTED-CARTOGRAPHY-1 serves phase 3 items 16 and 16a, D10.
Use the approved ink washes, broken contour strokes and painted tactical
symbols in the live minimap, planning and expanded map. Keep the terrain
quiet, paths legible and visible targets in their original positions.

## Dependencies

codex/sculpted-vitals at 76371560c. Keep native controls and theming.

## Relevant legacy paths

- packages/client and packages/shared for the map, marker and viewer semantics
- client-unity/UnityProject/Assets/Scripts/UI/MapGlyphs.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapSurface.cs and TacticalMapMarks.cs
- client-unity/UnityProject/Assets/Tests/Editor/TabMapMarksEditModeTests.cs

## New paths

A painted sheet for the shared batch, a map ink helper and focused
presentation tests. Preserve the generated fallback.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/HubMapInk
- Scripts/UI/HubMapInk*.cs, MapGlyphs.cs, TacticalMapSurface.cs,
  TacticalMapMarks.cs and CartographyInk*.cs
- Tests/Editor/SculptedCartography*Tests.cs
- This packet and the failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10. No Rust,
wire, prediction, simulation, action or observer changes.

## Behaviour to preserve

Use only public terrain and walls and the existing viewer-visible marks.
Keep terrain mode, fog, axis, route, ordering, hit testing, clipping, drag,
ping, cancel, focus, cache correctness, classic art and missing-page fallback.

## Acceptance checks

- Assert the actual tactical batch uses the painted atlas and preserves UVs.
- Cover named points, projection, cache reuse, walls that break, terrain mode,
  theme, fog and existing minimap, Tab and planning tests.
- Inspect Unity and local browser output on compact and full-size views.
  Check that paths and combat information stay legible.

## Validation commands

- scripts/gate.sh --quick --base 76371560c on the packet branch
- scripts/gate.sh --quick --base 76371560c --oracle packet/P-SCULPTED-CARTOGRAPHY-1
- scripts/gate.sh --base 76371560c --oracle packet/P-SCULPTED-CARTOGRAPHY-1 with local Postgres

## Risk and suggested model tier

Watch small marks, CPU cost on the first map build, incremental wall
repaints, stale cache keys and terrain obscuring objectives. Unity presentation.
