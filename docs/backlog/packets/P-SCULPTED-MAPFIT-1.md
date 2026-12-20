# P-SCULPTED-MAPFIT-1

## ID and outcome

P-SCULPTED-MAPFIT-1 serves phase 3 items 16 and 16a under D10.
Turn the empty margins of the training minimap into layered ink washes. Make the tiny wall faces, elemental contacts, personal position and stat stamps easier to read, including smaller windows and crowded sites.

## Dependencies

codex/sculpted-crown at 3a1e0416f. Start from the painted terrain, common map atlas, compact planning panel and fitted public badge positions.

## Relevant legacy paths

The packages/client minimap and overlay, the public MapBlob, MapProjection, wayfinding, training and HudLayout are read-only references. No source outside the Unity presentation and editor test assembly may change.

## New paths

A passive letterbox painter and two new editor test sources.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/TacticalMapController.cs, TacticalMapSurface.cs and MapMarginInk.cs
- Scripts/UI/TacticalMapMarks.cs and TacticalMapMarks.Wayfinding.cs
- Tests/Editor/SculptedMapfitOracleTests.cs (frozen) and SculptedMapfitTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

All public tiles, surfaces, visible icons, coordinates, route points, map ownership, order, fog, time, hit areas, planner state and keyboard or pointer behaviour. Keep square maps free of band decoration. Preserve the existing bar scale and shared terrain cache. The comparison mode retains its original surfaces.

## Acceptance checks

Check all map and minimap fixtures plus the 3D atlas and planner. Verify actual mask vertices and the inverse geometry on vertical, horizontal and square maps. Compare high and low user scales across multiple display sizes. Visit a real practice session and each biome in the local browser.

## Validation commands

- scripts/gate.sh --quick --base 3a1e0416f on the packet branch
- scripts/gate.sh --quick --base 3a1e0416f --oracle packet/P-SCULPTED-MAPFIT-1
- scripts/gate.sh --base 3a1e0416f --oracle packet/P-SCULPTED-MAPFIT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A margin is decorative. Inner terrain projection must remain identical, including gestures that begin inside the map and then leave the visible frame. Unity graphics and client tier.

## Known traps

Camp names and badges derive from observations. No inferred roads, props or contacts. Never count the player as a cover flag for a camp. Guard against stale widths on a resize or rebind.
