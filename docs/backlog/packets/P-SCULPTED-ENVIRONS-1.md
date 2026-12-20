# P-SCULPTED-ENVIRONS-1

## ID and outcome

P-SCULPTED-ENVIRONS-1 serves phase 3 items 16 and 16a, D10.
Use fitted fractured stone for exposed and breached walls. Keep landmarks exact,
soften the transitions between zones and give public camps a regional silhouette.
Keep combat paths clear.

## Dependencies

codex/sculpted-launch at 79c578005. Existing map blobs, RegionRelief,
FieldObjects, CampAttack and regional ground textures.

## Relevant legacy paths

- packages/shared/src for public terrain, grid and camp state
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief for fitted sites and walls
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs for camp presentation
- client-unity/UnityProject/Assets/Scripts/Presentation/Fieldwork for mesh projection
- crates/rh-sim/src for the authoritative map, attacks and wall changes

## New paths

Public edge selection, fracture surfaces, matching island caps, exposed sides,
quiet silhouettes at biome changes and restrained motion on existing landmarks.
Use public camp centres and the existing viewer predicates.

## Exclusive write scope

Under client-unity/UnityProject/Assets including generated metadata.

- Scripts/View/Regions/Relief/*.cs
- Scripts/View/ArenaView.cs and Scripts/View/ArenaView.Fieldwork.cs
- Scripts/Presentation/Fieldwork/*.cs
- Resources/Relief/Relief.bytes
- Resources/Fieldwork/Fieldbook.bytes and Resources/Fieldwork/AmbienceMotion.bytes
- Tests/Editor/SculptedEnvirons*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-TICK, C-PARITY, D1, D2, D5, D6, D9, D10, ADR 0024.
The server still owns terrain, anchors, traversal and state changes.

## Behaviour to preserve

Preserve every existing bank record, fitted site, gate, fence, special terrain,
public map coordinate, approach restriction, occlusion cut, camp label, patience
outline and hitbox. Render repeated openings idempotently. Honour reduced motion.
Keep the original client navigation and prediction paths.

## Acceptance checks

- All edge, joint and variation combinations are present for ordinary basalt,
  glacier, ruin and sandstone crowns. Each remains within a single public cell.
- Thick interiors use a lighter mesh with matching breach pieces. Protect
  anchors and all special structures. Exercise simultaneous observed openings.
- A newly visible, hidden, training or initial camp cannot invent an event.
  Moving details stay near fitted parents and clear near actors.
- Inspect game pitch in the editor and a Unity Web build. Check the public map
  pool for art lookup failures, lost sites, bad gates or missing exposures.

## Validation commands

- scripts/gate.sh --quick --base 79c578005 on the packet branch
- scripts/gate.sh --quick --base 79c578005 --oracle packet/P-SCULPTED-ENVIRONS-1
- scripts/gate.sh --base 79c578005 --oracle packet/P-SCULPTED-ENVIRONS-1 with local Postgres

## Risk and suggested model tier

High. Manager and artist review with in-game visibility tests.

## Known traps

A cap can be rotated correctly while its joint is mirrored. A crown can look
continuous while exposing a hole after the neighbour is removed. Never use a
mesh bound to infer a path. No motion may announce a hidden transition.
Exclude scenic plants from the edge of a landmark approach.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedEnvironsOracleTests.cs and its generated meta
