# P-SCULPTED-OUTCROPS-1

## ID and outcome

P-SCULPTED-OUTCROPS-1 serves phase 3 items 16 and 16a under D10.
Carve the high exposed rock lips and give ordinary Glacier and Ruin front faces
a shallow hollow and a broken, low-contrast mineral wash. Keep the walk boundary readable.

## Dependencies

codex/sculpted-emblems at bed2c3ce5. Use the current relief library with its
existing fitted props, visible foot clearing and wall restoration support.

## Relevant legacy paths

- packages/client/src/render/zoneArt/propsView.ts
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefLibrary.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedStoneOracleTests.cs

## New paths

Two existing families in the native mesh library, a local colour wash in Stone
and one geometry regression suite. No new texture, gameplay or metadata channel.

## Exclusive write scope

Within client-unity/UnityProject/Assets including editor-generated metadata.

- Resources/Relief/Relief.bytes and Stone.shader
- Tests/Editor/SculptedOutcrops*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
No changes to map data, gameplay, simulation, wire, movement, commands or prediction.

## Behaviour to preserve

Keep the entire contact line, shared joins, vertex pigments, indices, material
identity, positions and meshes for other regions, public camp markers and all
fitted structures. Keep gate and cover behaviour, support for removed walls,
foot clearing and identical replacement of a restored cell.

## Acceptance checks

- Show that exposed lips still meet a straight edge and the face centre still
  bows outwards before applying the sculpt.
- Confirm the new exposed upper margin, a concave mid-face section on low and
  high walls and exact preservation of the ground contact and shared joins.
- Check for inverted or added triangles, UV shifts and changed unrelated records.
- Inspect the walls with moving actors on painted ground, check actual breaches
  and test the game build with the local Rust server.

## Validation commands

- scripts/gate.sh --quick --base bed2c3ce5 on the packet branch
- scripts/gate.sh --quick --base bed2c3ce5 --oracle packet/P-SCULPTED-OUTCROPS-1
- scripts/gate.sh --base bed2c3ce5 --oracle packet/P-SCULPTED-OUTCROPS-1 with local PostgreSQL

## Risk and suggested model tier

A strong wash or an inward toe could make solid ground look traversable. Unity client tier.

## Known traps

The pigment shader uses the three-dimensional material coordinates for wash
position and the original owner tile for visibility. Keep that distinction.
Do not install a complete older bank over later fitted records. Keep the new
shape entirely within the original tile.
