# P-SCULPTED-LANDMARKS-1

## ID and outcome

P-SCULPTED-LANDMARKS-1 serves phase 3 items 16 and 16a, D10. Close the visible gaps in the
five regional landmarks and the ice barrier. Keep passage, visibility, door, terrain,
damage and encounter rules entirely with the current authoritative simulation.

## Dependencies

codex/sculpted-wardrobe at 2c2b298a3. Public map planes, RHG1 and RHF2 scenery readers,
the original RogueHalla landmark studies and five regional footprint surveys.

## Relevant legacy paths

- packages/client/src/render/MapView.ts lines 1–19 for public map and gate presentation
- crates/rh-sim/src/mapgen/landmarks/signature/*.txt and landmarks/templates for cell masks
- client-unity/RoguehallaNet/Protocol/MapTypes.cs lines 20–66 for anchors and public tiles
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/RegionRelief.cs lines 181–227
  for fitting and roof behaviour

## New paths

The two existing Unity banks and editor checks for visible stone and free entrances.
Re-use the original resource names and readers.

## Exclusive write scope

Under client-unity/UnityProject/Assets with Unity-generated metadata where applicable.

- Resources/Relief/Relief.bytes, Resources/Relief/Stone.shader, Resources/Fieldwork/Fieldbook.bytes
- Scripts/View/Regions/Relief/** and Scripts/Presentation/Fieldwork/** for fidelity or fit fixes
- Tests/Editor/SculptedLandmark*Tests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-PARITY, C-INPUT, R-AUTH, D1, D5, D6, D9, D10. No protocol, simulation,
bot, targeting, walk, collision or map generation changes.

## Behaviour to preserve

Keep the exact public tile and placement tests, the map coordinate system, actor clearance,
cutaway rules, gates, hidden interiors, damage and fog. Never infer collision from the art.
Preserve unrelated bank records and their ordering. Use no Unity physics for outcomes.

## Acceptance checks

- Freeze the missing north shrine barrier. Test the actual decoded body-height mesh.
- Check all five regions and all orientations against public map data. Inspect door
  approaches, floors, tall and low surfaces, cover removal and adjacent ice spans.
- Test in the live presentation path with existing actors. Verify changed and unchanged
  bank entries, Web client build, gameplay readability and damage handling.

## Validation commands

- scripts/gate.sh --quick --base 2c2b298a3 on the packet branch
- scripts/gate.sh --quick --base 2c2b298a3 --oracle packet/P-SCULPTED-LANDMARKS-1
- scripts/gate.sh --base 2c2b298a3 --oracle packet/P-SCULPTED-LANDMARKS-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artists with manager review. Keep the overhead camera readable and
distinguish the present public tile rules from any prospective fine collision profile.

## Known traps

Ground, hanging roofs and decorative lights can falsely pass a wall test. Height-band
surface area is a visual check. It cannot prove a solid hull, sight or movement. An open
gate must not require guessing a seed. A changed tile must use existing reveal rules.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedLandmarkOracleTests.cs and its generated meta
