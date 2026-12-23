# P-WORLD-DRIFT-1

## ID and outcome

P-WORLD-DRIFT-1 serves phase 3 items 16 and 16a under D10 (owner direction 2026-12-22: "How can lava flow be naturally
modelled, desert sand drift modelling, snow etc. Please try to make the land feel as realistic as possible, then find the
balance between gameplay consistency, landmark placement").

Open ground shows what wind and work did to it. Desert sand lies in crescent dunes with a long back and a short steep face.
Snow collects behind rocks and is scoured to old ice in front of them. Ash trails from the basalt. The fields around the
church were ploughed for generations, in plots of bent ridges. The sun of P-WORLD-LIGHT-1 lights these slopes.

One wind per region, taken from the way its landmark faces, so dunes, drifts, scenery and lava agree:
`wind = (front + K) mod 16` in DIR16 steps, K = Fire 3, Sentenced 14, Plague 1, Frost 15, Holy 2; front is 4 where a map
names no landmark. rh-sim's `wind_dir16` is the same rule. The land research behind it is LAND_ARCHETYPES sections 3 to 7.

## Dependencies

P-WORLD-LIGHT-1 (one sun, `Landscape.shader`, `GroundEdges`).

## Relevant legacy paths

None. Presentation only.

## New paths

`WindGround.Bake`: one small picture per map (4 texels to a tile), made when the map is built. Nothing runs per frame.

## Exclusive write scope

Within client-unity/UnityProject/Assets, including matching editor-generated metadata.

- Scripts/View/Regions/Relief/{WindGround,RegionGround.Relief}.cs
- Resources/Relief/Landscape.shader
- Tests/Editor/WorldDriftTests.cs

## Contracts and references

R-AUTH, C-OBS, D9, D10, ADR 0008. The picture reads the public map only. It never stops a step or a shot, and no height is
reported to the game.

## Behaviour to preserve

- Hazards, shores and paving keep their own surface: dunes and drifts fade out before them.
- The bog and the arena floor are unchanged.
- The 2D art path does not use it.

## Tests / oracle

`WorldDriftTests`: the wind table; snow lies on the lee side and bare ground on the windward side; dunes are steeper on the
lee side; furrows run in rows; nothing in the bog, on rock or across a border; the same map gives the same picture.

## Acceptance

Oracle green, readability and quick gate green apart from failures recorded on the base, and before/after pictures of the
desert, ice, fields and ash looked at by eye.
