# P-SCULPTED-FITTINGS-1

## ID and outcome

P-SCULPTED-FITTINGS-1 serves phase 3 items 16 and 16a under D10.
Introduce wind-shaped acacias, copper seams, branched lights, shallow rake
strokes and old scuffs. Keep combat approaches and terrain cues legible.

## Dependencies

codex/sculpted-guidance at 6b0fd31f7. Requires the relief mesh library, the
public placement selector, matched arena and existing approach reservations.

## Relevant legacy paths

- packages/client/src/render/zoneArt/propsView.ts and terrainFeedback.ts
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefGarden.cs
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefApproaches.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedEnvironsTests.cs

## New paths

Add a placement helper, region relief partial and edit mode regressions.
Only the five eligible meshes are added to the client library.

## Exclusive write scope

Within client-unity/UnityProject/Assets, including editor-generated metadata.

- Scripts/View/Regions/Relief/RegionRelief.cs, ReliefGarden.cs, ReliefFittings.cs and FittingSelection.cs
- Resources/Relief/Relief.bytes
- Tests/Editor/SculptedFittings*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Keep simulation, prediction, map protocol, acquisition, entity identities and visibility intact.

## Behaviour to preserve

Existing thinning, original entrance, gate and concealment exclusions win.
Only replace an eligible delivered prop where the rotated mesh remains clear
and fits within its existing bounds. Never add tall scatter, infer a road or
imitate an interactable. Keep a missing or rejected substitution on its original
mesh. Arena paint belongs to clear interior floor. Missing marks can be skipped.

## Acceptance checks

- Demonstrate missing bounded alternatives and ground marks on the previous branch.
- Check local bounds against each parent, projected approaches, clear floor,
  rejected sites, sparse deterministic selection and missing-entry handling.
- Compare tile data, gate opening, terrain, concealment and public placement across
  representative layouts. Review actual gameplay-pitch images and a WebGL build.

## Validation commands

- scripts/gate.sh --quick --base 6b0fd31f7 on the packet branch
- scripts/gate.sh --quick --base 6b0fd31f7 --oracle packet/P-SCULPTED-FITTINGS-1
- scripts/gate.sh --base 6b0fd31f7 --oracle packet/P-SCULPTED-FITTINGS-1 with local PostgreSQL

## Risk and suggested model tier

Tall details can conceal doors and ground marks can imply routes or pickup sites.
Unity client tier.

## Known traps

Check the original approach rejection before accepting a smaller mesh.
Include off-centre bounds, mirrored scale and camera height in projection.
Keep ordinary player and projectile clearance authoritative on the server.
Do not convert the unused root bridge, concealment bushes or reserved graves
into extra silhouettes.
