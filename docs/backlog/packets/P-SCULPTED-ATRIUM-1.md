# P-SCULPTED-ATRIUM-1

## ID and outcome

P-SCULPTED-ATRIUM-1 serves phase 3 items 16 and 16a. Continue the requested art overhaul in the
walkable hub. Show the selected 3D champion moving through a sculpted Guild Hall with all original
station controls, facing, layout and navigation intact.

## Dependencies

codex/sculpted-cast at 14b169d64, the five class banks, local Guild Hall mesh bank and existing
HubAtriumView, HubAtriumMotion and launch flow.

## Relevant legacy paths

- packages/client/src/hub/hubLayout.ts lines 52–79, legacy grid, reach and pedestal placement
- client-unity/UnityProject/Assets/Scripts/UI/HubAtriumView.cs, current layout and station actions
- client-unity/RoguehallaNet/Net/Ui/HubAtriumMotion.cs, current hub walking

## New paths

Original room surfaces and projection, presentation of the active avatar, EditMode tests.

## Exclusive write scope

Under client-unity/UnityProject/Assets with Unity-generated metadata where applicable.

- Scripts/UI/HubAtriumView.cs, Scripts/UI/HubAtriumView.*.cs and Scripts/UI/GuildHall/**
- Resources/GuildHall/**
- Tests/Editor/SculptedAtrium*Tests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-PARITY, D1, D5, D6, D7, D9, D10 and R-AUTH. Viewer art only.
Keep the old room as the explicit comparison and missing-art fallback.

## Behaviour to preserve

- Existing room dimensions, solid station bounds, interaction radius, scaling and settling.
- Preserve all station callbacks, availability, prompts, keyboard, pointer, focus and selection.
- Render the same faction and position that the local hub already displays.
- No new match logic, commands, wire data or changes to the movement model.

## Acceptance checks

- The visible hub contains a non-interactive, depth-backed view of the room below its original
  controls. The base has only a flat painted floor and fails this check.
- Render each champion. Test station count, training suppression, heading, resizing, visibility,
  pointer ownership, teardown and reduced motion. Check the real Web client.
- No persistent second game camera or room drawing while hidden. No private account data on the mesh.

## Validation commands

- scripts/gate.sh --quick --base 14b169d64 on the packet branch
- scripts/gate.sh --quick --base 14b169d64 --oracle packet/P-SCULPTED-ATRIUM-1 on implementation
- scripts/gate.sh --base 14b169d64 --oracle packet/P-SCULPTED-ATRIUM-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artists with manager review. Compare station labels and projection on wide
and narrow screens. Verify lifecycle and WebGL memory use.

## Known traps

Room coordinates increase downwards. Existing buttons are direct children of Room. The floor
owns right-click even with an opaque scenic layer. Training is conditional and can disappear
during a walk. Avoid adding a draw to the match camera or altering project layer settings.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedAtriumOracleTests.cs and its generated meta
