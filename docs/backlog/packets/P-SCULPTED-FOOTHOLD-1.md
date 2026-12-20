# P-SCULPTED-FOOTHOLD-1

## ID and outcome

P-SCULPTED-FOOTHOLD-1 serves phase 3 items 16 and 16a under D10.
Reveal the floor under visible figures where a projected wall, building base or
inner arena divider overlaps the feet. Preserve the entire solid ground footprint.

## Dependencies

codex/sculpted-fittings at 13089e3ee. Uses the map already presented to this viewer,
the actor clearing field and the current breach and restoration route.

## Relevant legacy paths

- packages/client/src/render/zoneArt/propsView.ts
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/RegionRelief.cs and ReliefBreaches.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedStoneOracleTests.cs

## New paths

Add a ground mask for the projected wall shader and regression tests. The map
and its door, cover, sight and movement rules remain server-owned.

## Exclusive write scope

Within client-unity/UnityProject/Assets, including editor-generated metadata.

- Scripts/View/Regions/Relief/RegionRelief.cs, ReliefBreaches.cs, ReliefLibrary.cs and ReliefFoothold.cs
- Resources/Relief/Stone.shader
- Tests/Editor/SculptedFoothold*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Read only observed tiles, current gate cells and existing visible-actor clearing data.
Preserve native and WebGL presentation contracts and input, wire, simulation and prediction.

## Behaviour to preserve

No additional visibility queries, colliders, paths or game rules. Concealment, roofs,
door leaves and the x/y ground line of solid walls must retain their meaning. A
figure behind a wall may clear the projected overhang that reaches onto its floor.
Without a figure, the original wall is unchanged. Never remove a solid tile or
simulate a destroyed wall. Rebind observed changed terrain and restored cells.
Preserve existing material behaviour with absent data.

## Acceptance checks

- Prove that the prior shader lacks the floor and solid distinction required to
  reveal a projected foot locally.
- Cover low and high cells, gates, restoration and absent or hidden actors.
- Inspect a standing champion behind a divider, GuardHouse, shrine, neighbouring open floor and
  ordinary walls at gameplay distance. Check visible geometry before and after
  passing a wall and after the actor disappears. Check the WebGL build.

## Validation commands

- scripts/gate.sh --quick --base 13089e3ee on the packet branch
- scripts/gate.sh --quick --base 13089e3ee --oracle packet/P-SCULPTED-FOOTHOLD-1
- scripts/gate.sh --base 13089e3ee --oracle packet/P-SCULPTED-FOOTHOLD-1 with local PostgreSQL

## Risk and suggested model tier

A hole through a wall can misrepresent solid ground or an unlocked gate. Unity client tier.

## Known traps

Use the projected location to test the underlying floor. Use the original owner
cell for wall state. These positions differ in the oblique camera. Keep the toe
opaque, account for shared edges and avoid per-frame actor texture allocation.
