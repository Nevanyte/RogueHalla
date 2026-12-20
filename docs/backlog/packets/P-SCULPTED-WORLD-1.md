# P-SCULPTED-WORLD-1

## ID and outcome

P-SCULPTED-WORLD-1 serves phase 3 items 16 and 16a, D10. Fit an uncluttered, painted 3D world to the owner's
sculpted actors. Keep entrances aligned to public room tiles, including rotated and mirrored layouts.

## Dependencies

Local actor branch codex/sculpted-arena at 557b9ec4c. The public map planes and the existing rendered actor feed
are inputs. Assets use the owner's GitHub models and original RogueHalla artwork. No third-party imports.

## Relevant legacy paths

- packages/client/src/render/MapView.ts lines 1–19, map selection, public walls and gate state
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Build.cs lines 20–67 and 100–116, room and changes
- client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs lines 195–290, actual placement and bushes
- client-unity/RoguehallaNet/Protocol/MapTypes.cs lines 20–66, public anchors, gates and tile coordinates
- crates/rh-sim/src/mapgen/landmarks/signature/*.txt and crates/rh-sim/src/mapgen/landmarks/templates

## New paths

Runtime artwork and code under Resources/Relief and Scripts/View/Regions/Relief, plus an ArenaView partial.
Use only the public terrain, region, decoration and structure data. No physics, new wire data or map generator.

## Exclusive write scope

Paths relative to client-unity/UnityProject/Assets include corresponding Unity-generated meta files.

- Resources/Relief/** and Scripts/View/Regions/Relief/**
- Scripts/View/Regions/RegionGround.cs
- Scripts/View/ArenaView.Build.cs, Scripts/View/ArenaView.cs, Scripts/View/ArenaView.Relief.cs
- Tests/Editor/SculptedWorldTests.cs
- Packet and oracle at packet creation only

## Contracts and references

C-OBS, C-INPUT, C-TICK, C-PARITY, R-AUTH, D1, D5, D6, D7, D9 and D10. This changes presentation. Rust retains
the walk, aim and hit rules, movement, public map, timing and all results. Keep protected records untouched.

## Behaviour to preserve

Keep both public blocker heights, active hazard types, real bush positions, current arena gate state, actor visibility,
layer ordering and projection at 32 simulation units per tile. No hidden actor may affect a cutaway. Missing or
changed landmark plans must leave the correct individual wall tiles visible. Keep the prior comparison mode.

## Acceptance checks

- A mirrored room matches the correct 3D structure. Sealing one side door in its otherwise unchanged rectangle
  must reject that placement. Run the assertion before and after implementation without modification.
- Exercise all eight orientations, map edges, terrain changes, true bushes, gate presentation, cutaways and disposal.
- Display the five fitted 3D actors in the six regions. Check both arena sizes, landmark and regional rooms and
  launch a local Web build against Rust. Record coverage separately from the hardware release gate.

## Validation commands

    scripts/gate.sh --quick --base 557b9ec4c --oracle packet/P-SCULPTED-WORLD-1
    scripts/gate.sh --base 557b9ec4c --oracle packet/P-SCULPTED-WORLD-1

The C# oracle runs with Unity EditMode, outside the Cargo-only failing-target helper.

## Risk and suggested model tier

High risk client art integration. The owner requested the current art team. Review C-OBS, weak hardware cost,
map projection, landmark fit and the absence of gameplay changes before integration.

## Known traps

The approach heading can be diagonal. Matching a bounding box or heading alone would seal doors. The Frostgate
origin is the centre of its entrance row while the surrounding plan is centred fourteen tiles farther into the cave.
An arena twice as wide still has four-tile gates. A scaled classic arena cannot fit. Large cosmetic scenery should
clear away when a fighter enters its projected area.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedWorldOracleTests.cs and its generated meta
